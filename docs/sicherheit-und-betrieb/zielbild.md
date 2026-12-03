# Zielbild Sicherheit, Datenschutz und Betrieb

> **Für Technik, Datenschutz und IT-Betrieb.** Dieses Fachkonzept beschreibt, wie ein System auf Basis von webkern sicher
> betrieben werden **soll** und womit es kompatibel ist. Es ist aus Sicht eines beliebigen Betreibers geschrieben, nicht für eine
> bestimmte Installation. Es gilt für alle Systeme, die webkern nutzen, wortgleich. Was je System anders ist (öffentliche Teile,
> Identitätsdienst, Mandanten, besonders schutzbedürftige Daten), steht im **Systemprofil** des jeweiligen Systems
> ([Vorlage](systemprofil-vorlage.md)). Wie weit ein System das Zielbild schon erfüllt, steht in dessen **Ist-Stand**.
> Prüfbare Einzelanforderungen mit festen Nummern: [anforderungen.md](anforderungen.md).
>
> Das Zielbild enthält nur, was mit vertretbarem Aufwand umsetzbar ist und aktueller Praxis entspricht
> (OWASP ASVS, BSI IT-Grundschutz, Mozilla-TLS-Empfehlungen).

## Grundsätze

1. **Sicher ab Werk, Lockerung nur mit Ansage.** Datenschutz durch Technik und Voreinstellung (Art. 25 DSGVO). Jede Lockerung ist
   ein benannter Konfigurationsschalter, in der Dokumentation gelistet, beim Start im Log gemeldet und im Sicherheitsbericht
   sichtbar. Das Ausrollskript warnt bei Lockerungen oder bricht bei unzulässigen ab.
2. **Schutz in der Anwendung, nicht nur davor.** Sicherheitsköpfe, Ratenbegrenzung, Rechteprüfung, Verschlüsselung und
   Protokoll leistet die Anwendung selbst. Reverse Proxy, Firewall und VPN sind zusätzliche Schichten, keine Voraussetzung
   (Verteidigung in der Tiefe).
3. **Je Instanz anpassbar.** Alles, was ein Betreiber unterschiedlich braucht (Anmeldeverfahren, Netzbeschränkung, Log-Ziele),
   ist Konfiguration. Nichts davon erfordert eine eigene Programmversion.
4. **Nichts Geheimes im Code, im Paket oder im Abbild.** Schlüssel, Passwörter und Zertifikate entstehen auf dem Server oder
   kommen aus dessen Geheimnisverwaltung.
5. **Standardschnittstellen statt Sonderwege.** SAML 2.0, OIDC, Syslog, OpenTelemetry, Prometheus, HTTP-Gesundheitsprüfung:
   Das System fügt sich in vorhandene Werkzeuge ein.
6. **Bewährte Bausteine statt Eigenbau.** ASP.NET Core mit Langzeitpflege, ASP.NET Core Identity, etablierte Bibliotheken für
   SAML und OIDC, keine selbst erfundene Kryptografie. .NET ist speichersicher (die von BSI, CISA und NSA empfohlene Sprachklasse).
7. **Offen und prüfbar.** Quelloffen, offene Standards, der Code ist für Prüfende einsehbar.
8. **Jede Änderung hat einen Rückweg**: beim Ausrollen, bei Konfigurationsänderungen und bei der Datenbank.

## 1. Einbettung in die Infrastruktur

**Betriebsarten** (frei wählbar, gleiche Funktionen):

| Art | Inhalt | Auf dem Server nötig |
|---|---|---|
| Docker | App-Container mit ASP.NET-Runtime im Abbild | Docker mit Compose |
| Nativ, self-contained | Programm mit eigener .NET-Runtime | Linux mit systemd |
| Nativ, framework-abhängig | nur das Programm | Linux mit systemd und ASP.NET-Core-Runtime |

**Datenbank:** PostgreSQL 17, in allen Betriebsarten in einem eigenen Container mit zufälligem Passwort je Instanz. Sie ist
nur lokal bzw. im Container-Netz erreichbar und hat nie einen veröffentlichten Port.

Für Ubuntu und Debian gibt es ein **Ausrollskript**. Es prüft vor jeder Änderung Programme, Ports, Platz, Konfiguration und den
Datenbankstand der neuen Version. Bestehende Konfiguration ergänzt es nur. Es beobachtet den Start mit Countdown und rollt bei
Fehlern sofort zurück. Andere Linux-Systeme folgen der Anleitung, Docker läuft überall.

