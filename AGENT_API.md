# Anweisung für einen Agenten: gwctl-JSON-API nutzen (Testumgebung mit simulierten Gateways)

Diese Anweisung beschreibt, wie ein Agent die Werte der simulierten Gateways über
die HTTP-JSON-API liest, schreibt, historisiert und auswertet. Sie ist auf die
laufende Testumgebung zugeschnitten und nennt überall die echten Namen, Ports und
Skalierungen. Nichts davon muss geraten werden.

Stand der Umgebung: 2026-12-09, Proxy 10.8.0.3 (VPN 10.8.0.0/24).

---

## 1. Zugang

| Umgebung | Basis-URL | Token | Speicher |
|---|---|---|---|
| Testserver Proxy (maßgeblich) | `http://10.8.0.3:18081` | `prueftoken` | SQLite `/root/gwctl-test/gwctl.db` |
| Testserver lokal | `http://127.0.0.1:18080` | `aP8gjLfzdB5YRBpg0p` | PostgreSQL `127.0.0.1:55432/gwctl` |

**Adressierung: immer `ip` + `unit`** (IP des Gateways, Unit des Geräts dahinter).
`site` (Name) wird noch akzeptiert, ist aber Altweg – bei abweichenden Angaben
gewinnt `ip`.

Auth: jeder `/v1/*`-Aufruf braucht den Header `X-Auth-Token: <token>`
alternativ `Authorization: Bearer <token>`. `GET /health` ist frei.

Alle `/v1/*`-Routen sind **POST mit JSON-Rumpf**, auch die reinen Lesezugriffe.
Fehlt der Token: HTTP 401 `{"ok":false,"error":"ungueltiges oder fehlendes Token"}`.

Mindestprüfung vor jeder Arbeit:

```bash
curl -s http://10.8.0.3:18081/health
# {"ok":true,"dienst":"gwctl"}
```

---

## 2. Anlagenregister (was ist da, welche Unit ist was)

`POST /v1/sites` mit `{}` liefert alle Anlagen. Aktueller Bestand (9):

| Name | Host:Port | Unit | Inhalt |
|---|---|---|---|
| HZ-D22 Regler 22 | 172.30.66.15:502 | 22 | **echter** TROVIS 5573 am echten Gateway (verifiziert) |
| TROVIS 5573 Sim | 127.0.0.1:1602 | 255 | Regler-Simulation (ein Heizkreis) |
| GW-A Gateway | 127.0.0.1:1702 | 1 | simuliertes Gateway GW-A, Statusregister |
| GW-A HK1 | 127.0.0.1:1702 | 2 | Regler 1 hinter GW-A |
| GW-A HK2 | 127.0.0.1:1702 | 3 | Regler 2 hinter GW-A |
| GW-B Gateway | 127.0.0.1:1703 | 1 | simuliertes Gateway GW-B |
| GW-B HK1 | 127.0.0.1:1703 | 2 | Regler 1 hinter GW-B |
| GW-B HK2 | 127.0.0.1:1703 | 3 | Regler 2 hinter GW-B |
| GW-B HK3 | 127.0.0.1:1703 | 4 | Regler 3 hinter GW-B |

Merksatz: **Name = Anlage** (Schlüssel in API und Datenbank), **Host:Port =
Gateway**, **Unit = Gerät am Bus dahinter**. Zwei Gateways unterscheiden sich über
Host:Port, mehrere Regler an einem Gateway über die Unit. Namen sind eindeutig
(doppelt = Fehler beim Lesen des Registers).

Achtung bei Unit-Wahl: Am echten Gateway ist **Unit 22** der Regler. Anfragen mit
Unit 1 enden dort mit Exception 11 („Gateway-Pfad nicht verfügbar“), weil am Bus
kein Gerät 1 antwortet. Solche Einträge wurden entfernt.

Unterschied GW-A / GW-B: GW-B hat drei Regler statt zwei, einen anderen
Außentemperatur-Offset (+6 °C) und andere Sollwerte (55/61/67 °C).

---

## 3. Registerkarten

### 3.1 Gateway (Unit 1), Holding-Register, FC3

