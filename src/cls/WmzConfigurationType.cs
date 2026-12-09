using System;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct WmzConfigurationType
{
	public byte Address { get; set; }

	public byte Type { get; set; }

	public byte ReadingMode { get; set; }

	public byte ZbdFileNumber { get; set; }

	public WmzConfigurationType(byte address, byte type, byte readingMode, byte zbdFileNumber)
	{
		Address = address;
		Type = type;
		ReadingMode = readingMode;
		ZbdFileNumber = zbdFileNumber;
	}
}
