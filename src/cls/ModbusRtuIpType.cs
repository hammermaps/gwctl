using System;
using System.Net;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ModbusRtuIpType
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mIp;

	public ushort Port { get; set; }

	public IPAddress Ip
	{
		get
		{
			if (mIp != null)
			{
				return new IPAddress(mIp.GetReverse());
			}
			return IPAddress.Any;
		}
		set
		{
			mIp = value.GetAddressBytes().GetReverse();
		}
	}

	public void Clear()
	{
		if (mIp != null)
		{
			Array.Clear(mIp, 0, mIp.Length);
		}
		Port = 0;
	}
}
