using System;
using System.Net;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class GatewayConfigurationDfue : GatewayConfiguration
{
	[Flags]
	public enum OptionFlagsType : ushort
	{
		EthernetStaticIp = 1,
		DhcpServer = 2,
		AutomaticDaylightSavingTime = 4,
		ConfigPasswordEnabled = 8,
		ForceUDPAuth = 0x10,
		PortalEnabled = 0x20,
		TcpConfigEnabled = 0x40,
		ModbusForceAesEncryption = 0x80,
		MobileConnectionDisabled = 0x100,
		MobileAllowRoaming = 0x200,
		MobileNoForceConnect = 0x400,
		MobileUseApn2 = 0x800
	}

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mName = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	public byte[] AdminPasswortHash = new byte[32];

	public ushort mOptionFlags;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mDebugUdpAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mNtpServerAddress = new byte[64];

	private short mTimezone;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] ModbusAesInitKeyHash = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mEthernetIpAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mEthernetSubnetMask = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mEthernetGatewayAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mEthernetDnsAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mEthernetDhcpStartAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mPortalDomain1 = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mPortalDomain2 = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public ushort[] PortalPorts = new ushort[2] { 443, 443 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	public ushort[] PortalPushIntervals = new ushort[4] { 0, 1, 15, 1440 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileAccessPointName = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileAccessPointName2 = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mMobileDnsAddress = new byte[4];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileUsername = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobilePassword = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
	private byte[] mMobileSimPin = new byte[16];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mDynDnsDomain = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mDynDnsServer = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mDynDnsUsername = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mDynDnsPassword = new byte[32];

	public ushort DebugFlags { get; set; }

	public ushort DebugUdpPort { get; set; }

	public ushort NtpUpdatePeriod { get; set; }

	public uint RS232Baudrate { get; set; }

	private byte mRS232Mode { get; set; }

	public ushort UartReceiveTimeout { get; set; }

	public ushort UartAutoRepaet { get; set; }

	public ushort ModbusDeviceAddress { get; set; }

	public ushort ModbusTcpPort { get; set; }

	public ushort ModbusTcpIdleTimeout { get; set; }

	private int EthernetIdleTimeout { get; set; }

	public ushort PortalKeepAliveIntervall { get; set; }

	public byte MobileMinimalAsu { get; set; }

	public ushort MobileForceConnectCountryCode { get; set; }

	public byte MobileForceConnectNetworkCode { get; set; }

	public byte MobileFrequencyRegions { get; set; }

	public ushort MobilePingTestInterval { get; set; }

	public uint MobilePingTestIp { get; set; }

	public string Name
	{
		get
		{
			return ByteArray2String(mName);
		}
		set
		{
			mName = String2ByteArray(value, 32);
		}
	}

	public string AdminPassword
	{
		get
		{
			return "****";
		}
		set
		{
			AdminPasswortHash = CryptoHelper.SHA256GetHash(value);
		}
	}

	public bool IsEthernetStaticIp
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.EthernetStaticIp);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.EthernetStaticIp, value);
		}
	}

	public bool IsDhcpServer
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.DhcpServer);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.DhcpServer, value);
		}
	}

	public bool IsAutomaticDaylightSavingTime
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.AutomaticDaylightSavingTime);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.AutomaticDaylightSavingTime, value);
		}
	}

	public bool IsConfigPasswordEnabled
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.ConfigPasswordEnabled);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.ConfigPasswordEnabled, value);
		}
	}

	public bool IsPortalLoginOnly
	{
		get
		{
			return !IsConfigPasswordEnabled;
		}
		set
		{
			IsConfigPasswordEnabled = !value;
		}
	}

	public bool IsForceUDPAuth
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.ForceUDPAuth);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.ForceUDPAuth, value);
		}
	}

	public bool IsPortalEnabled
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.PortalEnabled);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.PortalEnabled, value);
		}
	}

	public bool IsModbusForceAesEncryption
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.ModbusForceAesEncryption);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.ModbusForceAesEncryption, value);
		}
	}

	public bool IsTcpConfigEnabled
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.TcpConfigEnabled);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.TcpConfigEnabled, value);
		}
	}

	public bool IsTcpConfigDisabeled
	{
		get
		{
			return !IsTcpConfigEnabled;
		}
		set
		{
			IsTcpConfigEnabled = !value;
		}
	}

	public bool IsMobileConnectionDisabled
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.MobileConnectionDisabled);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.MobileConnectionDisabled, value);
		}
	}

	public bool IsMobileConnectionEnabled
	{
		get
		{
			return !IsMobileConnectionDisabled;
		}
		set
		{
			IsMobileConnectionDisabled = !value;
		}
	}

	public bool IsMobileAllowRoaming
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.MobileAllowRoaming);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.MobileAllowRoaming, value);
		}
	}

	public bool IsMobileNoForceConnect
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.MobileNoForceConnect);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.MobileNoForceConnect, value);
		}
	}

	public bool IsMobileUseApn2
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.MobileUseApn2);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.MobileUseApn2, value);
		}
	}

	public IPAddress DebugUdpAddress
	{
		get
		{
			return new IPAddress(mDebugUdpAddress.GetReverse());
		}
		set
		{
			mDebugUdpAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public string NTPServerAddress
	{
		get
		{
			return ByteArray2String(mNtpServerAddress);
		}
		set
		{
			mNtpServerAddress = String2ByteArray(value, 64);
		}
	}

	public bool IsNTPEnabled
	{
		get
		{
			if (NTPServerAddress != null)
			{
				return NTPServerAddress.Length != 0;
			}
			return false;
		}
		set
		{
			if (value)
			{
				NTPServerAddress = "device.sam-digital.net";
			}
			else
			{
				NTPServerAddress = "";
			}
		}
	}

	public TimeSpan Timezone
	{
		get
		{
			return new TimeSpan((int)Math.Floor((decimal)(mTimezone / 100)), mTimezone % 100, 0);
		}
		set
		{
			mTimezone = (short)(value.Hours * 100 + value.Minutes);
		}
	}

	public UartModus RS232Mode
	{
		get
		{
			return new UartModus(mRS232Mode);
		}
		set
		{
			mRS232Mode = value.getByte();
		}
	}

	public string ModbusAesInitKey
	{
		get
		{
			return "****";
		}
		set
		{
			ModbusAesInitKeyHash = CryptoHelper.SHA256GetHash(value);
		}
	}

	public IPAddress EthernetIpAddress
	{
		get
		{
			return new IPAddress(mEthernetIpAddress.GetReverse());
		}
		set
		{
			mEthernetIpAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public IPAddress EthernetSubnetMask
	{
		get
		{
			return new IPAddress(mEthernetSubnetMask.GetReverse());
		}
		set
		{
			mEthernetSubnetMask = value.GetAddressBytes().GetReverse();
		}
	}

	public IPAddress EthernetGatewayAddress
	{
		get
		{
			return new IPAddress(mEthernetGatewayAddress.GetReverse());
		}
		set
		{
			mEthernetGatewayAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public IPAddress EthernetDnsAddress
	{
		get
		{
			return new IPAddress(mEthernetDnsAddress.GetReverse());
		}
		set
		{
			mEthernetDnsAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public IPAddress EthernetDhcpStartAddress
	{
		get
		{
			return new IPAddress(mEthernetDhcpStartAddress.GetReverse());
		}
		set
		{
			mEthernetDhcpStartAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public string[] PortalDomains
	{
		get
		{
			return new string[2]
			{
				ByteArray2String(mPortalDomain1),
				ByteArray2String(mPortalDomain2)
			};
		}
		set
		{
			mPortalDomain1 = String2ByteArray(value[0], 64);
			mPortalDomain2 = String2ByteArray(value[1], 64);
		}
	}

	public string MobileAccessPointName
	{
		get
		{
			return ByteArray2String(mMobileAccessPointName);
		}
		set
		{
			mMobileAccessPointName = String2ByteArray(value, 32);
		}
	}

	public string MobileAccessPointName2
	{
		get
		{
			return ByteArray2String(mMobileAccessPointName2);
		}
		set
		{
			mMobileAccessPointName2 = String2ByteArray(value, 32);
		}
	}

	public IPAddress MobileDnsAddress
	{
		get
		{
			return new IPAddress(mMobileDnsAddress.GetReverse());
		}
		set
		{
			mMobileDnsAddress = value.GetAddressBytes().GetReverse();
		}
	}

	public string MobileUsername
	{
		get
		{
			return ByteArray2String(mMobileUsername);
		}
		set
		{
			mMobileUsername = String2ByteArray(value, 32);
		}
	}

	public string MobilePassword
	{
		get
		{
			return "****";
		}
		set
		{
			mMobilePassword = String2ByteArray(value, 32);
		}
	}

	public string MobileSimPin
	{
		get
		{
			return ByteArray2String(mMobileSimPin);
		}
		set
		{
			mMobileSimPin = String2ByteArray(value, 16);
		}
	}

	public string DynDnsDomain
	{
		get
		{
			return ByteArray2String(mDynDnsDomain);
		}
		set
		{
			mDynDnsDomain = String2ByteArray(value, 64);
		}
	}

	public string DynDnsServer
	{
		get
		{
			return ByteArray2String(mDynDnsServer);
		}
		set
		{
			mDynDnsServer = String2ByteArray(value, 64);
		}
	}

	public string DynDnsUsername
	{
		get
		{
			return ByteArray2String(mDynDnsUsername);
		}
		set
		{
			mDynDnsUsername = String2ByteArray(value, 32);
		}
	}

	public string DynDnsPassword
	{
		get
		{
			return "****";
		}
		set
		{
			mDynDnsPassword = String2ByteArray(value, 32);
		}
	}

	public bool IsDynDnsEnabled
	{
		get
		{
			return DynDnsDomain.Length != 0;
		}
		set
		{
			if (!value)
			{
				DynDnsDomain = "";
			}
		}
	}

	public bool GetOptionFlag(OptionFlagsType flag)
	{
		return GetFlag(mOptionFlags, (ushort)flag);
	}

	public void SetOptionFlag(OptionFlagsType flag, bool to)
	{
		mOptionFlags = SetFlag(mOptionFlags, (ushort)flag, to);
	}

	public GatewayConfigurationDfue()
	{
	}

	public GatewayConfigurationDfue(byte[] data)
		: base(data)
	{
	}
}
