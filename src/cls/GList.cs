using System.Collections.Generic;

namespace GWconfig.cls;

public class GList : List<Device>
{
	private int m_sortBy;

	private bool m_reverse;

	public int SortBy
	{
		set
		{
			if (m_sortBy != value)
			{
				m_reverse = false;
			}
			m_sortBy = value;
		}
	}

	public int Add(geraet g)
	{
		return Add(new Device(g));
	}

	public new int Add(Device d)
	{
		d.ConfigurationOld.isErreichbar = true;
		for (int i = 0; i < Count; i++)
		{
			if (d.MACAddress.Equals(base[i].MACAddress))
			{
				base[i].Refresh(d);
				return 1;
			}
		}
		base.Add(d);
		return 2;
	}

	public void setAllUnreached()
	{
		for (int i = 0; i < Count; i++)
		{
			base[i].ConfigurationOld.isErreichbar = false;
		}
	}

	public int getIndexByMac(PhysicalAddressExt mac)
	{
		for (int i = 0; i < Count; i++)
		{
			if (base[i].MACAddress.Equals(mac))
			{
				return i;
			}
		}
		return -1;
	}

	public Device getGeraetByMac(PhysicalAddressExt mac)
	{
		for (int i = 0; i < Count; i++)
		{
			if (base[i].MACAddress.Equals(mac))
			{
				return base[i];
			}
		}
		return null;
	}

	public void sortieren(int sortBy)
	{
		m_sortBy = sortBy;
		sortieren();
	}

	public void sortieren()
	{
		Sort(comp);
		m_reverse = !m_reverse;
	}

	private int comp(Device x, Device y)
	{
		int num = 0;
		int num2 = m_sortBy;
		bool flag = false;
		while (true)
		{
			switch (num2)
			{
			case 1:
				num = x.ConfigurationOld.Name.CompareTo(y.ConfigurationOld.Name);
				if (!flag || num != 0)
				{
					break;
				}
				goto case 2;
			case 2:
			{
				byte[] addressBytes = x.ConfigurationOld.IPAdresse.GetAddressBytes();
				byte[] addressBytes2 = y.ConfigurationOld.IPAdresse.GetAddressBytes();
				for (int i = 0; i < addressBytes.Length; i++)
				{
					if (addressBytes[i] < addressBytes2[i])
					{
						num = -1;
						break;
					}
					if (addressBytes[i] > addressBytes2[i])
					{
						num = 1;
						break;
					}
				}
				if (!flag || num != 0)
				{
					break;
				}
				goto case 3;
			}
			case 3:
				num = x.ConfigurationOld.Modell.CompareTo(y.ConfigurationOld.Modell);
				if (!flag || num != 0)
				{
					break;
				}
				goto case 4;
			case 4:
				num = x.ConfigurationOld.Firmware.CompareTo(y.ConfigurationOld.Firmware);
				if (!flag || num != 0)
				{
					break;
				}
				goto case 5;
			case 5:
				num = x.ConfigurationOld.Seriennummer.CompareTo(y.ConfigurationOld.Seriennummer);
				if (!flag || num != 0)
				{
					break;
				}
				goto case 6;
			case 6:
				num = x.CurrentConnectionCount.CompareTo(y.CurrentConnectionCount);
				if (!flag || num != 0)
				{
					break;
				}
				goto default;
			default:
				num = x.MACAddress.CompareTo(y.MACAddress);
				break;
			}
			if (x.MACAddress.Equals(y.MACAddress) || flag || num != 0)
			{
				break;
			}
			num2 = 1;
			flag = true;
		}
		if (m_reverse)
		{
			num *= -1;
		}
		return num;
	}
}
