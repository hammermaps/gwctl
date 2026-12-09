using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GWconfig.cls;

namespace GWconfig.comm.proto;

internal class ProtoConfigSave : ProtoMessage, IProtoMessageSendable
{
	public Device CurrentDevice { get; set; }

	public bool Crypted { get; set; }

	public ProtoConfigSave(PhysicalAddressExt mac, bool crypted = false)
		: base(mac)
	{
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.ConfigSave;
		Crypted = crypted;
	}

	public ProtoConfigSave(Device device, bool crypted = false)
		: this(device.MACAddress, crypted)
	{
		CurrentDevice = device;
		if (CurrentDevice.Type == 5017 || CurrentDevice.Type == 5022)
		{
			Header.Version = 54;
		}
	}

	private byte[] encryptData(byte[] data)
	{
		List<byte> list = data.ToList();
		byte b = (byte)(16 - list.Count % 16);
		if (b == 0)
		{
			list.AddRange(new byte[16]);
		}
		else
		{
			list.AddRange(new byte[b]);
		}
		return CryptoHelper.AES256Encrypt(list.ToArray(), CryptoHelper.SHA256GetHash(CurrentDevice.ConfigurationOld.CurPasswort)).Concat(new byte[1] { b }).ToArray();
	}

	public byte[] GetBytes()
	{
		if (CurrentDevice.HasConfigStorageType2)
		{
			MemoryStream memoryStream = new MemoryStream();
			BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
			Header.Version = 54;
			byte[] array;
			if (CurrentDevice is DeviceSAMIO)
			{
				array = (CurrentDevice as DeviceSAMIO).Configuration.Serialize();
			}
			else if (CurrentDevice is DeviceDFUE)
			{
				array = (CurrentDevice as DeviceDFUE).Configuration.Serialize();
			}
			else if (CurrentDevice is DeviceGGW)
			{
				array = (CurrentDevice as DeviceGGW).Configuration.Serialize();
			}
			else
			{
				if (!(CurrentDevice is DeviceREGCOM))
				{
					throw new InvalidCastException();
				}
				array = (CurrentDevice as DeviceREGCOM).Configuration.Serialize();
			}
			if (Crypted)
			{
				array = encryptData(array);
				Header.Version = 55;
			}
			binaryWriter.Write(Header.GetBytes());
			binaryWriter.Write(array);
			binaryWriter.Write(ProtoHeader.Tail);
			return memoryStream.ToArray();
		}
		if (CurrentDevice.GetType() == typeof(DeviceGGW) || CurrentDevice.GetType() == typeof(DeviceREGCOM))
		{
			return comm_proto.createConfig(CurrentDevice, Crypted);
		}
		throw new NotImplementedException();
	}
}
