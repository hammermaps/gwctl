using System.IO;
using System.Text;

namespace B66Utils;

public class Utf8StringWriter : StringWriter
{
	public override Encoding Encoding => Encoding.UTF8;
}
