// Server-Modus: JSON-API fuer die Fernkonfiguration mehrerer Anlagen (z. B. aus PHP).
//
// Start:  gwctl serve --bind + --port 8080 --token <geheim> [--parallel 4]
// Auth:   Header  X-Auth-Token: <geheim>   oder   Authorization: Bearer <geheim>
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using GWconfig.cls;

namespace gwctl;

public class ServerOptionen
{
    public string Bind { get; set; } = "+";
    public int Port { get; set; } = 8080;
    public string Token { get; set; }
    public int Parallel { get; set; } = 4;
    public int ScanTimeout { get; set; } = 3;

    /// <summary>Automatische Anmeldung der Weboberflaeche: auto (nur localhost), always, off.</summary>
    public string WebAuth { get; set; } = "auto";

    /// <summary>
    /// Seiten, die die Oberflaeche einbetten duerfen (CSP frame-ancestors und CORS).
    /// Default: das DKC-Portal. Mehrere per Komma, ueberschreibbar mit GWCTL_ELTERN.
    /// </summary>
    public string Eltern { get; set; } =
        Environment.GetEnvironmentVariable("GWCTL_ELTERN") ?? "https://dkc.dk-automation.de";
}

public static class Server
{
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
    };

    private const string CookieName = "gwctl_token";

    private static ServerOptionen _opt;
    private static SemaphoreSlim _parallel;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _geraeteSperren = new();
    private static int _laufend;

    public static int Start(ServerOptionen optionen)
    {
        _opt = optionen;
        _parallel = new SemaphoreSlim(Math.Max(1, optionen.Parallel));
        // HttpListener (Linux) kennt "0.0.0.0" nicht - nur "+" oder "*" fuer alle Adressen.
        string bind = optionen.Bind;
        if (string.IsNullOrWhiteSpace(bind) || bind == "0.0.0.0" || bind == "*")
        {
            bind = "+";
        }
        string praefix = $"http://{bind}:{optionen.Port}/";

        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(praefix);
        try
        {
            listener.Start();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Serverstart fehlgeschlagen ({praefix}): {ex.Message}");
            return 1;
        }
        Console.WriteLine($"gwctl serve: {praefix}  parallel={optionen.Parallel}  " +
                          $"token={(string.IsNullOrEmpty(optionen.Token) ? "AUS" : "gesetzt")}  " +
                          $"weblogin={(string.IsNullOrEmpty(optionen.Token) ? "AUS" : optionen.WebAuth)}");
        Console.WriteLine("Routen: GET /health | POST /v1/scan | POST /v1/device/probe | " +
                          "POST /v1/config/read | POST /v1/config/write | POST /v1/batch");

        while (listener.IsListening)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = listener.GetContext();
            }
            catch (HttpListenerException)
            {
                break;
            }
            _ = Task.Run(() => Behandle(ctx));
        }
        return 0;
    }

    // ---------------------------------------------------------------- Routing

    /// <summary>Name fuer DB-Abfragen: explizit, per IP aufgeloest oder null (alle).</summary>
    private static string AnlageName(string name, string ip, int? port, int? unit)
    {
        if (!string.IsNullOrWhiteSpace(ip))
        {
            return SiteRegistry.FindenNachIp(ip, port, unit).Name;
        }
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }
        return null;
    }

    /// <summary>Anlage per Name oder per IP des Gateways auswaehlen.</summary>
    private static Site AnlageAufloesen(string name, string ip, int? port, int? unit, out bool neu)
    {
        neu = false;
        // IP hat Vorrang: die API wird per Gateway-IP und Unit angesprochen.
        // "site" bleibt als Altweg erhalten, falls Name und IP abweichen.
        if (!string.IsNullOrWhiteSpace(ip))
        {
            try
            {
                return SiteRegistry.FindenNachIp(ip, port, unit);
            }
            catch (ArgumentException ex) when (ex.Message.StartsWith("keine Anlage fuer ip"))
            {
                // Unbekanntes Geraet: erst ansprechen, bei Erfolg automatisch aufnehmen
                neu = true;
                int p = port ?? 502;
                int u = unit ?? 1;
                return new Site
                {
                    Name = $"Anlage {ip} U{u}",
                    Host = ip,
                    Port = p,
                    Unit = u,
                    Register = new List<SiteRegister>(),
                };
            }
        }
        if (!string.IsNullOrWhiteSpace(name))
        {
            return SiteRegistry.Finden(name);
        }
        throw new ArgumentException("ip (mit unit) oder site erforderlich");
    }

    private static async Task Behandle(HttpListenerContext ctx)
    {
        HttpListenerRequest req = ctx.Request;
        string weg = req.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();

        // Einbettung (iframe) und Zugriff aus dem Portal erlauben:
        // CSP frame-ancestors statt X-Frame-Options, CORS fuer die erlaubten Herkuenfte.
        Rahmenkopfzeilen(ctx);
        if (req.HttpMethod == "OPTIONS")
        {
            ctx.Response.StatusCode = 204;
            ctx.Response.Close();
            return;
        }

        try
        {
            // Statische Oberflaeche (Vue/Bootstrap) vor der Tokenpruefung ausliefern:
            // das Token wird in der Oberflaeche eingegeben und nur fuer /v1/* benoetigt.
            if (req.HttpMethod == "GET" && await VersucheWeb(ctx, weg == "" ? "/" : weg))
            {
                return;
            }

            // /health bewusst ohne Token: Monitoring und install.sh-Smoketest.
            // Liefert nur, dass der Dienst laeuft - keine Konfiguration.
            if (weg == "/health" && req.HttpMethod == "GET")
            {
                await Schreibe(ctx, 200, new { ok = true, dienst = "gwctl" });
                return;
            }

            if (!PruefeToken(req))
            {
                await Schreibe(ctx, 401, new { ok = false, error = "ungueltiges oder fehlendes Token" });
                return;
            }

            string rumpf = await new StreamReader(req.InputStream, Encoding.UTF8).ReadToEndAsync();

            switch ((req.HttpMethod, weg))
            {
                case ("POST", "/v1/scan"):
                {
                    ScanAnfrage a = Parse<ScanAnfrage>(rumpf);
                    await Schreibe(ctx, 200, new { ok = true, devices = Gateway.Scan(a.Timeout ?? _opt.ScanTimeout, a.Broadcast ?? "255.255.255.255") });
                    return;
                }
                case ("POST", "/v1/device/probe"):
                {
                    DeviceRequest a = Parse<DeviceRequest>(rumpf);
                    await Schreibe(ctx, 200, new { ok = true, device = Gateway.Probe(a) });
                    return;
                }
                case ("POST", "/v1/config/read"):
                {
                    DeviceRequest a = Parse<DeviceRequest>(rumpf);
                    SemaphoreSlim sperre = Sperre(a);
                    await sperre.WaitAsync();
                    byte[] rahmen;
                    try
                    {
                        rahmen = Gateway.ReadConfig(a);
                    }
                    finally
                    {
                        sperre.Release();
                    }
                    object felder = null;
                    string felderFehler = null;
                    if (ConfigModel.TryParse(rahmen, out GatewayConfigurationGgw cfg, out string f))
                    {
                        felder = ConfigModel.Lesen(cfg);
                    }
                    else
                    {
                        felderFehler = f;
                    }
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        size = rahmen.Length,
                        config = Convert.ToBase64String(rahmen),
                        ktc = Convert.ToBase64String(Gateway.ToKtc(rahmen)),
                        fields = felder,
                        fieldsError = felderFehler,
                    });
                    return;
                }
                case ("POST", "/v1/config/write"):
                {
                    SchreibAnfrage a = Parse<SchreibAnfrage>(rumpf);
                    DeviceRequest geraet = a.Geraet();
                    SemaphoreSlim sperre = Sperre(geraet);
                    await sperre.WaitAsync();
                    try
                    {
                        if (a.Fields != null)
                        {
                            // Maskenbetrieb: Basis (falls angegeben) + Felder -> Rahmen
                            byte[] basis = a.Config != null ? Convert.FromBase64String(a.Config) : null;
                            byte[] geschrieben = Gateway.WriteConfigModel(geraet, a.Fields, basis);
                            await Schreibe(ctx, 200, new { ok = true, geschrieben = geschrieben.Length });
                            return;
                        }
                        byte[] rahmen = a.Rahmen();
                        Gateway.WriteConfig(geraet, rahmen);
                        await Schreibe(ctx, 200, new { ok = true, geschrieben = rahmen.Length });
                    }
                    finally
                    {
                        sperre.Release();
                    }
                    return;
                }

                case ("POST", "/v1/config/parse"):
                {
                    SchreibAnfrage a = Parse<SchreibAnfrage>(rumpf);
                    if (a.Config == null)
                    {
                        throw new ArgumentException("config (Base64) fehlt");
                    }
                    byte[] rahmen = Convert.FromBase64String(a.Config);
                    if (!ConfigModel.TryParse(rahmen, out GatewayConfigurationGgw cfg, out string fehler))
                    {
                        await Schreibe(ctx, 422, new { ok = false, error = fehler });
                        return;
                    }
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        size = rahmen.Length,
                        fields = ConfigModel.Lesen(cfg),
                    });
                    return;
                }

                case ("POST", "/v1/config/default"):
                {
                    GatewayConfigurationGgw cfg = ConfigModel.Standard();
                    byte[] kopf = new byte[12];
                    Encoding.ASCII.GetBytes("KTWM").CopyTo(kopf, 0);
                    kopf[4] = 0x31;
                    kopf[5] = (byte)'K';
                    byte[] nutz = cfg.Serialize();
                    byte[] rahmen = new byte[12 + nutz.Length + 1];
                    kopf.CopyTo(rahmen, 0);
                    nutz.CopyTo(rahmen, 12);
                    rahmen[^1] = 0x55;
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        size = rahmen.Length,
                        config = Convert.ToBase64String(rahmen),
                        fields = ConfigModel.Lesen(cfg),
                    });
                    return;
                }
                case ("POST", "/v1/sites"):
                {
                    List<Site> anlagen = SiteRegistry.Laden();
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        count = anlagen.Count,
                        sites = anlagen.Select(x => new
                        {
                            name = x.Name,
                            host = x.Host,
                            port = x.Port,
                            unit = x.Unit,
                            register = x.Register.Count,
                        }),
                    });
                    return;
                }

                case ("POST", "/v1/modbus/read"):
                {
                    ModbusLeseAnfrage a = Parse<ModbusLeseAnfrage>(rumpf);
                    Site site = AnlageAufloesen(a.Site, a.Ip, a.Port, a.Unit, out bool neuerStandort);
                    int unit = a.Unit ?? site.Unit;
                    string fc = a.Fc ?? "holding";
                    string schluessel = MesswertCache.Schluessel(site.Name, unit, fc, a.Start, a.Count);

                    if (!a.Force && MesswertCache.Versuche(schluessel, out CacheEintrag treffer, out double alter))
                    {
                        await Schreibe(ctx, 200, new
                        {
                            ok = true,
                            site = site.Name,
                            unit,
                            fc,
                            start = a.Start,
                            values = treffer.Werte,
                            bits = treffer.Bits,
                            cached = true,
                            alterSekunden = Math.Round(alter, 2),
                            error = (string)null,
                        });
                        return;
                    }

                    using ModbusClient client = new ModbusClient(site.Host, site.Port, site.Aes);
                    ModbusAntwort antwort = client.Lesen(fc, unit, a.Start, a.Count);
                    // Bit-Funktionen (Coils/Discrete) liefern Bits statt Register -
                    // als 0/1 in "values", zusaetzlich die rohen Bits.
                    ushort[] werte = antwort.Werte.Length > 0
                        ? antwort.Werte
                        : antwort.Bits.Select(b => b ? (ushort)1 : (ushort)0).ToArray();
                    if (antwort.Ausnahme == 0)
                    {
                        MesswertCache.Merken(schluessel, werte,
                            antwort.Bits.Length > 0 ? antwort.Bits : null);
                        if (neuerStandort)
                        {
                            site = SiteRegistry.Anlegen(site, fc, a.Start, a.Count);
                        }
                        AnlagenStatus.Erfolg(site);
                    }
                    else
                    {
                        AnlagenStatus.Fehler(site, antwort.AusnahmeText);
                    }
                    await Schreibe(ctx, antwort.Ausnahme == 0 ? 200 : 502, new
                    {
                        ok = antwort.Ausnahme == 0,
                        site = site.Name,
                        unit,
                        fc,
                        start = a.Start,
                        values = werte,
                        bits = antwort.Bits.Length > 0 ? antwort.Bits : null,
                        cached = false,
                        alterSekunden = 0,
                        error = antwort.Ausnahme == 0 ? null : antwort.AusnahmeText,
                    });
                    return;
                }

                case ("POST", "/v1/status"):
                {
                    List<AnlageStatusEintrag> liste = AnlagenStatus.Alle();
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        count = liste.Count,
                        pauseNach = AnlagenStatus.PauseNach,
                        status = liste,
                    });
                    return;
                }

                case ("POST", "/v1/status/set"):
                {
                    StatusSetzAnfrage a = Parse<StatusSetzAnfrage>(rumpf);
                    bool gefunden = AnlagenStatus.SetzeAufzeichnung(a.Ip, a.Port ?? 502, a.Unit ?? 1, a.Aufzeichnung);
                    await Schreibe(ctx, gefunden ? 200 : 404, new
                    {
                        ok = gefunden,
                        ip = a.Ip,
                        port = a.Port ?? 502,
                        unit = a.Unit ?? 1,
                        aufzeichnung = a.Aufzeichnung,
                        error = gefunden ? null : "kein Status fuer diese Anlage",
                    });
                    return;
                }

                case ("POST", "/v1/cache"):
                {
                    CacheAnfrage a = Parse<CacheAnfrage>(rumpf);
                    if (string.Equals(a.Action, "clear", StringComparison.OrdinalIgnoreCase))
                    {
                        int entfernt = a.Site == null ? MesswertCache.Leeren() : MesswertCache.Verwerfen(a.Site);
                        await Schreibe(ctx, 200, new { ok = true, entfernt, ttl = MesswertCache.TtlSekunden });
                        return;
                    }
                    (int eintraege, int ttl, string[] schluessel) = MesswertCache.Uebersicht();
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        eintraege,
                        ttl,
                        aktiv = MesswertCache.Aktiv,
                        schluessel = a.All ? schluessel : schluessel.Take(20).ToArray(),
                    });
                    return;
                }

                case ("POST", "/v1/modbus/write"):
                {
                    ModbusSchreibAnfrage a = Parse<ModbusSchreibAnfrage>(rumpf);
                    Site site = AnlageAufloesen(a.Site, a.Ip, a.Port, a.Unit, out bool neuerStandort);
                    using ModbusClient client = new ModbusClient(site.Host, site.Port, site.Aes);
                    bool mehrfach = a.Values is { Length: > 0 };
                    ModbusAntwort antwort = mehrfach
                        ? client.SchreibenMehrfach(a.Unit ?? site.Unit, a.Address, a.Values)
                        : client.SchreibenEinzel(a.Unit ?? site.Unit, a.Address, a.Value);
                    if (antwort.Ausnahme == 0)
                    {
                        MesswertCache.Verwerfen(site.Name);
                        if (neuerStandort)
                        {
                            site = SiteRegistry.Anlegen(site, "holding", a.Address, 1);
                        }
                        AnlagenStatus.Erfolg(site);
                    }
                    else
                    {
                        AnlagenStatus.Fehler(site, antwort.AusnahmeText);
                    }
                    await Schreibe(ctx, antwort.Ausnahme == 0 ? 200 : 502, new
                    {
                        ok = antwort.Ausnahme == 0,
                        site = site.Name,
                        address = a.Address,
                        value = mehrfach ? a.Values[0] : a.Value,
                        values = a.Values,
                        error = antwort.Ausnahme == 0 ? null : antwort.AusnahmeText,
                    });
                    return;
                }

                case ("POST", "/v1/modbus/collect"):
                {
                    CollectAnfrage a = Parse<CollectAnfrage>(rumpf);
                    List<Site> anlagen = SiteRegistry.Laden();
                    if (a.Names != null && a.Names.Count > 0)
                    {
                        anlagen = anlagen.Where(x => a.Names.Any(n => string.Equals(n, x.Name, StringComparison.OrdinalIgnoreCase))).ToList();
                    }
                    if (a.Ips != null && a.Ips.Count > 0)
                    {
                        anlagen = anlagen.Where(x => a.Ips.Any(i => string.Equals(i, x.Host, StringComparison.OrdinalIgnoreCase))).ToList();
                    }
                    List<Messung> messungen = Collector.Sammeln(anlagen, a.Parallel);
                    int zeilen = Collector.Schreiben(messungen);
                    await Schreibe(ctx, 200, new
                    {
                        ok = messungen.All(m => m.Fehler == null),
                        anlagen = anlagen.Count,
                        messungen = messungen.Count,
                        werte = zeilen,
                        fehler = messungen.Count(m => m.Fehler != null),
                        db = Collector.DbPfad,
                        csv = Environment.GetEnvironmentVariable("GWCTL_CSV"),
                        daten = messungen.Select(m => new
                        {
                            anlage = m.Anlage,
                            unit = m.Unit,
                            zeit = m.Zeit.ToString("o"),
                            fc = m.Funktion,
                            start = m.Start,
                            values = m.Werte,
                            size = m.Anzahl,
                            error = m.Fehler,
                        }),
                    });
                    return;
                }

                case ("POST", "/v1/maintenance"):
                {
                    WartungAnfrage a = Parse<WartungAnfrage>(rumpf);
                    IMesswertStore speicher = Messwerte.Speicher();
                    int verdichtet = a.AggregateDays > 0 ? speicher.Aggregieren(a.AggregateDays) : 0;
                    int geloescht = a.RetentionDays > 0 ? speicher.Aufraeumen(a.RetentionDays) : 0;
                    (long zeilen, string von, string bis) = speicher.Uebersicht();
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        db = speicher.Beschreibung,
                        aggregateDays = a.AggregateDays,
                        aggregates = verdichtet,
                        retentionDays = a.RetentionDays,
                        deleted = geloescht,
                        zeilen,
                        von,
                        bis,
                    });
                    return;
                }

                case ("POST", "/v1/stats/daily"):
                {
                    TagesAnfrage a = Parse<TagesAnfrage>(rumpf);
                    IMesswertStore speicher = Messwerte.Speicher();
                    string anlage = AnlageName(a.Site, a.Ip, a.Port, a.Unit);
                    List<TagesWert> liste = speicher.Tageswerte(anlage, a.Days);
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        db = speicher.Beschreibung,
                        count = liste.Count,
                        days = a.Days,
                        stats = liste,
                    });
                    return;
                }

                case ("POST", "/v1/stats"):
                {
                    StatistikAnfrage a = Parse<StatistikAnfrage>(rumpf);
                    string anlage = AnlageName(a.Site, a.Ip, a.Port, a.Unit);
                    List<StatistikWert> liste = Collector.Statistik(anlage, a.Hours);
                    (long zeilen, string von, string bis) = Messwerte.Speicher().Uebersicht();
                    await Schreibe(ctx, 200, new
                    {
                        ok = true,
                        count = liste.Count,
                        site = anlage,
                        db = Collector.DbPfad,
                        zeilen,
                        von,
                        bis,
                        stats = liste,
                    });
                    return;
                }

                case ("POST", "/v1/batch"):
                {
                    BatchAnfrage a = Parse<BatchAnfrage>(rumpf);
                    List<object> ergebnisse = await FuehreBatchAus(a);
                    await Schreibe(ctx, 200, new { ok = true, results = ergebnisse });
                    return;
                }
                default:
                    await Schreibe(ctx, 404, new { ok = false, error = $"unbekannte Route {req.HttpMethod} {weg}" });
                    return;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] {weg}: {ex.GetType().Name}: {ex.Message}");
            await Schreibe(ctx, 400, new { ok = false, error = ex.Message, typ = ex.GetType().Name });
        }
    }

    private static async Task<List<object>> FuehreBatchAus(BatchAnfrage a)
    {
        List<Task<object>> aufgaben = new List<Task<object>>();
        foreach (BatchOperation op in a.Operations ?? new List<BatchOperation>())
        {
            aufgaben.Add(Task.Run(async () =>
            {
                await _parallel.WaitAsync();
                Interlocked.Increment(ref _laufend);
                try
                {
                    switch ((op.Op ?? "").ToLowerInvariant())
                    {
                        case "read":
                        {
                            byte[] rahmen;
                            SemaphoreSlim sperre = Sperre(op.Device);
                            await sperre.WaitAsync();
                            try
                            {
                                rahmen = Gateway.ReadConfig(op.Device);
                            }
                            finally
                            {
                                sperre.Release();
                            }
                            return (object)new
                            {
                                ip = op.Device.Ip,
                                ok = true,
                                size = rahmen.Length,
                                config = Convert.ToBase64String(rahmen),
                                ktc = Convert.ToBase64String(Gateway.ToKtc(rahmen)),
                            };
                        }
                        case "write":
                        {
                            byte[] rahmen = op.Rahmen();
                            SemaphoreSlim sperre = Sperre(op.Device);
                            await sperre.WaitAsync();
                            try
                            {
                                Gateway.WriteConfig(op.Device, rahmen);
                            }
                            finally
                            {
                                sperre.Release();
                            }
                            return new { ip = op.Device.Ip, ok = true, geschrieben = rahmen.Length };
                        }
                        case "probe":
                            return new { ip = op.Device?.Ip, ok = true, device = Gateway.Probe(op.Device) };
                        default:
                            return new { ip = op.Device?.Ip, ok = false, error = $"unbekannte Operation '{op.Op}'" };
                    }
                }
                catch (Exception ex)
                {
                    return (object)new { ip = op.Device?.Ip, ok = false, error = ex.Message, typ = ex.GetType().Name };
                }
                finally
                {
                    Interlocked.Decrement(ref _laufend);
                    _parallel.Release();
                }
            }));
        }
        object[] ergebnisse = await Task.WhenAll(aufgaben);
        return new List<object>(ergebnisse);
    }

    // ---------------------------------------------------------------- Oberflaeche

    /// <summary>Liefert eingebettete Webdateien aus (/, /app.js, /style.css, /vendor/…).</summary>
    private static async Task<bool> VersucheWeb(HttpListenerContext ctx, string weg)
    {
        string suffix;
        string typ;
        switch (weg)
        {
            case "/":
            case "/index.html":
                suffix = "web.index.html";
                typ = "text/html; charset=utf-8";
                break;
            case "/app.js":
                suffix = "web.app.js";
                typ = "application/javascript; charset=utf-8";
                break;
            case "/style.css":
                suffix = "web.style.css";
                typ = "text/css; charset=utf-8";
                break;
            default:
                if (!weg.StartsWith("/vendor/"))
                {
                    return false;
                }
                string datei = weg.Substring("/vendor/".Length);
                if (datei.Contains("..") || datei.Contains('/'))
                {
                    return false;
                }
                suffix = "web.vendor." + datei;
                typ = datei.EndsWith(".css") ? "text/css; charset=utf-8"
                    : datei.EndsWith(".js") ? "application/javascript; charset=utf-8"
                    : "application/octet-stream";
                break;
        }

        var assembly = typeof(Server).Assembly;
        string name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (name == null)
        {
            return false;
        }
        // Automatische Anmeldung: die Seite setzt das Token als Cookie, damit die
        // Oberflaeche ohne Eingabe arbeiten kann. "auto" gilt nur fuer localhost.
        bool istSeite = suffix == "web.index.html";
        if (istSeite && !string.IsNullOrEmpty(_opt.Token) && AutoLoginErlaubt(ctx.Request))
        {
            string wert = Uri.EscapeDataString(_opt.Token);
            ctx.Response.AppendHeader("Set-Cookie",
                $"{CookieName}={wert}; Path=/; HttpOnly; SameSite=Strict; Max-Age=43200");
        }

        using Stream strom = assembly.GetManifestResourceStream(name);
        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = typ;
        ctx.Response.ContentLength64 = strom.Length;
        await strom.CopyToAsync(ctx.Response.OutputStream);
        ctx.Response.Close();
        return true;
    }

    /// <summary>Elternseiten aus der Konfiguration (Komma-getrennt), immer inkl. 'self'.</summary>
    private static List<string> ElternSeiten()
    {
        string roh = Environment.GetEnvironmentVariable("GWCTL_ELTERN") ?? _opt.Eltern ?? "";
        List<string> liste = roh.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(e => e.TrimEnd('/'))
            .Where(e => e.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (!liste.Contains("'self'"))
        {
            liste.Insert(0, "'self'");
        }
        return liste;
    }

    private static void Rahmenkopfzeilen(HttpListenerContext ctx)
    {
        List<string> eltern = ElternSeiten();
        ctx.Response.AppendHeader("Content-Security-Policy",
            "frame-ancestors " + string.Join(' ', eltern));

        string origin = ctx.Request.Headers["Origin"]?.TrimEnd('/');
        if (string.IsNullOrEmpty(origin))
        {
            return;
        }
        bool erlaubt = eltern.Any(e => !e.Contains('*') &&
                                       string.Equals(e, origin, StringComparison.OrdinalIgnoreCase));
        if (!erlaubt && eltern.Any(e => e.Contains('*')))
        {
            // Muster wie https://*.dk-automation.de
            foreach (string muster in eltern.Where(e => e.Contains('*')))
            {
                string[] teile = muster.Split('*', 2);
                if (origin.StartsWith(teile[0], StringComparison.OrdinalIgnoreCase) &&
                    origin.EndsWith(teile[1], StringComparison.OrdinalIgnoreCase))
                {
                    erlaubt = true;
                    break;
                }
            }
        }
        if (!erlaubt)
        {
            return;
        }
        ctx.Response.AppendHeader("Access-Control-Allow-Origin", origin);
        ctx.Response.AppendHeader("Vary", "Origin");
        ctx.Response.AppendHeader("Access-Control-Allow-Headers", "X-Auth-Token, Content-Type");
        ctx.Response.AppendHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
        ctx.Response.AppendHeader("Access-Control-Allow-Credentials", "true");
        ctx.Response.AppendHeader("Access-Control-Max-Age", "600");
    }

    // ---------------------------------------------------------------- Hilfen

    private static SemaphoreSlim Sperre(DeviceRequest d)
    {
        string schluessel = $"{d?.Ip}:{d?.Port}";
        return _geraeteSperren.GetOrAdd(schluessel, _ => new SemaphoreSlim(1, 1));
    }

    private static bool PruefeToken(HttpListenerRequest req)
    {
        if (string.IsNullOrEmpty(_opt.Token))
        {
            return true;
        }
        string kopf = req.Headers["X-Auth-Token"];
        if (string.IsNullOrEmpty(kopf))
        {
            string auth = req.Headers["Authorization"];
            if (!string.IsNullOrEmpty(auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                kopf = auth.Substring(7).Trim();
            }
        }
        if (string.Equals(kopf, _opt.Token, StringComparison.Ordinal))
        {
            return true;
        }
        // Weboberflaeche: Token steckt im Cookie (siehe VersucheWeb).
        string cookie = req.Cookies[CookieName]?.Value;
        return !string.IsNullOrEmpty(cookie) &&
               string.Equals(cookie, _opt.Token, StringComparison.Ordinal);
    }

    /// <summary>Darf dieser Client das Token automatisch bekommen?</summary>
    private static bool AutoLoginErlaubt(HttpListenerRequest req)
    {
        switch ((_opt.WebAuth ?? "auto").Trim().ToLowerInvariant())
        {
            case "off":
            case "aus":
            case "nein":
                return false;
            case "always":
            case "on":
            case "immer":
                return true;
            default:
                IPAddress adresse = req.RemoteEndPoint?.Address;
                return adresse != null && IPAddress.IsLoopback(adresse);
        }
    }

    private static T Parse<T>(string rumpf) where T : new()
    {
        if (string.IsNullOrWhiteSpace(rumpf))
        {
            throw new ArgumentException("JSON-Rumpf fehlt");
        }
        T wert = JsonSerializer.Deserialize<T>(rumpf, Json);
        return wert ?? throw new ArgumentException("JSON konnte nicht gelesen werden");
    }

    private static async Task Schreibe(HttpListenerContext ctx, int status, object inhalt)
    {
        string json = JsonSerializer.Serialize(inhalt, Json);
        byte[] daten = Encoding.UTF8.GetBytes(json);
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        ctx.Response.ContentLength64 = daten.Length;
        await ctx.Response.OutputStream.WriteAsync(daten, 0, daten.Length);
        ctx.Response.Close();
    }
}

public class ScanAnfrage
{
    public int? Timeout { get; set; }
    public string Broadcast { get; set; }
}

public class ModbusLeseAnfrage
{
    public string Site { get; set; }
    public string Ip { get; set; }
    public int? Port { get; set; }
    public int? Unit { get; set; }
    public string Fc { get; set; }
    public int Start { get; set; }
    public int Count { get; set; } = 4;
    /// <summary>true = Cache umgehen und frisch vom Geraet lesen.</summary>
    public bool Force { get; set; }
}

public class ModbusSchreibAnfrage
{
    public string Site { get; set; }
    public string Ip { get; set; }
    public int? Port { get; set; }
    public int? Unit { get; set; }
    public int Address { get; set; }
    public ushort Value { get; set; }
    /// <summary>Mehrere Werte ab Address (FC16). Hat Vorrang vor Value.</summary>
    public ushort[] Values { get; set; }
}

public class CollectAnfrage
{
    public List<string> Names { get; set; }
    public List<string> Ips { get; set; }
    public int Parallel { get; set; } = 4;
}

public class StatusSetzAnfrage
{
    public string Ip { get; set; }
    public int? Port { get; set; }
    public int? Unit { get; set; }
    public bool Aufzeichnung { get; set; } = true;
}

public class CacheAnfrage
{
    public string Action { get; set; }
    public string Site { get; set; }
    public bool All { get; set; }
}

public class WartungAnfrage
{
    public int AggregateDays { get; set; }
    public int RetentionDays { get; set; }
}

public class TagesAnfrage
{
    public string Site { get; set; }
    public string Ip { get; set; }
    public int? Port { get; set; }
    public int? Unit { get; set; }
    public int Days { get; set; } = 30;
}

public class StatistikAnfrage
{
    public string Site { get; set; }
    public string Ip { get; set; }
    public int? Port { get; set; }
    public int? Unit { get; set; }
    public int Hours { get; set; } = 24;
}

public class SchreibAnfrage
{
    public DeviceRequest Device { get; set; }
    public string Config { get; set; }
    public string Ktc { get; set; }
    public System.Text.Json.Nodes.JsonObject Fields { get; set; }
    public string Ip { get; set; }
    public int Port { get; set; } = 4801;
    public string Mac { get; set; }
    public string User { get; set; } = "Admin";
    public string Password { get; set; } = "";

    public bool NoScan { get; set; }

    /// <summary>Geraet aus "device" oder aus den flachen Feldern (ip/port/...).</summary>
    public DeviceRequest Geraet()
    {
        return Device ?? new DeviceRequest
        {
            Ip = Ip,
            Port = Port,
            Mac = Mac,
            User = User,
            Password = Password,
            NoScan = NoScan,
        };
    }

    public byte[] Rahmen()
    {
        DeviceRequest d = Device ?? new DeviceRequest
        {
            Ip = Ip,
            Port = Port,
            Mac = Mac,
            User = User,
            Password = Password,
        };
        Device = d;
        string base64 = Config ?? throw new ArgumentException("config (Base64) fehlt");
        byte[] rahmen = Convert.FromBase64String(base64);
        if (Ktc != null)
        {
            throw new ArgumentException("Bitte 'config' (Rahmen) senden, nicht 'ktc'");
        }
        return rahmen;
    }
}

public class BatchAnfrage
{
    public List<BatchOperation> Operations { get; set; }
}

public class BatchOperation
{
    public string Op { get; set; }
    public DeviceRequest Device { get; set; }
    public string Config { get; set; }

    public byte[] Rahmen()
    {
        string base64 = Config ?? throw new ArgumentException("config fehlt");
        return Convert.FromBase64String(base64);
    }
}
