# gwctl – SAM Gateway Konfigurator für Linux

Kommandozeilen-Port des Windows-Konfigurators (GWconfig 2.4.2). Nutzt die aus
`GWconfig.exe` decompilierten Protokoll- und Konfigurationsklassen unverändert;
ersetzt ist nur die WinForms-Oberfläche.

Vollständige Referenz (alle Parameter, JSON-Felder, Formate, systemd-Betrieb):
`DOKUMENTATION.md`.

## Bauen und starten

```
cd gwctl
dotnet build
dotnet run -- scan --timeout 3
```

Voraussetzung: .NET SDK (getestet mit 9.0.124 / 10.0.115). Kein Windows, kein Wine.

## Befehle

```
gwctl scan  [--timeout 3] [--broadcast 255.255.255.255]
gwctl info  --ip <adresse> [--mac <aa:bb:..>] [--port 4801] [--no-scan]
gwctl read  --ip <adresse> [--mac <aa:bb:..>] --user Admin --password <pw> --out <datei.ktc> [--no-scan]
gwctl write --ip <adresse> --in <datei.ktc> [--user Admin] [--password <pw>] [--no-scan]
gwctl ktc-info --in <datei.ktc>
gwctl config --ip <adresse> [--set gruppe.feld=wert ...] [--json] [--out sicherung.ktc]
gwctl mkconfig --out default.bin
gwctl collect [--sites sites.json] [--csv out/messwerte.csv]   # alle Anlagen pollen
gwctl stats [--site NAME] [--hours 24]                          # min/max/Mittel
gwctl modbus --ip <adresse> [--unit 1] [--fc holding] [--start 0] [--count 4]
gwctl upload --ip <adresse> --in <datei> [--remote firmware.B56] [--port 21]
gwctl selftest
gwctl config --ip <adresse> [--set gruppe.feld=wert ...] [--json] [--out sicherung.ktc]
gwctl mkconfig --out default.bin
gwctl collect [--sites sites.json] [--csv out/messwerte.csv]   # alle Anlagen pollen
gwctl stats [--site NAME] [--hours 24]                          # min/max/Mittel
gwctl modbus --ip <adresse> [--unit 1] [--fc holding] [--start 0] [--count 4]
gwctl upload --ip <adresse> --in <datei> [--remote firmware.B56] [--port 21]
gwctl selftest
gwctl debug --ip <adresse> [--seconds 20] [--types 14,15,16,17,18] [--out debug.jsonl]
```

### Direktverbindung per IP (wenn der Scan nicht funktioniert)

UDP-Broadcast wird in vielen Netzen (Router, Firewall, VLAN, WLAN-Client-Isolation,
Container) verworfen – dann findet `scan` nichts. `read`/`write`/`info` gehen
deshalb in dieser Reihenfolge vor:

1. UDP-Broadcast-Scan (übersprungen mit `--no-scan`),
2. **TCP-Direktscan** an die angegebene Adresse (`connect` auf Port 4801, Rahmen
   `KTWM2T…` = Scan-Typ 2, Antwort liefert MAC, Typ, Firmware, Hardware, Name),
3. MAC aus `--mac`, falls das Gerät auch Scan-Anfragen über TCP ignoriert.

```
gwctl info --ip 192.168.1.50                 # sucht per UDP, sonst per TCP
gwctl info --ip 192.168.1.50 --no-scan       # nur TCP-Direktverbindung
gwctl read --ip 192.168.1.50 --mac 00:11:22:33:44:55 --no-scan \
           --user Admin --password <pw> --out gateway.ktc
```

Der TCP-Direktscan überspringt eintreffende Login-Anforderungen (`P`) und wartet
bis zur Scan-Antwort (`A`), damit der Verbindungsaufbau nicht an der ersten
Fremdnachricht scheitert.

- **scan** sendet den Broadcast-Rahmen (`KTWM1T…0x55`) an UDP 4800 und listet
  Antworten mit MAC, Typ, Firmware, Hardware, Name und Login-Hazard.
- **read** baut die TCP-Session (Port 4801) auf, meldet sich mit Challenge/Response
  an (SHA-256(Passwort) + Zufallszahl, zwei CRC32), fordert den
  Konfigurationsrahmen an und speichert ihn im `.ktc`-Format.
- **write** schickt den gespeicherten Rahmen als `S`-Telegramm und wartet auf die
  Quittung `X`.
- **config** liest und schreibt die Konfigurationsfelder (Masken: lan, portal,
  modbus, ntp, meldungen, analog, geraet) über `--set gruppe.feld=wert`;
  `mkconfig` erzeugt eine Standardstruktur (2303 Byte) für Mock/Tests.
