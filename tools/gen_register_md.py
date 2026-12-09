#!/usr/bin/env python3
"""Erzeugt REGISTER.md aus dem Simulationsprofil und optional einem Live-Lauf.

Aufruf:
  python3 tools/gen_register_md.py                       # nur Profil
  python3 tools/gen_register_md.py --basis http://10.8.0.3:18081 --token TOKEN
"""
from __future__ import annotations

import argparse
import datetime
import json
import subprocess
import sys
import urllib.request


def dump_md() -> str:
    return subprocess.run([sys.executable, "tools/mock_trovis5573.py", "--dump", "md"],
                          capture_output=True, text=True, check=True).stdout.strip()


def live_werte(basis: str, token: str) -> dict:
    rumpf = json.dumps({"site": "TROVIS 5573 Sim", "fc": "holding", "start": 0, "count": 12}).encode()
    anfrage = urllib.request.Request(basis.rstrip("/") + "/v1/modbus/read", data=rumpf,
                                     headers={"Content-Type": "application/json",
                                              "X-Auth-Token": token})
    with urllib.request.urlopen(anfrage, timeout=10) as antwort:
        daten = json.load(antwort)
    return daten if daten.get("ok") else {}


def zeile(reg: int, name: str, werte: list, typ: str) -> str:
    if reg >= len(werte):
        return f"| {reg} | {name} | - |"
    roh = werte[reg]
    if typ == "mode":
        namen = {0: "Aus", 1: "Automatik", 2: "Tag", 3: "Nacht", 4: "Absenken", 5: "Hand"}
        return f"| {reg} | {name} | {roh} ({namen.get(roh, 'unbekannt')}) |"
    if typ == "temp":
        return f"| {reg} | {name} | {roh} ({roh / 10:.1f} °C) |"
    return f"| {reg} | {name} | {roh} |"


def main() -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--basis", help="gwctl-URL fuer Live-Werte, z. B. http://10.8.0.3:18081")
    p.add_argument("--token", default="")
    p.add_argument("--out", default="REGISTER.md")
    a = p.parse_args()

    werte = []
    if a.basis:
        try:
            werte = live_werte(a.basis, a.token).get("values", [])
        except Exception as ex:      # Live-Teil ist optional
            print(f"Hinweis: Live-Werte nicht gelesen ({ex})", file=sys.stderr)

    istwert_tabelle = "\n".join([
        "| Register | Name | Rohwert |", "|---:|---|---|",
        zeile(0, "Aussentemperatur", werte, "temp"),
        zeile(1, "Vorlauf", werte, "temp"),
        zeile(2, "Ruecklauf", werte, "temp"),
        zeile(3, "Raumtemperatur", werte, "temp"),
        zeile(4, "Sollwert Vorlauf", werte, "temp"),
        zeile(5, "Betriebsart", werte, "mode"),
        zeile(6, "Trinkwassertemperatur", werte, "temp"),
        zeile(7, "Sollwert Trinkwasser", werte, "temp"),
        zeile(10, "Betriebsstunden", werte, "int"),
        zeile(11, "Brennerstarts", werte, "int"),
    ])

    text = f"""# Registerliste TROVIS 5573 (Simulation, ein Heizkreis)

Stand: {datetime.datetime.now().strftime('%Y-%m-%d %H:%M')} · erzeugt mit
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

{dump_md()}

## 3. Istwerte des letzten Laufs

{istwert_tabelle}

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
curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \\
  -d '{{"site":"TROVIS 5573 Sim","fc":"holding","start":0,"count":12}}' \\
  http://10.8.0.3:18081/v1/modbus/read

curl -s -H "X-Auth-Token: TOKEN" -H 'Content-Type: application/json' \\
  -d '{{"site":"TROVIS 5573 Sim","address":4,"value":650}}' \\
  http://10.8.0.3:18081/v1/modbus/write
```
"""
    with open(a.out, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"{a.out} geschrieben ({len(text)} Zeichen)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
