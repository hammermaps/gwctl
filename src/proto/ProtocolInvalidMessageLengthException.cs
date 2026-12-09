using System;

namespace GWconfig.comm.proto;

public class ProtocolInvalidMessageLengthException : Exception
{
	public ProtocolInvalidMessageLengthException(string s)
		: base(s)
	{
	}
}
