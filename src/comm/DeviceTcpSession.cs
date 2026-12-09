using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using GWconfig.cls;
using GWconfig.comm.proto;

namespace GWconfig.comm;

public class DeviceTcpSession : DeviceConnectionSession
{
	private const int PORT = 4801;

	private const int TIMEOUT_RECV = 65000;

	private const int TIMEOUT_CONNECT = 8000;

	private TcpClient m_TcpClient;

	private Device curDevice;

	private byte[] m_buffer;

	public TcpClient TcpclientObj
	{
		get
		{
			return m_TcpClient;
		}
		set
		{
			m_TcpClient = value;
		}
	}

	public DeviceTcpSession(Device d)
		: base(d)
	{
		curDevice = d;
		IsStream = true;
	}

	public DeviceTcpSession(geraet g)
		: this(new Device(g))
	{
	}

	protected override bool connect()
	{
		try
		{
			disconnect();
			m_buffer = new byte[1024];
			m_TcpClient = new TcpClient();
			// Verbindungsaufbau mit Zeitlimit: das Connect des Betriebssystems kann bei
			// nicht erreichbaren Adressen minutenlang blockieren.
			System.Threading.Tasks.Task verbinden = m_TcpClient.ConnectAsync(
				new IPEndPoint(curDevice.ConfigurationOld.IPAdresse, curDevice.ConfigurationOld.PortNummer));
			if (!verbinden.Wait(TIMEOUT_CONNECT))
			{
				throw new SocketException(10060);
			}
			m_TcpClient.ReceiveTimeout = 65000;
			m_TcpClient.SendTimeout = 20000;
			isConnected = true;
		}
		catch (Exception)
		{
			isConnected = false;
			throw;
		}
		return isConnected;
	}

	public override bool IsConnected()
	{
		if (isConnected)
		{
			return m_TcpClient.Connected;
		}
		return false;
	}

	protected override void disconnect()
	{
		try
		{
			if (m_TcpClient != null)
			{
				m_TcpClient.Client.Close();
				m_TcpClient.Close();
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			m_buffer = null;
			m_TcpClient = null;
			IsLoggedIn = false;
			isConnected = false;
		}
	}

	public override bool Send(byte[] data, bool autoLogin = true)
	{
		try
		{
			if (!IsConnected())
			{
				connect();
			}
			if (m_TcpClient.Client.Poll(1, SelectMode.SelectRead))
			{
				_ = m_TcpClient.Client.Available;
			}
			if (autoLogin)
			{
				Login();
				dataSentBuffer = data.ToArray();
			}
			m_TcpClient.Client.Send(BitConverter.GetBytes(Convert.ToUInt16(data.Length)).Concat(data).ToArray());
			return true;
		}
		catch (Exception innerException)
		{
			throw new Exception("TCP: Telegramm versenden fehlgeschlagen", innerException);
		}
	}

	public bool Send(byte[] data, int length)
	{
		byte[] array = new byte[length];
		Array.Copy(data, array, length);
		return Send(array);
	}

	public override byte[] Receive(long Timeout = 5000L)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		try
		{
			if (!isConnected || !m_TcpClient.Connected)
			{
				connect();
			}
			while (m_TcpClient.Available == 0)
			{
				if (num3 > Timeout / 10)
				{
					throw new SocketException(10060);
				}
				Thread.Sleep(10);
				num3++;
			}
			m_TcpClient.Client.Receive(m_buffer, 2, SocketFlags.None);
			num2 = BitConverter.ToUInt16(m_buffer, 0);
			byte[] array = new byte[num2];
			num = 0;
			new ProtoHeader();
			for (; num < num2; num += m_TcpClient.Client.Receive(array, num, num2 - num, SocketFlags.None))
			{
			}
			checkHeader(array);
			return array;
		}
		catch (SocketException)
		{
			throw;
		}
		catch (Exception innerException)
		{
			disconnect();
			throw new Exception("TCP: Fehler beim Empfangen, Verbindung getrennt", innerException);
		}
	}

	public bool Probe()
	{
		try
		{
			if (!isConnected || !m_TcpClient.Connected)
			{
				connect();
			}
			IPAddress iPAdresse = curDevice.ConfigurationOld.IPAdresse;
			ushort portNummer = curDevice.ConfigurationOld.PortNummer;
			byte[] array = comm_proto.createScan(2);
			m_TcpClient.Client.Send(BitConverter.GetBytes(Convert.ToUInt16(array.Length)));
			m_TcpClient.Client.Send(array);
			new ProtoScanReply(ref curDevice, Receive());
			curDevice.ConfigurationOld.IPAdresse = iPAdresse;
			curDevice.ConfigurationOld.PortNummer = portNummer;
		}
		catch (Exception)
		{
			return false;
		}
		return true;
	}
}
