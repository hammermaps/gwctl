# gwctl – vollständige Dokumentation

Kommandozeilen- und Server-Port des SAM Gateway Konfigurators (GWconfig 2.4.2) für
Linux. Das Werkzeug spricht dasselbe Protokoll wie die Windows-Software
(`KTWM`-Rahmen über UDP 4800 / TCP 4801) und kann Anlagen suchen, identifizieren,
Konfigurationen lesen und zurückschreiben – als CLI oder als JSON-Dienst für
PHP und andere Clients.

Inhalt
1. Überblick und Architektur
2. Bauen (Build-Varianten)
3. Installation als systemd-Dienst
4. Konfiguration (Umgebungsvariablen, Prioritäten)
5. Kommandozeilen-Referenz
6. Server-API (JSON)
7. Datenformate (Rahmen, `.ktc`, Scan)
8. PHP-Client
9. Betrieb und Sicherheit
10. Fehlersuche
11. Bekannte Grenzen
12. Anhang: Parameter-Gesamtübersicht

---

## 1. Überblick und Architektur

```
        PHP / curl / Skripte
                 │  HTTP + JSON (Port 18080)
                 ▼
        ┌──────────────────┐
        │  gwctl serve     │  Token-Auth, Sperre je Gerät, Parallelität
        └────────┬─────────┘
                 │  GatewayService (gemeinsame Logik)
                 ▼
        ┌──────────────────┐
        │  Protokollschicht│  GWconfig.comm.proto / GWconfig.cls (aus GWconfig.exe)
        └────────┬─────────┘
                 │  UDP 4800 (Suche) / TCP 4801 (Session, 2-Byte-Längenpräfix)
                 ▼
        SAM Gateway (SAM MOBILE / SAM HOME, Typ 5014 / 5015 / …)
```

Die Protokoll-, Krypto- und Konfigurationsklassen sind aus der Windows-Software
decompiliert und unverändert übernommen; ersetzt wurden nur Oberfläche und
Sprach-/Registry-Abhängigkeiten.

## 2. Bauen

Voraussetzung: .NET SDK 9 oder neuer (`dotnet --list-sdks`).

```bash
cd gwctl

# Beide Zielplattformen in einem Lauf (Linux x64 + Windows x64)
./build_all.sh
#   -> dist/linux-x64/gwctl, dist/win-x64/gwctl.exe
#      dist/gwctl-linux-x64.tar.gz, dist/gwctl-win-x64.zip, dist/SHA256SUMS.txt

./build_all.sh --framework-dependent        # klein, braucht .NET 9 auf dem Ziel
./build_all.sh --clean                      # vorher bin/obj/dist loeschen
./build_all.sh --runtimes linux-x64,linux-arm64,win-x64
./build_all.sh --no-archive                 # ohne tar.gz/zip

# Einzelplattform (Variante A – selbstenthaltend)
dotnet publish -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true -p:InvariantGlobalization=true -o dist
#   -> dist/gwctl (ca. 68 MB, keine weiteren Abhängigkeiten)

# Variante B – framework-abhängig (klein, benötigt dotnet-runtime-9.0)
dotnet publish -c Release -r linux-x64 --self-contained false -o dist-fx

# Entwicklung
dotnet build && dotnet run -- scan --timeout 3
```

`build_all.sh` prüft `dotnet`, publiziert jede Runtime einzeln, setzt das
Ausführungsrecht auf Linux-Binaries, erzeugt Prüfsummen und – sofern `zip`
vorhanden ist – Archive. Ergebnisse liegen unter `dist/<runtime>` (bei
`--framework-dependent` unter `dist/<runtime>-fx`).

## 3. Installation als systemd-Dienst

Dateien im Verzeichnis `deploy/`:

| Datei | Ziel | Zweck |
|---|---|---|
| `gwctl.service` | `/etc/systemd/system/gwctl.service` | Unit (gehärtet, Restart=always) |
| `gwctl.env.example` | `/etc/gwctl/gwctl.env` | Umgebung: Bind, Port, Token, Parallelität |
| `install.sh` | – | Installation mit `sudo` |
| `nginx-gwctl.conf.example` | `/etc/nginx/sites-available/` | HTTPS-Vorschaltung (optional) |

Ablauf:

```bash
# 1. bauen
dotnet publish -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true -p:InvariantGlobalization=true -o dist

# 2. installieren (legt Benutzer gwctl an, kopiert nach /opt/gwctl,
#    erzeugt /etc/gwctl/gwctl.env mit Zufallstoken, aktiviert den Dienst)
sudo ./deploy/install.sh dist/gwctl

# 3. prüfen
systemctl status gwctl
journalctl -u gwctl -f
curl -s -H 'X-Auth-Token: <token aus /etc/gwctl/gwctl.env>' \
     http://127.0.0.1:18080/health
```

Vom Installer angelegte Pfade und Rechte:

| Pfad | Rechte | Inhalt |
|---|---|---|
| `/opt/gwctl/gwctl` | 0755 root:root | Binary (self-contained) |
| `/opt/gwctl/DOKUMENTATION.md`, `README.md` | 0644 | mitgelieferte Doku |
| `/etc/gwctl/` | 0750 root:gwctl | Konfigurationsverzeichnis |
| `/etc/gwctl/gwctl.env` | 0640 root:gwctl | Token und Ports |
| `/etc/systemd/system/gwctl.service` | 0644 | Unit |
| Benutzer `gwctl` | Systembenutzer, `/usr/sbin/nologin` | Dienstkonto |

Unit-Eigenschaften: `Type=simple`, `Restart=always`, `RestartSec=5`,
`NoNewPrivileges`, `ProtectSystem=strict`, `ProtectHome`, `PrivateTmp`,
`CapabilityBoundingSet=` (leer), `SystemCallFilter=@system-service`,
`RestrictAddressFamilies=AF_INET AF_INET6 AF_UNIX`, Ausgabe nach journald.
Ein Port unter 1024 wäre mit dieser Härtung **nicht** möglich – Standard 18080
verwenden oder `AmbientCapabilities=CAP_NET_BIND_SERVICE` ergänzen.

Steuerung:

```bash
sudo systemctl start gwctl
sudo systemctl stop gwctl
sudo systemctl restart gwctl       # nach Binary-Update
sudo systemctl reload-or-restart gwctl
systemctl is-active gwctl
```

Update: `sudo install -m 0755 dist/gwctl /opt/gwctl/gwctl && sudo systemctl restart gwctl`

Deinstallation:

```bash
sudo systemctl disable --now gwctl
sudo rm -f /etc/systemd/system/gwctl.service /opt/gwctl/gwctl
sudo rm -rf /etc/gwctl
sudo systemctl daemon-reload
sudo userdel gwctl
```

## 4. Konfiguration (Umgebungsvariablen)

Priorität: **Kommandozeile > Umgebungsvariable > Standardwert**.

