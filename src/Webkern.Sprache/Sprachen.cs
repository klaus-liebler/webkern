namespace Webkern.Sprache;

/// <summary>Eine Oberflächensprache: Kürzel (ISO 639-1 bzw. Pseudosprache), Name in der eigenen Sprache, Schreibrichtung.</summary>
public sealed record Sprachinfo(string Kuerzel, string Eigenname, string DeutscherName, bool VonRechts, int Pluralformen)
{
    /// <summary>Wert für das HTML-Attribut <c>dir</c>.</summary>
    public string Richtung => VonRechts ? "rtl" : "ltr";

    /// <summary>Pseudosprachen (<c>qps</c>, <c>qps-rtl</c>) nur für Tests und Entwicklung.</summary>
    public bool IstPseudo => Kuerzel.StartsWith("qps", StringComparison.Ordinal);
}

/// <summary>Die Sprachen, die webkern kennt. Weitere kommen hinzu, indem man sie hier und in <see cref="Pluralregeln"/> einträgt.</summary>
public static class Sprachen
{
    /// <summary>Ausgangssprache aller Texte im Code.</summary>
    public const string Ausgangssprache = "de";

    public static Sprachinfo Deutsch { get; } = new("de", "Deutsch", "Deutsch", false, 2);

    public static Sprachinfo Englisch { get; } = new("en", "English", "Englisch", false, 2);

    public static Sprachinfo Spanisch { get; } = new("es", "Español", "Spanisch", false, 2);

    public static Sprachinfo Arabisch { get; } = new("ar", "العربية", "Arabisch", true, 6);

    public static Sprachinfo Ukrainisch { get; } = new("uk", "Українська", "Ukrainisch", false, 3);

    /// <summary>Pseudosprache: jeder übersetzte Text erscheint verlängert, mit Akzenten und eingeklammert.</summary>
    public static Sprachinfo Pseudo { get; } = new("qps", "Ƥšéûđö", "Pseudosprache", false, 2);

    /// <summary>Pseudosprache von rechts nach links, um die Spiegelung ohne Arabischkenntnisse zu prüfen.</summary>
    public static Sprachinfo PseudoRtl { get; } = new("qps-rtl", "Ƥšéûđö ←", "Pseudosprache (rechts nach links)", true, 2);

    /// <summary>Alle bekannten Sprachen, in der Reihenfolge, in der Sprachwähler sie zeigen.</summary>
    public static IReadOnlyList<Sprachinfo> Alle { get; } = [Deutsch, Englisch, Spanisch, Arabisch, Ukrainisch, Pseudo, PseudoRtl];

    /// <summary>Sprache zu einem Kürzel oder Kulturnamen (<c>ar</c>, <c>ar-SY</c>, <c>en_GB</c>); <c>null</c>, wenn unbekannt.</summary>
    public static Sprachinfo? Finden(string? kuerzel)
    {
        if (string.IsNullOrWhiteSpace(kuerzel))
        {
            return null;
        }

        var k = kuerzel.Trim().Replace('_', '-').ToLowerInvariant();
        foreach (var s in Alle)
        {
            if (k == s.Kuerzel)
            {
                return s;
            }
        }

        var basis = k.Split('-')[0];
        return basis == "qps" ? null : Alle.FirstOrDefault(s => s.Kuerzel == basis);
    }
}
