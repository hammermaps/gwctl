using System.Collections.Generic;

namespace GWconfig.cls;

public class DeviceSAMIO : Device
{
	public GatewayConfigurationSamio Configuration;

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

	public override bool HasUDPLogin => true;

	public override bool HasIncreasedInterferenceResistance => true;

	public override bool HasPasswordStoredHash => true;

	public override bool HasTCPScanSupport => true;

	public override bool HasTcpConfigEncryptionByDefault => true;

	public override bool HasDecryptedConfigWithPadLegnthInfo => true;

	public override bool HasGeneralPurposeInNBO => true;

	public override bool HasBootloader2 => true;

	public override bool HasB66OnlySupport => HasBootloader2;

	public override bool HasPropritaryUpdateSupport => true;

	public override bool HasDebugTriggerV2FullSupport => true;

	public override bool HasUDPSessionLongTimeout => FirmwareVersion.CompareTo(new FwVersion(1, 1, 0)) >= 0;

	public override bool HasMBus => HardwareVersion.Equals(64);

	public override bool HasExportSupport => true;

	public override bool HasImportSupport => true;

	public override bool HasFactoryConfigSendSupport => true;

	public override bool HasControllerSupport => true;

	public override bool HasUART485Config => true;

	public override bool HasMinibusSupport => new List<ushort>(new ushort[2] { 65, 66 }).Contains(HardwareVersion);

	public override bool HasExpertConfigSupport => true;

	public override bool HasConfigStorageType2 => true;

	public DeviceSAMIO(Device d)
		: base(d)
	{
	}
}