| Variable | CLI-Entsprechung | Typ | Standard | Bedeutung |
|---|---|---|---|---|
| `GWCTL_BIND` | `--bind` | Zeichenkette | `+` | Bind-Adresse (`+` = alle, `0.0.0.0`, `127.0.0.1`) |
| `GWCTL_PORT` | `--port` | Ganzzahl | `8080` | HTTP-Port (systemd-Beispiel: `18080`) |
| `GWCTL_TOKEN` | `--token` | Zeichenkette | – | API-Token; leer/gesetzt entscheidet über Auth-Zwang |
| `GWCTL_WEB_AUTH` | `--web-auth` | `auto` / `always` / `off` | `auto` | Automatische Anmeldung der Weboberfläche (Cookie) |
| `GWCTL_PARALLEL` | `--parallel` | Ganzzahl | `4` | gleichzeitige Anlagen-Operationen |
| `GWCTL_SCAN_TIMEOUT` | `--scan-timeout` | Ganzzahl (s) | `3` | Standarddauer des UDP-Scans |
| `GWCTL_ELTERN` | – | Liste (Komma) | `https://dkc.dk-automation.de` | Seiten, die die Oberfläche einbetten dürfen (CSP `frame-ancestors`, CORS) |
| `GWCTL_PAUSE_NACH` | – | Ganzzahl | `3` | Fehlversuche in Folge, bis die Aufzeichnung einer Anlage stoppt |
| `GWCTL_PROBE_SEKUNDEN` | – | Ganzzahl (s) | `300` | Wartezeit bis zum nächsten Verbindungsversuch einer pausierten Anlage |
| `GWCTL_STATUS` | – | Pfad | `status.json` neben der DB | Ablage des Anlagen-Status |

Zusätzlich setzt die Unit `DOTNET_CLI_TELEMETRY_OPTOUT=1` und `DOTNET_NOLOGO=1`.

## 4a. Einbetten in ein Portal (dkc.dk-automation.de)

Die Oberfläche ist für den Betrieb in einem iframe vorbereitet. Nötig sind drei
Dinge: CSP `frame-ancestors` für die Elternseite, CORS für Aufrufe aus der Seite
und der Einbett-Parameter in der URL.

```html
<iframe id="gwctl"
        src="https://gateway.example/?embed=1&token=TOKEN&theme=light"
        style="width:100%;border:0;border-radius:10px" height="900"
        title="SAM Gateway Konfigurator"></iframe>
<script>
  addEventListener("message", (e) => {
    if (e.data && e.data.typ === "gwctl-hoehe") {
      document.getElementById("gwctl").style.height = (e.data.hoehe + 8) + "px";
    }
  });
</script>
```

Parameter:

| Parameter | Wirkung |
|---|---|
| `embed=1` | kompakter Kopf, Tokenfeld ausgeblendet, Höhenmeldung aktiv |
| `token=…` | setzt das Token ohne Eingabe (nötig, wenn Drittanbieter-Cookies blockiert sind) |
| `theme=dark` / `theme=light` | erzwingt das Design |

Die Seite meldet alle 0,8 s ihre Höhe per `postMessage`
(`{typ:"gwctl-hoehe", hoehe:…, theme:…}`), damit das iframe ohne eigenen
Scrollbalken mitwächst.

Freigabe der Elternseite (Standard bereits gesetzt):

```bash
GWCTL_ELTERN="https://dkc.dk-automation.de"    # mehrere per Komma
```

Der Dienst antwortet dann mit

```
Content-Security-Policy: frame-ancestors 'self' https://dkc.dk-automation.de
Access-Control-Allow-Origin: https://dkc.dk-automation.de
Access-Control-Allow-Headers: X-Auth-Token, Content-Type
```

und beantwortet `OPTIONS`-Vorabanfragen mit `204`. Fremde Herkünfte bekommen
keine CORS-Köpfe und dürfen die Seite nicht einbetten.

**HTTPS:** Das Portal läuft über `https`. Ein iframe darf keine `http`-Seite
laden. Entweder TLS an Zoraxy terminieren (Regel `dkc` → `http://10.8.0.3:18081`
mit Zertifikat) oder gwctl hinter einen TLS-Proxy legen. Ein direkt per HTTP
eingebettetes iframe bleibt im Browser leer.

**Token in der URL** steht in Server- und Proxy-Logs. Für ein internes Portal ist
das üblich; wer das vermeiden will, nimmt ein eigenes, nur lesendes Token und
setzt es in der Zoraxy-Regel als Header.

## 5. Kommandozeilen-Referenz

```
gwctl <befehl> [optionen]
```

Rückgabecodes (alle Befehle):

| Code | Bedeutung |
|---|---|
| 0 | Erfolg |
| 1 | Aufruf fehlerhaft (unbekannter Befehl, fehlendes `--ip`) |
| 2 | Ausnahmefehler (Netz, Login, Protokoll) – Meldung auf stderr |
| 3 | `scan`: keine Geräte gefunden |
| 4 | `ktc-info`: Datei nicht lesbar |

### 5.1 `scan` – Geräte im Netz suchen

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--timeout` | Ganzzahl (s) | 3 | Wartezeit auf Antworten |
| `--broadcast` | IPv4 | 255.255.255.255 | Zieladresse des Scan-Rahmens |

```bash
gwctl scan --timeout 3
gwctl scan --broadcast 192.168.1.255
```

Ausgabe je Gerät: MAC, Typ, Firmware, Hardware, IP, Name, Login-Hazard.

### 5.2 `info` – Gerät ohne Login identifizieren

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--ip` | IPv4 | **Pflicht** | Zieladresse |
| `--port` | Ganzzahl | 4801 | TCP-Port der Session |
| `--mac` | `aa:bb:cc:dd:ee:ff` | – | MAC direkt vorgeben (überspringt jede Suche) |
| `--no-scan` | Schalter | aus | keinen UDP-Broadcast senden, nur TCP-Direktscan |

```bash
gwctl info --ip 192.168.1.50
gwctl info --ip 192.168.1.50 --no-scan
gwctl info --ip 192.168.1.50 --mac 00:11:22:33:44:55
```

### 5.3 `read` – Konfiguration holen

Optionen wie `info`, zusätzlich:

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--user` | Zeichenkette | `Admin` | Login-Benutzer |
| `--password` | Zeichenkette | `""` | Login-Passwort (Werkspasswort: `Kundendienst`) |
| `--out` | Pfad | `config_<Zeitstempel>.ktc` | Zieldatei |

```bash
gwctl read --ip 192.168.1.50 --user Admin --password 'Kundendienst' \
           --out anlage_50.ktc --no-scan
```

Die Datei enthält den vollständigen Konfigurationsrahmen im `.ktc`-Format.

### 5.4 `write` – Konfiguration zurückschreiben

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--in` | Pfad | **Pflicht** | `.ktc`-Datei mit gültigem Rahmen (Typ `K`) |
| `--ip`, `--port`, `--mac`, `--user`, `--password`, `--no-scan` | s. o. | – | Zielgerät |

