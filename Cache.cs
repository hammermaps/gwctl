// Kurzzeit-Cache fuer Modbus-Lesewerte.
//
// Zweck: Der Regler und das Gateway sind langsam (ein Lesevorgang dauert je nach
// Blockgroesse 60-900 ms). Mehrere Aufrufer (Web-UI, Watcher, PHP) fragen
// dieselben Register oft innerhalb von Sekunden - der Cache beantwortet das ohne
// neuen Buszugriff.
//
// Steuerung:
//   GWCTL_CACHE_TTL=<sekunden>   Standard 5, 0 = Cache aus
//   {"force": true} im Request   erzwingt einen frischen Abruf
//
// Schluessel: Anlage|Unit|Funktion|Start|Anzahl. Schreibzugriffe invalidieren
// alle Eintraege der betroffenen Anlage.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace gwctl;

public class CacheEintrag
{
    public ushort[] Werte { get; init; } = Array.Empty<ushort>();
    public bool[] Bits { get; init; }
    public DateTime Zeit { get; init; }
}

public static class MesswertCache
{
    private static readonly ConcurrentDictionary<string, CacheEintrag> Eintraege = new();

    public static int TtlSekunden
    {
        get
        {
            string roh = Environment.GetEnvironmentVariable("GWCTL_CACHE_TTL");
            return int.TryParse(roh, out int wert) && wert >= 0 ? wert : 5;
        }
    }

    public static bool Aktiv => TtlSekunden > 0;

    public static string Schluessel(string anlage, int unit, string fc, int start, int anzahl) =>
        $"{anlage}|{unit}|{fc}|{start}|{anzahl}";

    public static bool Versuche(string schluessel, out CacheEintrag eintrag, out double alterSekunden)
    {
        alterSekunden = 0;
        if (!Aktiv || !Eintraege.TryGetValue(schluessel, out eintrag))
        {
            eintrag = null;
            return false;
        }
        alterSekunden = (DateTime.UtcNow - eintrag.Zeit).TotalSeconds;
        if (alterSekunden <= TtlSekunden)
        {
            return true;
        }
        Eintraege.TryRemove(schluessel, out _);
        eintrag = null;
        return false;
    }

    public static void Merken(string schluessel, ushort[] werte, bool[] bits)
    {
        if (!Aktiv)
        {
            return;
        }
        Eintraege[schluessel] = new CacheEintrag
        {
            Werte = werte ?? Array.Empty<ushort>(),
            Bits = bits,
            Zeit = DateTime.UtcNow,
        };
    }

    /// <summary>Alle Eintraege einer Anlage verwerfen (nach einem Schreibzugriff).</summary>
    public static int Verwerfen(string anlage)
    {
        int anzahl = 0;
        foreach (string schluessel in new List<string>(Eintraege.Keys))
        {
            if (schluessel.StartsWith(anlage + "|", StringComparison.OrdinalIgnoreCase) &&
                Eintraege.TryRemove(schluessel, out _))
            {
                anzahl++;
            }
        }
        return anzahl;
    }

    public static int Leeren()
    {
        int anzahl = Eintraege.Count;
        Eintraege.Clear();
        return anzahl;
    }

    public static (int Eintraege, int Ttl, string[] Schluessel) Uebersicht()
    {
        return (Eintraege.Count, TtlSekunden, new List<string>(Eintraege.Keys).ToArray());
    }
}
