using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using GWconfig.cls;
using GWconfig.comm.proto;
using GWconfig.xml;

namespace GWconfig.comm;

[Guid("8EB84386-433F-492D-92AD-17329B13C5AA")]
internal static class comm_proto
{
	public const ushort MBTCP_HEADER_SIZE = 6;

	public static byte[] createScan(byte protokollTyp)
	{
		return createScan(new List<PhysicalAddressExt>(), protokollTyp);
	}

	public static byte[] createScan()
	{
		return createScan(new List<PhysicalAddressExt>(), 1);
	}

	public static byte[] createScan(List<PhysicalAddressExt> l)
	{
		return createScan(l, 1);
	}

	public static byte[] createScan(List<PhysicalAddressExt> l, byte pt)
	{
		try
		{
			byte[] array = ((pt != 2) ? new byte[9] { 75, 84, 87, 77, 49, 84, 0, 0, 85 } : new byte[9] { 75, 84, 87, 77, 50, 84, 0, 0, 85 });
			if (l.Count > 0)
			{
				byte[] array2 = new byte[15 + l.Count * 6];
				array.CopyTo(array2, 0);
				array2[7] = (byte)(l.Count + 1);
				for (int i = 0; i < l.Count; i++)
				{
					l[i].GetAddressBytes().CopyTo(array2, i * 6 + 8);
				}
				array2[array2.Length - 7] = 0;
				array2[array2.Length - 6] = 0;
				array2[array2.Length - 5] = 0;
				array2[array2.Length - 4] = 0;
				array2[array2.Length - 3] = 0;
				array2[array2.Length - 2] = 0;
				array2[array2.Length - 1] = 85;
				return array2;
			}
			return array;
		}
		catch (Exception)
		{
			throw;
		}
	}

	public static byte[] createConfigRequest(ref geraet g, bool mitPasswort, bool verschluesselt)
	{
		return new ProtoConfigRequest(new Device(g), factoryData: false, verschluesselt, mitPasswort).GetBytes();
	}

	public static byte[] createConfigRequest(ref geraet g)
	{
		return createConfigRequest(ref g, mitPasswort: false, verschluesselt: false);
	}

	public static byte[] EncryptConfigData(byte[] t, geraet g)
	{
		_ = new byte[32];
		List<byte> list = t.Skip(12).Take(t.Length - 13).ToList();
		byte b = (byte)(16 - list.Count % 16);
		if (b > 0)
		{
			list.AddRange(new byte[b]);
		}
		byte[] second = CryptoHelper.AES256Encrypt(list.ToArray(), CryptoHelper.SHA256GetHash(g.CurPasswort));
		t = Enumerable.Concat(second: (g.Firmware <= 128 && !g.Modell.Equals(5018)) ? new byte[1] { 85 } : new byte[2] { b, 85 }, first: t.Take(12).Concat(second)).ToArray();
		t[4] = (byte)(t[4] + 1);
		return t;
	}

	public static byte[] DecryptConfigData(byte[] t, geraet g)
	{
		byte[] array = new byte[32];
		byte b = 0;
		array = CryptoHelper.SHA256GetHash(g.CurPasswort);
		List<byte> list = ((t[4] != 52) ? t.Skip(12).Take(t.Length - 13).ToList() : t.Skip(12).Take(t.Length - 14).ToList());
		byte[] array2 = CryptoHelper.AES256Decrypt(list.ToArray(), array);
		for (int i = 0; i < 12; i++)
		{
			if (array2[i + 4] != 0)
			{
				throw new AccessViolationException("Entschlüsselte Daten enthalten die erwarteten Daten");
			}
		}
		if (t[4] == 52)
		{
			b = t[t.Length - 2];
		}
		else
		{
			(new byte[1])[0] = 85;
		}
		t[4] = (byte)(t[4] - 1);
		return t.Take(12).Concat(array2.Take(array2.Length - b)).Concat(new byte[1] { 85 })
			.ToArray();
	}

