using System;
using System.Net;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class GatewayConfigurationSamio : GatewayConfiguration
{
	[Flags]
	public enum OptionFlagsType : ushort
	{
		EthernetStaticIp = 1,
		DhcpServer = 2,
		AutomaticDaylightSavingTime = 4,
		ModbusUseFrames = 8,
		ModbusbusTimeBroadcast = 0x10,
		ModbusForceAesEncryption = 0x20,
		ConfigPasswordEnabled = 0x40,
		ForceUDPAuth = 0x80,
		PortalEnabled = 0x100,
		TurboDisabled = 0x200,
		TcpConfigEnabled = 0x400,
		IncreacedInterferenceResistance = 0x800
	}

	[Flags]
	public enum AATypeFlag : byte
	{
		AA1 = 1,
		AA2 = 2,
		AA3 = 4,
		AA4 = 8
	}

	public enum AESensorType : byte
	{
		NI1000DIN,
		NI1000TC5000,
		Ohm,
		PT1000,
		PTC,
		BE,
		SetPointChange,
		Schaltfuehler,
		Voltage,
		Power0_20mA,
		Power4_20mA,
		DS,
		KTY82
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

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
	public ushort[] WmzAddress = new ushort[3] { 255, 255, 255 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
	private ushort[] mWmzParams;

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

	private byte mAATypes;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 7)]
	public byte[] AESensorTypes = new byte[7] { 8, 8, 3, 3, 3, 3, 3 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public ControllerParamtersType[] ControllerParameters = new ControllerParamtersType[2]
	{
		new ControllerParamtersType(45, 20, 120, 0, 900, 200, 50, 30, 2, 2, 0, 100, 0, 0, 0, 20),
		new ControllerParamtersType(45, 20, 120, 0, 900, 200, 50, 30, 2, 2, 0, 100, 0, 0, 0, 20)
	};

	private byte mAAInverse;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 60)]
	public WmzConfigurationType[] WmzConfigurations = new WmzConfigurationType[60];

	public ushort DebugFlags { get; set; }

	public ushort DebugUdpPort { get; set; }

	public ushort NtpUpdatePeriod { get; set; }

	public uint RS485Baudrate { get; set; }

	private byte mRS485Mode { get; set; }

	public ushort UartReceiveTimeout { get; set; }

	public ushort UartAutoRepaet { get; set; }

	public ushort ControllerKeyNumber { get; set; }

	public ushort ModbusDeviceAddress { get; set; }

	public ushort ModbusTcpPort { get; set; }

	public ushort ModbusTcpIdleTimeout { get; set; }

	public ushort WmzIntervall { get; set; }

	private int EthernetIdleTimeout { get; set; }

	public ushort PortalKeepAliveIntervall { get; set; }

	public byte MinibusStartAddress { get; set; }

	public ushort MinibusConnectionTimeout { get; set; }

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

	public bool IsModbusUseFrames
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.ModbusUseFrames);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.ModbusUseFrames, value);
		}
	}

	public bool IsModbusbusTimeBroadcast
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.ModbusbusTimeBroadcast);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.ModbusbusTimeBroadcast, value);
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

	public bool IsIncreasedInterferenceResistance
	{
		get
		{
			return GetOptionFlag(OptionFlagsType.IncreacedInterferenceResistance);
		}
		set
		{
			SetOptionFlag(OptionFlagsType.IncreacedInterferenceResistance, value);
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

	public UartModus RS485Mode
	{
		get
		{
			return new UartModus(mRS485Mode);
		}
		set
		{
			mRS485Mode = value.getByte();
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

	public ushort[] WmzType
	{
		get
		{
			return new ushort[3]
			{
				mWmzParams[0],
				mWmzParams[2],
				mWmzParams[4]
			};
		}
		set
		{
			mWmzParams[0] = value[0];
			mWmzParams[2] = value[1];
			mWmzParams[4] = value[2];
		}
	}

	public ushort[] WmzMode
	{
		get
		{
			return new ushort[3]
			{
				mWmzParams[1],
				mWmzParams[3],
				mWmzParams[5]
			};
		}
		set
		{
			mWmzParams[1] = value[0];
			mWmzParams[3] = value[1];
			mWmzParams[5] = value[2];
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

	public bool IsAA1PWM
	{
		get
		{
			return GetFlag(mAATypes, 1);
		}
		set
		{
			SetFlag(mAATypes, 1, value);
		}
	}

	public bool IsAA2PWM
	{
		get
		{
			return GetFlag(mAATypes, 2);
		}
		set
		{
			SetFlag(mAATypes, 2, value);
		}
	}

	public bool IsAA3PWM
	{
		get
		{
			return GetFlag(mAATypes, 4);
		}
		set
		{
			SetFlag(mAATypes, 4, value);
		}
	}

	public bool IsAA4PWM
	{
		get
		{
			return GetFlag(mAATypes, 8);
		}
		set
		{
			SetFlag(mAATypes, 8, value);
		}
	}

	public bool IsAA1Inverse
	{
		get
		{
			return GetFlag(mAAInverse, 1);
		}
		set
		{
			SetFlag(mAAInverse, 1, value);
		}
	}

	public bool IsAA2Inverse
	{
		get
		{
			return GetFlag(mAAInverse, 2);
		}
		set
		{
			SetFlag(mAAInverse, 2, value);
		}
	}

	public bool IsAA3Inverse
	{
		get
		{
			return GetFlag(mAAInverse, 4);
		}
		set
		{
			SetFlag(mAAInverse, 4, value);
		}
	}

	public bool IsAA4Inverse
	{
		get
		{
			return GetFlag(mAAInverse, 8);
		}
		set
		{
			SetFlag(mAAInverse, 8, value);
		}
	}

	public ControllerParamtersType ControllerParametersHK1
	{
		get
		{
			return ControllerParameters[0];
		}
		set
		{
			ControllerParameters[0] = value;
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

	public GatewayConfigurationSamio()
	{
	}

	public GatewayConfigurationSamio(byte[] data)
		: base(data)
	{
	}
}
