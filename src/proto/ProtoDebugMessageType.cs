namespace GWconfig.comm.proto;

public struct ProtoDebugMessageType
{
	public static readonly ProtoDebugMessageType Trigger = (ushort)0;

	public static readonly ProtoDebugMessageType Error = (ushort)1;

	public static readonly ProtoDebugMessageType Message = (ushort)2;

	public static readonly ProtoDebugMessageType UartOut = (ushort)3;

	public static readonly ProtoDebugMessageType UartIn = (ushort)4;

	public static readonly ProtoDebugMessageType TcpIn = (ushort)5;

	public static readonly ProtoDebugMessageType TcpOut = (ushort)6;

	public static readonly ProtoDebugMessageType TcpDirect = (ushort)7;

	public static readonly ProtoDebugMessageType ModemState = (ushort)8;

	public static readonly ProtoDebugMessageType TcpAesOut = (ushort)9;

	public static readonly ProtoDebugMessageType TcpAesIn = (ushort)10;

	public static readonly ProtoDebugMessageType ModemInfo = (ushort)11;

	public static readonly ProtoDebugMessageType EMailSms = (ushort)12;

	public static readonly ProtoDebugMessageType ADC = (ushort)13;

	public static readonly ProtoDebugMessageType PortalInfo = (ushort)14;

	public static readonly ProtoDebugMessageType PortalPush = (ushort)15;

	public static readonly ProtoDebugMessageType PortalError = (ushort)16;

	public static readonly ProtoDebugMessageType TcpPortalIn = (ushort)17;

	public static readonly ProtoDebugMessageType TcpPortalOut = (ushort)18;

	public static readonly ProtoDebugMessageType UartMinibusIn = (ushort)19;

	public static readonly ProtoDebugMessageType UartMinibusOut = (ushort)20;

	public static readonly ProtoDebugMessageType ControllerParams = (ushort)21;

	public static readonly ProtoDebugMessageType ControllerParamsChange = (ushort)22;

	public static readonly ProtoDebugMessageType SspModuleInfo = (ushort)23;

	public static readonly ProtoDebugMessageType SspModuleError = (ushort)24;

	private ushort value;

	private ProtoDebugMessageType(ushort value)
	{
		this.value = value;
	}

	public static implicit operator ProtoDebugMessageType(ushort value)
	{
		return new ProtoDebugMessageType(value);
	}

	public static implicit operator ushort(ProtoDebugMessageType code)
	{
		return code.value;
	}
}
