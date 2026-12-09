// Speicherabstraktion fuer Messwerte: SQLite (Default) oder PostgreSQL.
//
// Auswahl ueber Umgebung/CLI:
//   GWCTL_STORE=sqlite|postgres      (Default: sqlite, oder automatisch postgres,
//                                     wenn nur GWCTL_PG_CONN gesetzt ist)
//   GWCTL_DB=<pfad>                  SQLite-Datei (Default gwctl.db)
//   GWCTL_PG_CONN=<connection string> z. B.
//     "Host=localhost;Port=5432;Database=gwctl;Username=gwctl;Password=***"
//     oder "postgresql://gwctl:***@localhost:5432/gwctl"
using System;
using System.Collections.Generic;
using Npgsql;

namespace gwctl;

public interface IMesswertStore
{
    string Beschreibung { get; }
    void Initialisieren();
    int Schreiben(IEnumerable<Messung> messungen);
    List<StatistikWert> Statistik(string anlage, int stunden);
    (long Zeilen, string Von, string Bis) Uebersicht();

    /// <summary>Loescht Messwerte, die aelter als die angegebene Tagesanzahl sind.</summary>
    int Aufraeumen(int tage);

    /// <summary>Verdichtet die letzten N Tage in die Tagesaggregate.</summary>
    int Aggregieren(int tage);

    /// <summary>Tagesaggregate lesen (Anlage/Register/Tag).</summary>
    List<TagesWert> Tageswerte(string anlage, int tage);
}

public class TagesWert
{
    public string Anlage { get; set; }
    public string Funktion { get; set; }
    public int Register { get; set; }
    public string Tag { get; set; }
    public long Anzahl { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double Mittel { get; set; }
}

public static class Messwerte
{
    public static string Modus =>
        (Environment.GetEnvironmentVariable("GWCTL_STORE") ??
         (Environment.GetEnvironmentVariable("GWCTL_PG_CONN") != null ? "postgres" : "sqlite")).Trim().ToLowerInvariant();

    public static IMesswertStore Speicher()
    {
        string modus = Modus;
        if (modus is "postgres" or "postgresql" or "pg")
        {
            string conn = Environment.GetEnvironmentVariable("GWCTL_PG_CONN");
            if (string.IsNullOrWhiteSpace(conn))
            {
                throw new InvalidOperationException(
                    "GWCTL_STORE=postgres, aber GWCTL_PG_CONN fehlt (z. B. Host=...;Database=...;Username=...;Password=...)");
            }
            return new PostgresStore(conn);
        }
        if (modus != "sqlite")
        {
            throw new ArgumentException($"unbekannter GWCTL_STORE '{modus}' (sqlite|postgres)");
        }
        return new SqliteStore(Environment.GetEnvironmentVariable("GWCTL_DB") ?? "gwctl.db");
    }
}

public class PostgresStore : IMesswertStore
{
    private readonly string _conn;
    private bool _initialisiert;

    public PostgresStore(string verbindung)
    {
        _conn = verbindung;
    }

    public string Beschreibung
    {
        get
        {
            NpgsqlConnectionStringBuilder b = new NpgsqlConnectionStringBuilder(_conn);
            return $"postgres:{b.Host}:{b.Port}/{b.Database}";
        }
    }

    public void Initialisieren()
    {
        if (_initialisiert)
        {
            return;
        }
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS messung (
                id       BIGSERIAL PRIMARY KEY,
                ts       TIMESTAMPTZ NOT NULL,
                anlage   TEXT NOT NULL,
                unit     INTEGER NOT NULL,
                funktion TEXT NOT NULL,
                start    INTEGER NOT NULL,
                idx      INTEGER NOT NULL,
                wert     DOUBLE PRECISION,
                fehler   TEXT
            );
            CREATE INDEX IF NOT EXISTS idx_messung_anlage_ts ON messung (anlage, ts);
            CREATE INDEX IF NOT EXISTS idx_messung_reg ON messung (funktion, start, idx);
            CREATE TABLE IF NOT EXISTS messung_tag (
                tag      DATE NOT NULL,
                anlage   TEXT NOT NULL,
                funktion TEXT NOT NULL,
                register INTEGER NOT NULL,
                anzahl   BIGINT NOT NULL,
                min      DOUBLE PRECISION,
                max      DOUBLE PRECISION,
                mittel   DOUBLE PRECISION,
                PRIMARY KEY (tag, anlage, funktion, register)
            );";
        cmd.ExecuteNonQuery();
        _initialisiert = true;
    }