- **collect/stats** sammeln Modbus-Werte aller Anlagen aus `sites.json`
  (Vorlage: `sites.json.example`) in SQLite (`GWCTL_DB`) oder PostgreSQL
  (`GWCTL_STORE=postgres`, `GWCTL_PG_CONN=…`; Tabellen legt der Dienst an),
  optional zusaetzlich CSV, und aggregieren sie; das PHP-Beispiel
  `examples/php_modbus.php` zeigt Lesen, Schreiben und Statistik über die API.
- **AGENT_API.md** beschreibt für einen Agenten die JSON-API, die simulierten
  Gateways GW-A/GW-B, Registerkarten, Schreibregeln und Abnahmetests.
- **tools/mock_gateway.py** simuliert ein SAM-Gateway (Unit 1) samt Reglern
  dahinter (Unit 2..n); zwei Instanzen laufen als GW-A (1702) und GW-B (1703).
- **tools/mock_trovis5573.py** simuliert einen TROVIS-5573-Regler als
  Modbus-TCP-Server (Stationsadresse 255, Tagesgang, schreibbare Sollwerte) –
  fuer Tests ohne Hardware; Profil per JSON austauschbar.
- **debug** abonniert den Debug-Stream des Geräts (Trigger `D`, Rahmen `M`):
  Kategorien, IP/Port, P1–P3, Beschreibung und Nutzdaten; eingebettete
  `KTWM…`-Rahmen werden benannt. Kategorien 17/18 liefern den Portalverkehr im
  Klartext, `--out` schreibt JSONL.
- **ktc-info** zeigt Dateiversion, Flag-Byte (`verschlüsselt`, gehashter Schlüssel),
  Kopfdaten und Nutzdatenlänge.

## Als systemd-Dienst betreiben

```bash
./build_all.sh                        # Linux x64 + Windows x64 nach dist/
sudo ./deploy/install.sh dist/linux-x64/gwctl
systemctl status gwctl
```

`deploy/install.sh` legt den Systembenutzer `gwctl` an, installiert das Binary nach
`/opt/gwctl/gwctl`, erzeugt `/etc/gwctl/gwctl.env` mit Zufallstoken und aktiviert
`gwctl.service` (gehärtet, `Restart=always`, Logs im journald).
Konfiguration ausschließlich über `/etc/gwctl/gwctl.env`:
`GWCTL_BIND`, `GWCTL_PORT`, `GWCTL_TOKEN`, `GWCTL_WEB_AUTH`, `GWCTL_PARALLEL`, `GWCTL_SCAN_TIMEOUT`;
Priorität CLI > Umgebungsvariable > Standardwert.
Details und Update/Deinstallation: `DOKUMENTATION.md`, Abschnitt 3.

## Weboberfläche

`/` liefert eine eingebaute Vue-3-/Bootstrap-5-Oberfläche (im Binary eingebettet,
keine CDN-Abhängigkeit): Anlagen suchen, prüfen, Konfiguration lesen/schreiben,
Batch über mehrere Anlagen, Ergebnisse und Protokoll – als Kartenraster, mit
Hell-/Dunkel-Umschaltung (Knopf in der Kopfleiste, Auswahl wird gespeichert).
Meldeanmeldung: Der Server setzt beim Laden von `/` das Token als Cookie
(`--web-auth auto|always|off`, Standard `auto` = nur localhost), die Oberfläche
zeigt dann „automatisch angemeldet“. Manuell lässt sich das Token weiterhin im
Kopfbereich eintragen.
Quellen: `web/index.html`, `web/app.js`, `web/style.css`, `web/vendor/`.

## Server-Modus (JSON-API für PHP und andere Clients)

```
gwctl serve --bind 0.0.0.0 --port 18080 --token <geheim> [--parallel 4] [--scan-timeout 3]
```

- Auth: Header `X-Auth-Token: <geheim>` oder `Authorization: Bearer <geheim>`.
  Ohne `--token` (bzw. `GWCTL_TOKEN`) wird **nicht** geprüft – nur im lokalen Netz
  hinter einer Firewall betreiben.
- Ein Gerät (IP:Port) wird immer nur von einer Session gleichzeitig bearbeitet
  (Sperre je Gerät), zusätzlich begrenzt `--parallel` die Gesamtzahl.

| Route | Rumpf | Antwort |
|---|---|---|
| `GET /health` | – | `{"ok":true,"dienst":"gwctl","laufend":0}` |
| `POST /v1/scan` | `{"timeout":3,"broadcast":"255.255.255.255"}` | `{"ok":true,"devices":[…]}` |
| `POST /v1/device/probe` | `{"ip":"…","port":4801,"mac":null,"noScan":false}` | `{"ok":true,"device":{…}}` |
| `POST /v1/config/read` | `{"ip":"…","user":"Admin","password":"…","noScan":false,"timeoutMs":20000}` | `{"ok":true,"size":77,"config":"<base64 Rahmen>","ktc":"<base64 .ktc>"}` |
| `POST /v1/config/write` | `{"ip":"…","password":"…","config":"<base64 Rahmen>"}` | `{"ok":true,"geschrieben":77}` |
| `POST /v1/batch` | `{"operations":[{"op":"read","device":{…}},{"op":"probe","device":{…}},{"op":"write","device":{…},"config":"…"}]}` | `{"ok":true,"results":[…]}` |

