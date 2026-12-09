#!/usr/bin/env python3
"""Mock eines SAM Gateways fuer den Test von gwctl (Linux-Port).

Antwortet auf den UDP-Scan (4800) und spielt auf TCP 4801 den
Login-/Konfigurationsablauf des echten Geraets durch. Nur zum Testen gedacht -
es wird kein Passwort geprueft.

Aufruf: python3 mock_device.py [--tcp-port 4801] [--mac 00:11:22:33:44:55]
"""
import argparse
import socket
import struct
import threading

MAC = bytes.fromhex("001122334455")
MODEL = 5015
SERIAL = 4711
FIRMWARE = 253          # 2.5.3
HARDWARE = 131
KONFIG = None            # optionaler Rahmen (KTWM...0x55), siehe --config


def rahmen(typ: str, nutzlast: bytes = b"", version: int = 0x31) -> bytes:
    """KTWM + Version + Typ + MAC + Nutzlast + 0x55"""
    return b"KTWM" + bytes([version]) + typ.encode() + MAC + nutzlast + b"\x55"


def scan_antwort() -> bytes:
    ip = socket.inet_aton("192.0.2.10")
    gprs = socket.inet_aton("0.0.0.0")
    nutz = (
        ip + gprs + b"\x00" * 8
        + struct.pack(">H", MODEL)
        + struct.pack(">H", SERIAL)
        + b"\x00\x00"                      # Flags (Portal/Login/AES ...)
        + b"\x01"                          # Verbindungszaehler
        + struct.pack(">H", FIRMWARE)
        + struct.pack(">H", HARDWARE)
        + bytes([len("Mock-Gateway")]) + b"Mock-Gateway"
    )
    return rahmen("A", nutz)


def debug_telegramm(nr: int, typ: int, beschreibung: str, daten: bytes = b"",
                    ip: str = None, port: int = 0) -> bytes:
    """Debug-Rahmen (Typ 'M') nach dem Layout aus comm_proto.parseDebugMsg."""
    nutz = struct.pack("<I", nr) + b"\x00" * 14 + struct.pack("<H", typ)
    nutz += struct.pack("<I", 1234)
    if ip is not None:
        # Geraet sendet die IP in umgekehrter Bytefolge (siehe parseDebugMsg)
        nutz += socket.inet_aton(ip)[::-1] + b"\x00" * 12 + struct.pack("<H", port)
    text = beschreibung.encode("utf-8")
    nutz += bytes([len(text)]) + text
    nutz += struct.pack("<HHH", 1, 2, 3) + b"\x00" * 3
    nutz += struct.pack("<H", len(daten)) + daten
    return rahmen("M", nutz)


def debug_strom() -> list:
    """Beispielhafte Debug-Telegramme inkl. Portal-Verkehr (Kategorien 14/15/17/18)."""
    portal_login = rahmen("P", b"\x01\x02\x03\x04")
    portal_reply = rahmen("R", b"\x00\x00")
    return [
        debug_telegramm(1, 14, "Portal verbunden: device.sam-digital.net"),
        debug_telegramm(2, 17, "Portal", portal_login, ip="10.10.10.214", port=443),
        debug_telegramm(3, 18, "Portal", portal_reply, ip="10.10.10.214", port=443),
        debug_telegramm(4, 12, "SMTP: 220 mail.example ESMTP"),
        debug_telegramm(5, 15, "Push-Gruppe 1", b"\x01\x02"),
    ]


def udp_dienst(port: int) -> None:
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    s.setsockopt(socket.SOL_SOCKET, socket.SO_BROADCAST, 1)
    s.bind(("", port))
    print(f"[udp] lauscht auf {port}")
    while True:
        daten, adresse = s.recvfrom(2048)
        if daten.startswith(b"KTWM"):
            print(f"[udp] Scan von {adresse[0]}:{adresse[1]} ({len(daten)} B) -> Antwort")
            s.sendto(scan_antwort(), adresse)


def lies_rahmen(conn: socket.socket) -> bytes:
    kopf = conn.recv(2)
    if len(kopf) < 2:
        return None
    laenge = struct.unpack("<H", kopf)[0]
    if laenge == 0:
        return b""          # leeres Telegramm (nur Verbindungsaufbau) - nicht als Ende werten
    daten = b""
    while len(daten) < laenge:
        teil = conn.recv(laenge - len(daten))
        if not teil:
            break
        daten += teil
    return daten


def sende_rahmen(conn: socket.socket, rahmen_daten: bytes) -> None:
    conn.sendall(struct.pack("<H", len(rahmen_daten)) + rahmen_daten)


def tcp_client(conn: socket.socket, adresse) -> None:
    global KONFIG
    print(f"[tcp] Verbindung von {adresse[0]}:{adresse[1]}")
    try:
        sende_rahmen(conn, rahmen("P", b"\x34\x12"))     # LoginRequest mit Hazard
        while True:
            daten = lies_rahmen(conn)
            if daten is None:
                break
            if daten == b"":
                print("[tcp] <- leeres Telegramm (Verbindungsaufbau)")
                continue
            typ = daten[5:6].decode(errors="replace") if len(daten) > 5 else "?"
            print(f"[tcp] <- Typ '{typ}' ({len(daten)} B)")
            if typ == "Q":                               # Login-Antwort
                sende_rahmen(conn, rahmen("R", b"\x01\x00"))   # eingeloggt, Level 0
            elif typ == "L":                             # Konfiguration anfordern
                nutzlast = KONFIG[12:-1] if KONFIG else b"\xaa" * 64
                sende_rahmen(conn, rahmen("K", nutzlast))
            elif typ == "S":                             # Konfiguration schreiben
                KONFIG = daten
                print(f"[tcp] Konfiguration gespeichert: {len(daten)} Byte")
                sende_rahmen(conn, rahmen("X"))
            elif typ == "D":                             # Debug-Abo
                for telegramm in debug_strom():
                    sende_rahmen(conn, telegramm)
                    print(f"[tcp] -> Debug-Telegramm ({len(telegramm)} B)")
            elif typ == "T":                             # TCP-Scan
                sende_rahmen(conn, scan_antwort())
            else:
                sende_rahmen(conn, rahmen("X"))
    except OSError as fehler:
        print(f"[tcp] Abbruch: {fehler}")
    finally:
        conn.close()


def tcp_dienst(port: int) -> None:
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    s.bind(("", port))
    s.listen(5)
    print(f"[tcp] lauscht auf {port}")
    while True:
        conn, adresse = s.accept()
        threading.Thread(target=tcp_client, args=(conn, adresse), daemon=True).start()


def lade_konfiguration(pfad: str):
    """Rahmen aus Datei (KTWM...0x55) als antwortbare Konfiguration laden."""
    daten = open(pfad, "rb").read()
    if not daten.startswith(b"KTWM") or daten[-1] != 0x55:
        raise SystemExit(f"{pfad}: kein KTWM-Rahmen")
    print(f"[cfg] Konfiguration geladen: {len(daten)} Byte")
    return daten


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--udp-port", type=int, default=4800)
    parser.add_argument("--tcp-port", type=int, default=4801)
    parser.add_argument("--config", help="KTWM-Rahmen als Startkonfiguration (2290 Byte Struktur)")
    args = parser.parse_args()
    global KONFIG
    if args.config:
        KONFIG = lade_konfiguration(args.config)
    print(f"Mock-Gateway: Typ {MODEL}, FW {FIRMWARE}, MAC {MAC.hex(':')}")
    threading.Thread(target=udp_dienst, args=(args.udp_port,), daemon=True).start()
    tcp_dienst(args.tcp_port)


if __name__ == "__main__":
    main()