| Reg | Name | Skalierung | Zugriff |
|---:|---|---|---|
| 0 | Firmware | major*256+minor, z. B. 517 = 2.5 | r |
| 1 | Gerätetyp | 5015 = TCPGW (SAM HOME), 5014 = GPRSGW | r |
| 2 | Seriennummer low | Rohwert | r |
| 3 | Seriennummer high | Rohwert | r |
| 4 | Betriebsstunden | h | r |
| 5 | Modbus-Anfragen | Zähler (16 bit) | r |
| 6 | Modbus-Fehler | Zähler (16 bit) | r |
| 7 | Portalverbindung | 0/1 | r |
| 8 | Anzahl Regler-Units | Anzahl | r |
| 9 | M-Bus-Version | 0x0102 = 1.2 | r |
| 10 | CRC-Fehler | Zähler | r |
| 11 | AES erzwungen | 0/1 | r |

Zusätzlich: `input` 0 = Betriebsstunden, 1 = Modbus-Anfragen;
`coils` 163 = TCP-Konfiguration (0/1). Über die JSON-API ist dieser Coil derzeit
nur lesbar, nicht schreibbar – `/v1/modbus/write` arbeitet ausschließlich mit
FC6 auf Holding-Registern.

### 3.2 Regler (Unit 2..4), Holding, FC3

| Reg | Name | Skalierung | Zugriff |
|---:|---|---|---|
| 0 | Aussentemperatur | 0,1 °C, signed | r |
| 1 | Vorlauf | 0,1 °C, signed | r |
| 2 | Rücklauf | 0,1 °C, signed | r |
| 3 | Raumtemperatur | 0,1 °C, signed | r |
| 4 | Sollwert Vorlauf | 0,1 °C, signed | **rw** |
| 5 | Betriebsart | 0 Aus, 1 Automatik, 2 Tag, 3 Nacht, 4 Absenken, 5 Hand | **rw** |
| 6 | Trinkwassertemperatur | 0,1 °C, signed | r |
| 7 | Sollwert Trinkwasser | 0,1 °C, signed | **rw** |

`input` 0..2 spiegeln Vorlauf/Rücklauf/Außentemperatur, `coils` 0 = Pumpe.
Negative Temperaturen kommen als Zweierkomplement (0xFF9C = −10,0 °C).

---

## 4. Endpunkte

### 4.1 `POST /v1/sites`
Rumpf `{}` → Liste (siehe Abschnitt 2).
```json
{"ok":true,"count":10,"sites":[{"name":"GW-A HK1","host":"127.0.0.1","port":1702,"unit":2,"register":3}]}
```

### 4.2 `POST /v1/modbus/read`
Standard: `ip` + `unit` (+ optional `port`).

```
{"ip":"172.30.66.15","unit":22,"fc":"holding","start":0,"count":8}
{"ip":"127.0.0.1","unit":255,"fc":"holding","start":0,"count":8}
{"ip":"172.30.66.15","fc":"holding","start":0,"count":8}   # ok, wenn nur eine Anlage auf der IP
```

Bei mehrdeutiger IP antwortet der Server mit HTTP 400 und listet alle Kandidaten
(`name (unit n)`); bei unbekannter IP nennt er die bekannten `host:port/unit`.
Jede Antwort enthält das aufgelöste `site`-Feld, damit die Zuordnung sichtbar ist.
`fc`: `holding` (FC3), `input` (FC4), `coils` (FC1), `discrete` (FC2).
Antwort 200 (frisch gelesen):
```json
{"ok":true,"site":"HZ-D22 Regler 22","unit":22,"fc":"holding","start":0,
 "values":[5573,10,260,71],
 "cached":false,"alterSekunden":0}
```
Kommt die Antwort aus dem Cache, ist `cached:true` und `alterSekunden` nennt das
Alter in Sekunden. Frisch erzwingen: `"force":true` im Rumpf.
Bei `fc: "coils"`/`"discrete"` stehen die Bits zusätzlich als 0/1 in `values` und
roh in `bits`:
```json
{"ok":true,"site":"HZ-D22 Regler 22","unit":22,"fc":"coils","start":0,"count":16,
 "values":[0,0,1,1,0,0,0,0,0,0,0,0,0,0,0,0],
 "bits":[false,false,true,true,false,false,false,false,false,false,false,false,false,false,false,false]}
```

