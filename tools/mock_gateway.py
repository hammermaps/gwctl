#!/usr/bin/env python3
"""mock_gateway - simulierte SAM-Gateways (Modbus-TCP) fuer Tests ohne Hardware.

Ein Prozess = ein Gateway. Unit 1 ist das Gateway selbst (Diagnose-/Statusregister,
Coil 163 = TCP-Konfiguration), ab Unit 2 liegen die Regler dahinter (Unit-Routing
wie beim echten Geraet). Jedes Gateway hat eigene Werte, damit sich zwei Geraete
in der Auswertung klar unterscheiden lassen.

Aufruf:
  python3 tools/mock_gateway.py --name GW-A --port 1702 --units 2 --offset 0
  python3 tools/mock_gateway.py --name GW-B --port 1703 --units 3 --offset 40

Register (Unit 1, Gateway):
  0  Firmware (major*256+minor, z. B. 0x0205 = 2.5)
  1  Geraetetyp (5015 = TCPGW, 5014 = GPRSGW)
  2  Seriennummer niedriges Wort
  3  Seriennummer hohes Wort
  4  Betriebsstunden
  5  Modbus-Anfragen (zaehlt jeder Request)
  6  Modbus-Fehler (Exceptions + Zeitueberschreitungen)
  7  Portalverbindung (0/1)
  8  Anzahl konfigurierter Regler-Units
  9  M-Bus-Version (real: HR 6492 ff.)
  10 CRC-Fehler
  11 AES erzwungen (0/1)
  Coils: 163 = TCP-Konfiguration

Register je Regler-Unit (2..1+units):
  0 Aussentemperatur (0,1 °C, signed)
  1 Vorlauf
  2 Ruecklauf
  3 Raumtemperatur
  4 Sollwert Vorlauf (rw)
  5 Betriebsart (rw, 0..5)
  6 Trinkwassertemperatur
  7 Sollwert Trinkwasser (rw)
"""
from __future__ import annotations

import argparse
import math
import socket
import struct
import threading
import time

GROESSE = 512


class Gateway:
    def __init__(self, name: str, units: int, offset: float, firmware=(2, 5), typ=5015):
        self.name = name
        self.units = units
        self.offset = max(-10.0, min(10.0, offset))   # nur Aussentemperatur, begrenzt
        self.ip = f"10.8.0.{100 + (ord(name[-1]) - ord('A'))}"
        self.sperre = threading.Lock()
        self.start = time.time()
        self.anfragen = 0
        self.fehler = 0
        self.crc_fehler = 0
        self.portal = 1
        self.aes = 0
        self.firmware = firmware[0] * 256 + firmware[1]
        self.typen = typ

        self.gw_holding = [0] * GROESSE
        self.gw_input = [0] * GROESSE
        self.gw_coils = [0] * GROESSE
        self.gw_coils[163] = 1  # TCP-Konfiguration aktiv

        # Reglerbank je Unit 2..1+units
        self.regler = {u: {"holding": [0] * GROESSE, "input": [0] * GROESSE,
                           "coils": [0] * GROESSE} for u in range(2, 2 + units)}
        self.soll = {u: 55.0 + (u - 2) * 6.0 for u in self.regler}
        self.mode = {u: 1 for u in self.regler}
        self.tww_soll = {u: 50.0 + (u - 2) * 3.0 for u in self.regler}

    # ---------------------------------------------------------------- Simulation
    def takt(self):
        while True:
            with self.sperre:
                stunde = time.localtime().tm_hour + time.localtime().tm_min / 60.0
                for u, bank in self.regler.items():
                    phase = (u - 2) * 1.7 + self.offset / 20.0
                    aussen = 6.0 + 7.0 * math.sin((stunde - 15.0) / 24.0 * 2 * math.pi) + phase
                    vorlauf = self.soll[u] + 2.0 * math.sin(time.time() / 30.0 + phase)
                    ruecklauf = vorlauf - 12.0
                    raum = 21.0 + 0.6 * math.sin(time.time() / 60.0 + phase)
                    tww = self.tww_soll[u] + 5.0 * math.sin(time.time() / 45.0 + phase)
                    h, i = bank["holding"], bank["input"]
                    h[0] = self._temp(aussen)
                    h[1] = self._temp(vorlauf)
                    h[2] = self._temp(ruecklauf)
                    h[3] = self._temp(raum)
                    h[4] = self._temp(self.soll[u])
                    h[5] = self.mode[u]
                    h[6] = self._temp(tww)
                    h[7] = self._temp(self.tww_soll[u])
                    i[0], i[1], i[2] = h[1], h[2], h[0]
                    bank["coils"][0] = 1 if self.mode[u] in (1, 2) else 0

                g = self.gw_holding
                g[0] = self.firmware
                g[1] = self.typen
                g[2] = 0x1234
                g[3] = 0x5678
                g[4] = int((time.time() - self.start) / 3600)
                g[5] = self.anfragen & 0xFFFF
                g[6] = self.fehler & 0xFFFF
                g[7] = self.portal
                g[8] = self.units
                g[9] = 0x0102
                g[10] = self.crc_fehler
                g[11] = self.aes
                self.gw_input[0] = g[4]
                self.gw_input[1] = g[5]
            time.sleep(1.0)

    @staticmethod
    def _temp(wert: float) -> int:
        return int(round(wert * 10)) & 0xFFFF

    # ---------------------------------------------------------------- Zugriff
    def bank(self, unit: int):
        if unit == 1:
            return {"holding": self.gw_holding, "input": self.gw_input, "coils": self.gw_coils}
        if unit in self.regler:
            return self.regler[unit]
        return None

    def lesen(self, unit: int, tabelle: str, start: int, anzahl: int):
        with self.sperre:
            b = self.bank(unit)
            if b is None:
                raise LookupError(unit)
            puffer = b[tabelle]
            if start + anzahl > len(puffer):
                raise IndexError(start)
            return puffer[start:start + anzahl]

    def schreiben(self, unit: int, tabelle: str, start: int, werte):
        with self.sperre:
            b = self.bank(unit)
            if b is None:
                raise LookupError(unit)
            for versatz, wert in enumerate(werte):
                reg = start + versatz
                if unit == 1:
                    if tabelle == "coils" and reg == 163:
                        b["coils"][reg] = 1 if wert else 0
                        continue
                    raise PermissionError(reg)
                if tabelle != "holding":
                    raise PermissionError(reg)
                if reg == 4:
                    self.soll[unit] = max(20.0, min(95.0, self._signiert(wert) / 10.0))
                elif reg == 5:
                    if wert > 5:
                        raise ValueError(reg)
                    self.mode[unit] = wert
                elif reg == 7:
                    self.tww_soll[unit] = max(20.0, min(90.0, self._signiert(wert) / 10.0))
                else:
                    raise PermissionError(reg)

    @staticmethod
    def _signiert(wert: int) -> int:
        return wert - 0x10000 if wert > 0x7FFF else wert


