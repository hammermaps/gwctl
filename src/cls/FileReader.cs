using System.IO;

namespace GWconfig.cls;

public static class FileReader
{
	public static byte[] ReadFileFromPath(string filePath)
	{
		return File.ReadAllBytes(filePath);
	}
}
