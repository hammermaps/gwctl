namespace GWconfig.comm.proto;

public struct ProtoDebugMessageP2
{
	public static readonly ProtoDebugMessageP2 Disorder = (ushort)1;

	public static readonly ProtoDebugMessageP2 ModemEmulation = (ushort)2;

	private ushort value;

	private ProtoDebugMessageP2(ushort value)
	{
		this.value = value;
	}

	public static implicit operator ProtoDebugMessageP2(ushort value)
	{
		return new ProtoDebugMessageP2(value);
	}

	public static implicit operator ushort(ProtoDebugMessageP2 code)
	{
		return code.value;
	}
}
