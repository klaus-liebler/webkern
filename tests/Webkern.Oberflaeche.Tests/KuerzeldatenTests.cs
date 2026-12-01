using System.Text.Json;

using Webkern.Oberflaeche.Befehle;

namespace Webkern.Oberflaeche.Tests;

public sealed class KuerzeldatenTests
{
    [Fact]
    public void Json_enthaelt_nur_erlaubte_Nummern_mit_Tooltip_und_die_Zeilen()
    {
        var r = Befehlsregister.Erstellen(b => b
            .Suchfeld("#suche", "Strg+K")
            .Ansicht("Übersicht", "#/", nummer: 1)
            .Ansicht("Benutzer", "#/users", nummer: 12, richtlinie: "admin"));

        using var json = JsonDocument.Parse(Kuerzeldaten.AlsJson(r, [r.Befehle[0]]));
        var nummern = json.RootElement.GetProperty("nummern");

        nummern.GetArrayLength().ShouldBe(1);
        nummern[0].GetProperty("ziel").GetString().ShouldBe("#/");
        nummern[0].GetProperty("tooltip").GetString().ShouldBe("Übersicht öffnen (Alt+1)");
        json.RootElement.GetProperty("suche").GetProperty("selektor").GetString().ShouldBe("#suche");
        json.RootElement.GetProperty("zeilen").EnumerateArray().Select(z => z.GetProperty("kuerzel").GetString()).ShouldContain("Alt+1");
        json.RootElement.GetProperty("zeilen").EnumerateArray().Select(z => z.GetProperty("kuerzel").GetString()).ShouldNotContain("Alt+12");
    }
}
