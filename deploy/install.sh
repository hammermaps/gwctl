#!/usr/bin/env bash
# Installiert gwctl als systemd-Dienst.
#
#   sudo ./deploy/install.sh [pfad/zur/gwctl-binary]
#
# Standard-Binary: dist/gwctl (self-contained, mit
#   dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o dist
# erzeugt).
set -euo pipefail

# Erstes Argument oder automatische Suche im dist/-Baum.
BINARY="${1:-}"
if [[ -z "$BINARY" ]]; then
    for kandidat in dist/linux-x64/gwctl dist/gwctl; do
        [[ -f "$kandidat" ]] && BINARY="$kandidat" && break
    done
fi
BINARY="${BINARY:-dist/linux-x64/gwctl}"
ZIEL=/opt/gwctl/gwctl
DATEN=/var/lib/gwctl
UNIT=/etc/systemd/system/gwctl.service
ENVDIR=/etc/gwctl
ENVFILE="$ENVDIR/gwctl.env"

if [[ $EUID -ne 0 ]]; then
    echo "Bitte mit root-Rechten starten (sudo $0)" >&2
    exit 1
fi
if [[ ! -f "$BINARY" ]]; then
    echo "Binary '$BINARY' nicht gefunden. Erst bauen:" >&2
    echo "  dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o dist" >&2
    exit 1
fi

echo "== Dienstbenutzer =="
if ! id -u gwctl >/dev/null 2>&1; then
    useradd --system --no-create-home --shell /usr/sbin/nologin gwctl
    echo "  Benutzer 'gwctl' angelegt"
else
    echo "  Benutzer 'gwctl' vorhanden"
fi

echo "== Datenverzeichnis =="
install -d -m 0750 -o gwctl -g gwctl "$DATEN"
echo "  $DATEN (Eigentümer gwctl)"

echo "== Installation nach /opt/gwctl =="
install -d -m 0755 /opt/gwctl
install -m 0755 "$BINARY" "$ZIEL"
# Dokumentation mitliefern, falls vorhanden
for datei in README.md DOKUMENTATION.md; do
    [[ -f "$datei" ]] && install -m 0644 "$datei" "/opt/gwctl/$datei"
done

echo "== Konfiguration =="
install -d -m 0750 "$ENVDIR"
chown root:gwctl "$ENVDIR"
if [[ ! -f "$ENVFILE" ]]; then
    install -m 0640 -g gwctl deploy/gwctl.env.example "$ENVFILE"
    TOKEN=$(head -c 24 /dev/urandom | base64 | tr -d '/+=' | cut -c1-24)
    sed -i "s/^GWCTL_TOKEN=.*/GWCTL_TOKEN=$TOKEN/" "$ENVFILE"
    echo "  $ENVFILE angelegt, Token: $TOKEN"
    echo "  (bitte notieren - steht in $ENVFILE)"
else
    echo "  $ENVFILE existiert bereits, unveraendert"
fi

if [[ ! -f "$ENVDIR/sites.json" ]]; then
    install -m 0640 -g gwctl sites.json.example "$ENVDIR/sites.json"
    echo "  $ENVDIR/sites.json aus Vorlage angelegt (Anlagen anpassen)"
else
    echo "  $ENVDIR/sites.json existiert bereits, unveraendert"
fi

echo "== systemd-Unit =="
install -m 0644 deploy/gwctl.service "$UNIT"
systemctl daemon-reload
systemctl enable --now gwctl.service
sleep 1
systemctl --no-pager --full status gwctl.service || true

PORT=$(grep -E '^GWCTL_PORT=' "$ENVFILE" | cut -d= -f2)
TOKEN2=$(grep -E '^GWCTL_TOKEN=' "$ENVFILE" | cut -d= -f2)
echo
echo "Test:"
echo "  curl -s -H 'X-Auth-Token: $TOKEN2' http://127.0.0.1:${PORT:-18080}/health"
echo
echo "Logs: journalctl -u gwctl -f"
