using System;
using System.Linq;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoHeader
{
	public static readonly byte[] Identifier = new byte[4] { 75, 84, 87, 77 };

	public static readonly byte Tail = 85;

	public byte Version;

	public ProtoMessagesType MessageType;

	public PhysicalAddressExt MacAddr;

	public int Length => Identifier.Length + MacAddr.GetAddressBytes().Length + 2;

	public ProtoHeader(char version, char type, PhysicalAddressExt mac = null)
		: this((byte)version, (byte)type, mac)
	{
	}

	public ProtoHeader()
		: this(49, '-')
	{
	}

	public ProtoHeader(byte version, ProtoMessagesType type, PhysicalAddressExt mac = null)
	{
		Version = version;
		MessageType = type;
		MacAddr = mac;
		if (MacAddr == null)
		{
			MacAddr = new PhysicalAddressExt(new byte[6]);
		}
	}

	public ProtoHeader(byte[] data)
	{
		Parse(data);
	}

	public void Parse(byte[] data)
	{
		if (!data.Take(4).SequenceEqual(Identifier))
		{
			throw new FormatException("Wrong identifier");
		}
		Version = data[4];
		MessageType = data[5];
		if ((byte)MessageType == (byte)ProtoMessagesType.Scan)
		{
			MacAddr = new PhysicalAddressExt(new byte[6]);
		}
		else
		{
			MacAddr = new PhysicalAddressExt(new byte[6]
			{
				data[6],
				data[7],
				data[8],
				data[9],
				data[10],
				data[11]
			});
			if (MacAddr.Equals(new PhysicalAddressExt(new byte[6])))
			{
				throw new ArgumentException("MAC-Address is not set");
			}
		}
		if (data[data.Length - 1] != 85)
		{
			throw new FormatException("Missing header tail");
		}
	}

	public byte[] GetBytes()
	{
		if (MacAddr.Equals(new PhysicalAddressExt(new byte[6])))
		{
			throw new ArgumentException("MAC-Address is not set");
		}
		byte[] array = new byte[Length];
		Identifier.CopyTo(array, 0);
		array[Identifier.Length] = Version;
		array[Identifier.Length + 1] = MessageType;
		MacAddr.GetAddressBytes().CopyTo(array, Identifier.Length + 2);
		return array;
	}
}
