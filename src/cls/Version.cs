using System.Reflection;

namespace GWconfig.cls;

public static class Version
{
	public static string GetString()
	{
		string text = Assembly.GetExecutingAssembly().GetName().Version.Major + "." + Assembly.GetExecutingAssembly().GetName().Version.Minor;
		if (Assembly.GetExecutingAssembly().GetName().Version.Build > 0)
		{
			text = text + "." + Assembly.GetExecutingAssembly().GetName().Version.Build;
		}
		return text;
	}

	public static string GetFullString()
	{
		return GetString() + " (Build " + Assembly.GetExecutingAssembly().GetName().Version.Revision + ")";
	}
}
