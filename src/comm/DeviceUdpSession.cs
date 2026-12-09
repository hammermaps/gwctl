using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using GWconfig.cls;
using GWconfig.comm.proto;

namespace GWconfig.comm;

internal class DeviceUdpSession : DeviceConnectionSession
{
	private const int PORT = 4800;

	private const int TIMEOUT_RECV = 30000;

	private UdpClient udpSock;

	private IPAddress nwInterface;

	private List<UdpClient> udpSender = new List<UdpClient>();

	private IPEndPoint epIn;

	private IPEndPoint epOut;

	public DeviceUdpSession(Device d, IPAddress nwInterface = null)
		: base(d)
	{
		if (nwInterface == null)
		{
			this.nwInterface = IPAddress.Any;
		}
		else
		{
			this.nwInterface = nwInterface;
		}
		epIn = new IPEndPoint(IPAddress.Any, 4800);
		epOut = new IPEndPoint(IPAddress.Broadcast, 4800);
	}

	~DeviceUdpSession()
	{
		disconnect();
	}

	protected override bool connect()
	{
		try
		{
			disconnect();
			udpSock = new UdpClient(new IPEndPoint(nwInterface, 4800));
			udpSock.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, 30000);
			udpSock.Client.ReceiveTimeout = 30000;
			if (nwInterface == IPAddress.Any)
			{
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				for (int i = 0; i < allNetworkInterfaces.Length; i++)
				{
					foreach (UnicastIPAddressInformation unicastAddress in allNetworkInterfaces[i].GetIPProperties().UnicastAddresses)
					{
						if (unicastAddress.Address.AddressFamily.Equals(AddressFamily.InterNetwork) && !unicastAddress.Address.Equals(IPAddress.Loopback))
						{
							try
							{
								UdpClient item = new UdpClient(new IPEndPoint(unicastAddress.Address, 4800));
								udpSender.Add(item);
							}
							catch (Exception)
							{
								continue;
							}
							break;
						}
					}
				}
			}
			isConnected = true;
		}
		catch (Exception)
		{
			isConnected = false;
			throw;
		}
		return isConnected;
	}

	protected override void disconnect()
	{
		try
		{
			foreach (UdpClient item in udpSender)
			{
				item.Close();
			}
			udpSender.Clear();
			if (udpSock != null)
			{
				udpSock.Close();
			}
		}
		catch (Exception)
		{
		}
	}

	public override bool Send(byte[] data, bool autoLogin = true)
	{
		if (!IsConnected())
		{
			connect();
		}
		if (autoLogin && device.ProprietaryConnection.ForceLogin)
		{
			Login();
		}
		if (autoLogin)
		{
			dataSentBuffer = data.ToArray();
		}
		if (udpSender.Count == 0)
		{
			udpSock.Send(data, data.Length, epOut);
		}
		else
		{
			foreach (UdpClient item in udpSender)
			{
				item.Send(data, data.Length, epOut);
			}
		}
		return true;
	}

	public override byte[] Receive(long timeout)
	{
		new ProtoHeader();
		if (!IsConnected())
		{
			connect();
		}
		udpSock.Client.ReceiveTimeout = (int)timeout;
		byte[] array = udpSock.Receive(ref epIn);
		checkHeader(array);
		return array;
	}
}
