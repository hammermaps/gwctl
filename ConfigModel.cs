// Konfigurationsmasken: Abbildung zwischen JSON-Feldern und der Geraetestruktur.
//
// Rahmen: "KTWM" + Version + Typ + MAC (12 Byte) + Struktur (2290 Byte) + 0x55.
// Die Struktur beginnt mit WriteCount/DataCRC/DeviceType/DataType/Version/DataSize.
// Aeltere Geraete/der Mock liefern kuerzere Nutzdaten - dann sind keine Felder
// verfuegbar (TryParse false), Rohrahmen bleibt nutzbar.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using GWconfig.cls;

namespace gwctl;

public static class ConfigModel
{
    public const int StrukturGroesse = 2290;

    // ---------------------------------------------------------------- Rahmen

    public static byte[] Nutzdaten(byte[] rahmen)
    {
        if (rahmen == null || rahmen.Length < 14 || rahmen[0] != 'K' || rahmen[1] != 'T')
        {
            throw new ArgumentException("kein KTWM-Rahmen");
        }
        return rahmen[12..^1];
    }

    public static bool TryParse(byte[] rahmen, out GatewayConfigurationGgw cfg, out string fehler)
    {
        cfg = null;
        fehler = null;
        try
        {
            byte[] nutz = Nutzdaten(rahmen);
            if (nutz.Length != StrukturGroesse)
            {
                fehler = $"Nutzlast {nutz.Length} Byte, erwartet {StrukturGroesse} (aeltere Struktur/Mock)";
                return false;
            }
            cfg = new GatewayConfigurationGgw();
            cfg.Deserialize(nutz);
            return true;
        }
        catch (Exception ex)
        {
            fehler = ex.Message;
            return false;
        }
    }

    public static GatewayConfigurationGgw Standard()
    {
        GatewayConfigurationGgw c = new GatewayConfigurationGgw
        {
            DeviceType = 5015,
            DataType = 1,
            DataSize = (ushort)(StrukturGroesse - 12),
        };
        c.FirmwareVersion = new FwVersion(2, 5, 3);
        c.Name = "SAM Gateway";
        c.PortalDomains = new[] { "device.sam-digital.net", "device.55xx.de" };
        c.PortalPorts = new ushort[] { 443, 443 };
        c.PortalPushIntervals = new ushort[] { 0, 1, 15, 1440 };
        c.NotifyTexts = new[] { "", "", "" };
        c.NtpUpdatePeriod = 60;
        c.ModbusDeviceAddress = 1;
        c.ModbusTcpPort = 502;
        c.UartReceiveTimeout = 1000;
        c.RS232Baudrate = 9600;
        c.RS485Baudrate = 9600;
        UartModus uart = new UartModus(0);      // 8N1
        uart.Datenbits = true;
        uart.Paritaet = 0;
        uart.Stoppbits = 1;
        c.RS232Mode = uart;
        c.RS485Mode = uart;
        c.WmzAddress = new ushort[] { 255, 255, 255 };
        return c;
    }

    public static byte[] Rahmen(byte[] basis, GatewayConfigurationGgw cfg)
    {
        byte[] kopf = (byte[])basis[..12].Clone();
        byte[] nutz = cfg.Serialize();
        if (nutz.Length != StrukturGroesse)
        {
            throw new InvalidOperationException($"Serialize lieferte {nutz.Length} Byte, erwartet {StrukturGroesse}");
        }
        byte[] rahmen = new byte[kopf.Length + nutz.Length + 1];
        kopf.CopyTo(rahmen, 0);
        nutz.CopyTo(rahmen, kopf.Length);
        rahmen[^1] = 0x55;
        return rahmen;
    }

    // ---------------------------------------------------------------- Felder

