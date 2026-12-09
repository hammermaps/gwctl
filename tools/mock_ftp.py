#!/usr/bin/env python3
"""mock_ftp - minimaler FTP-Server fuer Tests (STOR/LIST/QUIT).

Reicht fuer gwctl upload: USER/PASS/TYPE/PASV/STOR/QUIT. Dateien landen im
angegebenen Verzeichnis, damit sich Uploads bytegenau pruefen lassen.

Aufruf: python3 tools/mock_ftp.py [--port 2121] [--dir /tmp/ftpdrop] [--user ftp] [--passwort ftp]
"""
from __future__ import annotations

import argparse
import socket
import threading
from pathlib import Path


class Sitzung(threading.Thread):
    def __init__(self, conn: socket.socket, adresse, ziel: Path):
        super().__init__(daemon=True)
        self.conn = conn
        self.ziel = ziel
        self.pasv: socket.socket | None = None

    def senden(self, text: str) -> None:
        self.conn.sendall((text + "\r\n").encode())

    def run(self) -> None:
        f = self.conn.makefile("rb")
        self.senden("220 mock-ftp bereit")
        while True:
            zeile = f.readline()
            if not zeile:
                break
            befehl, _, arg = zeile.decode(errors="replace").strip().partition(" ")
            befehl = befehl.upper()
            if befehl in ("USER", "PASS"):
                self.senden("230 angemeldet")
            elif befehl == "TYPE":
                self.senden("200 Typ gesetzt")
            elif befehl == "PWD":
                self.senden('257 "/"')
            elif befehl in ("CWD", "MKD"):
                self.senden("250 ok")
            elif befehl == "SIZE":
                datei = self.ziel / arg.strip("/")
                self.senden("213 %d" % datei.stat().st_size if datei.exists() else "550 fehlt")
            elif befehl == "PASV":
                self.pasv = socket.socket()
                self.pasv.bind(("127.0.0.1", 0))
                self.pasv.listen(1)
                port = self.pasv.getsockname()[1]
                self.senden(f"227 Entering Passive Mode (127,0,0,1,{port >> 8},{port & 0xFF})")
            elif befehl in ("STOR", "APPE"):
                if self.pasv is None:
                    self.senden("425 kein PASV")
                    continue
                self.senden("150 sende Daten")
                daten_conn, _ = self.pasv.accept()
                datei = self.ziel / Path(arg.strip("/")).name
                with open(datei, "wb") as fh:
                    while True:
                        block = daten_conn.recv(65536)
                        if not block:
                            break
                        fh.write(block)
                daten_conn.close()
                self.pasv.close()
                self.pasv = None
                print(f"[ftp] empfangen: {datei.name} ({datei.stat().st_size} Byte)")
                self.senden("226 gespeichert")
            elif befehl == "LIST":
                self.senden("150 Liste folgt")
                daten_conn, _ = self.pasv.accept() if self.pasv else (None, None)
                if daten_conn:
                    for datei in sorted(self.ziel.iterdir()):
                        daten_conn.sendall(f"-rw-r--r-- 1 ftp ftp {datei.stat().st_size} {datei.name}\r\n".encode())
                    daten_conn.close()
                    self.pasv.close()
                    self.pasv = None
                self.senden("226 fertig")
            elif befehl == "QUIT":
                self.senden("221 tschuess")
                break
            else:
                self.senden("200 ok")
        self.conn.close()


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--port", type=int, default=2121)
    ap.add_argument("--dir", default="/tmp/ftpdrop")
    args = ap.parse_args()
    ziel = Path(args.dir)
    ziel.mkdir(parents=True, exist_ok=True)
    srv = socket.socket()
    srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    srv.bind(("", args.port))
    srv.listen(5)
    print(f"[ftp] lauscht auf {args.port}, Ablage {ziel}")
    while True:
        conn, adresse = srv.accept()
        Sitzung(conn, adresse, ziel).start()


if __name__ == "__main__":
    main()
