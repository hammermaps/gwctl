using System.Collections.Generic;

namespace B66Utils;

public class ContainerFile
{
	public const int TypeB56 = 0;

	public const int TypeB66v1 = 1;

	public List<FirmwareFile> FirmwareList { get; set; }

	public FirmwareFile ValidFirmware { get; private set; }

	public void ValidationReset()
	{
		ValidFirmware = null;
	}

	public bool HasDeviceSupport(DeviceTypeIdentifier device)
	{
		foreach (FirmwareFile firmware in FirmwareList)
		{
			if (firmware.HasDeviceSupport(device))
			{
				ValidFirmware = firmware;
				return true;
			}
		}
		return false;
	}

	public bool IsDowngradeWithPossiblePasswordLost(int modellnr, int currentVersion)
	{
		if (ValidFirmware == null)
		{
			throw new SpecificFileNotPresentException();
		}
		if (ValidFirmware.IsDowngradeWithPossiblePasswordLost(modellnr, currentVersion))
		{
			return true;
		}
		return false;
	}

	public bool IsIllegalDowngrade(int modellnr, int currentVersion)
	{
		if (ValidFirmware == null)
		{
			throw new SpecificFileNotPresentException();
		}
		if (ValidFirmware.IsIllegalDowngrade(modellnr, currentVersion))
		{
			return true;
		}
		return false;
	}

	public bool IsDowngradeWithConfigurationLoss(int modellnr, bool currentHasConfigStorageType2)
	{
		if (ValidFirmware == null)
		{
			throw new SpecificFileNotPresentException();
		}
		if (ValidFirmware.IsDowngradeWithConfigurationLoss(modellnr, currentHasConfigStorageType2))
		{
			return true;
		}
		return false;
	}
}