Fehler kommen als `{"ok":false,"error":"…","typ":"…"}` mit HTTP 400/401/404.
`config` ist der rohe Protokollrahmen (`KTWM…0x55`), `ktc` derselbe Inhalt im
`.ktc`-Dateiformat – für das Zurückschreiben wird `config` verwendet.

Beispiel mit curl:

```
curl -s -H 'X-Auth-Token: geheim' -H 'Content-Type: application/json' \
     -d '{"ip":"192.168.1.50","noScan":true}' http://server:18080/v1/device/probe

curl -s -H 'X-Auth-Token: geheim' -H 'Content-Type: application/json' \
     -d '{"ip":"192.168.1.50","password":"Kundendienst"}' \
     http://server:18080/v1/config/read
```

PHP-Client: `examples/php_client.php` (Klasse `GwctlClient` mit `scan`, `probe`,
`readConfig`, `writeConfig`, `batch`; nutzt curl, fällt auf PHP-Streams zurück).
Aufruf:

```
GWCTL_TOKEN=geheim GWCTL_TARGETS="192.168.1.50:Kundendienst,192.168.1.51:Kundendienst" \
  php examples/php_client.php
```

Sicherheit: die API spricht **kein TLS** und überträgt Gerätepasswörter im JSON –
hinter einem Reverse Proxy (nginx/Apache mit HTTPS) betreiben, Token setzen und
die Bind-Adresse auf das Managementsnetz begrenzen.

## Aufbau

```
Program.cs                     CLI, Scan, Session-Aufbau, read/write/ktc-info
src/proto/                     Protokollklassen (unverändert aus dem Decompilat)
src/cls/                       Geräte-/Konfigurationsmodell (unverändert, ohne UI-Dateien)
src/b66/                       B66Utils (XML-Modell des .b66-Containers)
src/comm/comm_proto.cs         Rahmen- und Telegrammbau (unverändert)
src/comm/DeviceConnection.cs   Verbindungszustand (unverändert)
src/comm/DeviceTcpSession.cs   TCP-Transport mit 2-Byte-Längenpräfix (unverändert)
src/comm/DeviceUdpSession.cs   UDP-Transport (unverändert)
src/comm/DeviceConnectionSession.cs   NEU: Ersatz der UI-behafteten Basisklasse
src/xml/xmlLang_stub.cs        NEU: Minimalersatz für Sprachdateien/Registry
tools/mock_device.py           Mock-Gateway zum Testen ohne Hardware
```

Ersetzt bzw. entfernt wurden nur Dateien, die WinForms, `System.Drawing` oder die
Windows-Registry brauchen: `GWconfig.view/*`, `comm_tcp`, `comm_udp`, `CommConfig`,
`CommDebug`, `CommUpdate*`, `CommSignalStrengthIndicator`, `xmlLang`,
`xmlDebugDump`, `LogListBox`, `CheckedComboBox`, `ControlExtension`, `Tester`,
`ExtGwComm`, `GeraetTcpSession`.

## Test ohne Gerät

```
python3 tools/mock_device.py        # Terminal 1: UDP 4800 + TCP 4801
cd gwctl && dotnet run -- scan      # Terminal 2
```

Erwartete Ausgabe (verifiziert):

```
Scan gesendet an 255.255.255.255:4800 (9 Byte), warte 2s ...
  00:11:22:33:44:55  Typ 5015  FW 2.53.0  HW 131  IP <host>  Name 'Mock-Gateway'  LoginHazard 0x0000
1 Gerät(e) gefunden
```

```
read  -> Anmeldung erfolgreich / Konfiguration empfangen: 77 Byte / gespeichert
write -> Anmeldung erfolgreich / Quittung: 13 Byte (Typ 'X')
```

## Grenzen des Ports

- Kein Firmware-Update (`.b66`/FTP/TFTP) – die Update-Klassen hängen an der
  GUI-Orchestrierung.
- Kein Debug-Viewer (der Debug-Stream ist ein Abo über UDP 4900; die
  Meldungsformatierung braucht die Sprachdateien).
- Keine LAN-Suche über Adressbereiche (nur Broadcast-Scan).
- `write` sendet den Rohrahmen aus der `.ktc`; eine inhaltliche Bearbeitung der
  Parameter (wie im GUI) ist nicht implementiert.
- Unbekannte Gerätetypen werden als `DeviceGGW` behandelt.

## Bezug zum Gesamtprojekt

Siehe `../firmware_analyse/CONFIGURATOR_PROTOKOLL.md` für Ports, Rahmenformat,
Nachrichtentypen, Login-Verfahren und das `*.ktc`-Format.
