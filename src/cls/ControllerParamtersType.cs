using System;
using System.Runtime.InteropServices;

namespace GWconfig.cls;

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ControllerParamtersType
{
	public byte Ty { get; set; }

	public ushort Kp { get; set; }

	public ushort Tn { get; set; }

	public ushort Tv { get; set; }

	public ushort Max2p { get; set; }

	public ushort Min2p { get; set; }

	public ushort Hyst2p { get; set; }

	public ushort MaxAbweichnung { get; set; }

	public ushort MinEin2p { get; set; }

	public ushort MinAus2p { get; set; }

	public ushort Offset { get; set; }

	public short VorlaufUeberwachungsTemperatur { get; set; }

	public short VorlaufUeberwachungsTemperaturMax { get; set; }

	public byte MxMinAufImpuls { get; set; }

	public byte MxMinZuImpuls { get; set; }

	public byte MxToteZone { get; set; }

	public ControllerParamtersType(byte ty, ushort kp, ushort tn, ushort tv, ushort max2p, ushort min2p, ushort hyst2p, ushort maxAbweichnung, ushort minEin2p, ushort minAus2p, ushort offset, short vorlaufUeberwachungsTemperatur, short vorlaufUeberwachungsTemperaturMax, byte mxMinAufImpuls, byte mxMinZuImpuls, byte mxToteZone)
	{
		Ty = ty;
		Kp = kp;
		Tn = tn;
		Tv = tv;
		Max2p = max2p;
		Min2p = min2p;
		Hyst2p = hyst2p;
		MaxAbweichnung = maxAbweichnung;
		MinEin2p = minEin2p;
		MinAus2p = minAus2p;
		Offset = offset;
		VorlaufUeberwachungsTemperatur = vorlaufUeberwachungsTemperatur;
		VorlaufUeberwachungsTemperaturMax = vorlaufUeberwachungsTemperaturMax;
		MxMinAufImpuls = mxMinAufImpuls;
		MxMinZuImpuls = mxMinZuImpuls;
		MxToteZone = mxToteZone;
	}
}
