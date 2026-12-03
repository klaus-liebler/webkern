namespace Webkern.Sprache.Tests;

public sealed class PlatzhalterTests
{
    [Theory]
    [InlineData("{0} von {1:N0}", "{1:N0} з {0}", false, true)]
    [InlineData("{0} Plätze", "місць", false, false)]
    [InlineData("{{0}} wörtlich", "буквально", false, true)]
    [InlineData("{0} Kurse", "دورة واحدة", true, true)]
    [InlineData("{0} Kurse für {1}", "دورة واحدة", true, false)]
    public void Passend(string ausgang, string uebersetzung, bool plural, bool erwartet) =>
        Platzhalter.Passend(ausgang, uebersetzung, plural).ShouldBe(erwartet);
}
