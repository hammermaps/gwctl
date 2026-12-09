using System;

namespace GWconfig.comm.proto;

public class ProtocolInvalidMessageMACAddressException : Exception
{
	public ProtocolInvalidMessageMACAddressException(string s)
		: base(s)
	{
	}
}
