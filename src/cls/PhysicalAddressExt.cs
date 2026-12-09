using System;
using System.Globalization;
using System.Net.NetworkInformation;

namespace GWconfig.cls;

public class PhysicalAddressExt : PhysicalAddress
{
	private byte[] mac;

	public PhysicalAddressExt(byte[] adress)
		: base(adress)
	{
		mac = GetAddressBytes();
	}

	public bool Equals(byte[] other)
	{
		for (int num = mac.Length - 1; num >= 0; num--)
		{
			if (mac[num] != other[num])
			{
				return false;
			}
		}
		return true;
	}

	public bool Equals(PhysicalAddressExt other)
	{
		return Equals(other.GetAddressBytes());
	}

	public string ToDotString()
	{
		return $"{mac[0]:X2}:{mac[1]:X2}:{mac[2]:X2}:{mac[3]:X2}:{mac[4]:X2}:{mac[5]:X2}";
	}

	public string toMinusString()
	{
		return $"{mac[0]:X2}-{mac[1]:X2}-{mac[2]:X2}-{mac[3]:X2}-{mac[4]:X2}-{mac[5]:X2}";
	}

	public long toInt64()
	{
		byte[] addressBytes = GetAddressBytes();
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(addressBytes);
		}
		byte[] array = new byte[64];
		for (int i = 0; i < 6; i++)
		{
			array[i] = addressBytes[i];
		}
		return BitConverter.ToInt64(array, 0);
	}

	internal int CompareTo(PhysicalAddressExt other)
	{
		byte[] addressBytes = other.GetAddressBytes();
		for (int i = 0; i < mac.Length; i++)
		{
			if (mac[i] < addressBytes[i])
			{
				return -1;
			}
			if (mac[i] > addressBytes[i])
			{
				return 1;
			}
		}
		return 0;
	}

	public bool GreaterThan(PhysicalAddressExt CompareMAC)
	{
		if (CompareTo(CompareMAC) > 0)
		{
			return true;
		}
		return false;
	}

	public static byte[] ConvertToAddressBytes(string mac)
	{
		if (string.IsNullOrEmpty(mac))
		{
			throw new ArgumentNullException("mac");
		}
		byte[] array = new byte[6];
		try
		{
			string[] array2 = mac.Split(':', '-');
			if (array2.Length != 6)
			{
				array2 = mac.Split('.');
				if (array2.Length == 3)
				{
					for (int i = 0; i < 3; i++)
					{
						array[i * 2] = byte.Parse(array2[i].Substring(0, 2), NumberStyles.HexNumber);
						array[i * 2 + 1] = byte.Parse(array2[i].Substring(2, 2), NumberStyles.HexNumber);
					}
				}
				else
				{
					for (int j = 0; j < 12; j += 2)
					{
						array[j / 2] = byte.Parse(mac.Substring(j, 2), NumberStyles.HexNumber);
					}
				}
			}
			else
			{
				for (int k = 0; k < 6; k++)
				{
					array[k] = byte.Parse(array2[k], NumberStyles.HexNumber);
				}
			}
		}
		catch
		{
			throw new ArgumentException("Argument doesn't have the correct format: " + mac, "mac");
		}
		return array;
	}

	public static PhysicalAddressExt MACInkrementieren(PhysicalAddressExt MAC)
	{
		byte[] addressBytes = MAC.GetAddressBytes();
		for (int num = 5; num >= 0; num--)
		{
			addressBytes[num]++;
			if (addressBytes[num] > 0)
			{
				break;
			}
		}
		return new PhysicalAddressExt(addressBytes);
	}
}
