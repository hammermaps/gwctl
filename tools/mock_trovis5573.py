#!/usr/bin/env python3
"""mock_trovis5573 - Modbus-TCP-Simulator fuer einen TROVIS-5573-Regler.

Der Simulator ersetzt den Regler am Bus: gwctl (und jede andere Modbus-Software)
kann ihn wie ein echtes Geraet lesen und schreiben. Er laeuft als eigener
TCP-Server, damit kein RS485-Adapter und keine Hardware noetig sind.

WICHTIG - Was ist belegt, was nicht:
  belegt:  Standard-Stationsadresse 255 (PA6->P01, EB 5573), Modbus-RTU/TCP,
           Holding-Register (FC3) lesbar, Setzen von Sollwerten/Betriebsart,
           16-Bit-Adressierung (CO6->F02) - der Simulator akzeptiert beide:
           Adresse 0-basiert und die 40001-Konvention (40001 -> 0).
  NICHT belegt: die konkreten Registernummern. SAMSON liefert die Registerliste
           nur auf Anfrage; die Nummern unten sind ein nachvollziehbares
           Simulationsprofil. Zum Anpassen: PROFILE aendern oder eine eigene
           JSON-Datei mit --profile laden (Format siehe PROFILE).

Aufruf:
  python3 tools/mock_trovis5573.py [--port 1502] [--unit 255] [--log datei]
  python3 tools/mock_trovis5573.py --profile meine_register.json

Danach in sites.json:
  {"name":"TROVIS 5573 Sim","host":"127.0.0.1","port":1502,"unit":255,"aes":null,
   "register":[{"fc":"holding","start":0,"count":12},{"fc":"input","start":0,"count":6}]}
"""
from __future__ import annotations

import argparse
import json
import math
import socket
import struct
import threading
import time

# Registerprofil: Name -> (Register, Typ, Skalierung, Einheit, Zugriff)
# typ: "temp" = 0,1 °C (signed), "int" = Rohwert, "mode" = Betriebsart 0..5
PROFILE = {
    "holding": {
        0: {"name": "Aussentemperatur",       "typ": "temp", "zugriff": "r"},
        1: {"name": "Vorlauf",                "typ": "temp", "zugriff": "r"},
        2: {"name": "Ruecklauf",              "typ": "temp", "zugriff": "r"},
        3: {"name": "Raumtemperatur",         "typ": "temp", "zugriff": "r"},
        4: {"name": "Sollwert Vorlauf",       "typ": "temp", "zugriff": "rw"},
        5: {"name": "Betriebsart",            "typ": "mode", "zugriff": "rw"},
        6: {"name": "Trinkwassertemperatur",  "typ": "temp", "zugriff": "r"},
        7: {"name": "Sollwert Trinkwasser",   "typ": "temp", "zugriff": "rw"},
        8: {"name": "Aussenmittel 24 h",      "typ": "temp", "zugriff": "r"},
        9: {"name": "Sammelstoerung",         "typ": "int",  "zugriff": "r"},
        10: {"name": "Betriebsstunden",       "typ": "int",  "zugriff": "r"},
        11: {"name": "Brennerstarts",         "typ": "int",  "zugriff": "r"},
    },
    "input": {
        0: {"name": "Vorlauf (Ist)",          "typ": "temp", "zugriff": "r"},
        1: {"name": "Ruecklauf (Ist)",        "typ": "temp", "zugriff": "r"},
        2: {"name": "Aussentemperatur (Ist)", "typ": "temp", "zugriff": "r"},
        3: {"name": "Anlagenkennziffer",      "typ": "int",  "zugriff": "r"},
    },
    "coils": {
        0: {"name": "Pumpe Heizkreis",        "typ": "int",  "zugriff": "r"},
        1: {"name": "Brennerfreigabe",        "typ": "int",  "zugriff": "r"},
    },
}

GROESSE = 512  # Registerpuffer je Tabelle


