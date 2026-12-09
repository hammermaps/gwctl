# Anweisung für einen Agenten: gwctl installieren und abnehmen

Stand: nach Umsetzung von SQLite/PostgreSQL-Speicher, Tagesverdichtung und
Retention. Diese Datei ist eine Arbeitsanweisung, keine Produktdoku: sie sagt,
was in welcher Reihenfolge zu tun ist, was als Erfolg gilt und welche Tests
bewusst noch offen sind.

Arbeitsverzeichnis: `SAM-MOBILE_HOME-Gateway_V2.5.3/gwctl`
Zielsystem: Linux x64, systemd; Windows nur als Cross-Build.

---

## 1. Voraussetzungen prüfen

```bash
dotnet --list-sdks            # erwartet 9.0.x (Projekt: net9.0)
command -v curl || echo "curl fehlt"
command -v sqlite3 || echo "sqlite3 fehlt (nur für manuelle Prüfung nötig)"
command -v docker || echo "docker fehlt (nur wenn PostgreSQL getestet wird)"
ss -lnt | grep -E ':18080|:5432' || echo "Ports frei"
id -u                          # Installation als Dienst: muss 0 sein
```

Abbruchkriterien: kein .NET-9-SDK (installieren, nicht auf 8 ausweichen),
Port 18080 belegt (Dienst stoppen oder anderen Port setzen).

## 2. Bauen

```bash
cd SAM-MOBILE_HOME-Gateway_V2.5.3/gwctl
./build_all.sh
```

Erwartet: `dist/linux-x64/gwctl`, `dist/win-x64/gwctl.exe`, `dist/SHA256SUMS.txt`.
Prüfen:

```bash
cat dist/SHA256SUMS.txt
(cd dist && sha256sum -c SHA256SUMS.txt)
./dist/linux-x64/gwctl selftest      # muss "Selbsttest bestanden" enden
```

Ist kein `build_all.sh` vorhanden, sind das die beiden Einzelbefehle:

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o dist/linux-x64
dotnet publish -c Release -r win-x64   --self-contained true -p:PublishSingleFile=true -o dist/win-x64
```

## 3. Installation als Dienst

```bash
sudo ./deploy/install.sh
```

Das Skript legt an bzw. ändert:

| Pfad | Inhalt |
|---|---|
| `/opt/gwctl/gwctl` | Binary (0755) |
| `/opt/gwctl/README.md`, `DOKUMENTATION.md` | Kopie der Doku |
| `/etc/gwctl/gwctl.env` | Konfiguration (0640, root:gwctl), Token wird zufällig erzeugt |
| `/etc/gwctl/sites.json` | Anlagenregister aus `sites.json.example` |
| `/var/lib/gwctl/` | Datenverzeichnis (StateDirectory, 0750, Eigentümer gwctl) |
| `/etc/systemd/system/gwctl.service` | Unit |
| Benutzer `gwctl` | Systembenutzer ohne Login |

Nach dem Lauf notiert das Skript das erzeugte Token – **notieren**, es steht nur
in `/etc/gwctl/gwctl.env`.

Wenn `/etc/gwctl/sites.json` noch die Vorlage ist: echte Anlagen eintragen
(`name`, `host`, `port`, `unit`, `aes`, `register[]`), sonst schlägt `collect`
mit „Anlagenregister fehlt“ oder mit Verbindungsfehlern fehl.

## 4. Konfiguration

`/etc/gwctl/gwctl.env` (Vorlage: `deploy/gwctl.env.example`):

```
GWCTL_BIND=0.0.0.0
GWCTL_PORT=18080
GWCTL_TOKEN=<zufällig erzeugt>
GWCTL_WEB_AUTH=auto          # auto | always | off
GWCTL_SITES=/etc/gwctl/sites.json
GWCTL_STORE=sqlite           # oder postgres
GWCTL_DB=/var/lib/gwctl/gwctl.db
#GWCTL_PG_CONN=Host=127.0.0.1;Port=5432;Database=gwctl;Username=gwctl;Password=…
GWCTL_PARALLEL=4
#GWCTL_AGGREGATE=2          # nach jedem collect: letzte 2 Tage verdichten
#GWCTL_RETENTION_DAYS=730   # nach jedem collect: ältere Rohdaten löschen
```

Regeln: `GWCTL_TOKEN` ist Pflicht, sobald `GWCTL_BIND` nicht `127.0.0.1` ist.
`GWCTL_STORE=postgres` ohne `GWCTL_PG_CONN` bricht den Start mit klarer Meldung
ab. `--db` auf der Kommandozeile erzwingt immer SQLite.

### PostgreSQL vorbereiten (falls verwendet)

```bash
sudo -u postgres psql <<'SQL'
CREATE USER gwctl WITH PASSWORD 'BITTE-AENDERN';
CREATE DATABASE gwctl OWNER gwctl;
SQL
```

Tabellen und Indizes legt der Dienst selbst an (`messung`, `messung_tag`,
zugehörige Indizes) – kein Migrationsschritt nötig. Rechte: der Benutzer braucht
CREATE im Schema `public` (Owner der DB reicht).

## 5. Abnahme (muss grün sein)

```bash
systemctl status gwctl --no-pager
journalctl -u gwctl -n 50 --no-pager
TOKEN=$(sudo grep '^GWCTL_TOKEN=' /etc/gwctl/gwctl.env | cut -d= -f2)