```bash
gwctl write --ip 192.168.1.50 --in anlage_50.ktc --password 'Kundendienst' --no-scan
```

Der Rahmen wird unverändert gesendet (Typ `K` → `S`). Das Passwort muss zu dem
Passwort passen, mit dem die Datei erzeugt wurde, sonst lehnt das Gerät ab
bzw. die Entschlüsselung scheitert.

### 5.5 `ktc-info` – Datei anzeigen

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--in` | Pfad | **Pflicht** | `.ktc`-Datei |

```bash
gwctl ktc-info --in anlage_50.ktc
# Datei       : anlage_50.ktc (80 Byte)
# verschlüsselt: True, gehashter Schlüssel: False
# Kopf        : KTWM  Version 0x31  Typ 'K'  MAC 00:11:22:33:44:55
# Nutzdaten   : 64 Byte
```

### 5.6 `serve` – JSON-Server

| Option | Typ | Standard | Bedeutung |
|---|---|---|---|
| `--bind` | Zeichenkette | `+` | Bind-Adresse |
| `--port` | Ganzzahl | 8080 | HTTP-Port |
| `--token` | Zeichenkette | aus `GWCTL_TOKEN` | API-Token; ohne Token keine Prüfung |
| `--web-auth` | `auto`/`always`/`off` | aus `GWCTL_WEB_AUTH` (`auto`) | Weboberfläche automatisch anmelden |
| `--parallel` | Ganzzahl | 4 | parallele Anlagen-Operationen |
| `--scan-timeout` | Ganzzahl (s) | 3 | Standarddauer für `/v1/scan` |

```bash
gwctl serve --bind 127.0.0.1 --port 18080 --token geheim --parallel 4
```

## 6. Server-API (JSON)

Basis: `http://<host>:<port>`, alle Antworten `application/json; charset=utf-8`,
Feldnamen in camelCase (Eingaben werden unabhängig von Groß-/Kleinschreibung gelesen).

**Authentifizierung** (Pflicht, sobald `--token`/`GWCTL_TOKEN` gesetzt ist):

```
X-Auth-Token: <token>
Authorization: Bearer <token>
```

**HTTP-Statuscodes**

| Code | Bedeutung |
|---|---|
| 200 | Erfolg (`ok: true`) |
| 400 | fachlicher/Parse-Fehler (`ok: false`, `error`, `typ`) |
| 401 | Token fehlt oder falsch |
| 404 | unbekannte Route |

**Fehlerobjekt**: `{"ok": false, "error": "<Meldung>", "typ": "<ExceptionName>"}`

### 6.1 Geräteobjekt

Wird von `probe`, `scan` und als Teil von `read`/`write` genutzt:

| Feld | Typ | Pflicht | Standard | Bedeutung |
|---|---|---|---|---|
| `ip` | Zeichenkette | ja | – | IPv4-Adresse der Anlage |
| `port` | Ganzzahl | nein | 4801 | TCP-Port der Session |
| `mac` | Zeichenkette | nein | – | `aa:bb:cc:dd:ee:ff`; überspringt die Suche |
| `user` | Zeichenkette | nein | `Admin` | Login-Benutzer |
| `password` | Zeichenkette | nein | `""` | Login-Passwort |
| `noScan` | Wahrheitswert | nein | `false` | kein UDP-Broadcast, nur TCP-Direktscan |
| `timeoutMs` | Ganzzahl | nein | 15000 | Empfangs-Timeout für Konfiguration/Antworten |

Auflösungsreihenfolge ohne `mac`: UDP-Broadcast (2 s) → TCP-Direktscan auf
`ip:port` (Rahmen `KTWM2T`, 5 s) → Fehler. Der TCP-Connect hat ein eigenes
Limit von 8 s.

### 6.2 `GET /health`

Ohne Rumpf.

```json
{"ok": true, "dienst": "gwctl", "laufend": 0}
```

`laufend` = aktuell ausgeführte Anlagen-Operationen.

### 6.3 `POST /v1/scan`

| Feld | Typ | Pflicht | Standard | Bedeutung |
|---|---|---|---|---|
| `timeout` | Ganzzahl (s) | nein | `GWCTL_SCAN_TIMEOUT` | Wartezeit |
| `broadcast` | IPv4 | nein | 255.255.255.255 | Zieladresse |

```json
{"ok": true, "devices": [
  {"mac":"00:11:22:33:44:55","type":5015,"firmware":"2.53.0","hardware":"131",
   "name":"Mock-Gateway","ip":"192.168.1.50","port":4801,"loginHazard":0,
   "source":"udp-scan"}
]}
```

`source`: `udp-scan`, `tcp-scan` oder `direct-mac`.

### 6.4 `POST /v1/device/probe`

Rumpf: Geräteobjekt (mindestens `ip`).

```json
{"ok": true, "device": {"mac":"00:11:22:33:44:55","type":5015,"firmware":"2.53.0",
                        "hardware":"131","name":"Mock-Gateway","ip":"192.168.1.50",
                        "port":4801,"loginHazard":4660,"source":"tcp-scan"}}
```

### 6.5 `POST /v1/config/read`

Rumpf: Geräteobjekt (mit `password`).

```json
{"ok": true, "size": 77,
 "config": "S1RX…lU=",
 "ktc":    "AQEAS1RX…lU="}
```

| Antwortfeld | Typ | Bedeutung |
|---|---|---|
| `size` | Ganzzahl | Länge des Rahmens in Byte |
| `config` | Base64 | roher Protokollrahmen (`KTWM…0x55`), Eingabe für `write` |
| `ktc` | Base64 | derselbe Inhalt als `.ktc`-Datei (für Ablage in PHP) |

### 6.6 `POST /v1/config/write`

Zwei gleichwertige Formen – Gerätefelder flach **oder** als `device`-Objekt:

| Feld | Typ | Pflicht | Bedeutung |
|---|---|---|---|
| `config` | Base64 | ja | Rahmen aus `read` (Typ `K`) |
| `device` | Objekt | nein | Geräteobjekt (Alternative zu den flachen Feldern) |
| `ip`, `port`, `mac`, `user`, `password` | – | – | flache Variante (nur wenn kein `device` gesetzt ist) |
| `ktc` | Base64 | nein | wird abgelehnt (Meldung „Bitte 'config' … senden“) |

```json
{"ip":"192.168.1.50","password":"Kundendienst","config":"S1RX…lU="}
```

Antwort: `{"ok": true, "geschrieben": 77}`

### 6.6a Debug-Stream (`gwctl debug`)

Das Gerät sendet auf Anfrage Debug-Telegramme (Typ `M`) über die bestehende
Sitzung. Der Client schickt dazu einen Debug-Trigger (Typ `D`, Version 50) und
liest, was das Gerät liefert:

```
gwctl debug --ip 192.168.1.50 --user Admin --password *** --seconds 20 \
            [--types 14,15,16,17,18] [--out debug.jsonl]
```

