using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using B66Utils;

namespace GWconfig.cls;

public class B56File : ContainerFile
{
	public const int BootLoaderSize = 8192;

	public B56File(byte[] fileData)
	{
		FirmwareList = new List<FirmwareFile>();
		FirmwareList.Add(new FirmwareFile());
		FirmwareList[0].FullFile = fileData;
		Parse(FirmwareList[0].FullFile);
	}

	public void Parse(byte[] fileData)
	{
		try
		{
			BinaryReader binaryReader = new BinaryReader(new MemoryStream(fileData));
			if (!BitConverter.IsLittleEndian)
			{
				throw new NotImplementedException("Big-Endian BinaryReader not implemented");
			}
			ushort num = binaryReader.ReadUInt16();
			if (num != 4866)
			{
				throw new FormatException("invalid identifier");
			}
			num = binaryReader.ReadUInt16();
			if (num != 1)
			{
				throw new FormatException("invalid file version");
			}
			byte count = binaryReader.ReadByte();
			FirmwareList[0].Description = Encoding.Default.GetString(binaryReader.ReadBytes(count));
			count = binaryReader.ReadByte();
			FirmwareList[0].Version = Encoding.Default.GetString(binaryReader.ReadBytes(count));
			count = binaryReader.ReadByte();
			FirmwareList[0].Date = Encoding.Default.GetString(binaryReader.ReadBytes(count));
			FirmwareList[0].SupportedDevices = new List<DeviceTypeIdentifier>();
			for (num = binaryReader.ReadUInt16(); num != 0; num--)
			{
				DeviceTypeIdentifier item = new DeviceTypeIdentifier
				{
					HardwareVersion = binaryReader.ReadUInt16(),
					TypeNumber = binaryReader.ReadUInt16()
				};
				FirmwareList[0].SupportedDevices.Add(item);
			}
			uint count2 = binaryReader.ReadUInt32() + 1;
			num = binaryReader.ReadUInt16();
			FirmwareList[0].Firmware = binaryReader.ReadBytes((int)count2);
			num = binaryReader.ReadUInt16();
			if (num != 21845)
			{
				throw new FormatException("invalid file tail");
			}
			if (!HasDeviceSupport(new DeviceTypeIdentifier(1, 5013)) && FirmwareList[0].Firmware.Length >= 8192)
			{
				FirmwareList[0].Firmware = FirmwareList[0].Firmware.Skip(8192).ToArray();
			}
		}
		catch (Exception)
		{
			throw;
		}
	}
}
