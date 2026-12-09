using System.Collections.Generic;

namespace GWconfig.cls;

public class DeviceListeShort
{
	private List<string[]> mDeviceList = new List<string[]>();

	public List<string[]> Devices => mDeviceList;

	public void Add(string ip, string port, string name)
	{
		Add(new string[3] { ip, port, name });
	}

	public void Add(string[] strList, string curIP)
	{
		Add(new string[4]
		{
			strList[0],
			strList[1],
			strList[2],
			curIP
		});
	}

	public void Add(string[] strList)
	{
		int num = Find(strList[0], strList[1]);
		if (num < 0)
		{
			mDeviceList.Add(strList);
		}
		else
		{
			mDeviceList[num] = strList;
		}
	}

	public void Delete(int index)
	{
		if (index >= 0)
		{
			mDeviceList.Remove(mDeviceList[index]);
		}
	}

	public void Clear()
	{
		mDeviceList.Clear();
	}

	public int Find(string adr, string port)
	{
		for (int num = mDeviceList.Count - 1; num > -1; num--)
		{
			if (mDeviceList[num][0].Equals(adr) && mDeviceList[num][1].Equals(port))
			{
				return num;
			}
			if (mDeviceList[num].Length > 3 && mDeviceList[num][3].Equals(adr) && mDeviceList[num][1].Equals(port))
			{
				return num;
			}
		}
		return -1;
	}
}
