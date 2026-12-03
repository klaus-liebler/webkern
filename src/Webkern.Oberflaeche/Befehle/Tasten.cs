using Webkern.Sprache;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Anzeige von Tastenkürzeln in der Sprache des aktuellen Ablaufs: Zusatztasten werden übersetzt (Strg → Ctrl), alles andere
/// bleibt. Das Kürzel selbst (<see cref="Tastenkuerzel.ToString"/>) bleibt deutsch, es ist das Datenformat.
/// </summary>
public static class Tasten
{
    private static Texte T => Texte.Aktuell;

    /// <summary>Eine Taste: <c>Strg</c> → <c>Ctrl</c>; Buchstaben, Ziffern und Zeichen unverändert.</summary>
    public static string Taste(string taste) => taste switch
    {
        "Strg" => T.Kontext("Taste", "Strg"),
        "Alt" => T.Kontext("Taste", "Alt"),
        "Umschalt" => T.Kontext("Taste", "Umschalt"),
        _ => taste,
    };

    /// <summary>Ganzes Kürzel, auch mehrere mit „ oder “: <c>Strg+K oder /</c> → <c>Ctrl+K or /</c>.</summary>
    public static string Anzeige(string kuerzel)
    {
        ArgumentNullException.ThrowIfNull(kuerzel);
        var oder = T[Kuerzeluebersicht.Trenner];
        return string.Join(oder, kuerzel.Split(Kuerzeluebersicht.Trenner).Select(k => string.Join('+', Teile(k).Select(Taste))));
    }

    /// <summary>Teile eines Kürzels (<c>Strg+Umschalt++</c> → Strg, Umschalt, +).</summary>
    public static IReadOnlyList<string> Teile(string kuerzel)
    {
        ArgumentNullException.ThrowIfNull(kuerzel);
        return kuerzel == "+" ? ["+"] : kuerzel.Length > 1 && kuerzel.EndsWith("++", StringComparison.Ordinal) ? [.. kuerzel[..^2].Split('+'), "+"] : kuerzel.Split('+');
    }
}
