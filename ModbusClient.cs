// Modbus-TCP-Client: Zugriff auf Gateway-Register und (ueber Unit-Routing)
// auf Regler hinter dem Gateway.
//
// Rahmen: MBAP (TransactionId, ProtocolId=0, Length, UnitId) + PDU.
// Verschluesselung: optional AES-256 mit Schluessel SHA-256(Passwort) und
// Zero-Padding - Verfahren wie CryptoHelper des Konfigurators. Das Geraet kennt
// zusaetzlich einen "Modbus AES Init Key" (im Konfigurator nur als SHA-256-Hash
// gespeichert); damit laesst sich CBC mit diesem Hash als IV fahren. Beide
// Varianten sind NICHT belegt (Firmware nennt nur "encrypted AES Modbus TCP
// data") - deshalb --aes-mode und --aes-probe.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace gwctl;

public class ModbusAntwort
{
    public int Unit { get; set; }
    public int Funktion { get; set; }
    public ushort[] Werte { get; set; } = Array.Empty<ushort>();
    public bool[] Bits { get; set; } = Array.Empty<bool>();
    public int Ausnahme { get; set; }          // 0 = ok, sonst Exception-Code
    public string AusnahmeText => Ausnahme switch
    {
        0 => "ok",
        1 => "unzulaessige Funktion",
        2 => "unzulaessige Adresse",
        3 => "unzulaessiger Wert",
        4 => "Slave-Fehler",
        6 => "Slave besetzt",
        11 => "Gateway-Pfad nicht verfuegbar (kein Ziel fuer Unit-ID)",
        _ => $"Exception {Ausnahme}",
    };
}

public class ModbusClient : IDisposable
{
    private readonly TcpClient _client;
    private readonly NetworkStream _strom;
    private readonly byte[] _aesKey;
    private readonly byte[] _aesIv;          // null = ECB
    private ushort _transaktion;

    public ModbusClient(string host, int port, string aesPasswort = null, int timeoutMs = 5000,
                        string aesInitKeyHex = null, string aesModus = null)
    {
        _client = new TcpClient();
        try
        {
            if (!_client.ConnectAsync(host, port).Wait(timeoutMs))
            {
                throw new TimeoutException($"Verbindung zu {host}:{port} nach {timeoutMs} ms nicht aufgebaut");
            }
        }
        catch (AggregateException ex)
        {
            Exception grund = ex.InnerException ?? ex;
            throw new System.IO.IOException($"Verbindung zu {host}:{port} nicht moeglich: {grund.Message}");
        }
        _client.ReceiveTimeout = timeoutMs;
        _strom = _client.GetStream();
        _strom.ReadTimeout = timeoutMs;
        if (!string.IsNullOrEmpty(aesPasswort))
        {
            _aesKey = SHA256.HashData(Encoding.ASCII.GetBytes(aesPasswort));
        }
        if (_aesKey != null)
        {
            byte[] initKey = null;
            if (!string.IsNullOrWhiteSpace(aesInitKeyHex))
            {
                initKey = ParseHex(aesInitKeyHex);
            }
            string modus = (aesModus ?? (initKey == null ? "ecb" : "cbc")).ToLowerInvariant();
            if (modus == "cbc")
            {
                byte[] iv = initKey ?? new byte[16];
                _aesIv = new byte[16];
                Array.Copy(iv, _aesIv, Math.Min(16, iv.Length));
            }
            else if (modus != "ecb")
            {
                throw new ArgumentException($"unbekannter AES-Modus '{modus}' (ecb|cbc)");
            }
        }
    }

    private static byte[] ParseHex(string text)
    {
        string bereinigt = text.Replace(" ", "").Replace(":", "").Replace("-", "");
        if (bereinigt.Length % 2 != 0 || bereinigt.Length == 0)
        {
            throw new ArgumentException("Init-Key muss eine gerade Anzahl Hex-Zeichen haben");
        }
        byte[] bytes = new byte[bereinigt.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(bereinigt.Substring(i * 2, 2), 16);
        }
        return bytes;
    }

    public bool Verschluesselt => _aesKey != null;

    // ---------------------------------------------------------------- Lesen

