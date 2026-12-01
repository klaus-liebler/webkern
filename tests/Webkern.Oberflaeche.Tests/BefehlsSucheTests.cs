using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Webkern.Oberflaeche;
using Webkern.Oberflaeche.Befehle;
using Webkern.Oberflaeche.Suche;

namespace Webkern.Oberflaeche.Tests;

public sealed class BefehlsSucheTests
{
    private static readonly ClaimsPrincipal Anonym = new(new ClaimsIdentity());

    private static ClaimsPrincipal Angemeldet(params string[] rollen)
        => new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Erika"), .. rollen.Select(r => new Claim(ClaimTypes.Role, r))], "Test"));

    private static BefehlsSuche Suche(Action<BefehlsBauer> befehle, Action<IServiceCollection>? weitere = null)
    {
        var dienste = new ServiceCollection();
        dienste.AddLogging();
        dienste.AddAuthorizationCore(o => o.AddPolicy("Kasse", p => p.RequireClaim("kasse")));
        weitere?.Invoke(dienste);
        dienste.AddBefehle(befehle);
        return dienste.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<BefehlsSuche>();
    }

    private static void Beispiel(BefehlsBauer b) => b
        .Bereich("Übersicht", g => g
            .Ansicht("Kalender", "kalender", "termine termin", kuerzel: "Alt+1")
            .Ansicht("Räume", "raeume", "raum buchen beamer"))
        .Bereich("Verwaltung", g => g
            .Ansicht("Konten", "konten", "benutzer zugang", rolle: "Verwaltung")
            .Ansicht("Kasse", "kasse", "finanzen geld", richtlinie: "Kasse")
            .Formular("Termin anlegen", "kalender?neu=1", "neu eintragen"))
        .Ansicht("Impressum", "impressum", oeffentlich: true);

    [Fact]
    public async Task Ohne_Recht_erscheint_ein_Befehl_nie()
    {
        var suche = Suche(Beispiel);

        (await suche.ErlaubteAsync(Angemeldet())).Select(b => b.Titel).ShouldBe(["Kalender", "Räume", "Termin anlegen", "Impressum"]);
        (await suche.SuchenAsync("konten", Angemeldet())).ShouldBeEmpty();
        (await suche.SuchenAsync("konten", Angemeldet("Verwaltung"))).Single().Befehl.Titel.ShouldBe("Konten");
        (await suche.SuchenAsync("kasse", Angemeldet())).ShouldBeEmpty();
        var mitKasse = new ClaimsPrincipal(new ClaimsIdentity([new Claim("kasse", "ja")], "Test"));
        (await suche.SuchenAsync("kasse", mitKasse)).Single().Befehl.Titel.ShouldBe("Kasse");
    }

    [Fact]
    public async Task Ohne_Anmeldung_nur_oeffentliche_Befehle()
    {
        var suche = Suche(Beispiel);

        (await suche.ErlaubteAsync(Anonym)).Select(b => b.Titel).ShouldBe(["Impressum"]);
    }

    [Fact]
    public async Task Eigene_Pruefung_mit_einmal_geladenem_Wert()
    {
        var geladen = 0;
        var suche = Suche(b => b
            .Ansicht("A", "a", pruefung: k => Darf(k, "a"))
            .Ansicht("B", "b", pruefung: k => Darf(k, "b"))
            .Ansicht("C", "c", pruefung: k => Darf(k, "c")));

        (await suche.ErlaubteAsync(Angemeldet())).Select(b => b.Titel).ShouldBe(["A", "C"]);
        geladen.ShouldBe(1);

        async ValueTask<bool> Darf(BefehlsKontext k, string was)
        {
            var erlaubt = await k.EinmalAsync("rechte", () => { geladen++; return ValueTask.FromResult<string[]>(["a", "c"]); });
            return erlaubt.Contains(was);
        }
    }

    [Theory]
    [InlineData("kal", "Kalender")]
    [InlineData("KALENDER", "Kalender")]
    [InlineData("kalnder", "Kalender")]
    [InlineData("raeume", "Räume")]
    [InlineData("räume", "Räume")]
    [InlineData("Raume", "Räume")]
    [InlineData("beamer", "Räume")]
    [InlineData("termin neu", "Termin anlegen")]
    public async Task Unscharf_ohne_Gross_Kleinschreibung_und_Umlaute(string eingabe, string erwartet)
    {
        var suche = Suche(Beispiel);

        (await suche.SuchenAsync(eingabe, Angemeldet("Verwaltung"))).First().Befehl.Titel.ShouldBe(erwartet);
    }

    [Fact]
    public void Treffer_im_Titel_zaehlen_mehr_als_in_Stichwoertern()
    {
        var titel = new Befehl { Titel = "Termine", Ziel = "termine" };
        var stichwort = new Befehl { Titel = "Kalender", Ziel = "kalender", Stichwoerter = ["termine"] };
        var bereich = new Befehl { Titel = "Monatsansicht", Ziel = "monat", Bereich = "Termine" };

        var t = BefehlsSuche.Bewerten("termine", titel);
        var s = BefehlsSuche.Bewerten("termine", stichwort);
        var b = BefehlsSuche.Bewerten("termine", bereich);

        t.ShouldBeGreaterThan(s);
        s.ShouldBeGreaterThan(b);
        b.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Jedes_Wort_muss_passen()
    {
        var suche = Suche(Beispiel);

        (await suche.SuchenAsync("kalender xyzabc", Angemeldet())).ShouldBeEmpty();
        (await suche.SuchenAsync("   ", Angemeldet())).ShouldBeEmpty();
    }

    [Fact]
    public async Task Gleichstand_in_Registrierungsreihenfolge_und_Begrenzung()
    {
        var suche = Suche(b => b.Ansicht("Liste B", "b").Ansicht("Liste A", "a").Ansicht("Liste C", "c"));

        (await suche.SuchenAsync("liste", Angemeldet(), hoechstens: 2)).Select(t => t.Befehl.Titel).ShouldBe(["Liste B", "Liste A"]);
    }

    [Fact]
    public void Richtlinie_ohne_Autorisierungsdienst_ist_ein_klarer_Fehler()
    {
        var dienste = new ServiceCollection();
        dienste.AddBefehle(b => b.Ansicht("Kasse", "kasse", richtlinie: "Kasse"));
        var suche = dienste.BuildServiceProvider().GetRequiredService<BefehlsSuche>();

        Should.Throw<InvalidOperationException>(() => suche.ErlaubteAsync(Angemeldet()));
    }

    [Fact]
    public void Erweiterung_registriert_Register_und_Suche()
    {
        var anbieter = new ServiceCollection().AddAuthorizationCore().AddLogging().AddBefehle(Beispiel).BuildServiceProvider();

        anbieter.GetRequiredService<Befehlsregister>().Befehle.Count.ShouldBe(6);
        using var bereich = anbieter.CreateScope();
        bereich.ServiceProvider.GetRequiredService<BefehlsSuche>().ShouldNotBeNull();
        anbieter.GetService<IAuthorizationService>().ShouldNotBeNull();
    }
}
