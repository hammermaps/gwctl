using System;
using GWconfig.cls;

namespace GWconfig.comm.proto;

internal class ProtoAcknowledment : ProtoMessage, IProtoMessageReceivable
{
	public ProtoAcknowledment(PhysicalAddressExt mac)
		: base(mac)
	{
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.Acknowledment;
	}

	public ProtoAcknowledment(Device device)
		: this(device.MACAddress)
	{
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.Acknowledment)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
	}
}
