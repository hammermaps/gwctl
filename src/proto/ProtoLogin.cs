using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoLogin : ProtoMessage, IProtoMessageSendable
{
	private bool hashedPasswort;

	private bool useNBO;

	public string Username { get; set; }

	public string Password { get; set; }

	public ushort PasswordHazart { private get; set; }

	public ProtoLogin(string user = "", string pass = "", ushort hazert = 0, bool hashedpw = true, bool nbo = true)
	{
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.Login;
		Username = user;
		Password = pass;
		PasswordHazart = hazert;
		hashedPasswort = hashedpw;
		useNBO = nbo;
	}

	public byte[] GetBytes()
	{
		CRC32 cRC = new CRC32();
		byte[] array = new byte[Header.Length + Username.Length + 10];
		BinaryWriter binaryWriter = new BinaryWriter(new MemoryStream(array));
		if (useNBO && hashedPasswort)
		{
			Header.Version = 50;
		}
		else
		{
			Header.Version = 49;
		}
		Header.MessageType = ProtoMessagesType.Login;
		binaryWriter.Write(Header.GetBytes());
		binaryWriter.Write((byte)Username.Length);
		binaryWriter.Write(Encoding.ASCII.GetBytes(Username));
		byte[] first = ((!hashedPasswort) ? Encoding.ASCII.GetBytes(Password) : CryptoHelper.SHA256GetHash(Password));
		first = ((!useNBO) ? first.Concat(new byte[1] { (byte)(PasswordHazart & 0xFF) }).Concat(new byte[1] { (byte)((PasswordHazart >> 8) & 0xFF) }).ToArray() : first.Concat(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)PasswordHazart))).ToArray());
		byte[] array2 = new byte[first.Length];
		for (int i = 0; i < first.Length; i++)
		{
			array2[i] = first[first.Length - 1 - i];
		}
		binaryWriter.Write(IPAddress.HostToNetworkOrder(cRC.GetCRC(first, first.Length)));
		binaryWriter.Write(IPAddress.HostToNetworkOrder(cRC.GetCRC(array2, array2.Length)));
		binaryWriter.Write(ProtoHeader.Tail);
		return array;
	}
}
