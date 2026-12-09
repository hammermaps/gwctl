namespace GWconfig.cls;

internal class DeviceDFUE : Device
{
	public GatewayConfigurationDfue Configuration;

	public override bool HasMobileModem => true;

	public override bool IsAesModbusOnly
	{
		get
		{
			if (Configuration != null)
			{
				mIsAesModbusOnly = Configuration.IsModbusForceAesEncryption;
			}
			return mIsAesModbusOnly;
		}
		set
		{
			mIsAesModbusOnly = value;
			if (Configuration != null)
			{
				Configuration.IsModbusForceAesEncryption = value;
			}
		}
	}

	public override bool HasAESModbusTCP => true;

	public override bool HasPortalSupport => true;

	public override bool HasPortalLogin => true;

	public override bool HasUDPLogin => true;

	public override bool HasPasswordStoredHash => true;

	public override bool HasTCPScanSupport => true;

	public override bool HasTcpConfigEncryptionByDefault => true;

	public override bool HasDecryptedConfigWithPadLegnthInfo => true;

	public override bool HasGeneralPurposeInNBO => true;

	public override bool HasBootloader2 => true;

	public override bool HasB66OnlySupport => HasBootloader2;

	public override bool HasPropritaryUpdateSupport => true;

	public override bool HasDebugTriggerV2FullSupport => true;

	public override bool HasUDPSessionLongTimeout => true;

	public override bool HasExportSupport => true;

	public override bool HasImportSupport => true;

	public override bool HasFactoryConfigSendSupport => true;

	public override bool HasStrengthMeasurementSupport => true;

	public override bool HasUART232Config => true;

	public override bool HasModbusUart => false;

	public override bool HasSspUart => true;

	public override bool HasExpertConfigSupport => true;

	public override bool HasBaudrateChangeRegularSupport => false;

	public override bool HasScanPortalConnectionStatusSupport => FirmwareVersion.CompareTo(new FwVersion(0, 1, 2)) >= 0;

	public override bool HasConfigStorageType2 => true;

	public DeviceDFUE(Device d)
		: base(d)
	{
	}
}