curl -s http://127.0.0.1:18080/health
curl -s -H "X-Auth-Token: $TOKEN" -X POST -d '{}' http://127.0.0.1:18080/v1/sites
curl -s -H "X-Auth-Token: $TOKEN" -H 'Content-Type: application/json' \
     -d '{"site":"Haus Nord","fc":"holding","start":0,"count":4}' \
     http://127.0.0.1:18080/v1/modbus/read
curl -s -H "X-Auth-Token: $TOKEN" -H 'Content-Type: application/json' \
     -d '{"parallel":4}' http://127.0.0.1:18080/v1/modbus/collect
curl -s -H "X-Auth-Token: $TOKEN" -H 'Content-Type: application/json' \
     -d '{"hours":24}' http://127.0.0.1:18080/v1/stats
curl -s -H "X-Auth-Token: $TOKEN" -H 'Content-Type: application/json' \
     -d '{"aggregateDays":2,"retentionDays":730}' http://127.0.0.1:18080/v1/maintenance
curl -s -H "X-Auth-Token: $TOKEN" -H 'Content-Type: application/json' \
     -d '{"days":30}' http://127.0.0.1:18080/v1/stats/daily
```

Erfolgskriterien: `/health` = 200; `/v1/sites` listet alle Anlagen;
`/v1/modbus/read` liefert `values` mit `count` Einträgen oder einen
Modbus-Fehlercode (502) mit `error`; `collect` meldet `fehler: 0`;
`/v1/stats` liefert `count > 0` sowie `zeilen`, `von`, `bis`;
`/v1/maintenance` liefert `aggregates` und `deleted`;
`/v1/stats/daily` liefert Tageswerte.

Zusätzlich prüfen, ob wirklich geschrieben wird:

```bash
# SQLite
sqlite3 /var/lib/gwctl/gwctl.db "select count(*), count(distinct anlage) from messung;"
sqlite3 /var/lib/gwctl/gwctl.db "select * from messung_tag limit 3;"
# PostgreSQL
psql "host=127.0.0.1 dbname=gwctl user=gwctl" -c "select count(*) from messung;"
psql "host=127.0.0.1 dbname=gwctl user=gwctl" -c "\d messung_tag"
```

### Test ohne echte Anlage (Mock-Stack)

```bash
python3 tools/mock_modbus.py --port 1502 &
python3 tools/mock_modbus.py --port 1503 &
cat > /tmp/sites.json <<'JSON'
[{"name":"Haus Nord","host":"127.0.0.1","port":1502,"unit":1,"aes":null,
  "register":[{"fc":"holding","start":0,"count":6},{"fc":"input","start":0,"count":4}]},
 {"name":"Haus Sued","host":"127.0.0.1","port":1503,"unit":2,"aes":null,
  "register":[{"fc":"holding","start":0,"count":6}]}]
