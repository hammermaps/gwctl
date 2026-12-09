namespace GWconfig.comm.proto;

public struct ProtoMessagesType
{
	public static readonly ProtoMessagesType Scan = (byte)84;

	public static readonly ProtoMessagesType ScanReply = (byte)65;

	public static readonly ProtoMessagesType Update = (byte)85;

	public static readonly ProtoMessagesType LoginRequest = (byte)80;

	public static readonly ProtoMessagesType Login = (byte)81;

	public static readonly ProtoMessagesType LoginResponse = (byte)82;

	public static readonly ProtoMessagesType ConfigRequest = (byte)76;

	public static readonly ProtoMessagesType ConfigRequestReply = (byte)75;

	public static readonly ProtoMessagesType ConfigSave = (byte)83;

	public static readonly ProtoMessagesType Acknowledment = (byte)88;

	public static readonly ProtoMessagesType DebugTrigger = (byte)68;

	public static readonly ProtoMessagesType DebugMessage = (byte)77;

	public static readonly ProtoMessagesType GeneralPuporseSend = (byte)67;

	public static readonly ProtoMessagesType GeneralPuporseReceive = (byte)90;

	private byte value;

	private ProtoMessagesType(byte value)
	{
		this.value = value;
	}

	public static implicit operator ProtoMessagesType(byte value)
	{
		return new ProtoMessagesType(value);
	}

	public static implicit operator ProtoMessagesType(char value)
	{
		return new ProtoMessagesType((byte)value);
	}

	public static implicit operator byte(ProtoMessagesType code)
	{
		return code.value;
	}
}
