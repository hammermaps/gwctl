// Anlagenregister: mehrere Standorte mit Modbus-Zugang, optional Registerplan.
//
// Datei (Default: sites.json im Arbeitsverzeichnis, ueberschreibbar per
// GWCTL_SITES). Format:
//
// [
//   {
//     "name": "Haus Nord",
//     "host": "192.168.1.50",
//     "port": 502,
//     "unit": 1,
//     "aes": "Kundendienst",              // optional, experimentell
//     "register": [                        // optionaler Sammelplan
//       { "fc": "holding", "start": 0, "count": 6 },
//       { "fc": "input",   "start": 0, "count": 4 }
//     ]
//   }
// ]
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;

namespace gwctl;

public class SiteRegister
{
    public string Fc { get; set; } = "holding";
    public int Start { get; set; }
    public int Count { get; set; } = 4;
}

public class Site
{
    public string Name { get; set; }
    public string Host { get; set; }
    public int Port { get; set; } = 502;
    public int Unit { get; set; } = 1;
    public string Aes { get; set; }
    public List<SiteRegister> Register { get; set; } = new List<SiteRegister>();
}

public static class SiteRegistry
{
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string Pfad =>
        Environment.GetEnvironmentVariable("GWCTL_SITES") ?? "sites.json";

    public static List<Site> Laden()
    {
        string pfad = Pfad;
        if (!File.Exists(pfad))
        {
            throw new FileNotFoundException(
                $"Anlagenregister fehlt: {Path.GetFullPath(pfad)} (GWCTL_SITES setzen oder Datei anlegen)");
        }
        List<Site> liste = JsonSerializer.Deserialize<List<Site>>(File.ReadAllText(pfad), Json);
        if (liste == null)
        {
            throw new ArgumentException("Anlagenregister ist leer");
        }
        HashSet<string> namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Site s in liste)
        {
            if (string.IsNullOrWhiteSpace(s.Name) || string.IsNullOrWhiteSpace(s.Host))
            {
                throw new ArgumentException("jede Anlage braucht name und host");
            }
            // Der Name ist der Schluessel in API, Datenbank und Statistik - doppelt
            // vergeben wuerde er zwei Geraete ununterscheidbar machen.
            if (!namen.Add(s.Name.Trim()))
            {
                throw new ArgumentException($"Anlagenname '{s.Name}' ist doppelt vergeben");
            }
        }
        return liste;
    }

    /// <summary>Anlage über die IP des Gateways suchen; Unit/Port grenzen ein,
    /// wenn mehrere Anlagen dieselbe IP teilen (mehrere Regler an einem Gateway).</summary>
    public static Site FindenNachIp(string ip, int? port, int? unit)
    {
        List<Site> treffer = Laden()
            .Where(s => string.Equals(s.Host, ip, StringComparison.OrdinalIgnoreCase))
            .Where(s => port == null || s.Port == port)
            .Where(s => unit == null || s.Unit == unit)
            .ToList();

        if (treffer.Count == 1)
        {
            return treffer[0];
        }
        if (treffer.Count == 0)
        {
            string bekannt = string.Join(", ", Laden().Select(s => $"{s.Host}:{s.Port}/{s.Unit}"));
            throw new ArgumentException($"keine Anlage fuer ip '{ip}'" +
                (port != null ? $", port {port}" : "") + (unit != null ? $", unit {unit}" : "") +
                $"; bekannt: {bekannt}");
        }
        string kandidaten = string.Join(", ",
            treffer.Select(s => $"'{s.Name}' (port {s.Port}, unit {s.Unit})"));
        string hinweis = treffer.Select(s => s.Port).Distinct().Count() > 1
            ? "port und unit angeben"
            : "unit angeben";
        throw new ArgumentException($"ip '{ip}' ist nicht eindeutig - {hinweis}: {kandidaten}");
    }

    /// <summary>Anlage anlegen, falls (host,port,unit) noch nicht existiert.</summary>
    public static Site Anlegen(Site neu, string fc, int start, int count)
    {
        lock (Sperre)
        {
            List<Site> liste = Laden();
            Site vorhanden = liste.FirstOrDefault(s =>
                string.Equals(s.Host, neu.Host, StringComparison.OrdinalIgnoreCase) &&
                s.Port == neu.Port && s.Unit == neu.Unit);
            if (vorhanden != null)
            {
                return vorhanden;
            }
            neu.Register ??= new List<SiteRegister>();
            if (neu.Register.Count == 0 && count > 0)
            {
                neu.Register.Add(new SiteRegister { Fc = fc ?? "holding", Start = start, Count = count });
            }
            liste.Add(neu);
            File.WriteAllText(Pfad, JsonSerializer.Serialize(liste, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }));
            Console.WriteLine($"Anlage automatisch aufgenommen: {neu.Name} ({neu.Host}:{neu.Port}/{neu.Unit})");
            return neu;
        }
    }

    private static readonly object Sperre = new();

    public static Site Finden(string name)
    {
        foreach (Site s in Laden())
        {
            if (string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return s;
            }
        }
        throw new ArgumentException($"Anlage '{name}' nicht im Register");
    }
}