**Reverse Proxy frei wählbar.** Die Anwendung setzt voraus: TLS endet am Proxy, WebSockets werden durchgereicht (Blazor),
`X-Forwarded-*` wird gesetzt, und der Pfad ist frei wählbar. Den Weiterleitungsköpfen glaubt die Anwendung nur aus
konfigurierten Netzen. Damit passen nginx, Apache, Caddy, Traefik, HAProxy und Kubernetes-Ingress. Für nginx werden fertige
Vorlagen und das Einrichtungsskript mitgeliefert, für die anderen eine Einbindungsempfehlung.

**Netz.**

- Die Anwendung lauscht nur auf `127.0.0.1` bzw. im Container-Netz.
- Empfohlene Host-Firewall (ufw, firewalld oder Netzwerk-Firewall): eingehend nur 443 (und 80 für die Umleitung). SSH nur mit
  Schlüssel und nur aus dem Verwaltungsnetz bzw. VPN.
- **Verwaltungsoberfläche auf Netze beschränkbar** (Verwaltungsnetz, Hochschul- oder Schulnetz, VPN): im Proxy (`allow`/`deny`)
  oder in der Anwendung selbst (`Sicherheit:VerwaltungNetze`), je Instanz schaltbar, Standard aus. Öffentlich bleiben nur die
  dafür gedachten Teile. Welche das sind, legt das Systemprofil fest.
- **Keine Verbindung zum Hersteller:** keine Telemetrie, keine Übermittlung an den Hersteller, keine Cloud-Pflicht, kein Drittland.
  Ausgehende Verbindungen gibt es nur zu Diensten, die der Betreiber selbst einträgt (Identitätsdienst, Mail, Monitoring,
  gegebenenfalls einzeln freigeschaltete Fremddienste, die im Systemprofil genannt sind).

## 2. Webschutz

| Maßnahme | Zielbild |
|---|---|
| TLS | 1.2 und 1.3 nach Mozilla „intermediate“, HTTP nur zur Umleitung, HSTS |
| Sicherheitsköpfe | Von der Anwendung gesetzt: strenge CSP ohne Inline-Skript, `frame-ancestors`, `nosniff`, Referrer- und Permissions-Policy |
| Ratenbegrenzung | In der Anwendung (Anmeldung, öffentliche Seiten, Schnittstellen) plus Anmeldebremse je IP und Kennung; im Proxy zusätzlich `limit_req` empfohlen |
| Eingaben | EF Core (keine SQL-Zeichenketten), Antiforgery, Blazor-Kodierung gegen Skript-Einschleusung, Upload-Prüfung nach Größe, Endung und Signatur, CSV/XML ohne Formeln bzw. DTD |
| Proxy-Härtung (Empfehlung) | `server_tokens off`, Größenlimits, Zeitlimits |
| Prüfmaßstab | OWASP ASVS Stufe 2; Penetrationstest vor dem Echtbetrieb |

## 3. Anmeldung und Rechte

Grundlage ist **ASP.NET Core Identity**: Konten, Passwort-Hashes, Sperre nach Fehlversuchen, zweiter Faktor, Passkeys und
Sitzungsende bei Passwort- oder Rollenwechsel. Die Verfahren werden **je Instanz in der Konfiguration freigeschaltet**
(`Anmeldung:Verfahren`) und erscheinen auf der Anmeldeseite als getrennte Kacheln nebeneinander. Ist ein genanntes Verfahren
unvollständig konfiguriert, startet die Anwendung nicht.

| Verfahren | Wofür | Umsetzung |
|---|---|---|
| Hochschul-, Firmen- oder Behördenkonto (SAML 2.0) | Shibboleth (DFN-AAI, eduGAIN), Landesdienste, Entra ID/ADFS, Okta, BundID … | Sustainsys.Saml2 (MIT); Metadaten und Zertifikat erzeugt die Anwendung |
| Firmen- oder Behördenkonto (OIDC) | Entra ID, Keycloak, Google Workspace … | ASP.NET Core OpenID Connect, Code-Flow mit PKCE |
| Konto mit Passwort und zweitem Faktor | Betreiber ohne eigenen Identitätsdienst, Notfallkonto | Identity; TOTP (Authenticator-App) |
| Passkey (WebAuthn) | phishing-sichere Anmeldung ohne Passwort | Identity; Nutzerprüfung im Gerät Pflicht, zählt als zweiter Faktor |
| Link per Mail | Externe ohne Konto | einmalig, kurz gültig, nur als Hash gespeichert |
| Testanmeldung | nur Entwicklung | das Ausrollen bricht ab, wenn sie eingeschaltet ist |

