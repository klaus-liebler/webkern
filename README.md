# webkern

Gemeinsame Bausteine für die Blazor-Systeme von Klaus Liebler (ProfOMat, FraktionPerfekt, SchulPerfekt). .NET 11, Blazor Server,
ohne eigene NuGet-Pakete: Jedes System bindet webkern als **Git-Submodul unter `extern/webkern`** ein und nutzt die Projekte per
`ProjectReference`. Lizenz: MIT (siehe `LICENSE`).

Erster Baustein: **Befehlssuche mit Tastaturbefehlen** (`src/Webkern.Oberflaeche`, Razor Class Library).

**Sicherheit, Datenschutz und Betrieb** sind für alle Systeme hier gebündelt:
[Präsentation (PDF)](docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf) ·
[Zielbild](docs/sicherheit-und-betrieb/zielbild.md) · [Anforderungen](docs/sicherheit-und-betrieb/anforderungen.md) ·
[Vorlage für die Systeme](docs/sicherheit-und-betrieb/systemprofil-vorlage.md). Erscheinungsbild: [docs/design.md](docs/design.md).
Dazu gehören der Code dafür – **Anmeldung und Webschutz** (`src/Webkern.Sicherheit`) – und das **Deploy-Kit**
([`deploy/server/README.md`](deploy/server/README.md)), das alle Systeme aus diesem Submodul aufrufen.

**Mehrsprachige Oberfläche** (Deutsch, Englisch, Spanisch, Arabisch, Ukrainisch; Entwurf): [Konzept](docs/mehrsprachigkeit/konzept.md).

## Aufbau

```
build/Webkern.Basis.props        gemeinsame MSBuild-Basis (net11.0, Nullable, Warnungen als Fehler …)
Directory.Build.props            bindet build/Webkern.Basis.props ein (gilt auch im Submodul, nicht die des Systems)
Directory.Packages.props         Paketversionen (Anmeldung: Identity, Sustainsys.Saml2, OIDC, QRCoder; Tests: xunit.v3, Shouldly)
src/Webkern.Oberflaeche          Befehlsregister, Befehlssuche, Sprachwahl, Komponenten, wwwroot/webkern.js und webkern.css
src/Webkern.Sicherheit           Baustein „Anmeldung“ (Identity, SAML, OIDC, TOTP, Passkeys, Seiten) und Webschutz (CSP, Rate-Limits)
src/Webkern.Sicherheit.Daten     Anmeldekonto und Tabellen der Anmeldung (für die Datenbankschicht der Systeme)
src/Webkern.Sprache              Mehrsprachigkeit ohne ASP.NET: Texte, PO-Dateien, Pluralregeln, Kultur, Prüfwerkzeug
tests/Webkern.Oberflaeche.Tests  xUnit v3 + Shouldly
tests/Webkern.Sicherheit.Tests   Regeln der Anmeldung, CSP
deploy/server, deploy/test       Deploy-Kit (Ausrollen auf Linux mit Prüfung, Sicherung, Rückweg) und seine Simulation
docs/sicherheit-und-betrieb      Zielbild, Anforderungen WK-snn, Vorlage für die Systeme
docs/praesentation               Präsentationen (inhalt.json → .pptx/.pdf)
werkzeuge/Webkern.Texte          Übersetzungen pflegen: extrahieren, pruefen, stand, offen, einspielen, literale
werkzeuge                        logo.py, praesentation.py, pdf.ps1 (Python: python-pptx, Pillow, lxml, resvg-py)
```

Befehle: `dotnet build` und `dotnet test` im Wurzelordner.

## Befehlssuche

Ein **Befehl** hat Titel, Ziel-URL (Ansicht, Formular) oder Aktion im Browser, Stichwörter/Synonyme, Bereich, benötigtes Recht und
eine feste Nummer für Alt+Nummer (oder ein weiteres Tastenkürzel). Jedes System registriert seine Ansichten beim Start:

```csharp
builder.Services.AddBefehle(b => b
    .Suchfeld("#alles-suche", "Strg+K", "/")                // Alles-Suche des Systems und ihre Kürzel
    .Hinweis("F8", "Schnellauswahl am Tresen")               // weiteres Kürzel, nur für die Übersicht
    .Bereich("Übersicht", g => g
        .Ansicht("Kalender", "kalender", "termine termin", nummer: 2)
        .Formular("Termin anlegen", "kalender?neu=1", "neu eintragen", pruefung: k => DarfTermineAnlegen(k)))
    .Ansicht("Konten", "konten", rolle: "Verwaltung", nummer: 91)
    .Ansicht("Kasse", "finanzen", richtlinie: "Kasse", nummer: 61)
    .Aktion("Tastenkürzel anzeigen", "webkern:kuerzel", "hilfe tastatur")
    .Ausnehmen("/anmelden", "Anmeldung ist kein Befehl"));
```

