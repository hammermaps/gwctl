using System;
using System.Net;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class GatewayConfigurationGgw : GatewayConfiguration
{
	[Flags]
	public enum OptionFlags1Type : ushort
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
		IncreasedInterferenceResistance = 0x800,
		ModbusUartAsMaster = 0x1000,
		ModbusTcpDisable = 0x2000,
		MobileConnectionDisabled = 0x4000,
		MobileAllowRoaming = 0x8000
	}

	[Flags]
	public enum OptionFlags2Type : ushort
	{
		AnalogDirection = 1,
		TTLActive = 2,
		BinaryOutputDefault = 4,
		ModbusScan = 8,
		ModbusRS485Scan = 0x10,
		MinibusActive = 0x20,
		AnalogSensorTypeVoltage = 0x40,
		MobileNoForceConnect = 0x80,
		MobileUseApn2 = 0x100,
		DacPwm = 0x200,
		DacStaticInput = 0x400,
		DacOffline = 0x800,
		DacInvert = 0x1000
	}

	[Flags]
	public enum OptionFlags3Type : ushort
	{
		Gateway = 1,
		UartUseAll = 2,
		HttpServer = 4,
		SamsonSmtpRelay = 8,
		UARTMaster = 0x10,
		UARTRS232 = 0x20
	}

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mName = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mAdminPasswortHash = new byte[32];

	private ushort mOptionFlags1 = 37230;

	private ushort mOptionFlags2 = 4;

	private ushort mOptionFlags3;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mDebugUdpAddress = new byte[4];

	public ushort DebugUdpPort = 4900;

	public ushort DebugRoutingInterface = 5;

	public ushort UartAutoRepaet = 2;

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

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
	private byte[] mMobileSimPin = new byte[16];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileAccessPointName = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileAccessPointName2 = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobileUsername = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mMobilePassword = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	private byte[] mMobileDnsAddress = new byte[4];

	public byte MobileMinimalAsu = 8;

	public ushort MobilePingTestInterval = 900;

	public uint MobilePingTestIp = 134744072u;

	public ushort MobileM66ModemConnectionTime = 90;

	public ushort MobileBC66ModemConnectionTime = 900;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mDynDnsDomain = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mDynDnsServer = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mDynDnsUsername = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mDynDnsPassword = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mNtpServerAddress = new byte[64];

	private short mTimezone;

	private int EthernetIdleTimeout = 360;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmtpHostAddress = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmtpUsername = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmtpPassword = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmtpFromMailAddress = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmtpToMailAddress = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mSmsRecipientNumber = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mNotifyConditions = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 160)]
	private byte[] mNotifyText1 = new byte[160];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 160)]
	private byte[] mNotifyText2 = new byte[160];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 160)]
	private byte[] mNotifyText3 = new byte[160];

	public ushort MessageDelayTime = 10;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
	public ModbusRtuDomainType[] RtuToTcpDomains = new ModbusRtuDomainType[5];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 55)]
	public ModbusRtuIpType[] RtuToTcpIPs = new ModbusRtuIpType[55];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 60)]
	public ModbusRtuStationType[] RtuToTcpStations = new ModbusRtuStationType[60];

	public ushort RtuToTcpConnectionBlockTime = 300;

	public uint RtuToTcpBufferSize = 512u;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
	private byte[] mModbusAesInitKeyHash = new byte[32];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
	public ushort[] WmzAddress = new ushort[3] { 255, 255, 255 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
	private ushort[] mWmzParameters = new ushort[6];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mPortalDomain1 = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
	private byte[] mPortalDomain2 = new byte[64];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public ushort[] PortalPorts = new ushort[2] { 443, 443 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	public ushort[] PortalPushIntervals = new ushort[4] { 0, 1, 15, 1440 };

	public byte MinibusStartAddress = 11;

	public ushort MinibusConnectionTimeout = 540;

	private short mAnalogThreshold;

	public byte AdcFilter = 3;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
	public byte[] Adc2AeMovingAverageNumbers = new byte[5];

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
	public byte[] Adc2AeSensorType = new byte[5] { 0, 1, 3, 3, 255 };

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
	public short[] Adc2AeOffset = new short[5];

	public ushort DebugFlags { get; set; }

	public ushort DebugRoutingOption { get; set; }

	public uint RS232Baudrate { get; set; }

	public uint RS485Baudrate { get; set; }

	private byte mRS232Mode { get; set; }

	private byte mRS485Mode { get; set; }

	public ushort UartReceiveTimeout { get; set; }

	public ushort MobileForceConnectCountryCode { get; set; }

	public ushort MobileForceConnectNetworkCode { get; set; }

	public byte MobileFrequencyRegions { get; set; }

	public ushort NtpUpdatePeriod { get; set; }

	public ushort SmtpHostPort { get; set; }

	public byte MaxMessageCountPerDay { get; set; }

	public ushort RtuToTcpTimeout { get; set; }

	public byte RtuToTcpMaxRetries { get; set; }

	public ushort ModbusDeviceAddress { get; set; }

	public ushort ModbusTcpPort { get; set; }

	public ushort ModbusTcpIdleTimeout { get; set; }

	public ushort WmzInterval { get; set; }

	public ushort ControllerKeyNumber { get; set; }

	public ushort PortalKeepAliveInterval { get; set; }

	public short CalibrationValueVoltage { get; set; }

	public short CalibrationValuePT1000 { get; set; }

	private short mAnalogHysteresis { get; set; }

	public ushort DacDataInput { get; set; }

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
			mAdminPasswortHash = CryptoHelper.SHA256GetHash(value);
		}
	}

	public byte[] AdminPasswordHash
	{
		get
		{
			return mAdminPasswortHash;
		}
		set
		{
			mAdminPasswortHash = value;
		}
	}

	public bool IsEthernetStaticIp
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.EthernetStaticIp);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.EthernetStaticIp, value);
		}
	}

	public bool IsDhcpServer
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.DhcpServer);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.DhcpServer, value);
		}
	}

	public bool IsAutomaticDaylightSavingTime
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.AutomaticDaylightSavingTime);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.AutomaticDaylightSavingTime, value);
		}
	}

	public bool IsModbusUseFrames
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.ModbusUseFrames);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ModbusUseFrames, value);
		}
	}

	public bool IsModbusbusTimeBroadcast
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.ModbusbusTimeBroadcast);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ModbusbusTimeBroadcast, value);
		}
	}

	public bool IsModbusForceAesEncryption
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.ModbusForceAesEncryption);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ModbusForceAesEncryption, value);
		}
	}

	public bool IsConfigPasswordEnabled
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.ConfigPasswordEnabled);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ConfigPasswordEnabled, value);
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
			return GetOptionFlag1(OptionFlags1Type.ForceUDPAuth);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ForceUDPAuth, value);
		}
	}

	public bool IsPortalEnabled
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.PortalEnabled);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.PortalEnabled, value);
		}
	}

	public bool IsTurboDisabled
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.TurboDisabled);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.TurboDisabled, value);
		}
	}

	public bool IsTcpConfigEnabled
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.TcpConfigEnabled);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.TcpConfigEnabled, value);
		}
	}

	public bool IsTcpConfigDisabled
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
			return GetOptionFlag1(OptionFlags1Type.IncreasedInterferenceResistance);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.IncreasedInterferenceResistance, value);
		}
	}

	public bool IsModbusUartAsMaster
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.ModbusUartAsMaster);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.ModbusUartAsMaster, value);
		}
	}

	public bool IsModbusUartAsSlave
	{
		get
		{
			return !IsModbusUartAsMaster;
		}
		set
		{
			IsModbusUartAsMaster = !value;
		}
	}

	public bool IsModbusUartAsMasterAndUseFrames
	{
		get
		{
			if (IsModbusUartAsMaster)
			{
				return IsModbusUseFrames;
			}
			return false;
		}
	}

	public bool IsMobileConnectionDisabled
	{
		get
		{
			return GetOptionFlag1(OptionFlags1Type.MobileConnectionDisabled);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.MobileConnectionDisabled, value);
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
			return GetOptionFlag1(OptionFlags1Type.MobileAllowRoaming);
		}
		set
		{
			SetOptionFlag1(OptionFlags1Type.MobileAllowRoaming, value);
		}
	}

	public bool IsAnalogDirectionDeceed
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.AnalogDirection);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.AnalogDirection, value);
		}
	}

	public bool IsTTLActive
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.TTLActive);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.TTLActive, value);
		}
	}

	public bool IsModbusScan
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.ModbusScan);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.ModbusScan, value);
		}
	}

	public bool IsModbusRS485Scan
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.ModbusRS485Scan);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.ModbusRS485Scan, value);
		}
	}

	public bool IsAnalogSensorTypeVoltage
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.AnalogSensorTypeVoltage);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.AnalogSensorTypeVoltage, value);
		}
	}

	public bool IsMobileNoForceConnect
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.MobileNoForceConnect);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.MobileNoForceConnect, value);
		}
	}

	public bool IsMobileUseApn2
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.MobileUseApn2);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.MobileUseApn2, value);
		}
	}

	public bool IsDacPwm
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.DacPwm);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.DacPwm, value);
		}
	}

	public bool IsDacStaticInput
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.DacStaticInput);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.DacStaticInput, value);
		}
	}

	public bool IsDacOffline
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.DacOffline);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.DacOffline, value);
		}
	}

	public bool IsDacInvert
	{
		get
		{
			return GetOptionFlag2(OptionFlags2Type.DacInvert);
		}
		set
		{
			SetOptionFlag2(OptionFlags2Type.DacInvert, value);
		}
	}

	public bool IsHttpServer
	{
		get
		{
			return GetOptionFlag3(OptionFlags3Type.HttpServer);
		}
		set
		{
			SetOptionFlag3(OptionFlags3Type.HttpServer, value);
		}
	}

	public bool IsSamsonSmtpRelay
	{
		get
		{
			return GetOptionFlag3(OptionFlags3Type.SamsonSmtpRelay);
		}
		set
		{
			SetOptionFlag3(OptionFlags3Type.SamsonSmtpRelay, value);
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

	public int RS232ModeIndex
	{
		get
		{
			return RS232Mode.Index;
		}
		set
		{
			UartModus rS232Mode = RS232Mode;
			rS232Mode.Index = value;
			RS232Mode = rS232Mode;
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

	public int RS485ModeIndex
	{
		get
		{
			return RS485Mode.Index;
		}
		set
		{
			UartModus rS485Mode = RS485Mode;
			rS485Mode.Index = value;
			RS485Mode = rS485Mode;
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
			return ByteArray2String(mMobilePassword);
		}
		set
		{
			mMobilePassword = String2ByteArray(value, 32);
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
			return ByteArray2String(mDynDnsPassword);
		}
		set
		{
			mDynDnsPassword = String2ByteArray(value, 32);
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

	public string SmtpHostAddress
	{
		get
		{
			return ByteArray2String(mSmtpHostAddress);
		}
		set
		{
			mSmtpHostAddress = String2ByteArray(value, 32);
		}
	}

	public string SmtpUsername
	{
		get
		{
			return ByteArray2String(mSmtpUsername);
		}
		set
		{
			mSmtpUsername = String2ByteArray(value, 32);
		}
	}

	public string SmtpPassword
	{
		get
		{
			return ByteArray2String(mSmtpPassword);
		}
		set
		{
			mSmtpPassword = String2ByteArray(value, 32);
		}
	}

	public string SmtpFromMailAddress
	{
		get
		{
			return ByteArray2String(mSmtpFromMailAddress);
		}
		set
		{
			mSmtpFromMailAddress = String2ByteArray(value, 32);
		}
	}

	public string SmtpToMailAddress
	{
		get
		{
			return ByteArray2String(mSmtpToMailAddress);
		}
		set
		{
			mSmtpToMailAddress = String2ByteArray(value, 32);
		}
	}

	public string SmsRecipientNumber
	{
		get
		{
			return ByteArray2String(mSmsRecipientNumber);
		}
		set
		{
			mSmsRecipientNumber = String2ByteArray(value, 32);
		}
	}

	public NachrichtBedinungList NotifyConditions
	{
		get
		{
			return new NachrichtBedinungList(mNotifyConditions);
		}
		set
		{
			mNotifyConditions = value.getBytes();
		}
	}

	public string[] NotifyTexts
	{
		get
		{
			return new string[3]
			{
				ByteArray2String(mNotifyText1),
				ByteArray2String(mNotifyText2),
				ByteArray2String(mNotifyText3)
			};
		}
		set
		{
			mNotifyText1 = String2ByteArray(value[0], 160);
			mNotifyText2 = String2ByteArray(value[1], 160);
			mNotifyText3 = String2ByteArray(value[2], 160);
		}
	}

	public byte[] ModbusAesInitKeyHash
	{
		get
		{
			return mModbusAesInitKeyHash;
		}
		set
		{
			mModbusAesInitKeyHash = value;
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
			mModbusAesInitKeyHash = CryptoHelper.SHA256GetHash(value);
		}
	}

	public ushort[] WmzType
	{
		get
		{
			return new ushort[3]
			{
				mWmzParameters[0],
				mWmzParameters[2],
				mWmzParameters[4]
			};
		}
		set
		{
			mWmzParameters[0] = value[0];
			mWmzParameters[2] = value[1];
			mWmzParameters[4] = value[2];
		}
	}

	public ushort[] WmzMode
	{
		get
		{
			return new ushort[3]
			{
				mWmzParameters[1],
				mWmzParameters[3],
				mWmzParameters[5]
			};
		}
		set
		{
			mWmzParameters[1] = value[0];
			mWmzParameters[3] = value[1];
			mWmzParameters[5] = value[2];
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

	public double AnalogThreshold
	{
		get
		{
			if (IsAnalogSensorTypeVoltage)
			{
				return (double)mAnalogThreshold / 100.0;
			}
			return (double)mAnalogThreshold / 10.0;
		}
		set
		{
			if (IsAnalogSensorTypeVoltage)
			{
				mAnalogThreshold = Convert.ToInt16(value * 100.0);
			}
			else
			{
				mAnalogThreshold = Convert.ToInt16(value * 10.0);
			}
		}
	}

	public double AnalogHysteresis
	{
		get
		{
			if (IsAnalogSensorTypeVoltage)
			{
				return (double)mAnalogHysteresis / 100.0;
			}
			return (double)mAnalogHysteresis / 10.0;
		}
		set
		{
			if (IsAnalogSensorTypeVoltage)
			{
				mAnalogHysteresis = Convert.ToInt16(value * 100.0);
			}
			else
			{
				mAnalogHysteresis = Convert.ToInt16(value * 10.0);
			}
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

	public bool GetOptionFlag1(OptionFlags1Type flag)
	{
		return GetFlag(mOptionFlags1, (ushort)flag);
	}

	public void SetOptionFlag1(OptionFlags1Type flag, bool to)
	{
		mOptionFlags1 = SetFlag(mOptionFlags1, (ushort)flag, to);
	}

	public bool GetOptionFlag2(OptionFlags2Type flag)
	{
		return GetFlag(mOptionFlags2, (ushort)flag);
	}

	public void SetOptionFlag2(OptionFlags2Type flag, bool to)
	{
		mOptionFlags2 = SetFlag(mOptionFlags2, (ushort)flag, to);
	}

	public bool GetOptionFlag3(OptionFlags3Type flag)
	{
		return GetFlag(mOptionFlags3, (ushort)flag);
	}

	public void SetOptionFlag3(OptionFlags3Type flag, bool to)
	{
		mOptionFlags3 = SetFlag(mOptionFlags3, (ushort)flag, to);
	}

	public GatewayConfigurationGgw()
	{
	}

	public GatewayConfigurationGgw(byte[] data)
		: base(data)
	{
	}

	public GatewayConfigurationGgw(geraet configuration)
	{
		DataSize = (ushort)(Marshal.SizeOf(this) - Marshal.SizeOf(new GatewayConfiguration()));
		Name = configuration.Name;
		AdminPasswordHash = configuration.PasswordHash;
		IsEthernetStaticIp = configuration.StaticIP;
		IsDhcpServer = configuration.asDHCPServer;
		IsAutomaticDaylightSavingTime = configuration.NtpAutoSommerzeit;
		IsModbusUseFrames = configuration.Frames;
		IsModbusbusTimeBroadcast = configuration.MbZeitBroadcast;
		IsModbusForceAesEncryption = configuration.isAesModbusExklusiv;
		IsPortalLoginOnly = configuration.IsPortalPasswordLoginOnly;
		IsForceUDPAuth = configuration.IsForceUDPLogin;
		IsPortalEnabled = configuration.isPortalEnabled;
		IsTurboDisabled = configuration.isModbusTurboDisabled;
		IsTcpConfigEnabled = configuration.isTcpAktivated;
		IsIncreasedInterferenceResistance = configuration.IsIncreasedInterferenceResistance;
		IsModbusUartAsSlave = configuration.TCPtoRTU_Enabled;
		IsMobileConnectionEnabled = configuration.GprsEnabled;
		IsMobileAllowRoaming = configuration.RoamingEnabled;
		IsAnalogDirectionDeceed = configuration.AnalogWirkrichtung;
		IsTTLActive = configuration.TTLAktiv;
		IsModbusScan = configuration.ModbusScan;
		IsModbusRS485Scan = configuration.RS485Scan;
		IsAnalogSensorTypeVoltage = configuration.AE_10Volt;
		IsMobileNoForceConnect = configuration.GPRSNoForceConnect;
		IsMobileUseApn2 = configuration.IsAPN2Activ;
		IsDacPwm = configuration.AnalogausgangUsePWM;
		IsDacStaticInput = configuration.AnalogausgangIsStatic;
		IsDacOffline = configuration.AnalogausgangIsOffline;
		IsDacInvert = configuration.AnalogausgangIsInverse;
		IsHttpServer = configuration.HttpAktiv;
		IsSamsonSmtpRelay = configuration.SmtpSamsonDefault;
		RS232Baudrate = configuration.Bautrate;
		RS485Baudrate = configuration.Bautrate485;
		RS232Mode = configuration.Modus232;
		RS485Mode = configuration.Modus485;
		UartReceiveTimeout = configuration.Timeout;
		EthernetIpAddress = configuration.IPAdresseStat;
		EthernetSubnetMask = configuration.Subnetmaske;
		EthernetGatewayAddress = configuration.Gateway;
		EthernetDnsAddress = configuration.DnsServerAdr;
		EthernetDhcpStartAddress = configuration.DHCPStartAdr;
		MobileSimPin = configuration.GprsSimPin;
		MobileAccessPointName = configuration.GprsApn;
		MobileUsername = configuration.GprsBenutzername;
		if (configuration.GprsPasswort != null)
		{
			MobilePassword = configuration.GprsPasswort;
		}
		MobileDnsAddress = configuration.GprsDns;
		DynDnsDomain = configuration.DynDNSDomain;
		DynDnsServer = configuration.DynDNSServer;
		DynDnsUsername = configuration.DynDNSBenutzername;
		if (configuration.DynDNSPasswort != null)
		{
			DynDnsPassword = configuration.DynDNSPasswort;
		}
		NTPServerAddress = configuration.NtpServer;
		NtpUpdatePeriod = configuration.NtpZyklus;
		Timezone = configuration.NtpUtcOffset;
		SmtpHostAddress = configuration.SmtpServAdresse;
		SmtpHostPort = configuration.SmtpServPort;
		SmtpUsername = configuration.SmtpServBenutzer;
		if (configuration.SmtpServPasswort != "****")
		{
			SmtpPassword = configuration.SmtpServPasswort;
		}
		SmtpFromMailAddress = configuration.SmtpFromMail;
		SmtpToMailAddress = configuration.SmtpToMail;
		SmsRecipientNumber = configuration.SMStoNummer;
		NotifyConditions = configuration.Sendebedingungen;
		NotifyTexts = configuration.Benachrichtigungstexte;
		MaxMessageCountPerDay = configuration.MaxMeldungProTag;
		foreach (TCPtoRTU_HostnameBlock tCPtoRTU_Host in configuration.TCPtoRTU_Hosts)
		{
			RtuToTcpDomains[tCPtoRTU_Host.id].Hostname = tCPtoRTU_Host.domain;
			RtuToTcpDomains[tCPtoRTU_Host.id].Port = tCPtoRTU_Host.port;
		}
		byte b = (byte)RtuToTcpDomains.Length;
		foreach (TCPtoRTU_IPBlock tCPtoRTU_IP in configuration.TCPtoRTU_IPs)
		{
			RtuToTcpIPs[tCPtoRTU_IP.id - b].Ip = tCPtoRTU_IP.ip;
			RtuToTcpIPs[tCPtoRTU_IP.id - b].Port = tCPtoRTU_IP.port;
		}
		byte b2 = 0;
		foreach (TCPtoRTU_StationBlock item in configuration.TCPtoRTU_Stationen)
		{
			RtuToTcpStations[b2].UnitId = item.UnitId;
			RtuToTcpStations[b2].HostId = item.HostId;
			b2++;
		}
		RtuToTcpTimeout = configuration.TCPtoRTU_Timeout;
		RtuToTcpMaxRetries = configuration.TCPtoRTU_MaxRetry;
		ModbusDeviceAddress = configuration.Stationsadresse;
		ModbusTcpPort = configuration.ModbusTcpPort;
		ModbusTcpIdleTimeout = configuration.ModbusIdleTimeout;
		ModbusAesInitKeyHash = configuration.AesInitKey;
		WmzAddress = configuration.WmzAdr;
		WmzType = configuration.WmzTyp;
		WmzMode = configuration.WmzModus;
		WmzInterval = configuration.WmzIntervall;
		ControllerKeyNumber = configuration.ReglerSchluesselzahl;
		PortalDomains = configuration.PortalDomains;
		PortalPorts = configuration.PortalPorts;
		PortalKeepAliveInterval = configuration.PortalKeepAliveIntervall;
		for (int i = 1; i < 4; i++)
		{
			PortalPushIntervals[i] = configuration.PortalPushIntervalls[i - 1];
		}
		AnalogThreshold = configuration.AnalogSchwellwert;
		AnalogHysteresis = configuration.AnalogHysterese;
		DacDataInput = configuration.AnalogausgangInputValue;
	}
}
