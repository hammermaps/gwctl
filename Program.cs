// gwctl - SAM Gateway Konfigurator, Linux-Port
//
//   gwctl scan|info|read|write|ktc-info ...   Kommandozeile
//   gwctl serve ...                            JSON-Server fuer Fernkonfiguration
//
// Die Protokollklassen stammen aus dem decompilierten Original (GWconfig.exe),
// die Oberflaeche ist durch CLI bzw. HTTP/JSON ersetzt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using GWconfig.cls;

namespace gwctl;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Hilfe();
            return 1;
        }
        try
        {
            switch (args[0])
            {
                case "scan":
                    return Scan(args);
                case "info":
                    return Info(args);
                case "read":
                    return Read(args);
                case "write":
                    return Write(args);
                case "config":
                    return Config(args);
                case "collect":
                    return Collect(args);
                case "dump":
                    return Dump(args);
                case "retain":
                    return Retain(args);
                case "aggregate":
                    return Aggregate(args);
                case "tagesserie":
                    return Tagesserie(args);
                case "stats":
                    return Stats(args);
                case "modbus":
                    return Modbus(args);
                case "upload":
                    return Upload(args);
                case "selftest":
                    return Selbsttest();
                case "mkconfig":
                    return MkConfig(args);
                case "debug":
                    return Debug(args);
                case "ktc-info":
                    return KtcInfo(args);
                case "layout":
                    return Layout(args);
                case "serve":
                    return Serve(args);
                case "help":
                case "--help":
                case "-h":
                    Hilfe();
                    return 0;
                default:
                    Console.Error.WriteLine($"Unbekannter Befehl '{args[0]}'");
                    Hilfe();
                    return 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fehler: {ex.GetType().Name}: {ex.Message}");
            return 2;
        }
    }

    private static void Hilfe()
    {
        Console.WriteLine("gwctl - SAM Gateway Konfigurator");
        Console.WriteLine();
        Console.WriteLine("  Kommandozeile:");
        Console.WriteLine("    gwctl scan   [--timeout 3] [--broadcast 255.255.255.255]");
        Console.WriteLine("    gwctl info   --ip <adresse> [--mac aa:bb:..] [--port 4801] [--no-scan]");
        Console.WriteLine("    gwctl read   --ip <adresse> --user Admin --password <pw> --out <datei.ktc>");
        Console.WriteLine("    gwctl write  --ip <adresse> --in <datei.ktc> [--user Admin] [--password <pw>]");
        Console.WriteLine("    gwctl ktc-info --in <datei.ktc>");
        Console.WriteLine("    gwctl debug  --ip <adresse> [--seconds 20] [--types 14,15,17,18] [--out <datei.jsonl>]");
        Console.WriteLine("    gwctl config --ip <adresse> --password <pw> [--get] [--set gruppe.feld=wert ...] [--json] [--out <datei.ktc>]");
        Console.WriteLine("    gwctl mkconfig --out <datei.bin>     (Standardstruktur 2290 Byte, z. B. fuer den Mock)");
        Console.WriteLine("    gwctl selftest                       (Offline-Pruefungen ohne Geraet)");
        Console.WriteLine("    gwctl collect [--sites sites.json] [--db gwctl.db] [--csv out.csv] [--parallel 4]");
        Console.WriteLine("    gwctl stats [--site <name>] [--hours 24] [--db gwctl.db]");
        Console.WriteLine("    gwctl dump --ip <adresse> [--port 502] [--unit 22] [--holding 0:80,100:16] [--coils 0:16]");
        Console.WriteLine("    gwctl retain --days 365 [--db gwctl.db]     (alte Messwerte loeschen)");
        Console.WriteLine("    gwctl aggregate --days 30 [--db gwctl.db]   (Tagesaggregate bilden)");
        Console.WriteLine("    gwctl tagesserie [--site <name>] [--days 30]");
        Console.WriteLine("    gwctl modbus --ip <adresse> [--port 502] [--unit 1] [--fc holding] [--start 0] [--count 4] [--set 5=123]");
        Console.WriteLine("                 [--aes <pw>] [--aes-iv <hex>] [--aes-mode ecb|cbc] [--aes-probe]");
        Console.WriteLine("    gwctl upload --ip <adresse> --in <datei> [--remote firmware.B56] [--port 21] [--user ftp] [--password ftp]");
        Console.WriteLine();
        Console.WriteLine("  Server-Modus (JSON-API, z. B. fuer PHP):");
        Console.WriteLine("    gwctl serve  [--bind +] [--port 8080] [--token <geheim>] [--parallel 4]");
        Console.WriteLine();
        Console.WriteLine("  Ports: UDP 4800 (Suche), TCP 4801 (Session)");
        Console.WriteLine("  Scan faellt bei Bedarf automatisch auf TCP-Direktverbindung zurueck (--no-scan erzwingt sie).");
    }

    private static string Arg(string[] args, string name, string fallback = null)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name)
            {
                return args[i + 1];
            }
        }
        return fallback;
    }

    private static bool HatSchalter(string[] args, string name) => args.Contains(name);

    private static DeviceRequest Anfrage(string[] args)
    {
        return new DeviceRequest
        {
            Ip = Arg(args, "--ip") ?? throw new ArgumentException("--ip fehlt"),
            Port = int.Parse(Arg(args, "--port", Gateway.PortTcp.ToString())),
            Mac = Arg(args, "--mac"),
            User = Arg(args, "--user", "Admin"),
            Password = Arg(args, "--password", ""),
            NoScan = HatSchalter(args, "--no-scan"),
        };
    }

    // ---------------------------------------------------------------- scan

    private static int Scan(string[] args)
    {
        int timeout = int.Parse(Arg(args, "--timeout", "3"));
        string broadcast = Arg(args, "--broadcast", "255.255.255.255");
        Console.WriteLine($"Scan an {broadcast}:{Gateway.PortUdp}, warte {timeout}s ...");
        List<DeviceInfo> geraete = Gateway.Scan(timeout, broadcast);
        foreach (DeviceInfo g in geraete)
        {
            Console.WriteLine($"  {g.Mac}  Typ {g.Type}  FW {g.Firmware}  HW {g.Hardware}  " +
                              $"IP {g.Ip}  Name '{g.Name}'  LoginHazard 0x{g.LoginHazard:x4}");
        }
        Console.WriteLine($"{geraete.Count} Gerät(e) gefunden");
        return geraete.Count > 0 ? 0 : 3;
    }

    // ---------------------------------------------------------------- info

    private static int Info(string[] args)
    {
        DeviceInfo g = Gateway.Probe(Anfrage(args));
        Console.WriteLine($"MAC         : {g.Mac}");
        Console.WriteLine($"Typ         : {g.Type}");
        Console.WriteLine($"Firmware    : {g.Firmware}");
        Console.WriteLine($"Hardware    : {g.Hardware}");
        Console.WriteLine($"Name        : {g.Name}");
        Console.WriteLine($"Adresse     : {g.Ip}:{g.Port}");
        Console.WriteLine($"Login-Hazard: 0x{g.LoginHazard:x4}");
        Console.WriteLine($"Quelle      : {g.Source}");
        return 0;
    }

    // ---------------------------------------------------------------- config

    private static int Config(string[] args)
    {
        DeviceRequest anfrage = Anfrage(args);
        List<string> setzer = new List<string>();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--set")
            {
                setzer.Add(args[i + 1]);
            }
        }
        bool alsJson = HatSchalter(args, "--json");
        string ausgabe = Arg(args, "--out");

        if (setzer.Count == 0)
        {
            (byte[] rahmen, GWconfig.cls.GatewayConfigurationGgw cfg, string fehler) = Gateway.ReadConfigModel(anfrage);
            Console.WriteLine($"Rahmen: {rahmen.Length} Byte" + (cfg == null ? $"  ({fehler})" : ""));
            if (cfg == null)
            {
                return 5;
            }
            string json = ConfigModel.Lesen(cfg).ToJsonString(new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            });
            Console.WriteLine(json);
            if (ausgabe != null)
            {
                System.IO.File.WriteAllBytes(ausgabe, Gateway.ToKtc(rahmen));
                Console.WriteLine($"gespeichert: {ausgabe}");
            }
            return 0;
        }

        System.Text.Json.Nodes.JsonObject felder = new System.Text.Json.Nodes.JsonObject();
        foreach (string eintrag in setzer)
        {
            int gleich = eintrag.IndexOf('=');
            if (gleich <= 0)
            {
                throw new ArgumentException($"--set erwartet gruppe.feld=wert, bekommen: {eintrag}");
            }
            string[] pfad = eintrag[..gleich].Split('.');
            if (pfad.Length != 2)
            {
                throw new ArgumentException($"--set erwartet gruppe.feld=wert, bekommen: {eintrag[..gleich]}");
            }
            string wert = eintrag[(gleich + 1)..];
            if (felder[pfad[0]] is not System.Text.Json.Nodes.JsonObject gruppe)
            {
                gruppe = new System.Text.Json.Nodes.JsonObject();
                felder[pfad[0]] = gruppe;
            }
            gruppe[pfad[1]] = Wert(wert);
        }

        byte[] neu = Gateway.WriteConfigModel(anfrage, felder);
        Console.WriteLine($"geschrieben: {neu.Length} Byte Rahmen");
        if (alsJson)
        {
            Console.WriteLine(felder.ToJsonString());
        }
        if (ausgabe != null)
        {
            System.IO.File.WriteAllBytes(ausgabe, Gateway.ToKtc(neu));
            Console.WriteLine($"gespeichert: {ausgabe}");
        }
        return 0;
    }

    private static System.Text.Json.Nodes.JsonNode Wert(string text)
    {
        if (bool.TryParse(text, out bool b))
        {
            return System.Text.Json.Nodes.JsonValue.Create(b);
        }
        // Zahlen nur bei eindeutigem Muster: kurze Ganzzahl oder Dezimalzahl mit Punkt.
        // Telefonnummern ("+49151...") duerfen nicht als Zahl enden.
        if (text.Length <= 9 && int.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign,
                                             System.Globalization.CultureInfo.InvariantCulture, out int i))
        {
            return System.Text.Json.Nodes.JsonValue.Create(i);
        }
        if (text.Contains('.') && text.Length <= 12 &&
            double.TryParse(text, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double d))
        {
            return System.Text.Json.Nodes.JsonValue.Create(d);
        }
        if (text.StartsWith("[") && text.EndsWith("]"))
        {
            return System.Text.Json.Nodes.JsonNode.Parse(text);
        }
        return System.Text.Json.Nodes.JsonValue.Create(text);
    }

    private static int MkConfig(string[] args)
    {
        string ziel = Arg(args, "--out") ?? "config_default.bin";
        // Rahmen() braucht einen 12-Byte-Kopf; fuer eine neue Datei selbst bauen:
        GWconfig.cls.GatewayConfigurationGgw cfg = ConfigModel.Standard();
        byte[] nutz = cfg.Serialize();
        byte[] kopf = new byte[12];
        System.Text.Encoding.ASCII.GetBytes("KTWM").CopyTo(kopf, 0);
        kopf[4] = 0x31;
        kopf[5] = (byte)'K';
        byte[] datei = new byte[12 + nutz.Length + 1];
        kopf.CopyTo(datei, 0);
        nutz.CopyTo(datei, 12);
        datei[^1] = 0x55;
        System.IO.File.WriteAllBytes(ziel, datei);
        Console.WriteLine($"{ziel}: {datei.Length} Byte (Kopf 12 + Struktur {nutz.Length} + Ende)");
        return 0;
    }

    // ---------------------------------------------------------------- collect

    private static int Collect(string[] args)
    {
        string sites = Arg(args, "--sites");
        if (sites != null) Environment.SetEnvironmentVariable("GWCTL_SITES", sites);
        SetDb(args);
        string csv = Arg(args, "--csv");
        if (csv != null) Environment.SetEnvironmentVariable("GWCTL_CSV", csv);
        int parallel = int.Parse(Arg(args, "--parallel", "4"));

        List<Site> anlagen = SiteRegistry.Laden();
        List<Messung> messungen = Collector.Sammeln(anlagen, parallel);
        int zeilen = Collector.Schreiben(messungen);

        int tageAggregat = int.Parse(Arg(args, "--aggregate", Environment.GetEnvironmentVariable("GWCTL_AGGREGATE") ?? "0"));
        if (tageAggregat > 0)
        {
            int verdichtet = Messwerte.Speicher().Aggregieren(tageAggregat);
            Console.WriteLine($"Tagesaggregate aktualisiert: {verdichtet} Zeilen (letzte {tageAggregat} Tage)");
        }
        int tageLoeschen = int.Parse(Arg(args, "--retention", Environment.GetEnvironmentVariable("GWCTL_RETENTION_DAYS") ?? "0"));
        if (tageLoeschen > 0)
        {
            int geloescht = Messwerte.Speicher().Aufraeumen(tageLoeschen);
            Console.WriteLine($"Aufgeraeumt: {geloescht} Messwerte aelter als {tageLoeschen} Tage");
        }

        foreach (IGrouping<string, Messung> gruppe in messungen.GroupBy(m => m.Anlage))
        {
            int ok = gruppe.Count(m => m.Fehler == null);
            Console.WriteLine($"{gruppe.Key,-24} {ok}/{gruppe.Count()} Lesevorgaenge ok");
            foreach (Messung m in gruppe.Where(x => x.Fehler != null))
            {
                Console.WriteLine($"   {m.Funktion}@{m.Start}: {m.Fehler}");
            }
        }
        Console.WriteLine($"{zeilen} Werte in {Collector.DbPfad}" +
                          (csv != null ? $", zusaetzlich CSV {System.IO.Path.GetFullPath(Collector.CsvPfad)}" : ""));
        return messungen.All(m => m.Fehler == null) ? 0 : 8;
    }

    /// <summary>--db setzt immer SQLite; ohne --db entscheidet die Umgebung.</summary>
    private static void SetDb(string[] args)
    {
        string db = Arg(args, "--db");
        if (db == null)
        {
            return;
        }
        if (Environment.GetEnvironmentVariable("GWCTL_STORE") is string modus && modus is not "sqlite")
        {
            Console.WriteLine($"Hinweis: --db erzwingt SQLite (GWCTL_STORE={modus} ignoriert)");
        }
        Environment.SetEnvironmentVariable("GWCTL_STORE", "sqlite");
        Environment.SetEnvironmentVariable("GWCTL_DB", db);
    }

    /// <summary>Alle Werte einer Unit auslesen: Holding-Bloecke plus Coils.</summary>
    private static int Dump(string[] args)
    {
        string ip = Arg(args, "--ip") ?? throw new ArgumentException("--ip fehlt");
        int port = int.Parse(Arg(args, "--port", "502"));
        int unit = int.Parse(Arg(args, "--unit", "1"));
        string holding = Arg(args, "--holding", "0:80");
        string coils = Arg(args, "--coils", "0:16");
        string aes = Arg(args, "--aes");

        using ModbusClient client = new ModbusClient(ip, port, aes);
        Console.WriteLine($"Dump {ip}:{port} Unit {unit}  Holding {holding}  Coils {coils}");
        int fehler = 0;
        foreach (string block in holding.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] teile = block.Split(':');
            int start = int.Parse(teile[0]);
            int anzahl = teile.Length > 1 ? int.Parse(teile[1]) : 1;
            ModbusAntwort a = client.Lesen("holding", unit, start, anzahl);
            if (a.Ausnahme != 0)
            {
                Console.WriteLine($"  Holding {start}..{start + anzahl - 1}: {a.AusnahmeText}");
                fehler++;
                continue;
            }
            for (int i = 0; i < a.Werte.Length; i++)
            {
                ushort w = a.Werte[i];
                int signiert = w > 0x7FFF ? w - 0x10000 : w;
                string marke = w == 0x7FFF ? "  nicht belegt" : w == 0xD903 ? "  Platzhalter" : "";
                Console.WriteLine($"  {start + i,4}  0x{start + i:X4}  {w,6}  0x{w:X4}  {signiert,7}{marke}");
            }
        }

        if (!string.IsNullOrWhiteSpace(coils))
        {
            foreach (string block in coils.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] teile = block.Split(':');
                int start = int.Parse(teile[0]);
                int anzahl = teile.Length > 1 ? int.Parse(teile[1]) : 1;
                ModbusAntwort a = client.Lesen("coils", unit, start, anzahl);
                if (a.Ausnahme != 0)
                {
                    Console.WriteLine($"  Coils {start}..{start + anzahl - 1}: {a.AusnahmeText}");
                    fehler++;
                    continue;
                }
                Console.WriteLine("  Coils: " + string.Join(", ",
                    a.Bits.Select((b, i) => $"{start + i}={(b ? 1 : 0)}")));
                int gesetzt = a.Bits.Count(b => b);
                Console.WriteLine($"  {a.Bits.Length} Coils gelesen, davon {gesetzt} gesetzt");
            }
        }
        return fehler == 0 ? 0 : 7;
    }

    private static int Retain(string[] args)
    {
        SetDb(args);
        int tage = int.Parse(Arg(args, "--days", "365"));
        int geloescht = Messwerte.Speicher().Aufraeumen(tage);
        Console.WriteLine($"{geloescht} Messwerte aelter als {tage} Tage geloescht ({Messwerte.Speicher().Beschreibung})");
        return 0;
    }

    private static int Aggregate(string[] args)
    {
        SetDb(args);
        int tage = int.Parse(Arg(args, "--days", "30"));
        int zeilen = Messwerte.Speicher().Aggregieren(tage);
        Console.WriteLine($"{zeilen} Tagesaggregate ueber {tage} Tage geschrieben ({Messwerte.Speicher().Beschreibung})");
        return 0;
    }

    private static int Tagesserie(string[] args)
    {
        SetDb(args);
        string site = Arg(args, "--site");
        int tage = int.Parse(Arg(args, "--days", "30"));
        List<TagesWert> liste = Messwerte.Speicher().Tageswerte(site, tage);
        Console.WriteLine($"{"Tag",-12} {"Anlage",-22} {"FC",-8} {"Reg",5} {"n",6} {"min",10} {"max",10} {"mittel",10}");
        foreach (TagesWert t in liste)
        {
            Console.WriteLine($"{t.Tag,-12} {t.Anlage,-22} {t.Funktion,-8} {t.Register,5} {t.Anzahl,6} " +
                              $"{t.Min,10:0.##} {t.Max,10:0.##} {t.Mittel,10:0.##}");
        }
        return 0;
    }

    private static int Stats(string[] args)
    {
        SetDb(args);
        string site = Arg(args, "--site");
        int stunden = int.Parse(Arg(args, "--hours", "24"));
        List<StatistikWert> liste = Collector.Statistik(site, stunden);
        Console.WriteLine($"{"Anlage",-24} {"FC",-8} {"Reg",5} {"n",5} {"min",10} {"max",10} {"mittel",10} {"letzter",10}");
        foreach (StatistikWert s in liste)
        {
            Console.WriteLine($"{s.Anlage,-24} {s.Funktion,-8} {s.Register,5} {s.Anzahl,5} " +
                              $"{s.Min,10:0.##} {s.Max,10:0.##} {s.Mittel,10:0.##} {s.Letzter,10:0.##}");
        }
        return 0;
    }

    // ---------------------------------------------------------------- modbus

    private static int Modbus(string[] args)
    {
        string ip = Arg(args, "--ip") ?? throw new ArgumentException("--ip fehlt");
        int port = int.Parse(Arg(args, "--port", "502"));
        int unit = int.Parse(Arg(args, "--unit", "1"));
        string fc = Arg(args, "--fc", "holding");
        int start = int.Parse(Arg(args, "--start", "0"));
        int anzahl = int.Parse(Arg(args, "--count", "4"));
        string aes = Arg(args, "--aes");
        string aesIv = Arg(args, "--aes-iv");
        string aesModus = Arg(args, "--aes-mode");
        string set = Arg(args, "--set");
        GWconfig.comm.DeviceConnectionSession.LoginNbo = args.Contains("--nbo");
        GWconfig.comm.DeviceConnectionSession.LoginPlain = args.Contains("--plain");

        if (args.Contains("--aes-probe"))
        {
            return AesProbe(ip, port, unit, fc, start, anzahl, aes ?? "Kundendienst", aesIv);
        }

        using ModbusClient client = new ModbusClient(ip, port, aes, 5000, aesIv, aesModus);
        Console.WriteLine($"Modbus-TCP {ip}:{port}  Unit {unit}  " +
                          (client.Verschluesselt ? $"AES-{(aesIv == null && aesModus != "cbc" ? "ECB" : "CBC")} (experimentell)" : "Klartext"));

        if (set != null)
        {
            string[] teile = set.Split('=');
            if (teile.Length != 2)
            {
                throw new ArgumentException("--set erwartet adresse=wert");
            }
            int adresse = int.Parse(teile[0]);
            ushort wert = ushort.Parse(teile[1]);
            ModbusAntwort a = client.SchreibenEinzel(unit, adresse, wert);
            Console.WriteLine($"FC6 {adresse} = {wert}: {a.AusnahmeText}");
            return a.Ausnahme == 0 ? 0 : 7;
        }

        ModbusAntwort antwort = client.Lesen(fc, unit, start, anzahl);
        if (antwort.Ausnahme != 0)
        {
            Console.WriteLine($"Fehler: {antwort.AusnahmeText} (Code {antwort.Ausnahme})");
            return 7;
        }
        if (antwort.Bits.Length > 0)
        {
            for (int i = 0; i < antwort.Bits.Length; i++)
            {
                Console.WriteLine($"  Bit {start + i,5}: {(antwort.Bits[i] ? 1 : 0)}");
            }
            return 0;
        }
        for (int i = 0; i < antwort.Werte.Length; i++)
        {
            Console.WriteLine($"  Register {start + i,5}: {antwort.Werte[i],6}   (0x{antwort.Werte[i]:X4})");
        }
        return 0;
    }

    /// <summary>Probiert die belegten AES-Varianten durch und zeigt, welche eine
    /// plausible Modbus-Antwort liefert. Nur fuer Diagnose am echten Geraet.</summary>
    private static int AesProbe(string ip, int port, int unit, string fc, int start, int anzahl,
                                string passwort, string initKeyHex)
    {
        var varianten = new List<(string Name, string Iv, string Modus)>
        {
            ("ECB, Key=SHA256(Passwort)", null, "ecb"),
            ("CBC, IV=0", null, "cbc"),
        };
        if (!string.IsNullOrWhiteSpace(initKeyHex))
        {
            varianten.Add(("CBC, IV=InitKey[0..16]", initKeyHex, "cbc"));
        }
        varianten.Add(("Klartext (kein AES)", "", null));

        Console.WriteLine($"AES-Probe {ip}:{port} Unit {unit} FC {fc} {start}..+{anzahl}");
        foreach ((string name, string iv, string modus) in varianten)
        {
            try
            {
                using ModbusClient client = new ModbusClient(ip, port, string.IsNullOrEmpty(modus) ? null : passwort, 4000, iv, modus);
                ModbusAntwort a = client.Lesen(fc, unit, start, anzahl);
                string ergebnis = a.Ausnahme != 0
                    ? $"Exception {a.Ausnahme} ({a.AusnahmeText})"
                    : $"OK, {a.Werte.Length} Werte: {string.Join(", ", a.Werte.Take(4))}";
                Console.WriteLine($"  {name,-30} -> {ergebnis}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  {name,-30} -> {ex.GetType().Name}: {ex.Message}");
            }
        }
        return 0;
    }

    // ---------------------------------------------------------------- upload

    private static int Upload(string[] args)
    {
        string ip = Arg(args, "--ip") ?? throw new ArgumentException("--ip fehlt");
        string quelle = Arg(args, "--in") ?? throw new ArgumentException("--in fehlt");
        string remote = Arg(args, "--remote", "firmware.B56");
        int port = int.Parse(Arg(args, "--port", "21"));
        string user = Arg(args, "--user", "ftp");
        string passwort = Arg(args, "--password", "ftp");

        byte[] daten = System.IO.File.ReadAllBytes(quelle);
        string ziel = $"ftp://{ip}:{port}/{remote.TrimStart('/')}";
        FtpWebRequest anfrage = (FtpWebRequest)WebRequest.Create(ziel);
        anfrage.Method = WebRequestMethods.Ftp.UploadFile;
        anfrage.Credentials = new NetworkCredential(user, passwort);
        anfrage.UseBinary = true;
        anfrage.UsePassive = true;
        anfrage.KeepAlive = false;
        anfrage.Timeout = 30000;

        Console.WriteLine($"Upload {quelle} ({daten.Length} Byte) -> {ziel}");
        using (System.IO.Stream strom = anfrage.GetRequestStream())
        {
            strom.Write(daten, 0, daten.Length);
        }
        using FtpWebResponse antwort = (FtpWebResponse)anfrage.GetResponse();
        Console.WriteLine($"Status: {(int)antwort.StatusCode} {antwort.StatusDescription}".Trim());
        return antwort.StatusCode == FtpStatusCode.ClosingData ? 0 : 6;
    }

    // ---------------------------------------------------------------- selftest

    private static int Selbsttest()
    {
        int anzahlFehler = 0;
        void Pruefe(string name, bool ok, string detail = "")
        {
            Console.WriteLine($"{(ok ? "ok  " : "FEHL")}  {name}{(detail.Length > 0 ? "  (" + detail + ")" : "")}");
            if (!ok) anzahlFehler++;
        }

        // 1) Standardstruktur: Groesse und Rahmen
        GWconfig.cls.GatewayConfigurationGgw cfg = ConfigModel.Standard();
        byte[] nutz = cfg.Serialize();
        Pruefe("Standardstruktur 2290 Byte", nutz.Length == ConfigModel.StrukturGroesse, $"{nutz.Length}");

        byte[] kopf = new byte[12];
        System.Text.Encoding.ASCII.GetBytes("KTWM").CopyTo(kopf, 0);
        kopf[4] = 0x31;
        kopf[5] = (byte)'K';
        byte[] rahmen = new byte[12 + nutz.Length + 1];
        kopf.CopyTo(rahmen, 0);
        nutz.CopyTo(rahmen, 12);
        rahmen[^1] = 0x55;
        Pruefe("Rahmen 2303 Byte mit 0x55", rahmen.Length == 2303 && rahmen[^1] == 0x55, $"{rahmen.Length}");

        // 2) Parsen und Felder lesen
        Pruefe("Rahmen parsebar", ConfigModel.TryParse(rahmen, out GWconfig.cls.GatewayConfigurationGgw gelesen, out string fehler), fehler ?? "");
        System.Text.Json.Nodes.JsonObject felder = ConfigModel.Lesen(gelesen);
        Pruefe("Portal-Domain gelesen", (string)felder["portal"]["domain1"] == "device.sam-digital.net");
        Pruefe("Push-Intervalle gelesen", felder["portal"]["pushIntervalle"].AsArray().Count == 4);
        Pruefe("UART 8N1", (bool)felder["experte"]["rs232Datenbits"] && (int)felder["experte"]["rs232Stoppbits"] == 1);

        // 3) Schreiben: Felder anwenden, Unbekanntes ignorieren
        System.Text.Json.Nodes.JsonObject neu = System.Text.Json.Nodes.JsonNode.Parse(
            "{\"lan\":{\"statisch\":true,\"ip\":\"192.168.5.10\"},\"geraet\":{\"typ\":5015,\"name\":\"Test\"}," +
            "\"portal\":{\"pushIntervalle\":[0,2,30,1440]},\"mbus\":{\"aktiv\":true,\"wmzAdressen\":[5,255,255]}}").AsObject();
        List<string> gesetzt = ConfigModel.Schreiben(gelesen, neu);
        Pruefe("6 Felder geschrieben", gesetzt.Count == 6, string.Join(",", gesetzt));
        Pruefe("LAN-Flag gesetzt", gelesen.IsEthernetStaticIp);
        Pruefe("M-Bus-Flag gesetzt", gelesen.GetOptionFlag2(GWconfig.cls.GatewayConfigurationGgw.OptionFlags2Type.MinibusActive));
        Pruefe("Push-Intervall 2 = 30", gelesen.PortalPushIntervals[2] == 30);

        // 4) Serde-Runde: neu serialisieren und erneut lesen
        byte[] rahmen2 = ConfigModel.Rahmen(rahmen, gelesen);
        Pruefe("Rahmen nach Schreiben 2303 Byte", rahmen2.Length == 2303);
        ConfigModel.TryParse(rahmen2, out GWconfig.cls.GatewayConfigurationGgw wieder, out string f2);
        Pruefe("Rueckleseprobe LAN-IP", wieder.EthernetIpAddress.ToString() == "192.168.5.10");
        Pruefe("Rueckleseprobe M-Bus-Zaehler", wieder.WmzAddress[0] == 5);

        // 5) .ktc-Dateiformat
        byte[] ktc = Gateway.ToKtc(rahmen2);
        Pruefe("ktc 3 Byte Vorspann", ktc.Length == rahmen2.Length + 3 && ktc[0] == 1, $"{ktc.Length}");

        // 6) Falsche Groesse wird abgelehnt (77-Byte-Mock)
        byte[] kurz = new byte[77];
        System.Text.Encoding.ASCII.GetBytes("KTWM1K").CopyTo(kurz, 0);
        kurz[^1] = 0x55;
        Pruefe("kurzer Rahmen abgelehnt", !ConfigModel.TryParse(kurz, out _, out _));

        // 7) Zahlenerkennung der CLI (Telefonnummer bleibt Text)
        Pruefe("Telefonnummer kein Double",
            Wert("+4915100000000").GetValueKind() == System.Text.Json.JsonValueKind.String);
        Pruefe("Port wird Zahl", Wert("1502").GetValueKind() == System.Text.Json.JsonValueKind.Number);

        Console.WriteLine();
        Console.WriteLine(anzahlFehler == 0 ? "Selbsttest bestanden" : $"{anzahlFehler} Pruefung(en) fehlgeschlagen");
        return anzahlFehler == 0 ? 0 : 1;
    }

    // ---------------------------------------------------------------- debug

    private static int Debug(string[] args)
    {
        int sekunden = int.Parse(Arg(args, "--seconds", "20"));
        string typFilter = Arg(args, "--types");
        string ausgabe = Arg(args, "--out");
        HashSet<int> erlaubt = typFilter == null
            ? null
            : new HashSet<int>(typFilter.Split(',').Select(t => int.Parse(t.Trim())));

        Console.WriteLine($"Debug-Abo an {Arg(args, "--ip")}, {sekunden}s" +
                          (typFilter == null ? " (alle Kategorien)" : $" (Typen {typFilter})"));
        int empfangen;
        List<DebugFrame> liste = Gateway.WatchDebug(
            Anfrage(args), sekunden,
            e => erlaubt == null || erlaubt.Contains(e.Typ),
            out empfangen);

        foreach (DebugFrame e in liste)
        {
            string ziel = e.Ip == null ? "" : $" {e.Ip}:{e.Port}";
            string daten = e.Daten.Length == 0 ? "" : $"  [{e.Daten.Length} B]";
            string rahmen = e.RahmenArt == null ? "" : $"  -> {e.RahmenArt}";
            Console.WriteLine($"[{e.Nummer,6}] {e.TypName,-14}{ziel}  P1={e.P1} P2={e.P2} P3={e.P3}" +
                              $"  {e.Beschreibung}{daten}{rahmen}");
            if (e.Daten.Length > 0 && (e.Typ == 17 || e.Typ == 18))
            {
                Console.WriteLine("        " + BitConverter.ToString(e.Daten).Replace("-", " "));
            }
        }
        Console.WriteLine($"{empfangen} Telegramm(e) empfangen, {liste.Count} nach Filter");

        if (ausgabe != null)
        {
            using System.IO.StreamWriter w = new System.IO.StreamWriter(ausgabe);
            foreach (DebugFrame e in liste)
            {
                w.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                {
                    nummer = e.Nummer, typ = e.Typ, typName = e.TypName,
                    zeit = e.Zeit, ip = e.Ip, port = e.Port,
                    p1 = e.P1, p2 = e.P2, p3 = e.P3,
                    beschreibung = e.Beschreibung,
                    daten = Convert.ToHexString(e.Daten),
                }));
            }
            Console.WriteLine($"geschrieben: {ausgabe}");
        }
        return empfangen > 0 ? 0 : 4;
    }

    // ---------------------------------------------------------------- read

    private static int Read(string[] args)
    {
        string ziel = Arg(args, "--out") ?? $"config_{DateTime.Now:yyyyMMdd-HHmmss}.ktc";
        byte[] rahmen = Gateway.ReadConfig(Anfrage(args));
        Console.WriteLine($"Konfiguration empfangen: {rahmen.Length} Byte");
        System.IO.File.WriteAllBytes(ziel, Gateway.ToKtc(rahmen));
        Console.WriteLine($"gespeichert: {ziel}");
        return 0;
    }

    // ---------------------------------------------------------------- write

    private static int Write(string[] args)
    {
        string quelle = Arg(args, "--in") ?? throw new ArgumentException("--in fehlt");
        GwConfigFile datei = new GwConfigFile(quelle);
        if (!datei.load())
        {
            throw new Exception($"'{quelle}' nicht lesbar");
        }
        Console.WriteLine($"Datei geladen: verschlüsselt={datei.IsCrypted}, gehashter Schlüssel={datei.IsHashedPassword}");
        Gateway.WriteConfig(Anfrage(args), datei.Nutzdaten);
        Console.WriteLine("Quittung erhalten, Konfiguration geschrieben");
        return 0;
    }

    // ---------------------------------------------------------------- ktc

    private static int KtcInfo(string[] args)
    {
        string quelle = Arg(args, "--in") ?? throw new ArgumentException("--in fehlt");
        GwConfigFile datei = new GwConfigFile(quelle);
        if (!datei.load())
        {
            Console.Error.WriteLine("Datei nicht lesbar");
            return 4;
        }
        byte[] nutz = datei.Nutzdaten;
        Console.WriteLine($"Datei       : {quelle} ({new System.IO.FileInfo(quelle).Length} Byte)");
        Console.WriteLine($"verschlüsselt: {datei.IsCrypted}, gehashter Schlüssel: {datei.IsHashedPassword}");
        Console.WriteLine($"Kopf        : {System.Text.Encoding.ASCII.GetString(nutz, 0, 4)}  Version 0x{nutz[4]:x2}  " +
                          $"Typ '{(char)nutz[5]}'  MAC " +
                          string.Join(':', nutz.Skip(6).Take(6).Select(b => b.ToString("x2"))));
        Console.WriteLine($"Nutzdaten   : {nutz.Length - 13} Byte");
        return 0;
    }

    // ---------------------------------------------------------------- layout

    /// <summary>Gibt den Aufbau der Konfigurationsstruktur aus (Felder, Offsets, Eigenschaften).</summary>
    private static int Layout(string[] args)
    {
        foreach (Type kandidat in new[] { typeof(GatewayConfiguration), typeof(GatewayConfigurationGgw),
                     typeof(GatewayConfigurationDfue), typeof(GatewayConfigurationSamio) })
        {
            Console.WriteLine($"{kandidat.Name,-30} {Marshal.SizeOf(kandidat),6} Byte");
        }
        Console.WriteLine();

        string klasse = args.Length > 1 ? args[1] : "Ggw";
        Type gewaehlt = klasse.ToLowerInvariant() switch
        {
            "dfue" => typeof(GatewayConfigurationDfue),
            "samio" => typeof(GatewayConfigurationSamio),
            "basis" => typeof(GatewayConfiguration),
            _ => typeof(GatewayConfigurationGgw),
        };

        Type typ = gewaehlt;
        object inst = Activator.CreateInstance(typ);
        Console.WriteLine($"# {typ.Name}  Groesse={Marshal.SizeOf(typ)} Byte");
        Console.WriteLine("offset size name");
        foreach (var eintrag in typ
                     .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                     .Select(f => new { f, off = (int)Marshal.OffsetOf(typ, f.Name) })
                     .OrderBy(x => x.off))
        {
            int groesse = x0(eintrag.f.FieldType, eintrag.f.GetValue(inst));
            Console.WriteLine($"{eintrag.off,4} {groesse,4} {eintrag.f.Name}");
        }
        Console.WriteLine();
        Console.WriteLine("public properties (Name : Typ = Wert)");
        foreach (PropertyInfo p in typ.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                     .OrderBy(p => p.Name))
        {
            if (p.GetIndexParameters().Length > 0) continue;
            object wert;
            try { wert = p.GetValue(inst); } catch { wert = "<Fehler>"; }
            Console.WriteLine($"{p.Name} : {p.PropertyType.Name} = {Zeige(p.PropertyType, wert)}");
        }
        return 0;
    }

    private static int x0(Type t, object wert)
    {
        if (t == typeof(byte[]) && wert is byte[] b) return b.Length;
        if (t == typeof(char[]) && wert is char[] c) return c.Length * 2;
        try { return Marshal.SizeOf(t); } catch { return 0; }
    }

    private static string Zeige(Type t, object wert)
    {
        if (wert == null) return "null";
        if (t.IsEnum) return $"{wert} ({(int)wert})";
        if (t == typeof(byte[])) return Convert.ToHexString((byte[])wert);
        if (wert is Array a) return string.Join(",", a.Cast<object>());
        return wert.ToString();
    }

    // ---------------------------------------------------------------- serve

    private static int Serve(string[] args)
    {
        // Reihenfolge: Kommandozeile vor Umgebungsvariable vor Standardwert.
        // Die Umgebungsvariablen sind fuer den systemd-Betrieb gedacht
        // (EnvironmentFile=/etc/gwctl/gwctl.env).
        ServerOptionen optionen = new ServerOptionen
        {
            Bind = Arg(args, "--bind", Umgebung("GWCTL_BIND") ?? "+"),
            Port = int.Parse(Arg(args, "--port", Umgebung("GWCTL_PORT") ?? "8080")),
            Token = Arg(args, "--token", Umgebung("GWCTL_TOKEN")),
            Parallel = int.Parse(Arg(args, "--parallel", Umgebung("GWCTL_PARALLEL") ?? "4")),
            ScanTimeout = int.Parse(Arg(args, "--scan-timeout", Umgebung("GWCTL_SCAN_TIMEOUT") ?? "3")),
            WebAuth = Arg(args, "--web-auth", Umgebung("GWCTL_WEB_AUTH") ?? "auto"),
        };
        return Server.Start(optionen);
    }

    private static string Umgebung(string name)
    {
        string wert = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(wert) ? null : wert;
    }
}
