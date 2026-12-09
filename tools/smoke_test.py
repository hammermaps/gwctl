#!/usr/bin/env python3
"""Smoketest des gwctl-Dienstes auf dem Proxy."""
import json, time, urllib.request, urllib.error

import os
BASIS = os.environ.get("GWCTL_BASIS", "http://127.0.0.1:18081")
TOKEN = os.environ.get("GWCTL_TOKEN", "prueftoken")
ergebnisse = []

def ruf(pfad, rumpf=None, token=TOKEN, methode="POST"):
    daten = json.dumps(rumpf).encode() if rumpf is not None else None
    kopf = {"Content-Type": "application/json"}
    if token:
        kopf["X-Auth-Token"] = token
    req = urllib.request.Request(BASIS + pfad, data=daten, headers=kopf, method=methode)
    try:
        with urllib.request.urlopen(req, timeout=25) as a:
            return a.status, json.load(a)
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.load(e)
        except Exception:
            return e.code, {}

def pruefe(name, bedingung, detail=""):
    ergebnisse.append((name, bool(bedingung), detail))
    print(("  PASS  " if bedingung else "  FAIL  ") + name + (f"   [{detail}]" if detail else ""))

print("== Dienst ==")
code, h = ruf("/health", None, token=None, methode="GET")
pruefe("health", code == 200 and h.get("ok") is True, f"{code} {h}")

code, s = ruf("/v1/sites", {})
pruefe("sites", code == 200 and s.get("count") == 9, f"{code} count={s.get('count')}")

code, r = ruf("/v1/modbus/read", {"ip": "172.30.66.15", "unit": 22, "fc": "holding", "start": 0, "count": 4})
pruefe("read echtes Gerät (ip/unit)", code == 200 and r.get("ok") and len(r.get("values", [])) == 4,
       f"{code} {r.get('values')}")

code, r = ruf("/v1/modbus/read", {"ip": "172.30.66.15", "unit": 22, "fc": "coils", "start": 0, "count": 8})
pruefe("read coils", code == 200 and len(r.get("values", [])) == 8 and len(r.get("bits", [])) == 8,
       f"{code} {r.get('values')}")

code, r = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "port": 1702, "unit": 2, "fc": "holding", "start": 0, "count": 8})
pruefe("read Simulator (ip/port/unit)", code == 200 and len(r.get("values", [])) == 8, f"{code}")

code, r = ruf("/v1/modbus/read", {"ip": "172.30.66.15", "unit": 22, "fc": "holding", "start": 0, "count": 4})
pruefe("Cache greift (2. Read)", r.get("cached") is True, f"cached={r.get('cached')} alter={r.get('alterSekunden')}")

code, r = ruf("/v1/modbus/read", {"ip": "172.30.66.15", "unit": 22, "fc": "holding", "start": 0, "count": 4, "force": True})
pruefe("force umgeht Cache", r.get("cached") is False, f"cached={r.get('cached')}")

code, c = ruf("/v1/cache", {})
pruefe("cache-Info", code == 200 and c.get("ttl") == 5, f"{code} eintraege={c.get('eintraege')}")

code, w = ruf("/v1/modbus/write", {"ip": "127.0.0.1", "port": 1702, "unit": 2, "address": 4, "value": 600})
pruefe("write Einzelwert (ip/unit)", code == 200 and w.get("ok"), f"{code} {w.get('error')}")

code, w = ruf("/v1/modbus/write", {"ip": "127.0.0.1", "port": 1702, "unit": 2, "address": 4, "values": [600, 2]})
pruefe("write Mehrfach FC16", code == 200 and w.get("values") == [600, 2], f"{code} {w.get('error')}")

time.sleep(1.5)
code, r = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "port": 1702, "unit": 2, "fc": "holding", "start": 4, "count": 2})
pruefe("write gegengelesen", r.get("values") == [600, 2], f"{r.get('values')}")

code, w = ruf("/v1/modbus/write", {"ip": "172.30.66.15", "unit": 22, "address": 5, "value": 1})
pruefe("write echtes Gerät -> 502", code == 502 and "unzulaessige Funktion" in (w.get("error") or ""), f"{code} {w.get('error')}")

code, st = ruf("/v1/stats", {"ip": "172.30.66.15", "unit": 22, "hours": 24})
pruefe("stats per ip/unit", code == 200 and st.get("count", 0) > 0, f"count={st.get('count')} zeilen={st.get('zeilen')}")

code, tg = ruf("/v1/stats/daily", {"ip": "172.30.66.15", "unit": 22, "days": 7})
pruefe("stats/daily per ip/unit", code == 200 and tg.get("count", 0) > 0, f"count={tg.get('count')}")

code, wa = ruf("/v1/maintenance", {"aggregateDays": 2, "retentionDays": 365})
pruefe("maintenance", code == 200 and wa.get("ok"), f"aggregates={wa.get('aggregates')} deleted={wa.get('deleted')}")

code, co = ruf("/v1/modbus/collect", {"parallel": 4})
pruefe("collect alle", co.get("fehler") == 0 and co.get("anlagen") == 9,
       f"anlagen={co.get('anlagen')} werte={co.get('werte')} fehler={co.get('fehler')}")

code, u = ruf("/v1/modbus/read", {"ip": "10.9.9.9", "unit": 1})
pruefe("unbekannte IP -> 400", code == 400, f"{code}")

code, u = ruf("/v1/modbus/read", {"ip": "127.0.0.1", "unit": 2})
pruefe("mehrdeutige IP -> 400", code == 400, f"{code}")

code, u = ruf("/v1/sites", {}, token=None)
pruefe("ohne Token -> 401", code == 401, f"{code}")

print()
ok = sum(1 for _, b, _ in ergebnisse if b)
print(f"Ergebnis: {ok}/{len(ergebnisse)} bestanden")
