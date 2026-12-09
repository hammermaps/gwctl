// Gateway-Service: gemeinsame Logik fuer CLI und Server-Modus.
// Kapselt Geraetesuche, Direktverbindung, Login sowie Konfiguration lesen/schreiben.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using GWconfig.cls;
using GWconfig.comm;
using GWconfig.comm.proto;

namespace gwctl;

public class DeviceRequest
{
    public string Ip { get; set; }
    public int Port { get; set; } = 4801;
    public string Mac { get; set; }
    public string User { get; set; } = "Admin";
    public string Password { get; set; } = "";
    public bool NoScan { get; set; }
    public int TimeoutMs { get; set; } = 15000;
}

public class DeviceInfo
{
    public string Mac { get; set; }
    public int Type { get; set; }
    public string Firmware { get; set; }
    public string Hardware { get; set; }
    public string Name { get; set; }
    public string Ip { get; set; }
    public int Port { get; set; }
    public int LoginHazard { get; set; }
    public string Source { get; set; }
}

/// <summary>Ein Debug-Telegramm (Typ 'M') des Geraets, nach dem Layout aus comm_proto.parseDebugMsg.</summary>
public class DebugFrame
{
    public uint Nummer { get; set; }
    public long Zeit { get; set; }
    public int Typ { get; set; }
    public string Ip { get; set; }
    public int Port { get; set; }
    public string Beschreibung { get; set; } = "";
    public int P1 { get; set; }
    public int P2 { get; set; }
    public int P3 { get; set; }
    public byte[] Daten { get; set; } = Array.Empty<byte>();

    public string TypName => Typ switch
    {
        0 => "Trigger", 1 => "Error", 2 => "Message", 3 => "UartOut", 4 => "UartIn",
        5 => "TcpIn", 6 => "TcpOut", 7 => "TcpDirect", 8 => "ModemState",
        9 => "TcpAesOut", 10 => "TcpAesIn", 11 => "ModemInfo", 12 => "EMailSms",
        13 => "ADC", 14 => "PortalInfo", 15 => "PortalPush", 16 => "PortalError",
        17 => "TcpPortalIn", 18 => "TcpPortalOut", 19 => "UartMinibusIn",
        20 => "UartMinibusOut", 21 => "ControllerParams", 22 => "ControllerParamsChange",
        23 => "SspModuleInfo", 24 => "SspModuleError",
        _ => "Typ" + Typ,
    };

    /// <summary>Enthaelt die Nutzlast einen eingebetteten KTWM-Rahmen?</summary>
    public string RahmenArt
    {
        get
        {
            if (Daten.Length >= 6 && Daten[0] == 'K' && Daten[1] == 'T' && Daten[2] == 'W' && Daten[3] == 'M')
            {
                return "KTWM" + (char)Daten[4] + (char)Daten[5];
            }
            return null;
        }
    }
}

public static class Gateway
{
    public const int PortUdp = 4800;
    public const int PortTcp = 4801;

    // ---------------------------------------------------------------- Suche