Modbus-Exception → **HTTP 502** mit `ok:false` und `error` (z. B. „Slave besetzt“,
„unzulaessige Adresse“). Unbekannte Anlage → **HTTP 400**.

Alles auf einmal (Holding-Blöcke + Coils) liefert die CLI:
`gwctl dump --ip <host> --unit 22 --holding "0:80,100:16" --coils "0:16"`.

### 4.3 `POST /v1/modbus/write` (Schreiben, FC6 oder FC16)

Adressierung wie beim Lesen: **`ip` + `unit`** (bei mehreren Anlagen auf derselben
IP zusätzlich `port`). `site` als Name funktioniert weiter, `ip` hat Vorrang.

**Einzelwert (FC6 Write Single Register)**
```json
{"ip": "127.0.0.1", "port": 1702, "unit": 2, "address": 4, "value": 620}
```
Antwort 200:
```json
{"ok": true, "site": "GW-A HK1", "address": 4, "value": 620, "values": null}
```

**Mehrere Werte am Stück (FC16 Write Multiple Registers)**
```json
{"ip": "127.0.0.1", "port": 1702, "unit": 2, "address": 4, "values": [620, 2]}
```
Schreibt 620 nach Register 4 und 2 nach Register 5 (Sollwert 62,0 °C,
Betriebsart Tag). `values` hat Vorrang vor `value`.
Antwort 200:
```json
{"ok": true, "site": "GW-A HK1", "address": 4, "value": 620, "values": [620, 2]}
```

**Ablauf, den ein Agent einhalten sollte**
1. vorher lesen (`/v1/modbus/read` mit `ip`/`unit`)
2. schreiben (FC6 oder FC16)
3. kurz warten (Simulator: ~1 s Takt) und gegenlesen
4. erst dann den Wert als gesetzt melden
Der Schreibzugriff verwirft automatisch die Cache-Einträge der Anlage, das
Gegenlesen geht also wirklich auf den Bus.

**Fehlerfälle**

| Fall | Antwort |
|---|---|
| `ip` mehrdeutig, `unit`/`port` fehlt | HTTP 400, Liste der Kandidaten mit Port und Unit |
| `ip` unbekannt | HTTP 400, Liste der bekannten `host:port/unit` |
| Register nicht schreibbar / außerhalb des Bereichs | HTTP 502 `"unzulaessiger Wert"` |
| Adresse existiert nicht | HTTP 502 `"unzulaessige Adresse"` |
| Gerät kann FC6/FC16 nicht | HTTP 502 `"unzulaessige Funktion"` |
| kein `ip` und kein `site` | HTTP 400 `"ip (mit unit) oder site erforderlich"` |

**Echtes Gerät HZ-D22 (172.30.66.15, Unit 22):** unterstützt kein FC6/FC16 –
jeder Schreibversuch endet mit HTTP 502 `"unzulaessige Funktion"`. Der Regler ist
rein lesend; geschrieben werden kann nur auf den Simulatoren.

**Beispiele**
```bash
# Einzelwert
curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \
  -d '{"ip":"127.0.0.1","port":1702,"unit":2,"address":4,"value":620}' \
  http://10.8.0.3:18081/v1/modbus/write

# mehrere Werte
curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \
  -d '{"ip":"127.0.0.1","port":1702,"unit":2,"address":4,"values":[620,2]}' \
  http://10.8.0.3:18081/v1/modbus/write

# echtes Gerät: erwartet 502 unzulaessige Funktion
curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \
  -d '{"ip":"172.30.66.15","unit":22,"address":5,"value":1}' \
  http://10.8.0.3:18081/v1/modbus/write
```

