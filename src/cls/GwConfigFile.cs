using System;
using System.IO;
using System.Linq;

namespace GWconfig.cls;

internal class GwConfigFile
{
	private byte[] m_header;

	private byte[] m_data;

	private string m_fullpath;

	private bool m_isCrypted;

	private bool m_hashedKey;

	private byte m_padsize;

	public byte[] Nutzdaten
	{
		get
		{
			if (m_header[4] >= 52)
			{
				return m_header.Concat(m_data).Concat(new byte[1] { m_padsize }).Concat(new byte[1] { 85 })
					.ToArray();
			}
			return m_header.Concat(m_data).Concat(new byte[1] { 85 }).ToArray();
		}
		set
		{
			m_header = value.Take(12).ToArray();
			if (m_header[4] >= 52)
			{
				m_data = value.Skip(12).Take(value.Length - 14).ToArray();
				m_padsize = value[value.Length - 2];
				m_hashedKey = true;
			}
			else
			{
				m_data = value.Skip(12).Take(value.Length - 13).ToArray();
			}
			if (m_header[4] == 49 || m_header[4] == 50 || m_header[4] == 52 || m_header[4] == 55)
			{
				m_isCrypted = true;
			}
		}
	}

	public string Dateipfad
	{
		set
		{
			m_fullpath = value;
		}
	}

	public bool IsCrypted => m_isCrypted;

	public bool IsHashedPassword => m_hashedKey;

	public GwConfigFile(string fullpath, byte[] data)
	{
		m_fullpath = fullpath;
		Nutzdaten = data;
	}

	public GwConfigFile(string fullpath)
	{
		m_fullpath = fullpath;
	}

	public bool save()
	{
		byte b = 0;
		if (m_isCrypted)
		{
			b |= 1;
		}
		if (m_hashedKey)
		{
			b |= 2;
		}
		try
		{
			FileStream fileStream = new FileStream(m_fullpath, FileMode.Create, FileAccess.Write);
			fileStream.WriteByte(1);
			fileStream.WriteByte(b);
			fileStream.WriteByte(m_padsize);
			fileStream.Write(m_header, 0, m_header.Length);
			fileStream.Write(m_data, 0, m_data.Length);
			fileStream.WriteByte(85);
			fileStream.Close();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public bool load()
	{
		try
		{
			FileStream fileStream = new FileStream(m_fullpath, FileMode.Open, FileAccess.Read);
			switch ((byte)fileStream.ReadByte())
			{
			case 0:
				if (((byte)fileStream.ReadByte() & 1) != 0)
				{
					m_isCrypted = true;
				}
				else
				{
					m_isCrypted = false;
				}
				m_header = new byte[12];
				m_data = new byte[fileStream.Length - m_header.Length - 3];
				fileStream.ReadExactly(m_header);
				fileStream.ReadExactly(m_data);
				break;
			case 1:
			{
				byte b = (byte)fileStream.ReadByte();
				if ((b & 1) != 0)
				{
					m_isCrypted = true;
				}
				else
				{
					m_isCrypted = false;
				}
				if ((b & 2) != 0)
				{
					m_hashedKey = true;
				}
				else
				{
					m_hashedKey = false;
				}
				m_padsize = (byte)fileStream.ReadByte();
				m_header = new byte[12];
				m_data = new byte[fileStream.Length - m_header.Length - 4];
				fileStream.ReadExactly(m_header);
				fileStream.ReadExactly(m_data);
				break;
			}
			default:
				return false;
			}
			fileStream.Close();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