    public static List<DeviceInfo> Scan(int timeoutSeconds, string broadcast = "255.255.255.255")
    {
        List<DeviceInfo> gefunden = new List<DeviceInfo>();
        byte[] frame = GWconfig.comm.comm_proto.createScan();
        using UdpClient udp = new UdpClient();
        udp.EnableBroadcast = true;
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        udp.Client.ReceiveTimeout = timeoutSeconds * 1000;
        udp.Send(frame, frame.Length, new IPEndPoint(IPAddress.Parse(broadcast), PortUdp));

        DateTime ende = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < ende)
        {
            IPEndPoint absender = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                byte[] antwort = udp.Receive(ref absender);
                Device dev = AusScan(antwort);
                if (dev == null)
                {
                    continue;
                }
                dev.ConfigurationOld.IPAdresse = absender.Address;
                DeviceInfo info = ZuInfo(dev, "udp-scan");
                info.Ip = absender.Address.ToString();
                info.Port = PortTcp;
                gefunden.Add(info);
            }
            catch (SocketException)
            {
                break;
            }
        }
        return gefunden;
    }

    /// <summary>TCP-Direktscan: Identifikation ohne Broadcast (Port 4801, Rahmen KTWM2T).</summary>
    public static DeviceInfo Probe(DeviceRequest anfrage)
    {
        Device dev = Resolve(anfrage);
        return ZuInfo(dev, anfrage.Mac != null ? "direct-mac" : "tcp-scan");
    }

    public static Device Resolve(DeviceRequest anfrage)
    {
        if (string.IsNullOrWhiteSpace(anfrage.Ip))
        {
            throw new ArgumentException("ip fehlt");
        }
        IPAddress adresse = IPAddress.Parse(anfrage.Ip);
        ushort port = (ushort)anfrage.Port;
        Device dev;

        if (!string.IsNullOrWhiteSpace(anfrage.Mac))
        {
            PhysicalAddressExt phys = new PhysicalAddressExt(PhysicalAddressExt.ConvertToAddressBytes(anfrage.Mac));
            dev = new DeviceGGW(new Device(phys, 0, 0, 0));
        }
        else
        {
            dev = null;
            if (!anfrage.NoScan)
            {
                dev = ScanNachIp(adresse, 2);
            }
            dev ??= TcpScan(adresse, port);
            if (dev == null)
            {
                throw new InvalidOperationException(
                    $"Gerät {adresse}:{port} antwortet weder auf UDP- noch auf TCP-Scan; mac angeben");
            }
        }
        dev.ConfigurationOld.IPAdresse = adresse;
        dev.ConfigurationOld.PortNummer = port;
        dev.ConfigurationOld.CurBenutzername = anfrage.User ?? "Admin";
        dev.ConfigurationOld.CurPasswort = anfrage.Password ?? "";
        return dev;
    }

    private static Device ScanNachIp(IPAddress ip, int timeout)
    {
        byte[] frame = GWconfig.comm.comm_proto.createScan();
        using UdpClient udp = new UdpClient();
        udp.EnableBroadcast = true;
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        udp.Client.ReceiveTimeout = timeout * 1000;
        udp.Send(frame, frame.Length, new IPEndPoint(IPAddress.Broadcast, PortUdp));
        DateTime ende = DateTime.UtcNow.AddSeconds(timeout);
        while (DateTime.UtcNow < ende)
        {
            IPEndPoint absender = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                byte[] antwort = udp.Receive(ref absender);
                if (!absender.Address.Equals(ip))
                {
                    continue;
                }
                return AusScan(antwort);
            }
            catch (SocketException)
            {
                break;
            }
        }
        return null;
    }

    private static Device TcpScan(IPAddress ip, ushort port)
    {
        Device platzhalter = new Device();
        platzhalter.ConfigurationOld.IPAdresse = ip;
        platzhalter.ConfigurationOld.PortNummer = port;
        DeviceTcpSession sitzung = new DeviceTcpSession(platzhalter);
        try
        {
            sitzung.Send(GWconfig.comm.comm_proto.createScan(2), autoLogin: false);
            DateTime ende = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < ende)
            {
                byte[] antwort = sitzung.Receive(3000L);
                ProtoHeader kopf = new ProtoHeader();
                kopf.Parse(antwort);
                if (kopf.MessageType.Equals(ProtoMessagesType.ScanReply))
                {
                    Device dev = AusScan(antwort);
                    if (dev != null)
                    {
                        dev.ConfigurationOld.IPAdresse = ip;
                        dev.ConfigurationOld.PortNummer = port;
                    }
                    return dev;
                }
            }
            return null;
        }
        catch (Exception)
        {
            return null;   // Verbindungsaufbau gescheitert -> Resolve meldet es eindeutig
        }
        finally
        {
            sitzung.Close();
        }
    }

    private static Device AusScan(byte[] frame)
    {
        Device dev = new Device();
        new ProtoScanReply(ref dev, frame);
        return dev.Type switch
        {
            5017 or 5022 => new DeviceSAMIO(dev),
            5018 => new DeviceREGCOM(dev),
            5020 => new DeviceDFUE(dev),
            _ => new DeviceGGW(dev),
        };
    }

    private static DeviceInfo ZuInfo(Device dev, string quelle)
    {
        return new DeviceInfo
        {
            Mac = dev.MACAddress.ToDotString(),
            Type = dev.Type,
            Firmware = dev.FirmwareVersion.ToString(),
            Hardware = dev.HardwareVersion.ToString(),
            Name = dev.ConfigurationOld.Name,
            Ip = dev.ConfigurationOld.IPAdresse?.ToString(),
            Port = dev.ConfigurationOld.PortNummer,
            LoginHazard = dev.ProprietaryConnection.LoginHazard,
            Source = quelle,
        };
    }

    // ---------------------------------------------------------------- Sitzung

    public static DeviceTcpSession Open(DeviceRequest anfrage, Device dev = null)
    {
        dev ??= Resolve(anfrage);
        DeviceTcpSession sitzung = new DeviceTcpSession(dev);
        sitzung.Send(Array.Empty<byte>(), autoLogin: false);   // Verbindungsaufbau
        sitzung.Login();
        return sitzung;
    }

    // ---------------------------------------------------------------- Konfiguration

    /// <summary>Liest die Konfiguration und liefert den vollstaendigen Rahmen (KTWM…0x55).</summary>
    public static byte[] ReadConfig(DeviceRequest anfrage)
    {
        Device dev = Resolve(anfrage);
        DeviceTcpSession sitzung = Open(anfrage, dev);
        try
        {
            byte[] request = new ProtoConfigRequest(dev, factoryData: false, crypted: true, withPassword: true).GetBytes();
            sitzung.Send(request, autoLogin: false);
            return sitzung.Receive(dev.MACAddress, ProtoMessagesType.ConfigRequestReply, anfrage.TimeoutMs);
        }
        finally
        {
            sitzung.Close();
        }
    }

    /// <summary>Schreibt einen zuvor gelesenen Rahmen in das Geraet (Typ 'K' -> 'S').</summary>
    public static void WriteConfig(DeviceRequest anfrage, byte[] rahmen)
    {
        if (rahmen == null || rahmen.Length < 13 || Encoding.ASCII.GetString(rahmen, 0, 4) != "KTWM")
        {
            throw new ArgumentException("ungueltiger Konfigurationsrahmen");
        }
        if (rahmen[5] != (byte)'K')
        {
            throw new ArgumentException("Rahmen ist kein Konfigurationsreply (Typ 'K')");
        }
        byte[] sende = (byte[])rahmen.Clone();
        sende[5] = (byte)'S';

        Device dev = Resolve(anfrage);
        DeviceTcpSession sitzung = Open(anfrage, dev);
        try
        {
            sitzung.Send(sende, autoLogin: false);
            sitzung.Receive(dev.MACAddress, ProtoMessagesType.Acknowledment, anfrage.TimeoutMs);
        }
        finally
        {
            sitzung.Close();
        }
    }

    // ---------------------------------------------------------------- Debug

    /// <summary>Baut den Debug-Trigger (Typ 'D', Version 50) mit allen Kategorien.</summary>
    public static byte[] DebugTrigger(Device dev, ushort flags = 0xFFFF)
    {
        byte[] mac = dev.MACAddress.GetAddressBytes();
        System.IO.MemoryStream ms = new System.IO.MemoryStream();
        ms.Write(Encoding.ASCII.GetBytes("KTWM"), 0, 4);
        ms.WriteByte(50);                                    // 0x32
        ms.WriteByte((byte)'D');
        ms.Write(mac, 0, 6);
        ms.WriteByte((byte)(flags >> 8));                    // Flags in Netzwerk-Byteorder
        ms.WriteByte((byte)(flags & 0xFF));
        ms.Write(new byte[4], 0, 4);                         // Ziel-IP 0.0.0.0 = gleiche Sitzung
        ms.Write(new byte[2], 0, 2);                         // Ziel-Port 0
        ms.WriteByte(0x55);
        return ms.ToArray();
    }

    /// <summary>Zerlegt ein Debug-Telegramm gemaess comm_proto.parseDebugMsg (Modelle != 5013).</summary>
    public static DebugFrame ParseDebug(byte[] f)
    {
        if (f.Length < 36 || f[0] != 'K' || f[1] != 'T' || f[2] != 'W' || f[3] != 'M')
        {
            throw new ArgumentException("kein KTWM-Rahmen");
        }
        if (f[5] != (byte)'M')
        {
            throw new ArgumentException("kein Debug-Telegramm");
        }
        DebugFrame e = new DebugFrame
        {
            Nummer = BitConverter.ToUInt32(f, 12),
            Typ = BitConverter.ToUInt16(f, 30),
            Zeit = BitConverter.ToUInt32(f, 32),
        };
        int p = 36;
        if (e.Typ is 5 or 6 or 9 or 10 or 17 or 18)
        {
            e.Ip = $"{f[39]}.{f[38]}.{f[37]}.{f[36]}";
            e.Port = BitConverter.ToUInt16(f, 52);
            p = 54;
        }
        int laenge = f[p];
        e.Beschreibung = Encoding.UTF8.GetString(f, p + 1, Math.Min(laenge, f.Length - p - 1));
        p += laenge + 1;
        e.P1 = BitConverter.ToUInt16(f, p);
        p += 2;
        e.P2 = BitConverter.ToUInt16(f, p);
        p += 2;
        e.P3 = BitConverter.ToUInt16(f, p);
        p += 5;
        int datenLaenge = BitConverter.ToUInt16(f, p);
        p += 2;
        int nutzbar = Math.Max(0, Math.Min(datenLaenge, f.Length - p - 1));
        e.Daten = f.Skip(p).Take(nutzbar).ToArray();
        return e;
    }

    /// <summary>Abonniert den Debug-Stream und sammelt Telegramme bis zum Zeitlimit.</summary>
    public static List<DebugFrame> WatchDebug(DeviceRequest anfrage, int sekunden,
                                              Func<DebugFrame, bool> filter, out int empfangen)
    {
        Device dev = Resolve(anfrage);
        DeviceTcpSession sitzung = Open(anfrage, dev);
        List<DebugFrame> liste = new List<DebugFrame>();
        empfangen = 0;
        try
        {
            sitzung.Send(DebugTrigger(dev), autoLogin: false);
            DateTime ende = DateTime.UtcNow.AddSeconds(sekunden);
            while (DateTime.UtcNow < ende)
            {
                try
                {
                    byte[] roh = sitzung.Receive(dev.MACAddress, ProtoMessagesType.DebugMessage, 1000);
                    if (roh == null || roh.Length < 13)
                    {
                        continue;
                    }
                    empfangen++;
                    DebugFrame e = ParseDebug(roh);
                    if (filter == null || filter(e))
                    {
                        liste.Add(e);
                    }
                }
                catch (TimeoutException)
                {
                    continue;   // kein Telegramm im Zeitfenster
                }
                catch (SocketException)
                {
                    continue;   // Receive-Timeout der Sitzung
                }
            }
        }
        finally
        {
            sitzung.Close();
        }
        return liste;
    }

    // ---------------------------------------------------------------- Masken

    /// <summary>Liest die Konfiguration und liefert den geparsten Feldsatz (null bei alter Struktur).</summary>
    public static (byte[] rahmen, GWconfig.cls.GatewayConfigurationGgw cfg, string fehler) ReadConfigModel(DeviceRequest anfrage)
    {
        byte[] rahmen = ReadConfig(anfrage);
        bool ok = ConfigModel.TryParse(rahmen, out GWconfig.cls.GatewayConfigurationGgw cfg, out string fehler);
        return (rahmen, ok ? cfg : null, fehler);
    }

    /// <summary>Schreibt Felder: Basis lesen (falls nicht uebergeben), anwenden, zurueckschreiben.</summary>
    public static byte[] WriteConfigModel(DeviceRequest anfrage, System.Text.Json.Nodes.JsonObject felder,
                                          byte[] basis = null)
    {
        basis ??= ReadConfig(anfrage);
        if (!ConfigModel.TryParse(basis, out GWconfig.cls.GatewayConfigurationGgw cfg, out string fehler))
        {
            throw new InvalidOperationException("Konfiguration nicht lesbar: " + fehler);
        }
        List<string> gesetzt = ConfigModel.Schreiben(cfg, felder);
        if (gesetzt.Count == 0)
        {
            throw new ArgumentException("keine bekannten Felder uebergeben");
        }
        byte[] neu = ConfigModel.Rahmen(basis, cfg);
        WriteConfig(anfrage, neu);
        return neu;
    }

    /// <summary>Wandelt einen Rahmen in das .ktc-Dateiformat (fuer die Ablage in PHP).</summary>
    public static byte[] ToKtc(byte[] rahmen)
    {
        GwConfigFile datei = new GwConfigFile("/dev/null", rahmen);
        // GwConfigFile.save() schreibt in eine Datei; hier identisch aufbauen:
        bool crypted = datei.IsCrypted;
        bool hashed = datei.IsHashedPassword;
        byte pad = rahmen.Length >= 2 && rahmen[4] >= 52 ? rahmen[^2] : (byte)0;
        System.IO.MemoryStream ms = new System.IO.MemoryStream();
        ms.WriteByte(1);
        ms.WriteByte((byte)((crypted ? 1 : 0) | (hashed ? 2 : 0)));
        ms.WriteByte(pad);
        ms.Write(rahmen, 0, rahmen.Length);
        return ms.ToArray();
    }
}