    public int Schreiben(IEnumerable<Messung> messungen)
    {
        Initialisieren();
        int zeilen = 0;
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlTransaction trans = conn.BeginTransaction();
        using NpgsqlCommand cmd = new NpgsqlCommand(
            @"INSERT INTO messung (ts, anlage, unit, funktion, start, idx, wert, fehler)
              VALUES ($1, $2, $3, $4, $5, $6, $7, $8)", conn, trans);
        NpgsqlParameter pTs = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.TimestampTz });
        NpgsqlParameter pAnlage = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text });
        NpgsqlParameter pUnit = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Integer });
        NpgsqlParameter pFc = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text });
        NpgsqlParameter pStart = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Integer });
        NpgsqlParameter pIdx = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Integer });
        NpgsqlParameter pWert = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Double });
        NpgsqlParameter pFehler = cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text });

        foreach (Messung m in messungen)
        {
            pTs.Value = m.Zeit;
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

    public List<StatistikWert> Statistik(string anlage, int stunden)
    {
        Initialisieren();
        DateTime grenze = DateTime.UtcNow.AddHours(-Math.Abs(stunden));
        List<StatistikWert> liste = new List<StatistikWert>();
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = new NpgsqlCommand(@"
            WITH gefiltert AS (
                SELECT anlage, funktion, start + idx AS reg, wert, id
                FROM messung
                WHERE ts >= $1 AND idx >= 0 AND wert IS NOT NULL
                  AND ($2::text IS NULL OR anlage = $2::text)
            ),
            agg AS (
                SELECT anlage, funktion, reg, COUNT(*) AS n, MIN(wert) AS mn,
                       MAX(wert) AS mx, AVG(wert) AS av
                FROM gefiltert GROUP BY anlage, funktion, reg
            ),
            letzter AS (
                SELECT DISTINCT ON (anlage, funktion, reg) anlage, funktion, reg, wert
                FROM gefiltert
                ORDER BY anlage, funktion, reg, id DESC
            )
            SELECT a.anlage, a.funktion, a.reg, a.n, a.mn, a.mx, a.av, l.wert
            FROM agg a JOIN letzter l
              ON l.anlage = a.anlage AND l.funktion = a.funktion AND l.reg = a.reg
            ORDER BY a.anlage, a.funktion, a.reg", conn);
        cmd.Parameters.AddWithValue(grenze);
        cmd.Parameters.AddWithValue((object)anlage ?? DBNull.Value);
        using NpgsqlDataReader r = cmd.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new StatistikWert
            {
                Anlage = r.GetString(0),
                Funktion = r.GetString(1),
                Register = r.GetInt32(2),
                Anzahl = (int)r.GetInt64(3),
                Min = r.GetDouble(4),
                Max = r.GetDouble(5),
                Mittel = Math.Round(r.GetDouble(6), 2),
                Letzter = r.GetDouble(7),
            });
        }
        return liste;
    }

    public (long Zeilen, string Von, string Bis) Uebersicht()
    {
        Initialisieren();
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = new NpgsqlCommand(
            "SELECT COUNT(*), COALESCE(MIN(ts)::text,''), COALESCE(MAX(ts)::text,'') FROM messung", conn);
        using NpgsqlDataReader r = cmd.ExecuteReader();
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
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = new NpgsqlCommand(
            "DELETE FROM messung WHERE ts < now() - make_interval(days => $1)", conn);
        cmd.Parameters.AddWithValue(tage);
        return cmd.ExecuteNonQuery();
    }

    public int Aggregieren(int tage)
    {
        if (tage <= 0)
        {
            return 0;
        }
        Initialisieren();
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = new NpgsqlCommand(@"
            INSERT INTO messung_tag (tag, anlage, funktion, register, anzahl, min, max, mittel)
            SELECT date_trunc('day', ts)::date, anlage, funktion, start + idx,
                   COUNT(*), MIN(wert), MAX(wert), AVG(wert)
            FROM messung
            WHERE ts >= now() - make_interval(days => $1) AND idx >= 0 AND wert IS NOT NULL
            GROUP BY 1, 2, 3, 4
            ON CONFLICT (tag, anlage, funktion, register) DO UPDATE SET
                anzahl = EXCLUDED.anzahl, min = EXCLUDED.min,
                max = EXCLUDED.max, mittel = EXCLUDED.mittel", conn);
        cmd.Parameters.AddWithValue(tage);
        return cmd.ExecuteNonQuery();
    }

    public List<TagesWert> Tageswerte(string anlage, int tage)
    {
        Initialisieren();
        List<TagesWert> liste = new List<TagesWert>();
        using NpgsqlConnection conn = new NpgsqlConnection(_conn);
        conn.Open();
        using NpgsqlCommand cmd = new NpgsqlCommand(@"
            SELECT tag::text, anlage, funktion, register, anzahl, min, max, mittel
            FROM messung_tag
            WHERE tag >= (now() - make_interval(days => $1))::date
              AND ($2::text IS NULL OR anlage = $2::text)
            ORDER BY tag, anlage, funktion, register", conn);
        cmd.Parameters.AddWithValue(tage);
        cmd.Parameters.AddWithValue((object)anlage ?? DBNull.Value);
        using NpgsqlDataReader r = cmd.ExecuteReader();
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
