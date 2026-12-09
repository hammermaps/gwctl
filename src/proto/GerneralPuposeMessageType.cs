namespace GWconfig.comm.proto;

public struct GerneralPuposeMessageType
{
	public const byte Unknown = 0;

	public const byte SignalStrengthIndicator = 1;

	private byte value;

	private GerneralPuposeMessageType(byte value)
	{
		this.value = value;
	}

	public static implicit operator GerneralPuposeMessageType(byte value)
	{
		return new GerneralPuposeMessageType(value);
	}

	public static implicit operator byte(GerneralPuposeMessageType code)
	{
		return code.value;
	}
}
