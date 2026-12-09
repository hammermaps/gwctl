namespace GWconfig.comm.proto;

internal interface IProtoMessageReceivable
{
	void Parse(byte[] data);
}
