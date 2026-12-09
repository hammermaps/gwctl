namespace GWconfig.cls;

public class DeviceGGW : Device
{
	public GatewayConfiguration Configuration;

	public override bool IsRegularConfig
	{
		get
		{
			if (Type == 5013 || FirmwareVersion.ToUShort() < 106)
			{
				mIsRegularConfig = true;
			}
			return mIsRegularConfig;
		}
		set
		{
			mIsRegularConfig = value;
		}
	}

	public override bool IsRegularLocalConfig
	{
		get
		{
			if (Type == 5013 || FirmwareVersion.ToUShort() < 106)
			{
				mIsRegularConfig = true;
			}
			else if (Configuration is geraet { Bautrate: var bautrate } geraet2)
			{
				if (!bautrate.Equals(geraet2.Bautrate485) || !geraet2.Modus232.Index.Equals(0) || !geraet2.Modus485.Index.Equals(0) || geraet2.Bautrate > 19200 || (geraet2.ModbusScan && geraet2.RS485Scan) || geraet2.TCPtoRTU_Enabled || !geraet2.ModbusTcpPort.Equals(502))
				{
					mIsRegularConfig = false;
				}
				else
				{
					mIsRegularConfig = true;
				}
			}
			return mIsRegularConfig;
		}
	}

	public bool IsRegComTCP
	{
		get
		{
			if (Type == 5015)
			{
				return HardwareVersion == 135;
			}
			return false;
		}
	}

	public override bool IsAesModbusOnly
	{
		get
		{
			if (Configuration is geraet geraet2)
			{
				mIsAesModbusOnly = geraet2.isAesModbusExklusiv;
			}
			return mIsAesModbusOnly;
		}
		set
		{
			mIsAesModbusOnly = value;
			if (Configuration is geraet geraet2)
			{
				geraet2.isAesModbusExklusiv = value;
			}
		}
	}

	public override bool IsAesDefaultPassword
	{
		get
		{
			if (Configuration is geraet geraet2 && geraet2.AesPassword != "")
			{
				mIsAesDefaultPassword = geraet2.AesPassword.Equals("Kundendienst");
			}
			return mIsAesDefaultPassword;
		}
		set
		{
			mIsAesDefaultPassword = value;
		}
	}

	public override bool HasPortalSupport
	{
		get
		{
			if (FirmwareVersion.CompareTo(new FwVersion(1, 31, 0)) < 0 || ((Type != 5014 || HardwareVersion < 4) && (Type != 5015 || HardwareVersion < 133)))
			{
				if (Type == 5015)
				{
					return FirmwareVersion.CompareTo(new FwVersion(1, 30, 0)) == 0;
				}
				return false;
			}
			return true;
		}
	}

	public override bool HasMobileModem => Type != 5015;

	public override bool HasMessageNotifyService
	{
		get
		{
			if (Type != 5014 || FirmwareVersion.CompareTo(new FwVersion(1, 5, 0)) < 0)
			{
				if (Type == 5015 && HardwareVersion >= 133)
				{
					return !IsRegComTCP;
				}
				return false;
			}
			return true;
		}
	}

	public override bool HasAESModbusTCP => FirmwareVersion.CompareTo(new FwVersion(1, 24, 0)) >= 0;

	public override bool HasPortalLogin => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasUDPLogin => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasIncreasedInterferenceResistance => FirmwareVersion.CompareTo(new FwVersion(2, 0, 6)) >= 0;

	public override bool HasPasswordStoredHash => FirmwareVersion.CompareTo(new FwVersion(1, 29, 0)) >= 0;

	public override bool HasTCPScanSupport
	{
		get
		{
			if (Type != 5013)
			{
				return FirmwareVersion.CompareTo(new FwVersion(1, 12, 0)) >= 0;
			}
			return false;
		}
	}

	public override bool HasTcpConfigEncryptionByDefault => FirmwareVersion.CompareTo(new FwVersion(1, 30, 0)) >= 0;

	public override bool HasDecryptedConfigWithPadLegnthInfo => FirmwareVersion.CompareTo(new FwVersion(1, 29, 0)) >= 0;