    public ModbusAntwort Lesen(string funktion, int unit, int start, int anzahl)
    {
        byte fc = funktion switch
        {
            "coils" or "coil" or "fc1" => (byte)1,
            "discrete" or "fc2" => (byte)2,
            "holding" or "hr" or "fc3" => (byte)3,
            "input" or "ir" or "fc4" => (byte)4,
            _ => throw new ArgumentException($"unbekannte Funktion '{funktion}' (fc1,fc2,fc3,fc4)"),
        };
        byte[] pdu = new byte[5];
        pdu[0] = fc;
        pdu[1] = (byte)(start >> 8);
        pdu[2] = (byte)start;
        pdu[3] = (byte)(anzahl >> 8);
        pdu[4] = (byte)anzahl;
        ModbusAntwort antwort = Senden(unit, pdu);
        // Antworten auf Bit-Funktionen enthalten immer volle Bytes (bis zu 8 Bits);
        // fuer Aufrufer zaehlt aber genau die angeforderte Anzahl.
        if (antwort.Bits.Length > anzahl)
        {
            antwort.Bits = antwort.Bits.Take(anzahl).ToArray();
        }
        if (antwort.Werte.Length > anzahl)
        {
            antwort.Werte = antwort.Werte.Take(anzahl).ToArray();
        }
        return antwort;
    }

    // ---------------------------------------------------------------- Schreiben

    public ModbusAntwort SchreibenEinzel(int unit, int adresse, ushort wert)
    {
        byte[] pdu = { 6, (byte)(adresse >> 8), (byte)adresse, (byte)(wert >> 8), (byte)wert };
        return Senden(unit, pdu);
    }

    public ModbusAntwort SchreibenMehrfach(int unit, int adresse, ushort[] werte)
    {
        byte[] pdu = new byte[6 + werte.Length * 2];
        pdu[0] = 16;
        pdu[1] = (byte)(adresse >> 8);
        pdu[2] = (byte)adresse;
        pdu[3] = (byte)(werte.Length >> 8);
        pdu[4] = (byte)werte.Length;
        pdu[5] = (byte)(werte.Length * 2);
        for (int i = 0; i < werte.Length; i++)
        {
            pdu[6 + i * 2] = (byte)(werte[i] >> 8);
            pdu[7 + i * 2] = (byte)werte[i];
        }
        return Senden(unit, pdu);
    }

    // ---------------------------------------------------------------- Transport

    private ModbusAntwort Senden(int unit, byte[] pdu)
    {
        _transaktion++;
        byte[] mbap = new byte[7];
        mbap[0] = (byte)(_transaktion >> 8);
        mbap[1] = (byte)_transaktion;
        mbap[2] = 0;
        mbap[3] = 0;
        ushort laenge = (ushort)(pdu.Length + 1);
        mbap[4] = (byte)(laenge >> 8);
        mbap[5] = (byte)laenge;
        mbap[6] = (byte)unit;

        byte[] rahmen = new byte[mbap.Length + pdu.Length];
        mbap.CopyTo(rahmen, 0);
        pdu.CopyTo(rahmen, mbap.Length);

        if (_aesKey != null)
        {
            // Nur die PDU verschluesseln (Annahme, nicht belegt), MBAP bleibt lesbar.
            byte[] chiffrat = Verschluesseln(pdu);
            laenge = (ushort)(chiffrat.Length + 1);
            rahmen = new byte[7 + chiffrat.Length];
            mbap[0] = (byte)(_transaktion >> 8);
            mbap[1] = (byte)_transaktion;
            mbap[2] = 0;
            mbap[3] = 0;
            mbap[4] = (byte)(laenge >> 8);
            mbap[5] = (byte)laenge;
            mbap[6] = (byte)unit;
            mbap.CopyTo(rahmen, 0);
            chiffrat.CopyTo(rahmen, 7);
        }

        _strom.Write(rahmen, 0, rahmen.Length);
        _strom.Flush();

        byte[] kopf = LeseGenau(7);
        int antwortLaenge = (kopf[4] << 8) | kopf[5];
        byte[] rumpf = LeseGenau(antwortLaenge - 1);
        if (_aesKey != null)
        {
            if (rumpf.Length < 16)
            {
                throw new InvalidOperationException(
                    $"Antwort {rumpf.Length} Byte ({Convert.ToHexString(rumpf).ToLowerInvariant()}) - " +
                    "zu kurz fuer AES, Gegenstelle antwortet im Klartext");
            }
            rumpf = Entschluesseln(rumpf, pdu.Length);
        }
        try
        {
            return Zerlegen(kopf[6], rumpf);
        }
        catch (Exception ex) when (ex is IndexOutOfRangeException or ArgumentException)
        {
            throw new InvalidOperationException($"Antwort nicht interpretierbar ({rumpf.Length} Byte): {ex.Message}");
        }
    }

