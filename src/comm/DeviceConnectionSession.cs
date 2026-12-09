// Linux-Port: Diese Klasse ersetzt das decompilierte UI-behaftete Original
// (GWconfig.comm/DeviceConnectionSession.cs). Sie enthaelt denselben
// Verbindungs-/Login-Ablauf, aber ohne WinForms-Dialoge: Anmeldedaten kommen aus
// device.ConfigurationOld, Fehlschlaege loesen Ausnahmen aus.
using System;
using System.Diagnostics;
using System.Net.Sockets;
using GWconfig.cls;
using GWconfig.comm.proto;

namespace GWconfig.comm;

public abstract class DeviceConnectionSession
{
    private const int LOGIN_TRY = 3;

    protected Device device;
    protected bool isConnected;
    protected byte[] dataSentBuffer;

    public bool IsStream { get; protected set; }
    public bool IsLoggedIn { get; protected set; }

    public DeviceConnectionSession(Device d)
    {
        device = d;
        IsStream = false;
        IsLoggedIn = false;
    }

    protected abstract bool connect();
    protected abstract void disconnect();

    public virtual bool IsConnected() => isConnected;

    public virtual void Close() => disconnect();
    public virtual void Destroy() => Close();

    public abstract bool Send(byte[] data, bool autoLogin = true);
    public abstract byte[] Receive(long Timeout = 5000L);

    public virtual byte[] Receive() => Receive(30000L);

    /// <summary>Empfaengt bis zum erwarteten Nachrichtentyp derselben MAC-Adresse.</summary>
    public byte[] Receive(PhysicalAddressExt mac, ProtoMessagesType msgType, long timeout = 5000L)
    {
        byte[] array = new byte[0];
        ProtoHeader protoHeader = new ProtoHeader();
        Stopwatch stopwatch = new Stopwatch();
        while (timeout > 0)
        {
            try
            {
                stopwatch.Restart();
                array = Receive(timeout);
                stopwatch.Stop();
                protoHeader.Parse(array);
                if (!protoHeader.MacAddr.Equals(mac))
                {
                    timeout -= stopwatch.ElapsedMilliseconds;
                    continue;
                }
                if (protoHeader.MessageType.Equals(ProtoMessagesType.LoginRequest))
                {
                    // Geraet fordert eine Anmeldung an (z. B. direkt nach dem Verbindungsaufbau).
                    // Anmelden und auf die erwartete Antwort weiter warten.
                    Login();
                    timeout -= stopwatch.ElapsedMilliseconds;
                    continue;
                }
                if (!protoHeader.MessageType.Equals(msgType))
                {
                    timeout -= stopwatch.ElapsedMilliseconds;
                    continue;
                }
                return array;
            }
            catch (SocketException) { throw; }
            catch (NotLoggedInException) { throw; }
            catch (Exception) { timeout -= stopwatch.ElapsedMilliseconds; }
        }
        if (timeout <= 0)
        {
            throw new SocketException(10060);
        }
        return array;
    }

    protected void checkHeader(byte[] data)
    {
        ProtoHeader protoHeader = new ProtoHeader();
        try
        {
            protoHeader.Parse(data);
        }
        catch (Exception)
        {
            throw new Exception("Telegramm Anfang und/oder Ende nicht erkannt");
        }
    }

    protected byte[] handleReceivedLoginRequest(PhysicalAddressExt mac, ProtoMessagesType msgType, long timeout)
    {
        IsLoggedIn = false;
        if (dataSentBuffer == null || dataSentBuffer.Length == 0)
        {
            throw new NotLoggedInException();
        }
        Login();
        Send(dataSentBuffer, autoLogin: false);
        return Receive(mac, msgType, timeout);
    }

    private void refreshLoginHazard(ref ProtoLogin pL)
    {
        pL.PasswordHazart = device.ProprietaryConnection.LoginHazard;
        pL.Username = device.ConfigurationOld.CurBenutzername;
        pL.Password = device.ConfigurationOld.CurPasswort;
    }

    /// <summary>Diagnose-Schalter: erzwingt NBO-Byteorder bzw. Klartextpasswort.</summary>
    public static bool LoginNbo;
    public static bool LoginPlain;

    /// <summary>Anmeldung mit den in der Konfiguration hinterlegten Zugangsdaten.</summary>
    public bool Login()
    {
        ProtoLoginResponse protoLoginResponse = new ProtoLoginResponse();
        bool gehasht = device.HasPasswordStoredHash && !LoginPlain;
        ProtoLogin protoLogin = new ProtoLogin(device.ConfigurationOld.CurBenutzername,
                                               device.ConfigurationOld.CurPasswort,
                                               device.ProprietaryConnection.LoginHazard,
                                               hashedpw: gehasht, nbo: LoginNbo);
        protoLogin.Header.MacAddr = device.MACAddress;

        if (IsLoggedIn)
        {
            return true;
        }
        if (!IsConnected())
        {
            connect();
        }
        for (int versuch = 0; versuch < LOGIN_TRY; versuch++)
        {
            if (string.IsNullOrEmpty(device.ConfigurationOld.CurBenutzername) ||
                string.IsNullOrEmpty(device.ConfigurationOld.CurPasswort))
            {
                throw new NotLoggedInException("Kein Benutzer und/oder Passwort gesetzt");
            }
            Send(protoLogin.GetBytes(), autoLogin: false);
            protoLoginResponse.Parse(Receive(device.MACAddress, ProtoMessagesType.LoginResponse, 5000L));
            IsLoggedIn = protoLoginResponse.IsLoggedIn;
            if (protoLoginResponse.IsHazertZero)
            {
                device.ProprietaryConnection.LoginHazard = 0;
            }
            if (IsLoggedIn)
            {
                return true;
            }
            refreshLoginHazard(ref protoLogin);
        }
        throw new NotLoggedInException("Login mehrfach Fehlgeschlagen");
    }
}

public class NotLoggedInException : Exception
{
    public NotLoggedInException() { }
    public NotLoggedInException(string message) : base(message) { }
}

public class NeedLoggedInException : Exception
{
    public NeedLoggedInException() { }
    public NeedLoggedInException(string message) : base(message) { }
}

public class ConnectionFailedException : Exception
{
    public ConnectionFailedException() { }
    public ConnectionFailedException(string message) : base(message) { }
}
