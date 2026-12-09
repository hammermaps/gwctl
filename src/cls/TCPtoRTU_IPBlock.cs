using System.Net;

namespace GWconfig.cls;

public struct TCPtoRTU_IPBlock
{
	public byte id;

	public IPAddress ip;

	public ushort port;
}
