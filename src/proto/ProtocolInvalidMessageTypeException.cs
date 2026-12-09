using System;

namespace GWconfig.comm.proto;

public class ProtocolInvalidMessageTypeException : Exception
{
	public ProtocolInvalidMessageTypeException()
	{
	}

	public ProtocolInvalidMessageTypeException(string s)
		: base(s)
	{
	}
}
