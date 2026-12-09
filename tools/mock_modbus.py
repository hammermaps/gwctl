#!/usr/bin/env python3
"""mock_modbus - Modbus-TCP-Server fuer Tests (FC1/3/4/6/16, Unit-Routing).

Simuliert das Gateway: Unit 1 = Gateway-Register, Unit 2..247 = Regler hinter dem
Gateway (eigene Registerbank). Damit laesst sich der komplette Pfad von gwctl
testen, ohne Hardware.

Aufruf: python3 tools/mock_modbus.py [--port 1502]
"""
from __future__ import annotations

import argparse
import socket
import struct
import threading

# Registersatz je Unit: Gateway (1) und ein "Regler" (2 = TROVIS-Ersatz)
BANKS = {
    1: {"holding": [0] * 64, "input": [0] * 64, "coils": [0] * 64},
    2: {"holding": [0] * 256, "input": [0] * 256, "coils": [0] * 64},
}
# Beispielwerte: Vorlauf/Ruecklauf/Betriebsart im Regler, M-Bus-Zaehler im Gateway
BANKS[1]["input"][0:4] = [1234, 5678, 0, 0]
BANKS[2]["holding"][0:6] = [5512, 4780, 21, 3, 0, 0]
BANKS[2]["input"][0:3] = [5512, 4780, 21]


def bank(unit: int):
    if unit not in BANKS:
        BANKS[unit] = {"holding": [0] * 256, "input": [0] * 256, "coils": [0] * 64}
    return BANKS[unit]


def ausnahme(fc: int, code: int) -> bytes:
    return struct.pack(">BB", fc | 0x80, code)


def pdu_verarbeiten(unit: int, pdu: bytes) -> bytes:
    fc = pdu[0]
    b = bank(unit)
    if fc in (1, 2):
        start, anzahl = struct.unpack(">HH", pdu[1:5])
        regs = b["coils"] if fc == 1 else b["input"]
        if start + anzahl > len(regs):
            return ausnahme(fc, 2)
        werte = regs[start:start + anzahl]
        bits = 0
        for i, w in enumerate(werte):
            if w:
                bits |= 1 << i
        anzahl_bytes = (anzahl + 7) // 8
        return struct.pack(">BB", fc, anzahl_bytes) + bits.to_bytes(anzahl_bytes, "little")

    if fc in (3, 4):
        start, anzahl = struct.unpack(">HH", pdu[1:5])
        regs = b["holding"] if fc == 3 else b["input"]
        if start + anzahl > len(regs):
            return ausnahme(fc, 2)
        antwort = struct.pack(">BB", fc, anzahl * 2)
        for w in regs[start:start + anzahl]:
            antwort += struct.pack(">H", w & 0xFFFF)
        return antwort

    if fc == 6:
        adresse, wert = struct.unpack(">HH", pdu[1:5])
        if adresse >= len(b["holding"]):
            return ausnahme(fc, 2)
        b["holding"][adresse] = wert
        return pdu[:5]

    if fc == 16:
        adresse, anzahl = struct.unpack(">HH", pdu[1:5])
        if adresse + anzahl > len(b["holding"]):
            return ausnahme(fc, 2)
        for i in range(anzahl):
            b["holding"][adresse + i] = struct.unpack(">H", pdu[6 + 2 * i:8 + 2 * i])[0]
        return pdu[:5]

    return ausnahme(fc, 1)


def bediene(conn: socket.socket) -> None:
    try:
        while True:
            kopf = conn.recv(7)
            if len(kopf) < 7:
                return
            trans, proto, laenge, unit = struct.unpack(">HHHB", kopf)
            rest = b""
            while len(rest) < laenge - 1:
                block = conn.recv(laenge - 1 - len(rest))
                if not block:
                    return
                rest += block
            print(f"[mb] unit={unit} fc={rest[0]} len={laenge}", flush=True)
            antwort = pdu_verarbeiten(unit, rest)
            conn.sendall(struct.pack(">HHHB", trans, 0, len(antwort) + 1, unit) + antwort)
    except OSError:
        pass
    finally:
        conn.close()


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--port", type=int, default=1502)
    args = ap.parse_args()
    srv = socket.socket()
    srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    srv.bind(("", args.port))
    srv.listen(5)
    print(f"[mb] Modbus-TCP auf {args.port}, Units {sorted(BANKS)}", flush=True)
    while True:
        conn, _ = srv.accept()
        threading.Thread(target=bediene, args=(conn,), daemon=True).start()


if __name__ == "__main__":
    main()