def ausnahme(fc: int, code: int) -> bytes:
    return struct.pack(">BB", fc | 0x80, code)


def pdu(gw: Gateway, unit: int, daten: bytes) -> bytes:
    if not daten:
        return b""
    fc = daten[0]
    try:
        if fc in (1, 2):
            start, anzahl = struct.unpack(">HH", daten[1:5])
            regs = gw.lesen(unit, "coils" if fc == 1 else "input", start, anzahl)
            bits = 0
            for i, w in enumerate(regs):
                if w:
                    bits |= 1 << i
            n = (anzahl + 7) // 8
            return struct.pack(">BB", fc, n) + bits.to_bytes(n, "little")
        if fc in (3, 4):
            start, anzahl = struct.unpack(">HH", daten[1:5])
            regs = gw.lesen(unit, "holding" if fc == 3 else "input", start, anzahl)
            return struct.pack(">BB", fc, anzahl * 2) + b"".join(struct.pack(">H", w & 0xFFFF) for w in regs)
        if fc == 5:
            start, wert = struct.unpack(">HH", daten[1:5])
            gw.schreiben(unit, "coils", start, [1 if wert else 0])
            return struct.pack(">BHH", fc, start, wert)
        if fc == 6:
            start, wert = struct.unpack(">HH", daten[1:5])
            gw.schreiben(unit, "holding", start, [wert])
            return struct.pack(">BHH", fc, start, wert)
        if fc == 16:
            start, anzahl, bytezahl = struct.unpack(">HHB", daten[1:6])
            werte = [struct.unpack(">H", daten[6 + i * 2:8 + i * 2])[0] for i in range(anzahl)]
            gw.schreiben(unit, "holding", start, werte)
            return struct.pack(">BHH", fc, start, anzahl)
        return ausnahme(fc, 1)
    except LookupError:
        return ausnahme(fc, 11)
    except IndexError:
        return ausnahme(fc, 2)
    except PermissionError:
        return ausnahme(fc, 3)
    except (ValueError, struct.error):
        return ausnahme(fc, 3)


def bediene(verbindung: socket.socket, gw: Gateway):
    try:
        while True:
            kopf = verbindung.recv(7)
            if len(kopf) < 7:
                return
            tid, _, laenge, unit = struct.unpack(">HHHB", kopf)
            rumpf = b""
            while len(rumpf) < laenge - 1:
                teil = verbindung.recv(laenge - 1 - len(rumpf))
                if not teil:
                    return
                rumpf += teil
            with gw.sperre:
                gw.anfragen += 1
            antwort = pdu(gw, unit, rumpf)
            if antwort and antwort[0] & 0x80:
                with gw.sperre:
                    gw.fehler += 1
            if antwort:
                verbindung.sendall(struct.pack(">HHHB", tid, 0, len(antwort) + 1, unit) + antwort)
    except (ConnectionResetError, BrokenPipeError):
        return
    finally:
        verbindung.close()


def main():
    p = argparse.ArgumentParser(description="Simuliertes SAM-Gateway (Modbus-TCP)")
    p.add_argument("--name", default="GW-SIM")
    p.add_argument("--port", type=int, default=1702)
    p.add_argument("--bind", default="0.0.0.0")
    p.add_argument("--units", type=int, default=2, help="Anzahl Regler hinter dem Gateway")
    p.add_argument("--offset", type=float, default=0.0, help="Temperatur-Offset, damit sich Gateways unterscheiden")
    p.add_argument("--firmware", default="2.5")
    p.add_argument("--typ", type=int, default=5015)
    a = p.parse_args()

    major, _, minor = a.firmware.partition(".")
    gw = Gateway(a.name, a.units, a.offset, (int(major), int(minor or 0)), a.typ)
    threading.Thread(target=gw.takt, daemon=True).start()

    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server.bind((a.bind, a.port))
    server.listen(16)
    print(f"{a.name}: Gateway-Simulation auf {a.bind}:{a.port}, "
          f"Unit 1 = Gateway, Units 2..{1 + a.units} = Regler, "
          f"Firmware {a.firmware}, Typ {a.typ}", flush=True)
    try:
        while True:
            verbindung, _ = server.accept()
            threading.Thread(target=bediene, args=(verbindung, gw), daemon=True).start()
    except KeyboardInterrupt:
        pass
    finally:
        server.close()


if __name__ == "__main__":
    main()