class Regler:
    """Registerbank mit einfacher Anlagensimulation."""

    def __init__(self, profile: dict, logdatei: str | None = None):
        self.profile = profile
        self.logdatei = logdatei
        self.sperre = threading.Lock()
        self.holding = [0] * GROESSE
        self.input = [0] * GROESSE
        self.coils = [0] * GROESSE
        self.soll_vorlauf = 60.0
        self.soll_tww = 55.0
        self.betrieb = 1           # 1 = Automatik
        self.betriebsstunden = 1234
        self.brennerstarts = 87
        self.start = time.time()

    # ---------------------------------------------------------------- Simulation
    def takt(self):
        """Fuehrt die Anlagenwerte nach: Aussentemperatur nach Tagesgang,
        Vorlauf folgt dem Sollwert, Ruecklauf darunter, TWW zyklisch."""
        while True:
            with self.sperre:
                stunde = (time.localtime().tm_hour + time.localtime().tm_min / 60.0)
                aussen = 6.0 + 7.0 * math.sin((stunde - 15.0) / 24.0 * 2 * math.pi)
                vorlauf = self.soll_vorlauf + 2.0 * math.sin(time.time() / 30.0)
                ruecklauf = vorlauf - 12.0
                raum = 21.0 + 0.5 * math.sin(time.time() / 60.0)
                tww = 50.0 + 6.0 * math.sin(time.time() / 45.0)

                self.input[0] = self._temp(vorlauf)
                self.input[1] = self._temp(ruecklauf)
                self.input[2] = self._temp(aussen)
                self.input[3] = 5573

                self.holding[0] = self._temp(aussen)
                self.holding[1] = self._temp(vorlauf)
                self.holding[2] = self._temp(ruecklauf)
                self.holding[3] = self._temp(raum)
                self.holding[4] = self._temp(self.soll_vorlauf)
                self.holding[5] = self.betrieb
                self.holding[6] = self._temp(tww)
                self.holding[7] = self._temp(self.soll_tww)
                self.holding[8] = self._temp(aussen)
                self.holding[9] = 0
                self.holding[10] = self.betriebsstunden + int((time.time() - self.start) / 60)
                self.holding[11] = self.brennerstarts

                heizbetrieb = self.betrieb in (1, 2)
                self.coils[0] = 1 if heizbetrieb else 0
                self.coils[1] = 1 if vorlauf < self.soll_vorlauf else 0
            time.sleep(1.0)

    @staticmethod
    def _temp(wert: float) -> int:
        return int(round(wert * 10)) & 0xFFFF

    # ---------------------------------------------------------------- Zugriff
    def lesen(self, tabelle: str, start: int, anzahl: int):
        with self.sperre:
            puffer = {"holding": self.holding, "input": self.input, "coils": self.coils}[tabelle]
            if start < 0 or start + anzahl > len(puffer):
                raise IndexError
            return puffer[start:start + anzahl]

    def schreiben(self, start: int, werte, unit: int):
        """Setzt Sollwerte/Betriebsarten; alles andere ist schreibgeschuetzt."""
        with self.sperre:
            for versatz, wert in enumerate(werte):
                reg = start + versatz
                eintrag = self.profile["holding"].get(reg)
                if not eintrag or eintrag["zugriff"] != "rw":
                    raise PermissionError(reg)
                if eintrag["typ"] == "mode":
                    if wert > 5:
                        raise ValueError(reg)
                    self.betrieb = wert
                else:
                    celsius = self._signiert(wert) / 10.0
                    if reg == 4:
                        self.soll_vorlauf = max(20.0, min(95.0, celsius))
                    elif reg == 7:
                        self.soll_tww = max(20.0, min(90.0, celsius))
                self._protokoll(f"unit={unit} schreiben reg={reg} wert={wert}")

    @staticmethod
    def _signiert(wert: int) -> int:
        return wert - 0x10000 if wert > 0x7FFF else wert

    def _protokoll(self, text: str):
        if self.logdatei:
            with open(self.logdatei, "a", encoding="utf-8") as f:
                f.write(time.strftime("%Y-%m-%dT%H:%M:%S ") + text + "\n")


def registerliste(profil: dict, format_: str) -> str:
    """Gibt das Profil als Markdown-Tabelle oder JSON aus."""
    einheiten = {"temp": "0,1 °C (signed)", "int": "1", "mode": "0..5"}
    if format_ == "json":
        ausgabe = {t: {str(k): v for k, v in sorted(tab.items())} for t, tab in profil.items()}
        return json.dumps(ausgabe, ensure_ascii=False, indent=2)

    zeilen = ["| Register | Hex | Name | Tabelle | Typ | Skalierung | Zugriff |",
              "|---:|---|---|---|---|---|---|"]
    for tabelle in ("holding", "input", "coils"):
        for reg, eintrag in sorted(profil.get(tabelle, {}).items()):
            zeilen.append(f"| {reg} | 0x{reg:04X} | {eintrag['name']} | {tabelle} | "
                          f"{eintrag['typ']} | {einheiten.get(eintrag['typ'], '')} | {eintrag['zugriff']} |")
    return "\n".join(zeilen)


def ausnahme(fc: int, code: int) -> bytes:
    return struct.pack(">BB", fc | 0x80, code)