### 4.4 `POST /v1/modbus/collect`
Rumpf: `{}`, `{"ips":["172.30.66.15"],"parallel":4}` (empfohlen) oder als Altweg
`{"names":["GW-A HK1"],"parallel":4}`
Pollt alle (oder die genannten) Anlagen, schreibt die Werte in die Datenbank und
liefert die Messungen zurück.
```json
{"ok":false,"anlagen":10,"messungen":30,"werte":111,"fehler":3,
 "db":"sqlite:/root/gwctl-test/gwctl.db","csv":null,
 "daten":[{"anlage":"GW-A Gateway","unit":1,"fc":"holding","start":0,
           "values":[...],"size":12,"error":null}]}
```
`ok` ist nur dann true, wenn **keine** Anlage einen Fehler hatte. In der
Testumgebung ist `ok` deshalb dauerhaft false (HZ-D22 antwortet nicht) – für
Auswertungen `fehler` und `daten[].error` verwenden, nicht `ok`.

### 4.5 `POST /v1/stats`
Rumpf: `{"ip":"172.30.66.15","unit":22,"hours":24}` (alle Felder optional; ohne
`ip`/`site` über alle Anlagen).
Aggregiert die Rohdaten: min, max, Mittel, letzter Wert je Register.
```json
{"ok":true,"count":11,"db":"sqlite:/root/gwctl-test/gwctl.db","zeilen":1234,
 "von":"2026-12-08T23:53:41Z","bis":"2026-12-09T02:10:00Z",
 "stats":[{"anlage":"GW-A HK1","funktion":"holding","register":1,
           "anzahl":42,"min":548,"max":572,"mittel":561.3,"letzter":568}]}
```
`register` ist die absolute Registernummer (start + Versatz).

### 4.6 `POST /v1/stats/daily`
Rumpf: `{"ip":"172.30.66.15","unit":22,"days":7}` → Tagesaggregate, je Tag ein Eintrag:
`{anlage, funktion, register, tag:"2026-12-09", anzahl, min, max, mittel}`.

### 4.7 `POST /v1/maintenance`
Rumpf: `{"aggregateDays":2,"retentionDays":730}` – verdichtet die letzten N Tage
in die Tagesaggregate und löscht Rohdaten älter als M Tage.
Antwort: `{"ok":true,"aggregates":18,"deleted":0,"zeilen":1234,...}`.

### 4.8 `POST /v1/cache`
Kurzzeit-Cache inspizieren oder leeren.

```json
{}                                        → {"ok":true,"eintraege":3,"ttl":5,
                                             "aktiv":true,"schluessel":["HZ-D22 Regler 22|22|holding|0|4", ...]}
{"action":"clear"}                        → {"ok":true,"entfernt":3,"ttl":5}
{"action":"clear","site":"GW-A HK1"}      → nur die Einträge dieser Anlage
```

Der Cache hält Leseergebnisse **5 Sekunden** (`GWCTL_CACHE_TTL`, 0 = aus),
Schlüssel ist `Anlage|Unit|Funktion|Start|Anzahl`. Schreibzugriffe über
`/v1/modbus/write` verwerfen die Einträge der betroffenen Anlage; `collect` liest
immer frisch und füllt den Cache nicht. Der Cache ist pro Serverprozess – bei zwei
Instanzen (lokal/Proxy) gibt es zwei getrennte Caches.

### 4.9 `POST /v1/status` und `POST /v1/status/set` (Erreichbarkeit)

Der Dienst führt Buch, welche Anlage zuletzt geantwortet hat. Nach
`GWCTL_PAUSE_NACH` Fehlversuchen in Folge (Standard 3) stoppt die Aufzeichnung
für diese Anlage; ein erfolgreicher Lesezugriff oder ein API-Aufruf nimmt sie
wieder auf. Pausierte Anlagen werden nur alle `GWCTL_PROBE_SEKUNDEN`
(Standard 300) angetastet.

