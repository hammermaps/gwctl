using System;
using System.Collections;
using System.Linq;

namespace GWconfig.cls;

public static class BitArrayExtensions
{
	public static byte[] GetBytes(this BitArray bits, int maxSize = 8)
	{
		int num = bits.Count / 8;
		if (bits.Count % 8 > 0)
		{
			num++;
		}
		byte[] array = new byte[num];
		bits.CopyTo(array, 0);
		if (num > maxSize)
		{
			array = array.Take(maxSize).ToArray();
		}
		return array;
	}

	public static int GetInt(this BitArray bits)
	{
		if (bits.Length > 32)
		{
			throw new ArgumentException("Argument length shall be at most 32 bits.");
		}
		int[] array = new int[1];
		bits.CopyTo(array, 0);
		return array[0];
	}
}
