using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace B66Utils;

public class B66File : ContainerFile
{
	public B66Root Root { get; set; }

	public B66File()
	{
		Root = new B66Root();
	}

	public B66File(string fileData)
		: this()
	{
		Parse(fileData);
	}

	public void Parse(string fileData)
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(B66Root));
		StreamReader textReader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(fileData ?? "")));
		Root = (B66Root)xmlSerializer.Deserialize(textReader);
		FirmwareList = new List<FirmwareFile>();
		B66FileData[] fileList = Root.FileList;
		foreach (B66FileData b66FileData in fileList)
		{
			if (b66FileData.Datentyp == 1)
			{
				FirmwareFile firmwareFile = new FirmwareFile();
				if (b66FileData.Version != null)
				{
					firmwareFile.Version = b66FileData.Version;
				}
				if (b66FileData.Description != null)
				{
					firmwareFile.Description = b66FileData.Description;
				}
				firmwareFile.Firmware = b66FileData.Data;
				firmwareFile.SignedVersion = (byte)b66FileData.SignatureVersion;
				firmwareFile.CryptVersion = (byte)b66FileData.CryptoVersion;
				B66DeviceType[] hardwareList = b66FileData.HardwareList;
				foreach (B66DeviceType b66DeviceType in hardwareList)
				{
					firmwareFile.SupportedDevices.Add(new DeviceTypeIdentifier(b66DeviceType.HardwareVersion, b66DeviceType.Type));
				}
				FirmwareList.Add(firmwareFile);
			}
		}
	}

	public new string ToString()
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(B66Root));
		TextWriter textWriter = new Utf8StringWriter();
		xmlSerializer.Serialize(textWriter, Root);
		textWriter.Close();
		return textWriter.ToString();
	}
}
