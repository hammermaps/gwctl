namespace B66Utils;

public struct DeviceTypeIdentifier(int hw, int modell)
{
	public int HardwareVersion = hw;

	public int TypeNumber = modell;
}