| Option | Bedeutung | Default |
|---|---|---|
| `--ip`, `--port`, `--mac`, `--user`, `--password`, `--no-scan` | wie bei `read`/`write` | Port 4801 |
| `--seconds` | Dauer des Mitschnitts | 20 |
| `--types` | Kategorien (Komma), z. B. `17,18` = Portalverkehr | alle |
| `--out` | JSONL-Datei (Nummer, Typ, Zeit, IP, Port, P1..P3, Beschreibung, Daten als Hex) | – |

Kategorien (`ProtoDebugMessageType`): 0 Trigger, 1 Error, 2 Message, 3 UartOut,
4 UartIn, 5 TcpIn, 6 TcpOut, 7 TcpDirect, 8 ModemState, 9 TcpAesOut, 10 TcpAesIn,
11 ModemInfo, 12 EMailSms, 13 ADC, 14 PortalInfo, 15 PortalPush, 16 PortalError,
17 TcpPortalIn, 18 TcpPortalOut, 19/20 UartMinibusIn/Out, 21/22 ControllerParams,
23/24 SspModuleInfo/Error.

Rahmenaufbau des Debug-Telegramms (aus `comm_proto.parseDebugMsg`): Kopf (12 Byte),
Nummer (u32), 14 Byte Reserve, Typ (u16), Zeit (u32), bei den Typen
5/6/9/10/17/18 IP (4 Byte, umgekehrte Reihenfolge) + 12 Byte Reserve + Port (u16),
danach Längenbyte + Beschreibung, P1/P2/P3 (je u16), 3 Byte Reserve, Längenfeld
(u16) + Nutzdaten. Enthalten die Nutzdaten `KTWM…`, zeigt `gwctl` den eingebetteten
Rahmen an – so ist der Portalverkehr im Klartext sichtbar (`KTWM1P`/`KTWM1R`).

### 6.6e Mehrere Anlagen: Modbus→JSON-Sammler

Fuer Bestaende ab etwa 20 Anlagen sammelt der Server die Werte ein und stellt sie
als JSON bereit; PHP liest/schreibt darueber, statt selbst Modbus zu sprechen.

**Anlagenregister** (`sites.json`, Pfad ueber `GWCTL_SITES`):

```json
[{ "name": "Haus Nord", "host": "192.168.1.50", "port": 502, "unit": 1,
   "aes": null,
   "register": [{ "fc": "holding", "start": 0, "count": 6 },
                { "fc": "input",   "start": 0, "count": 4 }] }]
```

`name` ist der Schluessel in allen API-Aufrufen, `unit` die Unit-ID des Reglers
hinter dem Gateway (Gateway-Adresse fuer dessen eigene Register), `register` der
Sammelplan je Anlage, `aes` optional das Passwort fuer die (experimentelle)
AES-Huelle.

**API** (Token wie ueberall im Header `X-Auth-Token`):

| Route | Inhalt |
|---|---|
| `POST /v1/sites` | Anlagen mit Host/Port/Unit/Registeranzahl |
| `POST /v1/modbus/read` | `{site, unit?, fc?, start, count}` → `values[]`, 502 bei Modbus-Exception |
| `POST /v1/modbus/write` | `{site, unit?, address, value}` (FC6) |
| `POST /v1/modbus/collect` | `{names?, parallel}` – pollt alle Anlagen, schreibt CSV, liefert Werte und Fehler |
| `POST /v1/stats` | `{site?, hours?}` – min/max/Mittel/letzter Wert je Register aus der CSV |

**CLI**: `gwctl collect [--sites sites.json] [--db gwctl.db] [--csv out.csv] [--parallel 4]`
und `gwctl stats [--site NAME] [--hours 24] [--db gwctl.db]` – beides fuer
systemd-Timer/Cron. Ohne `--db` gilt `GWCTL_DB`, sonst `gwctl.db`.

**Speicherung wahlweise SQLite oder PostgreSQL**

| Umgebung | Bedeutung |
|---|---|
| `GWCTL_STORE` | `sqlite` (Default) oder `postgres`; ohne Angabe wird `postgres` gewaehlt, sobald `GWCTL_PG_CONN` gesetzt ist |
| `GWCTL_DB` | SQLite-Datei (Default `gwctl.db`) |
| `GWCTL_PG_CONN` | Npgsql-Verbindung, z. B. `Host=127.0.0.1;Port=5432;Database=gwctl;Username=gwctl;Password=…` |
| `GWCTL_CSV` | optionaler zusaetzlicher CSV-Export |

Tabellen und Indizes legt der Dienst selbst an (`CREATE TABLE IF NOT EXISTS`),
sowohl in SQLite als auch in PostgreSQL; ein Schemalauf ist nicht noetig.
Fehlt `GWCTL_PG_CONN` bei `GWCTL_STORE=postgres`, bricht der Start mit klarer
Meldung ab.

**SQLite-Schema** (`GWCTL_DB`, WAL-Modus):

```sql
CREATE TABLE messung (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  ts TEXT NOT NULL,              -- ISO-8601 UTC, lexikografisch sortierbar
  anlage TEXT NOT NULL, unit INTEGER NOT NULL,
  funktion TEXT NOT NULL,        -- holding/input/coils/discrete
  start INTEGER NOT NULL, idx INTEGER NOT NULL,   -- idx = Registerversatz, -1 = Fehlerzeile
  wert REAL, fehler TEXT
);
CREATE INDEX idx_messung_anlage_ts ON messung(anlage, ts);
CREATE INDEX idx_messung_reg ON messung(funktion, start, idx);
```

**PostgreSQL-Schema** (identische Spalten, `ts TIMESTAMPTZ`, `id BIGSERIAL`,
`wert DOUBLE PRECISION`, Indizes `idx_messung_anlage_ts` und `idx_messung_reg`).

Ein Lesevorgang mit `count=4` erzeugt vier Zeilen (`idx` 0…3); Fehlschlaege landen
als eine Zeile mit `idx = -1` und `fehler`-Text. Die Statistik wird per SQL
aggregiert (min/max/AVG/letzter Wert); `/v1/stats` liefert zusaetzlich
`zeilen`, `von` und `bis` der Datenbank.

CSV ist nur noch Export: `--csv` bzw. `GWCTL_CSV` schreibt zusaetzlich die alte
`;`-getrennte Datei (`zeit;anlage;unit;funktion;start;anzahl;werte;fehler`).

### 6.6g Regler-Simulation TROVIS 5573

`tools/mock_trovis5573.py` ist ein Modbus-TCP-Server, der einen Heizungs- und
Fernheizungsregler TROVIS 5573 mit **einem Heizkreis** nachbildet – ohne RS485-Adapter und ohne Hardware.
Damit laesst sich die ganze Kette (gwctl -> Speicher -> API -> Oberflaeche) mit
realistischen Werten testen.

```bash
python3 tools/mock_trovis5573.py --port 1602 --unit 255 --log /tmp/trovis.log
# in sites.json:
# {"name":"TROVIS 5573 Sim","host":"127.0.0.1","port":1602,"unit":255,
#  "register":[{"fc":"holding","start":0,"count":13},{"fc":"input","start":0,"count":4}]}
gwctl collect --sites sites.json --db /tmp/trovis.db
```

