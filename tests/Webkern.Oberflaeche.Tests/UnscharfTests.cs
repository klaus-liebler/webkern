using Webkern.Oberflaeche.Suche;

namespace Webkern.Oberflaeche.Tests;

public sealed class UnscharfTests
{
    [Theory]
    [InlineData("Räume und Buchung", "raeume und buchung")]
    [InlineData("Straße", "strasse")]
    [InlineData("Café-Bücher", "cafe buecher")]
    [InlineData("ÜBERSICHT", "uebersicht")]
    [InlineData("الإعدادات", "الاعدادات")]
    [InlineData("مَدْرَسَة", "مدرسه")]
    [InlineData("مـــدرسة", "مدرسه")]
    [InlineData("مستوى ٣", "مستوي 3")]
    [InlineData("Налаштування Її", "налаштування іі")]
    [InlineData("Ёлка", "елка")]
    public void Normalisieren(string text, string erwartet) => Unscharf.Normalisieren(text).ShouldBe(erwartet);

    [Theory]
    [InlineData("kalender", "kalender", 100)]
    [InlineData("raume", "raeume", 75)]
    [InlineData("xy", "kalender", 0)]
    [InlineData("kalnder", "kalender", 40)]
    [InlineData("wein", "wien", 40)]
    [InlineData("pid", "pid", 100)]
    [InlineData("pid", "pi", 0)]
    [InlineData("pid", "pip", 0)]
    [InlineData("pid", "pilot", 0)]
    [InlineData("kurs", "kurzfassung", 0)]
    public void Wortbewertung(string s, string w, int erwartet) => Unscharf.Wortbewertung(s, w).ShouldBe(erwartet);

    [Fact]
    public void Praefix_ist_besser_als_Teilwort_und_Tippfehler()
    {
        var praefix = Unscharf.Wortbewertung("kal", "kalender");
        var teilwort = Unscharf.Wortbewertung("end", "kalender");
        var tippfehler = Unscharf.Wortbewertung("kalnder", "kalender");

        praefix.ShouldBeGreaterThan(teilwort);
        teilwort.ShouldBeGreaterThan(tippfehler);
    }

    [Theory]
    [InlineData("abc", "abc", 0)]
    [InlineData("abc", "acb", 1)]
    [InlineData("abc", "ab", 1)]
    [InlineData("kitten", "sitting", 3)]
    public void Abstand(string a, string b, int erwartet) => Unscharf.Abstand(a, b).ShouldBe(erwartet);

    [Theory]
    [InlineData("haupt stadt", "Welche Hauptstadt hat Frankreich?", true)]
    [InlineData("frankrech", "Welche Hauptstadt hat Frankreich?", true)]
    [InlineData("paris rom", "Welche Hauptstadt hat Frankreich?", false)]
    [InlineData("", "Text", false)]
    [InlineData("PID", "Wie sieht die Sprungantwort eines PID-Reglers aus?", true)]
    [InlineData("PID", "Wie sieht die Sprungantwort eines PI-Reglers aus?", false)]
    [InlineData("PID", "pip install random", false)]
    public void Bewertung_jedes_Wort_muss_passen(string eingabe, string text, bool treffer)
        => (Unscharf.Bewertung(eingabe, text) > 0).ShouldBe(treffer);

    [Theory]
    [InlineData("pid", "pip", "Locker", 40)]
    [InlineData("pid", "pip", "Normal", 0)]
    [InlineData("wein", "wien", "Normal", 40)]
    [InlineData("wein", "wien", "Streng", 0)]
    [InlineData("kalnder", "kalender", "Streng", 40)]
    [InlineData("end", "kalender", "Normal", 60)]
    [InlineData("end", "kalender", "Streng", 0)]
    [InlineData("kal", "kalender", "Exakt", 85)]
    [InlineData("kalnder", "kalender", "Exakt", 0)]
    public void Schaerfe_regelt_Teilwoerter_und_Tippfehler(string s, string w, string stufe, int erwartet)
        => Unscharf.Wortbewertung(s, w, Schaerfe.AusName(stufe)).ShouldBe(erwartet);

    [Fact]
    public void Unbekannte_Schaerfe_ist_Normal()
    {
        Schaerfe.AusName(null).ShouldBe(Schaerfe.Normal);
        Schaerfe.AusName("gibt es nicht").ShouldBe(Schaerfe.Normal);
        Schaerfe.AusName(" streng ").ShouldBe(Schaerfe.Streng);
        Schaerfe.AusName("", Schaerfe.Locker).ShouldBe(Schaerfe.Locker);
    }
}
