using Microsoft.AspNetCore.Components;

using Webkern.Oberflaeche.Befehle;

namespace Webkern.Oberflaeche.Tests;

public sealed class BefehlsregisterTests
{
    [Theory]
    [InlineData("Alt+1", "Alt+1", "Alt+1")]
    [InlineData("alt+0", "Alt+0", "Alt+0")]
    [InlineData("Strg+k", "Strg+K", "Control+K")]
    [InlineData("Ctrl+Shift+F", "Strg+Umschalt+F", "Control+Shift+F")]
    [InlineData("F8", "F8", "F8")]
    [InlineData("/", "/", "/")]
    [InlineData("?", "?", "?")]
    [InlineData("Strg++", "Strg++", "Control++")]
    public void Tastenkuerzel_lesen(string text, string erwartet, string aria)
    {
        var k = Tastenkuerzel.Lesen(text);

        k.ToString().ShouldBe(erwartet);
        k.Aria.ShouldBe(aria);
    }

    [Theory]
    [InlineData("Meta+1")]
    [InlineData("Alt+")]
    [InlineData("Alt+Pos1")]
    [InlineData("F13")]
    public void Unbekannte_Kuerzel_sind_ein_Fehler(string text)
        => Should.Throw<FormatException>(() => Tastenkuerzel.Lesen(text));

    [Fact]
    public void Nummern_zeigen_sich_als_Alt_Kuerzel()
    {
        var r = Befehlsregister.Erstellen(b => b.Ansicht("Kalender", "kalender", nummer: 2).Ansicht("Wiki", "wiki", nummer: 41).Ansicht("Formular", "f", kuerzel: "Strg+Umschalt+F"));

        r.MitNummer(41)!.Titel.ShouldBe("Wiki");
        r.MitNummer(3).ShouldBeNull();
        r.Befehle.Select(b => b.KuerzelText).ShouldBe(["Alt+2", "Alt+41", "Strg+Umschalt+F"]);
        r.Aria("kalender").ShouldBe("Alt+2");
        r.Aria("wiki").ShouldBeNull();   // Tastenfolge, nicht in aria-keyshortcuts ausdrückbar
        r.Tooltip("wiki").ShouldBe("Wiki öffnen (Alt+41: Alt halten, 4 und 1 tippen)");
        r.Tooltip("kalender").ShouldBe("Kalender öffnen (Alt+2)");
    }