Eigenschaften: Stationsadresse 255 (Werkseinstellung PA6->P01), FC1/2/3/4/5/6/15/16,
Schreibschutz fuer Istwerte (Exception 3), unbekannte Unit -> Exception 11,
Tagesgang der Aussentemperatur, Vorlauf folgt dem Sollwert, Betriebsstunden und
Brennerstarts laufen mit. Schreibzugriffe werden optional protokolliert.
Registerliste erzeugen: `python3 tools/mock_trovis5573.py --dump md` bzw.
`python3 tools/gen_register_md.py --basis http://<host>:18081 --token <token>`
schreibt `REGISTER.md` inklusive Istwerten. Coils/Discrete landen als 0/1 in der
Historie (genau so viele Werte wie angefordert).

Grenze: Die Registernummern im eingebauten Profil sind eine nachvollziehbare
Annahme, keine Herstellerliste. SAMSON gibt die Registerliste nur auf Anfrage
heraus. Sobald sie vorliegt, wird sie als JSON geladen
(`--profile tools/trovis5573_profil.example.json`) – der Simulator selbst bleibt
unveraendert. Belegt sind nur: Modbus-RTU/TCP-Schnittstelle, Aktivierung ueber
CO6->F01, Stationsadresse 255, Holding-Register lesbar, Sollwerte schreibbar
(EB 5573, Kapitel 16.5 und Anhang A).

### 6.6f Wartung und Tagesverdichtung

Damit die Rohdaten nicht unbegrenzt wachsen, gibt es zwei Stufen:

* **Verdichtung** – Tabelle `messung_tag(tag, anlage, funktion, register, anzahl,
  min, max, mittel)`, gefuellt per `INSERT … SELECT … ON CONFLICT DO UPDATE`
  (in SQLite und PostgreSQL gleich aufgebaut, nur `substr(ts,1,10)` gegen
  `date_trunc('day', ts)`).
* **Retention** – loescht Messwerte aelter als N Tage; Aggregate bleiben erhalten.

| Ausloeser | Wirkung |
|---|---|
| `gwctl aggregate --days 30` | verdichtet die letzten 30 Tage |
| `gwctl retain --days 365` | loescht Rohdaten aelter als 365 Tage |
| `gwctl tagesserie [--site NAME] [--days 30]` | zeigt die Tagesaggregate |
| `GWCTL_AGGREGATE=30` / `GWCTL_RETENTION_DAYS=365` | laufen nach jedem `collect` mit |
| `POST /v1/maintenance {aggregateDays, retentionDays}` | beide Schritte ueber die API |
| `POST /v1/stats/daily {site?, days?}` | Tagesaggregate als JSON |

Empfehlung fuer den Dauerbetrieb: stuendlicher `collect`, taeglich
`aggregate --days 2` und monatlich `retain --days 730` per systemd-Timer.

**In der Oberflaeche** („Datenbank & Statistik“ unterhalb der Anlagen-Karten):
Kopfzeile mit Speicherziel und Zeilenzahl (`96 Zeilen · von – bis`), Buttons
Sammellauf / verdichten (2 T) / aufraeumen (365 T), Filter nach Anlage und
Zeitraum (1 h … 30 d) sowie zwei Tabellen: Rohdaten (Anlage, FC, Register, n,
min, max, Mittel, letzter Wert, scrollbar) und Tagesaggregate (Tag, Anlage,
Register, n, min, max, Mittel, mit eigenem Zeitraum 7–365 Tage). Alle Aktionen
laufen ueber `/v1/stats`, `/v1/stats/daily`, `/v1/modbus/collect` und
`/v1/maintenance` und landen im Protokoll.

**Last**: 20 Anlagen mit je 2–3 Lesevorgaengen pro Minute sind unkritisch; der
Sammler arbeitet mit begrenzter Parallelitaet (`--parallel`) und einer Verbindung
je Anlage pro Lauf. SQLite traegt bei diesem Volumen (grob 600 000 Zeilen/Tag bei
20 Anlagen × 20 Registern × 1/min) viele Monate; fuer mehrere Jahre oder
Jahresauswertungen ist Timescale/PostgreSQL die naechste Stufe – die API bleibt
gleich.

### 6.6d Modbus-TCP-Zugriff (`gwctl modbus`)

Das Gateway ist Modbus-TCP-Server; über die Unit-ID wird entweder das Gateway
selbst (Gateway-Adresse) oder ein Regler dahinter adressiert.

```
gwctl modbus --ip 192.168.1.50 --unit 2 --fc holding --start 0 --count 6
gwctl modbus --ip 192.168.1.50 --unit 2 --set 10=1500
gwctl modbus --ip 192.168.1.50 --unit 1 --fc input --start 0 --count 4
```

| Option | Bedeutung | Default |
|---|---|---|
| `--port` | Modbus-TCP-Port (Gerätefeld `modbus.tcpPort`) | 502 |
| `--unit` | Unit-ID: Gateway-Adresse oder Stationsadresse | 1 |
| `--fc` | `holding`/`hr` (3), `input`/`ir` (4), `coils` (1), `discrete` (2) | holding |
| `--start`, `--count` | Startregister, Anzahl | 0, 4 |
| `--set adresse=wert` | FC6 (einzelnes Holding-Register) | – |
| `--aes <passwort>` | AES-Hülle aktivieren (experimentell, s. u.) | – |
| `--aes-iv <hex>` | Init-Key als Hex; schaltet CBC mit IV = erste 16 Byte frei | – |
| `--aes-mode ecb\|cbc` | Modus erzwingen (ohne `--aes-iv` ist CBC = IV 0) | ecb |
| `--aes-probe` | probiert ECB, CBC(IV=0), CBC(Init-Key) und Klartext durch | – |

Rückgabecodes: 0 ok, 7 Modbus-Exception (Text wird ausgegeben, z. B.
„unzulaessige Adresse“, „Gateway-Pfad nicht verfuegbar“), 2 Transportfehler.

**AES**: Das Gerät kennt laut Konfigurator-Code neben dem Passwort einen
„Modbus AES Init Key“, der dort nur als SHA-256-Hash (32 Byte) gespeichert ist
(`ModbusAesInitKeyHash`); `IsAesModbusOnly` erzwingt Verschlüsselung. Der Client
kann deshalb drei Varianten: ECB mit Key = SHA-256(Passwort), CBC mit IV = 0 und
CBC mit IV = erste 16 Byte des Init-Key-Hashes. `--aes-probe` spielt alle durch
und zeigt, welche eine plausible Antwort liefert.

Verfahren wie bei der Konfigurationsverschlüsselung (AES-256-ECB,
Zero-Padding, Schlüssel = SHA-256(Passwort)). Ob das Gateway für Modbus-TCP
genau diese Hülle erwartet (nur PDU vs. ganzer Rahmen), ist **nicht belegt** –
die Firmware nennt nur „encrypted AES Modbus TCP data (%u bytes)“. Der Schalter
ist deshalb als Experiment gekennzeichnet; gegen eine Klartext-Gegenstelle
meldet der Client sauber „zu kurz für AES“.

