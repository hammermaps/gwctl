using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoMessage
{
	public ProtoHeader Header { get; set; }

	public ProtoMessage()
	{
		Header = new ProtoHeader();
	}

	public ProtoMessage(PhysicalAddressExt mac)
	{
		Header = new ProtoHeader();
		Header.MacAddr = mac;
	}

	public ProtoMessage(Device device)
	{
		Header = new ProtoHeader();
		Header.MacAddr = device.MACAddress;
	}

	public new ProtoMessagesType GetType()
	{
		return Header.MessageType;
	}

	public static ProtoMessagesType GetType(byte[] data)
	{
		return new ProtoHeader(data).MessageType;
	}
}
