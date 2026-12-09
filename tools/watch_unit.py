#!/usr/bin/env python3
"""watch_unit - ueberwacht eine Modbus-Unit ueber die gwctl-JSON-API.

Pollt regelmaessig eine Anlage (Site), optional in mehreren Registerbloecken, und
meldet Aenderungen, Fehler und Wechsel von Fuellwerten. Gedacht als Dauerlaeufer
(systemd) neben dem minuetlichen Sammellauf: der Sammler schreibt die Historie,
der Watcher meldet das Ereignis.

Beispiel HZ-D22 / Unit 22 (TROVIS 5573):
  python3 tools/watch_unit.py --basis http://127.0.0.1:18081 --token T \
      --site "HZ-D22 Regler 22" --bereiche "0:80,100:16" \
      --fokus "0,9,12,16,22,105,111" \
      --namen "0=Geraetekennung,9=Aussentemperatur,12=Vorlauf,16=Ruecklauf,22=Speicher,105=Betriebsart HK1,111=Betriebsart HK2" \
      --interval 30 --log /root/gwctl-test/u22_watch.jsonl

Meldet nur Ereignisse (Aenderung, Fuellwertwechsel, Fehler) plus alle
--herzbeat Polls eine Statuszeile.
"""
from __future__ import annotations

import argparse
import json
import time
import urllib.error
import urllib.request

FUELLWERTE = {0x7FFF: "nicht belegt", 0xD903: "Platzhalter"}


def hole(basis: str, token: str, site: str, fc: str, start: int, count: int, timeout: float):
    rumpf = json.dumps({"site": site, "fc": fc, "start": start, "count": count}).encode()
    anfrage = urllib.request.Request(basis.rstrip("/") + "/v1/modbus/read", data=rumpf,
                                     headers={"Content-Type": "application/json",
                                              "X-Auth-Token": token})
    try:
        with urllib.request.urlopen(anfrage, timeout=timeout) as antwort:
            return json.load(antwort), None
    except urllib.error.HTTPError as e:
        try:
            return json.load(e), f"HTTP {e.code}"
        except Exception:
            return {}, f"HTTP {e.code}"
    except Exception as e:
        return {}, f"{type(e).__name__}: {e}"


def zeile(text: str, logdatei: str | None, ereignis: str, daten: dict):
    zeit = time.strftime("%Y-%m-%dT%H:%M:%S")
    print(f"{zeit} {text}", flush=True)
    if logdatei:
        with open(logdatei, "a", encoding="utf-8") as f:
            f.write(json.dumps({"ts": zeit, "ereignis": ereignis, **daten},
                               ensure_ascii=False) + "\n")


def bereiche_lesen(a) -> tuple[dict, str | None]:
    werte: dict[int, int] = {}
    for block in a.bereiche.split(","):
        start, _, count = block.partition(":")
        s, c = int(start), int(count or 1)
        daten, fehler = hole(a.basis, a.token, a.site, a.fc, s, c, a.timeout)
        if fehler or not daten.get("ok"):
            return werte, daten.get("error") or fehler or "unbekannt"
        for i, w in enumerate(daten.get("values") or []):
            werte[s + i] = w
    return werte, None


