# Mehrsprachige Oberfläche – Konzept

Stand: 03.12.2026 · Status: **Entwurf zur Abstimmung**

Die Systeme, die webkern einbinden, sind bisher rein deutsch: `<html lang="de">`, feste Kultur `de-DE` beim Start, Texte als
Literale in Razor und C#. Dieses Konzept beschreibt, wie sie eine mehrsprachige Oberfläche bekommen. Die gemeinsame Infrastruktur
liegt in webkern, die Fachtexte und ihre Übersetzungen bleiben in den Systemen.

Erste Sprachen: **Deutsch** (Ausgangssprache), **Englisch**, **Spanisch**, **Arabisch** (von rechts nach links) und **Ukrainisch**.

## 1. Ziele und Abgrenzung

**Ziele**

- Jede Person wählt ihre Oberflächensprache selbst; die Wahl gilt in allen Teilen des Systems (Verwaltung, Portale, Handy-Ansichten).
- Arabisch wird vollständig von rechts nach links dargestellt, ohne eigenes Layout.
- Weitere Sprachen kommen ohne Codeänderung hinzu: eine Textdatei je Sprache und System.
- Der Code bleibt deutsch und lesbar; Entwickler schreiben weiter den deutschen Text dorthin, wo er erscheint.
- Fehlende Übersetzungen fallen im Test auf, nicht erst im Betrieb.

**Nicht Teil dieses Konzepts** (spätere Ausbaustufen, siehe Abschnitt 11)

- Übersetzung von **Inhalten**: Daten, die Menschen eingeben (Titel, Beschreibungen, Nachrichten), bleiben in der Sprache, in der sie
  geschrieben wurden.
- **Dokumente mit Rechtswirkung** (PDF-Bescheide, Zeugnisse, Rechnungen, Verträge) bleiben deutsch. Die PDF-Erzeugung beherrscht
  zudem keine arabische Schriftformung (siehe 7.4).
- Mails und Briefe in der Sprache der empfangenden Person folgen in einer zweiten Stufe, auf derselben Infrastruktur.

## 2. Grundentscheidungen (zur Abstimmung)

| # | Frage | Vorschlag | Begründung |
|---|---|---|---|
| E1 | Wie wird ein Text identifiziert? | **Der deutsche Text ist der Schlüssel** (gettext-Verfahren), bei Mehrdeutigkeit mit Kontext. | Der Code bleibt lesbar, Deutsch braucht keine Datei, die Umstellung ist mechanisch. Künstliche Schlüssel (`Kurs.Anlegen.Titel`) würden tausende Texte aus dem Code in Dateien verlagern. |
| E2 | Dateiformat der Übersetzungen | **PO-Dateien** (gettext), eine je Sprache und Projekt. | Beherrscht Kontext, Pluralformen (Arabisch hat sechs, Ukrainisch drei), Kommentare für Übersetzer und Prüfvermerke. Übliche Werkzeuge (Poedit, Weblate, Lokalize) können sie bearbeiten; Unterschiede sind in Git gut lesbar. resx kann weder Plural noch Kontext. |
| E3 | Programmierschnittstelle | webkern-Klasse `Texte` (Index, Plural, Kontext, Du/Sie) in `Webkern.Sprache` ohne ASP.NET-Abhängigkeit; in der Oberfläche zusätzlich `IStringLocalizer` von .NET auf denselben Katalogen. | Anwendungsschicht und Oberfläche nutzen dieselben Übersetzungen ohne neues Paket; Validierungsmeldungen (DataAnnotations) und Fremdkomponenten über den Standardweg. |
| E4 | Zahlen-, Datums- und Währungsformat | **Wie in Deutschland** (Datum `03.12.2026`, Dezimalkomma, Euro), aber Monats- und Tagesnamen in der gewählten Sprache; immer gregorianischer Kalender. Je Instanz umschaltbar auf „folgt der Sprache“. | Die Nutzer leben und arbeiten in Deutschland; Beträge, Fristen und Aktenzeichen sollen in jeder Sprache gleich aussehen wie auf Briefen und Kontoauszügen. Die neutrale Kultur `ar` würde in .NET sonst den Umm-al-Qura-Kalender wählen. |
| E5 | Erstübersetzung | **Maschinell**, jeder Eintrag als „maschinell, ungeprüft“ markiert; Prüfung durch Muttersprachler danach, Eintrag für Eintrag. | Mehrere tausend Texte je System; ohne Erstübersetzung gäbe es auf absehbare Zeit keine nutzbare Fassung. Der Vermerk macht sichtbar, was noch zu prüfen ist. |
| E6 | Was fehlt, zeigt … | den **deutschen Text** und protokolliert den Schlüssel einmal je Lauf. | Niemals einen leeren Knopf oder einen technischen Schlüssel zeigen. |
| E7 | Anforderungsnummern | neue Gruppe **WK-7nn** (Abschnitt 10). | Die vorhandenen Nummern WK-101 bis WK-608 bleiben unverändert. |

