// Anlagen-Status: merkt sich, welche Steuerung zuletzt erfolgreich antwortete,
// pausiert die Aufzeichnung nach mehreren Fehlversuchen und nimmt sie wieder auf,
// sobald das Geraet zurueckkommt.
//
// Ablage: JSON-Datei (Default: status.json neben der Messwert-Datenbank,
// ueberschreibbar per GWCTL_STATUS). Bewusst keine DB-Tabelle, damit SQLite und
// PostgreSQL identisch bleiben.
//
// Schluessel: "host:port/unit".
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace gwctl;

public class AnlageStatusEintrag
{
    public string Name { get; set; }
    public string Host { get; set; }
    public int Port { get; set; }
    public int Unit { get; set; }
    public string LetzterErfolg { get; set; }
    public string LetzterFehler { get; set; }
    public string LetzteMeldung { get; set; }
    public int Fehlversuche { get; set; }
    public bool Aufzeichnung { get; set; } = true;
    public string PausiertSeit { get; set; }
}

public static class AnlagenStatus
{
    private static readonly object Sperre = new();
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Nach so vielen Fehlversuchen in Folge wird die Aufzeichnung gestoppt.</summary>
    public static int PauseNach
    {
        get
        {
            string roh = Environment.GetEnvironmentVariable("GWCTL_PAUSE_NACH");
            return int.TryParse(roh, out int wert) && wert > 0 ? wert : 3;
        }
    }