- **Rechte:** Ein Befehl erscheint nur, wenn alle angegebenen Rechte erfüllt sind: `rolle` (`IsInRole`), `richtlinie`
  (`IAuthorizationService`) und `pruefung` (eigene Regel des Systems, z. B. aktive Rolle oder Rechteprüfer). Ohne Angabe genügt die
  Anmeldung; `oeffentlich: true` zeigt einen Befehl auch ohne Anmeldung. Teure Werte holt `BefehlsKontext.EinmalAsync` nur einmal je Filterlauf.
- **Suche** (`BefehlsSuche.SuchenAsync`): unscharf, ohne Rücksicht auf Groß-/Kleinschreibung, Umlaute (ä = ae = a), ß/ss, Akzente,
  mit Präfixen und kleinen Tippfehlern. Jedes getippte Wort muss passen; Treffer im Titel zählen voll, in Stichwörtern 0,7, im Bereich 0,5.
- **Nummern** sind fest im Register vergeben (nicht aus der Menüreihenfolge errechnet), damit sie stabil bleiben, wenn sich das Menü
  ändert. Empfehlung: 1–10 für die häufigsten Ansichten, die übrigen in Blöcken je Menügruppe (z. B. 20er, 30er …).
- **Registerprüfung beim Start:** doppelte Nummern oder Kürzel, Alt+Ziffer als Kürzel (den Nummern vorbehalten), Befehle ohne Ziel
  bzw. Aktion und öffentliche Befehle mit Recht sind ein Fehler.
- **Routentest:** `Routenabdeckung.Fehlende(register, typeof(App).Assembly)` liefert jede `@page`-Route ohne Befehl und ohne
  `Ausnehmen(...)`. Routen mit Pflichtparametern (`personen/{id}`) sind Detailansichten und zählen nicht. `VerwaisteAusnahmen` findet
  Ausnahmen für Routen, die es nicht mehr gibt; `OhneNummer` jede Route ohne Befehl mit Nummer.

### In die Oberfläche einbinden

`App.razor` (kein Inline-Script, die Systeme haben eine strikte CSP):

```razor
<link rel="stylesheet" href="@Assets["_content/Webkern.Oberflaeche/webkern.css"]" />
...
<script src="@Assets["_content/Webkern.Oberflaeche/webkern.js"]"></script>
```

Layout: `<WebkernKuerzel />` einmal einsetzen (liefert die erlaubten Kürzel als JSON-Attribut an `webkern.js`). Im Menü
`title="@Befehle.Tooltip(ziel)"` und `aria-keyshortcuts="@Befehle.Aria(ziel)"` mit dem injizierten `Befehlsregister`.
Hilfe-Seite: `<KuerzelUebersicht />`. Systeme ohne eigene Alles-Suche können `<BefehlsSuchfeld />` nutzen (interaktiv).

Oberflächen ohne Blazor (z. B. eine Single-Page-App mit Hash-Routen wie `#/music`): `app.MapWebkernKuerzel("/api/webkern")` liefert
dieselben Daten als JSON für den angemeldeten Benutzer; die Oberfläche legt sie in `data-webkern` eines Elements mit der Id
`webkern-daten` und bindet `webkern.js` ein. Ziele dürfen Hash-Adressen sein, dann wechselt nur der Anker.

Die Alles-Suchen der Systeme blenden die Treffer von `BefehlsSuche.SuchenAsync` als eigene Gruppe **„Befehle“** vor den Datentreffern ein.

## Mehrsprachigkeit

Konzept und Anforderungen WK-701 bis WK-709: [docs/mehrsprachigkeit/konzept.md](docs/mehrsprachigkeit/konzept.md). Der deutsche Text
im Code ist der Schlüssel; Übersetzungen liegen je Projekt in `Sprachen/xx.po` (eingebettet).

```csharp
builder.Services.AddWebkernSprachen(builder.Configuration, typeof(App).Assembly);   // Abschnitt "Sprachen" der Konfiguration
builder.Services.AddScoped<ISprachwahl, KontoSprachwahl>();                         // optional: Wahl am Konto speichern
...
app.UseAuthentication();
app.UseWebkernSprachen();            // an Stelle von UseRequestLocalization("de-DE") und der festen Kultur beim Start
app.MapWebkernSprachen();            // POST /webkern/sprache, GET /webkern/sprache/texte
```

```xml
<EmbeddedResource Include="Sprachen\*.po" LogicalName="Sprachen.%(Filename).po" />
```

