#!/usr/bin/env bash
# Baut gwctl fuer Linux und Windows.
#
#   ./build_all.sh                      Linux x64 + Windows x64, selbstenthaltend
#   ./build_all.sh --framework-dependent  kleiner, benoetigt .NET 9 auf dem Ziel
#   ./build_all.sh --clean              vorher bin/obj/dist loeschen
#   ./build_all.sh --runtimes linux-x64,linux-arm64,win-x64
#   ./build_all.sh --no-archive          keine .tar.gz/.zip erzeugen
#
# Ergebnis:
#   dist/linux-x64/gwctl           (bzw. mit -fx: dist/linux-x64-fx/…)
#   dist/win-x64/gwctl.exe
#   dist/gwctl-linux-x64.tar.gz, dist/gwctl-win-x64.zip
#   dist/SHA256SUMS.txt
set -euo pipefail

PROJEKT="$(cd "$(dirname "$0")" && pwd)"
AUSGABE="$PROJEKT/dist"
RUNTIMES=("linux-x64" "win-x64")
SELBSTENTHALTEND=true
SAUBERN=false
ARCHIVIEREN=true
KONFIGURATION="Release"

farbe() { printf '\033[1;34m%s\033[0m\n' "$*"; }
fehler() { printf '\033[1;31mFehler: %s\033[0m\n' "$*" >&2; exit 1; }

while [[ $# -gt 0 ]]; do
    case "$1" in
        --framework-dependent|-fx) SELBSTENTHALTEND=false ;;
        --self-contained)          SELBSTENTHALTEND=true ;;
        --clean)                   SAUBERN=true ;;
        --no-archive)              ARCHIVIEREN=false ;;
        --configuration|-c)        KONFIGURATION="${2:?Wert fehlt}"; shift ;;
        --runtimes)                IFS=',' read -r -a RUNTIMES <<< "${2:?Wert fehlt}"; shift ;;
        --help|-h)
            sed -n '2,20p' "$0" | sed 's/^# \{0,1\}//'
            exit 0 ;;
        *) fehler "unbekannte Option '$1' (--help fuer Hilfe)" ;;
    esac
    shift
done

command -v dotnet >/dev/null || fehler "dotnet-SDK nicht gefunden"

farbe "Projekt : $PROJEKT"
farbe "Konfig   : $KONFIGURATION"
farbe "Varianten: ${RUNTIMES[*]}"
farbe "Modus    : $([[ $SELBSTENTHALTEND == true ]] && echo 'selbstenthaltend' || echo 'framework-abhaengig')"

if [[ $SAUBERN == true ]]; then
    farbe "== Aufraeumen =="
    rm -rf "$PROJEKT/bin" "$PROJEKT/obj" "$AUSGABE"
fi

mkdir -p "$AUSGABE"
SUFFIX=""
[[ $SELBSTENTHALTEND == true ]] || SUFFIX="-fx"

for RID in "${RUNTIMES[@]}"; do
    ZIEL="$AUSGABE/$RID$SUFFIX"
    farbe "== Publish $RID =="
    rm -rf "$ZIEL"
    dotnet publish "$PROJEKT/gwctl.csproj" \
        -c "$KONFIGURATION" \
        -r "$RID" \
        --self-contained "$SELBSTENTHALTEND" \
        -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -p:InvariantGlobalization=true \
        -p:DebugType=none \
        -p:EnableCompressionInSingleFile=true \
        -o "$ZIEL" \
        --nologo -v minimal

    if [[ "$RID" == win-* ]]; then
        BINARY="$ZIEL/gwctl.exe"
    else
        BINARY="$ZIEL/gwctl"
        chmod +x "$BINARY"
    fi
    [[ -f "$BINARY" ]] || fehler "Binary fehlt: $BINARY"
    printf '   %-52s %10s\n' "$BINARY" "$(du -h "$BINARY" | cut -f1)"
done

farbe "== Pruefsummen =="
(
    cd "$AUSGABE"
    : > SHA256SUMS.txt
    for RID in "${RUNTIMES[@]}"; do
        DATEI="$RID$SUFFIX/gwctl"
        [[ "$RID" == win-* ]] && DATEI="$RID$SUFFIX/gwctl.exe"
        sha256sum "$DATEI" >> SHA256SUMS.txt
    done
    cat SHA256SUMS.txt
)

if [[ $ARCHIVIEREN == true ]]; then
    farbe "== Archive =="
    for RID in "${RUNTIMES[@]}"; do
        QUELLE="$AUSGABE/$RID$SUFFIX"
        if [[ "$RID" == win-* ]]; then
            ARCHIV="$AUSGABE/gwctl-$RID$SUFFIX.zip"
            (cd "$QUELLE" && zip -q -9 -j "$ARCHIV" gwctl.exe)
        else
            ARCHIV="$AUSGABE/gwctl-$RID$SUFFIX.tar.gz"
            tar -C "$QUELLE" -czf "$ARCHIV" gwctl
        fi
        printf '   %-52s %10s\n' "$ARCHIV" "$(du -h "$ARCHIV" | cut -f1)"
    done
fi

farbe "== Fertig =="
find "$AUSGABE" -maxdepth 2 -type f \( -name 'gwctl*' -o -name 'SHA256SUMS.txt' \) -printf '   %-60p %10s\n' | sort
echo
echo "Start Linux : $AUSGABE/linux-x64$SUFFIX/gwctl serve --port 18080 --token <geheim>"
echo "Start Windows: $AUSGABE\\win-x64$SUFFIX\\gwctl.exe serve --port 18080 --token <geheim>"