	public static bool parseConfigReply(byte[] t, Device d, bool ignoreMacAdr = false)
	{
		geraet configurationOld = d.ConfigurationOld;
		uint num = 0u;
		uint num2 = 0u;
		uint num3 = 0u;
		uint num4 = 0u;
		uint num5 = 0u;
		uint num6 = 0u;
		uint num7 = 0u;
		uint num8 = 0u;
		uint num9 = 0u;
		uint num10 = 0u;
		uint num11 = 0u;
		uint num12 = 0u;
		uint num13 = 0u;
		uint num14 = 0u;
		uint num15 = 0u;
		uint num16 = 0u;
		uint num17 = 0u;
		uint num18 = 0u;
		uint count = 0u;
		uint num19 = 0u;
		uint num20 = 0u;
		uint num21 = 0u;
		uint num22 = 0u;
		uint num23 = 0u;
		uint num24 = 0u;
		uint num25 = 0u;
		uint num26 = 0u;
		uint num27 = 0u;
		uint num28 = 0u;
		uint num29 = 0u;
		uint num30 = 0u;
		uint num31 = 0u;
		uint num32 = 0u;
		uint num33 = 0u;
		uint num34 = 0u;
		uint num35 = 0u;
		uint num36 = 0u;
		uint num37 = 0u;
		ushort num38 = 0;
		ushort num39 = 0;
		try
		{
			if (!t[t.Length - 1].Equals(85))
			{
				throw new ProtocolInvalidMessageLengthException("Empfangenes Paket war unvollständig");
			}
			if (!t[5].Equals(75))
			{
				throw new ProtocolInvalidMessageTypeException("Empfangenes Paket kein Konfigurationspaket");
			}
			byte[] array = new byte[6];
			Array.Copy(t, 6, array, 0, 6);
			if (!d.MACAddress.Equals(array) && !ignoreMacAdr)
			{
				throw new ProtocolInvalidMessageMACAddressException("Nicht das erwartete Paket anhand der MAC-Adresse erkannt");
			}
			num = t[37];
			num2 = 56 + num + num20;
			num3 = (uint)(t[num2] + 1);
			num4 = (uint)(t[num2 + num3] + 1);
			num5 = (uint)(t[num2 + num3 + num4] + 1);
			num38 = (ushort)IPAddress.NetworkToHostOrder((short)BitConverter.ToUInt16(t, (int)(num2 + num3 + num4 + num5)));
			num39 = (ushort)IPAddress.NetworkToHostOrder((short)BitConverter.ToUInt16(t, (int)(num2 + num3 + num4 + num5 + num38)));
			num6 = t[num2 + num3 + num4 + num5 + num38 + num39];
			num7 = t[num2 + num3 + num4 + num5 + num38 + num39 + num6];
			num8 = t[num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7];
			if (num3 > 1)
			{
				num12 = t[10 + num2];
				num13 = t[11 + num2 + num12];
				num14 = t[12 + num2 + num12 + num13];
				num15 = t[13 + num2 + num12 + num13 + num14];
				num16 = t[14 + num2 + num12 + num13 + num14 + num15];
				num17 = t[15 + num2 + num12 + num13 + num14 + num15 + num16 * 4];
				num18 = t[16 + num2 + num12 + num13 + num14 + num15 + num16 * 4 + num17];
				count = t[17 + num2 + num12 + num13 + num14 + num15 + num16 * 4 + num17 + num18];
			}
			if (num4 > 1)
			{
				num19 = t[1 + num2 + num3];
				num21 = t[2 + num2 + num3 + num19];
			}
			if (num5 > 1)
			{
				num22 = t[3 + num2 + num3 + num4];
				num23 = t[4 + num2 + num3 + num4 + num22];
				num24 = t[5 + num2 + num3 + num4 + num22 + num23];
			}
			if (num38 > 2)
			{
				num25 = t[3 + num2 + num3 + num4 + num5];
				num26 = t[6 + num2 + num3 + num4 + num5 + num25];
				num27 = t[7 + num2 + num3 + num4 + num5 + num25 + num26];
				num28 = t[8 + num2 + num3 + num4 + num5 + num25 + num26 + num27];
				num29 = t[9 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28];
				num30 = t[42 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29];
				num31 = t[43 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30];
				num32 = t[44 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31];
				num33 = t[45 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32];
			}
			if (num39 > 2)
			{
				uint num40 = 2 + num2 + num3 + num4 + num5 + num38;
				num34 = t[num40];
				num40 += num34 * 67 + 1;
				num35 = t[num40];
				num40 += num35 * 7 + 1;
				num36 = t[num40];
			}
			if (num6 > 1)
			{
				uint num40 = 1 + num2 + num3 + num4 + num5 + num38 + num39;
				num37 = t[num40];
			}
			if (num8 != 0)
			{
				uint num40 = 1 + num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7;
				num9 = t[num40];
				if (num8 > 1)
				{
					num40 = 1 + num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7 + num9;
					num10 = t[num40];
				}
				if (num8 > 2)
				{
					num40 = 1 + num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7 + num9 + num10;
					num11 = t[num40];
				}
			}
			byte[] address = new byte[4]
			{
				t[12],
				t[13],
				t[14],
				t[15]
			};
			configurationOld.IPAdresseStat = new IPAddress(address);
			if ((t[33] & 1) != 0)
			{
				configurationOld.AE_10Volt = true;
			}
			else
			{
				configurationOld.AE_10Volt = false;
			}
			if ((t[33] & 2) != 0)
			{
				configurationOld.TCPtoRTU_Enabled = true;
			}
			else
			{
				configurationOld.TCPtoRTU_Enabled = false;
			}
			if (configurationOld.Firmware > 130 || configurationOld.Modell.Equals(5015) || configurationOld.Firmware == 129 || d.GetType() == typeof(DeviceREGCOM))
			{
				configurationOld.isPortalEnabled = (t[33] & 4) != 0;
			}
			d.IsRegularConfig = (t[32] & 0x40) == 0;
			configurationOld.Name = Encoding.ASCII.GetString(t, 38, (int)num);
			byte[] address2 = new byte[4]
			{
				t[38 + num],
				t[39 + num],
				t[40 + num],
				t[41 + num]
			};
			try
			{
				configurationOld.Subnetmaske = new IPAddress(address2);
			}
			catch (Exception)
			{
				configurationOld.Subnetmaske = new IPAddress(new byte[4] { 255, 255, 255, 0 });
			}
			byte[] address3 = new byte[4]
			{
				t[44 + num],
				t[45 + num],
				t[46 + num],
				t[47 + num]
			};
			configurationOld.Gateway = new IPAddress(address3);
			byte[] value = new byte[2]
			{
				t[55 + num + num20],
				t[54 + num + num20]
			};
			configurationOld.Timeout = BitConverter.ToUInt16(value, 0);
			byte[] value2 = new byte[4]
			{
				t[51 + num + num20],
				t[50 + num + num20],
				0,
				0
			};
			configurationOld.Bautrate = BitConverter.ToUInt32(value2, 0);
			if ((configurationOld.Modell.Equals(5014) || configurationOld.Modell.Equals(5015) || configurationOld.Modell.Equals(5018)) && num3 > 1)
			{
				byte[] value3 = new byte[4]
				{
					t[2 + num2],
					t[1 + num2],
					0,
					0
				};
				configurationOld.Bautrate485 = BitConverter.ToUInt32(value3, 0);
				configurationOld.Bautrate485 *= 100u;
				configurationOld.Bautrate *= 100u;
			}
			if ((t[43 + num] & 1) != 0)
			{
				configurationOld.StaticIP = false;
			}
			else
			{
				configurationOld.StaticIP = true;
			}
			if ((t[43 + num] & 8) != 0)
			{
				configurationOld.asDHCPServer = true;
			}
			else
			{
				configurationOld.asDHCPServer = false;
			}
			if ((t[43 + num] & 0x10) != 0)
			{
				configurationOld.GprsEnabled = false;
			}
			else
			{
				configurationOld.GprsEnabled = true;
			}
			if ((t[43 + num] & 0x20) != 0)
			{
				configurationOld.NtpAutoSommerzeit = true;
			}
			else
			{
				configurationOld.NtpAutoSommerzeit = false;
			}
			if ((t[43 + num] & 0x40) != 0)
			{
				configurationOld.HttpAktiv = true;
			}
			else
			{
				configurationOld.HttpAktiv = false;
			}
			if ((t[43 + num] & 0x80) != 0)
			{
				configurationOld.FtpAktiv = true;
			}
			else
			{
				configurationOld.FtpAktiv = false;
			}
			if ((t[42 + num] & 1) != 0)
			{
				configurationOld.SmtpSamsonDefault = true;
			}
			else
			{
				configurationOld.SmtpSamsonDefault = false;
			}
			if ((t[42 + num] & 2) != 0)
			{
				configurationOld.RoamingEnabled = true;
			}
			else
			{
				configurationOld.RoamingEnabled = false;
			}
			if ((t[42 + num] & 4) != 0)
			{
				configurationOld.isTcpAktivated = true;
			}
			else
			{
				configurationOld.isTcpAktivated = false;
			}
			if ((t[42 + num] & 8) != 0)
			{
				configurationOld.GPRSNoForceConnect = true;
			}
			else
			{
				configurationOld.GPRSNoForceConnect = false;
			}
			if ((t[42 + num] & 0x10) != 0)
			{
				configurationOld.IsAPN2Activ = true;
			}
			else
			{
				configurationOld.IsAPN2Activ = false;
			}
			if ((t[53 + num] & 1) != 0)
			{
				configurationOld.Frames = true;
			}
			else
			{
				configurationOld.Frames = false;
			}
			if ((t[53 + num] & 2) != 0)
			{
				configurationOld.IsIncreasedInterferenceResistance = true;
			}
			else
			{
				configurationOld.IsIncreasedInterferenceResistance = false;
			}
			if ((t[53 + num] & 8) != 0)
			{
				configurationOld.TTLAktiv = true;
			}
			else
			{
				configurationOld.TTLAktiv = false;
			}
			if ((t[53 + num] & 0x10) != 0)
			{
				configurationOld.AnalogWirkrichtung = true;
			}
			else
			{
				configurationOld.AnalogWirkrichtung = false;
			}
			if ((t[53 + num] & 0x20) != 0)
			{
				configurationOld.MbZeitBroadcast = true;
			}
			else
			{
				configurationOld.MbZeitBroadcast = false;
			}
			if ((t[53 + num] & 0x40) != 0)
			{
				configurationOld.ModbusScan = true;
			}
			else
			{
				configurationOld.ModbusScan = false;
			}
			if ((t[53 + num] & 0x80) != 0)
			{
				configurationOld.RS485Scan = true;
			}
			else
			{
				configurationOld.RS485Scan = false;
			}
			d.IsAesModbusOnly = (t[52 + num] & 1) != 0;
			if ((configurationOld.Modell.Equals(5015) && configurationOld.Firmware > 130) || configurationOld.Modell.Equals(5015) || configurationOld.Firmware == 129 || d.GetType() == typeof(DeviceREGCOM))
			{
				configurationOld.isModbusTurboDisabled = (t[52 + num] & 2) != 0;
			}
			if (d.HasIncreasedInterferenceResistance)
			{
				configurationOld.IsIncreasedInterferenceResistance = (t[52 + num] & 4) != 0;
			}
			if (num3 > 1)
			{
				configurationOld.Stationsadresse = t[3 + num2];
				byte[] value4 = new byte[2]
				{
					t[5 + num2],
					t[4 + num2]
				};
				configurationOld.AnalogSchwellwertRaw = BitConverter.ToInt16(value4, 0);
				byte[] value5 = new byte[2]
				{
					t[7 + num2],
					t[6 + num2]
				};
				configurationOld.AnalogHystereseRaw = BitConverter.ToInt16(value5, 0);
				configurationOld.GprsSimPin = Encoding.ASCII.GetString(t, (int)(11 + num2), (int)num12);
				configurationOld.GprsApn = Encoding.ASCII.GetString(t, (int)(12 + num2 + num12), (int)num13);
				configurationOld.GprsBenutzername = Encoding.ASCII.GetString(t, (int)(13 + num2 + num12 + num13), (int)num14);
				if (num15 != 0)
				{
					configurationOld.GprsPasswort = Encoding.ASCII.GetString(t, (int)(14 + num2 + num12 + num13 + num14), (int)num15);
				}
				else
				{
					configurationOld.GprsPasswort = null;
				}
				byte[] address4 = new byte[4]
				{
					t[15 + num2 + num12 + num13 + num14 + num15],
					t[16 + num2 + num12 + num13 + num14 + num15],
					t[17 + num2 + num12 + num13 + num14 + num15],
					t[18 + num2 + num12 + num13 + num14 + num15]
				};
				configurationOld.GprsDns = new IPAddress(address4);
				byte[] address5 = new byte[4]
				{
					t[19 + num2 + num12 + num13 + num14 + num15],
					t[20 + num2 + num12 + num13 + num14 + num15],
					t[21 + num2 + num12 + num13 + num14 + num15],
					t[22 + num2 + num12 + num13 + num14 + num15]
				};
				configurationOld.GprsDns2 = new IPAddress(address5);
				configurationOld.DynDNSBenutzername = Encoding.ASCII.GetString(t, (int)(16 + num2 + num12 + num13 + num14 + num15 + num16 * 4), (int)num17);
				if (num18 != 0)
				{
					configurationOld.DynDNSPasswort = Encoding.ASCII.GetString(t, (int)(17 + num2 + num12 + num13 + num14 + num15 + num16 * 4 + num17), (int)num18);
				}
				else
				{
					configurationOld.DynDNSPasswort = null;
				}
				configurationOld.DynDNSDomain = Encoding.ASCII.GetString(t, (int)(18 + num2 + num12 + num13 + num14 + num15 + num16 * 4 + num17 + num18), (int)count);
			}
			if (num4 > 1)
			{
				configurationOld.DynDNSServer = Encoding.ASCII.GetString(t, (int)(2 + num2 + num3), (int)num19);
				if (configurationOld.Firmware > 102 || d.GetType() == typeof(DeviceREGCOM))
				{
					configurationOld.NtpServer = Encoding.ASCII.GetString(t, (int)(3 + num2 + num3 + num19), (int)num21);
					short num41 = BitConverter.ToInt16(new byte[2]
					{
						t[4 + num2 + num3 + num19 + num21],
						t[3 + num2 + num3 + num19 + num21]
					}, 0);
					configurationOld.NtpUtcOffset = new TimeSpan((int)Math.Floor((decimal)(num41 / 100)), num41 % 100, 0);
					byte[] value6 = new byte[2]
					{
						t[6 + num2 + num3 + num19 + num21],
						t[5 + num2 + num3 + num19 + num21]
					};
					configurationOld.NtpZyklus = BitConverter.ToUInt16(value6, 0);
					configurationOld.WmzAdr[0] = t[7 + num2 + num3 + num19 + num21];
					configurationOld.WmzTyp[0] = t[8 + num2 + num3 + num19 + num21];
					configurationOld.WmzModus[0] = t[9 + num2 + num3 + num19 + num21];
					configurationOld.WmzAdr[1] = t[10 + num2 + num3 + num19 + num21];
					configurationOld.WmzTyp[1] = t[11 + num2 + num3 + num19 + num21];
					configurationOld.WmzModus[1] = t[12 + num2 + num3 + num19 + num21];
					configurationOld.WmzAdr[2] = t[13 + num2 + num3 + num19 + num21];
					configurationOld.WmzTyp[2] = t[14 + num2 + num3 + num19 + num21];
					configurationOld.WmzModus[2] = t[15 + num2 + num3 + num19 + num21];
					byte[] address6 = new byte[4]
					{
						t[16 + num2 + num3 + num19 + num21],
						t[17 + num2 + num3 + num19 + num21],
						t[18 + num2 + num3 + num19 + num21],
						t[19 + num2 + num3 + num19 + num21]
					};
					configurationOld.DnsServerAdr = new IPAddress(address6);
				}
			}
			if (num5 > 1)
			{
				byte[] value7 = new byte[2]
				{
					t[2 + num2 + num3 + num4],
					t[1 + num2 + num3 + num4]
				};
				configurationOld.WmzIntervall = BitConverter.ToUInt16(value7, 0);
				configurationOld.Passwords[0] = (configurationOld.Passwords[1] = (configurationOld.Passwords[2] = null));
				configurationOld.PasswordHash = null;
				if (configurationOld.Firmware > 128 || d.GetType() == typeof(DeviceREGCOM))
				{
					if (num24 != 0)
					{
						configurationOld.PasswordHash = CryptoHelper.SHA256GetHash(Encoding.ASCII.GetString(t, (int)(6 + num2 + num3 + num4 + num22 + num23), (int)num24));
					}
					else if (num22 != 0)
					{
						configurationOld.PasswordHash = t.Skip((int)(4 + num2 + num3 + num4)).Take((int)num22).ToArray();
					}
				}
				else if (num24 != 0)
				{
					configurationOld.Passwords[2] = Encoding.ASCII.GetString(t, (int)(6 + num2 + num3 + num4 + num22 + num23), (int)num24);
				}
				byte[] address7 = new byte[4]
				{
					t[6 + num2 + num3 + num4 + num22 + num23 + num24],
					t[7 + num2 + num3 + num4 + num22 + num23 + num24],
					t[8 + num2 + num3 + num4 + num22 + num23 + num24],
					t[9 + num2 + num3 + num4 + num22 + num23 + num24]
				};
				configurationOld.DHCPStartAdr = new IPAddress(address7);
			}
			if (num38 > 2)
			{
				configurationOld.MaxMeldungProTag = t[2 + num2 + num3 + num4 + num5];
				configurationOld.SmtpServAdresse = Encoding.ASCII.GetString(t, (int)(4 + num2 + num3 + num4 + num5), (int)num25);
				configurationOld.SmtpServPort = BitConverter.ToUInt16(t, (int)(4 + num2 + num3 + num4 + num5 + num25));
				configurationOld.SmtpServBenutzer = Encoding.ASCII.GetString(t, (int)(7 + num2 + num3 + num4 + num5 + num25), (int)num26);
				if (num27 != 0)
				{
					configurationOld.SmtpServPasswort = Encoding.ASCII.GetString(t, (int)(8 + num2 + num3 + num4 + num5 + num25 + num26), (int)num27);
				}
				else
				{
					configurationOld.SmtpServPasswort = null;
				}
				configurationOld.SmtpFromMail = Encoding.ASCII.GetString(t, (int)(9 + num2 + num3 + num4 + num5 + num25 + num26 + num27), (int)num28);
				configurationOld.SmtpToMail = Encoding.ASCII.GetString(t, (int)(10 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28), (int)num29);
				byte[] array2 = new byte[32];
				Array.Copy(t, 10 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29, array2, 0L, 32L);
				configurationOld.Sendebedingungen = new NachrichtBedinungList(array2);
				configurationOld.Benachrichtigungstexte[0] = Encoding.ASCII.GetString(t, (int)(43 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29), (int)num30);
				configurationOld.Benachrichtigungstexte[1] = Encoding.ASCII.GetString(t, (int)(44 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30), (int)num31);
				configurationOld.Benachrichtigungstexte[2] = Encoding.ASCII.GetString(t, (int)(45 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31), (int)num32);
				configurationOld.SMStoNummer = Encoding.ASCII.GetString(t, (int)(46 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32), (int)num33);
				configurationOld.Modus232 = new UartModus(t[46 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32 + num33]);
				configurationOld.Modus485 = new UartModus(t[47 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32 + num33]);
			}
			if (num39 > 2)
			{
				uint num40 = num2 + num3 + num4 + num5 + num38 + 3;
				configurationOld.TCPtoRTU_Hosts = new List<TCPtoRTU_HostnameBlock>();
				TCPtoRTU_HostnameBlock item = default;
				for (int i = 0; i < num34; i++)
				{
					item.id = t[num40++];
					item.domain = Encoding.ASCII.GetString(t, (int)num40, 64).TrimEnd(default(char));
					num40 += 64;
					item.port = BitConverter.ToUInt16(t, (int)num40);
					num40 += 2;
					configurationOld.TCPtoRTU_Hosts.Add(item);
				}
				num40++;
				configurationOld.TCPtoRTU_IPs = new List<TCPtoRTU_IPBlock>();
				TCPtoRTU_IPBlock item2 = default;
				for (int i = 0; i < num35; i++)
				{
					item2.id = t[num40++];
					item2.ip = new IPAddress((uint)IPAddress.NetworkToHostOrder((int)BitConverter.ToUInt32(t, (int)num40)));
					num40 += 4;
					item2.port = BitConverter.ToUInt16(t, (int)num40);
					num40 += 2;
					configurationOld.TCPtoRTU_IPs.Add(item2);
				}
				num40++;
				configurationOld.TCPtoRTU_Stationen = new List<TCPtoRTU_StationBlock>();
				TCPtoRTU_StationBlock item3 = default;
				for (int i = 0; i < num36; i++)
				{
					item3.UnitId = t[num40++];
					item3.HostId = t[num40++];
					configurationOld.TCPtoRTU_Stationen.Add(item3);
				}
				configurationOld.TCPtoRTU_Timeout = BitConverter.ToUInt16(t, (int)num40);
				num40 += 2;
				configurationOld.TCPtoRTU_MaxRetry = t[num40++];
			}
			if (num6 > 1)
			{
				uint num40 = num2 + num3 + num4 + num5 + num38 + num39 + 2;
				configurationOld.AesPassword = string.Empty;
				if (num37 != 0)
				{
					configurationOld.AesInitKey = t.Skip((int)num40).Take((int)num37).ToArray();
				}
				else
				{
					configurationOld.AesInitKey = new byte[0];
				}
			}
			if (num7 > 1)
			{
				uint num40 = num2 + num3 + num4 + num5 + num38 + num39 + num6 + 1;
				configurationOld.ModbusTcpPort = BitConverter.ToUInt16(t, (int)num40);
			}
			if (num8 != 0)
			{
				if (num9 != 0)
				{
					uint num40 = num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7 + 2;
					configurationOld.ReglerSchluesselzahl = BitConverter.ToUInt16(t, (int)num40);
				}
				if (num10 > 1)
				{
					uint num40 = 2 + num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7 + num9;
					configurationOld.ModbusIdleTimeout = BitConverter.ToUInt16(t, (int)num40);
					num40 += 2;
					ushort[] array3 = new ushort[3];
					for (int j = 0; j < 3; j++)
					{
						array3[j] = BitConverter.ToUInt16(t, (int)num40);
						num40 += 2;
					}
					configurationOld.PortalPushIntervalls = array3;
					byte b = 0;
					string[] array4 = new string[2] { "", "" };
					for (int k = 0; k < 2; k++)
					{
						b = t[num40++];
						array4[k] = Encoding.ASCII.GetString(t, (int)num40, b);
						num40 += b;
					}
					configurationOld.PortalDomains = array4;
					ushort[] array5 = new ushort[2];
					for (int l = 0; l < 2; l++)
					{
						array5[l] = BitConverter.ToUInt16(t, (int)num40);
						num40 += 2;
					}
					configurationOld.PortalPorts = array5;
					configurationOld.PortalKeepAliveIntervall = BitConverter.ToUInt16(t, (int)num40);
					num40 += 2;
					configurationOld.AnalogausgangUsePWM = (t[num40] & 1) != 0;
					configurationOld.AnalogausgangIsStatic = (t[num40] & 2) != 0;
					configurationOld.AnalogausgangIsOffline = (t[num40] & 4) != 0;
					configurationOld.AnalogausgangIsInverse = (t[num40] & 8) != 0;
					num40++;
					configurationOld.AnalogausgangInputValue = BitConverter.ToUInt16(t, (int)num40);
				}
				if (num11 > 1)
				{
					uint num40 = 2 + num2 + num3 + num4 + num5 + num38 + num39 + num6 + num7 + num9 + num10;
					byte b2 = t[num40++];
					if ((b2 & 1) != 0)
					{
						configurationOld.IsPortalPasswordLoginOnly = false;
					}
					else
					{
						configurationOld.IsPortalPasswordLoginOnly = true;
					}
					if ((b2 & 2) != 0)
					{
						configurationOld.IsForceUDPLogin = true;
					}
					else
					{
						configurationOld.IsForceUDPLogin = false;
					}
				}
			}
			configurationOld.isFromScanObj = false;
			if (d.GetType() == typeof(DeviceGGW))
			{
				if (!d.HasConfigStorageType2)
				{
					((DeviceGGW)d).Configuration = configurationOld;
				}
				else
				{
					((DeviceGGW)d).Configuration = new GatewayConfigurationGgw(configurationOld);
				}
			}
			else if (d.GetType() == typeof(DeviceREGCOM))
			{
				if (!d.HasConfigStorageType2)
				{
					((DeviceREGCOM)d).Configuration = configurationOld;
				}
				else
				{
					((DeviceREGCOM)d).Configuration = new GatewayConfigurationGgw(configurationOld);
				}
			}
			return true;
		}
		catch (Exception)
		{
			if (d.GetType() == typeof(DeviceGGW))
			{
				((DeviceGGW)d).Configuration = null;
			}
			else if (d.GetType() == typeof(DeviceREGCOM))
			{
				((DeviceREGCOM)d).Configuration = null;
			}
			return false;
		}
	}