- **Zweiter Faktor Pflicht für privilegierte Rollen**: alle Rollen mit Verwaltungs-, Freigabe-, Finanz-, System- oder Prüfrechten.
  Die Einrichtung wird bei der ersten Anmeldung erzwungen. Welche Rollen das im System sind, nennt das Systemprofil.
- **Ein Identitätsdienst genügt, kein Vermittlerserver nötig.** Bei SSO entscheidet der Identitätsdienst über Passwort, Passkey
  oder App. Für privilegierte Rollen verlangt die Anwendung den Nachweis eines zweiten Faktors (REFEDS-MFA bzw. `amr`/`acr`).
  Fehlt er, fragt sie den eigenen TOTP-Faktor ab.
- Externe Konten werden über eine dauerhafte Kennung verknüpft (subject-id bzw. pairwise-id, sonst eppn bzw. `sub`). Welche
  Personengruppen sich anmelden dürfen, regelt die Instanz (z. B. nur Beschäftigte).
- **Gegen Angriffe:** Sperre nach Fehlversuchen, wachsende Wartezeit je IP und Kennung, Passwörter mindestens 12 Zeichen,
  Einladungs- und Rücksetzlinks nur als Hash gespeichert.
- **Rechte im Dienst**, nicht nur in der Oberfläche. Rollen nach dem Prinzip der geringsten Rechte. Personen sehen nur, was zu
  ihrer Aufgabe gehört.
- **Vier-Augen-Prinzip** für folgenreiche Schritte (Löschläufe, Massenexporte und weitere, die das Systemprofil nennt).
- **Notfallkonto** mit eigenem Passwort und zweitem Faktor für den Ausfall des Identitätsdienstes.
- **Ersteinrichtung:** Das erste Konto wird mit einem einmaligen Einrichtungscode vom Server angelegt, nicht von beliebigen
  Besuchern.

## 4. Daten

- **Klassifizierung** jeder Datenart: normal, sensibel, besonders schutzbedürftig. Die Liste der besonders schutzbedürftigen
  Datenarten steht im Systemprofil.
- **Mandantentrennung**: entweder eine Instanz bzw. Datenbank je Mandant oder mehrere Mandanten in einer Datenbank, streng
  getrennt durch Row-Level Security in PostgreSQL. Das System legt im Systemprofil fest, welches Verfahren es nutzt.
- **Feldverschlüsselung** für die Stufe „besonders“: AES-256-GCM in der Anwendung, erst nach der Rechteprüfung. Datenbank und
  Sicherungen sehen nur Geheimtext. Jeder Wert trägt die **Schlüsselversion**, damit sind Schlüsselwechsel im laufenden Betrieb
  möglich. Je Mandant gibt es einen abgeleiteten Schlüssel (HKDF).
- **Schlüssel geheim halten:** als verschlüsseltes **systemd-Credential** (an das TPM gebunden, wo vorhanden) bzw. als **Docker
  Secret**, nicht als Umgebungsvariable, nie in Datenbank, Repository oder Abbild. Zweitablage im Passwortsafe des Betreibers.
- **Sicherungen** täglich und vor jedem Update, **mit `age` verschlüsselt** (öffentlicher Schlüssel auf dem Server, privater
  offline beim Betreiber; der Server kann seine eigenen Sicherungen also nicht lesen). Kopie außer Haus mit Prüfsumme und
  **automatische Rücksicherungsprobe** in eine Wegwerf-Datenbank.
- **Laufwerksverschlüsselung** (LUKS bzw. Hypervisor) als Anforderung an den Server.
- **Datenbank:** PostgreSQL 17 mit eigenem Dienstkonto je Instanz, Sicherung per `pg_dump` im laufenden Betrieb.
- **Betroffenenrechte eingebaut:** Auskunft nach Art. 15 DSGVO auf Knopfdruck, Berichtigung und Einschränkung über die
  Oberfläche, Löschfristen je Datenart als konfigurierbare Regeln nach dem einschlägigen Landes- und Fachrecht, Löschläufe im
  Vier-Augen-Prinzip.
- **Pseudonyme statt Klarnamen in Logs**, Tokens in Pfaden maskiert.

## 5. Betrieb

