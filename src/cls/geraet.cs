using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using GWconfig.comm;

namespace GWconfig.cls;

public class geraet : GatewayConfiguration
{
	public enum SignalMessureStatusTyp
	{
		FS_ERROR_UNKNOWN = -100,
		FS_ERROR_SIMCARD = -2,
		FS_ERROR_GPRS_DISABLED = -1,
		FS_READY = 0,
		FS_WAIT_MESSURMENT = 1,
		FS_MESSURE = 2
	}

	public const string DEFAULT_AES_PASSPHRASE = "Kundendienst";

	public const byte MAX_RTU_TO_TCP_DOMAINS = 5;

	public const byte MAX_RTU_TO_TCP_IPS = 55;

	public const byte MAX_RTU_TO_TCP_STATIONS = 60;

	public const ushort SIGNAL_QUALITY_UNKNOWN = 99;

	public const string PasswortUnsetString = "****";

	private IPAddress m_ip;

	private ushort m_port;

	private IPAddress m_ip_stat;

	private string m_sName;

	private ushort m_nSeriennummer;

	private ushort m_nModellnummer;

	private ushort m_nHWversion;

	private ushort m_nFirmware;

	private IPAddress m_Subnetmaske;

	private IPAddress m_Gateway;

	private IPAddress m_DnsServerAdr;

	private bool m_bStatIP;

	private bool m_bDHCPServ;

	private IPAddress m_DHCPStartAdr;

	private uint m_nBautrate;

	private UartModus m_Modus232;

	private uint m_nBautrate485;

	private UartModus m_Modus485;

	private ushort m_nTimeout;

	private bool m_bModbusScan;

	private ushort m_nReglerSchluesselzahl;

	private bool m_bRS485Scan;

	private ushort m_nStationsadresse;

	private ushort m_nModbusTcpPort;

	private ushort m_ModbusTCPIdleTimeout;

	private bool m_isModbusTurboDisabled;

	private bool m_bFrames;

	private bool m_bTTL_aktiv;

	private bool m_bMbZeitBroadcast;

	private IPAddress m_GprsCurIp;

	private bool m_bGprsEnable;

	private string m_sGprsApn;

	private string m_sGprsBenutzername;

	private string m_sGprsPasswort;

	private IPAddress m_GprsDns;

	private IPAddress m_GprsDns2;

	private string m_sGprsSimPin;

	private bool m_bUpdateOnGprs;

	private bool m_bRoamingEnabled;

	private bool m_bGPRSNoForceConnect;

	private byte m_Signalqualitaet;

	private bool m_isSignalmessungAktiv;

	private SignalMessureStatusTyp m_SignalMessureStatus;

	private byte m_minCSQ;

	private bool m_bAE_10V;

	private short m_nAnalogSchwellwert;

	private short m_nAnalogHysterese;

	private bool m_bAnalogWirkrichtung;

	private bool m_AAusePWM;

	private bool m_AAisStatic;

	private bool m_AAisOffline;

	private bool m_AAisInverse;

	private ushort m_AAInput;

	private string m_sDynDNSUser;

	private string m_sDynDNSPasswort;

	private string m_sDynDNSDomain;

	private string m_sDynDNSServer;

	private string m_sNtpServer;

	private ushort m_nNtpZyklus;

	private TimeSpan m_NtpUtcOffset;

	private bool m_bNtpAutoSommerzeit;

	private bool m_bHttpAkiv;

	private bool m_bFtpAktiv;

	private ushort[] m_nWMZAdr;

	private ushort[] m_nWMZTyp;

	private ushort[] m_nWMZModus;

	private ushort m_nWMZIntervall;

	private string m_sSmtpServerAdr;

	private ushort m_nSmtpServerPort;

	private string m_sSmtpBenutzer;

	private string m_sSmtpPasswort;

	private string m_sSmtpFromMail;

	private string m_sSmtpToMail;

	private BitArray[] m_bBenachrichtigungsTrigger;

	private string[] m_sBenachrichtigungstext;

	private NachrichtBedinungList m_Sendebedingungen;

	private string m_sSmsTo;

	private byte m_nMaxMeldungenProTag;

	private bool m_bSmtpSamsonDefault;

	private bool m_TCPtoRTUEnabled;

	private List<TCPtoRTU_HostnameBlock> m_TCPtoRTU_Hosts;

	private List<TCPtoRTU_IPBlock> m_TCPtoRTU_IPs;

	private List<TCPtoRTU_StationBlock> m_TCPtoRTU_Stationen;

	private ushort m_TCPtoRTU_Timeout;

	private byte m_TCPtoRTU_MaxRetry;

	private string m_sAesModbusPassword;

	private byte[] m_AesModbusInitKey;

	private bool m_bAesModbusExklusiv;

	private bool m_isPortalEnabled;

	private ushort[] m_PortalPushIntervalls;

	private string[] m_PortalDomains;

	private ushort[] m_PortalPorts;

	private ushort m_PortalKeepAliveIntervall;

	private string[] m_sPasswords;

	private byte[] mPasswordHash;

	private string[] m_sBenutzernamen = new string[4] { "User", "Service", "Admin", "Expert" };

	private string m_sCurBenutzername = "";

	private string m_sCurPassword = "";

	private string mCurDomain = "";

	private ushort mCurFtpPort;

	private byte mProtokollVersion;

	private string m_Status = "";

	private bool m_DebugTrigger;

	private uint m_DebugTrackingNr;

	private bool m_reachable;

	private bool m_fromScan;

	private bool m_isLocal;

	private bool m_isTcpAktivated;

	private DeviceTcpSession m_TcpSession;

	public bool IsIncreasedInterferenceResistance { get; set; }

	public bool IsAPN2Activ { get; set; }

	public bool IsPortalPasswordLoginOnly { get; set; }

	public bool IsForceUDPLogin { get; set; }

	public IPAddress IPAdresse
	{
		get
		{
			return m_ip;
		}
		set
		{
			m_ip = value;
		}
	}

	public ushort PortNummer
	{
		get
		{
			if (m_port == 0)
			{
				return 4801;
			}
			return m_port;
		}
		set
		{
			m_port = value;
		}
	}

	public IPAddress IPAdresseStat
	{
		get
		{
			if (Modell.Equals(5013))
			{
				return IPAdresse;
			}
			return m_ip_stat;
		}
		set
		{
			if (Modell.Equals(5013))
			{
				IPAdresse = value;
			}
			else
			{
				m_ip_stat = value;
			}
		}
	}

	public string Name
	{
		get
		{
			return m_sName;
		}
		set
		{
			m_sName = value;
		}
	}

	public ushort Modell
	{
		get
		{
			return m_nModellnummer;
		}
		set
		{
			m_nModellnummer = value;
		}
	}

