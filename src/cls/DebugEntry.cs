namespace GWconfig.cls;

public class DebugEntry
{
	public const int DEBUG_TYP_ERROR_INFO = -11;

	public const int DEBUG_TYP_ERROR = -10;

	public const int DEBUG_TYP_TRIGGER = 100;

	public const int DEBUG_TYP_INFO = 0;

	public const int DEBUG_TYP_UART_OUT = 1;

	public const int DEBUG_TYP_UART_IN = 2;

	public const int DEBUG_TYP_TCP_OUT = 3;

	public const int DEBUG_TYP_TCP_IN = 4;

	public const int DEBUG_TYP_MODEM_STATE = 8;

	public const int DEBUG_TYP_AES_TCP_OUT = 9;

	public const int DEBUG_TYP_AES_TCP_IN = 10;

	public const int DEBUG_TYP_MODEM_INFO = 11;

	public const int DEBUG_TYP_EMAIL_INFO = 12;

	public const int DEBUG_TYP_ADC_MELDUNG = 13;

	public const int DEBUG_TYP_PORTAL_INFO = 14;

	public const int DEBUG_TYP_PORTAL_PUSH = 15;

	public const int DEBUG_TYP_PORTAL_FEHLER = 16;

	public const int DEBUG_TYP_TCP_PORTAL_IN = 17;

	public const int DEBUG_TYP_TCP_PORTAL_OUT = 18;

	public const int DEBUG_TYP_UART_MINIBUS_IN = 19;

	public const int DEBUG_TYP_UART_MINIBUS_OUT = 20;

	public const int DEBUG_TYP_CONTROLLER_PARAMSTATE = 21;

	public const int DEBUG_TYP_CONTROLLER_PARAMCHANGE = 22;

	private int m_nTyp;

	private string m_sNr = "";

	private string m_sTime = "";

	private string m_sDirection = "";

	private string m_sFunction = "";

	private string m_sDescription = "";

	private string m_sData = "";

	public int Typ
	{
		get
		{
			return m_nTyp;
		}
		set
		{
			m_nTyp = value;
		}
	}

	public string Nummer
	{
		get
		{
			return m_sNr;
		}
		set
		{
			m_sNr = value;
		}
	}

	public string Zeit
	{
		get
		{
			return m_sTime;
		}
		set
		{
			m_sTime = value;
		}
	}

	public string Richtung
	{
		get
		{
			return m_sDirection;
		}
		set
		{
			m_sDirection = value;
		}
	}

	public string Funktion
	{
		get
		{
			return m_sFunction;
		}
		set
		{
			m_sFunction = value;
		}
	}

	public string Beschreibung
	{
		get
		{
			return m_sDescription;
		}
		set
		{
			m_sDescription = value;
		}
	}

	public string Daten
	{
		get
		{
			return m_sData;
		}
		set
		{
			m_sData = value;
		}
	}
}
