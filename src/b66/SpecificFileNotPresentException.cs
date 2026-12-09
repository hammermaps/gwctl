using System;

namespace B66Utils;

public class SpecificFileNotPresentException : Exception
{
	public SpecificFileNotPresentException()
		: base("No specific file from list present. Run device support check first")
	{
	}
}
