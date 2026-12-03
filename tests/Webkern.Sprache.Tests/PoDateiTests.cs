namespace Webkern.Sprache.Tests;

public sealed class PoDateiTests
{
    private const string Beispiel = """
        # Übersetzung
        msgid ""
        msgstr ""
        "Language: uk\n"
        "Plural-Forms: nplurals=3;\n"

        #. {0} = frei
        #: Seiten/Kurse.razor:12
        #, maschinell
        msgid "{0} Plätze frei"
        msgstr "Вільних місць: {0}"

        msgctxt "Kurs"
        msgid "Termin"
        msgstr ""
        "Заняття"

        msgid "ein Kurs"
        msgid_plural "{0} Kurse"
        msgstr[0] "{0} курс"
        msgstr[1] "{0} курси"
        msgstr[2] "{0} курсів"

        #, fuzzy
        #| msgid "Speichern!"
        msgid "Speichern"
        msgstr "Зберегти!"

        msgid "Mit \"Anführung\"\nund Zeile"
        msgstr "З \"лапками\"\nі рядком"

        #~ msgid "Alt"
        #~ msgstr "Старе"
        """;

    [Fact]
    public void Liest_Kopf_Eintraege_Kontext_Plural_und_Vermerke()
    {
        var d = PoDatei.Lesen(Beispiel);

        d.Sprache.ShouldBe("uk");
        d.Eintraege.Count.ShouldBe(6);
        var frei = d.Eintraege[0];
        frei.Text.ShouldBe("{0} Plätze frei");
        frei.IstMaschinell.ShouldBeTrue();
        frei.Hinweise.ShouldBe(["{0} = frei"]);
        frei.Fundstellen.ShouldBe(["Seiten/Kurse.razor:12"]);
        d.Eintraege[1].Kontext.ShouldBe("Kurs");
        d.Eintraege[1].Uebersetzungen.ShouldBe(["Заняття"]);
        d.Eintraege[2].Mehrzahl.ShouldBe("{0} Kurse");
        d.Eintraege[2].Uebersetzungen.Count.ShouldBe(3);
        d.Eintraege[3].IstFuzzy.ShouldBeTrue();
        d.Eintraege[3].IstGueltig.ShouldBeFalse();
        d.Eintraege[3].VorherigerText.ShouldBe("Speichern!");
        d.Eintraege[4].Text.ShouldBe("Mit \"Anführung\"\nund Zeile");
        d.Eintraege[5].Veraltet.ShouldBeTrue();
        d.Eintraege[5].IstGueltig.ShouldBeFalse();
    }

    [Fact]
    public void Schreiben_und_wieder_lesen_ergibt_dasselbe()
    {
        var d = PoDatei.Lesen(Beispiel);
        var nochmal = PoDatei.Lesen(d.Schreiben());

        nochmal.Schreiben().ShouldBe(d.Schreiben());
        nochmal.Eintraege.Select(e => (e.Schluessel, string.Join("|", e.Uebersetzungen), e.Veraltet))
            .ShouldBe(d.Eintraege.Select(e => (e.Schluessel, string.Join("|", e.Uebersetzungen), e.Veraltet)));
    }

    [Fact]
    public void Fehlerhafte_Datei_nennt_die_Zeile()
    {
        var ex = Should.Throw<FormatException>(() => PoDatei.Lesen("msgid \"a\"\nmsgstr \"b\n"));
        ex.Message.ShouldContain("Zeile 2");
    }
}