	public ushort Firmware
	{
		get
		{
			if (m_nFirmware > 10000)
			{
				m_nFirmware /= 100;
			}
			return m_nFirmware;
		}
		set
		{
			m_nFirmware = value;
		}
	}

	public string FirmwareString
	{
		get
		{
			float num = (float)(int)Firmware / 100f;
			if (Modell.Equals(5014) && num > 100f)
			{
				num /= 100f;
			}
			return num.ToString("0.00");
		}
	}

	public ushort HWversion
	{
		get
		{
			return m_nHWversion;
		}
		set
		{
			m_nHWversion = value;
		}
	}

	public ushort Seriennummer
	{
		get
		{
			return m_nSeriennummer;
		}
		set
		{
			m_nSeriennummer = value;
		}
	}

	public IPAddress Subnetmaske
	{
		get
		{
			return m_Subnetmaske;
		}
		set
		{
			if (checkSubnet(value))
			{
				m_Subnetmaske = value;
				return;
			}
			throw new FormatException("Subnetzmaske entspricht keiner gültigen Bit-Maske");
		}
	}

	public IPAddress Gateway
	{
		get
		{
			return m_Gateway;
		}
		set
		{
			m_Gateway = value;
		}
	}

	public IPAddress DnsServerAdr
	{
		get
		{
			return m_DnsServerAdr;
		}
		set
		{
			m_DnsServerAdr = value;
		}
	}

	public uint Bautrate
	{
		get
		{
			return m_nBautrate;
		}
		set
		{
			m_nBautrate = value;
		}
	}

	public UartModus Modus232
	{
		get
		{
			return m_Modus232;
		}
		set
		{
			m_Modus232 = value;
		}
	}

	public uint Bautrate485
	{
		get
		{
			return m_nBautrate485;
		}
		set
		{
			m_nBautrate485 = value;
		}
	}

	public UartModus Modus485
	{
		get
		{
			return m_Modus485;
		}
		set
		{
			m_Modus485 = value;
		}
	}

	public ushort Timeout
	{
		get
		{
			return m_nTimeout;
		}
		set
		{
			m_nTimeout = value;
		}
	}

	public bool ModbusScan
	{
		get
		{
			return m_bModbusScan;
		}
		set
		{
			m_bModbusScan = value;
		}
	}

	public ushort ReglerSchluesselzahl
	{
		get
		{
			return m_nReglerSchluesselzahl;
		}
		set
		{
			m_nReglerSchluesselzahl = value;
		}
	}

	public bool RS485Scan
	{
		get
		{
			return m_bRS485Scan;
		}
		set
		{
			m_bRS485Scan = value;
		}
	}

	public bool Frames
	{
		get
		{
			return m_bFrames;
		}
		set
		{
			m_bFrames = value;
		}
	}

	public bool TTLAktiv
	{
		get
		{
			return m_bTTL_aktiv;
		}
		set
		{
			m_bTTL_aktiv = value;
		}
	}

	public bool MbZeitBroadcast
	{
		get
		{
			return m_bMbZeitBroadcast;
		}
		set
		{
			m_bMbZeitBroadcast = value;
		}
	}

	public bool StaticIP
	{
		get
		{
			return m_bStatIP;
		}
		set
		{
			m_bStatIP = value;
		}
	}

	public bool asDHCPServer
	{
		get
		{
			return m_bDHCPServ;
		}
		set
		{
			m_bDHCPServ = value;
		}
	}

	public IPAddress DHCPStartAdr
	{
		get
		{
			return m_DHCPStartAdr;
		}
		set
		{
			m_DHCPStartAdr = value;
		}
	}

	public IPAddress GprsCurIp
	{
		get
		{
			return m_GprsCurIp;
		}
		set
		{
			m_GprsCurIp = value;
		}
	}

	public bool GprsEnabled
	{
		get
		{
			return m_bGprsEnable;
		}
		set
		{
			m_bGprsEnable = value;
		}
	}

	public string GprsSimPin
	{
		get
		{
			return m_sGprsSimPin;
		}
		set
		{
			m_sGprsSimPin = value;
		}
	}

	public string GprsApn
	{
		get
		{
			return m_sGprsApn;
		}
		set
		{
			m_sGprsApn = value;
		}
	}

	public string GprsBenutzername
	{
		get
		{
			return m_sGprsBenutzername;
		}
		set
		{
			m_sGprsBenutzername = value;
		}
	}

	public string GprsPasswort
	{
		get
		{
			return m_sGprsPasswort;
		}
		set
		{
			m_sGprsPasswort = value;
		}
	}

	public IPAddress GprsDns
	{
		get
		{
			return m_GprsDns;
		}
		set
		{
			m_GprsDns = value;
		}
	}

	public IPAddress GprsDns2
	{
		get
		{
			return m_GprsDns2;
		}
		set
		{
			m_GprsDns2 = value;
		}
	}

	public byte Signalqualitaet
	{
		get
		{
			return m_Signalqualitaet;
		}
		set
		{
			m_Signalqualitaet = value;
		}
	}

	public short SignalqualitaetDbm
	{
		get
		{
			if (m_Signalqualitaet == 99)
			{
				return 0;
			}
			return (short)(-113 + m_Signalqualitaet * 2);
		}
	}

	public bool IsSignalmessungAktiv
	{
		get
		{
			return m_isSignalmessungAktiv;
		}
		set
		{
			m_isSignalmessungAktiv = value;
		}
	}

	public byte SignalstaerkeMinimum
	{
		get
		{
			return m_minCSQ;
		}
		set
		{
			m_minCSQ = value;
		}
	}

	public SignalMessureStatusTyp SignalMessureStatus
	{
		get
		{
			return m_SignalMessureStatus;
		}
		set
		{
			m_SignalMessureStatus = value;
		}
	}

	public bool UpdateOverGprs
	{
		get
		{
			return m_bUpdateOnGprs;
		}
		set
		{
			m_bUpdateOnGprs = value;
		}
	}

	public bool RoamingEnabled
	{
		get
		{
			return m_bRoamingEnabled;
		}
		set
		{
			m_bRoamingEnabled = value;
		}
	}

	public bool GPRSNoForceConnect
	{
		get
		{
			return m_bGPRSNoForceConnect;
		}
		set
		{
			m_bGPRSNoForceConnect = value;
		}
	}

	public ushort Stationsadresse
	{
		get
		{
			return m_nStationsadresse;
		}
		set
		{
			m_nStationsadresse = value;
		}
	}

	public ushort ModbusIdleTimeout
	{
		get
		{
			return m_ModbusTCPIdleTimeout;
		}
		set
		{
			m_ModbusTCPIdleTimeout = value;
		}
	}