**Test ohne Gerät**: `python3 tools/mock_modbus.py --port 1502` liefert Unit 1
(Gateway: Input-Register 0–3 = 1234/5678/0/0) und Unit 2 (Regler: Holding 0–5 =
5512/4780/21/3/0/0, Input 0–2), inklusive Unit-Routing und Exception 2 bei
Adressüberschreitung.

### 6.6c Datei-Upload per FTP (`gwctl upload`)

Das Gerät bringt einen FTP-Server mit (Strings `FTPSRV_STRUCT`, „Passive
FTP-Daten“); der Original-Konfigurator lädt Firmware über
`ftp://<gerät>/firmware.B56`. Derselbe Weg ist jetzt als Einzelbefehl verfügbar:

```
gwctl upload --ip 192.168.1.50 --in firmware.B56 [--remote firmware.B56] \
             [--port 21] [--user ftp] [--password ftp]
```

Binärer, passiver Upload (`FtpWebRequest`, `UseBinary`, `UsePassive`), Ausgabe des
FTP-Status (`226` = gespeichert). Rückgabecode 0 nur bei `226`, sonst 6.
`--remote` akzeptiert jeden Zielnamen – der Gerätepfad für ZBD-Dateien ist nicht
belegt (die Firmware führt eine ZBD-Liste: „refreshed ZBD file list“), daher dort
bewusst frei wählbar.

**Test ohne Gerät**: `python3 tools/mock_ftp.py --port 2121 --dir /tmp/ftpdrop`
ist ein Minimal-FTP-Server (USER/PASS/TYPE/PASV/STOR/QUIT) und legt Uploads
bytegenau im Zielverzeichnis ab.

### 6.6b Konfigurationsmasken (CLI, API, Oberfläche)

Die Felder der Gerätestruktur (`GatewayConfigurationGgw`, 2290 Byte) sind als
benannte Masken verfügbar. Voraussetzung: der Konfigurationsrahmen enthält die
vollständige Struktur (Firmware 2.x, Typ 5015); ältere/kürzere Blöcke liefern
weiterhin nur Rohrahmen.

**CLI**

```
gwctl config --ip 192.168.1.50 --password ***                      # Felder anzeigen (JSON)
gwctl config --ip 192.168.1.50 --password *** --out sicherung.ktc  # + .ktc sichern
gwctl config --ip 192.168.1.50 --password ***      --set lan.statisch=true --set lan.ip=192.168.5.10      --set portal.aktiv=false --set portal.domain1=portal.example.local      --set ntp.aktiv=true --set ntp.server=pool.ntp.org --set ntp.zeitzoneStunden=1      --set meldungen.smtpHost=mail.example.local --set meldungen.smtpAn=admin@example.local      --set modbus.tcpPort=1502
gwctl mkconfig --out default.bin        # Standardstruktur 2303 Byte (für Mock/Tests)
```

Schreibweise `gruppe.feld=wert`; Werte werden als Bool, Ganzzahl, Dezimalzahl
(mit Punkt) oder Text erkannt, Telefonnummern mit `+` bleiben Text. Das Kommando
liest zuerst die aktuelle Konfiguration, ändert nur die genannten Felder und
schreibt den vollständigen Rahmen zurück.

Masken und Felder: `geraet` (name, konfigPasswort, tcpKonfiguration, httpServer),
`lan` (statisch, dhcpServer, ip, subnetz, gateway, dns, dhcpStart), `portal`
(aktiv, domain1/2, port1/2, pushIntervalle[4], keepAlive), `modbus` (master,
rahmenFormat, zeitBroadcast, aesErzwingen, baudRS232, baudRS485, empfangsTimeout,
geraeteAdresse, tcpPort), `ntp` (aktiv, server, zyklus, zeitzoneStunden,
sommerzeit), `meldungen` (smtpHost, smtpPort, smtpBenutzer, smtpPasswort, smtpVon,
smtpAn, samsonsRelay, smsNummer, text1..3, verzoegerung, maxProTag), `experte`
(rs232Baud, rs232Datenbits, rs232Paritaet, rs232Stoppbits, rs485Baud,
rs485Datenbits, rs485Paritaet, rs485Stoppbits, empfangsTimeout, ttlAktiv,
slaveModus), `mbus` (aktiv, startAdresse, verbindungsTimeout, wmzIntervall,
reglerSchluessel, wmzAdressen[3], wmzModus[3], wmzTyp[3]), `tcpWeiterleitung`
(timeout, versuche, blockierZeit, pufferGroesse, domains[], ips[], stations[]) und `analog` (spannung,
schaltpegel, hysterese, richtungAbwaerts). Push-Intervalle laufen als
`portal.pushIntervalle[4]`. Arrays und die Weiterleitungslisten lassen sich über die API
(JSON) und die Oberfläche (JSON-Felder) setzen; die CLI kennt `gruppe.feld` ohne
Index. `tcpWeiterleitung.domains` = `[{host, port}]` (max. 5),
`.ips` = `[{ip, port}]` (max. 55), `.stations` = `[{unit, host}]` (max. 60);
Einträge mit Port 0 bzw. Unit 0 gelten als frei. Schreibgeschützte Felder
(typ, firmware) werden ignoriert.

**API**

| Route | Inhalt |
|---|---|
| `POST /v1/config/read` | zusätzlich `fields` (Objekt) und `fieldsError`, wenn die Struktur nicht passt |
| `POST /v1/config/write` | `fields` statt `config`; Basis wird gelesen, wenn `config` fehlt |
| `POST /v1/config/parse` | `{"config":"<Base64>"}` → `fields` (422 bei fremder Struktur) |
| `POST /v1/config/default` | Standardrahmen (2303 Byte) + `fields` |

Im Experten-Modus sind Baudrate (2400…115200), Parität (N/E/O) und Stoppbits
(1/2) als Auswahllisten hinterlegt; M-Bus-Typ/Modus bleiben Rohzahlen (Zuordnung
siehe EB 5660, 7.6.5).

**Oberfläche**: Karte „Konfigurationsmasken“ mit neun Akkordeons (LAN/DHCP,
Portal inkl. Push-Intervallen, Modbus, Zeit/NTP, Meldungen, Experte/UART, M-Bus,
TCP-Weiterleitung, Relais/Analog). „Standardwerte“ lädt den
Standardrahmen in die Maske, „Masken schreiben“ überträgt die Felder; „Konfiguration
lesen“ füllt die Masken aus dem Gerät.

**Mock**: `python3 tools/mock_device.py --config default.bin` liefert die Struktur
als `L`-Antwort und übernimmt geschriebene Rahmen (`S`).

### 6.7 Weboberfläche (Vue 3 + Bootstrap 5)

