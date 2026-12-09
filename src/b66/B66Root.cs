using System.Xml.Serialization;

namespace B66Utils;

[XmlRoot("b66", Namespace = "http://www.kt-elektronik.de", IsNullable = false)]
public class B66Root
{
	[XmlElement("version")]
	public int Version;

	[XmlElement("desc")]
	public string Description;

	[XmlElement("verify")]
	public string Verify;

	[XmlArray("files")]
	[XmlArrayItem("file")]
	public B66FileData[] FileList;

	public bool ShouldSerializeCryptoVersion()
	{
		if (Version < 1)
		{
			Version = 1;
		}
		return true;
	}
}
