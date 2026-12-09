using System;
using System.Net;
using System.Net.Sockets;

namespace GWconfig.cls;

public class IPAddressExt : IPAddress
{
	public IPAddressExt(byte[] a)
		: base(a)
	{
	}

	public IPAddressExt(long a)
		: base(a)
	{
	}

	public IPAddressExt(IPAddress ip)
		: base(ip.GetAddressBytes())
	{
	}

	public uint GetInt()
	{
		if (AddressFamily != AddressFamily.InterNetwork)
		{
			return 0u;
		}
		return (uint)((GetAddressBytes()[3] << 24) + (GetAddressBytes()[2] << 16) + (GetAddressBytes()[1] << 8) + GetAddressBytes()[0]);
	}

	public static IPAddressExt operator ++(IPAddressExt ip)
	{
		byte[] addressBytes = ip.GetAddressBytes();
		if (addressBytes[3] == byte.MaxValue)
		{
			addressBytes[3] = 0;
			if (addressBytes[2] == byte.MaxValue)
			{
				addressBytes[2] = 0;
				if (addressBytes[1] == byte.MaxValue)
				{
					addressBytes[1] = 0;
					if (addressBytes[0] == byte.MaxValue)
					{
						addressBytes[0] = 0;
						addressBytes[3]++;
					}
					else
					{
						addressBytes[0]++;
					}
				}
				else
				{
					addressBytes[1]++;
				}
			}
			else
			{
				addressBytes[2]++;
			}
		}
		else
		{
			addressBytes[3]++;
		}
		return new IPAddressExt(addressBytes);
	}

	public static IPAddress getNetworkAdr(IPAddress ip, IPAddress subnet)
	{
		byte[] addressBytes = ip.GetAddressBytes();
		byte[] addressBytes2 = subnet.GetAddressBytes();
		if (addressBytes.Length != addressBytes2.Length)
		{
			throw new ArgumentException("IP and subnet not the same size");
		}
		byte[] array = new byte[addressBytes.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (byte)(addressBytes[i] & addressBytes2[i]);
		}
		return new IPAddress(array);
	}

	public static IPAddress getBroadcastAdr(IPAddress ip, IPAddress subnet)
	{
		byte[] addressBytes = ip.GetAddressBytes();
		byte[] addressBytes2 = subnet.GetAddressBytes();
		if (addressBytes.Length != addressBytes2.Length)
		{
			throw new ArgumentException("IP und Subnetmaske nicht gleich lang");
		}
		byte[] array = new byte[addressBytes.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (byte)(addressBytes[i] | (byte)(~addressBytes2[i]));
		}
		return new IPAddress(array);
	}

	private static bool checkSubnet(IPAddress subnetmask)
	{
		if (subnetmask.Equals(IPAddress.Any) || subnetmask.Equals(IPAddress.Broadcast))
		{
			return false;
		}
		byte[] addressBytes = subnetmask.GetAddressBytes();
		uint num = (uint)((addressBytes[0] << 24) | (addressBytes[1] << 16) | (addressBytes[2] << 8) | addressBytes[3]);
		bool flag = false;
		for (int num2 = 31; num2 >= 0; num2--)
		{
			if (flag && (num & 1) == 0)
			{
				return false;
			}
			if ((num & 1) != 0)
			{
				flag = true;
			}
			num >>= 1;
		}
		return true;
	}

	public static bool isInSubnet(IPAddress ip, IPAddress ip2, IPAddress subnet)
	{
		try
		{
			IPAddress networkAdr = getNetworkAdr(ip, subnet);
			IPAddress networkAdr2 = getNetworkAdr(ip2, subnet);
			return networkAdr.Equals(networkAdr2);
		}
		catch (Exception)
		{
			return false;
		}
	}
}
