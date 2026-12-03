namespace Webkern.Sprache.Tests;

public sealed class PluralregelnTests
{
    [Theory]
    [InlineData("de", 1, 0)]
    [InlineData("de", 0, 1)]
    [InlineData("en", 2, 1)]
    [InlineData("es", 1, 0)]
    [InlineData("uk", 1, 0)]
    [InlineData("uk", 21, 0)]
    [InlineData("uk", 11, 2)]
    [InlineData("uk", 3, 1)]
    [InlineData("uk", 14, 2)]
    [InlineData("uk", 22, 1)]
    [InlineData("uk", 5, 2)]
    [InlineData("ar", 0, 0)]
    [InlineData("ar", 1, 1)]
    [InlineData("ar", 2, 2)]
    [InlineData("ar", 3, 3)]
    [InlineData("ar", 10, 3)]
    [InlineData("ar", 11, 4)]
    [InlineData("ar", 99, 4)]
    [InlineData("ar", 100, 5)]
    [InlineData("ar", 102, 5)]
    [InlineData("ar", 103, 3)]
    public void Form(string sprache, long n, int erwartet) => Pluralregeln.Form(sprache, n).ShouldBe(erwartet);

    [Fact]
    public void Jede_Form_liegt_im_Bereich_der_Anzahl()
    {
        foreach (var s in Sprachen.Alle)
        {
            for (var n = 0; n < 1000; n++)
            {
                Pluralregeln.Form(s.Kuerzel, n).ShouldBeInRange(0, s.Pluralformen - 1);
            }
        }
    }
}
