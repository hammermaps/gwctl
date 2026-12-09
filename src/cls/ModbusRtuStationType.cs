using System;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ModbusRtuStationType
{
	public byte UnitId { get; set; }

	public byte HostId { get; set; }
}
