using System;
using GWconfig.cls;
using GWconfig.xml;

namespace GWconfig.comm.proto;

public class ProtoDebugMessage : ProtoMessage, IProtoMessageReceivable
{
	private xmlLang Lang;

	public DebugEntry DebugMessage { get; set; }

	private Device CurDevice { get; set; }

	public ProtoDebugMessage(Device device, xmlLang lang)
		: base(device.MACAddress)
	{
		CurDevice = device;
		Lang = lang;
	}

	public ProtoDebugMessage(Device device, xmlLang lang, byte[] data)
		: this(device, lang)
	{
		Parse(data);
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.DebugMessage)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
		DebugMessage = comm_proto.parseDebugMsg(data, CurDevice, ref Lang);
	}
}