	public bool isModbusTurboDisabled
	{
		get
		{
			return m_isModbusTurboDisabled;
		}
		set
		{
			m_isModbusTurboDisabled = value;
		}
	}

	public ushort ModbusTcpPort
	{
		get
		{
			return m_nModbusTcpPort;
		}
		set
		{
			m_nModbusTcpPort = value;
		}
	}

	public bool AE_10Volt
	{
		get
		{
			return m_bAE_10V;
		}
		set
		{
			m_bAE_10V = value;
		}
	}

	public double AnalogSchwellwert
	{
		get
		{
			if (m_bAE_10V)
			{
				return (double)m_nAnalogSchwellwert / 100.0;
			}
			return (double)m_nAnalogSchwellwert / 10.0;
		}
		set
		{
			if (m_bAE_10V)
			{
				m_nAnalogSchwellwert = Convert.ToInt16(value * 100.0);
			}
			else
			{
				m_nAnalogSchwellwert = Convert.ToInt16(value * 10.0);
			}
		}
	}

	public short AnalogSchwellwertRaw
	{
		get
		{
			return m_nAnalogSchwellwert;
		}
		set
		{
			m_nAnalogSchwellwert = value;
		}
	}

	public double AnalogHysterese
	{
		get
		{
			if (m_bAE_10V)
			{
				return (double)m_nAnalogHysterese / 100.0;
			}
			return (double)m_nAnalogHysterese / 10.0;
		}
		set
		{
			if (m_bAE_10V)
			{
				m_nAnalogHysterese = Convert.ToInt16(value * 100.0);
			}
			else
			{
				m_nAnalogHysterese = Convert.ToInt16(value * 10.0);
			}
		}
	}

	public short AnalogHystereseRaw
	{
		get
		{
			return m_nAnalogHysterese;
		}
		set
		{
			m_nAnalogHysterese = value;
		}
	}

	public bool AnalogWirkrichtung
	{
		get
		{
			return m_bAnalogWirkrichtung;
		}
		set
		{
			m_bAnalogWirkrichtung = value;
		}
	}

	public bool AnalogausgangUsePWM
	{
		get
		{
			return m_AAusePWM;
		}
		set
		{
			m_AAusePWM = value;
		}
	}

	public bool AnalogausgangIsStatic
	{
		get
		{
			return m_AAisStatic;
		}
		set
		{
			m_AAisStatic = value;
		}
	}

	public bool AnalogausgangIsOffline
	{
		get
		{
			return m_AAisOffline;
		}
		set
		{
			m_AAisOffline = value;
		}
	}

	public bool AnalogausgangIsInverse
	{
		get
		{
			return m_AAisInverse;
		}
		set
		{
			m_AAisInverse = value;
		}
	}

	public ushort AnalogausgangInputValue
	{
		get
		{
			return m_AAInput;
		}
		set
		{
			m_AAInput = value;
		}
	}

	public string DynDNSBenutzername
	{
		get
		{
			return m_sDynDNSUser;
		}
		set
		{
			m_sDynDNSUser = value;
		}
	}

	public string DynDNSPasswort
	{
		get
		{
			return m_sDynDNSPasswort;
		}
		set
		{
			m_sDynDNSPasswort = value;
		}
	}

	public string DynDNSDomain
	{
		get
		{
			return m_sDynDNSDomain;
		}
		set
		{
			m_sDynDNSDomain = value;
		}
	}

	public string DynDNSServer
	{
		get
		{
			return m_sDynDNSServer;
		}
		set
		{
			m_sDynDNSServer = value;
		}
	}

	public string NtpServer
	{
		get
		{
			return m_sNtpServer;
		}
		set
		{
			m_sNtpServer = value;
		}
	}

	public ushort NtpZyklus
	{
		get
		{
			return m_nNtpZyklus;
		}
		set
		{
			m_nNtpZyklus = value;
		}
	}

	public TimeSpan NtpUtcOffset
	{
		get
		{
			return m_NtpUtcOffset;
		}
		set
		{
			m_NtpUtcOffset = value;
		}
	}

	public bool NtpAutoSommerzeit
	{
		get
		{
			return m_bNtpAutoSommerzeit;
		}
		set
		{
			m_bNtpAutoSommerzeit = value;
		}
	}

	public bool HttpAktiv
	{
		get
		{
			return m_bHttpAkiv;
		}
		set
		{
			m_bHttpAkiv = value;
		}
	}

	public bool FtpAktiv
	{
		get
		{
			return m_bFtpAktiv;
		}
		set
		{
			m_bFtpAktiv = value;
		}
	}

	public ushort[] WmzAdr
	{
		get
		{
			return m_nWMZAdr;
		}
		set
		{
			m_nWMZAdr = value;
		}
	}

	public ushort[] WmzTyp
	{
		get
		{
			return m_nWMZTyp;
		}
		set
		{
			m_nWMZTyp = value;
		}
	}

	public ushort[] WmzModus
	{
		get
		{
			return m_nWMZModus;
		}
		set
		{
			m_nWMZModus = value;
		}
	}

	public ushort WmzIntervall
	{
		get
		{
			return m_nWMZIntervall;
		}
		set
		{
			m_nWMZIntervall = value;
		}
	}

	public string SmtpServAdresse
	{
		get
		{
			return m_sSmtpServerAdr;
		}
		set
		{
			m_sSmtpServerAdr = value;
		}
	}

	public ushort SmtpServPort
	{
		get
		{
			return m_nSmtpServerPort;
		}
		set
		{
			m_nSmtpServerPort = value;
		}
	}

	public string SmtpServBenutzer
	{
		get
		{
			return m_sSmtpBenutzer;
		}
		set
		{
			m_sSmtpBenutzer = value;
		}
	}

	public string SmtpServPasswort
	{
		get
		{
			if (m_sSmtpPasswort == null || m_sSmtpPasswort.Equals(string.Empty))
			{
				return "****";
			}
			return m_sSmtpPasswort;
		}
		set
		{
			m_sSmtpPasswort = value;
		}
	}

	public string SmtpFromMail
	{
		get
		{
			return m_sSmtpFromMail;
		}
		set
		{
			m_sSmtpFromMail = value;
		}
	}

	public string SmtpToMail
	{
		get
		{
			return m_sSmtpToMail;
		}
		set
		{
			m_sSmtpToMail = value;
		}
	}

	public string[] Benachrichtigungstexte
	{
		get
		{
			return m_sBenachrichtigungstext;
		}
		set
		{
			m_sBenachrichtigungstext = value;
		}
	}

	public string SMStoNummer
	{
		get
		{
			return m_sSmsTo;
		}
		set
		{
			m_sSmsTo = value;
		}
	}

