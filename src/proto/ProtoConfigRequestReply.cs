using System;
using System.Linq;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoConfigRequestReply : ProtoMessage, IProtoMessageReceivable
{
	public Device CurrentDevice { get; set; }

	public bool IgnoreWrongMacAddress { get; set; }

	public bool Crypted { get; set; }

	public byte[] RAWData { get; private set; }

	public ProtoConfigRequestReply(Device device, byte[] data = null, bool ignoreMacAdr = false, bool crypted = false)
		: base(device)
	{
		CurrentDevice = device;
		IgnoreWrongMacAddress = ignoreMacAdr;
		Crypted = crypted;
		if (data != null)
		{
			Parse(data);
		}
	}

	private byte[] decryptData(byte[] data)
	{
		byte[] array = new byte[32];
		byte b = 0;
		array = CryptoHelper.SHA256GetHash(CurrentDevice.ConfigurationOld.CurPasswort);
		byte[] array2 = CryptoHelper.AES256Decrypt(data.Skip(12).Take(data.Length - 14).ToList()
			.ToArray(), array);
		if (CurrentDevice.HasDecryptedConfigWithPadLegnthInfo)
		{
			b = data[data.Length - 2];
			for (int i = array2.Length - b; i < array2.Length; i++)
			{
				if (array2[i] != 0)
				{
					throw new AccessViolationException("Encrypted data do not have expected values");
				}
			}
		}
		else
		{
			(new byte[1])[0] = 85;
		}
		data[4] = (byte)(data[4] - 1);
		return data.Take(12).Concat(array2.Take(array2.Length - b)).Concat(new byte[1] { 85 })
			.ToArray();
	}

	public void Parse(byte[] data, bool StoreOnly)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.ConfigRequestReply)
		{
			throw new ArgumentException("Invalid message type");
		}
		RAWData = data.ToArray();
		if (StoreOnly)
		{
			return;
		}
		if (Header.Version == 54 || Header.Version == 55)
		{
			if (Header.Version == 55)
			{
				Crypted = true;
			}
			if (Crypted)
			{
				data = decryptData(data);
			}
			if (CurrentDevice.Type == 5017 || CurrentDevice.Type == 5022)
			{
				((DeviceSAMIO)CurrentDevice).Configuration = new GatewayConfigurationSamio(data.Skip(Header.Length).ToArray());
				return;
			}
			if (CurrentDevice.Type == 5020)
			{
				((DeviceDFUE)CurrentDevice).Configuration = new GatewayConfigurationDfue(data.Skip(Header.Length).ToArray());
				return;
			}
			if (CurrentDevice.Type == 5014 || CurrentDevice.Type == 5015)
			{
				GatewayConfigurationGgw configuration = new GatewayConfigurationGgw(data.Skip(Header.Length).ToArray());
				if (CurrentDevice.HasConfigStorageType2)
				{
					((DeviceGGW)CurrentDevice).Configuration = configuration;
				}
				else
				{
					((DeviceGGW)CurrentDevice).Configuration = new geraet(CurrentDevice.ConfigurationOld, configuration);
				}
				return;
			}
			if (CurrentDevice.Type != 5018)
			{
				throw new ProtocolInvalidDeviceTypeException();
			}
			GatewayConfigurationGgw configuration2 = new GatewayConfigurationGgw(data.Skip(Header.Length).ToArray());
			if (CurrentDevice.HasConfigStorageType2)
			{
				((DeviceREGCOM)CurrentDevice).Configuration = configuration2;
			}
			else
			{
				((DeviceREGCOM)CurrentDevice).Configuration = new geraet(CurrentDevice.ConfigurationOld, configuration2);
			}
		}
		else
		{
			if (CurrentDevice.Type != 5014 && CurrentDevice.Type != 5015 && CurrentDevice.Type != 5018 && CurrentDevice.Type != 5013)
			{
				throw new ProtocolInvalidDeviceTypeException();
			}
			if (Header.Version == 52)
			{
				Crypted = true;
			}
			if (Crypted)
			{
				data = comm_proto.DecryptConfigData(data, CurrentDevice.ConfigurationOld);
			}
			if (!comm_proto.parseConfigReply(data, CurrentDevice, IgnoreWrongMacAddress))
			{
				throw new ProtocolParsingErrorException();
			}
		}
	}

	public void Parse(byte[] data)
	{
		Parse(data, StoreOnly: false);
	}
}
