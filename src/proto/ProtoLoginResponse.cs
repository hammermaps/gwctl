using System;
using System.Linq;

namespace GWconfig.comm.proto;

public class ProtoLoginResponse : ProtoMessage, IProtoMessageReceivable
{
	private const byte IS_LOGGEDIN_FLAG = 1;

	private const byte IS_CURBLOCKED_FLAG = 2;

	private const byte IS_HAZARD_ZERO_FLAG = 4;

	public bool IsLoggedIn { get; private set; }

	public bool IsCurrentlyBlocked { get; private set; }

	public bool IsHazertZero { get; private set; }

	public byte AccountLevel { get; private set; }

	public ProtoLoginResponse()
	{
	}

	public ProtoLoginResponse(byte[] data)
		: this()
	{
		Parse(data);
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.LoginResponse)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
		byte[] array = data.Skip(Header.Length).ToArray();
		if ((array[0] & 1) != 0)
		{
			IsLoggedIn = true;
		}
		else
		{
			IsLoggedIn = false;
		}
		if ((array[0] & 2) != 0)
		{
			IsCurrentlyBlocked = true;
		}
		else
		{
			IsCurrentlyBlocked = false;
		}
		if ((array[0] & 4) != 0)
		{
			IsHazertZero = true;
		}
		else
		{
			IsHazertZero = false;
		}
		AccountLevel = array[1];
	}
}