	public static byte[] createConfig(Device d, bool crypted = false)
	{
		geraet geraet2;
		if (d.GetType() == typeof(DeviceGGW))
		{
			geraet2 = (geraet)((DeviceGGW)d).Configuration;
		}
		else
		{
			if (!(d.GetType() == typeof(DeviceREGCOM)))
			{
				throw new NotImplementedException();
			}
			geraet2 = (geraet)((DeviceREGCOM)d).Configuration;
		}
		int length = geraet2.Name.Length;
		int num = 0;
		int num2 = 58 + length + num;
		int num3 = 1;
		int num4 = 1;
		int num5 = 1;
		int num6 = 2;
		int num7 = 2;
		int num8 = 1;
		int num9 = 1;
		int num10 = 0;
		int num11 = 0;
		int num12 = 0;
		int num13 = 0;
		int num14 = 0;
		int num15 = 0;
		int num16 = 0;
		int num17 = 0;
		int num18 = 0;
		int num19 = 0;
		int num20 = 0;
		int num21 = 0;
		int num22 = 0;
		int num23 = 0;
		int num24 = 0;
		int num25 = 0;
		int num26 = 0;
		int num27 = 0;
		int num28 = 0;
		int num29 = 0;
		int num30 = 0;
		int num31 = 0;
		int num32 = 0;
		int num33 = 0;
		int num34 = 0;
		int num35 = 0;
		int num36 = 0;
		int num37 = 0;
		if (geraet2.Modell.Equals(5014) || geraet2.Modell.Equals(5015) || geraet2.Modell.Equals(5017) || geraet2.Modell.Equals(5022) || geraet2.Modell.Equals(5018))
		{
			num15 = geraet2.GprsSimPin.Length;
			num16 = geraet2.GprsApn.Length;
			num17 = geraet2.GprsBenutzername.Length;
			if (geraet2.GprsPasswort != null)
			{
				num18 = geraet2.GprsPasswort.Length;
			}
			num20 = geraet2.DynDNSBenutzername.Length;
			if (geraet2.DynDNSPasswort != null)
			{
				num21 = geraet2.DynDNSPasswort.Length;
			}
			num22 = geraet2.DynDNSDomain.Length;
			num23 = geraet2.DynDNSServer.Length;
			num24 = geraet2.NtpServer.Length;
			num19 = 2;
			if (d.HasPasswordStoredHash)
			{
				if (geraet2.PasswordHash != null && geraet2.PasswordHash.Length != 0)
				{
					num33 = geraet2.PasswordHash.Length;
				}
			}
			else if (geraet2.Passwords[2] != null && geraet2.Passwords[2].Length > 0)
			{
				num35 = geraet2.Passwords[2].Length;
			}
			num3 = 18 + num15 + num16 + num17 + num18 + num19 * 4 + num20 + num21 + num22 + 8;
			num4 = 20 + num23 + num24;
			num5 = 10 + num33 + num34 + num35;
			if (d.HasMessageNotifyService || d.HasUARTModeConfig || d.GetType() == typeof(DeviceREGCOM))
			{
				num25 = geraet2.SmtpServAdresse.Length;
				num26 = geraet2.SmtpServBenutzer.Length;
				if (geraet2.SmtpServPasswort != null && !geraet2.SmtpServPasswort.Equals("****"))
				{
					num27 = geraet2.SmtpServPasswort.Length;
				}
				num28 = geraet2.SmtpFromMail.Length;
				num29 = geraet2.SmtpToMail.Length;
				num30 = geraet2.Benachrichtigungstexte[0].Length;
				num31 = geraet2.Benachrichtigungstexte[1].Length;
				num32 = geraet2.Benachrichtigungstexte[2].Length;
				num36 = geraet2.SMStoNummer.Length;
				num6 = 48 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32 + num36;
			}
			if (d.HasRTUtoTCPSupport || d.GetType() == typeof(DeviceREGCOM))
			{
				num7 = 8 + geraet2.TCPtoRTU_Hosts.Count * 67 + geraet2.TCPtoRTU_IPs.Count * 7 + geraet2.TCPtoRTU_Stationen.Count * 2;
			}
			if (d.HasAESModbusTCP || d.GetType() == typeof(DeviceREGCOM))
			{
				if (geraet2.AesInitKey != null)
				{
					num37 = geraet2.AesInitKey.Length;
				}
				num8 = 2 + num37;
			}
			if (geraet2.Firmware >= 125 || d.GetType() == typeof(DeviceREGCOM))
			{
				num9 = 3;
			}
			if (geraet2.Firmware >= 127 || d.GetType() == typeof(DeviceREGCOM))
			{
				num10++;
				num11 = 3;
			}
			if (d.HasPortalSupport || d.GetType() == typeof(DeviceREGCOM))
			{
				num10++;
				num12 = 20 + geraet2.PortalDomains[0].Length + geraet2.PortalDomains[1].Length;
			}
			if (d.HasPortalLogin || d.GetType() == typeof(DeviceREGCOM))
			{
				num10++;
				num13 = 2;
			}
			num14 = num11 + num12 + num13;
		}
		byte[] array = new byte[2 + num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num14];
		byte[] array2 = ((!d.HasPasswordStoredHash) ? new byte[6] { 75, 84, 87, 77, 49, 83 } : new byte[6] { 75, 84, 87, 77, 51, 83 });
		try
		{
			array[num2] = (byte)(num3 - 1);
			array[num2 + num3] = (byte)(num4 - 1);
			array[num2 + num3 + num4] = (byte)(num5 - 1);
			array[num2 + num3 + num4 + num5] = (byte)((num6 - 2 >> 8) & 0xFF);
			array[num2 + num3 + num4 + num5 + 1] = (byte)((num6 - 2) & 0xFF);
			array[num2 + num3 + num4 + num5 + num6] = (byte)((num7 - 2 >> 8) & 0xFF);
			array[num2 + num3 + num4 + num5 + num6 + 1] = (byte)((num7 - 2) & 0xFF);
			array[num2 + num3 + num4 + num5 + num6 + num7] = (byte)num8;
			array[num2 + num3 + num4 + num5 + num6 + num7 + num8] = (byte)num9;
			array[num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9] = (byte)num10;
			if (num11 > 0)
			{
				array[num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + 1] = (byte)num11;
			}
			if (num12 > 0)
			{
				array[num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num11 + 1] = (byte)num12;
			}
			if (num13 > 0)
			{
				array[num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num11 + num12 + 1] = (byte)num13;
			}
			array2.CopyTo(array, 0);
			d.MACAddress.GetAddressBytes().CopyTo(array, 6);
			geraet2.IPAdresseStat.GetAddressBytes().CopyTo(array, 12);
			if (geraet2.Modell.Equals(5013))
			{
				geraet2.IPAdresse = geraet2.IPAdresseStat;
			}
			BitArray bitArray = new BitArray(8, defaultValue: false);
			if (geraet2.AE_10Volt)
			{
				bitArray.Set(0, value: true);
			}
			if (geraet2.TCPtoRTU_Enabled)
			{
				bitArray.Set(1, value: true);
			}
			if (geraet2.Firmware > 130 || geraet2.Modell.Equals(5015) || geraet2.Firmware == 129 || d.GetType() == typeof(DeviceREGCOM))
			{
				bitArray.Set(2, geraet2.isPortalEnabled);
			}
			bitArray.CopyTo(array, 33);
			byte[] array3 = array;
			byte b;
			array[35] = (b = byte.MaxValue);
			array3[34] = b;
			array[39] = (byte)length;
			Encoding.ASCII.GetBytes(geraet2.Name).CopyTo(array, 40);
			geraet2.Subnetmaske.GetAddressBytes().CopyTo(array, length + 40);
			BitArray bitArray2 = new BitArray(8, defaultValue: false);
			if (!geraet2.StaticIP)
			{
				bitArray2.Set(0, value: true);
			}
			if (geraet2.asDHCPServer)
			{
				bitArray2.Set(3, value: true);
			}
			if (!geraet2.GprsEnabled)
			{
				bitArray2.Set(4, value: true);
			}
			if (geraet2.NtpAutoSommerzeit)
			{
				bitArray2.Set(5, value: true);
			}
			if (geraet2.HttpAktiv)
			{
				bitArray2.Set(6, value: true);
			}
			if (geraet2.FtpAktiv)
			{
				bitArray2.Set(7, value: true);
			}
			BitArray bitArray3 = new BitArray(8, defaultValue: false);
			if (geraet2.SmtpSamsonDefault)
			{
				bitArray3.Set(0, value: true);
			}
			if (geraet2.RoamingEnabled)
			{
				bitArray3.Set(1, value: true);
			}
			if (geraet2.isTcpAktivated)
			{
				bitArray3.Set(2, value: true);
			}
			if (geraet2.GPRSNoForceConnect)
			{
				bitArray3.Set(3, value: true);
			}
			if (d.HasPortalLogin && geraet2.IsAPN2Activ)
			{
				bitArray3.Set(4, value: true);
			}
			bitArray3.CopyTo(array, length + 44);
			bitArray2.CopyTo(array, length + 45);
			geraet2.Gateway.GetAddressBytes().CopyTo(array, 46 + length);
			if (geraet2.Modell.Equals(5014) || geraet2.Modell.Equals(5015) || geraet2.Modell.Equals(5018))
			{
				BitConverter.GetBytes(geraet2.Bautrate / 100).CopyTo(array, 52 + length + num);
				BitConverter.GetBytes(geraet2.Bautrate485 / 100).CopyTo(array, 1 + num2);
				Array.Reverse(array, 1 + num2, 2);
			}
			else
			{
				BitConverter.GetBytes(geraet2.Bautrate).CopyTo(array, 52 + length + num);
			}
			Array.Reverse(array, 52 + length + num, 2);
			BitArray bitArray4 = new BitArray(16, defaultValue: false);
			if (geraet2.Frames)
			{
				bitArray4.Set(0, value: true);
			}
			if (geraet2.IsIncreasedInterferenceResistance)
			{
				bitArray4.Set(1, value: true);
			}
			bitArray4.Set(2, value: true);
			if (geraet2.TTLAktiv)
			{
				bitArray4.Set(3, value: true);
			}
			if (geraet2.AnalogWirkrichtung)
			{
				bitArray4.Set(4, value: true);
			}
			if (geraet2.MbZeitBroadcast)
			{
				bitArray4.Set(5, value: true);
			}
			if (geraet2.ModbusScan)
			{
				bitArray4.Set(6, value: true);
			}
			if (geraet2.RS485Scan)
			{
				bitArray4.Set(7, value: true);
			}
			if (d.IsAesModbusOnly)
			{
				bitArray4.Set(8, value: true);
			}
			if (geraet2.Firmware > 130 || geraet2.Modell.Equals(5015) || geraet2.Firmware == 129 || d.GetType() == typeof(DeviceREGCOM))
			{
				bitArray4.Set(9, geraet2.isModbusTurboDisabled);
			}
			if (d.HasIncreasedInterferenceResistance)
			{
				bitArray4.Set(10, geraet2.IsIncreasedInterferenceResistance);
			}
			bitArray4.CopyTo(array, 54 + length + num);
			Array.Reverse(array, 54 + length + num, 2);
			BitConverter.GetBytes(geraet2.Timeout).CopyTo(array, 56 + length + num);
			Array.Reverse(array, 56 + length + num, 2);
			if (geraet2.Modell.Equals(5014) || geraet2.Modell.Equals(5015) || geraet2.Modell.Equals(5018))
			{
				array[3 + num2] = (byte)geraet2.Stationsadresse;
				BitConverter.GetBytes(geraet2.AnalogSchwellwertRaw).CopyTo(array, 4 + num2);
				Array.Reverse(array, 4 + num2, 2);
				BitConverter.GetBytes(geraet2.AnalogHystereseRaw).CopyTo(array, 6 + num2);
				Array.Reverse(array, 6 + num2, 2);
				array[10 + num2] = (byte)num15;
				Encoding.ASCII.GetBytes(geraet2.GprsSimPin).CopyTo(array, 11 + num2);
				array[11 + num2 + num15] = (byte)num16;
				Encoding.ASCII.GetBytes(geraet2.GprsApn).CopyTo(array, 12 + num2 + num15);
				array[12 + num2 + num15 + num16] = (byte)num17;
				Encoding.ASCII.GetBytes(geraet2.GprsBenutzername).CopyTo(array, 13 + num2 + num15 + num16);
				array[13 + num2 + num15 + num16 + num17] = (byte)num18;
				if (num18 > 0)
				{
					Encoding.ASCII.GetBytes(geraet2.GprsPasswort).CopyTo(array, 14 + num2 + num15 + num16 + num17);
					if (geraet2.Firmware > 111 || d.GetType() == typeof(DeviceREGCOM))
					{
						for (int i = 0; i < num18; i++)
						{
							array[14 + num2 + num15 + num16 + num17 + i] ^= 170;
						}
					}
				}
				array[14 + num2 + num15 + num16 + num17 + num18] = (byte)num19;
				geraet2.GprsDns.GetAddressBytes().CopyTo(array, 15 + num2 + num15 + num16 + num17 + num18);
				geraet2.GprsDns2.GetAddressBytes().CopyTo(array, 19 + num2 + num15 + num16 + num17 + num18);
				array[15 + num2 + num15 + num16 + num17 + num18 + 4 * num19] = (byte)num20;
				Encoding.ASCII.GetBytes(geraet2.DynDNSBenutzername).CopyTo(array, 16 + num2 + num15 + num16 + num17 + num18 + 4 * num19);
				array[16 + num2 + num15 + num16 + num17 + num18 + 4 * num19 + num20] = (byte)num21;
				if (num21 > 0)
				{
					Encoding.ASCII.GetBytes(geraet2.DynDNSPasswort).CopyTo(array, 17 + num2 + num15 + num16 + num17 + num18 + 4 * num19 + num20);
					if (geraet2.Firmware > 111 || d.GetType() == typeof(DeviceREGCOM))
					{
						for (int j = 0; j < num21; j++)
						{
							array[17 + num2 + num15 + num16 + num17 + num18 + 4 * num19 + num20 + j] ^= 170;
						}
					}
				}
				array[17 + num2 + num15 + num16 + num17 + num18 + 4 * num19 + num20 + num21] = (byte)num22;
				Encoding.ASCII.GetBytes(geraet2.DynDNSDomain).CopyTo(array, 18 + num2 + num15 + num16 + num17 + num18 + 4 * num19 + num20 + num21);
				array[1 + num2 + num3] = (byte)num23;
				Encoding.ASCII.GetBytes(geraet2.DynDNSServer).CopyTo(array, 2 + num2 + num3);
				array[2 + num2 + num3 + num23] = (byte)num24;
				Encoding.ASCII.GetBytes(geraet2.NtpServer).CopyTo(array, 3 + num2 + num3 + num23);
				BitConverter.GetBytes((short)(geraet2.NtpUtcOffset.Hours * 100 + geraet2.NtpUtcOffset.Minutes)).CopyTo(array, 3 + num2 + num3 + num23 + num24);
				Array.Reverse(array, 3 + num2 + num3 + num23 + num24, 2);
				BitConverter.GetBytes(geraet2.NtpZyklus).CopyTo(array, 5 + num2 + num3 + num23 + num24);
				Array.Reverse(array, 5 + num2 + num3 + num23 + num24, 2);
				array[7 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzAdr[0];
				array[8 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzTyp[0];
				array[9 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzModus[0];
				array[10 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzAdr[1];
				array[11 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzTyp[1];
				array[12 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzModus[1];
				array[13 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzAdr[2];
				array[14 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzTyp[2];
				array[15 + num2 + num3 + num23 + num24] = (byte)geraet2.WmzModus[2];
				geraet2.DnsServerAdr.GetAddressBytes().CopyTo(array, 16 + num2 + num3 + num23 + num24);
				BitConverter.GetBytes(geraet2.WmzIntervall).CopyTo(array, 1 + num2 + num3 + num4);
				Array.Reverse(array, 1 + num2 + num3 + num4, 2);
				array[3 + num2 + num3 + num4] = (byte)num33;
				if ((geraet2.Firmware > 128 || d.GetType() == typeof(DeviceREGCOM)) && num33 > 0)
				{
					geraet2.PasswordHash.CopyTo(array, 4 + num2 + num3 + num4);
					for (int k = 0; k < num33; k++)
					{
						array[4 + num2 + num3 + num4 + k] ^= 170;
					}
				}
				array[4 + num2 + num3 + num4 + num33] = 0;
				array[5 + num2 + num3 + num4 + num33 + num34] = (byte)num35;
				if (num35 > 0)
				{
					Encoding.ASCII.GetBytes(geraet2.Passwords[2]).CopyTo(array, 6 + num2 + num3 + num4 + num33 + num34);
					if (geraet2.Firmware > 111 || d.GetType() == typeof(DeviceREGCOM))
					{
						for (int l = 0; l < num35; l++)
						{
							array[6 + num2 + num3 + num4 + num33 + num34 + l] ^= 170;
						}
					}
				}
				geraet2.DHCPStartAdr.GetAddressBytes().CopyTo(array, 6 + num2 + num3 + num4 + num33 + num34 + num35);
				if (d.HasMessageNotifyService || d.HasUARTModeConfig || d.GetType() == typeof(DeviceREGCOM))
				{
					array[2 + num2 + num3 + num4 + num5] = geraet2.MaxMeldungProTag;
					array[3 + num2 + num3 + num4 + num5] = (byte)num25;
					Encoding.ASCII.GetBytes(geraet2.SmtpServAdresse).CopyTo(array, 4 + num2 + num3 + num4 + num5);
					BitConverter.GetBytes(geraet2.SmtpServPort).CopyTo(array, 4 + num2 + num3 + num4 + num5 + num25);
					array[6 + num2 + num3 + num4 + num5 + num25] = (byte)num26;
					Encoding.ASCII.GetBytes(geraet2.SmtpServBenutzer).CopyTo(array, 7 + num2 + num3 + num4 + num5 + num25);
					array[7 + num2 + num3 + num4 + num5 + num25 + num26] = (byte)num27;
					if (num27 > 0)
					{
						Encoding.ASCII.GetBytes(geraet2.SmtpServPasswort).CopyTo(array, 8 + num2 + num3 + num4 + num5 + num25 + num26);
						if (geraet2.Firmware > 111 || d.GetType() == typeof(DeviceREGCOM))
						{
							for (int m = 0; m < num27; m++)
							{
								array[8 + num2 + num3 + num4 + num5 + num25 + num26 + m] ^= 170;
							}
						}
					}
					array[8 + num2 + num3 + num4 + num5 + num25 + num26 + num27] = (byte)num28;
					Encoding.ASCII.GetBytes(geraet2.SmtpFromMail).CopyTo(array, 9 + num2 + num3 + num4 + num5 + num25 + num26 + num27);
					array[9 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28] = (byte)num29;
					Encoding.ASCII.GetBytes(geraet2.SmtpToMail).CopyTo(array, 10 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28);
					geraet2.Sendebedingungen.getBytes().CopyTo(array, 10 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29);
					array[42 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29] = (byte)num30;
					Encoding.ASCII.GetBytes(geraet2.Benachrichtigungstexte[0]).CopyTo(array, 43 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29);
					array[43 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30] = (byte)num31;
					Encoding.ASCII.GetBytes(geraet2.Benachrichtigungstexte[1]).CopyTo(array, 44 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30);
					array[44 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31] = (byte)num32;
					Encoding.ASCII.GetBytes(geraet2.Benachrichtigungstexte[2]).CopyTo(array, 45 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31);
					array[45 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32] = (byte)num36;
					Encoding.ASCII.GetBytes(geraet2.SMStoNummer).CopyTo(array, 46 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32);
					array[46 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32 + num36] = geraet2.Modus232.getByte();
					array[47 + num2 + num3 + num4 + num5 + num25 + num26 + num27 + num28 + num29 + num30 + num31 + num32 + num36] = geraet2.Modus485.getByte();
				}
			}
			if (d.HasRTUtoTCPSupport || d.GetType() == typeof(DeviceREGCOM))
			{
				uint num38 = (uint)(num2 + num3 + num4 + num5 + num6 + 2);
				array[num38++] = (byte)geraet2.TCPtoRTU_Hosts.Count;
				foreach (TCPtoRTU_HostnameBlock tCPtoRTU_Host in geraet2.TCPtoRTU_Hosts)
				{
					array[num38++] = tCPtoRTU_Host.id;
					Encoding.ASCII.GetBytes(tCPtoRTU_Host.domain).CopyTo(array, num38);
					num38 += 64;
					BitConverter.GetBytes(tCPtoRTU_Host.port).CopyTo(array, num38);
					num38 += 2;
				}
				array[num38++] = (byte)geraet2.TCPtoRTU_IPs.Count;
				foreach (TCPtoRTU_IPBlock tCPtoRTU_IP in geraet2.TCPtoRTU_IPs)
				{
					array[num38++] = tCPtoRTU_IP.id;
					array[num38++] = tCPtoRTU_IP.ip.GetAddressBytes()[3];
					array[num38++] = tCPtoRTU_IP.ip.GetAddressBytes()[2];
					array[num38++] = tCPtoRTU_IP.ip.GetAddressBytes()[1];
					array[num38++] = tCPtoRTU_IP.ip.GetAddressBytes()[0];
					BitConverter.GetBytes(tCPtoRTU_IP.port).CopyTo(array, num38);
					num38 += 2;
				}
				array[num38++] = (byte)geraet2.TCPtoRTU_Stationen.Count;
				foreach (TCPtoRTU_StationBlock item in geraet2.TCPtoRTU_Stationen)
				{
					array[num38++] = item.UnitId;
					array[num38++] = item.HostId;
				}
				BitConverter.GetBytes(geraet2.TCPtoRTU_Timeout).CopyTo(array, num38);
				num38 += 2;
				array[num38++] = geraet2.TCPtoRTU_MaxRetry;
			}
			if (d.HasAESModbusTCP || d.GetType() == typeof(DeviceREGCOM))
			{
				uint num38 = (uint)(num2 + num3 + num4 + num5 + num6 + num7 + 1);
				array[num38++] = (byte)num37;
				if (num37 > 0)
				{
					Array.Copy(geraet2.AesInitKey, 0L, array, num38, num37);
					if (geraet2.Firmware > 111 || d.GetType() == typeof(DeviceREGCOM))
					{
						for (int n = 0; n < num37; n++)
						{
							array[num38++] ^= 170;
						}
					}
				}
			}
			if (geraet2.Firmware >= 125 || d.GetType() == typeof(DeviceREGCOM))
			{
				uint num38 = (uint)(num2 + num3 + num4 + num5 + num6 + num7 + num8 + 1);
				BitConverter.GetBytes(geraet2.ModbusTcpPort).CopyTo(array, num38);
			}
			if (geraet2.Firmware >= 127 || d.GetType() == typeof(DeviceREGCOM))
			{
				uint num38 = (uint)(num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + 2);
				BitConverter.GetBytes(geraet2.ReglerSchluesselzahl).CopyTo(array, num38);
			}
			if (num12 > 0)
			{
				uint num38 = (uint)(2 + num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num11);
				BitConverter.GetBytes(geraet2.ModbusIdleTimeout).CopyTo(array, num38);
				num38 += 2;
				for (int num39 = 0; num39 < 3; num39++)
				{
					BitConverter.GetBytes(geraet2.PortalPushIntervalls[num39]).CopyTo(array, num38);
					num38 += 2;
				}
				for (int num40 = 0; num40 < 2; num40++)
				{
					byte b2 = (byte)geraet2.PortalDomains[num40].Length;
					array[num38++] = b2;
					Encoding.ASCII.GetBytes(geraet2.PortalDomains[num40]).CopyTo(array, num38);
					num38 += b2;
				}
				for (int num41 = 0; num41 < 2; num41++)
				{
					BitConverter.GetBytes(geraet2.PortalPorts[num41]).CopyTo(array, num38);
					num38 += 2;
				}
				BitConverter.GetBytes(geraet2.PortalKeepAliveIntervall).CopyTo(array, num38);
				num38 += 2;
				BitArray bitArray5 = new BitArray(8, defaultValue: false);
				bitArray5.Set(0, geraet2.AnalogausgangUsePWM);
				bitArray5.Set(1, geraet2.AnalogausgangIsStatic);
				bitArray5.Set(2, geraet2.AnalogausgangIsOffline);
				bitArray5.Set(3, geraet2.AnalogausgangIsInverse);
				bitArray5.CopyTo(array, (int)num38++);
				BitConverter.GetBytes(geraet2.AnalogausgangInputValue).CopyTo(array, num38);
			}
			if (num13 > 0)
			{
				uint num38 = (uint)(2 + num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num11 + num12);
				BitArray bitArray6 = new BitArray(8, defaultValue: false);
				bitArray6.Set(0, !geraet2.IsPortalPasswordLoginOnly);
				bitArray6.Set(1, geraet2.IsForceUDPLogin);
				bitArray6.CopyTo(array, (int)num38++);
			}
			array[1 + num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num14] = 85;
			if (crypted.Equals(obj: true))
			{
				array = EncryptConfigData(array, geraet2);
			}
		}
		catch (Exception)
		{
			throw;
		}
		return array;
	}

	public static void parseAckowledment(byte[] t, ref Device d)
	{
		try
		{
			if (t[5] != 88)
			{
				throw new ArgumentException("Kein Acknowledge-Paket");
			}
			if (!new PhysicalAddressExt(new byte[6]
			{
				t[6],
				t[7],
				t[8],
				t[9],
				t[10],
				t[11]
			}).Equals(d.MACAddress))
			{
				throw new Exception("Acknowledge von falschem Gerät");
			}
		}
		catch (Exception)
		{
			throw;
		}
	}

	public static DebugEntry parseDebugMsg(byte[] str, Device d, ref xmlLang Lang)
	{
		geraet configurationOld = d.ConfigurationOld;
		byte[] array = new byte[6];
		Array.Copy(str, 6, array, 0, 6);
		try
		{
			if (str[5] != 77)
			{
				throw new ArgumentException("Telegramm war kein Debug-Telegramm");
			}
			if (!d.MACAddress.Equals(array))
			{
				throw new Exception("Das Telegramm passt nicht zum erwarteten Gerät");
			}
			DebugEntry debugEntry = new DebugEntry();
			int num = 36;
			int num2 = 0;
			ushort num3 = 0;
			ushort num4 = 0;
			ushort num5 = 0;
			IPAddress ip = new IPAddress(0L);
			ushort p = 0;
			uint nr;
			uint num6;
			ushort num7;
			string beschreibung;
			ushort num8;
			if (configurationOld.Modell.Equals(5013))
			{
				nr = BitConverter.ToUInt32(new byte[4]
				{
					str[15],
					str[14],
					str[13],
					str[12]
				}, 0);
				num6 = BitConverter.ToUInt32(new byte[4]
				{
					str[35],
					str[34],
					str[33],
					str[32]
				}, 0);
				num7 = BitConverter.ToUInt16(new byte[2]
				{
					str[31],
					str[30]
				}, 0);
				if (num7 == 5 || num7 == 6)
				{
					ip = new IPAddress(new byte[4]
					{
						str[36],
						str[37],
						str[38],
						str[39]
					});
					p = BitConverter.ToUInt16(new byte[2]
					{
						str[53],
						str[52]
					}, 0);
					num += 18;
				}
				byte b = str[num];
				beschreibung = Encoding.GetEncoding("UTF-8").GetString(str, num + 1, b);
				num += b + 1;
				num3 = BitConverter.ToUInt16(new byte[2]
				{
					str[num + 1],
					str[num]
				}, 0);
				num += 2;
				num4 = BitConverter.ToUInt16(new byte[2]
				{
					str[num + 1],
					str[num]
				}, 0);
				num += 2;
				num5 = BitConverter.ToUInt16(new byte[2]
				{
					str[num + 1],
					str[num]
				}, 0);
				num += 5;
				num8 = BitConverter.ToUInt16(new byte[2]
				{
					str[num + 1],
					str[num]
				}, 0);
			}
			else
			{
				nr = BitConverter.ToUInt32(str, 12);
				num6 = BitConverter.ToUInt32(str, 32);
				num7 = BitConverter.ToUInt16(str, 30);
				if (num7 == 5 || num7 == 6 || num7 == 9 || num7 == 10 || num7 == 17 || num7 == 18)
				{
					ip = new IPAddress(new byte[4]
					{
						str[39],
						str[38],
						str[37],
						str[36]
					});
					p = BitConverter.ToUInt16(str, 52);
					num += 18;
				}
				byte b2 = str[num];
				beschreibung = Encoding.GetEncoding("UTF-8").GetString(str, num + 1, b2);
				num += b2 + 1;
				num3 = BitConverter.ToUInt16(str, num);
				num += 2;
				num4 = BitConverter.ToUInt16(str, num);
				num += 2;
				num5 = BitConverter.ToUInt16(str, num);
				num += 5;
				num8 = BitConverter.ToUInt16(str, num);
			}
			if (!configurationOld.checkDebugTlgNr(nr))
			{
				throw new DuplicateWaitObjectException("Telegrammnummer ungültig, entweder schon vorhanden oder zu alt");
			}
			debugEntry.Nummer = nr.ToString();
			if (d.HasDebugMilliseconds10)
			{
				TimeSpan timeSpan = TimeSpan.FromMilliseconds(num6 * 10);
				debugEntry.Zeit = $"{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}.{timeSpan.Milliseconds / 10:D}";
			}
			else if (d.HasDebugMilliseconds)
			{
				TimeSpan timeSpan = TimeSpan.FromMilliseconds(num6);
				debugEntry.Zeit = $"{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}.{timeSpan.Milliseconds:D3}";
			}
			else
			{
				TimeSpan timeSpan = TimeSpan.FromSeconds((int)(num6 / 100));
				debugEntry.Zeit = $"≈ {timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds - timeSpan.Seconds % 10:D2}";
			}
			byte[] array2 = new byte[num8];
			string text = "";
			num += 2;
			for (int i = 0; i < num8; i++)
			{
				array2[i] = str[num];
				text += $"{str[num]:x2} ";
				num++;
			}
			debugEntry.Daten = text;
			switch (num7)
			{
			case 0:
				if (configurationOld.DebugTrigger)
				{
					debugEntry.Typ = 100;
					debugEntry.Funktion = Lang.getById(34);
					if (num3 == 1)
					{
						debugEntry.Beschreibung = Lang.getById(55);
					}
					else
					{
						debugEntry.Beschreibung = Lang.getById(51);
					}
					break;
				}
				return null;
			case 1:
				debugEntry.Typ = -10;
				debugEntry.Richtung = Lang.getById(57);
				debugEntry.Beschreibung = beschreibung;
				if (num3 == 3)
				{
					debugEntry.Funktion = Lang.getById(56) + num4;
				}
				break;
			default:
				if (num7 == (ushort)ProtoDebugMessageType.Message)
				{
					debugEntry.Typ = 0;
					debugEntry.Beschreibung = beschreibung;
					if (num3 == (ushort)ProtoDebugMessageP1.Connect || num3 == (ushort)ProtoDebugMessageP1.Connect2)
					{
						debugEntry.Funktion = $"{Lang.getById(58)} {num4} {Lang.getById(59)} {getPortString(num5)}";
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.Disconnect || num3 == (ushort)ProtoDebugMessageP1.Disconnect2)
					{
						debugEntry.Funktion = $"{Lang.getById(58)} {Lang.getById(59)} {getPortString(num5)} {Lang.getById(60)}";
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.ConnectError)
					{
						debugEntry.Funktion = $"{Lang.getById(58)} {Lang.getById(59)} {getPortString(num5)} {Lang.getById(63)}";
						debugEntry.Typ = -11;
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.TurboOK)
					{
						debugEntry.Funktion = $"{Lang.getById(61)} {num5} {Lang.getById(62)}";
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.TurboError)
					{
						debugEntry.Funktion = $"{Lang.getById(61)} {num5} {Lang.getById(63)}";
					}
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.UartOut)
				{
					debugEntry.Typ = 1;
					debugEntry.Richtung = "UART -->";
					debugEntry.Beschreibung = beschreibung;
					if (num3 == (ushort)ProtoDebugMessageP1.Modbus || num3 == (ushort)ProtoDebugMessageP1.Modbus3)
					{
						debugEntry.Funktion = $"{Lang.getById(65)} {num5.ToString()} {Lang.getById(66)} {num4.ToString()}";
						string mBRequestString = getMBRequestString(num3, num4, num5, array2, 0, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.DirectAccess || num3 == (ushort)ProtoDebugMessageP1.RtuToTcp)
					{
						if (array2.Length >= 3 && array2[0] == 250 && num4 == array2[2])
						{
							num2 = 2;
						}
						if (num5 > 128)
						{
							debugEntry.Typ = -2;
							debugEntry.Funktion = getErrorString(array2[num2 + 2], ref Lang);
							break;
						}
						string mBRequestString = getMBAnswerString(num3, num4, num5, array2, 0, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.SSP)
					{
						debugEntry.Funktion = Lang.getById(540) + " " + Lang.getById(542);
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.Minibus)
					{
						debugEntry.Funktion = $"Minibus {Lang.getById(534)} {num4}";
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.Unknown)
					{
						if (num4 == (ushort)ProtoDebugMessageP2.Disorder)
						{
							debugEntry.Funktion = Lang.getById(420);
						}
						else if (num4 == (ushort)ProtoDebugMessageP2.ModemEmulation)
						{
							debugEntry.Funktion = $"{Lang.getById(421)}: {getModemDataString(array2)}";
						}
					}
					else
					{
						debugEntry.Funktion = $"{Lang.getById(423)} '{num3}'";
					}
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.UartIn)
				{
					debugEntry.Typ = 2;
					debugEntry.Richtung = "UART <--";
					debugEntry.Beschreibung = beschreibung;
					if (num3 == (ushort)ProtoDebugMessageP1.Modbus || num3 == (ushort)ProtoDebugMessageP1.Modbus3)
					{
						if (array2.Length >= 3 && array2[0] == 250 && num4 == array2[2])
						{
							num2 = 2;
						}
						if (num5 > 128)
						{
							debugEntry.Typ = -2;
							debugEntry.Funktion = getErrorString(array2[num2 + 2], ref Lang);
							break;
						}
						string mBRequestString = getMBAnswerString(num3, num4, num5, array2, 0, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.DirectAccess || num3 == (ushort)ProtoDebugMessageP1.RtuToTcp)
					{
						if (array2.Length >= 3 && array2[0] == 250 && num4 == array2[2])
						{
							num2 = 2;
						}
						if (num5 > 128)
						{
							debugEntry.Typ = -2;
							debugEntry.Funktion = getErrorString(array2[num2 + 2], ref Lang);
							break;
						}
						string mBRequestString = getMBRequestString(num3, num4, num5, array2, 0, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.SSP)
					{
						debugEntry.Funktion = Lang.getById(540) + " " + Lang.getById(541);
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.Minibus)
					{
						debugEntry.Funktion = $"Minibus {Lang.getById(534)} {num4}";
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.Unknown)
					{
						if (num4 == (ushort)ProtoDebugMessageP2.Disorder)
						{
							debugEntry.Funktion = Lang.getById(420);
						}
						else if (num4 == (ushort)ProtoDebugMessageP2.ModemEmulation)
						{
							debugEntry.Funktion = $"{Lang.getById(422)}: {getModemDataString(array2)}";
						}
					}
					else
					{
						debugEntry.Funktion = $"{Lang.getById(423)} '{num3}'";
					}
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.TcpIn)
				{
					debugEntry.Typ = 4;
					debugEntry.Richtung = $"TCP --> {getEndpointString(ip, p)}";
					debugEntry.Beschreibung = beschreibung;
					if (num3 == (ushort)ProtoDebugMessageP1.RawMode)
					{
						debugEntry.Funktion = Lang.getById(70);
						break;
					}
					string mBRequestString;
					if (num3 == (ushort)ProtoDebugMessageP1.RtuToTcp)
					{
						num4 = array2[6];
						num5 = array2[7];
						if (!debugEntry.Beschreibung.Equals(string.Empty))
						{
							debugEntry.Beschreibung += ", ";
						}
						debugEntry.Beschreibung += "RTU zu TCP";
						mBRequestString = getMBRequestString(num3, num4, num5, array2, 6, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
						break;
					}
					num4 = array2[6];
					num5 = array2[7];
					if (num5 > 128)
					{
						debugEntry.Typ = -3;
						debugEntry.Funktion = getErrorString(array2[8], ref Lang);
						break;
					}
					mBRequestString = getMBAnswerString(num3, num4, num5, array2, 6, ref Lang);
					if (mBRequestString != null)
					{
						debugEntry.Funktion = mBRequestString;
					}
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.TcpOut)
				{
					debugEntry.Typ = 3;
					debugEntry.Richtung = $"TCP <-- {getEndpointString(ip, p)}";
					debugEntry.Beschreibung = beschreibung;
					if (num3 == (ushort)ProtoDebugMessageP1.RawMode)
					{
						debugEntry.Funktion = Lang.getById(70);
					}
					else if (num3 == (ushort)ProtoDebugMessageP1.RtuToTcp)
					{
						num4 = array2[6];
						num5 = array2[7];
						if (!debugEntry.Beschreibung.Equals(string.Empty))
						{
							debugEntry.Beschreibung += ", ";
						}
						debugEntry.Beschreibung += "RTU zu TCP";
						if (num5 > 128)
						{
							debugEntry.Typ = -3;
							debugEntry.Funktion = getErrorString(array2[8], ref Lang);
							break;
						}
						string mBRequestString = getMBAnswerString(num3, num4, num5, array2, 6, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					else
					{
						num4 = array2[6];
						num5 = array2[7];
						string mBRequestString = getMBRequestString(num3, num4, num5, array2, 6, ref Lang);
						if (mBRequestString != null)
						{
							debugEntry.Funktion = mBRequestString;
						}
					}
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.TcpAesOut)
				{
					debugEntry.Typ = 9;
					debugEntry.Richtung = $"TCP --> {getEndpointString(ip, p)}";
					debugEntry.Beschreibung = beschreibung;
					debugEntry.Funktion = $"AES Modbus TCP, {num8 - 6} Bytes";
					break;
				}
				if (num7 == (ushort)ProtoDebugMessageType.TcpAesIn)
				{
					debugEntry.Typ = 10;
					debugEntry.Richtung = $"TCP <-- {getEndpointString(ip, p)}";
					debugEntry.Beschreibung = beschreibung;
					debugEntry.Funktion = $"AES Modbus TCP, {num8 - 6} Bytes";
					break;
				}
				switch (num7)
				{
				case 8:
					debugEntry.Typ = 8;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(180);
					if (configurationOld.Firmware == 127)
					{
						debugEntry.Beschreibung = getModemStateString_127(num4, ref Lang);
					}
					else
					{
						debugEntry.Beschreibung = getModemStateString(num4, ref Lang);
					}
					debugEntry.Daten = $"0x{num3:X2} ==> 0x{num4:X2}";
					break;
				case 11:
					debugEntry.Typ = 11;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(394);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 12:
					debugEntry.Typ = 12;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(393);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 13:
					debugEntry.Typ = 13;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(396);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 14:
					debugEntry.Typ = 14;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(460) + " " + Lang.getById(461);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 15:
					debugEntry.Typ = 15;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(460) + " " + Lang.getById(462);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 16:
					debugEntry.Typ = 16;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(460) + " " + Lang.getById(463);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 17:
					debugEntry.Typ = 17;
					debugEntry.Richtung = $"TCP <-- {getEndpointString(ip, p)}";
					debugEntry.Funktion = Lang.getById(480) + " " + Lang.getById(482);
					debugEntry.Beschreibung = Lang.getById(484);
					break;
				case 18:
					debugEntry.Typ = 18;
					debugEntry.Richtung = $"TCP --> {getEndpointString(ip, p)}";
					debugEntry.Funktion = Lang.getById(480) + " " + Lang.getById(481);
					debugEntry.Beschreibung = Lang.getById(483);
					break;
				case 19:
					debugEntry.Typ = 19;
					debugEntry.Richtung = $"UART <-- ([{num4,3}]->[{num5,3}])";
					debugEntry.Beschreibung = beschreibung;
					debugEntry.Funktion = $"Minibus Type {num3,-3}";
					break;
				case 20:
					debugEntry.Typ = 20;
					debugEntry.Richtung = $"UART --> ([{num4,3}]->[{num5,3}])";
					debugEntry.Beschreibung = beschreibung;
					debugEntry.Funktion = $"Minibus Type {num3,-3}";
					break;
				case 21:
					debugEntry.Typ = 21;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(485) + " " + Lang.getById(486);
					debugEntry.Beschreibung = beschreibung;
					break;
				case 22:
					debugEntry.Typ = 22;
					debugEntry.Richtung = "";
					debugEntry.Funktion = Lang.getById(485) + " " + Lang.getById(486);
					debugEntry.Beschreibung = beschreibung;
					break;
				default:
					if (num7 == (ushort)ProtoDebugMessageType.SspModuleInfo)
					{
						debugEntry.Typ = (ushort)ProtoDebugMessageType.SspModuleInfo;
						debugEntry.Richtung = "";
						debugEntry.Funktion = Lang.getById(550) + " " + Lang.getById(551);
						debugEntry.Beschreibung = beschreibung;
					}
					else if (num7 == (ushort)ProtoDebugMessageType.SspModuleError)
					{
						debugEntry.Typ = (ushort)ProtoDebugMessageType.SspModuleError;
						debugEntry.Richtung = "";
						debugEntry.Funktion = Lang.getById(550) + " " + Lang.getById(552);
						debugEntry.Beschreibung = beschreibung;
					}
					else
					{
						debugEntry.Typ = 0;
						debugEntry.Richtung = "???";
						debugEntry.Beschreibung = Lang.getById(81);
					}
					break;
				}
				break;
			}
			return debugEntry;
		}
		catch (Exception)
		{
			throw;
		}
	}

	private static string getModemStateString(ushort state, ref xmlLang Lang)
	{
		return state switch
		{
			0 => Lang.getById(181), 
			1 => Lang.getById(182), 
			2 => Lang.getById(183), 
			3 => Lang.getById(184), 
			4 => Lang.getById(185), 
			5 => Lang.getById(186), 
			6 => Lang.getById(187), 
			7 => Lang.getById(214), 
			8 => Lang.getById(438), 
			10 => Lang.getById(188), 
			11 => Lang.getById(215), 
			12 => Lang.getById(431), 
			13 => Lang.getById(435), 
			14 => Lang.getById(436), 
			15 => Lang.getById(437), 
			16 => Lang.getById(439), 
			17 => Lang.getById(530), 
			18 => Lang.getById(531), 
			20 => Lang.getById(432), 
			30 => Lang.getById(433), 
			40 => Lang.getById(434), 
			41 => Lang.getById(430), 
			50 => Lang.getById(532), 
			60 => Lang.getById(189), 
			61 => Lang.getById(190), 
			62 => Lang.getById(191), 
			63 => Lang.getById(192), 
			64 => Lang.getById(193), 
			65 => Lang.getById(194), 
			66 => Lang.getById(195), 
			67 => Lang.getById(196), 
			68 => Lang.getById(197), 
			69 => Lang.getById(198), 
			70 => Lang.getById(199), 
			71 => Lang.getById(200), 
			80 => Lang.getById(430), 
			90 => Lang.getById(533), 
			_ => "???", 
		};
	}

	private static string getModemStateString_127(ushort state, ref xmlLang Lang)
	{
		return state switch
		{
			0 => Lang.getById(181), 
			1 => Lang.getById(182), 
			2 => Lang.getById(183), 
			3 => Lang.getById(184), 
			4 => Lang.getById(185), 
			5 => Lang.getById(186), 
			6 => Lang.getById(187), 
			7 => Lang.getById(214), 
			10 => Lang.getById(188), 
			11 => Lang.getById(215), 
			60 => Lang.getById(189), 
			61 => Lang.getById(190), 
			62 => Lang.getById(430), 
			63 => Lang.getById(431), 
			64 => Lang.getById(191), 
			65 => Lang.getById(192), 
			66 => Lang.getById(193), 
			67 => Lang.getById(194), 
			68 => Lang.getById(195), 
			69 => Lang.getById(196), 
			70 => Lang.getById(197), 
			71 => Lang.getById(198), 
			72 => Lang.getById(199), 
			73 => Lang.getById(200), 
			_ => "???", 
		};
	}

	private static string getMBRequestString(ushort nP1, ushort nP2, ushort nP3, byte[] aDatensatz, ushort nOffset, ref xmlLang Lang)
	{
		int num = aDatensatz.Length;
		try
		{
			if (nP1 == (ushort)ProtoDebugMessageP1.RawMode)
			{
				return $"{Lang.getById(70)} {Lang.getById(79)}: {num:0,0} Bytes";
			}
			if (aDatensatz[nOffset] == 250 && nP2 == aDatensatz[nOffset + 4])
			{
				nOffset += 2;
			}
			else if (aDatensatz.Length >= 5 && aDatensatz[nOffset + 2] == 250 && nP2 == aDatensatz[nOffset + 4] && aDatensatz[nOffset] == byte.MaxValue && aDatensatz[nOffset + 1] == 0)
			{
				nOffset += 4;
			}
			ushort num2 = BitConverter.ToUInt16(new byte[2]
			{
				aDatensatz[nOffset + 3],
				aDatensatz[nOffset + 2]
			}, 0);
			num2++;
			ushort num3 = BitConverter.ToUInt16(new byte[2]
			{
				aDatensatz[nOffset + 5],
				aDatensatz[nOffset + 4]
			}, 0);
			switch (nP3)
			{
			case 1:
				return $"Read Coil {Lang.getById(66)}: {nP2}, Coil: {num2}, {Lang.getById(71)}: {(int)aDatensatz[nOffset + 5]}";
			case 3:
				return $"Read Holding {Lang.getById(66)}: {nP2}, HR: {num2}, {Lang.getById(71)}: {(int)aDatensatz[nOffset + 5]}";
			case 5:
				return $"Set Coil {Lang.getById(66)}: {nP2}, Coil {num2} = {(int)aDatensatz[nOffset + 4]}";
			case 6:
				return $"Set Holding {Lang.getById(66)}: {nP2}, HR {num2} = {num3}";
			case 16:
				return $"Write Multiple Holding {Lang.getById(66)}: {nP2}, HR {num2}, {Lang.getById(71)}: {num3}";
			case 65:
			case 66:
				return $"{Lang.getById(67)} {Lang.getById(66)}: {nP2}";
			case 67:
			case 68:
				return $"{Lang.getById(68)} {Lang.getById(66)}: {nP2}";
			case 69:
				return Lang.getById(69);
			case 87:
				return $"{Lang.getById(395)}, {Lang.getById(66)} {nP2}, Nr. {num2}";
			default:
				return $"{Lang.getById(72)} {Lang.getById(73)} {Lang.getById(65)} {nP3}, {Lang.getById(66)}: {nP2}";
			}
		}
		catch (Exception)
		{
			return "???";
		}
	}

	private static string getModemDataString(byte[] data)
	{
		return Encoding.ASCII.GetString(data);
	}

	private static string getMBAnswerString(ushort nP1, ushort nP2, ushort nP3, byte[] aDatensatz, ushort nOffset, ref xmlLang Lang)
	{
		int num = aDatensatz.Length;
		string text = "";
		try
		{
			if (nP1 == (ushort)ProtoDebugMessageP1.RawMode)
			{
				return $"{Lang.getById(70)} {Lang.getById(80)}: {num:0,0} Bytes";
			}
			if (aDatensatz[nOffset] == 250 && nP2 == aDatensatz[nOffset + 2])
			{
				nOffset += 2;
			}
			ushort num2 = aDatensatz[nOffset + 2];
			switch (nP3)
			{
			case 1:
				text = $" ==> {Lang.getById(72)}: Read Coils: {num2} Bytes: {Convert.ToString((aDatensatz[nOffset + 3] >> 4) & 0xF, 2).PadLeft(4, '0')} {Convert.ToString(aDatensatz[nOffset + 3] & 0xF, 2).PadLeft(4, '0')}";
				if (num2 > 1)
				{
					text += " ...";
				}
				return text;
			case 3:
			{
				byte[] value = new byte[2]
				{
					aDatensatz[nOffset + 4],
					aDatensatz[nOffset + 3]
				};
				text = $" ==> {Lang.getById(72)}: Read Holding: {num2} Bytes: {BitConverter.ToUInt16(value, 0):0000}";
				if (num2 > 2)
				{
					text += " ...";
				}
				return text;
			}
			case 5:
				return $" ==> {Lang.getById(72)}: Set Coil - OK";
			case 6:
				return $" ==> {Lang.getById(72)}: Set Holding - OK";
			case 87:
				return $" ==> {Lang.getById(72)}: {Lang.getById(395)} - OK";
			default:
				return $"{Lang.getById(72)} {Lang.getById(73)} {Lang.getById(65)} {nP3}, {Lang.getById(66)}: {nP2}";
			}
		}
		catch (Exception)
		{
			return "???";
		}
	}

	private static string getErrorString(byte ErrorCode, ref xmlLang Lang)
	{
		string text = "";
		return ErrorCode switch
		{
			1 => $" ==> {Lang.getById(57)}: {Lang.getById(74)}", 
			2 => $" ==> {Lang.getById(57)}: {Lang.getById(75)}", 
			3 => $" ==> {Lang.getById(57)}: {Lang.getById(76)}", 
			4 => $" ==> {Lang.getById(57)}: {Lang.getById(83)}", 
			6 => $" ==> {Lang.getById(57)}: {Lang.getById(77)}", 
			8 => $" ==> {Lang.getById(57)}: {Lang.getById(84)}", 
			10 => $" ==> {Lang.getById(57)}: {Lang.getById(85)}", 
			11 => $" ==> {Lang.getById(57)}: {Lang.getById(86)}", 
			_ => $" ==> {Lang.getById(78)} {ErrorCode} {Lang.getById(82)}", 
		};
	}

	private static string getEndpointString(IPAddress ip, ushort p)
	{
		if (ip.Equals(IPAddress.Any) || p.Equals(0))
		{
			return "???";
		}
		return $"{ip.ToString()}:{p.ToString()}";
	}

	private static string getPortString(ushort p)
	{
		if (p.Equals(0))
		{
			return "???";
		}
		return p.ToString();
	}

	public static byte swapBits(byte b)
	{
		byte b2 = 0;
		for (int i = 0; i < 8; i++)
		{
			b2 <<= 1;
			b2 = (byte)(b2 | (b & 1));
			b >>= 1;
		}
		return b2;
	}
}
