using Webkern.Sprache.Werkzeug;

namespace Webkern.Sprache.Tests;

public sealed class ExtraktionTests
{
    [Fact]
    public void Findet_alle_Formen_mit_Platzhalterhinweisen()
    {
        const string razor = """
            <h1>@T["Kurse"]</h1>
            <RadzenButton Text="@T["Kurs anlegen"]" title="@T["{0} Plätze frei", kurs.Frei]" />
            <p>@T.Plural(anzahl, "ein Teilnehmer", "{0} Teilnehmer")</p>
            <p>@T.Ansprache(du, sie: "Prüfen Sie Ihre Angaben.", du: "Prüf deine Angaben.")</p>
            <span>@T.Kontext("Kurs", "Termin")</span>
            @* T["Aus Kommentar"] *@
            """;
        var (texte, fehler) = Extraktion.Datei(razor, "Seite.razor");

        fehler.ShouldBeEmpty();
        texte.Select(t => t.Schluessel).ShouldBe(["Kurse", "Kurs anlegen", "{0} Plätze frei", "ein Teilnehmer", "Prüfen Sie Ihre Angaben.",
            "Prüf deine Angaben.", "Kurs\u0004Termin", "Aus Kommentar"]);
        texte[2].Hinweise.ShouldBe(["{0} = kurs.Frei"]);
        texte[2].Fundstelle.ShouldBe("Seite.razor:2");
        texte[3].Mehrzahl.ShouldBe("{0} Teilnehmer");
        texte[3].Hinweise.ShouldBe(["{0} = anzahl"]);
    }

    [Fact]
    public void Meldet_interpolierte_Strings()
    {
        var (_, fehler) = Extraktion.Datei("""var x = T[$"Hallo {name}"];""", "A.cs");
        fehler.Single().Meldung.ShouldContain("interpolierter String");
    }

    [Fact]
    public void Liest_Befehlsregister_aber_keine_Dokukommentare()
    {
        const string cs = """
            /// <summary>Beispiel: b.Ansicht("Nicht dies", "x")</summary>
            builder.Services.AddBefehle(b => b
                .Bereich("Übersicht", g => g.Ansicht("Kalender", "kalender", "termine termin", nummer: 2))
                .Hinweis("F8", "Schnellauswahl am Tresen")
                .Formular("Termin anlegen", "kalender?neu=1", stichwoerter: "neu eintragen", beschreibung: "Neuer Termin"));
            """;
        var (texte, _) = Extraktion.Datei(cs, "Program.cs");

        texte.Select(t => t.Schluessel).ShouldBe(["Übersicht", "Kalender", "Stichwörter\u0004termine termin", "Schnellauswahl am Tresen",
            "Termin anlegen", "Stichwörter\u0004neu eintragen", "Neuer Termin"]);
        texte[1].Fundstelle.ShouldBe("Program.cs:3");
    }

    [Fact]
    public void Markierung_mit_Kontext_und_weitere_Quellordner()
    {
        var (texte, fehler) = Extraktion.Datei("""new("Kurse", Texte.N("Stichwörter", "programm kursliste"));""", "Katalog.cs");
        fehler.ShouldBeEmpty();
        texte.Single().Schluessel.ShouldBe("Stichwörter\u0004programm kursliste");
        Extraktion.Datei("""("portal", Webkern.Sprache.Texte.N("Termine")),""", "Portal.razor").Texte.Single().Text.ShouldBe("Termine");

        var wurzel = Directory.CreateTempSubdirectory("texte-");
        try
        {
            var web = Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Web", "Sprachen")).Parent!.FullName;
            var anwendung = Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Anwendung")).FullName;
            File.WriteAllText(Path.Combine(web, "Seite.razor"), """<h1>@T["Kurse"]</h1>""");
            File.WriteAllText(Path.Combine(anwendung, "Menue.cs"), """var x = Texte.N("Raumplan");""");
            File.WriteAllText(Path.Combine(web, "Sprachen", Extraktion.Quellen), "# Anwendungsschicht\n../Anwendung\n../fehlt\n");

            var (alle, _) = Extraktion.Ordner(web);
            alle.Select(t => t.Schluessel).ShouldBe(["Kurse", "Raumplan"]);
            alle[1].Fundstelle.ShouldBe("../Anwendung/Menue.cs:1");
        }
        finally
        {
            wurzel.Delete(true);
        }
    }

    [Fact]
    public void Abgleich_behaelt_Uebersetzungen_und_bietet_aehnliche_als_fuzzy_an()
    {
        var bisher = PoDatei.Lesen("""
            #, maschinell
            msgid "Kurs anlegen"
            msgstr "Створити курс"

            msgid "Teilnehmende verwalten"
            msgstr "Керувати учасниками"

            msgid "Weg damit"
            msgstr "Геть"
            """);
        var vorlage = Abgleich.VorlageErstellen([
            new("", "Kurs anlegen", null, "a:1", []),
            new("", "Teilnehmende verwalten!", null, "a:2", []),
            new("", "ein Kurs", "{0} Kurse", "a:3", ["{0} = n"]),
        ]);
        var neu = Abgleich.Abgleichen(vorlage, bisher, "uk");

        neu.Eintraege[0].Uebersetzungen.ShouldBe(["Створити курс"]);
        neu.Eintraege[0].IstMaschinell.ShouldBeTrue();
        neu.Eintraege[1].IstFuzzy.ShouldBeTrue();
        neu.Eintraege[1].VorherigerText.ShouldBe("Teilnehmende verwalten");
        neu.Eintraege[2].Uebersetzungen.Count.ShouldBe(3);
        neu.Eintraege.Count(e => e.Veraltet).ShouldBe(2);
        neu.Sprache.ShouldBe("uk");

        var befunde = Pruefung.Datei(vorlage, neu, "uk").ToList();
        befunde.Count(b => b.Fehler).ShouldBe(2);   // fuzzy und Plural fehlen
    }

    [Fact]
    public void Tabelle_hin_und_zurueck()
    {
        var po = PoDatei.Lesen("""
            msgid "Zeile\nzwei"
            msgstr ""

            msgid "ein Kurs"
            msgid_plural "{0} Kurse"
            msgstr[0] ""
            msgstr[1] ""
            """);
        var tabelle = Tabelle.Offen(po).Replace("zwei\t\t\n", "zwei\t\tLine\\ntwo\n", StringComparison.Ordinal)
            .Replace("{0} Kurse\t\t", "{0} Kurse\tone course\t{0} courses", StringComparison.Ordinal);
        var (anzahl, unbekannt) = Tabelle.Einspielen(po, tabelle, maschinell: true);

        anzahl.ShouldBe(2);
        unbekannt.ShouldBeEmpty();
        po.Eintraege[0].Uebersetzungen.ShouldBe(["Line\ntwo"]);
        po.Eintraege[1].Uebersetzungen.ShouldBe(["one course", "{0} courses"]);
        po.Eintraege.ShouldAllBe(e => e.IstMaschinell);
    }
}