	public override bool HasGeneralPurposeInNBO => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasBootloader2 => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasB66OnlySupport => HasBootloader2;

	public override bool HasPropritaryUpdateSupport => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasDebugTriggerV2FullSupport => FirmwareVersion.CompareTo(new FwVersion(1, 90, 0)) >= 0;

	public override bool HasUDPSessionLongTimeout => FirmwareVersion.CompareTo(new FwVersion(2, 3, 2)) >= 0;

	public override bool HasMBus
	{
		get
		{
			if (Type != 5014)
			{
				if (Type == 5015 && HardwareVersion >= 133)
				{
					return !IsRegComTCP;
				}
				return false;
			}
			return true;
		}
	}

	public override bool HasModbusMasterSupport
	{
		get
		{
			if (HasMBus)
			{
				return FirmwareVersion.CompareTo(new FwVersion(1, 21, 0)) >= 0;
			}
			return false;
		}
	}

	public override bool HasADC
	{
		get
		{
			if (Type != 5014)
			{
				if (Type == 5015 && HardwareVersion >= 133)
				{
					return !IsRegComTCP;
				}
				return false;
			}
			return true;
		}
	}

	public override bool HasRTUtoTCPSupport
	{
		get
		{
			if (FirmwareVersion.CompareTo(new FwVersion(1, 23, 0)) >= 0)
			{
				return !IsRegComTCP;
			}
			return false;
		}
	}

	public override bool HasModbusTcpForwarding
	{
		get
		{
			if (HasRTUtoTCPSupport || FirmwareVersion.CompareTo(new FwVersion(2, 4, 0)) >= 0)
			{
				return !IsRegComTCP;
			}
			return false;
		}
	}

	public override bool HasModbusUartAsSlave
	{
		get
		{
			if (HasRTUtoTCPSupport || FirmwareVersion.CompareTo(new FwVersion(2, 4, 0)) >= 0)
			{
				return !IsRegComTCP;
			}
			return false;
		}
	}

	public override bool HasExportSupport
	{
		get
		{
			if (Type == 5014 || Type == 5015)
			{
				return FirmwareVersion.CompareTo(new FwVersion(1, 23, 0)) >= 0;
			}
			return false;
		}
	}

	public override bool HasImportSupport
	{
		get
		{
			if (Type == 5014 || Type == 5015)
			{
				if (FirmwareVersion.CompareTo(new FwVersion(1, 12, 0)) < 0 || ProprietaryConnection.UseTCP)
				{
					return FirmwareVersion.CompareTo(new FwVersion(1, 23, 0)) >= 0;
				}
				return true;
			}
			return false;
		}
	}

	public override bool HasFactoryConfigSendSupport => FirmwareVersion.CompareTo(new FwVersion(1, 5, 0)) >= 0;

	public override bool HasStrengthMeasurementSupport
	{
		get
		{
			if (Type == 5014 && FirmwareVersion.CompareTo(new FwVersion(1, 24, 0)) >= 0)
			{
				return !ProprietaryConnection.UseTCP;
			}
			return false;
		}
	}

	public override bool HasUART232Config => true;

	public override bool HasUART485Config => true;

	public override bool HasUARTModeConfig
	{
		get
		{
			if (Type != 5013)
			{
				return FirmwareVersion.CompareTo(new FwVersion(1, 4, 0)) >= 0;
			}
			return false;
		}
	}

	public override bool HasExpertConfigSupport => FirmwareVersion.CompareTo(new FwVersion(1, 5, 0)) >= 0;

	public override bool HasScanPortalConnectionStatusSupport
	{
		get
		{
			if (Type != 5013)
			{
				return FirmwareVersion.CompareTo(new FwVersion(2, 3, 91)) >= 0;
			}
			return false;
		}
	}

	public override bool HasDebugMilliseconds => FirmwareVersion.CompareTo(new FwVersion(1, 28, 0)) >= 0;

	public override bool HasDebugMilliseconds10 => Type == 5013;

	public DeviceGGW(Device d)
		: base(d)
	{
	}
}