	public byte MaxMeldungProTag
	{
		get
		{
			return m_nMaxMeldungenProTag;
		}
		set
		{
			m_nMaxMeldungenProTag = value;
		}
	}

	public bool SmtpSamsonDefault
	{
		get
		{
			return m_bSmtpSamsonDefault;
		}
		set
		{
			m_bSmtpSamsonDefault = value;
		}
	}

	public bool TCPtoRTU_Enabled
	{
		get
		{
			return m_TCPtoRTUEnabled;
		}
		set
		{
			m_TCPtoRTUEnabled = value;
		}
	}

	public List<TCPtoRTU_HostnameBlock> TCPtoRTU_Hosts
	{
		get
		{
			return m_TCPtoRTU_Hosts;
		}
		set
		{
			m_TCPtoRTU_Hosts = value;
		}
	}

	public List<TCPtoRTU_IPBlock> TCPtoRTU_IPs
	{
		get
		{
			return m_TCPtoRTU_IPs;
		}
		set
		{
			m_TCPtoRTU_IPs = value;
		}
	}

	public List<TCPtoRTU_StationBlock> TCPtoRTU_Stationen
	{
		get
		{
			return m_TCPtoRTU_Stationen;
		}
		set
		{
			m_TCPtoRTU_Stationen = value;
		}
	}

	public ushort TCPtoRTU_Timeout
	{
		get
		{
			return m_TCPtoRTU_Timeout;
		}
		set
		{
			m_TCPtoRTU_Timeout = value;
		}
	}

	public byte TCPtoRTU_MaxRetry
	{
		get
		{
			return m_TCPtoRTU_MaxRetry;
		}
		set
		{
			m_TCPtoRTU_MaxRetry = value;
		}
	}

	public BitArray[] BenachrichtigungsTrigger
	{
		get
		{
			return m_bBenachrichtigungsTrigger;
		}
		set
		{
			m_bBenachrichtigungsTrigger = value;
		}
	}

	public NachrichtBedinungList Sendebedingungen
	{
		get
		{
			return m_Sendebedingungen;
		}
		set
		{
			m_Sendebedingungen = value;
		}
	}

	public ushort[] PortalPushIntervalls
	{
		get
		{
			return m_PortalPushIntervalls;
		}
		set
		{
			m_PortalPushIntervalls = value;
		}
	}

	public bool isPortalEnabled
	{
		get
		{
			return m_isPortalEnabled;
		}
		set
		{
			m_isPortalEnabled = value;
		}
	}

	public string[] PortalDomains
	{
		get
		{
			return m_PortalDomains;
		}
		set
		{
			m_PortalDomains = value;
		}
	}

	public ushort[] PortalPorts
	{
		get
		{
			return m_PortalPorts;
		}
		set
		{
			m_PortalPorts = value;
		}
	}

	public ushort PortalKeepAliveIntervall
	{
		get
		{
			return m_PortalKeepAliveIntervall;
		}
		set
		{
			m_PortalKeepAliveIntervall = value;
		}
	}

	public string AesPassword
	{
		get
		{
			return m_sAesModbusPassword;
		}
		set
		{
			m_sAesModbusPassword = value;
		}
	}

	public byte[] AesInitKey
	{
		get
		{
			if (AesPassword != null && AesPassword != string.Empty)
			{
				return CryptoHelper.SHA256GetHash(AesPassword);
			}
			return m_AesModbusInitKey;
		}
		set
		{
			m_AesModbusInitKey = value;
		}
	}

	public bool isAesModbusExklusiv
	{
		get
		{
			return m_bAesModbusExklusiv;
		}
		set
		{
			m_bAesModbusExklusiv = value;
		}
	}

	public byte[] PasswordHash
	{
		get
		{
			return mPasswordHash;
		}
		set
		{
			mPasswordHash = value;
		}
	}

	public string[] Passwords
	{
		get
		{
			return m_sPasswords;
		}
		set
		{
			m_sPasswords = value;
			if (value.Length > 2 && value[2] != null)
			{
				mPasswordHash = CryptoHelper.SHA256GetHash(value[2]);
			}
		}
	}

	public string[] Benutzernamen
	{
		get
		{
			return m_sBenutzernamen;
		}
		set
		{
			m_sBenutzernamen = value;
		}
	}

	public string CurBenutzername
	{
		get
		{
			return m_sCurBenutzername;
		}
		set
		{
			m_sCurBenutzername = value;
		}
	}

	public string CurPasswort
	{
		get
		{
			return m_sCurPassword;
		}
		set
		{
			m_sCurPassword = value;
		}
	}

	public string CurDomain
	{
		get
		{
			return mCurDomain;
		}
		set
		{
			mCurDomain = value;
		}
	}

	public ushort CurFtpPort
	{
		get
		{
			return mCurFtpPort;
		}
		set
		{
			mCurFtpPort = value;
		}
	}

	public byte ProtokollVersion
	{
		get
		{
			return mProtokollVersion;
		}
		set
		{
			mProtokollVersion = value;
		}
	}

	public string Status
	{
		get
		{
			return m_Status;
		}
		set
		{
			m_Status = value;
		}
	}

	public bool isErreichbar
	{
		get
		{
			return m_reachable;
		}
		set
		{
			m_reachable = value;
		}
	}

	public bool isLokal
	{
		get
		{
			return m_isLocal;
		}
		set
		{
			m_isLocal = value;
			if (!value)
			{
				m_TcpSession = new DeviceTcpSession(this);
			}
			else
			{
				m_TcpSession = null;
			}
		}
	}

	public DeviceTcpSession TcpSession => m_TcpSession;

	public bool isFromScanObj
	{
		get
		{
			return m_fromScan;
		}
		set
		{
			m_fromScan = value;
		}
	}

	public bool isTcpAktivated
	{
		get
		{
			return m_isTcpAktivated;
		}
		set
		{
			m_isTcpAktivated = value;
		}
	}

	public bool isTcpDeaktivated
	{
		get
		{
			return !isTcpAktivated;
		}
		set
		{
			isTcpAktivated = !value;
		}
	}

	public bool DebugTrigger
	{
		get
		{
			return m_DebugTrigger;
		}
		set
		{
			m_DebugTrigger = value;
		}
	}

	public uint DebugTrackingNr => m_DebugTrackingNr;

	public geraet()
	{
		Werkseinstellung();
	}

	public geraet(PhysicalAddressExt mac, IPAddress ip, string sName, ushort nSeriennummer, ushort nModellnummer, ushort nFirmware)
		: this(mac, nSeriennummer, nModellnummer, nFirmware)
	{
		m_ip = ip;
		m_sName = sName;
	}

