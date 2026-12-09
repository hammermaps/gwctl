using System;
using System.IO;

namespace GWconfig.cls;

public static class BinaryReaderExtension
{
	public static byte[] Reverse(this byte[] b)
	{
		Array.Reverse(b);
		return b;
	}

	public static byte[] GetReverse(this byte[] b)
	{
		byte[] array = new byte[b.Length];
		b.CopyTo(array, 0);
		Array.Reverse(array);
		return array;
	}

	public static ushort ReadUInt16BE(this BinaryReader binRdr)
	{
		return BitConverter.ToUInt16(binRdr.ReadBytesRequired(2).Reverse(), 0);
	}

	public static short ReadInt16BE(this BinaryReader binRdr)
	{
		return BitConverter.ToInt16(binRdr.ReadBytesRequired(2).Reverse(), 0);
	}

	public static uint ReadUInt32BE(this BinaryReader binRdr)
	{
		return BitConverter.ToUInt32(binRdr.ReadBytesRequired(4).Reverse(), 0);
	}

	public static int ReadInt32BE(this BinaryReader binRdr)
	{
		return BitConverter.ToInt32(binRdr.ReadBytesRequired(4).Reverse(), 0);
	}

	public static byte[] ReadBytesRequired(this BinaryReader binRdr, int byteCount)
	{
		byte[] array = binRdr.ReadBytes(byteCount);
		if (array.Length != byteCount)
		{
			throw new EndOfStreamException($"{byteCount} bytes required from stream, but only {array.Length} returned.");
		}
		return array;
	}
}
