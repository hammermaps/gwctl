namespace GWconfig.cls;

public class DeviceREGCOM : Device
{
	public GatewayConfiguration Configuration;

	public override bool IsRegularLocalConfig
	{
		get
		{
			if (Type == 5013 || FirmwareVersion.ToUShort() < 106)
			{
				mIsRegularConfig = true;
			}
			else if (Configuration is geraet geraet2)
			{
				if (!geraet2.Modus232.Index.Equals(0) || !geraet2.Modus485.Index.Equals(0) || (geraet2.ModbusScan && geraet2.RS485Scan) || geraet2.TCPtoRTU_Enabled || !geraet2.ModbusTcpPort.Equals(502))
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

	public override bool HasPortalSupport => true;

	public override bool HasAESModbusTCP => true;

	public override bool HasPortalLogin => true;

	public override bool HasUDPLogin => true;

	public override bool HasIncreasedInterferenceResistance => false;

	public override bool HasPasswordStoredHash => true;

	public override bool HasTCPScanSupport => true;

	public override bool HasTcpConfigEncryptionByDefault => true;

	public override bool HasDecryptedConfigWithPadLegnthInfo => true;

	public override bool HasGeneralPurposeInNBO => true;

	public override bool HasBootloader2 => true;

	public override bool HasB66OnlySupport => HasBootloader2;

	public override bool HasPropritaryUpdateSupport => true;

	public override bool HasDebugTriggerV2FullSupport => true;

	public override bool HasUDPSessionLongTimeout => FirmwareVersion.CompareTo(new FwVersion(1, 1, 1)) >= 0;

	public override bool HasModbusTcpForwarding => FirmwareVersion.CompareTo(new FwVersion(1, 2, 0)) >= 0;

	public override bool HasExportSupport => true;

	public override bool HasImportSupport => true;

	public override bool HasFactoryConfigSendSupport => true;

	public override bool HasDHCPServer => false;

	public override bool HasExpertConfigSupport => true;

	public override bool HasBaudrateChangeRegularSupport => false;

	public override bool HasScanPortalConnectionStatusSupport => FirmwareVersion.CompareTo(new FwVersion(1, 2, 0)) >= 0;

	public DeviceREGCOM(Device d)
		: base(d)
	{
	}
}
