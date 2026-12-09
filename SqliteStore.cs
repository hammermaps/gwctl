// SQLite-Speicher fuer Messwerte: eine Zeile je Registerwert.
//
// Schema:
//   messung(id INTEGER PK, ts TEXT, anlage TEXT, unit INT, funktion TEXT,
//           start INT, idx INT, wert REAL, fehler TEXT)
//   idx >= 0 = Registerwert, fehlerzeilen haben idx = -1.
// Zeitstempel als ISO-8601 in UTC (lexikografisch sortierbar).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

namespace gwctl;

public class SqliteStore : IMesswertStore
{
    private readonly string _pfad;
    private bool _initialisiert;

    public SqliteStore(string pfad)
    {
        _pfad = pfad;
    }

    public string Beschreibung => $"sqlite:{Path.GetFullPath(_pfad)}";

    private string Verbindung()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_pfad))!);
        return new SqliteConnectionStringBuilder
        {
            DataSource = _pfad,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        }.ToString();
    }

    public void Initialisieren()
    {
        if (_initialisiert)
        {
            return;
        }
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS messung (
                id       INTEGER PRIMARY KEY AUTOINCREMENT,
                ts       TEXT    NOT NULL,
                anlage   TEXT    NOT NULL,
                unit     INTEGER NOT NULL,
                funktion TEXT    NOT NULL,
                start    INTEGER NOT NULL,
                idx      INTEGER NOT NULL,
                wert     REAL,
                fehler   TEXT
            );
            CREATE INDEX IF NOT EXISTS idx_messung_anlage_ts ON messung(anlage, ts);
            CREATE INDEX IF NOT EXISTS idx_messung_reg ON messung(funktion, start, idx);
            CREATE TABLE IF NOT EXISTS messung_tag (
                tag      TEXT    NOT NULL,
                anlage   TEXT    NOT NULL,
                funktion TEXT    NOT NULL,
                register INTEGER NOT NULL,
                anzahl   INTEGER NOT NULL,
                min      REAL,
                max      REAL,
                mittel   REAL,
                PRIMARY KEY (tag, anlage, funktion, register)
            );
        ";
        cmd.ExecuteNonQuery();
        _initialisiert = true;
    }

    public int Schreiben(IEnumerable<Messung> messungen)
    {
        Initialisieren();
        int zeilen = 0;
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteTransaction trans = conn.BeginTransaction();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.Transaction = trans;
        cmd.CommandText = @"INSERT INTO messung (ts, anlage, unit, funktion, start, idx, wert, fehler)
                            VALUES ($ts, $anlage, $unit, $funktion, $start, $idx, $wert, $fehler)";
        SqliteParameter pTs = cmd.Parameters.Add("$ts", SqliteType.Text);
        SqliteParameter pAnlage = cmd.Parameters.Add("$anlage", SqliteType.Text);
        SqliteParameter pUnit = cmd.Parameters.Add("$unit", SqliteType.Integer);
        SqliteParameter pFc = cmd.Parameters.Add("$funktion", SqliteType.Text);
        SqliteParameter pStart = cmd.Parameters.Add("$start", SqliteType.Integer);
        SqliteParameter pIdx = cmd.Parameters.Add("$idx", SqliteType.Integer);
        SqliteParameter pWert = cmd.Parameters.Add("$wert", SqliteType.Real);
        SqliteParameter pFehler = cmd.Parameters.Add("$fehler", SqliteType.Text);

        foreach (Messung m in messungen)
        {
            string ts = m.Zeit.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            pTs.Value = ts;
            pAnlage.Value = m.Anlage;
            pUnit.Value = m.Unit;
            pFc.Value = m.Funktion;
            pStart.Value = m.Start;
            pFehler.Value = (object)m.Fehler ?? DBNull.Value;
            if (m.Fehler != null || m.Werte.Length == 0)
            {
                pIdx.Value = -1;
                pWert.Value = DBNull.Value;
                cmd.ExecuteNonQuery();
                zeilen++;
                continue;
            }
            for (int i = 0; i < m.Werte.Length; i++)
            {
                pIdx.Value = i;
                pWert.Value = (double)m.Werte[i];
                cmd.ExecuteNonQuery();
                zeilen++;
            }
        }
        trans.Commit();
        return zeilen;
    }

    /// <summary>Aggregiert min/max/Mittel/letzter Wert je Anlage/Funktion/Register.</summary>
    public List<StatistikWert> Statistik(string anlage, int stunden)
    {
        Initialisieren();
        DateTime grenze = DateTime.UtcNow.AddHours(-Math.Abs(stunden));
        List<StatistikWert> liste = new List<StatistikWert>();

        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"
            WITH gefiltert AS (
                SELECT anlage, funktion, start + idx AS reg, wert, ts, id
                FROM messung
                WHERE ts >= $grenze AND idx >= 0 AND wert IS NOT NULL
                  AND ($anlage IS NULL OR anlage = $anlage)
            ),
            agg AS (
                SELECT anlage, funktion, reg, COUNT(*) AS n, MIN(wert) AS mn,
                       MAX(wert) AS mx, AVG(wert) AS av
                FROM gefiltert GROUP BY anlage, funktion, reg
            ),
            letzte_id AS (
                SELECT anlage, funktion, reg, MAX(id) AS id
                FROM gefiltert GROUP BY anlage, funktion, reg
            ),
            letzter AS (
                SELECT g.anlage, g.funktion, g.reg, g.wert
                FROM gefiltert g JOIN letzte_id m ON g.id = m.id
            )
            SELECT a.anlage, a.funktion, a.reg, a.n, a.mn, a.mx, a.av, l.wert
            FROM agg a JOIN letzter l
              ON l.anlage = a.anlage AND l.funktion = a.funktion AND l.reg = a.reg
            ORDER BY a.anlage, a.funktion, a.reg;";
        cmd.Parameters.AddWithValue("$grenze", grenze.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$anlage", (object)anlage ?? DBNull.Value);

        using SqliteDataReader r = cmd.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new StatistikWert
            {
                Anlage = r.GetString(0),
                Funktion = r.GetString(1),
                Register = r.GetInt32(2),
                Anzahl = r.GetInt32(3),
                Min = r.GetDouble(4),
                Max = r.GetDouble(5),
                Mittel = Math.Round(r.GetDouble(6), 2),
                Letzter = r.GetDouble(7),
            });
        }
        return liste;
    }

    /// <summary>Zeilen und Zeitraum der Datenbank (fuer /v1/stats und Diagnose).</summary>
    public (long Zeilen, string Von, string Bis) Uebersicht()
    {
        Initialisieren();
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), COALESCE(MIN(ts),''), COALESCE(MAX(ts),'') FROM messung";
        using SqliteDataReader r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt64(0), r.GetString(1), r.GetString(2));
    }

    public int Aufraeumen(int tage)
    {
        if (tage <= 0)
        {
            return 0;
        }
        Initialisieren();
        string grenze = DateTime.UtcNow.AddDays(-tage).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM messung WHERE ts < $grenze";
        cmd.Parameters.AddWithValue("$grenze", grenze);
        return cmd.ExecuteNonQuery();
    }

    public int Aggregieren(int tage)
    {
        if (tage <= 0)
        {
            return 0;
        }
        Initialisieren();
        string grenze = DateTime.UtcNow.AddDays(-tage).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO messung_tag (tag, anlage, funktion, register, anzahl, min, max, mittel)
            SELECT substr(ts, 1, 10), anlage, funktion, start + idx,
                   COUNT(*), MIN(wert), MAX(wert), AVG(wert)
            FROM messung
            WHERE ts >= $grenze AND idx >= 0 AND wert IS NOT NULL
            GROUP BY 1, 2, 3, 4
            ON CONFLICT(tag, anlage, funktion, register) DO UPDATE SET
                anzahl = excluded.anzahl, min = excluded.min,
                max = excluded.max, mittel = excluded.mittel";
        cmd.Parameters.AddWithValue("$grenze", grenze);
        return cmd.ExecuteNonQuery();
    }

    public List<TagesWert> Tageswerte(string anlage, int tage)
    {
        Initialisieren();
        string grenze = DateTime.UtcNow.AddDays(-Math.Abs(tage)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        List<TagesWert> liste = new List<TagesWert>();
        using SqliteConnection conn = new SqliteConnection(Verbindung());
        conn.Open();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT tag, anlage, funktion, register, anzahl, min, max, mittel
                            FROM messung_tag
                            WHERE tag >= $grenze AND ($anlage IS NULL OR anlage = $anlage)
                            ORDER BY tag, anlage, funktion, register";
        cmd.Parameters.AddWithValue("$grenze", grenze);
        cmd.Parameters.AddWithValue("$anlage", (object)anlage ?? DBNull.Value);
        using SqliteDataReader r = cmd.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new TagesWert
            {
                Tag = r.GetString(0),
                Anlage = r.GetString(1),
                Funktion = r.GetString(2),
                Register = r.GetInt32(3),
                Anzahl = r.GetInt64(4),
                Min = r.GetDouble(5),
                Max = r.GetDouble(6),
                Mittel = Math.Round(r.GetDouble(7), 2),
            });
        }
        return liste;
    }
}
