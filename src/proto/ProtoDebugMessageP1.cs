namespace GWconfig.comm.proto;

public struct ProtoDebugMessageP1
{
	public static readonly ProtoDebugMessageP1 Connect = (ushort)1;

	public static readonly ProtoDebugMessageP1 Connect2 = (ushort)2;

	public static readonly ProtoDebugMessageP1 Disconnect = (ushort)5;

	public static readonly ProtoDebugMessageP1 Disconnect2 = (ushort)7;

	public static readonly ProtoDebugMessageP1 TurboOK = (ushort)9;

	public static readonly ProtoDebugMessageP1 TurboError = (ushort)10;

	public static readonly ProtoDebugMessageP1 Modbus = (ushort)0;

	public static readonly ProtoDebugMessageP1 Modbus3 = (ushort)3;

	public static readonly ProtoDebugMessageP1 RawMode = (ushort)4;

	public static readonly ProtoDebugMessageP1 DirectAccess = (ushort)7;

	public static readonly ProtoDebugMessageP1 Internal = (ushort)7;

	public static readonly ProtoDebugMessageP1 RtuToTcp = (ushort)11;

	public static readonly ProtoDebugMessageP1 SSP = (ushort)12;

	public static readonly ProtoDebugMessageP1 ConnectError = (ushort)13;

	public static readonly ProtoDebugMessageP1 Minibus = (ushort)14;

	public static readonly ProtoDebugMessageP1 Unknown = (ushort)99;

	private ushort value;

	private ProtoDebugMessageP1(ushort value)
	{
		this.value = value;
	}

	public static implicit operator ProtoDebugMessageP1(ushort value)
	{
		return new ProtoDebugMessageP1(value);
	}

	public static implicit operator ushort(ProtoDebugMessageP1 code)
	{
		return code.value;
	}
}
