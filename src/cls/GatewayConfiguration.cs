using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class GatewayConfiguration
{
	public ushort WriteCount { get; set; }

	public ushort DataCRC { get; set; }

	public ushort DeviceType { get; set; }

	public byte DataType { get; set; }

	private byte VersionMajor { get; set; }

	private byte VersionMinor { get; set; }

	private byte VersionPatch { get; set; }

	public ushort DataSize { get; set; }

	public FwVersion FirmwareVersion
	{
		get
		{
			return new FwVersion(VersionMajor, VersionMinor, VersionPatch);
		}
		set
		{
			VersionMajor = value.Major;
			VersionMinor = value.Minor;
			VersionPatch = value.Patch;
		}
	}

	protected string CharArray2String(char[] charArr)
	{
		byte[] bytes = new UTF8Encoding().GetBytes(charArr);
		return ByteArray2String(bytes);
	}

	protected string ByteArray2String(byte[] data)
	{
		UTF8Encoding uTF8Encoding = new UTF8Encoding();
		int num = Array.FindIndex(data, 0, (byte x) => x == 0);
		if (num >= 0)
		{
			return uTF8Encoding.GetString(data, 0, num);
		}
		return uTF8Encoding.GetString(data);
	}

	protected char[] String2CharArray(string str, int size)
	{
		char[] array = new char[size];
		str.ToCharArray().Take(size).ToArray()
			.CopyTo(array, 0);
		return array;
	}

	protected byte[] String2ByteArray(string str, int size)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(str);
		byte[] array = new byte[size];
		bytes.Take(size).ToArray().CopyTo(array, 0);
		return array;
	}

	protected bool GetFlag(ushort field, ushort bit)
	{
		return (field & bit) > 0;
	}

	protected ushort SetFlag(ushort field, ushort bit, bool changeto)
	{
		field = ((!changeto) ? ((ushort)(field & (ushort)(~bit))) : ((ushort)(field | bit)));
		return field;
	}

	protected bool GetFlag(byte field, byte bit)
	{
		return GetFlag((ushort)field, (ushort)bit);
	}

	protected byte SetFlag(byte field, byte bit, bool changeto)
	{
		return (byte)SetFlag((ushort)field, (ushort)bit, changeto);
	}

	public GatewayConfiguration()
	{
	}

	public GatewayConfiguration(byte[] data)
	{
		Deserialize(data);
	}

	public void Deserialize(byte[] data)
	{
		GCHandle gCHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
		try
		{
			Marshal.PtrToStructure(gCHandle.AddrOfPinnedObject(), this);
		}
		finally
		{
			gCHandle.Free();
		}
	}

	public byte[] Serialize()
	{
		int num = Marshal.SizeOf(this);
		byte[] array = new byte[num];
		IntPtr intPtr = Marshal.AllocHGlobal(num);
		try
		{
			Marshal.StructureToPtr(this, intPtr, fDeleteOld: true);
			Marshal.Copy(intPtr, array, 0, num);
			return array;
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	public byte[] GetBytes()
	{
		return Serialize();
	}
}