## 3. Sprachwahl

### 3.1 Angebotene Sprachen

Konfiguration je Instanz:

```json
"Sprachen": {
  "Angeboten": [ "de", "en", "es", "ar", "uk" ],
  "Standard": "de",
  "Formate": "Deutschland"          // oder "Sprache"
}
```

Eine Sprache, die das System nicht in allen Teilen übersetzt hat, kann trotzdem angeboten werden; die Lücken erscheinen deutsch (E6).
Der Sicherheitsbericht und `/gesund/version` nennen den Übersetzungsstand je Sprache (Anteil übersetzt, Anteil geprüft).

### 3.2 Reihenfolge der Ermittlung

1. **Gespeicherte Wahl am Konto** (angemeldete Person). Das System hält sie an seinem Konto bzw. an der Person; webkern greift über
   eine Schnittstelle `ISprachwahl` darauf zu. Wo ein System bereits eine bevorzugte Korrespondenzsprache führt, dient sie als
   Vorschlag, solange keine Oberflächensprache gewählt wurde.
2. **Cookie** `.Webkern.Sprache` (ohne Anmeldung, z. B. Anmeldeseite, öffentliche Seiten, Shop, Portal vor der Anmeldung).
3. **Browsersprache** (`Accept-Language`), nur unter den angebotenen Sprachen.
4. **Standard** der Instanz.

Umgesetzt als `RequestCultureProvider`-Kette in webkern; das System ruft `app.UseWebkernSprachen()` an Stelle des bisherigen
`UseRequestLocalization("de-DE")` und entfernt die feste Kultur am Programmanfang.

### 3.3 Umschalten

- Ein **Sprachwähler** (`<Sprachwahl />`) steht in der Kopfzeile jeder Oberfläche und auf der Anmeldeseite. Er zeigt jede Sprache
  in ihrer eigenen Schreibweise (Deutsch, English, Español, العربية, Українська), mit `lang`-Attribut je Eintrag, nicht als Flagge.
- Umschalten ist ein POST auf `/webkern/sprache` (Antiforgery), setzt Cookie und Kontowahl und leitet auf die aktuelle Seite zurück.
  Bei Blazor Server ist die Kultur je Verbindung fest; das Neuladen ist deshalb gewollt.
- Die Befehlssuche bietet „Sprache wechseln“ als Befehl an.

## 4. Texte im Code

### 4.1 Razor

`_Imports.razor` des Systems: `@inject Webkern.Sprache.Texte T`. Danach:

```razor
<h1>@T["Kurse"]</h1>
<RadzenButton Text="@T["Kurs anlegen"]" />
<p>@T["{0} Plätze frei", frei]</p>
<p>@T.Plural(anzahl, "ein Teilnehmer", "{0} Teilnehmer")</p>
<p>@T.Ansprache(ansprache, sie: "Bitte prüfen Sie Ihre Angaben.", du: "Bitte prüf deine Angaben.")</p>
<span>@T.Kontext("Kurs", "Termin")</span>          @* „Termin“ als Kurstermin, nicht als Frist *@
```

- **Platzhalter** `{0}`, `{1}` wie bei `string.Format`. Interpolierte Strings (`$"…"`) lassen sich nicht nachschlagen und werden
  umgestellt. Das Extraktionswerkzeug schreibt zu jedem Platzhalter den Ausdruck aus dem Code als Kommentar in die PO-Datei
  (`#. {0} = frei`), damit Übersetzer wissen, was eingesetzt wird.
- **Plural:** Im Code stehen die zwei deutschen Formen; die Zielsprache hat so viele Formen, wie ihre Regel verlangt (CLDR-Regeln
  für die angebotenen Sprachen sind in webkern hinterlegt, nicht als Formel aus der PO-Kopfzeile).
