namespace GWconfig.comm.proto;

internal interface IProtoMessageSendable
{
	new ProtoMessagesType GetType();

	byte[] GetBytes();
}
