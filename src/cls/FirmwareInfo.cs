using System;
using System.Linq;

namespace GWconfig.cls;

public class FirmwareInfo
{
	public byte Version;

	public byte SignatureVersion;

	public byte CryptoVersion;

	public byte FileType;

	public uint FileSize;

	public byte[] Secret;

	public int Length
	{
		get
		{
			byte version = Version;
			if ((uint)version <= 1u)
			{
				return 40;
			}
			return 0;
		}
	}

	public FirmwareInfo(byte version = 0, byte sig = 0, byte cryp = 0, byte type = 0, uint size = 0u, byte[] secret = null)
	{
		Version = version;
		SignatureVersion = sig;
		CryptoVersion = cryp;
		FileType = type;
		FileSize = size;
		Secret = secret;
		if (Secret == null)
		{
			Secret = new byte[0];
		}
	}

	public FirmwareInfo(byte[] data)
	{
		Parse(data);
	}

	private void parseVersion1(byte[] data)
	{
		SignatureVersion = data[1];
		CryptoVersion = data[2];
		FileType = data[3];
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(data, 4, 4);
		}
		FileSize = BitConverter.ToUInt32(data, 4);
		Secret = data.Skip(8).ToArray();
		if (Secret.Length != 32)
		{
			throw new ArrayTypeMismatchException("Received Secret does not fit expected length of 32 byte");
		}
	}

	public void Parse(byte[] data)
	{
		Version = data[0];
		byte version = Version;
		if ((uint)version <= 1u)
		{
			parseVersion1(data);
			return;
		}
		throw new NotImplementedException("Structure version not supported");
	}

	private byte[] getBytesVersion1()
	{
		byte[] array = new byte[Length];
		array[0] = Version;
		array[1] = SignatureVersion;
		array[2] = CryptoVersion;
		array[3] = FileType;
		BitConverter.GetBytes(FileSize).CopyTo(array, 4);
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(array, 4, 4);
		}
		Secret.CopyTo(array, 8);
		return array;
	}

	public byte[] GetBytes()
	{
		byte version = Version;
		if ((uint)version <= 1u)
		{
			return getBytesVersion1();
		}
		throw new NotImplementedException("Structure version not supported");
	}
}
