# Anforderungen Sicherheit, Datenschutz und Betrieb

Prüfbare Einzelanforderungen zum [Zielbild](zielbild.md). Sie gelten für jedes System, das webkern nutzt. Jedes System führt
in seinem Ist-Stand je Nummer den Umsetzungsstand.

**Nummern:** `WK-snn`, s = Abschnitt des Zielbilds (1 Infrastruktur, 2 Webschutz, 3 Anmeldung und Rechte, 4 Daten, 5 Betrieb,
6 Audit). Nummern werden nie neu vergeben. Entfällt eine Anforderung, bleibt sie mit dem Vermerk „entfallen“ stehen.
Systemeigene Anforderungen (z. B. aus dem Systemprofil) stehen in der Spezifikation des Systems und verweisen auf die WK-Nummer.

## 1. Einbettung in die Infrastruktur

| Nr. | Anforderung |
|---|---|
| WK-101 | Das System läuft wahlweise als Docker-Container, nativ self-contained oder nativ framework-abhängig unter systemd, mit gleichen Funktionen. |
| WK-102 | Die Datenbank ist PostgreSQL 17 in einem eigenen Container mit zufälligem Passwort je Instanz, ohne veröffentlichten Port. |
| WK-103 | Die Anwendung lauscht nur auf `127.0.0.1` bzw. im Container-Netz. |
| WK-104 | Den Köpfen `X-Forwarded-*` glaubt die Anwendung nur aus konfigurierten Proxy-Netzen; der Pfad (Path-Base) ist frei wählbar. |
| WK-105 | Für nginx werden Vorlagen und ein Einrichtungsskript mitgeliefert, für andere Reverse Proxys eine Einbindungsempfehlung. |
| WK-106 | Die Verwaltungsoberfläche lässt sich in der Anwendung auf Netze beschränken (`Sicherheit:VerwaltungNetze`, Standard aus); die öffentlichen Teile laut Systemprofil bleiben erreichbar. |
| WK-107 | Das System sendet keine Telemetrie und übermittelt nichts an den Hersteller; ausgehende Verbindungen nur zu vom Betreiber eingetragenen Zielen. |

## 2. Webschutz

| Nr. | Anforderung |
|---|---|
| WK-201 | Die Anwendung setzt HSTS außerhalb der Entwicklung. |
| WK-202 | Die Anwendung setzt eine strenge CSP ohne Inline-Skript sowie `frame-ancestors 'none'`, `X-Content-Type-Options: nosniff`, Referrer- und Permissions-Policy. |
| WK-203 | Ratenbegrenzung je IP in der Anwendung für Anmeldung, Einladungs- und Rücksetzlinks, SSO-Endpunkte, öffentliche Seiten und Schnittstellen. |
| WK-204 | Anmeldebremse: wachsende Wartezeit je IP und je Kennung nach Fehlversuchen. |
| WK-205 | Datenzugriff nur über EF Core mit Parametern; Formulare mit Antiforgery. |
| WK-206 | Uploads werden nach Größe, Endung und Dateisignatur geprüft; CSV-Exporte ohne Formeln, XML ohne DTD. |
| WK-207 | Die nginx-Vorlage setzt TLS 1.2/1.3 nach Mozilla „intermediate“, Umleitung von HTTP, `server_tokens off`, Größen- und Zeitlimits und empfiehlt `limit_req`. |

## 3. Anmeldung und Rechte

| Nr. | Anforderung |
|---|---|
| WK-301 | Konten, Passwort-Hashes, Sperre, zweiter Faktor und Passkeys über ASP.NET Core Identity. |
| WK-302 | Anmeldeverfahren je Instanz schaltbar (`Anmeldung:Verfahren`: Saml, Oidc, Passwort, Passkey), als getrennte Kacheln; unvollständige Konfiguration eines genannten Verfahrens verhindert den Start. |
| WK-303 | SAML 2.0 über Sustainsys.Saml2; SP-Metadaten und Zertifikat erzeugt die Anwendung; Filter nach Zugehörigkeit; Verknüpfung über subject-id, pairwise-id, sonst eppn. |
| WK-304 | OIDC als Code-Flow mit PKCE; Client-Geheimnis nur aus der Geheimnisverwaltung. |
| WK-305 | Passwörter mindestens 12 Zeichen; Einladungs- und Rücksetzlinks nur als Hash gespeichert, einmalig und befristet. |
| WK-306 | Sperre nach 5 Fehlversuchen (Passwort oder Code) für 15 Minuten. |
| WK-307 | TOTP als zweiter Faktor; Geheimnis verschlüsselt (Data Protection), Wiederherstellungscodes nur als Hash. |
| WK-308 | Zweiter Faktor Pflicht für privilegierte Rollen laut Systemprofil; Einrichtung bei der ersten Anmeldung erzwungen. |
| WK-309 | Passkeys (WebAuthn) mit Nutzerprüfung im Gerät; ohne Inline-JavaScript. |
| WK-310 | Bei SSO wird für privilegierte Rollen ein MFA-Nachweis verlangt (REFEDS-MFA bzw. `amr`/`acr`); fehlt er, fragt die Anwendung den eigenen TOTP-Faktor ab. |
| WK-311 | Sitzungen enden bei Passwort- oder Rollenwechsel (Sicherheitsstempel, auch für offene Seiten). |
| WK-312 | Die Testanmeldung wirkt nur in der Entwicklung; das Ausrollen bricht ab, wenn Testanmeldung oder Demodaten eingeschaltet sind. |
| WK-313 | Rechte werden im Anwendungsdienst geprüft, nicht nur in der Oberfläche (geringste Rechte). |
| WK-314 | Vier-Augen-Prinzip für Löschläufe, Massenexporte und die im Systemprofil genannten Schritte. |
| WK-315 | Notfallkonto mit eigenem Passwort und zweitem Faktor für den Ausfall des Identitätsdienstes. |
| WK-316 | Das erste Konto wird nur mit einem einmaligen Einrichtungscode vom Server angelegt. |
| WK-317 | Externe ohne Konto erhalten einmalige, kurz gültige Links, nur als Hash gespeichert. |

