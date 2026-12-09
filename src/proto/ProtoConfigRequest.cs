using System.Collections;
using System.IO;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoConfigRequest : ProtoMessage, IProtoMessageSendable
{
	public Device CurrentDevice { get; set; }

	public bool FactoryData { get; set; }

	public bool Crypted { get; set; }

	public bool WithPasswords { get; set; }

	public ProtoConfigRequest(PhysicalAddressExt mac, bool factoryData = false, bool crypted = false, bool withPasswords = false)
		: base(mac)
	{
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.ConfigRequest;
		FactoryData = factoryData;
		Crypted = crypted;
		WithPasswords = withPasswords;
	}

	public ProtoConfigRequest(Device device, bool factoryData = false, bool crypted = false, bool withPassword = false)
		: this(device.MACAddress, factoryData, crypted, withPassword)
	{
		CurrentDevice = device;
		if (CurrentDevice.HasConfigStorageType2)
		{
			Header.Version = 54;
		}
	}

	public byte[] GetBytes()
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(Header.GetBytes());
		BitArray bitArray = new BitArray(8, defaultValue: false);
		bitArray.Set(0, FactoryData);
		bitArray.Set(1, WithPasswords);
		bitArray.Set(2, Crypted);
		binaryWriter.Write(bitArray.GetBytes(2));
		binaryWriter.Write((byte)0);
		binaryWriter.Write(ProtoHeader.Tail);
		return memoryStream.ToArray();
	}
}
