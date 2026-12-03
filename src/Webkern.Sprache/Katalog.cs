using System.Collections.Frozen;
using System.Reflection;

namespace Webkern.Sprache;

/// <summary>Gültige Übersetzungen einer Sprache, nachgeschlagen über Kontext und deutschen Ausgangstext.</summary>
public sealed class Katalog
{
    private readonly FrozenDictionary<string, string[]> eintraege;

    public Katalog(string sprache, IEnumerable<PoEintrag> eintraege)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        Sprache = sprache;
        var d = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var e in eintraege.Where(e => e.IstGueltig))
        {
            d.TryAdd(e.Schluessel, [.. e.Uebersetzungen]);
        }

        this.eintraege = d.ToFrozenDictionary(StringComparer.Ordinal);
    }

    public string Sprache { get; }

    public int Anzahl => eintraege.Count;

    /// <summary>Schlüssel aus Kontext und Text, wie gettext ihn bildet (Kontext, Trennzeichen U+0004, Text).</summary>
    public static string Schluessel(string? kontext, string text) =>
        string.IsNullOrEmpty(kontext) ? text : $"{kontext}\u0004{text}";

    /// <summary>Alle gültigen Einträge (Schlüssel mit Kontext, Formen), z. B. für Oberflächen ohne Blazor.</summary>
    public IEnumerable<KeyValuePair<string, string[]>> Alle() => eintraege;

    public bool Finden(string schluessel, out string[] uebersetzungen) =>
        eintraege.TryGetValue(schluessel, out uebersetzungen!);

    /// <summary>
    /// Führt die Kataloge mehrerer Quellen zusammen; bei gleichem Schlüssel gewinnt die frühere Quelle (System vor webkern).
    /// </summary>
    public static Katalog Zusammenfuehren(string sprache, IEnumerable<PoDatei> dateien) =>
        new(sprache, dateien.SelectMany(d => d.Eintraege));

    /// <summary>
    /// Liest die eingebetteten PO-Dateien einer Assembly. Konvention: Ordner <c>Sprachen/</c> mit <c>xx.po</c>, eingebettet unter dem
    /// logischen Namen <c>Sprachen.xx.po</c> (siehe <c>build/Webkern.Sprachen.targets</c>).
    /// </summary>
    public static IEnumerable<(string Sprache, PoDatei Datei)> AusAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        foreach (var name in assembly.GetManifestResourceNames().Order(StringComparer.Ordinal))
        {
            if (!name.StartsWith("Sprachen.", StringComparison.Ordinal) || !name.EndsWith(".po", StringComparison.Ordinal))
            {
                continue;
            }

            var sprache = name["Sprachen.".Length..^".po".Length];
            using var strom = assembly.GetManifestResourceStream(name)!;
            using var leser = new StreamReader(strom);
            yield return (sprache, PoDatei.Lesen(leser));
        }
    }
}
