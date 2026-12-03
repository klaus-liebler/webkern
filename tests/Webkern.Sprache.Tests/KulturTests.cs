using System.Globalization;

namespace Webkern.Sprache.Tests;

public sealed class KulturTests
{
    private static readonly DateTime Tag = new(2026, 12, 3, 14, 5, 0);

    [Fact]
    public void Deutsche_Formate_mit_Monatsnamen_der_Sprache()
    {
        var (formate, texte) = Kultur.Fuer(Sprachen.Ukrainisch);

        Tag.ToString("d", formate).ShouldBe("03.12.2026");
        1234.5m.ToString("N2", formate).ShouldBe("1.234,50");
        1234.5m.ToString("C", formate).ShouldContain("€");
        Tag.ToString("MMMM", formate).ShouldBe(CultureInfo.GetCultureInfo("uk").DateTimeFormat.GetMonthName(12));
        texte.Name.ShouldBe("uk");
        texte.Sprache.ShouldBe(Sprachen.Ukrainisch);
    }

    [Fact]
    public void Arabisch_immer_gregorianisch_mit_westlichen_Ziffern()
    {
        foreach (var regel in Enum.GetValues<Formatregel>())
        {
            var (formate, texte) = Kultur.Fuer(Sprachen.Arabisch, regel);
            formate.DateTimeFormat.Calendar.ShouldBeOfType<GregorianCalendar>();
            texte.DateTimeFormat.Calendar.ShouldBeOfType<GregorianCalendar>();
            Tag.ToString("yyyy", formate).ShouldBe("2026");
            Tag.ToString("MMMM", formate).ShouldBe("ديسمبر");
            texte.Sprache.VonRechts.ShouldBeTrue();
        }
    }

    [Fact]
    public void Formate_nach_Sprache_behalten_den_Euro()
    {
        var (formate, _) = Kultur.Fuer(Sprachen.Englisch, Formatregel.Sprache);
        formate.Name.ShouldStartWith("en");
        12.5m.ToString("C", formate).ShouldContain("€");
    }

    [Theory]
    [InlineData("ar-SY", "ar")]
    [InlineData("en_GB", "en")]
    [InlineData("UK", "uk")]
    [InlineData("qps-rtl", "qps-rtl")]
    [InlineData("fr", null)]
    [InlineData("", null)]
    public void Sprache_finden(string kuerzel, string? erwartet) => Sprachen.Finden(kuerzel)?.Kuerzel.ShouldBe(erwartet);
}