    /// <summary>Liest die Masken aus der Struktur.</summary>
    public static JsonObject Lesen(GatewayConfigurationGgw c)
    {
        return new JsonObject
        {
            ["geraet"] = new JsonObject
            {
                ["name"] = c.Name,
                ["typ"] = c.DeviceType,
                ["firmware"] = c.FirmwareVersion.ToString(),
                ["konfigPasswort"] = c.IsConfigPasswordEnabled,
                ["tcpKonfiguration"] = c.IsTcpConfigEnabled,
                ["httpServer"] = c.IsHttpServer,
            },
            ["lan"] = new JsonObject
            {
                ["statisch"] = c.IsEthernetStaticIp,
                ["dhcpServer"] = c.IsDhcpServer,
                ["ip"] = c.EthernetIpAddress.ToString(),
                ["subnetz"] = c.EthernetSubnetMask.ToString(),
                ["gateway"] = c.EthernetGatewayAddress.ToString(),
                ["dns"] = c.EthernetDnsAddress.ToString(),
                ["dhcpStart"] = c.EthernetDhcpStartAddress.ToString(),
            },
            ["portal"] = new JsonObject
            {
                ["aktiv"] = c.IsPortalEnabled,
                ["domain1"] = c.PortalDomains[0],
                ["domain2"] = c.PortalDomains[1],
                ["port1"] = c.PortalPorts[0],
                ["port2"] = c.PortalPorts[1],
                ["pushIntervalle"] = new JsonArray(c.PortalPushIntervals[0], c.PortalPushIntervals[1],
                                                c.PortalPushIntervals[2], c.PortalPushIntervals[3]),
                ["keepAlive"] = c.PortalKeepAliveInterval,
            },
            ["modbus"] = new JsonObject
            {
                ["master"] = c.IsModbusUartAsMaster,
                ["rahmenFormat"] = c.IsModbusUseFrames,
                ["zeitBroadcast"] = c.IsModbusbusTimeBroadcast,
                ["aesErzwingen"] = c.IsModbusForceAesEncryption,
                ["baudRS232"] = c.RS232Baudrate,
                ["baudRS485"] = c.RS485Baudrate,
                ["empfangsTimeout"] = c.UartReceiveTimeout,
                ["geraeteAdresse"] = c.ModbusDeviceAddress,
                ["tcpPort"] = c.ModbusTcpPort,
            },
            ["ntp"] = new JsonObject
            {
                ["aktiv"] = c.IsNTPEnabled,
                ["server"] = c.NTPServerAddress,
                ["zyklus"] = c.NtpUpdatePeriod,
                ["zeitzoneStunden"] = (int)c.Timezone.TotalHours,
                ["sommerzeit"] = c.IsAutomaticDaylightSavingTime,
            },
            ["meldungen"] = new JsonObject
            {
                ["smtpHost"] = c.SmtpHostAddress,
                ["smtpPort"] = c.SmtpHostPort,
                ["smtpBenutzer"] = c.SmtpUsername,
                ["smtpVon"] = c.SmtpFromMailAddress,
                ["smtpAn"] = c.SmtpToMailAddress,
                ["samsonsRelay"] = c.IsSamsonSmtpRelay,
                ["smsNummer"] = c.SmsRecipientNumber,
                ["text1"] = c.NotifyTexts.Length > 0 ? c.NotifyTexts[0] : "",
                ["text2"] = c.NotifyTexts.Length > 1 ? c.NotifyTexts[1] : "",
                ["text3"] = c.NotifyTexts.Length > 2 ? c.NotifyTexts[2] : "",
                ["verzoegerung"] = c.MessageDelayTime,
                ["maxProTag"] = c.MaxMessageCountPerDay,
            },
            ["experte"] = new JsonObject
            {
                ["rs232Baud"] = c.RS232Baudrate,
                ["rs232Datenbits"] = c.RS232Mode.Datenbits,
                ["rs232Paritaet"] = (int)c.RS232Mode.Paritaet,
                ["rs232Stoppbits"] = (int)c.RS232Mode.Stoppbits,
                ["rs485Baud"] = c.RS485Baudrate,
                ["rs485Datenbits"] = c.RS485Mode.Datenbits,
                ["rs485Paritaet"] = (int)c.RS485Mode.Paritaet,
                ["rs485Stoppbits"] = (int)c.RS485Mode.Stoppbits,
                ["empfangsTimeout"] = c.UartReceiveTimeout,
                ["ttlAktiv"] = c.IsTTLActive,
                ["slaveModus"] = c.IsModbusUartAsSlave,
            },
            ["mbus"] = new JsonObject
            {
                ["aktiv"] = c.GetOptionFlag2(GatewayConfigurationGgw.OptionFlags2Type.MinibusActive),
                ["startAdresse"] = c.MinibusStartAddress,
                ["verbindungsTimeout"] = c.MinibusConnectionTimeout,
                ["wmzIntervall"] = c.WmzInterval,
                ["reglerSchluessel"] = c.ControllerKeyNumber,
                ["wmzAdressen"] = new JsonArray(c.WmzAddress[0], c.WmzAddress[1], c.WmzAddress[2]),
                ["wmzModus"] = new JsonArray(c.WmzMode[0], c.WmzMode[1], c.WmzMode[2]),
                ["wmzTyp"] = new JsonArray(c.WmzType[0], c.WmzType[1], c.WmzType[2]),
            },
            ["tcpWeiterleitung"] = new JsonObject
            {
                ["timeout"] = c.RtuToTcpTimeout,
                ["versuche"] = c.RtuToTcpMaxRetries,
                ["blockierZeit"] = c.RtuToTcpConnectionBlockTime,
                ["pufferGroesse"] = c.RtuToTcpBufferSize,
                ["domains"] = new JsonArray(c.RtuToTcpDomains
                    .Where(d => d.Port != 0)
                    .Select(d => (JsonNode)new JsonObject { ["host"] = d.Hostname, ["port"] = d.Port })
                    .ToArray()),
                ["ips"] = new JsonArray(c.RtuToTcpIPs
                    .Where(i => i.Port != 0)
                    .Select(i => (JsonNode)new JsonObject { ["ip"] = i.Ip.ToString(), ["port"] = i.Port })
                    .ToArray()),
                ["stations"] = new JsonArray(c.RtuToTcpStations
                    .Where(s2 => s2.UnitId != 0)
                    .Select(s2 => (JsonNode)new JsonObject { ["unit"] = s2.UnitId, ["host"] = s2.HostId })
                    .ToArray()),
            },
            ["analog"] = new JsonObject
            {
                ["spannung"] = c.IsAnalogSensorTypeVoltage,
                ["schaltpegel"] = Math.Round(c.AnalogThreshold, 2),
                ["hysterese"] = Math.Round(c.AnalogHysteresis, 2),
                ["richtungAbwaerts"] = c.IsAnalogDirectionDeceed,
            },
        };
    }