```json
POST /v1/status   {}
200 {"ok":true,"count":9,"pauseNach":3,"status":[
      {"name":"HZ-D22 Regler 22","host":"172.30.66.15","port":502,"unit":22,
       "letzterErfolg":"2026-12-09T13:48:12Z","fehlversuche":0,"aufzeichnung":true},
      {"name":"HZ-D22_C","host":"172.30.66.15","port":4801,"unit":11,
       "letzterFehler":"2026-12-09T13:40:02Z","letzteMeldung":"Connection refused",
       "fehlversuche":3,"aufzeichnung":false,"pausiertSeit":"2026-12-09T13:40:02Z"}]}
```

```json
POST /v1/status/set {"ip":"172.30.66.15","port":4801,"unit":11,"aufzeichnung":true}
200 {"ok":true,"ip":"172.30.66.15","port":4801,"unit":11,"aufzeichnung":true}
```

Aufzeichnung stoppen/heben wirkt sofort beim nächsten Sammellauf. Ein
erfolgreicher Lese- oder Schreibzugriff auf eine pausierte Anlage hebt die Pause
automatisch auf.

### 4.10 Weitere Routen (vorhanden, für diese Aufgabe nicht nötig)
`/v1/scan`, `/v1/device/probe`, `/v1/config/read`, `/v1/config/write`,
`/v1/config/default`, `/v1/batch` – sprechen das SAM-Session-Protokoll (KTWM,
Port 4801), nicht Modbus.

Alles auf einmal (Holding-Blöcke + Coils) liefert die CLI:
`gwctl dump --ip <host> --unit 22 --holding "0:80,100:16" --coils "0:16"`.

---

## 5. Schreibregeln (wichtig, sonst Datenmüll)

1. Nur Register 4, 5, 7 sind schreibbar. Alles andere liefert Exception 03.
2. Sollwerte als Zehntelgrad senden: 62,0 °C = `620`; Wertebereich 20–95 °C
   (200–950), Trinkwasser 20–90 °C (200–900).
3. Betriebsart nur 0–5.
4. Erst lesen, dann schreiben, dann gegenlesen (Write-Verify):
   ```bash
   curl -s -H "X-Auth-Token: T" -H 'Content-Type: application/json' \
        -d '{"site":"GW-A HK1","address":4,"value":620}' \
        http://10.8.0.3:18081/v1/modbus/write
   curl -s -H "X-Auth-Token: T" -H 'Content-Type: application/json' \
        -d '{"site":"GW-A HK1","fc":"holding","start":4,"count":1}' \
        http://10.8.0.3:18081/v1/modbus/read
   ```
5. Keine Schreibversuche im Minutentakt – der Sammler schreibt ausschließlich
   historische Messwerte, nie Sollwerte.

---

## 6. Datenmodell (für Auswertungen direkt aus der DB)

Tabelle `messung` (SQLite und PostgreSQL identisch):

| Spalte | Bedeutung |
|---|---|
| `id` | laufende Nummer |
| `ts` | Zeitstempel UTC (ISO-8601) |
| `anlage` | Name aus sites.json (der Schlüssel!) |
| `unit` | Unit-ID |
| `funktion` | holding / input / coils / discrete |
| `start`, `idx` | Startadresse des Lesevorgangs und Versatz; `idx = -1` bedeutet Fehlerzeile |
| `wert` | Messwert (REAL), bei Fehlerzeile NULL |
| `fehler` | Fehlertext bei Fehlerzeile |

Tabelle `messung_tag`: `tag, anlage, funktion, register, anzahl, min, max, mittel`
(Primärschlüssel über die ersten vier Spalten, wird per UPSERT aktualisiert).

Direktabfrage auf dem Proxy:
```bash
ssh root@10.8.0.3 'sqlite3 /root/gwctl-test/gwctl.db \
  "select anlage,count(*) from messung where ts > datetime(\"now\",\"-1 hour\") group by anlage;"'
```

---

## 7. Rezepte

### 7.1 Alle 60 s erfassen (läuft bereits)
Systemd auf dem Proxy: `gwctl-trovis-collect.timer` → `collect --aggregate 2
--retention 730`. Prüfen: `systemctl list-timers gwctl-trovis-collect.timer`.

