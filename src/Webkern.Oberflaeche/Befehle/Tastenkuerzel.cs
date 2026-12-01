using System.Globalization;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Tastenkürzel in deutscher Schreibweise: <c>Alt+1</c>, <c>Strg+K</c>, <c>Strg+Umschalt+F</c>, <c>F8</c>, <c>/</c>, <c>?</c>.
/// Ziffern und Buchstaben werden im Browser über die Taste (<c>KeyboardEvent.code</c>) erkannt, also unabhängig vom Tastaturlayout.
/// </summary>
public sealed record Tastenkuerzel
{
    private Tastenkuerzel(bool strg, bool alt, bool umschalt, string taste)
    {
        Strg = strg;
        Alt = alt;
        Umschalt = umschalt;
        Taste = taste;
    }

    public bool Strg { get; }

    public bool Alt { get; }

    public bool Umschalt { get; }

    /// <summary>Ziffer, Großbuchstabe, Funktionstaste (<c>F1</c>…<c>F12</c>) oder ein einzelnes Zeichen.</summary>
    public string Taste { get; }

    /// <summary>Alt+1 … Alt+9 für Platz 1 bis 9, Alt+0 für Platz 10.</summary>
    public static Tastenkuerzel AltZiffer(int platz)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(platz, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(platz, 10);
        return new(false, true, false, (platz % 10).ToString(CultureInfo.InvariantCulture));
    }

    public static Tastenkuerzel Lesen(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        // „+“ allein oder am Ende ist die Taste selbst
        var teile = text.Length > 1 && text.EndsWith("++", StringComparison.Ordinal)
            ? [.. text[..^2].Split('+'), "+"]
            : text == "+" ? ["+"] : text.Split('+');
        bool strg = false, alt = false, umschalt = false;
        foreach (var teil in teile[..^1])
        {
            switch (teil.Trim().ToLowerInvariant())
            {
                case "strg" or "ctrl" or "control": strg = true; break;
                case "alt": alt = true; break;
                case "umschalt" or "shift": umschalt = true; break;
                default: throw new FormatException($"Unbekannte Zusatztaste „{teil}“ in „{text}“ (erlaubt: Strg, Alt, Umschalt).");
            }
        }

        var taste = teile[^1].Trim();
        if (taste.Length == 0)
        {
            throw new FormatException($"Im Tastenkürzel „{text}“ fehlt die Taste.");
        }

        if (taste.Length == 1)
        {
            taste = taste.ToUpperInvariant();
        }
        else if (!(taste[0] is 'F' or 'f' && int.TryParse(taste[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var f) && f is >= 1 and <= 12))
        {
            throw new FormatException($"Unbekannte Taste „{taste}“ in „{text}“ (erlaubt: ein Zeichen oder F1 bis F12).");
        }
        else
        {
            taste = taste.ToUpperInvariant();
        }

        return new(strg, alt, umschalt, taste);
    }

    /// <summary>Schreibweise für Oberfläche und Browser, z. B. <c>Strg+Umschalt+K</c>.</summary>
    public override string ToString()
        => string.Concat(Strg ? "Strg+" : "", Alt ? "Alt+" : "", Umschalt ? "Umschalt+" : "", Taste);

    /// <summary>Wert für <c>aria-keyshortcuts</c>, z. B. <c>Alt+1</c> oder <c>Control+K</c>.</summary>
    public string Aria => string.Concat(Strg ? "Control+" : "", Alt ? "Alt+" : "", Umschalt ? "Shift+" : "", Taste);

    /// <summary>Ob das Kürzel eine Zusatztaste hat, die beim Schreiben kein Zeichen erzeugt (Strg oder Alt).</summary>
    public bool MitZusatztaste => Strg || Alt;
}