JSON
GWCTL_SITES=/tmp/sites.json GWCTL_DB=/tmp/gwtest.db \
  ./dist/linux-x64/gwctl collect --parallel 2
GWCTL_SITES=/tmp/sites.json GWCTL_DB=/tmp/gwtest.db \
  ./dist/linux-x64/gwctl stats --hours 1
```

Erwartet: „12 Werte in sqlite:/tmp/gwtest.db“ (2 Anlagen, 10 + 6 Register > 12
Zeilen je nach Registerplan) und eine Statistik-Tabelle. Für PostgreSQL dieselben
Befehle mit `GWCTL_STORE=postgres GWCTL_PG_CONN=…` statt `GWCTL_DB`.

## 6. Dauerbetrieb

```bash
sudo systemctl enable --now gwctl
journalctl -u gwctl -f
```

Empfohlene Timer (nicht automatisch installiert):

```ini
# /etc/systemd/system/gwctl-collect.timer
[Unit]
Description=gwctl Sammellauf
[Timer]
OnCalendar=hourly
Persistent=true
[Install]
WantedBy=timers.target
```

```ini
# /etc/systemd/system/gwctl-collect.service
[Unit]
Description=gwctl Sammellauf
[Service]
Type=oneshot
User=gwctl
EnvironmentFile=/etc/gwctl/gwctl.env
ExecStart=/opt/gwctl/gwctl collect --aggregate 2 --retention 730
```

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now gwctl-collect.timer
```

Backup: bei SQLite Datei plus `-wal`/`-shm` im laufenden Betrieb nur mit
`sqlite3 ... ".backup"` sichern, nicht per `cp`; bei PostgreSQL `pg_dump gwctl`.

## 7. Offene Tests (bewusst nicht abgenommen)

Diese Punkte sind **nicht** verifiziert und müssen vor Produktivbetrieb geprüft
werden. Reihenfolge = Risiko.

1. **Echte Gateway-Hardware** (höchste Priorität). Bisher nur Mocks.
   Test: `gwctl scan`, `gwctl info --ip <gerät>`, `gwctl read/write`,
   `gwctl config --get`, `gwctl debug --seconds 20`.
   Erwartet: Gerät wird gefunden, Session baut auf, `.ktc`-Datei wird gelesen und
   unverändert zurückgeschrieben (Byte-Vergleich), Debug-Stream liefert Rahmen.

2. **Modbus am echten Regler (TROVIS 5500)**. Registerplan ist unbekannt.
   Test: `gwctl modbus --ip <regler> --fc holding --start 0 --count 4`, dann
   Vergleich mit der Herstellerdoku (welches Register = Vorlauftemperatur?).
   Erwartet: plausible Werte; ohne Doku ist nur „antwortet“ belegbar.

3. **AES-Hülle am Gerät**. Die Implementierung ist aus Firmware-Fragmenten
   abgeleitet, nicht bestätigt.
   Test: `gwctl modbus --aes <pw> …` gegen echtes Gerät; bei Fehlschlag
   `--aes` weglassen und Antwort vergleichen.
   Erwartet: entweder korrekte Werte oder sauberer Fehler – kein Hänger.

4. **Lasttest 20+ Anlagen**. Bisher 3 Mocks.
   Test: 20 Mock-Instanzen (`tools/mock_modbus.py --port 1600..1619`),
   `collect --parallel 4` im Minutentakt eine Stunde; Messwerte:
   Laufzeit, Fehlerquote, DB-Wachstum.
   Erwartet: Lauf deutlich unter 60 s, keine Timeouts, Zeilen ≈ 20 × Register × 60.

5. **PostgreSQL im Zielbetrieb**. Getestet nur gegen lokalen Docker-Container
   (trust, kein TLS). Offen: Passwort-Auth über TCP, `sslmode=require`,
   Rechte eines Nicht-Owner-Benutzers, Verhalten bei Verbindungsabbruch.
   Test: `GWCTL_PG_CONN="Host=…;SSL Mode=Require;…" gwctl collect`.