def main() -> int:
    p = argparse.ArgumentParser(description="Unit ueber die gwctl-API ueberwachen")
    p.add_argument("--basis", required=True)
    p.add_argument("--token", required=True)
    p.add_argument("--site", required=True)
    p.add_argument("--fc", default="holding")
    p.add_argument("--bereiche", default="0:80", help="start:count, mehrere durch Komma")
    p.add_argument("--fokus", default="", help="nur diese Register melden (Komma-Liste)")
    p.add_argument("--namen", default="", help="reg=Label,reg=Label")
    p.add_argument("--interval", type=float, default=30.0)
    p.add_argument("--timeout", type=float, default=10.0)
    p.add_argument("--schwelle", type=int, default=2, help="Mindestaenderung in Rohwerten")
    p.add_argument("--herzbeat", type=int, default=20, help="Statuszeile alle N Polls (0 = aus)")
    p.add_argument("--temperatur", default="9,12,16,22",
                   help="Register in 0,1 °C (Rest wird roh angezeigt)")
    p.add_argument("--ableitung", default="", help="abgeleitete Werte: name=regA-regB,name2=regX-regY")
    p.add_argument("--trend", default="", help="Register fuer Trendmeldung (Komma-Liste)")
    p.add_argument("--trend-fenster", type=int, default=10, help="Anzahl Polls fuer die Trendaussage")
    p.add_argument("--trend-schwelle", type=int, default=2, help="Delta in Rohwerten ab wann steigend/fallend")
    p.add_argument("--log", help="JSONL-Datei fuer Ereignisse")
    a = p.parse_args()

    fokus = {int(x) for x in a.fokus.split(",") if x.strip()} if a.fokus else None
    ableitungen = []
    for paar in a.ableitung.split(","):
        if "=" in paar and "-" in paar.split("=", 1)[1]:
            name, formel = paar.split("=", 1)
            links, rechts = formel.split("-", 1)
            ableitungen.append((name.strip(), int(links), int(rechts)))
    temperatur = {int(x) for x in a.temperatur.split(",") if x.strip()}
    namen = {}
    for paar in a.namen.split(","):
        if "=" in paar:
            k, v = paar.split("=", 1)
            namen[int(k)] = v.strip()

    def label(reg: int) -> str:
        return f"{reg} {namen[reg]}" if reg in namen else f"{reg}"

    vorher: dict[int, int] = {}
    fuell: dict[int, str | None] = {}
    trend_regs = [int(x) for x in a.trend.split(",") if x.strip()]
    verlauf: dict[int, list] = {reg: [] for reg in trend_regs}
    letzte_richtung: dict[int, str] = {}
    ableitung_alt: dict[str, int] = {}
    fehler_seit: float | None = None
    erster = True
    poll = 0

    zeile(f"Ueberwachung startet: {a.site} {a.fc} Bereiche {a.bereiche}, "
          f"Intervall {a.interval:.0f}s, Schwelle {a.schwelle}",
          a.log, "start", {"site": a.site, "bereiche": a.bereiche})

    while True:
        poll += 1
        aktuell, fehler = bereiche_lesen(a)

        if fehler:
            if fehler_seit is None:
                fehler_seit = time.time()
                zeile(f"FEHLER: {fehler}", a.log, "fehler", {"meldung": fehler})
            elif int(time.time() - fehler_seit) % 300 < a.interval:
                zeile(f"FEHLER seit {int(time.time() - fehler_seit)}s: {fehler}",
                      a.log, "fehler_dauerhaft", {"meldung": fehler})
            time.sleep(a.interval)
            continue

        if fehler_seit is not None:
            zeile(f"wieder erreichbar nach {int(time.time() - fehler_seit)}s",
                  a.log, "wieder_da", {})
            fehler_seit = None

        if erster:
            fuell = {reg: FUELLWERTE.get(w) for reg, w in aktuell.items()}
            vorher = aktuell
            erster = False
            zeile(f"Erststand: {len(aktuell)} Werte, davon "
                  f"{sum(1 for z in fuell.values() if z)} Fuellwerte",
                  a.log, "erststand", {"anzahl": len(aktuell)})
            time.sleep(a.interval)
            continue

        for reg, wert in aktuell.items():
            if fokus is not None and reg not in fokus:
                continue
            zustand = FUELLWERTE.get(wert)
            if zustand != fuell.get(reg) and (zustand or fuell.get(reg)):
                zeile(f"{label(reg)}: {fuell.get(reg) or 'Wert'} -> {zustand or wert}",
                      a.log, "fuellwert", {"register": reg, "wert": wert})
            fuell[reg] = zustand

        for reg, wert in aktuell.items():
            if fokus is not None and reg not in fokus:
                continue
            alt = vorher.get(reg)
            if alt is None or reg in FUELLWERTE or wert in FUELLWERTE:
                continue
            if abs(wert - alt) >= a.schwelle:
                if reg in temperatur:
                    zeile(f"{label(reg)}: {alt} -> {wert}  ({(wert - alt) / 10:+.1f} °C)",
                          a.log, "aenderung", {"register": reg, "alt": alt, "neu": wert})
                else:
                    zeile(f"{label(reg)}: {alt} -> {wert}",
                          a.log, "aenderung", {"register": reg, "alt": alt, "neu": wert})

        # abgeleitete Werte (z. B. Spreizung = Vorlauf - Ruecklauf)
        for name, ra, rb in ableitungen:
            wa, wb = aktuell.get(ra), aktuell.get(rb)
            if wa is None or wb is None or wa in FUELLWERTE or wb in FUELLWERTE:
                continue
            wert = wa - wb
            altwert = ableitung_alt.get(name)
            ableitung_alt[name] = wert
            if altwert is not None and abs(wert - altwert) >= a.schwelle:
                zeile(f"{name}: {wert / 10:.1f} K ({(wert - altwert) / 10:+.1f} K) "
                      f"[{wa / 10:.1f} - {wb / 10:.1f} °C]",
                      a.log, "ableitung", {"name": name, "wert": wert,
                                           "vorher": altwert, "von": ra, "bis": rb})

        vorher = aktuell

        # Trend fuer ausgewaehlte Register (z. B. Ruecklauf): steigt / faellt / stabil
        for reg in trend_regs:
            if reg not in aktuell:
                continue
            wert = aktuell[reg]
            reihe = verlauf[reg]
            reihe.append(wert)
            if len(reihe) > a.trend_fenster:
                reihe.pop(0)
            if len(reihe) < a.trend_fenster:
                continue
            delta = reihe[-1] - reihe[0]
            if delta >= a.trend_schwelle:
                richtung = "steigt"
            elif delta <= -a.trend_schwelle:
                richtung = "faellt"
            else:
                richtung = "stabil"
            if letzte_richtung.get(reg) != richtung:
                letzte_richtung[reg] = richtung
                einheit = f"{delta / 10:+.1f} °C" if reg in temperatur else f"{delta:+.0f}"
                zeile(f"{label(reg)} {richtung}: {reihe[0]} -> {reihe[-1]} "
                      f"({einheit} in {a.trend_fenster * a.interval / 60:.0f} min)",
                      a.log, "trend", {"register": reg, "richtung": richtung,
                                       "delta": delta, "fenster": a.trend_fenster})

        if a.herzbeat and poll % a.herzbeat == 0:
            teile = []
            for reg in sorted(fokus or aktuell)[:8]:
                if reg in aktuell:
                    w = aktuell[reg]
                    s = w - 65536 if w > 32767 else w
                    zusatz = ""
                    if w not in FUELLWERTE and reg in temperatur:
                        zusatz = f" ({s / 10:.1f} °C)"
                    teile.append(f"{label(reg)}={w}{zusatz}")
            if ableitung_alt:
                teile.append(" | " + ", ".join(f"{k}={v / 10:.1f} K" for k, v in ableitung_alt.items()))
            zeile("Status: " + ", ".join(teile), a.log, "status",
                  {"anzahl": len(aktuell),
                   "werte": {str(r): aktuell[r] for r in sorted(fokus or []) if r in aktuell},
                   "ableitungen": dict(ableitung_alt)})

        time.sleep(a.interval)


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except KeyboardInterrupt:
        pass
