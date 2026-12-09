namespace GWconfig.comm.proto;

public struct AckCode
{
	public static readonly AckCode Error = byte.MaxValue;

	public static readonly AckCode OK = (byte)0;

	private byte value;

	private AckCode(byte value)
	{
		this.value = value;
	}

	public static implicit operator AckCode(byte value)
	{
		return new AckCode(value);
	}

	public static implicit operator byte(AckCode code)
	{
		return code.value;
	}
}
