using System.Xml.Serialization;

namespace B66Utils;

public class B66DeviceType
{
	[XmlElement("type")]
	public int Type;

	[XmlElement("hardware")]
	public int HardwareVersion;
}
