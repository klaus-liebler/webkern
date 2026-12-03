using System.Globalization;
using System.Security.Claims;

using Microsoft.Extensions.DependencyInjection;

using Webkern.Oberflaeche.Befehle;
using Webkern.Oberflaeche.Sprache;
using Webkern.Oberflaeche.Suche;
using Webkern.Sprache;
using Webkern.Sprache.Werkzeug;

namespace Webkern.Oberflaeche.Tests;

public sealed class SprachenTests
{
    private static readonly string[] Zielsprachen = ["en", "es", "ar", "uk"];

    internal static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Webkern.slnx")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("Webkern.slnx nicht gefunden.");
    }

    [Fact]
    public void Webkern_eigene_Texte_sind_in_allen_Sprachen_uebersetzt()
    {
        var befunde = Pruefung.Projekt(Path.Combine(Wurzel(), "src", "Webkern.Oberflaeche"), Zielsprachen);
        befunde.Where(b => b.Fehler).Select(b => b.ToString()).ShouldBeEmpty();
    }

    [Fact]
    public void Uebersetzte_Texte_werden_ohne_Zeichenreferenzen_ausgegeben()
    {
        using var dienste = new ServiceCollection().AddWebkernSprachen().BuildServiceProvider();
        var kodierer = dienste.GetRequiredService<System.Text.Encodings.Web.HtmlEncoder>();
        kodierer.Encode("Zugänge · اليوم · Сьогодні").ShouldBe("Zugänge · اليوم · Сьогодні");
        kodierer.Encode("<b>\"&").ShouldBe("&lt;b&gt;&quot;&amp;");
    }

    [Fact]
    public void Eingebettete_Sprachpakete_werden_geladen()
    {
        var pakete = Sprachpakete.AusAssemblies(typeof(Befehl).Assembly);
        pakete.Sprachen.ShouldBe(["ar", "en", "es", "uk"]);
        pakete.Stand("ar").Uebersetzt.ShouldBe(pakete.Stand("ar").Gesamt);
    }

    [Fact]
    public async Task Befehlssuche_zeigt_Uebersetzung_und_findet_auch_die_deutschen_Begriffe()
    {
        var uk = PoDatei.Lesen("""
            msgid "Kalender"
            msgstr "Календар"

            msgctxt "Stichwörter"
            msgid "termine"
            msgstr "події зустрічі"
            """);
        var dienste = new ServiceCollection()
            .AddBefehle(b => b.Ansicht("Kalender", "kalender", "termine", oeffentlich: true, nummer: 2))
            .AddSingleton(new Texte(new Sprachpakete([("uk", uk)])))
            .BuildServiceProvider();
        var suche = dienste.GetRequiredService<BefehlsSuche>();
        var (formate, texte) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            Kultur.Setzen(Sprachen.Ukrainisch);
            var niemand = new ClaimsPrincipal();
            (await suche.SuchenAsync("календ", niemand)).Single().Befehl.Titel.ShouldBe("Календар");
            (await suche.SuchenAsync("зустріч", niemand)).ShouldHaveSingleItem();
            (await suche.SuchenAsync("Kalender", niemand)).Single().Befehl.Titel.ShouldBe("Календар");
            (await suche.SuchenAsync("termine", niemand)).ShouldHaveSingleItem();
        }
        finally
        {
            CultureInfo.CurrentCulture = formate;
            CultureInfo.CurrentUICulture = texte;
        }
    }

    [Fact]
    public void Tasten_werden_in_der_Sprache_angezeigt()
    {
        var (formate, texte) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var vorher = Texte.Aktuell;
        try
        {
            Texte.Aktuell = new Texte(Sprachpakete.AusAssemblies(typeof(Befehl).Assembly));
            Kultur.Setzen(Sprachen.Spanisch);
            Tasten.Anzeige("Strg+Umschalt+K oder /").ShouldBe("Ctrl+Mayús+K o /");
            Kultur.Setzen(Sprachen.Deutsch);
            Tasten.Anzeige("Strg+K oder /").ShouldBe("Strg+K oder /");
        }
        finally
        {
            Texte.Aktuell = vorher;
            CultureInfo.CurrentCulture = formate;
            CultureInfo.CurrentUICulture = texte;
        }
    }

    [Theory]
    [InlineData(null, "~/")]
    [InlineData("kurse?seite=2", "~/kurse?seite=2")]
    [InlineData("//boese.example", "~/boese.example")]
    [InlineData("/\\boese.example", "~/boese.example")]
    public void Rueckweg_bleibt_in_der_Anwendung(string? zurueck, string erwartet) =>
        SprachenErweiterungen.Zurueck(zurueck).ShouldBe(erwartet);
}
