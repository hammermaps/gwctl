namespace GWconfig.cls;

public class CRC32
{
	private int[] iTable;

	public CRC32()
	{
		iTable = new int[256];
		Init();
	}

	private void Init()
	{
		int num = 79764919;
		for (int i = 0; i <= 255; i++)
		{
			iTable[i] = Reflect(i, 8) << 24;
			for (int j = 0; j <= 7; j++)
			{
				if ((iTable[i] & 0x80000000u) == 0L)
				{
					iTable[i] = (iTable[i] << 1) ^ 0;
				}
				else
				{
					iTable[i] = (iTable[i] << 1) ^ num;
				}
			}
			iTable[i] = Reflect(iTable[i], 32);
		}
	}

	private int Reflect(int iReflect, int iValue)
	{
		int num = 0;
		for (int i = 1; i < iValue + 1; i++)
		{
			if ((iReflect & 1) != 0)
			{
				num |= 1 << iValue - i;
			}
			iReflect >>= 1;
		}
		return num;
	}

	public long CalculateCRC(long lCRC, byte[] sData, int iDataLength)
	{
		for (int i = 0; i < iDataLength; i++)
		{
			lCRC = (lCRC >> 8) ^ (iTable[(int)(lCRC & 0xFF) ^ (sData[i] & 0xFF)] & 0xFFFFFFFFu);
		}
		return lCRC;
	}

	public long FullCRC(byte[] sData, int iDataLength)
	{
		long lCRC = 4294967295L;
		lCRC = CalculateCRC(lCRC, sData, iDataLength);
		return lCRC ^ 0xFFFFFFFFu;
	}

	public int GetCRC(byte[] sData, int iDataLength)
	{
		return (int)FullCRC(sData, iDataLength);
	}
}
