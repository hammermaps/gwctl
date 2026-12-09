using System;

namespace GWconfig.comm.proto;

public class ProtocolInvalidDeviceTypeException : Exception
{
	public ProtocolInvalidDeviceTypeException()
	{
	}

	public ProtocolInvalidDeviceTypeException(string s)
		: base(s)
	{
	}
}