def pdu_verarbeiten(regler: Regler, unit: int, pdu: bytes) -> bytes:
    if not pdu:
        return b""
    fc = pdu[0]
    try:
        if fc in (1, 2):
            start, anzahl = struct.unpack(">HH", pdu[1:5])
            regs = regler.lesen("coils" if fc == 1 else "input", start, anzahl)
            bits = 0
            for i, w in enumerate(regs):
                if w:
                    bits |= 1 << i
            anzahl_bytes = (anzahl + 7) // 8
            return struct.pack(">BB", fc, anzahl_bytes) + bits.to_bytes(anzahl_bytes, "little")

        if fc in (3, 4):
            start, anzahl = struct.unpack(">HH", pdu[1:5])
            regs = regler.lesen("holding" if fc == 3 else "input", start, anzahl)
            return struct.pack(">BB", fc, anzahl * 2) + b"".join(struct.pack(">H", w & 0xFFFF) for w in regs)

        if fc == 5:
            start, wert = struct.unpack(">HH", pdu[1:5])
            regler.schreiben(start, [1 if wert else 0], unit)
            return struct.pack(">BHH", fc, start, wert)

        if fc == 6:
            start, wert = struct.unpack(">HH", pdu[1:5])
            regler.schreiben(start, [wert], unit)
            return struct.pack(">BHH", fc, start, wert)

        if fc == 15:
            start, anzahl, anzahl_bytes = struct.unpack(">HHB", pdu[1:6])
            bits = int.from_bytes(pdu[6:6 + anzahl_bytes], "little")
            werte = [(bits >> i) & 1 for i in range(anzahl)]
            regler.schreiben(start, werte, unit)
            return struct.pack(">BHH", fc, start, anzahl)

        if fc == 16:
            start, anzahl, bytezahl = struct.unpack(">HHB", pdu[1:6])
            werte = [struct.unpack(">H", pdu[6 + i * 2:8 + i * 2])[0] for i in range(anzahl)]
            regler.schreiben(start, werte, unit)
            return struct.pack(">BHH", fc, start, anzahl)

        return ausnahme(fc, 1)
    except IndexError:
        return ausnahme(fc, 2)
    except PermissionError:
        return ausnahme(fc, 3)
    except (ValueError, struct.error):
        return ausnahme(fc, 3)


def bediene(verbindung: socket.socket, regler: Regler, erlaubte_units: set[int]):
    try:
        while True:
            kopf = verbindung.recv(7)
            if len(kopf) < 7:
                return
            tid, pid, laenge, unit = struct.unpack(">HHHB", kopf)
            rumpf = b""
            while len(rumpf) < laenge - 1:
                teil = verbindung.recv(laenge - 1 - len(rumpf))
                if not teil:
                    return
                rumpf += teil
            if erlaubte_units and unit not in erlaubte_units:
                antwort = ausnahme(rumpf[0] if rumpf else 3, 11)  # gateway target failed
            else:
                antwort = pdu_verarbeiten(regler, unit, rumpf)
            if antwort:
                verbindung.sendall(struct.pack(">HHHB", tid, 0, len(antwort) + 1, unit) + antwort)
    except (ConnectionResetError, BrokenPipeError):
        return
    finally:
        verbindung.close()


def main():
    p = argparse.ArgumentParser(description="TROVIS-5573-Simulator (Modbus-TCP)")
    p.add_argument("--port", type=int, default=1502)
    p.add_argument("--bind", default="0.0.0.0")
    p.add_argument("--unit", type=int, default=255, help="Stationsadresse (0 = alle)")
    p.add_argument("--profile", help="JSON-Datei mit eigenem Registerprofil")
    p.add_argument("--log", help="Datei fuer jeden Schreibzugriff")
    p.add_argument("--dump", choices=["md", "json"], help="Registerliste ausgeben und beenden")
    a = p.parse_args()

    profil = PROFILE
    if a.profile:
        with open(a.profile, encoding="utf-8") as f:
            roh = json.load(f)
        profil = {t: {int(k): v for k, v in tab.items()} for t, tab in roh.items()}

    if a.dump:
        print(registerliste(profil, a.dump))
        return

    regler = Regler(profil, a.log)
    threading.Thread(target=regler.takt, daemon=True).start()

    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server.bind((a.bind, a.port))
    server.listen(16)
    units = set() if a.unit == 0 else {a.unit}
    print(f"TROVIS 5573 Simulator auf {a.bind}:{a.port}, "
          f"Stationsadresse {'alle' if not units else a.unit}", flush=True)
    print(f"  Holding: {len(profil['holding'])} benannte Register, "
          f"Input: {len(profil['input'])}, Coils: {len(profil['coils'])}", flush=True)
    try:
        while True:
            verbindung, _ = server.accept()
            threading.Thread(target=bediene, args=(verbindung, regler, units), daemon=True).start()
    except KeyboardInterrupt:
        pass
    finally:
        server.close()


if __name__ == "__main__":
    main()