Der Dienst liefert unter `/` eine eingebaute Oberfläche aus (kein separater Build,
keine CDN-Abhängigkeit – Vue und Bootstrap sind im Binary eingebettet):

| Route | Inhalt |
|---|---|
| `GET /` bzw. `/index.html` | Oberfläche |
| `GET /app.js` | Vue-Anwendung |
| `GET /style.css` | Zusatzstile |
| `GET /vendor/vue.global.prod.js` | Vue 3 (lokal, ca. 154 KB) |
| `GET /vendor/bootstrap.min.css`, `/vendor/bootstrap.bundle.min.js` | Bootstrap 5.3 |

Die Dateien liegen unter `web/` und werden als `EmbeddedResource` ins Binary
aufgenommen – die Single-File-Auslieferung bleibt also eine einzige Datei.

Aufbau: Kartenraster (Status, Direktverbindung, Suche, Lesen, Schreiben, Batch,
Ergebnisse, Protokoll) statt Reitern – alle Bereiche sind gleichzeitig sichtbar und
über die Kopfleiste erreichbar. Design: hell/dunkel über den Knopf in der Kopfleiste
(`data-bs-theme`), gemerkt in `localStorage` (`gwctl.theme`), Startwert folgt
`prefers-color-scheme`.

Anmeldung: Beim Ausliefern von `/` setzt der Server das Token als Cookie
(`gwctl_token`, `HttpOnly`, `SameSite=Strict`, 12 h) – die Oberfläche arbeitet dann
ohne Eingabe (Anzeige „automatisch angemeldet“). Steuerung über `--web-auth` bzw.
`GWCTL_WEB_AUTH`:

| Wert | Verhalten |
|---|---|
| `auto` (Standard) | Cookie nur für Anfragen von `127.0.0.1`/`::1` |
| `always` | Cookie für jeden Client, der `/` laden kann – bequem im LAN, aber das Token ist damit für alle erreichbar, die die Seite öffnen können |
| `off` | kein Cookie, Token muss im Kopfbereich eingetragen werden |

Das Cookie gilt nur für die Oberfläche; die JSON-API akzeptiert weiterhin
`X-Auth-Token`/`Bearer`, und ohne Cookie **und** ohne Header bleibt sie gesperrt (401).
Ein falsch gespeichertes Token im Browser blockiert nicht, weil Header und Cookie
alternativ geprüft werden.

Manuell (falls `off` oder fremdes Netz): Token im Kopfbereich eingeben, wird in
`localStorage` gespeichert. Danach

- **Anlagen suchen** – Broadcast-Scan, Gerätetabelle, manuelle Anlage per IP/MAC
  („Gerät prüfen“),
- **Konfiguration** – Ziel wählen, lesen (Größe, `.ktc`-Download, Rahmen als Base64
  kopieren), schreiben (Datei-Upload oder Base64),
- **Mehrere Anlagen** – Liste `ip;passwort` je Zeile, „alle prüfen“/„alle lesen“
  über `POST /v1/batch`, Ergebnis mit Einzel-Download,
- **Ergebnisse / Protokoll** – Batch-Ergebnisse mit Einzel-Download sowie die
  letzten Aufrufe und Fehler.

Die Oberfläche selbst ist ungeschützt (nur die API verlangt das Token) – sie
enthält keine Daten, alle Aktionen laufen über `/v1/*`.

### 6.8 `POST /v1/batch`

| Feld | Typ | Pflicht | Bedeutung |
|---|---|---|---|
| `operations` | Liste | ja | Operationen; jede mit `op`, `device`, ggf. `config` |
| `op` | `probe` \| `read` \| `write` | ja | Aktion |
| `device` | Geräteobjekt | ja | Zielanlage |
| `config` | Base64 | bei `write` | Rahmen |

```json
{"operations": [
  {"op":"probe","device":{"ip":"192.168.1.50","noScan":true}},
  {"op":"read","device":{"ip":"192.168.1.51","password":"Kundendienst"}},
  {"op":"write","device":{"ip":"192.168.1.52","password":"Kundendienst"},"config":"S1RX…"}
]}
```

Antwort (Reihenfolge wie Anfrage):

```json
{"ok": true, "results": [
  {"ip":"192.168.1.50","ok":true,"device":{…}},
  {"ip":"192.168.1.51","ok":true,"size":77,"config":"…","ktc":"…"},
  {"ip":"192.168.1.52","ok":false,"error":"…","typ":"Exception"}
]}
```

Ein Fehler bei einer Anlage bricht den Batch **nicht** ab. Jede Operation läuft
mit eigenem Fehlerobjekt; die Gesamtzahl paralleler Operationen begrenzt
`--parallel`, zusätzlich sperrt der Dienst jede Anlage (`ip:port`) exklusiv.

## 7. Datenformate

### 7.1 Protokollrahmen (UDP und TCP)

```
0      4      "KTWM" (0x4B 0x54 0x57 0x4D)
4      1      Protokollversion (0x31 '1', 0x32 '2', 0x34 '4', 0x36 '6', 0x37 '7')
5      1      Nachrichtentyp (ASCII)
6      6      MAC-Adresse des Zielgeräts
12     n      Nutzdaten
12+n   1      0x55 ('U')
```

Über TCP zusätzlich ein 2-Byte-Längenpräfix (Little Endian) vor dem Rahmen.
Ein leeres Telegramm (Länge 0) dient nur dem Verbindungsaufbau.

Nachrichtentypen: `T` Scan, `A` Scan-Antwort, `P` Login-Anforderung,
`Q` Login, `R` Login-Antwort, `L` Konfiguration anfordern,
`K` Konfiguration, `S` Konfiguration schreiben, `X` Quittung,
`U` Update, `D`/`M` Debug, `C`/`Z` General Purpose.

### 7.2 `.ktc`-Datei

```
Byte 0   Dateiversion (1)
Byte 1   Flags: Bit0 verschlüsselt, Bit1 Passwort gehasht
Byte 2   Padgröße (bei Rahmenversion >= 52)
ab 3     vollständiger Rahmen (KTWM … 0x55)
```

Dateiname der Windows-Software: `Config_JJJJMMTT-HHMMSS.ktc`.

### 7.3 Scan-Rahmen

`"KTWM" + '1' + 'T' + 6 x 0x00 + 0x00 0x00 0x55` (9 Byte, UDP 4800).

## 8. PHP-Client

`examples/php_client.php` enthält die Klasse `GwctlClient`.

```php
$client = new GwctlClient('http://server:18080', 'geheim', 30);

$geraete = $client->scan(3);                                  // Liste
$info    = $client->probe('192.168.1.50');                    // Gerät
$config  = $client->readConfig('192.168.1.50', 'Kundendienst');// ['config'=>…, 'ktc'=>…]
$client->writeConfig('192.168.1.50', 'Kundendienst', $config['config']);
$results = $client->batch([
    ['op' => 'read',  'device' => ['ip' => '192.168.1.51', 'password' => 'Kundendienst']],
    ['op' => 'probe', 'device' => ['ip' => '192.168.1.52']],
]);
```

