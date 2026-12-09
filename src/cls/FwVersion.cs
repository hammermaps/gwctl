namespace GWconfig.cls;

public class FwVersion
{
	private byte[] mFwVersion;

	public byte Major => mFwVersion[0];

	public byte Minor => mFwVersion[1];

	public byte Patch
	{
		get
		{
			return mFwVersion[2];
		}
		set
		{
			mFwVersion[2] = value;
		}
	}

	public FwVersion(byte major, byte minor, byte patch)
	{
		mFwVersion = new byte[3];
		mFwVersion[0] = major;
		mFwVersion[1] = minor;
		mFwVersion[2] = patch;
	}

	public FwVersion(byte[] version)
	{
		mFwVersion = version;
	}

	public FwVersion(string version)
	{
		string[] array = version.Split('.');
		mFwVersion = new byte[3];
		if (array.Length != 3 || !byte.TryParse(array[0], out mFwVersion[0]) || !byte.TryParse(array[1], out mFwVersion[1]) || !byte.TryParse(array[2], out mFwVersion[2]))
		{
			mFwVersion[0] = (mFwVersion[1] = (mFwVersion[2] = 0));
		}
	}

	public FwVersion(int version)
	{
		mFwVersion = new byte[3];
		mFwVersion[0] = (byte)(version / 100);
		mFwVersion[1] = (byte)(version % 100);
		mFwVersion[2] = 0;
	}

	public bool Equals(FwVersion other)
	{
		return ToString().Equals(other.ToString());
	}

	private string PadString()
	{
		return mFwVersion[0].ToString().PadLeft(3, '0') + mFwVersion[1].ToString().PadLeft(3, '0') + mFwVersion[2].ToString().PadLeft(3, '0');
	}

	public int CompareTo(FwVersion other)
	{
		return PadString().CompareTo(other.PadString());
	}

	public int ToInt()
	{
		return mFwVersion[0] * 100 + mFwVersion[1];
	}

	public ushort ToUShort()
	{
		return (ushort)ToInt();
	}

	public override string ToString()
	{
		return mFwVersion[0] + "." + mFwVersion[1] + "." + mFwVersion[2];
	}

	public string ToStringShort()
	{
		string text = mFwVersion[0] + "." + mFwVersion[1];
		if (mFwVersion[2] != 0)
		{
			text = text + "." + mFwVersion[2];
		}
		return text;
	}
}