    public static string Pfad
    {
        get
        {
            string gesetzt = Environment.GetEnvironmentVariable("GWCTL_STATUS");
            if (!string.IsNullOrWhiteSpace(gesetzt))
            {
                return gesetzt;
            }
            string db = Environment.GetEnvironmentVariable("GWCTL_DB") ?? "gwctl.db";
            return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(db))!, "status.json");
        }
    }

    private static string Schluessel(string host, int port, int unit) => $"{host}:{port}/{unit}";

    private static Dictionary<string, AnlageStatusEintrag> Laden()
    {
        try
        {
            if (!File.Exists(Pfad))
            {
                return new Dictionary<string, AnlageStatusEintrag>(StringComparer.OrdinalIgnoreCase);
            }
            Dictionary<string, AnlageStatusEintrag> daten =
                JsonSerializer.Deserialize<Dictionary<string, AnlageStatusEintrag>>(File.ReadAllText(Pfad), Json);
            return daten == null
                ? new Dictionary<string, AnlageStatusEintrag>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, AnlageStatusEintrag>(daten, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return new Dictionary<string, AnlageStatusEintrag>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static void Speichern(Dictionary<string, AnlageStatusEintrag> daten)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Pfad))!);
            string temp = Pfad + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(daten, Json));
            File.Move(temp, Pfad, overwrite: true);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Statusdatei nicht schreibbar ({Pfad}): {ex.Message}");
        }
    }

    /// <summary>Erfolgreicher Zugriff: Status auf "erreichbar", Aufzeichnung an.</summary>
    public static AnlageStatusEintrag Erfolg(Site site)
    {
        lock (Sperre)
        {
            Dictionary<string, AnlageStatusEintrag> daten = Laden();
            string k = Schluessel(site.Host, site.Port, site.Unit);
            bool warPausiert = daten.TryGetValue(k, out AnlageStatusEintrag alt) && !alt.Aufzeichnung;
            AnlageStatusEintrag eintrag = alt ?? new AnlageStatusEintrag
            {
                Name = site.Name,
                Host = site.Host,
                Port = site.Port,
                Unit = site.Unit,
            };
            eintrag.Name = site.Name;
            eintrag.LetzterErfolg = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            eintrag.Fehlversuche = 0;
            eintrag.Aufzeichnung = true;
            eintrag.PausiertSeit = null;
            daten[k] = eintrag;
            Speichern(daten);
            if (warPausiert)
            {
                Console.WriteLine($"Aufzeichnung wieder aktiv: {eintrag.Name} ({k})");
            }
            return eintrag;
        }
    }

    /// <summary>Fehlversuch: nach PauseNach Fehlern in Folge wird die Aufzeichnung gestoppt.</summary>
    public static AnlageStatusEintrag Fehler(Site site, string meldung)
    {
        lock (Sperre)
        {
            Dictionary<string, AnlageStatusEintrag> daten = Laden();
            string k = Schluessel(site.Host, site.Port, site.Unit);
            AnlageStatusEintrag eintrag = daten.TryGetValue(k, out AnlageStatusEintrag alt) ? alt : new AnlageStatusEintrag
            {
                Name = site.Name,
                Host = site.Host,
                Port = site.Port,
                Unit = site.Unit,
            };
            eintrag.Name = site.Name;
            eintrag.LetzterFehler = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            eintrag.LetzteMeldung = meldung;
            eintrag.Fehlversuche++;
            if (eintrag.Fehlversuche >= PauseNach && eintrag.Aufzeichnung)
            {
                eintrag.Aufzeichnung = false;
                eintrag.PausiertSeit = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                Console.WriteLine($"Aufzeichnung gestoppt: {eintrag.Name} ({k}) nach {eintrag.Fehlversuche} Fehlversuchen: {meldung}");
            }
            else if (!eintrag.Aufzeichnung)
            {
                // fehlgeschlagener Wiederverbindungsversuch: naechster Versuch in ProbeSekunden
                eintrag.PausiertSeit = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            }
            daten[k] = eintrag;
            Speichern(daten);
            return eintrag;
        }
    }

    /// <summary>Wartezeit, bis eine pausierte Anlage erneut angetastet wird.</summary>
    public static int ProbeSekunden
    {
        get
        {
            string roh = Environment.GetEnvironmentVariable("GWCTL_PROBE_SEKUNDEN");
            return int.TryParse(roh, out int wert) && wert > 0 ? wert : 300;
        }
    }

    /// <summary>
    /// true, wenn jetzt gelesen werden soll. <paramref name="nurProbe"/> ist true,
    /// wenn die Anlage pausiert ist und nur ein Wiederverbindungsversuch faellig ist
    /// (Erfolg nimmt die Aufzeichnung automatisch wieder auf).
    /// </summary>
    public static bool Versuchen(Site site, out bool nurProbe)
    {
        nurProbe = false;
        lock (Sperre)
        {
            Dictionary<string, AnlageStatusEintrag> daten = Laden();
            string k = Schluessel(site.Host, site.Port, site.Unit);
            if (!daten.TryGetValue(k, out AnlageStatusEintrag eintrag) || eintrag.Aufzeichnung)
            {
                return true;
            }
            if (DateTime.TryParse(eintrag.PausiertSeit, out DateTime seit) &&
                (DateTime.UtcNow - seit).TotalSeconds >= ProbeSekunden)
            {
                nurProbe = true;
                return true;
            }
            return false;
        }
    }

    /// <summary>true, wenn fuer diese Anlage weiter aufgezeichnet werden soll.</summary>
    public static bool Aufzeichnen(Site site) => Versuchen(site, out _);

    public static List<AnlageStatusEintrag> Alle()
    {
        lock (Sperre)
        {
            return Laden().Values.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    /// <summary>Setzt die Aufzeichnung fuer eine Anlage manuell (z. B. nach Reparatur).</summary>
    public static bool SetzeAufzeichnung(string host, int port, int unit, bool aktiv)
    {
        lock (Sperre)
        {
            Dictionary<string, AnlageStatusEintrag> daten = Laden();
            string k = Schluessel(host, port, unit);
            if (!daten.TryGetValue(k, out AnlageStatusEintrag eintrag))
            {
                return false;
            }
            eintrag.Aufzeichnung = aktiv;
            eintrag.Fehlversuche = 0;
            eintrag.PausiertSeit = aktiv ? null : eintrag.PausiertSeit;
            daten[k] = eintrag;
            Speichern(daten);
            return true;
        }
    }
}
