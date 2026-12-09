using System.Collections.Generic;

namespace GWconfig.cls;

public class NachrichtBedinungList : List<NachrichtBedingung>
{
	public NachrichtBedinungList()
	{
		for (int i = 0; i < 32; i++)
		{
			Add(new NachrichtBedingung(0));
		}
	}

	public NachrichtBedinungList(byte[] flags)
	{
		for (int i = 0; i < 32; i++)
		{
			Add(new NachrichtBedingung(flags[i]));
		}
	}

	public byte[] getBytes()
	{
		byte[] array = new byte[32];
		for (int i = 0; i < 32; i++)
		{
			array[i] = base[i].getByte();
		}
		return array;
	}
}