    [Fact]
    public void Doppelte_Nummern_und_Kuerzel_fallen_beim_Erstellen_auf()
    {
        var fehler = Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b
            .Ansicht("Kalender", "kalender", nummer: 12)
            .Ansicht("Räume", "raeume", nummer: 12)));
        fehler.Message.ShouldContain("Nummer 12");
        fehler.Message.ShouldContain("Räume");

        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b
            .Ansicht("Kalender", "kalender", kuerzel: "Strg+Umschalt+K").Ansicht("Räume", "raeume", kuerzel: "strg+umschalt+k")));
        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Ansicht("Null", "n", nummer: 0)));
    }

    [Fact]
    public void Alt_Ziffern_sind_den_Nummern_vorbehalten()
        => Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Ansicht("Kalender", "kalender", kuerzel: "Alt+1")))
            .Message.ShouldContain("nummer:");

    [Fact]
    public void Suchkuerzel_und_Fragezeichen_sind_reserviert()
    {
        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Suchfeld("#suche", "Strg+K").Ansicht("X", "x", kuerzel: "Strg+K")));
        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Ansicht("X", "x", kuerzel: "?")));
    }

    [Fact]
    public void Befehl_braucht_genau_Ziel_oder_Aktion_und_oeffentlich_ohne_Recht()
    {
        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Ansicht(" ", "x")));
        Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b.Ansicht("X", "x", rolle: "R", oeffentlich: true)));
        Befehlsregister.Erstellen(b => b.Aktion("Kürzel anzeigen", "webkern:kuerzel")).Befehle.Single().Art.ShouldBe(Befehlsart.Aktion);
    }

    [Fact]
    public void Bereich_und_Stichwoerter()
    {
        var r = Befehlsregister.Erstellen(b => b
            .Bereich("Termine", g => g.Ansicht("Kalender", "kalender", "termin, kalender;  monat").Ansicht("Sonder", "s", bereich: "Anders"))
            .Ansicht("Start", ""));

        r.Befehle.Select(x => x.Bereich).ShouldBe(["Termine", "Anders", ""]);
        r.Befehle[0].Stichwoerter.ShouldBe(["termin", "kalender", "monat"]);
    }

    [Fact]
    public void Menue_findet_Befehl_Tooltip_und_Aria()
    {
        var r = Befehlsregister.Erstellen(b => b
            .Formular("Termin anlegen", "kalender?neu=1")
            .Ansicht("Kalender", "kalender", nummer: 2)
            .Ansicht("Start", "", nummer: 1));

        r.FuerZiel("kalender")!.Titel.ShouldBe("Kalender");
        r.FuerZiel("/Kalender/")!.Titel.ShouldBe("Kalender");
        r.FuerZiel("kalender?neu=1")!.Titel.ShouldBe("Termin anlegen");
        r.Tooltip("kalender").ShouldBe("Kalender öffnen (Alt+2)");
        r.Aria("").ShouldBe("Alt+1");
        r.Tooltip("unbekannt").ShouldBeNull();
    }

    [Fact]
    public void Kuerzeluebersicht_nennt_Suche_Uebersicht_Hinweise_und_erlaubte_Befehle()
    {
        var r = Befehlsregister.Erstellen(b => b
            .Suchfeld("#suche", "Strg+K", "/")
            .Hinweis("F8", "Schnellauswahl")
            .Bereich("Übersicht", g => g.Ansicht("Konten", "konten", nummer: 2).Ansicht("Kalender", "kalender", nummer: 12).Ansicht("Start", "", nummer: 1))
            .Aktion("Tastenkürzel anzeigen", "webkern:kuerzel", kuerzel: "Strg+Umschalt+H"));

        var zeilen = Kuerzeluebersicht.Zeilen(r, r.Befehle.Where(b => b.Titel != "Konten"));

        zeilen.Select(z => z.Kuerzel).ShouldBe(["Strg+K oder /", "?", "Alt+Nummer", "F8", "Alt+1", "Alt+12", "Strg+Umschalt+H"]);
        zeilen[5].Beschreibung.ShouldBe("Kalender öffnen");
        zeilen[5].Bereich.ShouldBe("Übersicht");
        zeilen[6].Beschreibung.ShouldBe("Tastenkürzel anzeigen");
    }

    [Route("/")]
    private sealed class Start : ComponentBase;

    [Route("/kalender")]
    [Route("/kalender/{tag?}")]
    private sealed class Kalender : ComponentBase;

    [Route("/personen/{id:int}")]
    private sealed class Person : ComponentBase;

    [Route("/anmelden")]
    private sealed class Anmelden : ComponentBase;

    [Route("/Geheim/Neu")]
    private sealed class Vergessen : ComponentBase;

    [Fact]
    public void Routenabdeckung_findet_Seiten_ohne_Befehl()
    {
        var r = Befehlsregister.Erstellen(b => b
            .Ansicht("Start", "")
            .Formular("Termin anlegen", "kalender?neu=1")
            .Ausnehmen("/anmelden", "Anmeldung braucht keinen Befehl")
            .Ausnehmen("/gibtsnicht", "veraltet"));

        var routen = Routenabdeckung.Routen(typeof(BefehlsregisterTests).Assembly);
        routen.ShouldContain("");
        routen.ShouldContain("kalender");
        routen.ShouldNotContain(x => x.StartsWith("personen", StringComparison.Ordinal));

        Routenabdeckung.Fehlende(r, typeof(BefehlsregisterTests).Assembly).ShouldBe(["geheim/neu"]);
        Routenabdeckung.VerwaisteAusnahmen(r, typeof(BefehlsregisterTests).Assembly).ShouldBe(["gibtsnicht"]);
        Routenabdeckung.OhneNummer(r, typeof(BefehlsregisterTests).Assembly).ShouldBe(["", "geheim/neu", "kalender"]);

        var mitNummern = Befehlsregister.Erstellen(b => b
            .Ansicht("Start", "", nummer: 1)
            .Formular("Termin anlegen", "kalender?neu=1", nummer: 21)
            .Ansicht("Neu", "geheim/neu", nummer: 22)
            .Ausnehmen("/anmelden", "Anmeldung"));
        Routenabdeckung.OhneNummer(mitNummern, typeof(BefehlsregisterTests).Assembly).ShouldBeEmpty();
    }
}