    /// <summary>Uebertraegt vorhandene JSON-Felder auf die Struktur (nur gesetzte Schluessel).</summary>
    public static List<string> Schreiben(GatewayConfigurationGgw c, JsonObject felder)
    {
        List<string> gesetzt = new List<string>();
        int ignoriert = 0;
        foreach ((string gruppe, JsonNode inhalt) in felder)
        {
            if (inhalt is not JsonObject o)
            {
                continue;
            }
            foreach ((string name, JsonNode wert) in o)
            {
                string pfad = $"{gruppe}.{name}";
                try
                {
                    if (Anwenden(c, gruppe, name, wert))
                    {
                        gesetzt.Add(pfad);
                    }
                    else
                    {
                        ignoriert++;
                    }
                }
                catch (Exception ex)
                {
                    throw new ArgumentException($"{pfad}: {ex.Message}");
                }
            }
        }
        if (gesetzt.Count == 0)
        {
            throw new ArgumentException($"keine schreibbaren Felder ({ignoriert} ignoriert)");
        }
        return gesetzt;
    }

    private static long Zahl(JsonNode w)
    {
        string text = w.ToJsonString();
        if (long.TryParse(text, out long l)) return l;
        if (double.TryParse(text, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double d)) return (long)Math.Round(d);
        throw new ArgumentException($"keine Zahl: {text}");
    }