- **Du/Sie:** Die Systeme kennen eine persönliche Ansprache (Du oder Sie). `T.Ansprache` schlägt beide Fassungen nach; Sprachen
  ohne diese Unterscheidung (Englisch, Arabisch im Regelfall) übersetzen beide gleich, Spanisch (tú/usted) und Ukrainisch (ти/Ви)
  unterscheiden.
- **HTML in Texten** ist nicht erlaubt. Hervorhebungen und Links werden als Teile zusammengesetzt (`T["Mehr unter {0}", link]` mit
  einem `RenderFragment`) oder der Satz wird geteilt.
- Text in Attributen (`title`, `placeholder`, `aria-label`, `alt`) wird genauso behandelt wie sichtbarer Text.

### 4.2 Anwendungsschicht und Fachlogik

Meldungen der Dienste (gesperrte Aktionen mit Begründung, Prüfergebnisse, Ausnahmen mit Text für den Nutzer) entstehen in der
Anwendungsschicht. Sie nutzen dieselbe `Texte`-Klasse; die Anwendungsschicht hängt dafür nur von `Webkern.Sprache` ab, nicht von ASP.NET Core. Die Sprache kommt aus
`CultureInfo.CurrentUICulture`, die je Anfrage bzw. Verbindung gesetzt ist; Hintergrundaufträge setzen sie ausdrücklich.

- **Aufzählungen** (`Anzeigename()`): bleiben Methoden des Systems, liefern aber den übersetzten Text (`T.Kontext("Status", "Offen")`).
- **Vergleiche auf Anzeigetexte** (`if (status == "Dringend")`) werden auf Werte umgestellt, bevor die Texte übersetzt werden.
- **Protokolle, Logs, Audit** bleiben deutsch (Betreiber- und Prüfsprache), ebenso Konfigurationsschlüssel und Fehlermeldungen beim Start.

### 4.3 Oberflächen ohne Blazor

Statische Seiten, Single-Page-Apps und WebAssembly-Teile bekommen ihre Texte als JSON:
`app.MapWebkernSprachen()` liefert unter `GET /webkern/sprache/texte` den Katalog der aktuellen Sprache. `webkern.texteLaden()`
lädt ihn und setzt `lang`/`dir`, `webkern.t("…", werte…)` schlägt nach. Für Blazor WebAssembly lädt die Oberfläche den Katalog beim
Start und nutzt dieselbe `Texte`-Klasse.

### 4.4 Befehle und Suche

- Titel, Bereiche und Stichwörter im Befehlsregister werden übersetzt. Die Suche prüft **beide** Fassungen, die übersetzte und die
  deutsche, damit Anleitungen und Kolleginnen mit deutschen Begriffen weiter zum Ziel führen.
- Die Normalisierung der unscharfen Suche wird erweitert: Arabisch ohne Vokalzeichen (Tashkil) und Tatweel, Alif-Formen
  (أ إ آ → ا), ى → ي, ة → ه; Kyrillisch über die vorhandene Groß-/Kleinschreibung, ё → е.
- Tastenkürzel: Buchstaben und Ziffern werden schon über die physische Taste (`KeyboardEvent.code`) erkannt und funktionieren
  daher auch mit arabischer oder ukrainischer Tastaturbelegung. Kürzel aus Satzzeichen (`/`, `?`) hängen an der Belegung; für sie
  gibt es zusätzlich eine physische Taste als Ersatz.

## 5. Dateien und Ablauf für Übersetzungen

```
<Projekt>/Sprachen/
    texte.pot          Vorlage, erzeugt aus dem Code (nicht von Hand bearbeiten)
    en.po  es.po  ar.po  uk.po
```

- Jedes Projekt mit Oberflächentexten (Web, Anwendungsschicht, Portal, webkern selbst) hat einen eigenen Ordner; die Dateien sind
  eingebettete Ressourcen. Die Kataloge eines Systems werden beim Start zusammengeführt; bei gleichem Schlüssel gewinnt das System
  vor webkern (Fachbegriffe vor allgemeinen).