- `App.razor`: `<html lang="@Texte.Sprache.Kuerzel" dir="@Texte.Sprache.Richtung">`; Kopfzeile und Anmeldeseite: `<Sprachwahl />`.
- Razor: `@inject Texte T` in `_Imports.razor`, dann `@T["Kurs anlegen"]`, `@T["{0} Plätze frei", n]`, `@T.Plural(n, "ein Kurs", "{0} Kurse")`,
  `@T.Kontext("Frist", "Termin")`, `@T.Ansprache(du, "Sie-Fassung", "Du-Fassung")`. Werte, die immer von links nach rechts laufen
  (IBAN, Rufnummer, Code), in `<Isoliert>`.
- Befehlsregister: Titel, Bereiche und Stichwörter werden automatisch übersetzt; die Suche findet auch die deutschen Begriffe.
- Pflege: `dotnet run --project extern/webkern/werkzeuge/Webkern.Texte -- extrahieren src/System.Web` (danach `pruefen`, `stand`,
  `offen`/`einspielen` für Tabellen). Abdeckungstest im System: `Pruefung.Projekt(ordner, ["en", "es", "ar", "uk"])` ohne Fehler.
- Pseudosprachen `qps` und `qps-rtl` in `Sprachen:Angeboten` (nur Entwicklung) zeigen unübersetzte Stellen und die Spiegelung.

## Tastaturbefehle (`wwwroot/webkern.js`)

| Kürzel | Wirkung |
|---|---|
| Alt+Nummer | Ansicht mit dieser Nummer: **Alt gedrückt halten, Nummer auf der oberen Ziffernreihe tippen, Alt loslassen** |
| Suchkürzel des Systems (z. B. Strg+K, /) | ins Feld der Alles-Suche springen |
| ? | Übersicht aller Kürzel (Dialog) |

- **Alt+Nummer:** Ausgewertet wird erst beim Loslassen von Alt; Alt+1 öffnet Nr. 1, Alt gehalten mit 1 und 2 öffnet Nr. 12 – keine
  Mehrdeutigkeit. Solange Alt gehalten wird, zeigt eine Anzeige unten „Ansicht 12: Kalender“ bzw. „Keine Ansicht 12“; **Esc** bricht
  ab. Das Loslassen von Alt wird danach nicht an den Browser weitergegeben (keine Menüleiste). Die Nummer steht im Tooltip der
  Navigation, in `aria-keyshortcuts` (nur einstellige Nummern; eine Tastenfolge kann das Attribut nicht ausdrücken), in den Suchtreffern
  und in der Übersicht mit „?“.
- Solange der Fokus in einem Eingabefeld liegt (Text, Textbereich, Auswahl, `contenteditable`), greift **nur das Suchkürzel**, und
  auch nur mit Strg oder Alt (ein „/“ oder „?“ wird geschrieben).
- Ziffern und Buchstaben werden über die physische Taste (`KeyboardEvent.code`) erkannt, also unabhängig vom Tastaturlayout.
- Es erscheinen nur Nummern und Kürzel für Befehle, die der Benutzer ausführen darf; eine gesperrte Nummer zeigt „Keine Ansicht …“.
- Eigene Aktionen: `window.webkern.aktion("name", () => …)` in einem Skript des Systems, Befehl mit `.Aktion("Titel", "name")`.
  Eingebaut: `webkern:kuerzel` (Übersicht) und `webkern:suche` (Suchfeld fokussieren).

### Grenzen und bekannte Konflikte

- **Firefox unter Linux** (und je nach Desktop auch Chrome/Chromium unter Linux): Alt+1 … Alt+9 wechselt den Browser-Tab, bevor die
  Seite die Taste sieht. Dort helfen nur die Alles-Suche (Strg+K) oder das Menü.
- **Ziffernblock bewusst ausgenommen:** Windows nutzt Alt+Ziffernblock für Zeichencodes (Alt+0228 = ä); ausgewertet wird nur die
  obere Ziffernreihe.
- **macOS:** Option (⌥) gilt als Alt; ⌥+Ziffer schreibt in Feldern Sonderzeichen, außerhalb von Feldern greift die Nummer. ⌘ gilt wie Strg (⌘K).
- **AltGr auf deutscher Tastatur** (Windows meldet AltGr als Strg+Alt, Linux als `AltGraph`): löst nie eine Nummer aus; AltGr+7
  schreibt weiter „{“.
- **Screenreader** (NVDA, JAWS) fangen im Lesemodus einzelne Tasten wie „?“ ab; Alt+Nummer und die Hilfe-Seite funktionieren weiter.

## Als Submodul einbinden

```powershell
git submodule add <URL von webkern> extern/webkern
```

```xml
<ProjectReference Include="..\..\extern\webkern\src\Webkern.Oberflaeche\Webkern.Oberflaeche.csproj" />
```

Nach dem Klonen eines Systems: `git submodule update --init`. Das Deploy-Kit bricht ab, wenn das Submodul fehlt oder nicht auf dem
eingetragenen Stand ist.
