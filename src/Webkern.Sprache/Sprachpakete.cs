using System.Reflection;

namespace Webkern.Sprache;

/// <summary>Übersetzungsstand einer Sprache: Einträge gesamt, übersetzt, davon maschinell (ungeprüft).</summary>
public sealed record Uebersetzungsstand(string Sprache, int Gesamt, int Uebersetzt, int Maschinell)
{
    public int Geprueft => Uebersetzt - Maschinell;

    public double AnteilUebersetzt => Gesamt == 0 ? 1 : (double)Uebersetzt / Gesamt;

    public double AnteilGeprueft => Gesamt == 0 ? 1 : (double)Geprueft / Gesamt;
}

/// <summary>
/// Alle Übersetzungen eines Systems: die PO-Dateien aus den angegebenen Assemblies, je Sprache zu einem <see cref="Katalog"/>
/// zusammengeführt. Die Reihenfolge der Assemblies ist die Rangfolge (System vor webkern).
/// </summary>
public sealed class Sprachpakete
{
    private readonly Dictionary<string, Katalog> kataloge;
    private readonly Dictionary<string, Uebersetzungsstand> stand;

    public Sprachpakete(IEnumerable<(string Sprache, PoDatei Datei)> dateien)
    {
        ArgumentNullException.ThrowIfNull(dateien);
        var liste = dateien.ToList();
        kataloge = liste.GroupBy(d => d.Sprache, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => Webkern.Sprache.Katalog.Zusammenfuehren(g.Key, g.Select(x => x.Datei)), StringComparer.Ordinal);
        stand = liste.GroupBy(d => d.Sprache, StringComparer.Ordinal).ToDictionary(g => g.Key, g =>
        {
            var aktiv = g.SelectMany(x => x.Datei.Eintraege).Where(e => !e.Veraltet).DistinctBy(e => e.Schluessel).ToList();
            var gueltig = aktiv.Where(e => e.IstGueltig).ToList();
            return new Uebersetzungsstand(g.Key, aktiv.Count, gueltig.Count, gueltig.Count(e => e.IstMaschinell));
        }, StringComparer.Ordinal);
    }

    /// <summary>Ohne Übersetzungen: alle Texte erscheinen deutsch.</summary>
    public static Sprachpakete Leer { get; } = new([]);

    /// <summary>PO-Dateien aus den Assemblies, in Rangfolge (System zuerst, webkern zuletzt).</summary>
    public static Sprachpakete AusAssemblies(params IEnumerable<Assembly> assemblies) =>
        new(assemblies.Distinct().SelectMany(Webkern.Sprache.Katalog.AusAssembly));

    /// <summary>Sprachen mit mindestens einer PO-Datei.</summary>
    public IEnumerable<string> Sprachen => kataloge.Keys.Order(StringComparer.Ordinal);

    public Katalog? Katalog(string sprache) => kataloge.GetValueOrDefault(sprache);

    public Uebersetzungsstand Stand(string sprache) => stand.GetValueOrDefault(sprache) ?? new Uebersetzungsstand(sprache, 0, 0, 0);
}