- Werkzeug `werkzeuge/Webkern.Texte` (Aufruf `dotnet run --project <webkern>/werkzeuge/Webkern.Texte -- <befehl> <projektordner>`):
  - `texte extrahieren` liest `T[…]`, `T.Plural`, `T.Ansprache`, `T.Kontext` aus `.razor` und `.cs`, schreibt `texte.pot` mit
    Fundstellen und Platzhalterkommentaren und gleicht die PO-Dateien ab (neue Einträge leer, entfallene als veraltet markiert).
  - `texte pruefen` (auch als Test, siehe 8) meldet fehlende und veraltete Einträge, abweichende Platzhalter, falsche Anzahl
    Pluralformen und HTML in Übersetzungen.
  - `texte stand` zeigt je Sprache übersetzt/geprüft/fehlend.
  - `texte offen <ordner> <sprache> <datei.tsv>` und `texte einspielen <ordner> <sprache> <datei.tsv> [--geprueft]` tauschen
    Übersetzungen als Tabelle aus (Erstübersetzung, Übersetzer ohne PO-Programm).
  - `texte literale <ordner>` listet Text in `.razor`-Dateien ohne `T[…]` (Hilfe beim Umstellen).
- Die Texte-Instanz heißt überall `T`: in Razor `@inject Texte T`, in C# ein Feld oder `private static Texte T => Texte.Aktuell;`.
  Konstanten und Werte, die erst später übersetzt angezeigt werden, markiert `Texte.N("…")` oder ein Kommentar `// T["…"]`.
  Mit Kontext: `Texte.N("Stichwörter", "…")` (z. B. Suchbegriffe eines Funktionskatalogs).
- Liegen Menü- oder Befehlstexte in einem Projekt ohne eigene Sprachpakete (etwa der Anwendungsschicht), nennt
  `Sprachen/quellen.txt` des Oberflächenprojekts diese Ordner (je Zeile ein relativer Pfad); Extraktion und Prüfung lesen sie mit.
- **Prüfvermerk:** maschinelle Erstübersetzungen tragen den Vermerk `#, maschinell`. Wer prüft, entfernt ihn (Poedit und Weblate
  zeigen Vermerke an). „fuzzy“ bleibt der gettext-Bedeutung vorbehalten (Ausgangstext hat sich geändert, Übersetzung gilt nicht).
- Ändert sich der deutsche Text, ist der alte Schlüssel weg: das Werkzeug bietet die bisherige Übersetzung als „fuzzy“ an, bis sie
  jemand bestätigt. Bloße Tippfehlerkorrekturen im Deutschen ziehen das nach sich; das ist gewollt.
- **Fachbegriffe:** Je System eine Begriffsliste (`Sprachen/begriffe.md`) mit den festgelegten Übersetzungen zentraler Begriffe,
  damit ein Begriff überall gleich übersetzt wird. Begriffe, die es nur im deutschen Recht gibt, bleiben als deutsches Wort mit
  Erklärung stehen (z. B. Bescheid, Bildungsurlaub), statt eine falsche Entsprechung vorzutäuschen.

## 6. Formate

webkern liefert `Kultur.Fuer(sprache, formate)`:

- **Formate „Deutschland“** (Vorschlag E4): Kopie von `de-DE` mit Monats- und Tagesnamen der gewählten Sprache, gregorianischer
  Kalender, westliche Ziffern. Eingaben werden immer mit dieser Kultur gelesen; ein Dezimalpunkt wird zusätzlich angenommen, wenn er
  eindeutig ist.
- **Formate „Sprache“:** die Kultur der Sprache mit Region Deutschland, soweit .NET sie kennt (`en-DE`), sonst die neutrale Kultur,
  immer gregorianisch, westliche Ziffern.
- **Geld** ist immer Euro: webkern setzt das Währungssymbol jeder Kultur auf €, das Format `C` bleibt also nutzbar.
- **Zeitzone** bleibt die der Instanz; unabhängig von der Sprache.
- Sortierung von Namen nach der Kultur der Sprache (`StringComparer.Create`), in der Datenbank weiter nach deren Kollation.

## 7. Von rechts nach links (Arabisch)

### 7.1 Seitenrichtung

`<html lang="…" dir="…">` setzt das System aus `Texte.Sprache` (`Kuerzel`, `Richtung`) in `App.razor`. Die
Bibliothek Radzen spiegelt ihre Komponenten ab Version 5 selbst, wenn `dir="rtl"` gesetzt ist.

### 7.2 CSS

