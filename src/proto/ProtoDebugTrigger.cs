using System;
using System.Collections;
using System.IO;
using System.Net;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoDebugTrigger : ProtoMessage, IProtoMessageSendable
{
	public BitArray DebugFlags { get; set; }

	public IPAddress DestinationIP { get; set; }

	public ushort DestinationPort { get; set; }

	public Device CurDevice { get; private set; }

	public ProtoDebugTrigger(Device device, BitArray flags = null)
		: base(device.MACAddress)
	{
		CurDevice = device;
		DestinationIP = IPAddress.Any;
		DestinationPort = 0;
		if (flags != null)
		{
			DebugFlags = flags;
		}
		else
		{
			DebugFlags = CurDevice.DebugFlags;
		}
		Header.Version = 50;
		Header.MessageType = ProtoMessagesType.DebugTrigger;
	}

	public byte[] GetBytes()
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		byte[] bytes = DebugFlags.GetBytes(2);
		if (!CurDevice.ConfigurationOld.Modell.Equals(5013))
		{
			Array.Reverse(bytes, 0, 2);
		}
		if (CurDevice.ConfigurationOld.Modell.Equals(5013) || (!CurDevice.ProprietaryConnection.UseTCP && !CurDevice.HasDebugTriggerV2FullSupport))
		{
			Header.Version = 49;
			binaryWriter.Write(Header.GetBytes());
			binaryWriter.Write((ushort)0);
			binaryWriter.Write(bytes);
			binaryWriter.Write((ushort)0);
		}
		else
		{
			Header.Version = 50;
			binaryWriter.Write(Header.GetBytes());
			binaryWriter.Write(bytes);
			binaryWriter.Write(DestinationIP.GetAddressBytes());
			binaryWriter.Write(DestinationPort);
		}
		binaryWriter.Write(ProtoHeader.Tail);
		return memoryStream.ToArray();
	}
}
