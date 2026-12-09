<?php
/**
 * Beispiel: PHP-Backend liest und schreibt ueber das gwctl-JSON-Gateway.
 *
 * Aufruf:  GWCTL_TOKEN=geheim php examples/php_modbus.php
 * Nutzt nur curl, keine Abhaengigkeiten.
 */
declare(strict_types=1);

const BASIS = 'http://127.0.0.1:18080';

function gw(string $pfad, array $rumpf = []): array
{
    $kopf = ['Content-Type: application/json'];
    $token = getenv('GWCTL_TOKEN');
    if ($token !== false && $token !== '') {
        $kopf[] = 'X-Auth-Token: ' . $token;
    }
    if (function_exists('curl_init')) {
        $ch = curl_init(BASIS . $pfad);
        curl_setopt_array($ch, [
            CURLOPT_POST => true,
            CURLOPT_POSTFIELDS => json_encode($rumpf),
            CURLOPT_HTTPHEADER => $kopf,
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_TIMEOUT => 30,
        ]);
        $antwort = curl_exec($ch);
        if ($antwort === false) {
            throw new RuntimeException('HTTP: ' . curl_error($ch));
        }
        $status = curl_getinfo($ch, CURLINFO_RESPONSE_CODE);
        curl_close($ch);
    } else {
        // Fallback ohne curl-Extension (allow_url_fopen muss aktiv sein)
        $kontext = stream_context_create(['http' => [
            'method' => 'POST',
            'header' => implode("\r\n", $kopf),
            'content' => json_encode($rumpf),
            'timeout' => 30,
            'ignore_errors' => true,
        ]]);
        $antwort = @file_get_contents(BASIS . $pfad, false, $kontext);
        if ($antwort === false) {
            throw new RuntimeException('HTTP: Aufruf fehlgeschlagen (curl fehlt, allow_url_fopen aus?)');
        }
        $status = 0;
        foreach ($http_response_header ?? [] as $zeile) {
            if (preg_match('#^HTTP/\S+ (\d{3})#', $zeile, $m)) {
                $status = (int)$m[1];
            }
        }
    }
    $daten = json_decode($antwort, true, 512, JSON_THROW_ON_ERROR);
    if ($status >= 400 || empty($daten['ok'])) {
        throw new RuntimeException($daten['error'] ?? ('HTTP ' . $status));
    }
    return $daten;
}

// 1) Anlagen auflisten
$anlagen = gw('/v1/sites');
printf("%d Anlagen im Register\n", $anlagen['count']);
foreach ($anlagen['sites'] as $a) {
    printf("  %-16s %s:%d unit=%d register=%d\n", $a['name'], $a['host'], $a['port'], $a['unit'], $a['register']);
}

// 2) Einzelwert lesen (Vorlauftemperatur im Beispiel-Register 0 des Reglers)
$lesen = gw('/v1/modbus/read', ['site' => 'Haus Sued', 'fc' => 'holding', 'start' => 0, 'count' => 3]);
printf("Haus Sued 0..2: %s\n", implode(', ', $lesen['values']));

// 3) Sollwert schreiben (FC6)
gw('/v1/modbus/write', ['site' => 'Haus Sued', 'address' => 10, 'value' => 1500]);

// 4) Alle Anlagen sammeln und Statistik der letzten Stunde holen
$sammel = gw('/v1/modbus/collect', ['parallel' => 4]);
printf("Sammellauf: %d Messungen, %d Fehler\n", $sammel['messungen'], $sammel['fehler']);

$statistik = gw('/v1/stats', ['hours' => 1]);
printf("Statistik: %d Registerwerte\n", $statistik['count']);
foreach (array_slice($statistik['stats'], 0, 5) as $s) {
    printf("  %-16s %-8s Reg %3d  min %8.1f  max %8.1f  mittel %8.1f\n",
        $s['anlage'], $s['funktion'], $s['register'], $s['min'], $s['max'], $s['mittel']);
}
