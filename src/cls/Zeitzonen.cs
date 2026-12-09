using System;

namespace GWconfig.cls;

internal class Zeitzonen
{
	public class Zeitzone
	{
		public TimeSpan BaseUtcOffset;

		public string DisplayName;

		public Zeitzone(TimeSpan BaseUtcOffset, string DisplayName)
		{
			this.BaseUtcOffset = BaseUtcOffset;
			this.DisplayName = DisplayName;
		}
	}

	public static Zeitzone[] zonen = new Zeitzone[101]
	{
		new Zeitzone(new TimeSpan(-12, 0, 0), "(UTC-12:00) Internationale Datumsgrenze (Westen)"),
		new Zeitzone(new TimeSpan(-11, 0, 0), "(UTC-11:00) Koordinierte Weltzeit-11"),
		new Zeitzone(new TimeSpan(-10, 0, 0), "(UTC-10:00) Hawaii"),
		new Zeitzone(new TimeSpan(-9, 0, 0), "(UTC-09:00) Alaska"),
		new Zeitzone(new TimeSpan(-8, 0, 0), "(UTC-08:00) Niederkalifornien"),
		new Zeitzone(new TimeSpan(-8, 0, 0), "(UTC-08:00) Pacific Zeit (USA & Kanada)"),
		new Zeitzone(new TimeSpan(-7, 0, 0), "(UTC-07:00) Arizona"),
		new Zeitzone(new TimeSpan(-7, 0, 0), "(UTC-07:00) Chihuahua, La Paz, Mazatlan"),
		new Zeitzone(new TimeSpan(-7, 0, 0), "(UTC-07:00) Mountain Zeit (USA & Kanada)"),
		new Zeitzone(new TimeSpan(-6, 0, 0), "(UTC-06:00) Central Zeit (USA & Kanada)"),
		new Zeitzone(new TimeSpan(-6, 0, 0), "(UTC-06:00) Guadalajara, Mexiko-Stadt, Monterrey"),
		new Zeitzone(new TimeSpan(-6, 0, 0), "(UTC-06:00) Mittelamerika"),
		new Zeitzone(new TimeSpan(-6, 0, 0), "(UTC-06:00) Saskatchewan"),
		new Zeitzone(new TimeSpan(-5, 0, 0), "(UTC-05:00) Bogotá, Lima, Quito"),
		new Zeitzone(new TimeSpan(-5, 0, 0), "(UTC-05:00) Eastern Zeit (USA & Kanada)"),
		new Zeitzone(new TimeSpan(-5, 0, 0), "(UTC-05:00) Indiana (Ost)"),
		new Zeitzone(new TimeSpan(-4, -30, 0), "(UTC-04:30) Caracas"),
		new Zeitzone(new TimeSpan(-4, 0, 0), "(UTC-04:00) Asuncion"),
		new Zeitzone(new TimeSpan(-4, 0, 0), "(UTC-04:00) Atlantic (Kanada)"),
		new Zeitzone(new TimeSpan(-4, 0, 0), "(UTC-04:00) Cuiaba"),
		new Zeitzone(new TimeSpan(-4, 0, 0), "(UTC-04:00) Georgetown, La Paz, Manaus, San Juan"),
		new Zeitzone(new TimeSpan(-4, 0, 0), "(UTC-04:00) Santiago"),
		new Zeitzone(new TimeSpan(-3, -30, 0), "(UTC-03:30) Neufundland"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Brasilia"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Buenos Aires"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Cayenne, Fortaleza"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Grönland"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Montevideo"),
		new Zeitzone(new TimeSpan(-3, 0, 0), "(UTC-03:00) Salvador"),
		new Zeitzone(new TimeSpan(-2, 0, 0), "(UTC-02:00) Koordinierte Weltzeit-02"),
		new Zeitzone(new TimeSpan(-2, 0, 0), "(UTC-02:00) Mittelatlantik"),
		new Zeitzone(new TimeSpan(-1, 0, 0), "(UTC-01:00) Azoren"),
		new Zeitzone(new TimeSpan(-1, 0, 0), "(UTC-01:00) Kap Verde"),
		new Zeitzone(new TimeSpan(0, 0, 0), "(UTC) Casablanca"),
		new Zeitzone(new TimeSpan(0, 0, 0), "(UTC) Dublin, Edinburgh, Lissabon, London"),
		new Zeitzone(new TimeSpan(0, 0, 0), "(UTC) Koordinierte Weltzeit"),
		new Zeitzone(new TimeSpan(0, 0, 0), "(UTC) Monrovia, Reykjavik"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) Amsterdam, Berlin, Bern, Rom, Stockholm, Wien"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) Belgrad, Bratislava (Pressburg), Budapest, Ljubljana, Prag"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) Brüssel, Kopenhagen, Madrid, Paris"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) Sarajevo, Skopje, Warschau, Zagreb"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) West-Zentralafrika"),
		new Zeitzone(new TimeSpan(1, 0, 0), "(UTC+01:00) Windhuk"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Athen, Bukarest"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Beirut"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Damaskus"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Harare, Pretoria"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Helsinki, Kiew, Riga, Sofia, Tallinn, Wilna"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Istanbul"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Jerusalem"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Kairo"),
		new Zeitzone(new TimeSpan(2, 0, 0), "(UTC+02:00) Osteuropa"),
		new Zeitzone(new TimeSpan(3, 0, 0), "(UTC+03:00) Amman"),
		new Zeitzone(new TimeSpan(3, 0, 0), "(UTC+03:00) Bagdad"),
		new Zeitzone(new TimeSpan(3, 0, 0), "(UTC+03:00) Kaliningrad, Minsk"),
		new Zeitzone(new TimeSpan(3, 0, 0), "(UTC+03:00) Kuwait, Riad"),
		new Zeitzone(new TimeSpan(3, 0, 0), "(UTC+03:00) Nairobi"),
		new Zeitzone(new TimeSpan(3, 30, 0), "(UTC+03:30) Teheran"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Abu Dhabi, Muskat"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Baku"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Eriwan"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Moskau, St. Petersburg, Wolgograd"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Port Louis"),
		new Zeitzone(new TimeSpan(4, 0, 0), "(UTC+04:00) Tiflis"),
		new Zeitzone(new TimeSpan(4, 30, 0), "(UTC+04:30) Kabul"),
		new Zeitzone(new TimeSpan(5, 0, 0), "(UTC+05:00) Islamabad, Karatschi"),
		new Zeitzone(new TimeSpan(5, 0, 0), "(UTC+05:00) Taschkent"),
		new Zeitzone(new TimeSpan(5, 30, 0), "(UTC+05:30) Chennai, Kolkata, Mumbai, New Delhi"),
		new Zeitzone(new TimeSpan(5, 30, 0), "(UTC+05:30) Sri Jayawardenepura"),
		new Zeitzone(new TimeSpan(5, 45, 0), "(UTC+05:45) Katmandu"),
		new Zeitzone(new TimeSpan(6, 0, 0), "(UTC+06:00) Astana"),
		new Zeitzone(new TimeSpan(6, 0, 0), "(UTC+06:00) Dakka"),
		new Zeitzone(new TimeSpan(6, 0, 0), "(UTC+06:00) Jekaterinburg"),
		new Zeitzone(new TimeSpan(6, 30, 0), "(UTC+06:30) Yangon (Rangun)"),
		new Zeitzone(new TimeSpan(7, 0, 0), "(UTC+07:00) Bangkok, Hanoi, Jakarta"),
		new Zeitzone(new TimeSpan(7, 0, 0), "(UTC+07:00) Nowosibirsk"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Krasnojarsk"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Kuala Lumpur, Singapur"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Peking, Chongqing, Hongkong (SAR), Urumchi"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Perth"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Taipeh"),
		new Zeitzone(new TimeSpan(8, 0, 0), "(UTC+08:00) Ulan-Bator"),
		new Zeitzone(new TimeSpan(9, 0, 0), "(UTC+09:00) Irkutsk"),
		new Zeitzone(new TimeSpan(9, 0, 0), "(UTC+09:00) Osaka, Sapporo, Tokio"),
		new Zeitzone(new TimeSpan(9, 0, 0), "(UTC+09:00) Seoul"),
		new Zeitzone(new TimeSpan(9, 30, 0), "(UTC+09:30) Adelaide"),
		new Zeitzone(new TimeSpan(9, 30, 0), "(UTC+09:30) Darwin"),
		new Zeitzone(new TimeSpan(10, 0, 0), "(UTC+10:00) Brisbane"),
		new Zeitzone(new TimeSpan(10, 0, 0), "(UTC+10:00) Canberra, Melbourne, Sydney"),
		new Zeitzone(new TimeSpan(10, 0, 0), "(UTC+10:00) Guam, Port Moresby"),
		new Zeitzone(new TimeSpan(10, 0, 0), "(UTC+10:00) Hobart"),
		new Zeitzone(new TimeSpan(10, 0, 0), "(UTC+10:00) Jakutsk"),
		new Zeitzone(new TimeSpan(11, 0, 0), "(UTC+11:00) Salomonen, Neu-Kaledonien"),
		new Zeitzone(new TimeSpan(11, 0, 0), "(UTC+11:00) Wladiwostok"),
		new Zeitzone(new TimeSpan(12, 0, 0), "(UTC+12:00) Auckland, Wellington"),
		new Zeitzone(new TimeSpan(12, 0, 0), "(UTC+12:00) Fidschi"),
		new Zeitzone(new TimeSpan(12, 0, 0), "(UTC+12:00) Koordinierte Weltzeit+12"),
		new Zeitzone(new TimeSpan(12, 0, 0), "(UTC+12:00) Magadan"),
		new Zeitzone(new TimeSpan(12, 0, 0), "(UTC+12:00) Petropawlowsk-Kamtschatski - veraltet"),
		new Zeitzone(new TimeSpan(13, 0, 0), "(UTC+13:00) Nuku'alofa"),
		new Zeitzone(new TimeSpan(13, 0, 0), "(UTC+13:00) Samoa")
	};
}
