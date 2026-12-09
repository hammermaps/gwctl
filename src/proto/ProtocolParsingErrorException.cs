using System;

namespace GWconfig.comm.proto;

public class ProtocolParsingErrorException : Exception
{
	public ProtocolParsingErrorException()
	{
	}

	public ProtocolParsingErrorException(string s)
		: base(s)
	{
	}
}
