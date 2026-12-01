# webkern

Gemeinsame Bausteine für die Blazor-Systeme von Klaus Liebler (ProfOMat, FraktionPerfekt, SchulPerfekt). .NET 11, Blazor Server,
ohne eigene NuGet-Pakete: Jedes System bindet webkern als **Git-Submodul unter `extern/webkern`** ein und nutzt die Projekte per
`ProjectReference`. Lizenz: MIT (siehe `LICENSE`).

Erster Baustein: **Befehlssuche mit Tastaturbefehlen** (`src/Webkern.Oberflaeche`, Razor Class Library).

## Aufbau

```
build/Webkern.Basis.props        gemeinsame MSBuild-Basis (net11.0, Nullable, Warnungen als Fehler …)
Directory.Build.props            bindet build/Webkern.Basis.props ein (gilt auch im Submodul, nicht die des Systems)
Directory.Packages.props         Paketversionen, nur für die Tests (xunit.v3, Shouldly)
src/Webkern.Oberflaeche          Befehlsregister, Befehlssuche, Komponenten, wwwroot/webkern.js und webkern.css
tests/Webkern.Oberflaeche.Tests  xUnit v3 + Shouldly
```

Befehle: `dotnet build` und `dotnet test` im Wurzelordner.

## Befehlssuche

Ein **Befehl** hat Titel, Ziel-URL (Ansicht, Formular) oder Aktion im Browser, Stichwörter/Synonyme, Bereich, benötigtes Recht und
optional ein Tastenkürzel. Jedes System registriert seine Ansichten beim Start:

```csharp
builder.Services.AddBefehle(b => b
    .Suchfeld("#alles-suche", "Strg+K", "/")                // Alles-Suche des Systems und ihre Kürzel
    .Hinweis("F8", "Schnellauswahl am Tresen")               // weiteres Kürzel, nur für die Übersicht
    .Bereich("Übersicht", g => g
        .Ansicht("Kalender", "kalender", "termine termin", kuerzel: "Alt+2")
        .Formular("Termin anlegen", "kalender?neu=1", "neu eintragen", pruefung: k => DarfTermineAnlegen(k)))
    .Ansicht("Konten", "konten", rolle: "Verwaltung")
    .Ansicht("Kasse", "finanzen", richtlinie: "Kasse")
    .Aktion("Tastenkürzel anzeigen", "webkern:kuerzel", "hilfe tastatur")
    .Ausnehmen("/anmelden", "Anmeldung ist kein Befehl"));
```

- **Rechte:** Ein Befehl erscheint nur, wenn alle angegebenen Rechte erfüllt sind: `rolle` (`IsInRole`), `richtlinie`
  (`IAuthorizationService`) und `pruefung` (eigene Regel des Systems, z. B. aktive Rolle oder Rechteprüfer). Ohne Angabe genügt die
  Anmeldung; `oeffentlich: true` zeigt einen Befehl auch ohne Anmeldung. Teure Werte holt `BefehlsKontext.EinmalAsync` nur einmal je Filterlauf.
- **Suche** (`BefehlsSuche.SuchenAsync`): unscharf, ohne Rücksicht auf Groß-/Kleinschreibung, Umlaute (ä = ae = a), ß/ss, Akzente,
  mit Präfixen und kleinen Tippfehlern. Jedes getippte Wort muss passen; Treffer im Titel zählen voll, in Stichwörtern 0,7, im Bereich 0,5.
- **Registerprüfung beim Start:** doppelte Kürzel, Befehle ohne Ziel bzw. Aktion und öffentliche Befehle mit Recht sind ein Fehler.
- **Routentest:** `Routenabdeckung.Fehlende(register, typeof(App).Assembly)` liefert jede `@page`-Route ohne Befehl und ohne
  `Ausnehmen(...)`. Routen mit Pflichtparametern (`personen/{id}`) sind Detailansichten und zählen nicht. `VerwaisteAusnahmen` findet
  Ausnahmen für Routen, die es nicht mehr gibt.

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

Die Alles-Suchen der Systeme blenden die Treffer von `BefehlsSuche.SuchenAsync` als eigene Gruppe **„Befehle“** vor den Datentreffern ein.

## Tastaturbefehle (`wwwroot/webkern.js`)

| Kürzel | Wirkung |
|---|---|
| Alt+1 … Alt+9, Alt+0 | die zehn häufigsten Ansichten des Systems (erste zehn Menüpunkte in Menü-Reihenfolge) |
| Suchkürzel des Systems (z. B. Strg+K, /) | ins Feld der Alles-Suche springen |
| ? | Übersicht aller Kürzel (Dialog) |

- Solange der Fokus in einem Eingabefeld liegt (Text, Textbereich, Auswahl, `contenteditable`), greift **nur das Suchkürzel**, und
  auch nur mit Strg oder Alt (ein „/“ oder „?“ wird geschrieben).
- Ziffern und Buchstaben werden über die physische Taste (`KeyboardEvent.code`) erkannt, also unabhängig vom Tastaturlayout.
- Es erscheinen nur Kürzel für Befehle, die der Benutzer ausführen darf; Alt+Ziffer für eine gesperrte Ansicht tut nichts.
- Eigene Aktionen: `window.webkern.aktion("name", () => …)` in einem Skript des Systems, Befehl mit `.Aktion("Titel", "name")`.
  Eingebaut: `webkern:kuerzel` (Übersicht) und `webkern:suche` (Suchfeld fokussieren).

### Bekannte Konflikte

- **Firefox unter Linux** (und je nach Desktop auch Chrome/Chromium unter Linux): Alt+1 … Alt+9 wechselt den Browser-Tab, bevor die
  Seite die Taste sieht. Dort helfen nur die Alles-Suche (Strg+K) oder das Menü.
- **AltGr auf deutscher Tastatur** (Windows meldet AltGr als Strg+Alt, Linux als `AltGraph`): webkern löst bei AltGr nie ein Alt-Kürzel
  aus; AltGr+7 schreibt weiter „{“. Strg+Alt+Ziffer ist darum bewusst nicht belegt.
- **macOS:** Option (⌥) gilt als Alt; ⌥+Ziffer schreibt in Feldern Sonderzeichen, außerhalb von Feldern greift das Kürzel. ⌘ gilt wie Strg (⌘K).
- **Windows, Ziffernblock:** Alt+Ziffernblock gibt Zeichencodes ein; belegt sind nur die Ziffern der oberen Reihe.
- **Screenreader** (NVDA, JAWS) fangen im Lesemodus einzelne Tasten wie „?“ ab; die Alt-Kürzel und die Hilfe-Seite funktionieren weiter.

## Als Submodul einbinden

```powershell
git submodule add <URL von webkern> extern/webkern
```

```xml
<ProjectReference Include="..\..\extern\webkern\src\Webkern.Oberflaeche\Webkern.Oberflaeche.csproj" />
```

Nach dem Klonen eines Systems: `git submodule update --init`. Das Deploy-Kit bricht ab, wenn das Submodul fehlt oder nicht auf dem
eingetragenen Stand ist.
