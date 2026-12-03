using System.Text.RegularExpressions;

namespace Webkern.Sprache;

/// <summary>Platzhalter (<c>{0}</c>, <c>{1:d}</c>) eines Textes, um Übersetzungen auf Vollständigkeit zu prüfen.</summary>
public static partial class Platzhalter
{
    /// <summary>Die Nummern der Platzhalter, sortiert und ohne Wiederholung.</summary>
    public static IReadOnlyList<int> Nummern(string text) =>
        [.. Muster().Matches(text ?? string.Empty).Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).Distinct().Order()];

    /// <summary>
    /// Ob eine Übersetzung dieselben Platzhalter nutzt wie der Ausgangstext. Bei Plural darf eine Form <c>{0}</c> weglassen
    /// (arabisch „ein Kurs“, „zwei Kurse“ als eigene Wörter).
    /// </summary>
    public static bool Passend(string ausgang, string uebersetzung, bool plural = false)
    {
        var soll = Nummern(ausgang);
        var ist = Nummern(uebersetzung);
        return plural ? ist.All(soll.Contains) && soll.Where(n => n != 0).All(ist.Contains) : soll.SequenceEqual(ist);
    }

    [GeneratedRegex(@"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}")]
    private static partial Regex Muster();
}
