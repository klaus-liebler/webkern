using System.Collections.Concurrent;
using System.Globalization;

namespace Webkern.Sprache;

/// <summary>
/// Übersetzt Oberflächentexte in die Sprache des aktuellen Ablaufs (<see cref="Kultur.Aktuell"/>). Der deutsche Text im Code ist der
/// Schlüssel; fehlt eine Übersetzung, erscheint er unverändert (WK-703). Platzhalter wie bei <see cref="string.Format(string, object?[])"/>,
/// formatiert mit <see cref="CultureInfo.CurrentCulture"/>.
/// <para>In Razor: <c>@T["Kurs anlegen"]</c>, <c>@T["{0} Plätze frei", frei]</c>, <c>@T.Plural(n, "ein Kurs", "{0} Kurse")</c>.</para>
/// </summary>
public sealed class Texte
{
    private readonly ConcurrentDictionary<string, byte> gemeldet = new(StringComparer.Ordinal);

    public Texte(Sprachpakete pakete) => Pakete = pakete ?? throw new ArgumentNullException(nameof(pakete));

    /// <summary>
    /// Gemeinsame Instanz für Stellen ohne Dependency Injection (statische Anzeigenamen von Aufzählungen). Das System setzt sie beim
    /// Start (<c>AddWebkernSprachen</c>); ohne Setzen bleibt alles deutsch.
    /// </summary>
    public static Texte Aktuell { get; set; } = new(Sprachpakete.Leer);

    public Sprachpakete Pakete { get; }

    /// <summary>Wird einmal je Sprache und Schlüssel aufgerufen, wenn eine Übersetzung fehlt oder sich nicht formatieren lässt.</summary>
    public event Action<string, string>? Fehlend;

    /// <summary>Sprache des aktuellen Ablaufs.</summary>
    public static Sprachinfo Sprache => Kultur.Aktuell;

    public string this[string text] => Nachschlagen(null, text, null, 0, []);

    public string this[string text, params object?[] werte] => Nachschlagen(null, text, null, 0, werte);

    /// <summary>Text mit Kontext, wenn derselbe deutsche Text je nach Stelle anders übersetzt wird („Termin“ als Kurstermin oder Frist).</summary>
    public string Kontext(string kontext, string text, params object?[] werte) => Nachschlagen(kontext, text, null, 0, werte);

    /// <summary>
    /// Plural: im Code die deutsche Einzahl und Mehrzahl, in der Zielsprache so viele Formen, wie ihre Regel verlangt. Ohne
    /// <paramref name="werte"/> steht <paramref name="anzahl"/> für <c>{0}</c>.
    /// </summary>
    public string Plural(long anzahl, string einzahl, string mehrzahl, params object?[] werte) =>
        Nachschlagen(null, einzahl, mehrzahl, anzahl, werte.Length == 0 ? [anzahl] : werte);

    public string PluralKontext(string kontext, long anzahl, string einzahl, string mehrzahl, params object?[] werte) =>
        Nachschlagen(kontext, einzahl, mehrzahl, anzahl, werte.Length == 0 ? [anzahl] : werte);

    /// <summary>Du- oder Sie-Fassung nach der persönlichen Ansprache; beide Fassungen sind eigene Einträge.</summary>
    public string Ansprache(bool duzen, string sie, string du, params object?[] werte) =>
        Nachschlagen(null, duzen ? du : sie, null, 0, werte);

    /// <summary>
    /// Markiert einen Text für die Extraktion, ohne ihn zu übersetzen (gettext <c>N_</c>): für Texte, die erst später übersetzt
    /// angezeigt werden (Werte in Tabellen, Konstanten). Alternativ steht in der Zeile ein Kommentar <c>// T["…"]</c>.
    /// </summary>
    public static string N(string text) => text;

    /// <summary>Wie <see cref="N(string)"/>, mit Kontext (z. B. „Stichwörter“ für Suchbegriffe im Befehlsregister).</summary>
    public static string N(string kontext, string text) => text;

    /// <summary>
    /// Bidi-Isolierung für Werte in Textattributen und reinem Text (Namen, Nummern, Codes, Adressen): FSI … PDI, damit sie in
    /// arabischer Umgebung nicht umsortiert werden. In HTML-Inhalt besser <c>&lt;bdi&gt;</c>.
    /// </summary>
    public static string Isoliert(object? wert) => $"⁨{wert}⁩";

    private string Nachschlagen(string? kontext, string text, string? mehrzahl, long anzahl, object?[] werte)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sprache = Sprache;
        var deutsch = mehrzahl is null || Pluralregeln.Form(Sprachen.Ausgangssprache, anzahl) == 0 ? text : mehrzahl;
        if (sprache.Kuerzel == Sprachen.Ausgangssprache)
        {
            return Formatieren(deutsch, werte);
        }

        if (sprache.IstPseudo)
        {
            return Formatieren(Pseudo.Uebersetzen(deutsch), werte);
        }

        var schluessel = Katalog.Schluessel(kontext, text);
        if (Pakete.Katalog(sprache.Kuerzel) is { } katalog && katalog.Finden(schluessel, out var formen))
        {
            var form = mehrzahl is null ? 0 : Math.Min(Pluralregeln.Form(sprache.Kuerzel, anzahl), formen.Length - 1);
            try
            {
                return werte.Length == 0 ? formen[form] : string.Format(CultureInfo.CurrentCulture, formen[form], werte);
            }
            catch (FormatException)
            {
                Melden(sprache.Kuerzel, schluessel);
                return Formatieren(deutsch, werte);
            }
        }

        Melden(sprache.Kuerzel, schluessel);
        return Formatieren(deutsch, werte);
    }

    private static string Formatieren(string text, object?[] werte) =>
        werte.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, werte);

    private void Melden(string sprache, string schluessel)
    {
        if (Fehlend is { } melden && gemeldet.TryAdd($"{sprache}|{schluessel}", 0))
        {
            melden(sprache, schluessel);
        }
    }
}
