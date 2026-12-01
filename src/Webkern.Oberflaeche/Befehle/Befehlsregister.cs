namespace Webkern.Oberflaeche.Befehle;

/// <summary>Alle Befehle eines Systems (unveränderlich, als Singleton registriert). Rechte prüft <see cref="Suche.BefehlsSuche"/>.</summary>
public sealed class Befehlsregister
{
    /// <summary>Kürzel der Übersicht aller Tastenkürzel (von webkern selbst belegt).</summary>
    public static readonly Tastenkuerzel UebersichtKuerzel = Tastenkuerzel.Lesen("?");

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

    /// <summary>Befehl für einen Menüpunkt: genau dieses Ziel, sonst der erste mit gleichem Pfad (bevorzugt einer mit Kürzel).</summary>
    public Befehl? FuerZiel(string ziel)
    {
        ArgumentNullException.ThrowIfNull(ziel);
        var pfad = Pfade.Normalisieren(ziel);
        return Befehle.FirstOrDefault(b => b.Ziel is not null && string.Equals(b.Ziel.Trim('/'), ziel.Trim('/'), StringComparison.OrdinalIgnoreCase))
            ?? Befehle.FirstOrDefault(b => b.Pfad == pfad && b.Kuerzel is not null)
            ?? Befehle.FirstOrDefault(b => b.Pfad == pfad);
    }

    /// <summary>Tooltip für einen Menüpunkt, z. B. „Kalender öffnen (Alt+2)“, oder <c>null</c>, wenn das Ziel kein Kürzel hat.</summary>
    public string? Tooltip(string ziel) => FuerZiel(ziel) is { Kuerzel: { } k } b ? $"{b.Titel} öffnen ({k})" : null;

    /// <summary>Wert für <c>aria-keyshortcuts</c> eines Menüpunkts oder <c>null</c>.</summary>
    public string? Aria(string ziel) => FuerZiel(ziel)?.Kuerzel?.Aria;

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
