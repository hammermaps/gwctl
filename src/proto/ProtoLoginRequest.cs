using System;

namespace GWconfig.comm.proto;

public class ProtoLoginRequest : ProtoMessage, IProtoMessageReceivable
{
	public ProtoLoginRequest()
	{
	}

	public ProtoLoginRequest(byte[] data)
		: this()
	{
		Parse(data);
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.LoginRequest)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
	}
}