6. **systemd-Installation**. `deploy/install.sh` und `deploy/gwctl.service`
   sind hier nur syntaktisch geprüft (`bash -n`), nicht als root ausgeführt.
   Offen: `ProtectSystem=strict` + `StateDirectory`, Schreibrechte unter
   `/var/lib/gwctl`, Startzeit, `journalctl`-Ausgabe, Neustartverhalten.
   Test: auf einer Wegwerf-VM `sudo ./deploy/install.sh`, dann Abschnitt 5.

7. **Windows-Binary**. Nur cross-kompiliert, nie gestartet.
   Test: `gwctl.exe selftest`, `gwctl.exe serve`, SQLite-Schreibzugriff,
   Firewall-Freigabe für 18080.

8. **Zeitzonen der Tagesaggregate**. `messung_tag.tag` entsteht aus UTC
   (`date_trunc('day', ts)` bzw. `substr(ts,1,10)`).
   Offen: ob Tagesgrenzen lokal (CET) gelten sollen – Entscheidung nötig,
   danach ggf. `AT TIME ZONE` bzw. `datetime(ts,'localtime')`.

9. **Web-UI gegen PostgreSQL-Backend**. Bisher gegen SQLite geprüft.
   Test: Browser auf `http://<host>:18080`, Token eingeben, Karten für
   Konfiguration, Modbus, Anlagen, Statistik durchklicken.

10. **Migration bestehender CSV-Daten**. Kein Importwerkzeug vorhanden.
    Test/Entscheidung: einmalig `messung`-Zeilen aus `out/messwerte.csv`
    erzeugen oder CSV als Altbestand belassen.

11. **Retention unter Last**. `DELETE` ohne Partitionierung kann bei Millionen
    Zeilen lange sperren. Test: 1 Mio. Zeilen einspielen, `retain --days 30`,
    Dauer und Sperren messen; ggf. in Batches löschen.

## 8. Typische Fehler

| Symptom | Ursache / Abhilfe |
|---|---|
| `Anlagenregister fehlt` | `GWCTL_SITES` zeigt nicht auf eine vorhandene Datei |
| Start bricht mit „GWCTL_PG_CONN fehlt“ | `GWCTL_STORE=postgres` ohne Verbindung |
| `401` bei API-Aufruf | Header `X-Auth-Token` fehlt oder Token aus falscher Datei |
| `collect` meldet für alle Anlagen Fehler | Port/Unit falsch, Firewall, Regler nicht erreichbar |
| `database is locked` (SQLite) | zweiter Prozess schreibt gleichzeitig; `GWCTL_DB` je Instanz trennen |
| Dienst schreibt nicht nach `/var/lib/gwctl` | `StateDirectory=gwctl` fehlt in der Unit oder falsche Rechte |
| `--db` wird ignoriert | `GWCTL_STORE=postgres` gesetzt; `--db` erzwingt SQLite, Hinweis beachten |

## 9. Checkliste

- [ ] SDK 9 vorhanden, `build_all.sh` grün, `sha256sum -c` grün
- [ ] `gwctl selftest` bestanden
- [ ] `deploy/install.sh` als root gelaufen, Token notiert
- [ ] `sites.json` mit echten Anlagen gefüllt
- [ ] Speicher entschieden (SQLite oder PostgreSQL) und in `gwctl.env` gesetzt
- [ ] `/health`, `/v1/sites`, `/v1/modbus/read`, `collect`, `stats`,
      `maintenance`, `stats/daily` grün
- [ ] DB-Inhalt direkt geprüft (Zeilen in `messung`, `messung_tag`)
- [ ] Timer für `collect --aggregate --retention` aktiv
- [ ] Backup-Weg festgelegt und einmal durchgespielt
- [ ] Offene Tests 1–4 aus Abschnitt 7 abgearbeitet oder bewusst akzeptiert
