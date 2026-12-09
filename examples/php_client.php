<?php
/**
 * Beispiel-Client fuer den gwctl-Server (JSON-API).
 *
 * Voraussetzung: gwctl serve --bind 0.0.0.0 --port 18080 --token <GEHEIM>
 * Aufruf:        php php_client.php
 */

final class GwctlClient
{
    public function __construct(
        private string $baseUrl,
        private string $token,
        private int $timeoutSeconds = 30
    ) {
    }

    /** @return array<string,mixed> */
    private function post(string $pfad, array $daten): array
    {
        $rumpf = json_encode($daten, JSON_THROW_ON_ERROR);
        if (function_exists('curl_init')) {
            return $this->postCurl($pfad, $rumpf);
        }
        return $this->postStream($pfad, $rumpf);
    }

    /** @return array<string,mixed> */
    private function postStream(string $pfad, string $rumpf): array
    {
        $kontext = stream_context_create([
            'http' => [
                'method'  => 'POST',
                'header'  => "Content-Type: application/json\r\nX-Auth-Token: {$this->token}\r\n",
                'content' => $rumpf,
                'timeout' => $this->timeoutSeconds,
                'ignore_errors' => true,
            ],
        ]);
        $antwort = @file_get_contents($this->baseUrl . $pfad, false, $kontext);
        if ($antwort === false) {
            throw new RuntimeException('gwctl nicht erreichbar (' . $this->baseUrl . $pfad . ')');
        }
        $status = 0;
        foreach ($http_response_header ?? [] as $zeile) {
            if (preg_match('#^HTTP/\S+\s+(\d{3})#', $zeile, $m)) {
                $status = (int)$m[1];
            }
        }
        return $this->auswerten($antwort, $status);
    }

    /** @return array<string,mixed> */
    private function postCurl(string $pfad, string $rumpf): array
    {
        $ch = curl_init($this->baseUrl . $pfad);
        curl_setopt_array($ch, [
            CURLOPT_POST           => true,
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_TIMEOUT        => $this->timeoutSeconds,
            CURLOPT_HTTPHEADER     => [
                'Content-Type: application/json',
                'X-Auth-Token: ' . $this->token,
            ],
            CURLOPT_POSTFIELDS     => $rumpf,
        ]);
        $antwort = curl_exec($ch);
        if ($antwort === false) {
            $fehler = curl_error($ch);
            curl_close($ch);
            throw new RuntimeException("gwctl nicht erreichbar: $fehler");
        }
        $status = curl_getinfo($ch, CURLINFO_RESPONSE_CODE);
        curl_close($ch);
        return $this->auswerten($antwort, $status);
    }

    /** @return array<string,mixed> */
    private function auswerten(string $antwort, int $status): array
    {
        $json = json_decode($antwort, true, 512, JSON_THROW_ON_ERROR);
        if ($status >= 400 || ($json['ok'] ?? false) !== true) {
            throw new RuntimeException('gwctl-Fehler: ' . ($json['error'] ?? "HTTP $status"));
        }
        return $json;
    }

    /** @return array<int,array<string,mixed>> */
    public function scan(int $timeout = 3): array
    {
        return $this->post('/v1/scan', ['timeout' => $timeout])['devices'];
    }

    /** @return array<string,mixed> */
    public function probe(string $ip, ?string $mac = null, int $port = 4801): array
    {
        return $this->post('/v1/device/probe', [
            'ip' => $ip, 'mac' => $mac, 'port' => $port,
        ])['device'];
    }

    /** Liefert Rohrahmen und .ktc-Inhalt (beides Base64). */
    public function readConfig(string $ip, string $passwort, ?string $mac = null, int $port = 4801): array
    {
        return $this->post('/v1/config/read', [
            'ip' => $ip, 'port' => $port, 'mac' => $mac,
            'user' => 'Admin', 'password' => $passwort,
            'timeoutMs' => 20000,
        ]);
    }

    /** Schreibt einen zuvor gelesenen Rahmen (Base64) zurueck. */
    public function writeConfig(string $ip, string $passwort, string $rahmenBase64, ?string $mac = null, int $port = 4801): array
    {
        return $this->post('/v1/config/write', [
            'ip' => $ip, 'port' => $port, 'mac' => $mac,
            'password' => $passwort, 'config' => $rahmenBase64,
        ]);
    }

    /**
     * Mehrere Anlagen in einem Aufruf.
     *
     * $operationen = [
     *   ['op' => 'probe', 'device' => ['ip' => '192.168.1.50']],
     *   ['op' => 'read',  'device' => ['ip' => '192.168.1.51', 'password' => 'Kundendienst']],
     *   ['op' => 'write', 'device' => ['ip' => '192.168.1.52', 'password' => 'Kundendienst'],
     *                      'config' => $rahmenBase64],
     * ];
     *
     * @param array<int,array<string,mixed>> $operationen
     */
    public function batch(array $operationen): array
    {
        return $this->post('/v1/batch', ['operations' => $operationen])['results'];
    }
}

// ---------------------------------------------------------------- Beispiel

$client = new GwctlClient('http://127.0.0.1:18080', getenv('GWCTL_TOKEN') ?: 'test123');

try {
    foreach ($client->scan(3) as $geraet) {
        printf("%s  Typ %d  FW %s  %s\n",
            $geraet['mac'], $geraet['type'], $geraet['firmware'], $geraet['ip']);
    }

    // Ziele aus GWCTL_TARGETS (ip[:passwort],...), sonst die gefundenen Geräte
    $zielAngabe = getenv('GWCTL_TARGETS');
    if ($zielAngabe) {
        $anlagen = array_map(static function (string $eintrag): array {
            [$ip, $pw] = array_pad(explode(':', $eintrag, 2), 2, 'Kundendienst');
            return ['ip' => $ip, 'password' => $pw];
        }, array_filter(array_map('trim', explode(',', $zielAngabe))));
    } else {
        $anlagen = array_map(
            static fn(array $g) => ['ip' => $g['ip'], 'password' => 'Kundendienst'],
            $anlagen
        );
    }

    if (!$anlagen) {
        throw new RuntimeException('keine Ziele (GWCTL_TARGETS oder Scan-Ergebnis leer)');
    }

    $ergebnisse = $client->batch(array_map(
        static fn(array $a) => ['op' => 'read', 'device' => $a],
        $anlagen
    ));

    foreach ($ergebnisse as $ergebnis) {
        if (!($ergebnis['ok'] ?? false)) {
            printf("%s: Fehler %s\n", $ergebnis['ip'], $ergebnis['error']);
            continue;
        }
        $ktc = base64_decode($ergebnis['ktc'], true);
        $datei = sprintf('config_%s.ktc', str_replace('.', '_', $ergebnis['ip']));
        file_put_contents($datei, $ktc);
        printf("%s: %d Byte gespeichert in %s\n", $ergebnis['ip'], strlen($ktc), $datei);
    }
} catch (Throwable $e) {
    fwrite(STDERR, 'Abbruch: ' . $e->getMessage() . PHP_EOL);
    exit(2);
}
