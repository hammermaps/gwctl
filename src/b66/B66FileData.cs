using System.Xml.Serialization;

namespace B66Utils;

public class B66FileData
{
	[XmlElement("typ")]
	public int Datentyp;

	[XmlElement("dev")]
	public B66DeviceType[] HardwareList;

	[XmlElement("size")]
	public int DataSize;

	[XmlElement("data")]
	public B66Data data;

	[XmlElement("fname")]
	public string Filename;

	[XmlElement("sig")]
	public int SignatureVersion;

	[XmlElement("crypt")]
	public int CryptoVersion;

	[XmlElement("compress")]
	public int CompressionVersion;

	[XmlElement("version")]
	public string Version;

	[XmlElement("build")]
	public int Buildnummer;

	[XmlElement("desc")]
	public string Description;

	[XmlIgnore]
	public byte[] Data
	{
		get
		{
			return data.Data;
		}
		set
		{
			DataSize = value.Length;
			data = new B66Data
			{
				Data = value,
				Encoding = "base64"
			};
		}
	}

	public bool ShouldSerializeSignatureDatentyp()
	{
		return Datentyp > 0;
	}

	public bool ShouldSerializeSignatureDataSize()
	{
		return DataSize > 0;
	}

	public bool ShouldSerializeSignatureVersion()
	{
		return SignatureVersion > 0;
	}

	public bool ShouldSerializeCryptoVersion()
	{
		return CryptoVersion > 0;
	}

	public bool ShouldSerializeCompressionVersion()
	{
		return CompressionVersion > 0;
	}

	public bool ShouldSerializeBuildnummer()
	{
		return Buildnummer > 0;
	}
}