	public geraet(PhysicalAddressExt mac, ushort nSeriennummer, ushort nModellnummer, ushort nFirmware)
	{
		m_nModellnummer = nModellnummer;
		Werkseinstellung();
		m_nSeriennummer = nSeriennummer;
		m_nModellnummer = nModellnummer;
		m_nFirmware = nFirmware;
	}

	public geraet(geraet other)
	{
		Werkseinstellung();
		Refresh(other);
		Status = other.Status;
		GprsCurIp = other.GprsCurIp;
		AesPassword = other.AesPassword;
		AesInitKey = other.AesInitKey;
		Passwords = other.Passwords;
		Benutzernamen = other.Benutzernamen;
		UpdateOverGprs = other.UpdateOverGprs;
		CurBenutzername = other.CurBenutzername;
		CurPasswort = other.CurPasswort;
		DebugTrigger = other.DebugTrigger;
		m_DebugTrackingNr = other.DebugTrackingNr;
		isLokal = other.isLokal;
	}

	public geraet(geraet other, GatewayConfigurationGgw configuration)
		: this(null, other.Seriennummer, other.Modell, other.Firmware)
	{
		CopyConfigurationFrom(configuration);
	}

	public bool isNotEmpty()
	{
		if (m_ip != null && m_sName != null)
		{
			return true;
		}
		return false;
	}

