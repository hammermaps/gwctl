using System.Xml.Serialization;

namespace B66Utils;

public class B66Data
{
	[XmlAttribute("encoding")]
	public string Encoding;

	[XmlText]
	public byte[] Data;
}
