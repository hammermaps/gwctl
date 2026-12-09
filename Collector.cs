// Sammler und Statistik: pollt mehrere Anlagen ueber Modbus-TCP, schreibt die
// Messwerte als CSV (eine Zeile je Lesevorgang) und aggregiert sie fuer das
// PHP-Backend.
//
// Bewusst ohne Datenbankabhaengigkeit: CSV laesst sich mit jedem Werkzeug lesen
// und per PHP/awk weiterverarbeiten. Fuer sehr grosse Bestaende ist SQLite oder
// Timescale die naechste Stufe (siehe DOKUMENTATION).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace gwctl;

public class Messung
{
    public string Anlage { get; set; }
    public int Unit { get; set; }
    public DateTime Zeit { get; set; }
    public string Funktion { get; set; }
    public int Start { get; set; }
    public int Anzahl { get; set; }
    public ushort[] Werte { get; set; } = Array.Empty<ushort>();
    public string Fehler { get; set; }
}

public class StatistikWert
{
    public string Anlage { get; set; }
    public string Funktion { get; set; }
    public int Register { get; set; }
    public int Anzahl { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double Mittel { get; set; }
    public double Letzter { get; set; }
}

public static class Collector
{
    public static string CsvPfad =>
        Environment.GetEnvironmentVariable("GWCTL_CSV") ?? "out/messwerte.csv";

    public static string DbPfad => Messwerte.Speicher().Beschreibung;

    /// <summary>Liest den Registerplan einer Anlage (oder alle Standorte).</summary>
    public static List<Messung> Sammeln(IEnumerable<Site> anlagen, int parallel = 4)
    {
        List<Site> liste = anlagen.ToList();
        Messung[] ergebnisse = new Messung[liste.Count * Math.Max(1, liste.Max(s => s.Register.Count))];
        List<Messung> alle = new List<Messung>();
        object sperre = new object();

        Parallel.ForEach(liste, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, parallel) }, site =>
        {
            // Pausiert -> keine Zeilen schreiben; nur alle ProbeSekunden ein Versuch
            if (!AnlagenStatus.Versuchen(site, out bool nurProbe))
            {
                return;
            }
            List<Messung> eigene = new List<Messung>();
            try
            {
                using ModbusClient client = new ModbusClient(site.Host, site.Port, site.Aes);
                foreach (SiteRegister plan in site.Register)
                {
                    Messung m = new Messung
                    {
                        Anlage = site.Name,
                        Unit = site.Unit,
                        Zeit = DateTime.UtcNow,
                        Funktion = plan.Fc,
                        Start = plan.Start,
                        Anzahl = plan.Count,
                    };
                    try
                    {
                        ModbusAntwort a = client.Lesen(plan.Fc, site.Unit, plan.Start, plan.Count);
                        if (a.Ausnahme != 0)
                        {
                            m.Fehler = a.AusnahmeText;
                        }
                        else
                        {
                            // Coils/Discrete kommen als Bits - als 0/1 in die Historie,
                            // und immer nur so viele Werte wie angefordert (das Byte
                            // der Antwort enthaelt bis zu acht Bits).
                            ushort[] basis = a.Werte.Length > 0
                                ? a.Werte
                                : a.Bits.Select(b => b ? (ushort)1 : (ushort)0).ToArray();
                            m.Werte = basis.Take(plan.Count).ToArray();
                        }
                    }
                    catch (Exception ex)
                    {
                        m.Fehler = ex.Message;
                    }
                    eigene.Add(m);
                }
            }
            catch (Exception ex)
            {
                eigene.Add(new Messung
                {
                    Anlage = site.Name,
                    Unit = site.Unit,
                    Zeit = DateTime.UtcNow,
                    Funktion = "-",
                    Fehler = ex.Message,
                });
            }
            string fehlerText = eigene.FirstOrDefault(m => m.Fehler != null)?.Fehler;
            if (fehlerText != null && nurProbe)
            {
                // Wiederverbindungsversuch fehlgeschlagen: nichts schreiben
                AnlagenStatus.Fehler(site, fehlerText);
                return;
            }
            if (fehlerText == null)
            {
                AnlagenStatus.Erfolg(site);
            }
            else
            {
                AnlagenStatus.Fehler(site, fehlerText);
            }
            lock (sperre)
            {
                alle.AddRange(eigene);
            }
        });
        return alle.OrderBy(m => m.Anlage).ThenBy(m => m.Start).ToList();
    }

    /// <summary>Schreibt Messungen nach SQLite; mit GWCTL_CSV zusaetzlich als CSV.</summary>
    public static int Schreiben(IEnumerable<Messung> messungen)
    {
        List<Messung> liste = messungen.ToList();
        int zeilen = Messwerte.Speicher().Schreiben(liste);
        string csv = Environment.GetEnvironmentVariable("GWCTL_CSV");
        if (!string.IsNullOrWhiteSpace(csv))
        {
            CsvSchreiben(liste);
        }
        return zeilen;
    }

    /// <summary>Haengt Messungen an die CSV (Kopfzeile wird einmal geschrieben).</summary>
    public static void CsvSchreiben(IEnumerable<Messung> messungen)
    {
        string pfad = CsvPfad;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pfad))!);
        bool neu = !File.Exists(pfad);
        using StreamWriter w = new StreamWriter(pfad, append: true, Encoding.UTF8);
        if (neu)
        {
            w.WriteLine("zeit;anlage;unit;funktion;start;anzahl;werte;fehler");
        }
        foreach (Messung m in messungen)
        {
            string werte = string.Join(",", m.Werte.Select(v => v.ToString(CultureInfo.InvariantCulture)));
            w.WriteLine(string.Join(";", new[]
            {
                m.Zeit.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                m.Anlage,
                m.Unit.ToString(CultureInfo.InvariantCulture),
                m.Funktion,
                m.Start.ToString(CultureInfo.InvariantCulture),
                m.Anzahl.ToString(CultureInfo.InvariantCulture),
                werte,
                m.Fehler ?? "",
            }));
        }
    }

    /// <summary>Aggregiert die Messwerte aus SQLite.</summary>
    public static List<StatistikWert> Statistik(string anlageFilter = null, int stunden = 24)
    {
        return Messwerte.Speicher().Statistik(anlageFilter, stunden);
    }
}