- **Logische Eigenschaften** statt fester Seiten: `margin-inline-start` statt `margin-left`, `padding-inline-end`, `inset-inline-start`,
  `border-inline-start`, `text-align: start/end`, `float: inline-start`. Die Systeme haben zusammen gut 450 Stellen mit festen Seiten.
- Ein Prüfskript (Teil von `texte pruefen`) meldet neue feste Seitenangaben in eigenen CSS-Dateien; begründete Ausnahmen (Zeitachsen,
  Diagramme) werden mit einem Kommentar `/* richtungsfest */` markiert.
- Symbole mit Richtung (Pfeile für Zurück/Weiter, Aufklappen, Fortschritt) werden in RTL gespiegelt (`:dir(rtl)` bzw.
  `[dir=rtl] .wk-richtung { transform: scaleX(-1) }`); Symbole ohne Richtung (Uhr, Häkchen, Suche) nicht.
- Schriftart: Schriftenstapel mit arabischen Glyphen (`"Segoe UI", "Noto Sans Arabic", "Noto Sans", system-ui, sans-serif`);
  Zeilenhöhe für Arabisch etwas größer.

### 7.3 Gemischter Text

- Namen, E-Mail-Adressen, Rufnummern, IBAN, Aktenzeichen, Codes und Beträge stehen in `<bdi>` bzw. mit `dir="ltr"`, damit sie in
  arabischer Umgebung nicht umsortiert werden. webkern bietet dafür die Komponente `<Isoliert>` und `Texte.Isoliert(wert)` (Unicode FSI/PDI
  für Textattribute).
- Eingabefelder für solche Werte bekommen `dir="ltr"` (bzw. `dir="auto"` für freie Namen).
- Tabellen bleiben in der Spaltenfolge logisch; die Darstellung spiegelt der Browser.
- `AddWebkernSprachen` stellt den HTML-Kodierer auf alle Unicode-Bereiche: Umlaute, arabische und kyrillische Texte gehen unverändert
  in die Seite statt als `&#x…;`; `<`, `>`, `&` und Anführungszeichen bleiben kodiert.

### 7.4 Dokumente

Die PDF-Erzeugung der Systeme (PDFsharp/MigraDoc) beherrscht weder Bidi noch arabische Zeichenformung. Ausgaben als PDF bleiben
daher deutsch (sie sind ohnehin überwiegend Dokumente mit Rechtswirkung). Ein späterer Ausbau mit einer Formungsbibliothek
(HarfBuzz) ist möglich, aber nicht Teil dieser Stufe.

## 8. Qualitätssicherung

- **Abdeckungstest** je System (wie der Routentest der Befehle): kein Schlüssel im Code ohne Eintrag in jeder PO-Datei, keine
  veralteten Einträge, Platzhalter und Pluralformen stimmig. Fehlende Übersetzungen sind ein Fehler, „maschinell“ nur ein Hinweis.
- **Pseudosprache** in der Entwicklung (`qps`): jeder übersetzte Text erscheint verlängert und eingeklammert (`⟦Ķűŕś ãñłéĝéñ⟧`).
  Alles, was dann noch normal aussieht, ist nicht umgestellt; zu lange Texte sprengen sichtbar das Layout. Eine zweite Pseudosprache
  (`qps-rtl`) prüft die Spiegelung ohne Arabischkenntnisse.
- **Literal-Finder:** `texte pruefen --literale` listet Textknoten und Textattribute in `.razor` ohne `T[…]` (mit Ausnahmeliste für
  Eigennamen und Zeichen wie „·“).
- **Bildschirmtests** mit Playwright in Arabisch für die Hauptansichten (Kopf, Menü, Liste, Formular, Dialog) gegen Referenzbilder.
- **Barrierefreiheit:** `lang` an jedem Element, dessen Sprache von der Seite abweicht (Sprachwähler, deutsche Rechtsbegriffe);
  Screenreader schalten dann die Aussprache um.

## 9. Bausteine in webkern