	public IPAddress getOwnIPtoGateway()
	{
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		for (int i = 0; i < allNetworkInterfaces.Length; i++)
		{
			foreach (UnicastIPAddressInformation unicastAddress in allNetworkInterfaces[i].GetIPProperties().UnicastAddresses)
			{
				if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork && unicastAddress.IPv4Mask != null && isInSubnet(unicastAddress.Address, unicastAddress.IPv4Mask))
				{
					return unicastAddress.Address;
				}
			}
		}
		return IPAddress.Any;
	}

	public static IPAddress getNetworkAdr(IPAddress ip, IPAddress subnet)
	{
		byte[] addressBytes = ip.GetAddressBytes();
		byte[] addressBytes2 = subnet.GetAddressBytes();
		if (addressBytes.Length != addressBytes2.Length)
		{
			throw new ArgumentException("IP und Subnetmaske nicht gleich lang");
		}
		byte[] array = new byte[addressBytes.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (byte)(addressBytes[i] & addressBytes2[i]);
		}
		return new IPAddress(array);
	}

	public IPAddress getNetworkAdr(IPAddress ip)
	{
		return getNetworkAdr(ip, Subnetmaske);
	}

	public IPAddress getNetworkAdr()
	{
		return getNetworkAdr(IPAdresseStat);
	}

	public static IPAddress getBroadcastAdr(IPAddress ip, IPAddress subnet)
	{
		byte[] addressBytes = ip.GetAddressBytes();
		byte[] addressBytes2 = subnet.GetAddressBytes();
		if (addressBytes.Length != addressBytes2.Length)
		{
			throw new ArgumentException("IP und Subnetmaske nicht gleich lang");
		}
		byte[] array = new byte[addressBytes.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (byte)(addressBytes[i] | (byte)(~addressBytes2[i]));
		}
		return new IPAddress(array);
	}

	public IPAddress getBroadcastAdr(IPAddress ip)
	{
		return getBroadcastAdr(ip, Subnetmaske);
	}

	public IPAddress getBroadcastAdr()
	{
		return getBroadcastAdr(IPAdresseStat);
	}

	private static bool checkSubnet(IPAddress subnetmask)
	{
		if (subnetmask.Equals(IPAddress.Any) || subnetmask.Equals(IPAddress.Broadcast))
		{
			return false;
		}
		byte[] addressBytes = subnetmask.GetAddressBytes();
		uint num = (uint)((addressBytes[0] << 24) | (addressBytes[1] << 16) | (addressBytes[2] << 8) | addressBytes[3]);
		bool flag = false;
		for (int num2 = 31; num2 >= 0; num2--)
		{
			if (flag && (num & 1) == 0)
			{
				return false;
			}
			if ((num & 1) != 0)
			{
				flag = true;
			}
			num >>= 1;
		}
		return true;
	}

	public bool isInSubnet(IPAddress ip, IPAddress subnet)
	{
		try
		{
			IPAddress networkAdr = getNetworkAdr(ip, subnet);
			IPAddress networkAdr2 = getNetworkAdr(IPAdresseStat, subnet);
			return networkAdr.Equals(networkAdr2);
		}
		catch (Exception)
		{
			return false;
		}
	}

	public bool isInSubnet(IPAddress ip)
	{
		return isInSubnet(ip, Subnetmaske);
	}

	public bool checkDebugTlgNr(uint nr)
	{
		if ((m_DebugTrackingNr > 4 && m_DebugTrackingNr - 5 > nr) || nr == 1)
		{
			m_DebugTrackingNr = 0u;
		}
		if (nr <= m_DebugTrackingNr)
		{
			return false;
		}
		m_DebugTrackingNr = nr;
		return true;
	}

	public void Refresh(geraet g)
	{
		if (g.Name != null)
		{
			Name = g.Name;
		}
		HWversion = g.HWversion;
		Firmware = g.Firmware;
		isFromScanObj = g.isFromScanObj;
		isErreichbar = g.isErreichbar;
		if (!isLokal)
		{
			isLokal = g.isLokal;
		}
		if (g.isFromScanObj)
		{
			IPAdresse = g.IPAdresse;
			PortNummer = g.PortNummer;
			return;
		}
		StaticIP = g.StaticIP;
		if (g.IPAdresseStat != null)
		{
			IPAdresseStat = g.IPAdresseStat;
		}
		if (g.Subnetmaske != null)
		{
			Subnetmaske = g.Subnetmaske;
		}
		if (g.Gateway != null)
		{
			Gateway = g.Gateway;
		}
		if (g.DnsServerAdr != null)
		{
			DnsServerAdr = g.DnsServerAdr;
		}
		Bautrate = g.Bautrate;
		if (g.Modus232 != null)
		{
			Modus232 = g.Modus232;
		}
		Bautrate485 = g.Bautrate485;
		if (g.Modus485 != null)
		{
			Modus485 = g.Modus485;
		}
		Timeout = g.Timeout;
		ModbusScan = g.ModbusScan;
		ReglerSchluesselzahl = g.ReglerSchluesselzahl;
		RS485Scan = g.RS485Scan;
		Stationsadresse = g.Stationsadresse;
		ModbusIdleTimeout = g.ModbusIdleTimeout;
		m_isModbusTurboDisabled = g.m_isModbusTurboDisabled;
		ModbusTcpPort = g.ModbusTcpPort;
		Frames = g.Frames;
		TTLAktiv = g.TTLAktiv;
		MbZeitBroadcast = g.MbZeitBroadcast;
		asDHCPServer = g.asDHCPServer;
		if (g.DHCPStartAdr != null)
		{
			DHCPStartAdr = g.DHCPStartAdr;
		}
		GprsEnabled = g.GprsEnabled;
		if (g.GprsApn != null)
		{
			GprsApn = g.GprsApn;
		}
		if (g.GprsBenutzername != null)
		{
			GprsBenutzername = g.GprsBenutzername;
		}
		if (g.GprsPasswort != null)
		{
			GprsPasswort = g.GprsPasswort;
		}
		if (g.GprsDns != null)
		{
			GprsDns = g.GprsDns;
		}
		if (g.GprsDns2 != null)
		{
			GprsDns2 = g.GprsDns2;
		}
		if (g.GprsSimPin != null)
		{
			GprsSimPin = g.GprsSimPin;
		}
		IsAPN2Activ = g.IsAPN2Activ;
		AE_10Volt = g.AE_10Volt;
		AnalogSchwellwert = g.AnalogSchwellwert;
		AnalogHysterese = g.AnalogHysterese;
		AnalogWirkrichtung = g.AnalogWirkrichtung;
		AnalogausgangUsePWM = g.AnalogausgangUsePWM;
		AnalogausgangIsStatic = g.AnalogausgangIsStatic;
		AnalogausgangIsOffline = g.AnalogausgangIsOffline;
		AnalogausgangIsInverse = g.AnalogausgangIsInverse;
		AnalogausgangInputValue = g.AnalogausgangInputValue;
		if (g.DynDNSBenutzername != null)
		{
			DynDNSBenutzername = g.DynDNSBenutzername;
		}
		if (g.DynDNSPasswort != null)
		{
			DynDNSPasswort = g.DynDNSPasswort;
		}
		if (g.DynDNSDomain != null)
		{
			DynDNSDomain = g.DynDNSDomain;
		}
		if (g.DynDNSServer != null)
		{
			DynDNSServer = g.DynDNSServer;
		}
		if (g.NtpServer != null)
		{
			NtpServer = g.NtpServer;
		}
		NtpZyklus = g.NtpZyklus;
		NtpAutoSommerzeit = g.NtpAutoSommerzeit;
		_ = g.NtpUtcOffset;
		NtpUtcOffset = g.NtpUtcOffset;
		HttpAktiv = g.HttpAktiv;
		FtpAktiv = g.FtpAktiv;
		WmzIntervall = g.WmzIntervall;
		if (g.SmtpServAdresse != null)
		{
			SmtpServAdresse = g.SmtpServAdresse;
		}
		SmtpServPort = g.SmtpServPort;
		if (g.SmtpServBenutzer != null)
		{
			SmtpServBenutzer = g.SmtpServBenutzer;
		}
		if (g.SmtpServPasswort != null)
		{
			SmtpServPasswort = g.SmtpServPasswort;
		}
		if (g.SmtpFromMail != null)
		{
			SmtpFromMail = g.SmtpFromMail;
		}
		if (g.SmtpToMail != null)
		{
			SmtpToMail = g.SmtpToMail;
		}
		MaxMeldungProTag = g.MaxMeldungProTag;
		RoamingEnabled = g.RoamingEnabled;
		GPRSNoForceConnect = g.GPRSNoForceConnect;
		if (g.Sendebedingungen != null)
		{
			Sendebedingungen = g.Sendebedingungen;
		}
		SmtpSamsonDefault = g.SmtpSamsonDefault;
		isTcpAktivated = g.isTcpAktivated;
		IsForceUDPLogin = g.IsForceUDPLogin;
		IsIncreasedInterferenceResistance = g.IsIncreasedInterferenceResistance;
		if (g.SMStoNummer != null)
		{
			SMStoNummer = g.SMStoNummer;
		}
		if (g.AesPassword != null)
		{
			AesPassword = g.AesPassword;
		}
		if (g.AesInitKey != null)
		{
			AesInitKey = g.AesInitKey;
		}
		isAesModbusExklusiv = g.isAesModbusExklusiv;
		for (int i = 0; i < 3; i++)
		{
			WmzAdr[i] = g.WmzAdr[i];
			WmzTyp[i] = g.WmzTyp[i];
			WmzModus[i] = g.WmzModus[i];
			if (g.Passwords[i] != null)
			{
				Passwords[i] = g.Passwords[i];
			}
			if (g.Benachrichtigungstexte[i] != null)
			{
				Benachrichtigungstexte[i] = g.Benachrichtigungstexte[i];
			}
		}
		TCPtoRTU_Enabled = g.TCPtoRTU_Enabled;
		if (g.TCPtoRTU_Hosts != null)
		{
			TCPtoRTU_Hosts = g.TCPtoRTU_Hosts;
		}
		if (g.TCPtoRTU_IPs != null)
		{
			TCPtoRTU_IPs = TCPtoRTU_IPs;
		}
		if (g.TCPtoRTU_Stationen != null)
		{
			TCPtoRTU_Stationen = g.TCPtoRTU_Stationen;
		}
		TCPtoRTU_Timeout = g.TCPtoRTU_Timeout;
		TCPtoRTU_MaxRetry = g.TCPtoRTU_MaxRetry;
		Signalqualitaet = g.Signalqualitaet;
		IsSignalmessungAktiv = g.IsSignalmessungAktiv;
		SignalstaerkeMinimum = g.SignalstaerkeMinimum;
		SignalMessureStatus = g.SignalMessureStatus;
		isPortalEnabled = g.isPortalEnabled;
		if (g.PortalPushIntervalls != null)
		{
			PortalPushIntervalls = g.PortalPushIntervalls;
		}
		if (g.PortalDomains != null)
		{
			PortalDomains = g.PortalDomains;
		}
		if (g.PortalPorts != null)
		{
			PortalPorts = g.PortalPorts;
		}
		PortalKeepAliveIntervall = g.PortalKeepAliveIntervall;
		IsPortalPasswordLoginOnly = g.IsPortalPasswordLoginOnly;
	}

	public void CopyConfigurationFrom(GatewayConfigurationGgw configuration)
	{
		Name = configuration.Name;
		PasswordHash = configuration.AdminPasswordHash;
		for (int i = 0; i < 3; i++)
		{
			Passwords[i] = null;
		}
		StaticIP = configuration.IsEthernetStaticIp;
		asDHCPServer = configuration.IsDhcpServer;
		NtpAutoSommerzeit = configuration.IsAutomaticDaylightSavingTime;
		Frames = configuration.IsModbusUseFrames;
		MbZeitBroadcast = configuration.IsModbusbusTimeBroadcast;
		isAesModbusExklusiv = configuration.IsModbusForceAesEncryption;
		IsPortalPasswordLoginOnly = configuration.IsPortalLoginOnly;
		IsForceUDPLogin = configuration.IsForceUDPAuth;
		isPortalEnabled = configuration.IsPortalEnabled;
		isModbusTurboDisabled = configuration.IsTurboDisabled;
		isTcpAktivated = configuration.IsTcpConfigEnabled;
		IsIncreasedInterferenceResistance = configuration.IsIncreasedInterferenceResistance;
		TCPtoRTU_Enabled = configuration.IsModbusUartAsSlave;
		GprsEnabled = configuration.IsMobileConnectionEnabled;
		RoamingEnabled = configuration.IsMobileAllowRoaming;
		AnalogWirkrichtung = configuration.IsAnalogDirectionDeceed;
		TTLAktiv = configuration.IsTTLActive;
		ModbusScan = configuration.IsModbusScan;
		RS485Scan = configuration.IsModbusRS485Scan;
		AE_10Volt = configuration.IsAnalogSensorTypeVoltage;
		GPRSNoForceConnect = configuration.IsMobileNoForceConnect;
		IsAPN2Activ = configuration.IsMobileUseApn2;
		AnalogausgangUsePWM = configuration.IsDacPwm;
		AnalogausgangIsStatic = configuration.IsDacStaticInput;
		AnalogausgangIsOffline = configuration.IsDacOffline;
		AnalogausgangIsInverse = configuration.IsDacInvert;
		HttpAktiv = configuration.IsHttpServer;
		SmtpSamsonDefault = configuration.IsSamsonSmtpRelay;
		Bautrate = configuration.RS232Baudrate;
		Bautrate485 = configuration.RS485Baudrate;
		Modus232 = configuration.RS232Mode;
		Modus485 = configuration.RS485Mode;
		Timeout = configuration.UartReceiveTimeout;
		IPAdresseStat = configuration.EthernetIpAddress;
		Subnetmaske = configuration.EthernetSubnetMask;
		Gateway = configuration.EthernetGatewayAddress;
		DnsServerAdr = configuration.EthernetDnsAddress;
		DHCPStartAdr = configuration.EthernetDhcpStartAddress;
		GprsSimPin = configuration.MobileSimPin;
		GprsApn = configuration.MobileAccessPointName;
		GprsBenutzername = configuration.MobileUsername;
		GprsPasswort = configuration.MobilePassword;
		GprsDns = configuration.MobileDnsAddress;
		DynDNSDomain = configuration.DynDnsDomain;
		DynDNSServer = configuration.DynDnsServer;
		DynDNSBenutzername = configuration.DynDnsUsername;
		DynDNSPasswort = configuration.DynDnsPassword;
		NtpServer = configuration.NTPServerAddress;
		NtpZyklus = configuration.NtpUpdatePeriod;
		NtpUtcOffset = configuration.Timezone;
		SmtpServAdresse = configuration.SmtpHostAddress;
		SmtpServPort = configuration.SmtpHostPort;
		SmtpServBenutzer = configuration.SmtpUsername;
		SmtpServPasswort = configuration.SmtpPassword;
		SmtpFromMail = configuration.SmtpFromMailAddress;
		SmtpToMail = configuration.SmtpToMailAddress;
		SMStoNummer = configuration.SmsRecipientNumber;
		Sendebedingungen = configuration.NotifyConditions;
		for (int j = 0; j < 3; j++)
		{
			Benachrichtigungstexte[j] = configuration.NotifyTexts[j];
		}
		MaxMeldungProTag = configuration.MaxMessageCountPerDay;
		TCPtoRTU_Hosts.Clear();
		TCPtoRTU_IPs.Clear();
		TCPtoRTU_Stationen.Clear();
		byte b = 0;
		for (byte b2 = 0; b2 < configuration.RtuToTcpDomains.Length; b2++)
		{
			ModbusRtuDomainType modbusRtuDomainType = configuration.RtuToTcpDomains[b2];
			TCPtoRTU_HostnameBlock item = default;
			if (modbusRtuDomainType.Hostname.Length > 0)
			{
				item.id = b++;
				item.domain = modbusRtuDomainType.Hostname;
				item.port = modbusRtuDomainType.Port;
				TCPtoRTU_Hosts.Add(item);
			}
		}
		b = (byte)configuration.RtuToTcpDomains.Length;
		for (byte b3 = 0; b3 < configuration.RtuToTcpIPs.Length; b3++)
		{
			ModbusRtuIpType modbusRtuIpType = configuration.RtuToTcpIPs[b3];
			TCPtoRTU_IPBlock item2 = default;
			if (!modbusRtuIpType.Ip.Equals(IPAddress.Any))
			{
				item2.id = b++;
				item2.ip = modbusRtuIpType.Ip;
				item2.port = modbusRtuIpType.Port;
				TCPtoRTU_IPs.Add(item2);
			}
		}
		for (byte b4 = 0; b4 < configuration.RtuToTcpStations.Length; b4++)
		{
			ModbusRtuStationType modbusRtuStationType = configuration.RtuToTcpStations[b4];
			TCPtoRTU_StationBlock item3 = default;
			if (modbusRtuStationType.UnitId != 0)
			{
				item3.UnitId = modbusRtuStationType.UnitId;
				item3.HostId = modbusRtuStationType.HostId;
				TCPtoRTU_Stationen.Add(item3);
			}
		}
		TCPtoRTU_Timeout = configuration.RtuToTcpTimeout;
		TCPtoRTU_MaxRetry = configuration.RtuToTcpMaxRetries;
		Stationsadresse = configuration.ModbusDeviceAddress;
		ModbusTcpPort = configuration.ModbusTcpPort;
		ModbusIdleTimeout = configuration.ModbusTcpIdleTimeout;
		AesInitKey = configuration.ModbusAesInitKeyHash;
		AesPassword = "";
		for (int k = 0; k < 3; k++)
		{
			WmzAdr[k] = configuration.WmzAddress[k];
			WmzTyp[k] = configuration.WmzType[k];
			WmzModus[k] = configuration.WmzMode[k];
		}
		WmzIntervall = configuration.WmzInterval;
		ReglerSchluesselzahl = configuration.ControllerKeyNumber;
		PortalDomains = configuration.PortalDomains;
		PortalPorts = configuration.PortalPorts;
		PortalKeepAliveIntervall = configuration.PortalKeepAliveInterval;
		PortalPushIntervalls = configuration.PortalPushIntervals.Skip(1).ToArray();
		AnalogSchwellwert = configuration.AnalogThreshold;
		AnalogHysterese = configuration.AnalogHysteresis;
		AnalogausgangInputValue = configuration.DacDataInput;
	}

	public void Werkseinstellung()
	{
		m_ip = IPAddress.None;
		m_port = 4801;
		if (m_nModellnummer.Equals(5014))
		{
			m_sName = "GPRS-Gateway";
		}
		else if (m_nModellnummer.Equals(5013) || m_nModellnummer.Equals(5015))
		{
			m_sName = "TCP-Gateway";
		}
		else
		{
			m_sName = "Modbus-Gateway";
		}
		m_nSeriennummer = 0;
		m_nModellnummer = 0;
		m_nHWversion = 0;
		m_nFirmware = 0;
		m_bStatIP = false;
		m_ip_stat = new IPAddress(new byte[4] { 192, 168, 55, 1 });
		m_Subnetmaske = new IPAddress(new byte[4] { 255, 255, 255, 0 });
		m_Gateway = IPAddress.Any;
		m_DnsServerAdr = IPAddress.Any;
		m_nBautrate = 19200u;
		m_Modus232 = new UartModus(9);
		m_nBautrate485 = 19200u;
		m_Modus485 = new UartModus(9);
		m_nTimeout = 1000;
		m_bModbusScan = false;
		m_nReglerSchluesselzahl = 1732;
		m_bRS485Scan = false;
		m_nStationsadresse = 0;
		m_ModbusTCPIdleTimeout = 300;
		m_isModbusTurboDisabled = false;
		m_nModbusTcpPort = 502;
		m_bFrames = true;
		m_bTTL_aktiv = false;
		m_bMbZeitBroadcast = false;
		m_bDHCPServ = true;
		m_DHCPStartAdr = new IPAddress(new byte[4] { 192, 168, 55, 2 });
		m_bGprsEnable = true;
		m_sGprsApn = "internet.t-d1.de";
		IsAPN2Activ = false;
		m_sGprsBenutzername = "T-D1";
		m_sGprsPasswort = "T-D1";
		m_GprsDns = new IPAddress(new byte[4] { 193, 254, 160, 1 });
		m_GprsDns2 = IPAddress.Any;
		m_sGprsSimPin = "";
		m_bAE_10V = true;
		m_nAnalogSchwellwert = 500;
		m_nAnalogHysterese = 50;
		m_bAnalogWirkrichtung = false;
		m_AAusePWM = false;
		m_AAisStatic = true;
		m_AAisOffline = true;
		m_AAisInverse = false;
		m_AAInput = 500;
		m_sDynDNSUser = "";
		m_sDynDNSPasswort = "";
		m_sDynDNSDomain = "";
		m_sDynDNSServer = "members.dyndns.org";
		m_sNtpServer = "ptbtime1.ptb.de";
		m_nNtpZyklus = 1440;
		m_NtpUtcOffset = new TimeSpan(1, 0, 0);
		m_bNtpAutoSommerzeit = true;
		m_bHttpAkiv = false;
		m_bFtpAktiv = true;
		m_nWMZAdr = new ushort[3] { 255, 255, 255 };
		m_nWMZTyp = new ushort[3] { 2, 2, 2 };
		m_nWMZModus = new ushort[3] { 1, 1, 1 };
		m_nWMZIntervall = 1;
		m_sSmtpServerAdr = "95.131.99.16";
		m_nSmtpServerPort = 25;
		m_sSmtpBenutzer = "GPRS_extern";
		m_sSmtpPasswort = "Vertan_11";
		m_sSmtpFromMail = "GPRS_extern@samson.de";
		m_sSmtpToMail = "";
		m_nMaxMeldungenProTag = 5;
		m_bBenachrichtigungsTrigger = new BitArray[3]
		{
			new BitArray(32),
			new BitArray(32),
			new BitArray(32)
		};
		m_sBenachrichtigungstext = new string[3] { "", "", "" };
		m_bRoamingEnabled = false;
		m_bGPRSNoForceConnect = true;
		m_Sendebedingungen = new NachrichtBedinungList();
		m_sSmsTo = "";
		m_bSmtpSamsonDefault = true;
		m_TCPtoRTUEnabled = false;
		m_TCPtoRTU_Hosts = new List<TCPtoRTU_HostnameBlock>();
		m_TCPtoRTU_IPs = new List<TCPtoRTU_IPBlock>();
		m_TCPtoRTU_Stationen = new List<TCPtoRTU_StationBlock>();
		m_TCPtoRTU_Timeout = 1000;
		m_TCPtoRTU_MaxRetry = 3;
		m_bAesModbusExklusiv = false;
		m_PortalPushIntervalls = new ushort[3] { 1, 15, 1440 };
		m_isPortalEnabled = true;
		m_PortalDomains = new string[2] { "device.trovis-team.com", "device.55xx.de" };
		m_PortalPorts = new ushort[2] { 443, 443 };
		m_PortalKeepAliveIntervall = 480;
		IsPortalPasswordLoginOnly = false;
		m_Status = "";
		m_GprsCurIp = IPAddress.None;
		m_sPasswords = new string[3] { "Nutzer-readonly", "Nutzer-write", "Kundendienst" };
		mPasswordHash = new byte[32]
		{
			99, 142, 226, 38, 187, 105, 152, 183, 54, 17,
			250, 59, 197, 215, 151, 227, 14, 2, 231, 4,
			237, 250, 56, 202, 161, 108, 50, 205, 36, 58,
			145, 25
		};
		m_sAesModbusPassword = "Kundendienst";
		m_AesModbusInitKey = new byte[32]
		{
			99, 142, 226, 38, 187, 105, 152, 183, 54, 17,
			250, 59, 197, 215, 151, 227, 14, 2, 231, 4,
			237, 250, 56, 202, 161, 108, 50, 205, 36, 58,
			145, 25
		};
		m_sBenutzernamen = new string[3] { "User", "Service", "Admin" };
		IsForceUDPLogin = false;
		IsIncreasedInterferenceResistance = false;
		m_bUpdateOnGprs = false;
		m_sCurBenutzername = "";
		m_sCurPassword = "";
		mCurDomain = "";
		mCurFtpPort = 21;
		mProtokollVersion = 0;
		m_DebugTrigger = false;
		m_DebugTrackingNr = 0u;
		m_reachable = false;
		m_fromScan = false;
		m_isLocal = false;
		m_isTcpAktivated = false;
		m_TcpSession = null;
		m_isSignalmessungAktiv = false;
		m_Signalqualitaet = 0;
		m_minCSQ = 8;
		m_SignalMessureStatus = SignalMessureStatusTyp.FS_READY;
	}

	public void Kaltstartwerte()
	{
		Werkseinstellung();
	}

	public bool IsSamsonAPN()
	{
		return new Regex("^samson-\\d\\d$").IsMatch(GprsApn);
	}
}
