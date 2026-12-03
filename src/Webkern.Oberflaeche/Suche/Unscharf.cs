using System.Globalization;
using System.Text;

namespace Webkern.Oberflaeche.Suche;

/// <summary>
/// Fehlertoleranter Vergleich, so wie Menschen tippen (gleiche Regeln wie die Alles-Suchen der Systeme): ohne Rücksicht auf
/// Groß-/Kleinschreibung, Umlaute (ä = ae = a), ß/ss, Akzente und Bindestriche, mit Präfixen („kal“ → Kalender) und kleinen
/// Tippfehlern (ein Buchstabe vertauscht, fehlend oder falsch, bei langen Wörtern zwei). Ab wie vielen Buchstaben
/// Teilwörter und Tippfehler gelten, regelt die <see cref="Schaerfe"/> (Voreinstellung <see cref="Schaerfe.Normal"/>). Rein und deterministisch.
/// </summary>
public static class Unscharf
{
    /// <summary>Normalisierte Wörter eines Textes.</summary>
    public static IReadOnlyList<string> Woerter(string? text) =>
        Normalisieren(text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Kleinbuchstaben, Umlaute und ß ausgeschrieben, Akzente entfernt, Satzzeichen und Bindestriche als Leerzeichen. Arabisch ohne
    /// Vokalzeichen und Tatweel, Alif-Formen (أ إ آ) als ا, ى als ي, ة als ه, Ziffern als 0–9; Kyrillisch ohne Akzente (ё = е).
    /// </summary>
    public static string Normalisieren(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sb = new StringBuilder(text.Length + 8);
        foreach (var c in text.ToLowerInvariant())
        {
            switch (c)
            {
                case 'ä': sb.Append("ae"); break;
                case 'ö': sb.Append("oe"); break;
                case 'ü': sb.Append("ue"); break;
                case 'ß': sb.Append("ss"); break;
                case 'ـ': break;                                  // Tatweel (arabische Dehnung)
                case 'ى': sb.Append('ي'); break;                         // Alif maqsura wie Ya
                case 'ة': sb.Append('ه'); break;                         // Ta marbuta wie Ha
                case >= '٠' and <= '٩': sb.Append((char)('0' + c - '٠')); break;   // arabisch-indische Ziffern
                case >= '۰' and <= '۹': sb.Append((char)('0' + c - '۰')); break;
                default:
                    foreach (var z in c.ToString().Normalize(NormalizationForm.FormD))
                    {
                        if (CharUnicodeInfo.GetUnicodeCategory(z) != UnicodeCategory.NonSpacingMark)
                        {
                            sb.Append(char.IsLetterOrDigit(z) ? z : ' ');
                        }
                    }

                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Bewertung einer Eingabe gegen einen Text (0 = kein Treffer, 100 = gleich): Jedes getippte Wort muss zu einem Wort des Textes passen,
    /// gewertet wird der Durchschnitt der besten Wortbewertungen. Für Datentreffer der Alles-Suchen (Namen, Titel, Fragetexte).
    /// </summary>
    public static int Bewertung(string? eingabe, string? text, Schaerfe? schaerfe = null)
    {
        var suche = Woerter(eingabe);
        var woerter = Woerter(text);
        if (suche.Count == 0 || woerter.Count == 0)
        {
            return 0;
        }

        var summe = 0;
        foreach (var s in suche)
        {
            var beste = woerter.Max(w => Wortbewertung(s, w, schaerfe));
            if (beste == 0)
            {
                return 0;
            }

            summe += beste;
        }

        return summe / suche.Count;
    }

    /// <summary>Bewertung eines getippten Worts gegen ein Wort: 0 (kein Treffer) bis 100 (gleich). Beide normalisiert.</summary>
    public static int Wortbewertung(string s, string w, Schaerfe? schaerfe = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(w);
        schaerfe ??= Schaerfe.Normal;
        if (s == w)
        {
            return 100;
        }

        if (w.StartsWith(s, StringComparison.Ordinal))
        {
            return 80 + Math.Min(15, 15 * s.Length / w.Length);
        }

        // „Mueller“ getippt als „Muller“, „Raume“ für „Räume“: Umlaut ohne e
        var ws = Vereinfacht(w);
        var ss = Vereinfacht(s);
        if (ss == ws || ws.StartsWith(ss, StringComparison.Ordinal))
        {
            return 75;
        }

        if (s.Length >= schaerfe.TeilwortAb && w.Contains(s, StringComparison.Ordinal))
        {
            return 60;
        }

        // Tippfehler erst ab einer Mindestlänge: Bei kurzen Wörtern (Abkürzungen wie „PID“) passt ein Fehler auf fast alles („pi“, „pip“, „id“)
        if (s.Length < schaerfe.TippfehlerAb)
        {
            return 0;
        }

        // Tippfehler gegen das ganze Wort („Wein“ → Wien, „Kalnder“) und gegen den gleich langen Anfang („Kalendr“ → Kalenderansicht)
        var erlaubt = s.Length >= schaerfe.ZweiTippfehlerAb ? 2 : 1;
        var abstand = Math.Min(Abstand(s, w),
            s.Length >= schaerfe.TippfehlerAmAnfangAb && w.Length > s.Length ? Abstand(s, w[..s.Length]) : int.MaxValue);
        return abstand <= erlaubt ? 50 - 10 * abstand : 0;
    }

    private static string Vereinfacht(string w) =>
        w.Replace("ae", "a", StringComparison.Ordinal).Replace("oe", "o", StringComparison.Ordinal).Replace("ue", "u", StringComparison.Ordinal);

    /// <summary>Damerau-Levenshtein (eingeschränkt): Einfügen, Löschen, Ersetzen, Vertauschen zweier Nachbarn.</summary>
    public static int Abstand(string a, string b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++)
        {
            d[i, 0] = i;
        }

        for (var j = 0; j <= b.Length; j++)
        {
            d[0, j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var kosten = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + kosten);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }
        }

        return d[a.Length, b.Length];
    }
}
