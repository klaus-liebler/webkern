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
    public void AltZiffer_belegt_Platz_eins_bis_zehn()
    {
        Enumerable.Range(1, 10).Select(i => Tastenkuerzel.AltZiffer(i).ToString())
            .ShouldBe(["Alt+1", "Alt+2", "Alt+3", "Alt+4", "Alt+5", "Alt+6", "Alt+7", "Alt+8", "Alt+9", "Alt+0"]);
        Should.Throw<ArgumentOutOfRangeException>(() => Tastenkuerzel.AltZiffer(11));
    }

    [Fact]
    public void Doppelte_Kuerzel_fallen_beim_Erstellen_auf()
    {
        var fehler = Should.Throw<InvalidOperationException>(() => Befehlsregister.Erstellen(b => b
            .Ansicht("Kalender", "kalender", kuerzel: "Alt+1")
            .Ansicht("Räume", "raeume", kuerzel: "alt+1")));

        fehler.Message.ShouldContain("Alt+1");
        fehler.Message.ShouldContain("Räume");
    }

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
            .Ansicht("Kalender", "kalender", kuerzel: "Alt+2")
            .Ansicht("Start", "", kuerzel: "Alt+1"));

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
            .Bereich("Übersicht", g => g.Ansicht("Kalender", "kalender", kuerzel: "Alt+1").Ansicht("Konten", "konten", kuerzel: "Alt+2"))
            .Aktion("Tastenkürzel anzeigen", "webkern:kuerzel", kuerzel: "Alt+0"));

        var zeilen = Kuerzeluebersicht.Zeilen(r, r.Befehle.Where(b => b.Titel != "Konten"));

        zeilen.Select(z => z.Kuerzel).ShouldBe(["Strg+K oder /", "?", "F8", "Alt+1", "Alt+0"]);
        zeilen[3].Beschreibung.ShouldBe("Kalender öffnen");
        zeilen[3].Bereich.ShouldBe("Übersicht");
        zeilen[4].Beschreibung.ShouldBe("Tastenkürzel anzeigen");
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
    }
}
