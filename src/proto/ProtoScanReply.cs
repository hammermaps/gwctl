using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoScanReply : ProtoMessage, IProtoMessageReceivable
{
	private Device CurDevice { get; set; }

	public ProtoScanReply(ref Device device, byte[] data = null)
	{
		CurDevice = device;
		if (data != null)
		{
			Parse(data);
		}
	}

	private byte[] parseReplyV1(byte[] data)
	{
		BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
		CurDevice.ConfigurationOld.IPAdresse = new IPAddress(binaryReader.ReadBytes(4));
		CurDevice.ConfigurationOld.GprsCurIp = new IPAddress(binaryReader.ReadBytes(4));
		binaryReader.ReadBytes(8);
		CurDevice.Type = binaryReader.ReadUInt16BE();
		CurDevice.ConfigurationOld.Seriennummer = binaryReader.ReadUInt16BE();
		BitArray bitArray = new BitArray(binaryReader.ReadBytes(2).Reverse());
		CurDevice.IsPortalConnected = bitArray.Get(11);
		CurDevice.ProprietaryConnection.ForceLogin = bitArray.Get(12);
		CurDevice.IsAesModbusOnly = bitArray.Get(13);
		CurDevice.IsRegularConfig = !bitArray.Get(14);
		CurDevice.IsAesDefaultPassword = bitArray.Get(15);
		CurDevice.CurrentConnectionCount = binaryReader.ReadByte();
		CurDevice.FirmwareVersion = new FwVersion(binaryReader.ReadUInt16BE());
		CurDevice.HardwareVersion = binaryReader.ReadUInt16BE();
		CurDevice.ConfigurationOld.Name = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadByte()));
		CurDevice.ConfigurationOld.Modell = CurDevice.Type;
		CurDevice.ConfigurationOld.Firmware = CurDevice.FirmwareVersion.ToUShort();
		CurDevice.ConfigurationOld.HWversion = CurDevice.HardwareVersion;
		return data.Skip((int)binaryReader.BaseStream.Position).ToArray();
	}

	private byte[] parseReplyV2(byte[] data)
	{
		data = parseReplyV1(data);
		BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
		CurDevice.ConfigurationOld.ProtokollVersion = binaryReader.ReadByte();
		byte b = binaryReader.ReadByte();
		binaryReader.ReadByte();
		if (b > 0)
		{
			CurDevice.ProprietaryConnection.LoginHazard = binaryReader.ReadUInt16();
		}
		if (b > 1)
		{
			CurDevice.FirmwareVersion.Patch = binaryReader.ReadByte();
		}
		return data.Skip((int)binaryReader.BaseStream.Position).ToArray();
	}

	private byte[] parseReplyV3(byte[] data)
	{
		return parseReplyV2(data);
	}

	private byte[] parseReplyV4(byte[] data)
	{
		return parseReplyV3(data);
	}

	private byte[] parseReplyV5(byte[] data)
	{
		return parseReplyV4(data);
	}

	private byte[] parseReplyV6(byte[] data)
	{
		return parseReplyV5(data);
	}

	private byte[] parseReplyV7(byte[] data)
	{
		CurDevice.HasConfigStorageType2 = true;
		return parseReplyV6(data);
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.ScanReply)
		{
			throw new ArgumentException("Invalid message type");
		}
		CurDevice.MACAddress = Header.MacAddr;
		switch (Header.Version)
		{
		case 49:
			parseReplyV1(data.Skip(Header.Length).ToArray());
			break;
		case 50:
			parseReplyV2(data.Skip(Header.Length).ToArray());
			break;
		case 51:
			parseReplyV3(data.Skip(Header.Length).ToArray());
			break;
		case 52:
			parseReplyV4(data.Skip(Header.Length).ToArray());
			break;
		case 53:
			parseReplyV5(data.Skip(Header.Length).ToArray());
			break;
		case 54:
			parseReplyV6(data.Skip(Header.Length).ToArray());
			break;
		case 55:
			parseReplyV7(data.Skip(Header.Length).ToArray());
			break;
		default:
			throw new ArgumentException("Incompatible message type version");
		}
		if (CurDevice.ConfigurationOld.Modell.Equals(5013))
		{
			CurDevice.ConfigurationOld.StaticIP = true;
			CurDevice.ConfigurationOld.IPAdresseStat = CurDevice.ConfigurationOld.IPAdresse;
		}
		CurDevice.ConfigurationOld.isFromScanObj = true;
	}
}