### 7.2 Kennzahlen je Anlage (Python, ohne Zusatzpakete)
```python
import json, urllib.request

BASIS, TOKEN = "http://10.8.0.3:18081", "prueftoken"

def ruf(pfad, rumpf):
    anfrage = urllib.request.Request(BASIS + pfad, data=json.dumps(rumpf).encode(),
                                     headers={"Content-Type": "application/json",
                                              "X-Auth-Token": TOKEN})
    try:
        with urllib.request.urlopen(anfrage, timeout=15) as a:
            return json.load(a)
    except urllib.error.HTTPError as e:
        return json.load(e)          # 400/502 liefern ebenfalls JSON

anlagen = ruf("/v1/sites", {})["sites"]
for a in anlagen:
    if a["name"].startswith("HZ-D22"):
        continue                      # echtes Gerät antwortet nicht
    daten = ruf("/v1/stats", {"ip": a["host"], "unit": a["unit"], "hours": 24})
    if not daten.get("ok"):
        print(a["name"], "Fehler:", daten.get("error")); continue
    for s in daten["stats"]:
        if s["register"] in (0, 1, 2):        # außen, vorlauf, rücklauf
            print(f'{s["anlage"]:14} Reg {s["register"]}  '
                  f'mittel {s["mittel"]/10:5.1f} °C  letzter {s["letzter"]/10:5.1f} °C')
```

### 7.3 Störung erkennen
Register 9 (`Sammelstoerung`) im Gateway-Block und die Fehlerzähler 6/10 prüfen:
```python
g = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "unit": 1, "fc": "holding", "start": 0, "count": 12})
stoerung, modbus_fehler, crc = g["values"][9], g["values"][6], g["values"][10]
```

### 7.4 Verlauf eines Sollwertsprungs prüfen
```python
vorher = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "unit": 2, "fc": "holding", "start": 4, "count": 1})["values"][0]
ruf("/v1/modbus/write", {"ip": "127.0.0.1", "unit": 2, "address": 4, "value": 620})
ruf("/v1/modbus/collect", {"ips": ["127.0.0.1"], "parallel": 1})
spaeter = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "unit": 2, "fc": "holding", "start": 4, "count": 1})["values"][0]
assert spaeter == 620, (vorher, spaeter)
```

### 7.5 PHP
`examples/php_modbus.php` nutzt genau diese Endpunkte (Anlagenliste, Lesen,
Schreiben, Sammellauf, Statistik) und funktioniert ohne curl-Extension.

---

## 8. Fehlerbilder

| Symptom | Ursache | Reaktion |
|---|---|---|
| HTTP 401 | Token fehlt/falsch | Token prüfen, Header exakt `X-Auth-Token` |
| HTTP 400 `Anlage 'x' nicht im Register` | Name falsch geschrieben (Groß-/Kleinschreibung ist egal, Leerzeichen nicht) | `/v1/sites` lesen |
| HTTP 502 `Slave besetzt` (HZ-D22) | echtes Gateway verweigert Modbus im Werkszustand | ignorieren oder Anlage aus der Auswertung nehmen |
| HTTP 502 `unzulaessiger Wert` | Schreibzugriff auf r-Register oder Wert außerhalb des Bereichs | Registerkarte prüfen |
| HTTP 502 `unzulaessige Adresse` | Register hinter dem Ende der Bank | `count`/`start` prüfen |
| HTTP 502 `Gateway-Pfad nicht verfuegbar` | Unit existiert am Gateway nicht | Unit-Zuordnung aus Abschnitt 2 |
| `collect` liefert `ok:false`, aber `fehler:0` | kann nicht passieren – `ok` ist die UND-Verknüpfung aller Anlagen | `daten[].error` prüfen |
| Werte wie 65526 | negative Temperatur im Zweierkomplement | −10 °C: `wert-65536`, dann /10 |

---

## 9. Abnahme-Checkliste

