/* gwctl Weboberflaeche – Vue 3 (global build), alle Funktionen ueber /v1/*. */
const { createApp } = Vue;

const baudraten = () => [2400, 4800, 9600, 19200, 38400, 57600, 115200]
  .map((b) => [b, String(b)]);

const leeresZiel = () => ({ ip: "", port: 4801, mac: "", user: "Admin", password: "", noScan: true });

createApp({
  data() {
    return {
      theme: "light",
      token: localStorage.getItem("gwctl.token") || "",
      verbunden: false,
      laeuft: false,
      scanTimeout: 3,
      geraete: [],
      info: null,
      form: leeresZiel(),
      ziel: leeresZiel(),
      zielIndex: -1,
      gelesen: null,
      felder: null,
      masken: [
        { id: "m_lan", titel: "LAN / DHCP", felder: [
          { pfad: "lan.statisch", titel: "statische IP-Adresse", typ: "bool" },
          { pfad: "lan.dhcpServer", titel: "DHCP-Server im Gerät", typ: "bool" },
          { pfad: "lan.ip", titel: "IP-Adresse", typ: "text" },
          { pfad: "lan.subnetz", titel: "Subnetzmaske", typ: "text" },
          { pfad: "lan.gateway", titel: "Gateway", typ: "text" },
          { pfad: "lan.dns", titel: "DNS-Server", typ: "text" },
          { pfad: "lan.dhcpStart", titel: "DHCP-Startadresse", typ: "text" },
        ] },
        { id: "m_portal", titel: "Portal", felder: [
          { pfad: "portal.aktiv", titel: "Portal aktiviert", typ: "bool" },
          { pfad: "portal.domain1", titel: "Portal-Server 1", typ: "text" },
          { pfad: "portal.domain2", titel: "Portal-Server 2 (Ausweich)", typ: "text" },
          { pfad: "portal.port1", titel: "Port 1", typ: "zahl" },
          { pfad: "portal.port2", titel: "Port 2", typ: "zahl" },
          { pfad: "portal.keepAlive", titel: "Keep-Alive (s)", typ: "zahl" },
          { pfad: "portal.pushIntervalle.0", titel: "Push-Intervall 1 (min, 0 = aus)", typ: "zahl" },
          { pfad: "portal.pushIntervalle.1", titel: "Push-Intervall 2 (min)", typ: "zahl" },
          { pfad: "portal.pushIntervalle.2", titel: "Push-Intervall 3 (min)", typ: "zahl" },
          { pfad: "portal.pushIntervalle.3", titel: "Push-Intervall 4 (min)", typ: "zahl" },
        ] },
        { id: "m_modbus", titel: "Modbus", felder: [
          { pfad: "modbus.master", titel: "UART als Modbus-Master", typ: "bool" },
          { pfad: "modbus.rahmenFormat", titel: "erweitertes Frame-Format", typ: "bool" },
          { pfad: "modbus.zeitBroadcast", titel: "Uhrzeit-Broadcast", typ: "bool" },
          { pfad: "modbus.aesErzwingen", titel: "AES erzwingen", typ: "bool" },
          { pfad: "modbus.baudRS232", titel: "Baudrate RS232", typ: "zahl" },
          { pfad: "modbus.baudRS485", titel: "Baudrate RS485", typ: "zahl" },
          { pfad: "modbus.empfangsTimeout", titel: "Timeout (ms)", typ: "zahl" },
          { pfad: "modbus.geraeteAdresse", titel: "Gateway-Adresse", typ: "zahl" },
          { pfad: "modbus.tcpPort", titel: "Modbus-TCP-Port", typ: "zahl" },
        ] },
        { id: "m_ntp", titel: "Zeit / NTP", felder: [
          { pfad: "ntp.aktiv", titel: "NTP aktiviert", typ: "bool" },
          { pfad: "ntp.server", titel: "NTP-Server", typ: "text" },
          { pfad: "ntp.zyklus", titel: "Zyklus (min)", typ: "zahl" },
          { pfad: "ntp.zeitzoneStunden", titel: "Zeitzone (Stunden)", typ: "zahl" },
          { pfad: "ntp.sommerzeit", titel: "automatische Sommerzeit", typ: "bool" },
        ] },
        { id: "m_meldungen", titel: "Meldungen (E-Mail / SMS)", felder: [
          { pfad: "meldungen.smtpHost", titel: "SMTP-Server", typ: "text" },
          { pfad: "meldungen.smtpPort", titel: "SMTP-Port", typ: "zahl" },
          { pfad: "meldungen.smtpBenutzer", titel: "SMTP-Benutzer", typ: "text" },
          { pfad: "meldungen.smtpVon", titel: "Absender", typ: "text" },
          { pfad: "meldungen.smtpAn", titel: "Empfänger", typ: "text" },
          { pfad: "meldungen.smsNummer", titel: "SMS-Nummer", typ: "text" },
          { pfad: "meldungen.verzoegerung", titel: "Verzögerung (s)", typ: "zahl" },
          { pfad: "meldungen.maxProTag", titel: "max. Meldungen/Tag", typ: "zahl" },
          { pfad: "meldungen.text1", titel: "Meldungstext 1", typ: "text" },
          { pfad: "meldungen.text2", titel: "Meldungstext 2", typ: "text" },
          { pfad: "meldungen.text3", titel: "Meldungstext 3", typ: "text" },
        ] },
        { id: "m_experte", titel: "Experte (UART)", felder: [
          { pfad: "experte.rs232Baud", titel: "Baudrate RS232", typ: "auswahl", optionen: baudraten() },
          { pfad: "experte.rs232Datenbits", titel: "RS232 8 Datenbits (sonst 7)", typ: "bool" },
          { pfad: "experte.rs232Paritaet", titel: "RS232 Parität", typ: "auswahl",
            optionen: [[0, "keine (N)"], [1, "gerade (E)"], [2, "ungerade (O)"]] },
          { pfad: "experte.rs232Stoppbits", titel: "RS232 Stoppbits", typ: "auswahl",
            optionen: [[1, "1 Stoppbit"], [2, "2 Stoppbits"]] },
          { pfad: "experte.rs485Baud", titel: "Baudrate RS485", typ: "auswahl", optionen: baudraten() },
          { pfad: "experte.rs485Datenbits", titel: "RS485 8 Datenbits", typ: "bool" },
          { pfad: "experte.rs485Paritaet", titel: "RS485 Parität", typ: "auswahl",
            optionen: [[0, "keine (N)"], [1, "gerade (E)"], [2, "ungerade (O)"]] },
          { pfad: "experte.rs485Stoppbits", titel: "RS485 Stoppbits", typ: "auswahl",
            optionen: [[1, "1 Stoppbit"], [2, "2 Stoppbits"]] },
          { pfad: "experte.empfangsTimeout", titel: "Empfangs-Timeout (ms)", typ: "zahl" },
          { pfad: "experte.ttlAktiv", titel: "TTL-Schnittstelle aktiv", typ: "bool" },
          { pfad: "experte.slaveModus", titel: "Modbus-RTU-Slave-Modus", typ: "bool" },
        ] },
        { id: "m_mbus", titel: "M-Bus", felder: [
          { pfad: "mbus.aktiv", titel: "M-Bus aktiviert", typ: "bool" },
          { pfad: "mbus.startAdresse", titel: "Startadresse Zählerbus", typ: "zahl" },
          { pfad: "mbus.verbindungsTimeout", titel: "Verbindungs-Timeout (s)", typ: "zahl" },
          { pfad: "mbus.wmzIntervall", titel: "WMZ-Intervall (s)", typ: "zahl" },
          { pfad: "mbus.reglerSchluessel", titel: "Regler-Schlüsselnummer", typ: "zahl" },
          { pfad: "mbus.wmzAdressen.0", titel: "Zähler 1 Adresse (255 = aus)", typ: "zahl" },
          { pfad: "mbus.wmzAdressen.1", titel: "Zähler 2 Adresse", typ: "zahl" },
          { pfad: "mbus.wmzAdressen.2", titel: "Zähler 3 Adresse", typ: "zahl" },
          { pfad: "mbus.wmzModus.0", titel: "Zähler 1 Modus", typ: "zahl" },
          { pfad: "mbus.wmzModus.1", titel: "Zähler 2 Modus", typ: "zahl" },
          { pfad: "mbus.wmzModus.2", titel: "Zähler 3 Modus", typ: "zahl" },
          { pfad: "mbus.wmzTyp.0", titel: "Zähler 1 Typ", typ: "zahl" },
          { pfad: "mbus.wmzTyp.1", titel: "Zähler 2 Typ", typ: "zahl" },
          { pfad: "mbus.wmzTyp.2", titel: "Zähler 3 Typ", typ: "zahl" },
        ] },
        { id: "m_tcpweiter", titel: "TCP-Weiterleitung", felder: [
          { pfad: "tcpWeiterleitung.timeout", titel: "Verbindungs-Timeout (ms)", typ: "zahl" },
          { pfad: "tcpWeiterleitung.versuche", titel: "max. Versuche", typ: "zahl" },
          { pfad: "tcpWeiterleitung.blockierZeit", titel: "Blockierzeit (s)", typ: "zahl" },
          { pfad: "tcpWeiterleitung.pufferGroesse", titel: "Puffergröße", typ: "zahl" },
          { pfad: "tcpWeiterleitung.domains", titel: "Gateway-Liste Domains (JSON: host, port)", typ: "json" },
          { pfad: "tcpWeiterleitung.ips", titel: "Gateway-Liste IPs (JSON: ip, port)", typ: "json" },
          { pfad: "tcpWeiterleitung.stations", titel: "Stationen (JSON: unit, host)", typ: "json" },
        ] },
        { id: "m_analog", titel: "Relais / Analogeingang", felder: [
          { pfad: "analog.spannung", titel: "Eingang 0–10 V (sonst Pt1000)", typ: "bool" },
          { pfad: "analog.schaltpegel", titel: "Schaltpegel", typ: "zahl" },
          { pfad: "analog.hysterese", titel: "Schaltdifferenz", typ: "zahl" },
          { pfad: "analog.richtungAbwaerts", titel: "Relais bei Unterschreiten", typ: "bool" },
        ] },
      ],
      geschrieben: null,
      rahmenBase64: "",
      batchListe: "",
      ergebnisse: [],
      batchLaufend: false,
      batchFertig: 0,
      batchGesamt: 0,
      dbInfo: null,
      statistik: [],
      tageswerte: [],
      anlagen: [],
      statSite: "",
      statHours: 24,
      statTage: 30,
      statZeit: "",
      datenLaeuft: false,
      // Einbettung in ein Portal: ?embed=1 blendet Kopf und Fuss ein/aus
      einbetten: false,
      log: [],
    };
  },

  mounted() {
    this.leseEinbettung();
    this.ladeTheme();
    this.health();
    this.ladeAnlagen();
    setInterval(() => this.health(true), 30000);
  },

  watch: {
    zielIndex(i) {
      if (i >= 0 && this.geraete[i]) {
        const g = this.geraete[i];
        this.ziel = {
          ip: g.ip, port: g.port || 4801, mac: g.mac,
          user: this.form.user || "Admin",
          password: this.form.password || this.ziel.password,
          noScan: true,
        };
      }
    },
  },

  methods: {
    // ------------------------------------------------------------ Einbettung
    /**
     * Einbett-Modus: ?embed=1 blendet die grosse Kopfleiste aus und meldet die
     * Hoehe an die Elternseite (postMessage), damit das iframe ohne Scrollbalken
     * mitwaechst. ?token=... setzt das Token ohne Eingabe (fuer Portale, in denen
     * Drittanbieter-Cookies blockiert sind). ?theme=dark|light setzt das Design.
     */
    leseEinbettung() {
      const p = new URLSearchParams(location.search);
      const einbetten = ["1", "true", "ja"].includes((p.get("embed") || "").toLowerCase());
      if (p.get("token")) {
        this.token = p.get("token");
      }
      const theme = (p.get("theme") || "").toLowerCase();
      if (einbetten) {
        this.einbetten = true;
        document.body.classList.add("embed");
        const melden = () => {
          try {
            parent.postMessage(
              { typ: "gwctl-hoehe", hoehe: document.documentElement.scrollHeight, theme: this.theme },
              "*"
            );
          } catch (e) { /* kein Elternfenster */ }
        };
        setInterval(melden, 800);
        window.addEventListener("resize", melden);
        setTimeout(melden, 200);
      }
      if (theme === "dark" || theme === "light") {
        this.setzeTheme(theme, false);
      }
    },

    // ------------------------------------------------------------ Design
    ladeTheme() {
      const gespeichert = localStorage.getItem("gwctl.theme");
      const dunkel = gespeichert
        ? gespeichert === "dark"
        : window.matchMedia("(prefers-color-scheme: dark)").matches;
      this.setzeTheme(dunkel ? "dark" : "light", false);
    },

    setzeTheme(wert, merken = true) {
      this.theme = wert;
      document.documentElement.setAttribute("data-bs-theme", wert);
      if (merken) localStorage.setItem("gwctl.theme", wert);
    },

    toggleTheme() {
      this.setzeTheme(this.theme === "dark" ? "light" : "dark");
      this.protokoll(`Design: ${this.theme === "dark" ? "dunkel" : "hell"}`);
    },

    fokus(id) {
      const el = document.getElementById(id);
      if (el) el.scrollIntoView({ behavior: "smooth", block: "center" });
    },

    // ------------------------------------------------------------ Transport
    async api(pfad, rumpf) {
      const kopf = { "Content-Type": "application/json" };
      if (this.token) kopf["X-Auth-Token"] = this.token;
      const antwort = await fetch(pfad, {
        method: "POST",
        headers: kopf,
        body: JSON.stringify(rumpf || {}),
      });
      const text = await antwort.text();
      let json;
      try { json = text ? JSON.parse(text) : {}; } catch { json = { ok: false, error: text }; }
      if (!antwort.ok || json.ok !== true) {
        const fehler = json.error || `HTTP ${antwort.status}`;
        this.protokoll(`${pfad}: ${fehler}`);
        throw new Error(fehler);
      }
      return json;
    },

    async health(leise) {
      try {
        const kopf = this.token ? { "X-Auth-Token": this.token } : {};
        const antwort = await fetch("/health", { headers: kopf });
        this.verbunden = antwort.ok;
        if (!leise && !antwort.ok) this.protokoll("Health: HTTP " + antwort.status);
      } catch (e) {
        this.verbunden = false;
        if (!leise) this.protokoll("Health: " + e.message);
      }
    },

    speichereToken() {
      localStorage.setItem("gwctl.token", this.token);
      this.protokoll("Token gespeichert");
      this.health();
    },

    protokoll(text) {
      const zeit = new Date().toLocaleTimeString();
      this.log.unshift(`[${zeit}] ${text}`);
      if (this.log.length > 300) this.log.pop();
    },

    // ------------------------------------------------------------ Suche
    async scan() {
      this.laeuft = true;
      try {
        const r = await this.api("/v1/scan", { timeout: this.scanTimeout });
        this.geraete = r.devices || [];
        this.protokoll(`Scan: ${this.geraete.length} Gerät(e)`);
        if (this.geraete.length === 0) this.protokoll("Hinweis: kein Broadcast im Netz? Anlage direkt ansprechen (rechts).");
      } catch (e) {
        this.protokoll("Scan fehlgeschlagen: " + e.message);
      } finally {
        this.laeuft = false;
      }
    },

    async probe() {
      this.laeuft = true;
      try {
        const r = await this.api("/v1/device/probe", this.form);
        this.info = r.device;
        this.protokoll(`Gerät ${r.device.ip}: ${r.device.name} (Typ ${r.device.type})`);
      } catch (e) {
        this.info = null;
        this.protokoll("Prüfen fehlgeschlagen: " + e.message);
      } finally {
        this.laeuft = false;
      }
    },

    uebernehmen(g) {
      this.ziel = {
        ip: g.ip, port: g.port || 4801, mac: g.mac || "",
        user: this.form.user || "Admin",
        password: this.form.password || this.ziel.password,
        noScan: true,
      };
      this.zielIndex = this.geraete.findIndex((x) => x.mac === g.mac);
      this.fokus("karte-konfig");
      this.protokoll(`Ziel gesetzt: ${this.ziel.ip}`);
    },

    // ------------------------------------------------------------ Konfiguration
    async lesen() {
      this.laeuft = true;
      this.gelesen = null;
      try {
        const r = await this.api("/v1/config/read", this.ziel);
        this.gelesen = r;
        this.rahmenBase64 = r.config;
        this.felder = r.fields || null;
        if (!r.fields) this.protokoll("Felder: " + (r.fieldsError || "keine Struktur"));
        this.protokoll(`Konfiguration gelesen: ${r.size} Byte von ${this.ziel.ip}`);
      } catch (e) {
        this.protokoll("Lesen fehlgeschlagen: " + e.message);
      } finally {
        this.laeuft = false;
      }
    },

    async schreiben() {
      this.laeuft = true;
      this.geschrieben = null;
      try {
        const rahmen = this.dateiAlsRahmen(this.rahmenBase64);
        const r = await this.api("/v1/config/write", {
          ip: this.ziel.ip, port: this.ziel.port, mac: this.ziel.mac || null,
          user: this.ziel.user, password: this.ziel.password, noScan: this.ziel.noScan,
          config: rahmen,
        });
        this.geschrieben = r.geschrieben;
        this.protokoll(`Konfiguration geschrieben: ${r.geschrieben} Byte an ${this.ziel.ip}`);
      } catch (e) {
        this.protokoll("Schreiben fehlgeschlagen: " + e.message);
      } finally {
        this.laeuft = false;
      }
    },

    /** Base64 einer .ktc-Datei (3 Byte Vorspann) oder eines Rahmens akzeptieren. */
    dateiAlsRahmen(base64) {
      const bytes = Uint8Array.from(atob(base64.trim()), (c) => c.charCodeAt(0));
      const istRahmen = String.fromCharCode(...bytes.slice(0, 4)) === "KTWM";
      if (istRahmen) return base64.trim();
      const vorspann = String.fromCharCode(...bytes.slice(3, 7)) === "KTWM";
      if (!vorspann) throw new Error("Datei enthält keinen KTWM-Rahmen");
      return btoa(String.fromCharCode(...bytes.slice(3)));
    },

    dateiWaehlen(ereignis) {
      const datei = ereignis.target.files && ereignis.target.files[0];
      if (!datei) return;
      const leser = new FileReader();
      leser.onload = () => {
        try {
          this.rahmenBase64 = this.dateiAlsRahmen(String(leser.result).split(",")[1]);
          this.protokoll(`Datei geladen: ${datei.name} (${datei.size} Byte)`);
        } catch (e) {
          this.protokoll("Datei: " + e.message);
        }
      };
      leser.readAsDataURL(datei);
    },

    // ------------------------------------------------------------ Masken
    wert(pfad) {
      const teile = pfad.split(".");
      let wert = this.felder;
      for (const t of teile) {
        if (wert == null) return undefined;
        wert = wert[t];
      }
      return wert;
    },

    jsonText(pfad) {
      const wert = this.wert(pfad);
      return Array.isArray(wert) ? JSON.stringify(wert) : "[]";
    },

    setzeJson(pfad, text) {
      try {
        this.setzeWert(pfad, JSON.parse(text || "[]"));
        this.protokoll(`Liste ${pfad} übernommen (${JSON.parse(text || "[]").length} Einträge)`);
      } catch (e) {
        this.protokoll(`JSON-Fehler in ${pfad}: ${e.message}`);
      }
    },

    setzeWert(pfad, wert) {
      const teile = pfad.split(".");
      if (!this.felder) return;
      let ziel = this.felder;
      for (let i = 0; i < teile.length - 1; i++) {
        const t = teile[i];
        if (ziel[t] == null) ziel[t] = /^\d+$/.test(teile[i + 1]) ? [] : {};
        ziel = ziel[t];
      }
      ziel[teile[teile.length - 1]] = wert;
    },

    async standardFelder() {
      try {
        const r = await this.api("/v1/config/default", {});
        this.felder = r.fields;
        this.protokoll("Standardwerte geladen (noch nicht geschrieben)");
      } catch (e) {
        this.protokoll("Standardwerte: " + e.message);
      }
    },

    async schreibeFelder() {
      if (!this.felder) return;
      this.laeuft = true;
      try {
        const r = await this.api("/v1/config/write", {
          ip: this.ziel.ip, port: this.ziel.port, mac: this.ziel.mac || null,
          user: this.ziel.user, password: this.ziel.password, noScan: this.ziel.noScan,
          fields: this.felder,
        });
        this.protokoll(`Masken geschrieben: ${r.geschrieben} Byte an ${this.ziel.ip}`);
      } catch (e) {
        this.protokoll("Masken schreiben fehlgeschlagen: " + e.message);
      } finally {
        this.laeuft = false;
      }
    },

    // ------------------------------------------------------------ Batch
    parseListe() {
      return this.batchListe
        .split("\n")
        .map((z) => z.trim())
        .filter((z) => z && !z.startsWith("#"))
        .map((z) => {
          const [ip, pw] = z.split(";");
          return { ip: ip.trim(), password: (pw || "").trim() };
        });
    },

    listeAusScan() {
      this.batchListe = this.geraete.map((g) => `${g.ip};`).join("\n");
      this.protokoll("Liste aus Scan übernommen – Passwörter ergänzen");
    },

    async allePruefen() {
      const ziele = this.parseListe();
      if (!ziele.length) return this.protokoll("Liste ist leer");
      this.batchLaufend = true;
      this.batchFertig = 0;
      this.batchGesamt = ziele.length;
      try {
        const r = await this.api("/v1/batch", {
          operations: ziele.map((z) => ({ op: "probe", device: { ip: z.ip, noScan: true, password: z.password } })),
        });
        this.ergebnisse = r.results;
        this.batchFertig = this.batchGesamt;
        this.protokoll(`Batch-Prüfung: ${r.results.filter((x) => x.ok).length}/${ziele.length} ok`);
      } catch (e) {
        this.protokoll("Batch fehlgeschlagen: " + e.message);
      } finally {
        this.batchLaufend = false;
      }
    },

    async alleLesen() {
      const ziele = this.parseListe();
      if (!ziele.length) return this.protokoll("Liste ist leer");
      this.batchLaufend = true;
      this.batchFertig = 0;
      this.batchGesamt = ziele.length;
      this.ergebnisse = [];
      try {
        const r = await this.api("/v1/batch", {
          operations: ziele.map((z) => ({ op: "read", device: { ip: z.ip, password: z.password, noScan: true } })),
        });
        this.ergebnisse = r.results.map((x, i) => ({ ...x, ip: x.ip || ziele[i].ip }));
        this.batchFertig = this.batchGesamt;
        const ok = this.ergebnisse.filter((x) => x.ok).length;
        this.protokoll(`Batch-Lesen: ${ok}/${ziele.length} erfolgreich`);
      } catch (e) {
        this.protokoll("Batch fehlgeschlagen: " + e.message);
      } finally {
        this.batchLaufend = false;
      }
    },

    // ------------------------------------------------------------ Datenbank
    async ladeAnlagen() {
      try {
        const r = await this.api("/v1/sites", {});
        this.anlagen = r.sites || [];
      } catch (e) {
        // Register fehlt oder Token falsch - kein Grund, die Oberflaeche zu stoeren
      }
    },

    async ladeStatistik() {
      this.datenLaeuft = true;
      try {
        const r = await this.api("/v1/stats", { site: this.statSite || null, hours: this.statHours });
        this.dbInfo = { db: r.db, zeilen: r.zeilen, von: r.von, bis: r.bis };
        this.statistik = r.stats || [];
        this.statZeit = new Date().toLocaleTimeString();
        this.protokoll(`Statistik: ${r.count} Registerwerte, ${r.zeilen} Zeilen in ${r.db}`);
      } catch (e) {
        this.protokoll("Statistik fehlgeschlagen: " + e.message);
      } finally {
        this.datenLaeuft = false;
      }
      await this.ladeTageswerte();
    },

    async ladeTageswerte() {
      try {
        const r = await this.api("/v1/stats/daily", { site: this.statSite || null, days: this.statTage });
        this.tageswerte = r.stats || [];
      } catch (e) {
        this.protokoll("Tageswerte fehlgeschlagen: " + e.message);
      }
    },

    async sammellauf() {
      this.datenLaeuft = true;
      try {
        const r = await this.api("/v1/modbus/collect", { parallel: 4 });
        this.protokoll(`Sammellauf: ${r.anlagen} Anlagen, ${r.werte} Werte, ${r.fehler} Fehler`);
        this.dbInfo = { db: r.db, zeilen: null, von: null, bis: null };
      } catch (e) {
        this.protokoll("Sammellauf fehlgeschlagen: " + e.message);
      } finally {
        this.datenLaeuft = false;
      }
      await this.ladeStatistik();
    },

    async verdichten(tage) {
      this.datenLaeuft = true;
      try {
        const r = await this.api("/v1/maintenance", { aggregateDays: tage, retentionDays: 0 });
        this.protokoll(`Verdichtet: ${r.aggregates} Tageszeilen (${tage} Tage), ${r.zeilen} Messwerte gesamt`);
      } catch (e) {
        this.protokoll("Verdichten fehlgeschlagen: " + e.message);
      } finally {
        this.datenLaeuft = false;
      }
      await this.ladeStatistik();
    },

    async aufraeumen(tage) {
      this.datenLaeuft = true;
      try {
        const r = await this.api("/v1/maintenance", { aggregateDays: 0, retentionDays: tage });
        this.protokoll(`Aufgeraeumt: ${r.deleted} Werte aelter als ${tage} Tage entfernt`);
      } catch (e) {
        this.protokoll("Aufraeumen fehlgeschlagen: " + e.message);
      } finally {
        this.datenLaeuft = false;
      }
      await this.ladeStatistik();
    },

    kurz(ts) {
      if (!ts) return "–";
      return String(ts).replace("T", " ").replace("Z", "").slice(0, 19);
    },

    // ------------------------------------------------------------ Hilfen
    download(base64, name) {
      const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
      const blob = new Blob([bytes], { type: "application/octet-stream" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = name;
      a.click();
      URL.revokeObjectURL(url);
      this.protokoll(`Download: ${name} (${bytes.length} Byte)`);
    },

    alleHerunterladen() {
      this.ergebnisse
        .filter((e) => e.ok && e.ktc)
        .forEach((e, i) => setTimeout(() => this.download(e.ktc, e.ip.replaceAll(".", "_") + ".ktc"), i * 250));
    },

    kopiere(base64) {
      navigator.clipboard.writeText(base64).then(
        () => this.protokoll("Rahmen in die Zwischenablage kopiert"),
        () => this.protokoll("Kopieren nicht möglich")
      );
    },

    dateiname(ext) {
      const stempel = new Date().toISOString().slice(0, 19).replace(/[:T-]/g, "");
      return `config_${(this.ziel.ip || "geraet").replaceAll(".", "_")}_${stempel}.${ext}`;
    },
  },
}).mount("#app");
