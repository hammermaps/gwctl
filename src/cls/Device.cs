using System.Collections;
using System.Net;
using GWconfig.comm;

namespace GWconfig.cls;

public class Device
{
	public DeviceConnection ProprietaryConnection;

	public geraet ConfigurationOld;

	protected bool mIsRegularConfig = true;

	protected bool mIsAesDefaultPassword = true;

	protected bool mIsAesModbusOnly = true;

	protected bool mHasConfigStorageType2;

	public PhysicalAddressExt MACAddress;

	public BitArray DebugFlags { get; set; }

	public byte CurrentConnectionCount { get; set; }

	public bool IsPortalConnected { get; set; }

	public FwVersion FirmwareVersion { get; set; }

	public ushort HardwareVersion { get; set; }

	public ushort Type { get; set; }

	public virtual bool IsRegularConfig
	{
		get
		{
			return mIsRegularConfig;
		}
		set
		{
			mIsRegularConfig = value;
		}
	}

	public virtual bool IsRegularLocalConfig => mIsRegularConfig;

	public virtual bool IsAesDefaultPassword
	{
		get
		{
			return mIsAesDefaultPassword;
		}
		set
		{
			mIsAesDefaultPassword = value;
		}
	}

	public virtual bool IsAesModbusOnly
	{
		get
		{
			return mIsAesModbusOnly;
		}
		set
		{
			mIsAesModbusOnly = value;
		}
	}

	public virtual bool HasMobileModem => false;

	public virtual bool HasMessageNotifyService => false;

	public virtual bool HasAESModbusTCP => false;

	public virtual bool HasPortalSupport => false;

	public virtual bool HasPortalLogin => false;

	public virtual bool HasUDPLogin => false;

	public virtual bool HasIncreasedInterferenceResistance => false;

	public virtual bool HasPasswordStoredHash => false;

	public virtual bool HasTCPScanSupport => false;

	public virtual bool HasTcpConfigEncryptionByDefault => false;

	public virtual bool HasDecryptedConfigWithPadLegnthInfo => false;

	public virtual bool HasGeneralPurposeInNBO => false;

	public virtual bool HasBootloader2 => false;

	public virtual bool HasB66OnlySupport => false;

	public virtual bool HasPropritaryUpdateSupport => false;

	public virtual bool HasDebugTriggerV2FullSupport => false;

	public virtual bool HasUDPSessionLongTimeout => false;

	public virtual bool HasMBus => false;

	public virtual bool HasModbusMasterSupport => false;

	public virtual bool HasADC => false;

	public virtual bool HasRTUtoTCPSupport => false;

	public virtual bool HasModbusTcpForwarding => false;

	public virtual bool HasModbusUartAsSlave => false;

	public virtual bool HasExportSupport => false;

	public virtual bool HasImportSupport => false;

	public virtual bool HasFactoryConfigSendSupport => false;

	public virtual bool HasStrengthMeasurementSupport => false;

	public virtual bool HasControllerSupport => false;

	public virtual bool HasUART
	{
		get
		{
			if (!HasUART232Config)
			{
				return HasUART485Config;
			}
			return true;
		}
	}

	public virtual bool HasUART232Config => false;

	public virtual bool HasUART485Config => false;

	public virtual bool HasModbusUart => true;

	public virtual bool HasSspUart => false;

	public virtual bool HasUARTModeConfig => true;

	public virtual bool HasDHCPServer => true;

	public virtual bool HasMinibusSupport => false;

	public virtual bool HasExpertConfigSupport => false;

	public virtual bool HasExpertOnlyConfig => false;

	public virtual bool HasBaudrateChangeRegularSupport => true;

	public virtual bool HasScanPortalConnectionStatusSupport => false;

	public virtual bool HasDebugMilliseconds => true;

	public virtual bool HasDebugMilliseconds10 => false;

	public virtual bool HasConfigStorageType2
	{
		get
		{
			return mHasConfigStorageType2;
		}
		set
		{
			mHasConfigStorageType2 = value;
		}
	}

	public Device(bool isLokal = false)
	{
		ProprietaryConnection = new DeviceConnection(this, isLokal);
		ConfigurationOld = new geraet();
		ConfigurationOld.isLokal = isLokal;
		DebugFlags = new BitArray(16, defaultValue: false);
	}

	public Device(geraet g)
	{
		ConfigurationOld = g;
		ProprietaryConnection = new DeviceConnection(this);
		DebugFlags = new BitArray(16, defaultValue: false);
	}

	public Device(PhysicalAddressExt mac, IPAddress ip, string sName, ushort nSeriennummer, ushort nModellnummer, ushort nFirmware)
		: this(new geraet(mac, ip, sName, nSeriennummer, nModellnummer, nFirmware))
	{
		Type = nModellnummer;
		FirmwareVersion = new FwVersion(nFirmware);
	}

	public Device(PhysicalAddressExt mac, ushort nSeriennummer, ushort nModellnummer, ushort nFirmware)
		: this(new geraet(mac, nSeriennummer, nModellnummer, nFirmware))
	{
		MACAddress = mac;
		Type = nModellnummer;
		FirmwareVersion = new FwVersion(nFirmware);
	}

	public Device(Device other)
	{
		ConfigurationOld = other.ConfigurationOld;
		Refresh(other);
	}

	public void Refresh(Device other)
	{
		ConfigurationOld.Refresh(other.ConfigurationOld);
		ProprietaryConnection = new DeviceConnection(other.ProprietaryConnection, this);
		DebugFlags = other.DebugFlags;
		CurrentConnectionCount = other.CurrentConnectionCount;
		IsRegularConfig = other.IsRegularConfig;
		IsAesDefaultPassword = other.IsAesDefaultPassword;
		IsAesModbusOnly = other.IsAesModbusOnly;
		IsPortalConnected = other.IsPortalConnected;
		HasConfigStorageType2 = other.HasConfigStorageType2;
		FirmwareVersion = other.FirmwareVersion;
		HardwareVersion = other.HardwareVersion;
		Type = other.Type;
		MACAddress = other.MACAddress;
	}
}