    private static ushort U16(JsonNode w) => checked((ushort)Zahl(w));
    private static uint U32(JsonNode w) => checked((uint)Zahl(w));
    private static byte U8(JsonNode w) => checked((byte)Zahl(w));

    private static double Dbl(JsonNode w)
    {
        string text = w.ToJsonString();
        return double.Parse(text, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Text(JsonNode w)
    {
        if (w.GetValueKind() == System.Text.Json.JsonValueKind.String) return w.GetValue<string>();
        return w.ToJsonString().Trim('"');
    }

    private static bool Bool(JsonNode w)
    {
        if (w.GetValueKind() == System.Text.Json.JsonValueKind.True) return true;
        if (w.GetValueKind() == System.Text.Json.JsonValueKind.False) return false;
        return bool.Parse(Text(w));
    }

    private static bool Anwenden(GatewayConfigurationGgw c, string gruppe, string name, JsonNode wert)
    {
        switch (gruppe, name)
        {
            case ("geraet", "name"): c.Name = Text(wert); return true;
            case ("geraet", "konfigPasswort"): c.IsConfigPasswordEnabled = Bool(wert); return true;
            case ("geraet", "tcpKonfiguration"): c.IsTcpConfigEnabled = Bool(wert); return true;
            case ("geraet", "httpServer"): c.IsHttpServer = Bool(wert); return true;

            case ("lan", "statisch"): c.IsEthernetStaticIp = Bool(wert); return true;
            case ("lan", "dhcpServer"): c.IsDhcpServer = Bool(wert); return true;
            case ("lan", "ip"): c.EthernetIpAddress = System.Net.IPAddress.Parse(Text(wert)); return true;
            case ("lan", "subnetz"): c.EthernetSubnetMask = System.Net.IPAddress.Parse(Text(wert)); return true;
            case ("lan", "gateway"): c.EthernetGatewayAddress = System.Net.IPAddress.Parse(Text(wert)); return true;
            case ("lan", "dns"): c.EthernetDnsAddress = System.Net.IPAddress.Parse(Text(wert)); return true;
            case ("lan", "dhcpStart"): c.EthernetDhcpStartAddress = System.Net.IPAddress.Parse(Text(wert)); return true;

            case ("portal", "aktiv"): c.IsPortalEnabled = Bool(wert); return true;
            case ("portal", "domain1"): c.PortalDomains = new[] { Text(wert), c.PortalDomains[1] }; return true;
            case ("portal", "domain2"): c.PortalDomains = new[] { c.PortalDomains[0], Text(wert) }; return true;
            case ("portal", "port1"): c.PortalPorts = new[] { U16(wert), c.PortalPorts[1] }; return true;
            case ("portal", "port2"): c.PortalPorts = new[] { c.PortalPorts[0], U16(wert) }; return true;
            case ("portal", "pushIntervalle"):
            {
                JsonArray a = wert.AsArray();
                c.PortalPushIntervals = new[] { U16(a[0]), U16(a[1]),
                                                U16(a[2]), U16(a[3]) };
                return true;
            }
            case ("portal", "keepAlive"): c.PortalKeepAliveInterval = U16(wert); return true;

            case ("modbus", "master"): c.IsModbusUartAsMaster = Bool(wert); return true;
            case ("modbus", "rahmenFormat"): c.IsModbusUseFrames = Bool(wert); return true;
            case ("modbus", "zeitBroadcast"): c.IsModbusbusTimeBroadcast = Bool(wert); return true;
            case ("modbus", "aesErzwingen"): c.IsModbusForceAesEncryption = Bool(wert); return true;
            case ("modbus", "baudRS232"): c.RS232Baudrate = U32(wert); return true;
            case ("modbus", "baudRS485"): c.RS485Baudrate = U32(wert); return true;
            case ("modbus", "empfangsTimeout"): c.UartReceiveTimeout = U16(wert); return true;
            case ("modbus", "geraeteAdresse"): c.ModbusDeviceAddress = U16(wert); return true;
            case ("modbus", "tcpPort"): c.ModbusTcpPort = U16(wert); return true;

            case ("ntp", "aktiv"): c.IsNTPEnabled = Bool(wert); return true;
            case ("ntp", "server"): c.NTPServerAddress = Text(wert); return true;
            case ("ntp", "zyklus"): c.NtpUpdatePeriod = U16(wert); return true;
            case ("ntp", "zeitzoneStunden"): c.Timezone = TimeSpan.FromHours((int)Zahl(wert)); return true;
            case ("ntp", "sommerzeit"): c.IsAutomaticDaylightSavingTime = Bool(wert); return true;

            case ("meldungen", "smtpHost"): c.SmtpHostAddress = Text(wert); return true;
            case ("meldungen", "smtpPort"): c.SmtpHostPort = U16(wert); return true;
            case ("meldungen", "smtpBenutzer"): c.SmtpUsername = Text(wert); return true;
            case ("meldungen", "smtpPasswort"): c.SmtpPassword = Text(wert); return true;
            case ("meldungen", "smtpVon"): c.SmtpFromMailAddress = Text(wert); return true;
            case ("meldungen", "smtpAn"): c.SmtpToMailAddress = Text(wert); return true;
            case ("meldungen", "samsonsRelay"): c.IsSamsonSmtpRelay = Bool(wert); return true;
            case ("meldungen", "smsNummer"): c.SmsRecipientNumber = Text(wert); return true;
            case ("meldungen", "text1"): c.NotifyTexts = ErsetzeText(c, 0, Text(wert)); return true;
            case ("meldungen", "text2"): c.NotifyTexts = ErsetzeText(c, 1, Text(wert)); return true;
            case ("meldungen", "text3"): c.NotifyTexts = ErsetzeText(c, 2, Text(wert)); return true;
            case ("meldungen", "verzoegerung"): c.MessageDelayTime = U16(wert); return true;
            case ("meldungen", "maxProTag"): c.MaxMessageCountPerDay = U8(wert); return true;

            case ("experte", "rs232Baud"): c.RS232Baudrate = U32(wert); return true;
            case ("experte", "rs485Baud"): c.RS485Baudrate = U32(wert); return true;
            case ("experte", "rs232Datenbits"): SetzeModus(c, true, Bool(wert), null, null); return true;
            case ("experte", "rs485Datenbits"): SetzeModus(c, false, Bool(wert), null, null); return true;
            case ("experte", "rs232Paritaet"): SetzeModus(c, true, null, (int)Zahl(wert), null); return true;
            case ("experte", "rs485Paritaet"): SetzeModus(c, false, null, (int)Zahl(wert), null); return true;
            case ("experte", "rs232Stoppbits"): SetzeModus(c, true, null, null, (int)Zahl(wert)); return true;
            case ("experte", "rs485Stoppbits"): SetzeModus(c, false, null, null, (int)Zahl(wert)); return true;
            case ("experte", "empfangsTimeout"): c.UartReceiveTimeout = U16(wert); return true;
            case ("experte", "ttlAktiv"): c.IsTTLActive = Bool(wert); return true;
            case ("experte", "slaveModus"): c.IsModbusUartAsSlave = Bool(wert); return true;

            case ("mbus", "aktiv"):
                c.SetOptionFlag2(GatewayConfigurationGgw.OptionFlags2Type.MinibusActive, Bool(wert));
                return true;
            case ("mbus", "startAdresse"): c.MinibusStartAddress = U8(wert); return true;
            case ("mbus", "verbindungsTimeout"): c.MinibusConnectionTimeout = U16(wert); return true;
            case ("mbus", "wmzIntervall"): c.WmzInterval = U16(wert); return true;
            case ("mbus", "reglerSchluessel"): c.ControllerKeyNumber = U16(wert); return true;
            case ("mbus", "wmzAdressen"):
            {
                JsonArray a = wert.AsArray();
                c.WmzAddress = new[] { U16(a[0]), U16(a[1]), U16(a[2]) };
                return true;
            }
            case ("mbus", "wmzModus"):
            {
                JsonArray a = wert.AsArray();
                c.WmzMode = new[] { U16(a[0]), U16(a[1]), U16(a[2]) };
                return true;
            }
            case ("mbus", "wmzTyp"):
            {
                JsonArray a = wert.AsArray();
                c.WmzType = new[] { U16(a[0]), U16(a[1]), U16(a[2]) };
                return true;
            }

            case ("tcpWeiterleitung", "domains"):
            {
                JsonArray a = wert.AsArray();
                for (int i = 0; i < c.RtuToTcpDomains.Length; i++)
                {
                    c.RtuToTcpDomains[i].Hostname = i < a.Count ? Text(a[i]["host"]) : "";
                    c.RtuToTcpDomains[i].Port = i < a.Count ? U16(a[i]["port"]) : (ushort)0;
                }
                return true;
            }
            case ("tcpWeiterleitung", "ips"):
            {
                JsonArray a = wert.AsArray();
                for (int i = 0; i < c.RtuToTcpIPs.Length; i++)
                {
                    c.RtuToTcpIPs[i].Ip = i < a.Count
                        ? System.Net.IPAddress.Parse(Text(a[i]["ip"]))
                        : System.Net.IPAddress.Any;
                    c.RtuToTcpIPs[i].Port = i < a.Count ? U16(a[i]["port"]) : (ushort)0;
                }
                return true;
            }
            case ("tcpWeiterleitung", "stations"):
            {
                JsonArray a = wert.AsArray();
                for (int i = 0; i < c.RtuToTcpStations.Length; i++)
                {
                    c.RtuToTcpStations[i].UnitId = i < a.Count ? U8(a[i]["unit"]) : (byte)0;
                    c.RtuToTcpStations[i].HostId = i < a.Count ? U8(a[i]["host"]) : (byte)0;
                }
                return true;
            }
            case ("tcpWeiterleitung", "timeout"): c.RtuToTcpTimeout = U16(wert); return true;
            case ("tcpWeiterleitung", "versuche"): c.RtuToTcpMaxRetries = U8(wert); return true;
            case ("tcpWeiterleitung", "blockierZeit"): c.RtuToTcpConnectionBlockTime = U16(wert); return true;
            case ("tcpWeiterleitung", "pufferGroesse"): c.RtuToTcpBufferSize = U32(wert); return true;

            case ("analog", "spannung"): c.IsAnalogSensorTypeVoltage = Bool(wert); return true;
            case ("analog", "schaltpegel"): c.AnalogThreshold = Dbl(wert); return true;
            case ("analog", "hysterese"): c.AnalogHysteresis = Dbl(wert); return true;
            case ("analog", "richtungAbwaerts"): c.IsAnalogDirectionDeceed = Bool(wert); return true;
        }
        return false;   // schreibgeschuetztes oder unbekanntes Feld - ignorieren
    }

    private static void SetzeModus(GatewayConfigurationGgw c, bool rs232, bool? daten, int? paritaet, int? stopp)
    {
        UartModus m = rs232 ? c.RS232Mode : c.RS485Mode;   // Kopie
        if (daten.HasValue) m.Datenbits = daten.Value;
        if (paritaet.HasValue) m.Paritaet = (byte)paritaet.Value;
        if (stopp.HasValue) m.Stoppbits = (byte)stopp.Value;
        if (rs232) c.RS232Mode = m; else c.RS485Mode = m;
    }

    private static string[] ErsetzeText(GatewayConfigurationGgw c, int index, string wert)
    {
        string[] texte = { "", "", "" };
        for (int i = 0; i < 3 && i < c.NotifyTexts.Length; i++)
        {
            texte[i] = c.NotifyTexts[i] ?? "";
        }
        texte[index] = wert ?? "";
        return texte;
    }
}