- [ ] `/health` → `{"ok":true}`
- [ ] `/v1/sites` → 10 Anlagen, GW-A/GW-B mit Units 1..3/1..4
- [ ] `/v1/modbus/read` mit `{"ip":"172.30.66.15","unit":22,...}` liefert Werte
- [ ] `/v1/modbus/read` mit `{"ip":"127.0.0.1","unit":2,...}` liefert 8 Werte, Vorlauf 50–70 °C
- [ ] `/v1/modbus/read` auf „GW-B HK2“ liefert andere Werte als GW-A HK1
- [ ] `/v1/modbus/read` auf „HZ-D22 direkt“ → HTTP 502, `Slave besetzt`
- [ ] Schreiben Register 4 + Gegenlesen bestätigt den Wert
- [ ] Schreiben Register 5 = 9 → HTTP 502 `unzulaessiger Wert`
- [ ] `/v1/stats` mit `hours:1` liefert `count > 0` und `zeilen`/`von`/`bis`
- [ ] `/v1/stats/daily` liefert Tageswerte nach einem `maintenance`-Lauf
- [ ] Zweiter identischer Read innerhalb von 5 s → `cached:true`
- [ ] `{"force":true}` → `cached:false`
- [ ] Nach 6 s Wartezeit → `cached:false` (TTL abgelaufen)
- [ ] Schreiben auf eine Sim-Anlage, danach Read → `cached:false` (invalidiert)
- [ ] `/v1/cache` → `eintraege > 0`, `ttl: 5`
- [ ] DB-Zeilen wachsen nach 2 Minuten (Timer aktiv)

---

## 10. Echtes Gerät HZ-D22 (Unit 22, TROVIS 5573)

Die Anlage `HZ-D22 Regler 22` (172.30.66.15:502, Unit 22) ist echt und liefert
seit dem 2026-12-09 Daten. Belegte Registerbelegung (vom Betreiber bestätigt):

| Register | Bedeutung |
|---:|---|
| 0 | Gerätekennung (5573 = TROVIS 5573) |
| 9 | Außentemperatur AF1 (0,1 °C) |
| 12 | Vorlauf VF1 (0,1 °C) |
| 16 | Rücklauf RüF1 (0,1 °C) |
| 22 | Speicher SF1 (0,1 °C; aktuell 0x7FFF = nicht belegt) |
| 105 | Betriebsart Heizkreis 1 (Rohwert) |
| 111 | Betriebsart Heizkreis 2 (Rohwert) |

Lesbar sind `holding 0..79` und `holding 100..115` (dazwischen Lücke, Block
96..111 endet mit Exception 02) sowie `coils 0..15`. FC4/FC2 liefern Exception 01.

Überwachung: `gwctl-watch-u22.service` pollt alle 30 s, meldet Änderungen der
Register 0/9/12/16/22/105/111 und den Trend von Register 16 (5-Minuten-Fenster,
Schwelle 0,2 °C). Ereignisse: `journalctl -u gwctl-watch-u22` und
`/root/gwctl-test/u22_watch.jsonl` (`ereignis`: `aenderung`, `trend`, `fehler`,
`erststand`, `status`).

## 11. Grenzen dieser Umgebung

* HZ-D22 ist echte Hardware im Werkszustand: Modbus antwortet mit Exception 06,
  Konfigurationsport 4801 ist am Gerät zu. Deshalb sind dort keine Werte zu holen.
* Die Registernummern von GW-A/GW-B und TROVIS sind **Simulationsprofile**, keine
  Herstellerlisten. Die API und das Datenmodell bleiben gleich, wenn echte Karten
  hinterlegt werden – nur `sites.json` und das Profil ändern sich.
* Es gibt genau einen Token pro Instanz und keine Benutzerrollen: wer schreiben
  darf, darf alles. Für Dauerbetrieb eigenen Read-only-Token oder vorgeschalteten
  Proxy mit Auth einplanen.
* Kein Rate-Limit: der Sammler läuft minütlich, manuelle Aufrufe sollten darunter
  bleiben (Richtwert < 60 Anfragen/Minute pro Anlage). Der 5-s-Cache fängt
  Mehrfachabfragen derselben Register ab – aber nur innerhalb eines Prozesses.
* Der echte TROVIS kann **kein FC6**: Schreibversuche enden mit Exception 01
  („unzulässige Funktion“). Schreibbar sind nur die Simulatoren.
