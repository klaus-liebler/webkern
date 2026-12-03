using Webkern.Sprache;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>Eine Zeile der Kürzelübersicht.</summary>
public sealed record Kuerzelzeile(string Kuerzel, string Beschreibung, string Bereich);

/// <summary>Übersicht aller Tastenkürzel für einen Benutzer: Hilfe-Seite (<c>KuerzelUebersicht</c>) und Dialog mit „?“.</summary>
public static class Kuerzeluebersicht
{
    /// <summary>Bereich der allgemeinen Kürzel (deutscher Schlüssel; angezeigt wird die Übersetzung).</summary>
    public const string BereichAllgemein = "Allgemein";   // T["Allgemein"]

    /// <summary>Trennt mehrere Kürzel einer Zeile in <see cref="Kuerzelzeile.Kuerzel"/> (fest, nicht übersetzt; angezeigt wird „oder“).</summary>
    public const string Trenner = " oder ";   // T[" oder "]

    private static Texte T => Texte.Aktuell;

    /// <summary>
    /// Alles-Suche, Ansichten mit Kürzel (nur erlaubte, wie <see cref="Suche.BefehlsSuche.ErlaubteAsync"/> sie liefert, also schon
    /// übersetzt), Übersicht selbst und die weiteren Kürzel des Systems; Texte in der Sprache des aktuellen Ablaufs.
    /// </summary>
    public static IReadOnlyList<Kuerzelzeile> Zeilen(Befehlsregister register, IEnumerable<Befehl> erlaubte)
    {
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(erlaubte);
        var zeilen = new List<Kuerzelzeile>();
        var allgemein = T[BereichAllgemein];
        if (register.Suchfeld is { Kuerzel.Count: > 0 } suche)
        {
            zeilen.Add(new(string.Join(Trenner, suche.Kuerzel), T["Alles-Suche: ins Suchfeld springen (auch Befehle und Ansichten)"], allgemein));
        }

        zeilen.Add(new(Befehlsregister.UebersichtKuerzel.ToString(), T["Diese Übersicht der Tastenkürzel (nicht beim Schreiben in einem Feld)"], allgemein));
        if (register.Befehle.Any(b => b.Nummer is not null))
        {
            zeilen.Add(new(T["Alt+Nummer"], T["Ansicht mit dieser Nummer: Alt gedrückt halten, Nummer auf der oberen Ziffernreihe tippen, Alt loslassen; Esc bricht ab"], allgemein));
        }
        zeilen.AddRange(register.Hinweise.Select(h => new Kuerzelzeile(h.Kuerzel, T[h.Beschreibung], allgemein)));
        zeilen.AddRange(erlaubte.Where(b => b.KuerzelText is not null)
            .OrderBy(b => b.Nummer ?? int.MaxValue)
            .Select(b => new Kuerzelzeile(b.KuerzelText!, b.Art == Befehlsart.Aktion ? b.Titel : T["{0} öffnen", b.Titel], b.Bereich)));
        return zeilen;
    }
}