## 4. Daten

| Nr. | Anforderung |
|---|---|
| WK-401 | Jede Datenart ist klassifiziert (normal, sensibel, besonders); die Liste der besonders schutzbedürftigen Datenarten steht im Systemprofil. |
| WK-402 | Mandanten sind getrennt: Instanz bzw. Datenbank je Mandant oder Row-Level Security in PostgreSQL (Verfahren laut Systemprofil). |
| WK-403 | Besonders schutzbedürftige Felder werden mit AES-256-GCM nach der Rechteprüfung ver- und entschlüsselt; jeder Wert trägt die Schlüsselversion. |
| WK-404 | Schlüsselwechsel im laufenden Betrieb; je Mandant ein per HKDF abgeleiteter Schlüssel. |
| WK-405 | Schlüssel als systemd-Credential (TPM-gebunden, wo vorhanden) bzw. Docker Secret; nie in Datenbank, Repository, Abbild oder Umgebungsvariable. |
| WK-406 | Sicherung täglich und vor jedem Update per `pg_dump`, mit `age` verschlüsselt, Kopie außer Haus mit Prüfsumme. |
| WK-407 | Jede Sicherung wird automatisch in eine Wegwerf-Datenbank zurückgespielt (Rücksicherungsprobe); das Ergebnis steht in einer Statusdatei. |
| WK-408 | Auskunft nach Art. 15 DSGVO als Export auf Knopfdruck; Berichtigung und Einschränkung über die Oberfläche. |
| WK-409 | Löschfristen je Datenart als konfigurierbare Regeln; Löschläufe mit Vier-Augen-Prinzip und Protokoll. |
| WK-410 | Logs enthalten Pseudonyme statt Klarnamen; Tokens in Pfaden werden maskiert. |

## 5. Betrieb

| Nr. | Anforderung |
|---|---|
| WK-501 | Ausrollskript mit Prüfphase ohne Änderung, Sicherung, nur ergänzenden Konfigurationsänderungen, Startbeobachtung mit Countdown, sofortigem Rückweg bei Fehlern und Rückweg von Hand samt Datenbank. |
| WK-502 | EF-Core-Migrationen; die neue Version meldet vor dem Ausrollen den Datenbankstand (neu, aktuell, migrierbar, fremd). |
| WK-503 | systemd-Dienst mit Härtung (`NoNewPrivileges`, `ProtectSystem=strict`, `PrivateTmp`, `UMask=0027`); Container ohne Root. |
| WK-504 | SHA-256-Prüfsumme und SBOM (CycloneDX) je Paket; das Ausrollen prüft die Prüfsumme. |
| WK-505 | Abhängigkeitsprüfung auf bekannte Schwachstellen in der CI; .NET-Runtime bzw. Abbild monatlich aktualisiert. |
| WK-506 | Strukturierte Logs ins Journal, wahlweise als JSON (`Betrieb:Logformat`); Weiterleitung per Syslog beschrieben. |
| WK-507 | OpenTelemetry mit OTLP-Export (`Betrieb:Otlp:Endpunkt`, Standard aus). |
| WK-508 | Prometheus-Endpunkt `/metrics` nur aus `Betrieb:Metriken:Netze` (Standard aus). |
| WK-509 | Gesundheitsendpunkte `/gesund/live`, `/gesund/bereit` (Datenbank, Platz, Zertifikatsablauf) und `/gesund/version`. |
| WK-510 | Jede Lockerung ist ein benannter Schalter, wird beim Start im Log gemeldet und im Sicherheitsbericht ausgewiesen; das Ausrollen warnt bzw. bricht ab. |

## 6. Audit

| Nr. | Anforderung |
|---|---|
| WK-601 | Sicherheitsprotokoll getrennt vom Betriebslog, nur anfügend, hash-verkettet, mit Kettenprüfung; erfasst Anmeldungen, Fehlversuche, Rechte- und Rollenänderungen, Exporte, Zugriffe auf besonders schutzbedürftige Daten und Konfigurationsänderungen. |
| WK-602 | Das Sicherheitsprotokoll lässt sich an ein SIEM weiterleiten. |
| WK-603 | Rolle „Revision“: nur lesend; Protokoll, Rollen-Rechte-Matrix, Schalter, Sicherheitsbericht, keine Inhalte. |
| WK-604 | Sicherheitsbericht als Export (aktive Verfahren, Schalter und Lockerungen, Versionen, letzte Sicherung und Rücksicherungsprobe, Zertifikate). |
| WK-605 | Rollen-Rechte-Matrix wird aus dem Code erzeugt. |
| WK-606 | Befristetes Serverkonto `pruefer` mit ausschließlich lesenden Befehlen, per Werkzeug angelegt und entzogen. |
| WK-607 | `security.txt` aus der Konfiguration (`Betrieb:SecurityTxt:Kontakt`). |
| WK-608 | Prüferunterlagen: TOM nach Art. 32, Vorlagen Verarbeitungsverzeichnis und DSFA, Datenflussbild, ASVS-Checkliste mit Zuordnung zu den BSI-Bausteinen. |
