using System;
using System.Net.Sockets;
using GWconfig.cls;

namespace GWconfig.comm;

public class DeviceConnection
{
	private Device d;

	public bool TcpOK { get; private set; }

	public bool FtpOK { get; private set; }

	public bool UdpOK { get; private set; }

	public bool ForceLogin { get; set; }

	public ushort LoginHazard { get; set; }

	public bool UseTCP
	{
		get
		{
			if (!TcpOK)
			{
				return false;
			}
			if (UdpOK && !ForceLogin)
			{
				return false;
			}
			return true;
		}
	}

	public DeviceConnection(Device d, bool isLokal = false)
	{
		this.d = d;
		UdpOK = isLokal;
	}

	public DeviceConnection(DeviceConnection o, Device d = null)
	{
		if (d != null)
		{
			this.d = d;
		}
		TcpOK = o.TcpOK;
		FtpOK = o.FtpOK;
		UdpOK = o.UdpOK;
		ForceLogin = o.ForceLogin;
		LoginHazard = o.LoginHazard;
	}

	public bool ProbeTcp()
	{
		DeviceTcpSession deviceTcpSession = new DeviceTcpSession(d);
		TcpOK = deviceTcpSession.Probe();
		return TcpOK;
	}

	public bool ProbeFtp()
	{
		TcpClient tcpClient = new TcpClient();
		try
		{
			IAsyncResult asyncResult = tcpClient.BeginConnect(d.ConfigurationOld.IPAdresse, 21, null, null);
			if (FtpOK = asyncResult.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(15.0)))
			{
				tcpClient.EndConnect(asyncResult);
				tcpClient.Close();
			}
		}
		catch (Exception)
		{
			FtpOK = false;
		}
		return FtpOK;
	}

	public DeviceConnectionSession GetUDPSession()
	{
		return new DeviceUdpSession(d);
	}

	public DeviceConnectionSession GetSession(bool preferUDP = false)
	{
		if (preferUDP && UdpOK)
		{
			return GetUDPSession();
		}
		if (UseTCP)
		{
			return new DeviceTcpSession(d);
		}
		return GetUDPSession();
	}

	public DeviceConnectionSession GetUpdateSession()
	{
		if (TcpOK)
		{
			return new DeviceTcpSession(d);
		}
		return GetUDPSession();
	}
}
