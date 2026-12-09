# Registerliste TROVIS 5573 (Simulation, ein Heizkreis)

Stand: 2026-12-09 01:58 · erzeugt mit
`tools/gen_register_md.py`; die Tabelle stammt direkt aus dem Simulationsprofil,
damit Liste und Code nicht auseinanderlaufen.

## 1. Einordnung

Die Simulation bildet **einen** Heizkreis ab (ein Vorlauf-/Ruecklaufpaar, eine
Betriebsart, ein Sollwert) plus Trinkwasser und Brennerzaehlung. Belegt sind nur
die Schnittstellenparameter (EB 5573, Kap. 16.5/Anhang A): Modbus-RTU/TCP,
Aktivierung CO6 -> F01, Stationsadresse werkseitig 255 (PA6 -> P01), Holding-
Register lesbar, Sollwerte schreibbar. Die Registernummern sind ein
Simulationsprofil, keine SAMSON-Registerliste.

Skalierung: `temp` = Wert/10 °C, vorzeichenbehaftet (0xFFxx negativ);
`mode` = 0 Aus, 1 Automatik, 2 Tag, 3 Nacht, 4 Absenken, 5 Hand.

## 2. Registerprofil

| Register | Hex | Name | Tabelle | Typ | Skalierung | Zugriff |
|---:|---|---|---|---|---|---|
| 0 | 0x0000 | Aussentemperatur | holding | temp | 0,1 °C (signed) | r |
| 1 | 0x0001 | Vorlauf | holding | temp | 0,1 °C (signed) | r |
| 2 | 0x0002 | Ruecklauf | holding | temp | 0,1 °C (signed) | r |
| 3 | 0x0003 | Raumtemperatur | holding | temp | 0,1 °C (signed) | r |
| 4 | 0x0004 | Sollwert Vorlauf | holding | temp | 0,1 °C (signed) | rw |
| 5 | 0x0005 | Betriebsart | holding | mode | 0..5 | rw |
| 6 | 0x0006 | Trinkwassertemperatur | holding | temp | 0,1 °C (signed) | r |
| 7 | 0x0007 | Sollwert Trinkwasser | holding | temp | 0,1 °C (signed) | rw |
| 8 | 0x0008 | Aussenmittel 24 h | holding | temp | 0,1 °C (signed) | r |
| 9 | 0x0009 | Sammelstoerung | holding | int | 1 | r |
| 10 | 0x000A | Betriebsstunden | holding | int | 1 | r |
| 11 | 0x000B | Brennerstarts | holding | int | 1 | r |
| 0 | 0x0000 | Vorlauf (Ist) | input | temp | 0,1 °C (signed) | r |
| 1 | 0x0001 | Ruecklauf (Ist) | input | temp | 0,1 °C (signed) | r |
| 2 | 0x0002 | Aussentemperatur (Ist) | input | temp | 0,1 °C (signed) | r |
| 3 | 0x0003 | Anlagenkennziffer | input | int | 1 | r |
| 0 | 0x0000 | Pumpe Heizkreis | coils | int | 1 | r |
| 1 | 0x0001 | Brennerfreigabe | coils | int | 1 | r |

## 3. Istwerte des letzten Laufs

| Register | Name | Rohwert |
|---:|---|---|
| 0 | Aussentemperatur | 96 (9.6 °C) |
| 1 | Vorlauf | 580 (58.0 °C) |
| 2 | Ruecklauf | 460 (46.0 °C) |
| 3 | Raumtemperatur | 213 (21.3 °C) |
| 4 | Sollwert Vorlauf | 600 (60.0 °C) |
| 5 | Betriebsart | 1 (Automatik) |
| 6 | Trinkwassertemperatur | 449 (44.9 °C) |
| 7 | Sollwert Trinkwasser | 550 (55.0 °C) |
| 10 | Betriebsstunden | 1236 |
| 11 | Brennerstarts | 87 |

## 4. Gateway-Register (SAM, aus der Firmware-Analyse belegt)

| Register | Typ | Bedeutung | Quelle |
|---|---|---|---|
| Coil 163 | Coil | TCP-Konfiguration | Release Notes 2.4.0 |
| HR 6492 ff. | Holding | M-Bus-Version und Erstellungsdatum | Release Notes 1.22-164 |
| Input/Discrete | Input/Coil | Werte im Push-Betrieb zum Portal | Release Notes 2.5.0 |
| Unit 1..247 | - | Regler hinter dem Gateway (Unit-Routing) | EB 5660 / Firmware |

## 5. Abfragen

```
python3 tools/mock_trovis5573.py --dump md
python3 tools/gen_register_md.py --basis http://10.8.0.3:18081 --token TOKEN
```

```
curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \
  -d '{"site":"TROVIS 5573 Sim","fc":"holding","start":0,"count":12}' \
  http://10.8.0.3:18081/v1/modbus/read

curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \
  -d '{"site":"TROVIS 5573 Sim","address":4,"value":650}' \
  http://10.8.0.3:18081/v1/modbus/write
```