| Baustein | Projekt | Inhalt |
|---|---|---|
| `Webkern.Sprache` | neue Klassenbibliothek ohne ASP.NET-Abhängigkeit | PO-Leser und -Schreiber, Katalog, Sprachpakete mit Übersetzungsstand, `Texte` (Index, Plural, Ansprache, Kontext, Isoliert), Pluralregeln, `Kultur.Fuer`, Pseudosprachen, Platzhalterprüfung |
| Oberfläche | `Webkern.Oberflaeche` | `IStringLocalizerFactory`, `UseWebkernSprachen`, Kulturermittlung (3.2), Endpunkt `/webkern/sprache`, `<Sprachwahl />`, `<Isoliert>`, `MapWebkernSprachen` (Wahl und Texte als JSON), `webkern.texteLaden()`/`webkern.t()` und `lang`/`dir` in `webkern.js`, logische Eigenschaften in `webkern.css`, eigene Texte von webkern in allen Sprachen |
| Suche | `Webkern.Oberflaeche` | übersetzte Befehle, Suche in beiden Fassungen, Normalisierung Arabisch/Kyrillisch |
| Werkzeug | `werkzeuge/Webkern.Texte` (Logik in `Webkern.Sprache.Werkzeug`) | extrahieren, prüfen, stand, Literal-Finder, CSS-Prüfung |
| Tests | `tests/Webkern.Sprache.Tests` | PO-Leser, Pluralregeln, Formate, Fallback, Pseudosprachen |

Die Systeme liefern: ihre PO-Dateien, die Ablage der Kontowahl (`ISprachwahl`), die Umstellung ihrer Texte und ihres CSS, die
Begriffsliste und den Abdeckungstest.

## 10. Anforderungen

| Nr. | Anforderung |
|---|---|
| WK-701 | Die Oberfläche ist in den je Instanz angebotenen Sprachen nutzbar; Standard ist Deutsch, angeboten werden mindestens Deutsch, Englisch, Spanisch, Arabisch und Ukrainisch. |
| WK-702 | Jede Person wählt ihre Sprache selbst; die Wahl gilt systemweit, wird am Konto gespeichert und steht vor der Anmeldung über Cookie und Browsersprache zur Verfügung. |
| WK-703 | Fehlt eine Übersetzung, erscheint der deutsche Text; die Lücke wird protokolliert und im Test als Fehler gemeldet. |
| WK-704 | Arabisch wird vollständig von rechts nach links dargestellt; eingebettete Namen, Nummern und Beträge bleiben lesbar (Bidi-Isolierung). |
| WK-705 | Datum, Zahlen und Beträge folgen der Formatregel der Instanz; Beträge immer in Euro, Kalender immer gregorianisch. |
| WK-706 | Plural- und Ansprachefassungen (Du/Sie) werden je Sprache korrekt gebildet. |
| WK-707 | Übersetzungen liegen als PO-Dateien im Repository des Systems; maschinelle Übersetzungen sind als ungeprüft gekennzeichnet; der Übersetzungsstand je Sprache ist abrufbar. |
| WK-708 | Befehlssuche und Tastaturbefehle funktionieren in jeder Sprache und mit nicht lateinischer Tastaturbelegung; die Suche findet auch die deutschen Begriffe. |
| WK-709 | Protokolle, Logs und Dokumente mit Rechtswirkung bleiben deutsch, unabhängig von der Oberflächensprache. |

## 11. Stufen

1. **Infrastruktur in webkern** (Abschnitt 9) mit Tests und den webkern-eigenen Texten in allen fünf Sprachen.
2. **Je System Rahmen:** Sprachwahl, `lang`/`dir`, CSS auf logische Eigenschaften, Kopf und Menü, Anmeldeseite, Befehlsregister.
   Danach ist jedes System in allen Sprachen bedienbar, auch wenn innere Ansichten noch deutsch sind.
3. **Je System Ansichten und Meldungen:** Razor-Texte, Meldungen der Anwendungsschicht, Aufzählungen; Erstübersetzung maschinell.
   Reihenfolge nach Nutzen: zuerst die Teile für Menschen ohne Deutschkenntnisse (Portale, öffentliche Seiten, Handy-Ansichten),
   dann die Verwaltung.
4. **Prüfung durch Muttersprachler**, Eintrag für Eintrag; Arabisch und Ukrainisch zuerst.
5. **Später:** Mails und Briefe in der Sprache der empfangenden Person, Übersetzung von Inhalten auf Wunsch, PDF mit Schriftformung.

**Umfang:** Eine Zählung der Literale ergibt je System grob 3.000 bis 5.000 Oberflächentexte. Stufe 3 ist damit die größte
Arbeit; sie lässt sich je Bereich (Menügruppe) aufteilen und einzeln abschließen, weil fehlende Texte deutsch erscheinen.
