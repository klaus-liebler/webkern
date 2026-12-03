using Webkern.Sprache;

namespace Webkern.Oberflaeche.Sprache;

/// <summary>Konfiguration <c>Sprachen</c> einer Instanz (WK-701, WK-705).</summary>
public sealed class SprachOptionen
{
    /// <summary>Angebotene Sprachen in der Reihenfolge des Sprachwählers. Pseudosprachen (<c>qps</c>, <c>qps-rtl</c>) nur in der Entwicklung eintragen.</summary>
    public List<string> Angeboten { get; set; } = ["de", "en", "es", "ar", "uk"];

    /// <summary>Sprache, wenn weder Konto, Cookie noch Browser eine angebotene Sprache nennen.</summary>
    public string Standard { get; set; } = Sprachen.Ausgangssprache;

    /// <summary>Datum, Zahlen und Beträge: wie in Deutschland (Voreinstellung) oder nach der Sprache.</summary>
    public Formatregel Formate { get; set; } = Formatregel.Deutschland;

    /// <summary>Name des Cookies für die Wahl ohne Anmeldung.</summary>
    public string Cookie { get; set; } = ".Webkern.Sprache";

    /// <summary>Die angebotenen Sprachen, soweit webkern sie kennt; Deutsch ist immer dabei.</summary>
    public IReadOnlyList<Sprachinfo> AngeboteneSprachen()
    {
        var liste = Angeboten.Select(Sprachen.Finden).OfType<Sprachinfo>().Distinct().ToList();
        if (!liste.Contains(Sprachen.Deutsch))
        {
            liste.Insert(0, Sprachen.Deutsch);
        }

        return liste;
    }

    /// <summary>Angebotene Sprache zu einem Kürzel oder <c>null</c>.</summary>
    public Sprachinfo? Angebotene(string? kuerzel) =>
        Sprachen.Finden(kuerzel) is { } s && AngeboteneSprachen().Contains(s) ? s : null;
}
