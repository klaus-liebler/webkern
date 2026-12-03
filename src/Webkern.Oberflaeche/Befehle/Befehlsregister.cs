using System.Globalization;

using Webkern.Sprache;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>Alle Befehle eines Systems (unveränderlich, als Singleton registriert). Rechte prüft <see cref="Suche.BefehlsSuche"/>.</summary>
public sealed class Befehlsregister
{
    /// <summary>Kürzel der Übersicht aller Tastenkürzel (von webkern selbst belegt).</summary>
    public static readonly Tastenkuerzel UebersichtKuerzel = Tastenkuerzel.Lesen("?");

    private static Texte T => Texte.Aktuell;

    private Befehlsregister(BefehlsBauer bauer)
    {
        Befehle = [.. bauer.Befehle];
        Ausnahmen = [.. bauer.Ausnahmen];
        Hinweise = [.. bauer.Hinweise];
        Suchfeld = bauer.Suche;
        Pruefen();
    }

    public IReadOnlyList<Befehl> Befehle { get; }

    public IReadOnlyList<Routenausnahme> Ausnahmen { get; }

    public IReadOnlyList<Kuerzelhinweis> Hinweise { get; }

    public Suchfeld? Suchfeld { get; }

    public static Befehlsregister Erstellen(Action<BefehlsBauer> befehle)
    {
        ArgumentNullException.ThrowIfNull(befehle);
        var bauer = new BefehlsBauer();
        befehle(bauer);
        return new(bauer);
    }

    /// <summary>Befehl mit dieser Nummer oder <c>null</c>.</summary>
    public Befehl? MitNummer(int nummer) => Befehle.FirstOrDefault(b => b.Nummer == nummer);

    /// <summary>Befehl für einen Menüpunkt: genau dieses Ziel, sonst der erste mit gleichem Pfad (bevorzugt einer mit Nummer oder Kürzel).</summary>
    public Befehl? FuerZiel(string ziel)
    {
        ArgumentNullException.ThrowIfNull(ziel);
        var pfad = Pfade.Normalisieren(ziel);
        return Befehle.FirstOrDefault(b => b.Ziel is not null && string.Equals(b.Ziel.Trim('/'), ziel.Trim('/'), StringComparison.OrdinalIgnoreCase))
            ?? Befehle.FirstOrDefault(b => b.Pfad == pfad && b.KuerzelText is not null)
            ?? Befehle.FirstOrDefault(b => b.Pfad == pfad);
    }

    /// <summary>
    /// Tooltip für einen Menüpunkt, z. B. „Kalender öffnen (Alt+2)“ oder „Wiki öffnen (Alt+41: Alt halten, 4 und 1 tippen)“;
    /// <c>null</c>, wenn das Ziel kein Kürzel hat.
    /// </summary>
    public string? Tooltip(string ziel) => FuerZiel(ziel)?.Uebersetzt(T) switch
    {
        { Nummer: >= 10 and var n } b => T["{0} öffnen (Alt+{1}: Alt halten, {2} tippen)", b.Titel, n,
            string.Join(T[" und "], n.ToString(CultureInfo.InvariantCulture).ToCharArray())],
        { KuerzelText: { } k } b => T["{0} öffnen ({1})", b.Titel, Tasten.Anzeige(k)],
        _ => null,
    };

    /// <summary>Wert für <c>aria-keyshortcuts</c> eines Menüpunkts oder <c>null</c>.</summary>
    public string? Aria(string ziel) => FuerZiel(ziel)?.Aria;

    private void Pruefen()
    {
        var fehler = new List<string>();
        foreach (var b in Befehle)
        {
            if (string.IsNullOrWhiteSpace(b.Titel))
            {
                fehler.Add("Ein Befehl hat keinen Titel.");
            }

            if ((b.Ziel is null) == (b.Aktion is null))
            {
                fehler.Add($"„{b.Titel}“ braucht genau eins: Ziel oder Aktion.");
            }

            if (b.Oeffentlich && (b.Rolle is not null || b.Richtlinie is not null || b.Pruefung is not null))
            {
                fehler.Add($"„{b.Titel}“ ist öffentlich und hat zugleich ein Recht.");
            }

            if (b.Nummer is < 1)
            {
                fehler.Add($"„{b.Titel}“: Nummern beginnen bei 1.");
            }

            if (b.Kuerzel is { IstAltZiffer: true })
            {
                fehler.Add($"„{b.Titel}“: {b.Kuerzel} ist den Nummern vorbehalten (nummer: … statt kuerzel: …).");
            }
        }

        foreach (var doppelt in Befehle.Where(b => b.Nummer is not null).GroupBy(b => b.Nummer).Where(g => g.Count() > 1))
        {
            fehler.Add($"Nummer {doppelt.Key} ist doppelt vergeben: {string.Join(", ", doppelt.Select(b => $"„{b.Titel}“"))}.");
        }

        var belegt = new Dictionary<string, string>(StringComparer.Ordinal) { [UebersichtKuerzel.ToString()] = "Übersicht der Tastenkürzel" };
        foreach (var k in Suchfeld?.Kuerzel ?? [])
        {
            if (!belegt.TryAdd(k.ToString(), "Alles-Suche"))
            {
                fehler.Add($"Kürzel {k} der Alles-Suche ist schon belegt.");
            }
        }

        foreach (var b in Befehle.Where(b => b.Kuerzel is not null))
        {
            var k = b.Kuerzel!.ToString();
            if (!belegt.TryAdd(k, b.Titel))
            {
                fehler.Add($"Kürzel {k} ist doppelt belegt: „{belegt[k]}“ und „{b.Titel}“.");
            }
        }

        if (fehler.Count > 0)
        {
            throw new InvalidOperationException("Befehlsregister fehlerhaft:" + Environment.NewLine + string.Join(Environment.NewLine, fehler));
        }
    }
}
