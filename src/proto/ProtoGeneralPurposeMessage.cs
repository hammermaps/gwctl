using System;
using System.IO;
using System.Linq;
using System.Net;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoGeneralPurposeMessage : ProtoMessage, IProtoMessageReceivable, IProtoMessageSendable
{
	private bool UseNBO;

	public GerneralPuposeMessageType Type { get; set; }

	public ushort P1 { get; set; }

	public ushort P2 { get; set; }

	public ushort P3 { get; set; }

	public ProtoGeneralPurposeMessage(PhysicalAddressExt mac, bool useNBO, GerneralPuposeMessageType type, ushort p1 = 0, ushort p2 = 0, ushort p3 = 0)
		: base(mac)
	{
		Type = type;
		P1 = p1;
		P2 = p2;
		P3 = p3;
		UseNBO = useNBO;
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.GeneralPuporseSend;
	}

	public ProtoGeneralPurposeMessage(Device device, GerneralPuposeMessageType type, ushort p1 = 0, ushort p2 = 0, ushort p3 = 0)
		: this(device.MACAddress, device.HasGeneralPurposeInNBO, type, p1, p2, p3)
	{
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.GeneralPuporseReceive)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
		BinaryReader binaryReader = new BinaryReader(new MemoryStream(data.Skip(Header.Length).ToArray()));
		Type = binaryReader.ReadByte();
		P1 = binaryReader.ReadUInt16BE();
		P2 = binaryReader.ReadUInt16BE();
		P3 = binaryReader.ReadUInt16BE();
	}

	public byte[] GetBytes()
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		if (UseNBO)
		{
			Header.Version = 50;
		}
		else
		{
			Header.Version = 49;
		}
		Header.MessageType = ProtoMessagesType.GeneralPuporseSend;
		binaryWriter.Write(Header.GetBytes());
		binaryWriter.Write(Type);
		if (UseNBO)
		{
			binaryWriter.Write(IPAddress.HostToNetworkOrder((short)P1));
			binaryWriter.Write(IPAddress.HostToNetworkOrder((short)P2));
			binaryWriter.Write(IPAddress.HostToNetworkOrder((short)P3));
		}
		else
		{
			binaryWriter.Write(P1);
			binaryWriter.Write(P2);
			binaryWriter.Write(P3);
		}
		binaryWriter.Write(ProtoHeader.Tail);
		return memoryStream.ToArray();
	}
}