| Methode | Parameter | Rückgabe |
|---|---|---|
| `__construct(string $baseUrl, string $token, int $timeoutSeconds = 30)` | – | Objekt |
| `scan(int $timeout = 3)` | Sekunden | `array` Geräte |
| `probe(string $ip, ?string $mac = null, int $port = 4801)` | – | `array` Gerät |
| `readConfig(string $ip, string $passwort, ?string $mac = null, int $port = 4801)` | – | `array` mit `config`, `ktc`, `size` |
| `writeConfig(string $ip, string $passwort, string $rahmenBase64, ?string $mac = null, int $port = 4801)` | – | `array` mit `geschrieben` |
| `batch(array $operationen)` | Operationen wie 6.8 | `array` Ergebnisse |

Fehler lösen `RuntimeException` mit der Servermeldung aus. Der Client nutzt
curl, wenn die Erweiterung fehlt automatisch PHP-Streams.

## 9. Betrieb und Sicherheit

- **Kein TLS**: Die API überträgt Gerätepasswörter im JSON. Für Fernzugriff
  immer über einen Reverse Proxy mit HTTPS (`deploy/nginx-gwctl.conf.example`)
  und dort zusätzlich das Token prüfen.
- **Token**: `GWCTL_TOKEN` setzen; ohne Token ist die API offen. Mit `--web-auth
  always` erhält jeder, der die Oberfläche laden kann, ein gültiges Cookie – dann
  den Dienst nur im vertrauenswürdigen Netz betreiben oder `auto`/`off` verwenden.
  Datei
  `/etc/gwctl/gwctl.env` mit 0640 root:gwctl schützen.
- **Bind**: standardmäßig `+` (alle Adressen). Auf Managementnetz begrenzen
  (`GWCTL_BIND=10.0.0.5`) oder hinter dem Proxy auf `127.0.0.1`.
- **Rechte**: Der Dienst läuft als `gwctl` ohne Capabilities, mit
  `ProtectSystem=strict` (nur lesend) und leerem `CapabilityBoundingSet`.
- **Ports**: ausgehend TCP 4801, UDP 4800 und beliebiger Quellport; eingehend
  nur der HTTP-Port.
- **Logging**: journald (`journalctl -u gwctl`); Fehler je Anfrage mit
  Zeitstempel, Route, Ausnahmetyp und Meldung.
- **Nebenläufigkeit**: `--parallel` begrenzt Anlagen-Operationen; je `ip:port`
  wird immer nur eine Session gefahren.
- **Zeitlimits**: TCP-Connect 8 s, UDP-Scan 2 s (Geräteauflösung) bzw.
  `timeout`/`GWCTL_SCAN_TIMEOUT` (Scan), Empfang `timeoutMs` (Standard 15 s).

## 10. Fehlersuche

| Symptom | Ursache | Lösung |
|---|---|---|
| `scan` findet nichts | Broadcast im Netz gesperrt | `info`/`read` mit `--ip` (TCP-Direktscan), ggf. `--mac` |
| `Gerät … antwortet weder auf UDP- noch auf TCP-Scan` | Gerät aus, Port blockiert, falsches Netz | IP/Port prüfen, `--mac` setzen, Firewall (TCP 4801) prüfen |
| `Connection timed out` | Ziel nicht erreichbar | 8-s-Connect-Limit; Netz/Route prüfen |
| `Login mehrfach Fehlgeschlagen` | falsches Passwort, Gerät sperrt | Werkspasswort `Kundendienst` bzw. individuelles Passwort; nach Sperre warten |
| `ungueltiges oder fehlendes Token` (401) | Token fehlt/falsch | Header `X-Auth-Token` setzen, Wert aus `/etc/gwctl/gwctl.env` |
| `Address already in use` | Port belegt | anderen `GWCTL_PORT` wählen |
| `Datei enthaelt keinen Konfigurationsrahmen (Typ 'K')` | falsche Datei | nur `.ktc` aus `read` verwenden |
| Server startet nicht unter systemd | falscher Pfad/Rechte | `journalctl -u gwctl -n 50`, `systemctl cat gwctl` |
| `is not executable` bei `systemd-analyze verify` | Binary noch nicht installiert | erwartet vor der Installation; nach `install.sh` erneut prüfen |
| PHP: `Call to undefined function curl_init()` | PHP ohne curl | Client fällt automatisch auf Streams zurück (ab Version dieser Doku) |

## 11. Bekannte Grenzen

- Kein Firmware-Update (`.b66`, FTP/TFTP) – nur Konfiguration lesen/schreiben.
- Kein Debug-Viewer (UDP 4900) und keine Parameter-Einzelbearbeitung; es wird
  immer der komplette Konfigurationsrahmen gelesen bzw. geschrieben.
- Keine Auftragswarteschlange, keine Wiederholungen, keine Persistenz von
  Ergebnissen – der Aufrufer (z. B. PHP) ist für Wiederholung und Ablage
  zuständig.
- Unbekannte Gerätetypen werden als `DeviceGGW` behandelt.
- Kein TLS und keine Benutzerverwaltung in der API (nur ein Token).
- `.ktc`-Dateien werden nicht inhaltlich geprüft, nur der Rahmentyp.

## 12. Anhang: Parameter-Gesamtübersicht

### Kommandozeile

| Befehl | Optionen |
|---|---|
| `scan` | `--timeout`, `--broadcast` |
| `info` | `--ip`, `--port`, `--mac`, `--no-scan` |
| `read` | `--ip`, `--port`, `--mac`, `--no-scan`, `--user`, `--password`, `--out` |
| `write` | `--ip`, `--port`, `--mac`, `--no-scan`, `--user`, `--password`, `--in` |
| `ktc-info` | `--in` |
| `serve` | `--bind`, `--port`, `--token`, `--parallel`, `--scan-timeout` |

### Umgebungsvariablen

`GWCTL_BIND`, `GWCTL_PORT`, `GWCTL_TOKEN`, `GWCTL_PARALLEL`, `GWCTL_SCAN_TIMEOUT`
(Details in Abschnitt 4)

### HTTP-Routen

| Methode | Pfad | Rumpf |
|---|---|---|
| GET | `/health` | – |
| POST | `/v1/scan` | `timeout`, `broadcast` |
| POST | `/v1/device/probe` | Geräteobjekt |
| POST | `/v1/config/read` | Geräteobjekt |
| POST | `/v1/config/write` | `config` + Gerätefelder/`device` |
| POST | `/v1/batch` | `operations[]` |

### Ports

| Port | Protokoll | Richtung | Zweck |
|---|---|---|---|
| 4800/udp | UDP | ausgehend (Broadcast) | Gerätesuche |
| 4801/tcp | TCP | ausgehend | PC-Tool-Session (Login, Konfiguration) |
| 21/tcp | TCP | ausgehend | optional FTP-Update (nicht implementiert) |
| 18080/tcp | TCP | eingehend | gwctl-HTTP-API (konfigurierbar) |
