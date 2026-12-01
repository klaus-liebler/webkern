namespace Webkern.Oberflaeche.Befehle;

/// <summary>Eine Zeile der Kürzelübersicht.</summary>
public sealed record Kuerzelzeile(string Kuerzel, string Beschreibung, string Bereich);

/// <summary>Übersicht aller Tastenkürzel für einen Benutzer: Hilfe-Seite (<c>KuerzelUebersicht</c>) und Dialog mit „?“.</summary>
public static class Kuerzeluebersicht
{
    public const string BereichAllgemein = "Allgemein";

    /// <summary>Alles-Suche, Ansichten mit Kürzel (nur erlaubte), Übersicht selbst und die weiteren Kürzel des Systems.</summary>
    public static IReadOnlyList<Kuerzelzeile> Zeilen(Befehlsregister register, IEnumerable<Befehl> erlaubte)
    {
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(erlaubte);
        var zeilen = new List<Kuerzelzeile>();
        if (register.Suchfeld is { Kuerzel.Count: > 0 } suche)
        {
            zeilen.Add(new(string.Join(" oder ", suche.Kuerzel), "Alles-Suche: ins Suchfeld springen (auch Befehle und Ansichten)", BereichAllgemein));
        }

        zeilen.Add(new(Befehlsregister.UebersichtKuerzel.ToString(), "Diese Übersicht der Tastenkürzel (nicht beim Schreiben in einem Feld)", BereichAllgemein));
        zeilen.AddRange(register.Hinweise.Select(h => new Kuerzelzeile(h.Kuerzel, h.Beschreibung, BereichAllgemein)));
        zeilen.AddRange(erlaubte.Where(b => b.Kuerzel is not null)
            .Select(b => new Kuerzelzeile(b.Kuerzel!.ToString(), b.Art == Befehlsart.Aktion ? b.Titel : $"{b.Titel} öffnen", b.Bereich)));
        return zeilen;
    }
}
