using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace B66Utils;

public class FirmwareFile
{
	public const int TypeFirmware = 1;

	public byte[] FullFile { get; set; }

	public string Description { get; set; }

	public string Version { get; set; }

	public string Date { get; set; }

	public byte SignedVersion { get; set; }

	public byte CryptVersion { get; set; }

	public byte[] Firmware { get; set; }

	public List<DeviceTypeIdentifier> SupportedDevices { get; set; }

	public FirmwareFile()
	{
		FullFile = new byte[0];
		Description = "";
		Version = "";
		Date = "";
		Firmware = new byte[0];
		SupportedDevices = new List<DeviceTypeIdentifier>();
	}

	public bool HasDeviceSupport(DeviceTypeIdentifier device)
	{
		foreach (DeviceTypeIdentifier supportedDevice in SupportedDevices)
		{
			if (device.TypeNumber == supportedDevice.TypeNumber && device.HardwareVersion == supportedDevice.HardwareVersion)
			{
				return true;
			}
		}
		return false;
	}

	private int fwVersionStr2Int()
	{
		int num = -1;
		Regex regex = new Regex("[^\\d]");
		try
		{
			string text = regex.Replace(Version.ToString(), string.Empty);
			if (text.Length > 3)
			{
				text = text.Remove(3);
			}
			return int.Parse(text);
		}
		catch (Exception)
		{
			return -1;
		}
	}

	public bool IsDowngradeWithPossiblePasswordLost(int modellnr, int currentVersion)
	{
		int num = fwVersionStr2Int();
		if ((modellnr == 5014 || modellnr == 5015) && num > 0 && num < 130 && currentVersion > 129)
		{
			return true;
		}
		return false;
	}

	public bool IsIllegalDowngrade(int modellnr, int currentVersion)
	{
		int num = fwVersionStr2Int();
		if ((modellnr == 5014 || modellnr == 5015) && num > 0 && num < 200 && currentVersion >= 190)
		{
			return true;
		}
		return false;
	}

	public bool IsDowngradeWithConfigurationLoss(int modellnr, bool currentHasConfigStorageType2)
	{
		int num = fwVersionStr2Int();
		switch (modellnr)
		{
		case 5014:
		case 5015:
			if (currentHasConfigStorageType2 && num < 243)
			{
				return true;
			}
			break;
		case 5018:
			if (currentHasConfigStorageType2 && num < 121)
			{
				return true;
			}
			break;
		}
		return false;
	}
}