| Bereich | Zielbild | Anbindung |
|---|---|---|
| Ausrollen | Prüfphase ohne Änderung, Sicherung, Konfiguration nur ergänzen, Countdown mit Abbruch bei Fehlern, Rückweg jederzeit samt Datenbank | eigenes Skript; idempotent, auch aus Ansible o. Ä. aufrufbar |
| Datenbankschema | EF-Core-Migrationen; die neue Version meldet vor dem Ausrollen, was ein Start täte (neu, aktuell, migrierbar, fremd) | – |
| Dienst | systemd mit Härtung (`NoNewPrivileges`, `ProtectSystem=strict`, `PrivateTmp`, `UMask=0027`) bzw. Container ohne Root | – |
| Pakete | SHA-256-Prüfsumme je Paket, Stückliste (SBOM, CycloneDX) je Version; das Ausrollen prüft die Prüfsumme | Abhängigkeitsprüfung, z. B. Dependency-Track |
| Updates | Sicherheitsupdates des Systems automatisch (`unattended-upgrades`, `needrestart`), .NET-Runtime bzw. Abbild monatlich, Abhängigkeitsprüfung in der CI | Dependabot oder Renovate |
| Logs | strukturiert ins Journal bzw. als JSON, keine Personendaten im Klartext | Syslog über TLS (rsyslog) an Graylog, Loki, Elastic oder ein SIEM; OTLP |
| Metriken und Traces | OpenTelemetry | OTLP an jeden Collector; Prometheus-Endpunkt `/metrics` nur für das Monitoring-Netz (Standard aus) |
| Gesundheit | `/gesund/live` (läuft), `/gesund/bereit` (Datenbank, Platz, Zertifikat), `/gesund/version` | Checkmk, Zabbix, Icinga, Uptime Kuma, Kubernetes-Probes |
| Zertifikate | Ablauf wird überwacht | Meldung über Log und Gesundheitsprüfung |

## 6. Unterstützung von Sicherheitsprüfungen (Audit)

- **Sicherheitsprotokoll** getrennt vom Betriebslog: Anmeldungen und Fehlversuche, Rechte- und Rollenänderungen, Exporte, Zugriffe
  auf besonders schutzbedürftige Daten, Konfigurationsänderungen. Nur Anfügen, hash-verkettet (Manipulation fällt auf),
  weiterleitbar an ein SIEM.
- **Prüferunterlagen** je System, aktuell gehalten: dieses Zielbild, das Systemprofil, Datenflussbild, Rollen-Rechte-Matrix
  (aus dem Code erzeugt), technische und organisatorische Maßnahmen nach Art. 32 DSGVO, Vorlagen für Verarbeitungsverzeichnis
  und Datenschutz-Folgenabschätzung, Logging-, Patch- und Sicherungskonzept, ASVS-Checkliste mit Umsetzungsstand und Zuordnung zu
  den BSI-Bausteinen APP.3.1 (Webanwendungen), APP.3.2 (Webserver), SYS.1.3 (Linux-Server), CON.3 (Datensicherung) und
  OPS.1.1.5 (Protokollierung).
- **Zugänge für Prüfende:**
  - Rolle **„Revision“** in der Anwendung: nur lesend. Sie sieht Konfiguration, Rollen und Rechte und das Sicherheitsprotokoll,
    aber keine Inhalte.
  - **Sicherheitsbericht** als Export: aktive Verfahren, Schalter und Lockerungen, Versionen, letzte Sicherung und
    Rücksicherungsprobe, Zertifikate.
  - Befristetes **Serverkonto `pruefer`** mit ausschließlich lesenden Befehlen (wirksame Proxy- und Dienstkonfiguration, Firewall,
    Logs), vom Betreiber freigeschaltet und wieder entzogen.
  - **Testinstanz mit Demodaten** für Penetrationstests.
  - **`security.txt`** mit Meldeweg für Sicherheitslücken.

## 7. Aufgabenteilung

| Wer | Beitrag |
|---|---|
| Das System (Hersteller) | Schutzfunktionen, Ausrollskript, Vorlagen und Prüferunterlagen, Updates |
| Der Betreiber | Server, Identitätsdienst, Schlüsselablage, Sicherungsziel, Monitoring, Laufwerksverschlüsselung |
| Gemeinsam vor dem Echtbetrieb | Datenschutz-Folgenabschätzung, AV-Vertrag (falls der Betrieb durch Dritte erfolgt), Penetrationstest |

## Bewusst nicht im Zielbild

Web Application Firewall (z. B. ModSecurity), Hardware-Sicherheitsmodul und ein eigener Vermittler-Identitätsdienst (z. B. Keycloak)
sind für Systeme dieser Größe unverhältnismäßig. Ein Betreiber kann sie ergänzen. Optional empfohlen: fail2ban oder CrowdSec am Server.
