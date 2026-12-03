using System.Globalization;

namespace Webkern.Sprache.Tests;

public sealed class TexteTests
{
    private static Texte Erzeugen()
    {
        var uk = PoDatei.Lesen("""
            msgid "Kurs anlegen"
            msgstr "Створити курс"

            msgid "{0} Plätze frei"
            msgstr "Вільних місць: {0}"

            msgctxt "Frist"
            msgid "Termin"
            msgstr "Строк"

            msgid "ein Kurs"
            msgid_plural "{0} Kurse"
            msgstr[0] "{0} курс"
            msgstr[1] "{0} курси"
            msgstr[2] "{0} курсів"

            msgid "Kaputt {0}"
            msgstr "Зламано {1}"

            msgid "Bitte prüf deine Angaben."
            msgstr "Перевір свої дані."
            """);
        var ar = PoDatei.Lesen("""
            msgid "Kurs anlegen"
            msgstr "إنشاء دورة"
            """);
        return new Texte(new Sprachpakete([("uk", uk), ("ar", ar)]));
    }

    private static T In<T>(string sprache, Func<T> f)
    {
        var (formate, texte) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            Kultur.Setzen(Sprachen.Finden(sprache)!);
            return f();
        }
        finally
        {
            CultureInfo.CurrentCulture = formate;
            CultureInfo.CurrentUICulture = texte;
        }
    }

    [Fact]
    public void Deutsch_bleibt_wie_im_Code()
    {
        var t = Erzeugen();
        In("de", () => t["{0} Plätze frei", 3]).ShouldBe("3 Plätze frei");
        In("de", () => t.Plural(1, "ein Kurs", "{0} Kurse")).ShouldBe("ein Kurs");
        In("de", () => t.Plural(4, "ein Kurs", "{0} Kurse")).ShouldBe("4 Kurse");
    }

    [Fact]
    public void Uebersetzt_mit_Platzhaltern_Kontext_und_Plural()
    {
        var t = Erzeugen();
        In("uk", () => t["Kurs anlegen"]).ShouldBe("Створити курс");
        In("uk", () => t["{0} Plätze frei", 3]).ShouldBe("Вільних місць: 3");
        In("uk", () => t.Kontext("Frist", "Termin")).ShouldBe("Строк");
        In("uk", () => t.Plural(1, "ein Kurs", "{0} Kurse")).ShouldBe("1 курс");
        In("uk", () => t.Plural(3, "ein Kurs", "{0} Kurse")).ShouldBe("3 курси");
        In("uk", () => t.Plural(11, "ein Kurs", "{0} Kurse")).ShouldBe("11 курсів");
        In("uk", () => t.Ansprache(true, "Bitte prüfen Sie Ihre Angaben.", "Bitte prüf deine Angaben.")).ShouldBe("Перевір свої дані.");
        In("ar-SY", () => t["Kurs anlegen"]).ShouldBe("إنشاء دورة");
    }

    [Fact]
    public void Fehlendes_erscheint_deutsch_und_wird_einmal_gemeldet()
    {
        var t = Erzeugen();
        var gemeldet = new List<string>();
        t.Fehlend += (s, k) => gemeldet.Add($"{s}:{k}");

        In("uk", () => t["Unbekannt"]).ShouldBe("Unbekannt");
        In("uk", () => t["Unbekannt"]).ShouldBe("Unbekannt");
        In("uk", () => t.Kontext("Kurs", "Termin")).ShouldBe("Termin");
        In("es", () => t["Kurs anlegen"]).ShouldBe("Kurs anlegen");

        gemeldet.ShouldBe(["uk:Unbekannt", "uk:Kurs\u0004Termin", "es:Kurs anlegen"]);
    }

    [Fact]
    public void Kaputte_Uebersetzung_faellt_auf_Deutsch_zurueck()
    {
        var t = Erzeugen();
        In("uk", () => t["Kaputt {0}", 1]).ShouldBe("Kaputt 1");
    }

    [Fact]
    public void Pseudosprache_markiert_und_laesst_Platzhalter_stehen()
    {
        var t = Erzeugen();
        var text = In("qps", () => t["{0} Plätze frei", 3]);
        text.ShouldStartWith("⟦3 Pĺätžé fŕéî");
        text.ShouldEndWith("⟧");
        text.Length.ShouldBeGreaterThan("3 Plätze frei".Length + 3);
    }

    [Fact]
    public void Isoliert_umschliesst_mit_FSI_und_PDI() => Texte.Isoliert("DE12 3456").ShouldBe("⁨DE12 3456⁩");
}
