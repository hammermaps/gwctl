namespace GWconfig.cls;

public class UartModus
{
	public const bool UART_MODE_DATA_7 = false;

	public const bool UART_MODE_DATA_8 = true;

	public const byte UART_MODE_PARITY_NONE = 0;

	public const byte UART_MODE_PARITY_EVEN = 1;

	public const byte UART_MODE_PARITY_ODD = 2;

	public const byte UART_MODE_STOPPBIT_1 = 1;

	public const byte UART_MODE_STOPPBIT_2 = 2;

	public const byte UART_MODE_STOPPBIT_1_5 = 3;

	private bool m_Daten;

	private byte m_Partitaet;

	private byte m_Stopbit;

	public bool Datenbits
	{
		get
		{
			return m_Daten;
		}
		set
		{
			m_Daten = value;
		}
	}

	public byte Paritaet
	{
		get
		{
			return m_Partitaet;
		}
		set
		{
			m_Partitaet = value;
		}
	}

	public byte Stoppbits
	{
		get
		{
			return m_Stopbit;
		}
		set
		{
			m_Stopbit = value;
		}
	}

	public int Index
	{
		get
		{
			switch (Paritaet)
			{
			case 1:
				if (Stoppbits == 2)
				{
					return 3;
				}
				return 2;
			case 2:
				if (Stoppbits == 2)
				{
					return 5;
				}
				return 4;
			default:
				if (Stoppbits == 2)
				{
					return 1;
				}
				return 0;
			}
		}
		set
		{
			switch (value)
			{
			case 1:
				Datenbits = true;
				Paritaet = 0;
				Stoppbits = 2;
				break;
			case 2:
				Datenbits = true;
				Paritaet = 1;
				Stoppbits = 1;
				break;
			case 3:
				Datenbits = true;
				Paritaet = 1;
				Stoppbits = 2;
				break;
			case 4:
				Datenbits = true;
				Paritaet = 2;
				Stoppbits = 1;
				break;
			case 5:
				Datenbits = true;
				Paritaet = 2;
				Stoppbits = 2;
				break;
			default:
				Datenbits = true;
				Paritaet = 0;
				Stoppbits = 1;
				break;
			}
		}
	}

	public UartModus(byte flags)
	{
		if ((flags & 1) != 0)
		{
			m_Daten = true;
		}
		else
		{
			m_Daten = false;
		}
		m_Partitaet = (byte)((flags >> 1) & 3);
		m_Stopbit = (byte)((flags >> 3) & 3);
	}

	public byte getByte()
	{
		byte b = 0;
		if (m_Daten)
		{
			b |= 1;
		}
		b = (byte)(b | (m_Partitaet << 1));
		return (byte)(b | (m_Stopbit << 3));
	}

	public static string[] getIndexStrings()
	{
		return new string[6] { "8N1", "8N2", "8E1", "8E2", "8O1", "8O2" };
	}
}