    private byte[] LeseGenau(int anzahl)
    {
        byte[] puffer = new byte[anzahl];
        int gelesen = 0;
        while (gelesen < anzahl)
        {
            int n = _strom.Read(puffer, gelesen, anzahl - gelesen);
            if (n <= 0)
            {
                throw new System.IO.IOException("Verbindung waehrend der Antwort geschlossen");
            }
            gelesen += n;
        }
        return puffer;
    }

    private static ModbusAntwort Zerlegen(int unit, byte[] pdu)
    {
        ModbusAntwort a = new ModbusAntwort { Unit = unit, Funktion = pdu[0] & 0x7F };
        if ((pdu[0] & 0x80) != 0)
        {
            a.Ausnahme = pdu.Length > 1 ? pdu[1] : 255;
            return a;
        }
        int fc = pdu[0];
        if (fc is 1 or 2)
        {
            int anzahlBytes = pdu[1];
            List<bool> bits = new List<bool>();
            for (int i = 0; i < anzahlBytes; i++)
            {
                for (int b = 0; b < 8; b++)
                {
                    bits.Add((pdu[2 + i] & (1 << b)) != 0);
                }
            }
            a.Bits = bits.ToArray();
            return a;
        }
        if (fc is 3 or 4)
        {
            int anzahlBytes = pdu[1];
            ushort[] werte = new ushort[anzahlBytes / 2];
            for (int i = 0; i < werte.Length; i++)
            {
                werte[i] = (ushort)((pdu[2 + i * 2] << 8) | pdu[3 + i * 2]);
            }
            a.Werte = werte;
            return a;
        }
        if (fc is 5 or 6)
        {
            a.Werte = new[] { (ushort)((pdu[3] << 8) | pdu[4]) };
            return a;
        }
        if (fc is 15 or 16)
        {
            a.Werte = new[] { (ushort)((pdu[3] << 8) | pdu[4]) };
            return a;
        }
        return a;
    }

    private byte[] Verschluesseln(byte[] daten)
    {
        using Aes aes = Aes.Create();
        aes.Key = _aesKey;
        aes.Mode = _aesIv == null ? CipherMode.ECB : CipherMode.CBC;
        if (_aesIv != null)
        {
            aes.IV = _aesIv;
        }
        aes.Padding = PaddingMode.Zeros;
        int laenge = (daten.Length + 15) / 16 * 16;
        byte[] puffer = new byte[laenge];
        daten.CopyTo(puffer, 0);
        using ICryptoTransform t = aes.CreateEncryptor();
        return t.TransformFinalBlock(puffer, 0, puffer.Length);
    }

    private byte[] Entschluesseln(byte[] chiffrat, int erwartet)
    {
        using Aes aes = Aes.Create();
        aes.Key = _aesKey;
        aes.Mode = _aesIv == null ? CipherMode.ECB : CipherMode.CBC;
        if (_aesIv != null)
        {
            aes.IV = _aesIv;
        }
        aes.Padding = PaddingMode.None;
        int laenge = chiffrat.Length / 16 * 16;
        if (laenge == 0)
        {
            throw new InvalidOperationException("Antwort zu kurz fuer AES-Entschluesselung");
        }
        using ICryptoTransform t = aes.CreateDecryptor();
        byte[] klar = t.TransformFinalBlock(chiffrat, 0, laenge);
        byte[] ergebnis = new byte[Math.Min(erwartet, klar.Length)];
        Array.Copy(klar, ergebnis, ergebnis.Length);
        return ergebnis;
    }

    public void Dispose()
    {
        _strom?.Dispose();
        _client?.Dispose();
    }
}
