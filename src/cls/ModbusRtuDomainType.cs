using System;
using System.Runtime.InteropServices;
using System.Text;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ModbusRtuDomainType
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mHostname;

	public ushort Port { get; set; }

	public string Hostname
	{
		get
		{
			if (mHostname != null)
			{
				return Encoding.ASCII.GetString(mHostname).TrimEnd(default(char));
			}
			return "";
		}
		set
		{
			mHostname = new byte[64];
			Encoding.ASCII.GetBytes(value).CopyTo(mHostname, 0);
		}
	}

	public void Clear()
	{
		if (mHostname != null)
		{
			Array.Clear(mHostname, 0, mHostname.Length);
		}
		Port = 0;
	}
}
