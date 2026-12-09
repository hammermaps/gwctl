namespace GWconfig.cls;

public class NachrichtBedingung
{
	private byte m_SmsTextNr;

	private byte m_EmailTextNr;

	private byte m_Sonderbedinung;

	private bool m_Verzoegert;

	public byte SmsTextNr
	{
		get
		{
			return m_SmsTextNr;
		}
		set
		{
			m_SmsTextNr = value;
		}
	}

	public byte EmailTextNr
	{
		get
		{
			return m_EmailTextNr;
		}
		set
		{
			m_EmailTextNr = value;
		}
	}

	public byte Sonderbedinung
	{
		get
		{
			return m_Sonderbedinung;
		}
		set
		{
			m_Sonderbedinung = value;
		}
	}

	public bool Verzoegert
	{
		get
		{
			return m_Verzoegert;
		}
		set
		{
			m_Verzoegert = value;
		}
	}

	public NachrichtBedingung(byte flags)
	{
		m_SmsTextNr = (byte)(flags & 3);
		m_EmailTextNr = (byte)((flags >> 2) & 3);
		m_Sonderbedinung = (byte)((flags >> 4) & 3);
		if (((flags >> 6) & 1) != 0)
		{
			m_Verzoegert = true;
		}
		else
		{
			m_Verzoegert = false;
		}
	}

	public byte getByte()
	{
		byte b = 0;
		b = m_SmsTextNr;
		b = (byte)(b | (m_EmailTextNr << 2));
		b = (byte)(b | (m_Sonderbedinung << 4));
		if (m_Verzoegert)
		{
			b |= 0x40;
		}
		return b;
	}
}
