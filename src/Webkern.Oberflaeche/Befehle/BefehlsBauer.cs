namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Sammelt die Befehle eines Systems (<c>services.AddBefehle(b =&gt; b.Ansicht(...))</c>). Die Reihenfolge der Aufrufe ist die
/// Reihenfolge in Listen; Stichwörter werden als ein Text mit Leerzeichen oder Kommas angegeben.
/// </summary>
public sealed class BefehlsBauer
{
    private readonly List<Befehl> befehle = [];
    private readonly List<Routenausnahme> ausnahmen = [];
    private readonly List<Kuerzelhinweis> hinweise = [];
    private string bereich = "";

    internal IReadOnlyList<Befehl> Befehle => befehle;

    internal IReadOnlyList<Routenausnahme> Ausnahmen => ausnahmen;

    internal IReadOnlyList<Kuerzelhinweis> Hinweise => hinweise;

    internal Suchfeld? Suche { get; private set; }

    /// <summary>Befehle innerhalb von <paramref name="inhalt"/> bekommen diesen Bereich, sofern sie keinen eigenen nennen.</summary>
    public BefehlsBauer Bereich(string name, Action<BefehlsBauer> inhalt)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var vorher = bereich;
        bereich = name;
        try
        {
            inhalt(this);
        }
        finally
        {
            bereich = vorher;
        }

        return this;
    }

    /// <summary>Eine Ansicht (Seite), z. B. <c>b.Ansicht("Kalender", "kalender", "termine", nummer: 2)</c>.</summary>
    public BefehlsBauer Ansicht(string titel, string ziel, string? stichwoerter = null, string? bereich = null, string? rolle = null,
        string? richtlinie = null, Func<BefehlsKontext, ValueTask<bool>>? pruefung = null, string? kuerzel = null, string? beschreibung = null,
        bool oeffentlich = false, int? nummer = null)
        => Hinzu(Befehlsart.Ansicht, titel, ziel, null, stichwoerter, bereich, rolle, richtlinie, pruefung, kuerzel, beschreibung, oeffentlich, nummer);

    /// <summary>Ein Formular, das etwas Neues anlegt oder meldet, z. B. <c>b.Formular("Termin anlegen", "kalender?neu=1")</c>.</summary>
    public BefehlsBauer Formular(string titel, string ziel, string? stichwoerter = null, string? bereich = null, string? rolle = null,
        string? richtlinie = null, Func<BefehlsKontext, ValueTask<bool>>? pruefung = null, string? kuerzel = null, string? beschreibung = null,
        bool oeffentlich = false, int? nummer = null)
        => Hinzu(Befehlsart.Formular, titel, ziel, null, stichwoerter, bereich, rolle, richtlinie, pruefung, kuerzel, beschreibung, oeffentlich, nummer);

    /// <summary>Eine Aktion im Browser (<c>window.webkern.aktion(name, fn)</c>); eingebaut sind <c>webkern:kuerzel</c> und <c>webkern:suche</c>.</summary>
    public BefehlsBauer Aktion(string titel, string aktion, string? stichwoerter = null, string? bereich = null, string? rolle = null,
        string? richtlinie = null, Func<BefehlsKontext, ValueTask<bool>>? pruefung = null, string? kuerzel = null, string? beschreibung = null,
        bool oeffentlich = false, int? nummer = null)
        => Hinzu(Befehlsart.Aktion, titel, null, aktion, stichwoerter, bereich, rolle, richtlinie, pruefung, kuerzel, beschreibung, oeffentlich, nummer);

    /// <summary>Route ohne Befehl, z. B. Anmeldung oder Fehlerseite; der Grund dokumentiert die Entscheidung.</summary>
    public BefehlsBauer Ausnehmen(string route, string grund)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(grund);
        ausnahmen.Add(new(Pfade.Normalisieren(route), grund));
        return this;
    }

    /// <summary>
    /// Die Alles-Suche des Systems: CSS-Selektor des Eingabefelds und die Kürzel, die es fokussieren (z. B. <c>Strg+K</c>, <c>/</c>).
    /// Kürzel mit Strg oder Alt greifen auch in Eingabefeldern, einzelne Zeichen nur außerhalb.
    /// </summary>
    public BefehlsBauer Suchfeld(string selektor, params string[] kuerzel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(selektor);
        ArgumentNullException.ThrowIfNull(kuerzel);
        Suche = new(selektor, [.. kuerzel.Select(Tastenkuerzel.Lesen)]);
        return this;
    }

    /// <summary>Weiteres Kürzel des Systems, das webkern nicht selbst ausführt, aber in der Übersicht nennt (z. B. <c>F8</c> Schnellauswahl).</summary>
    public BefehlsBauer Hinweis(string kuerzel, string beschreibung)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kuerzel);
        ArgumentException.ThrowIfNullOrWhiteSpace(beschreibung);
        hinweise.Add(new(kuerzel, beschreibung));
        return this;
    }

    private BefehlsBauer Hinzu(Befehlsart art, string titel, string? ziel, string? aktion, string? stichwoerter, string? eigenerBereich, string? rolle,
        string? richtlinie, Func<BefehlsKontext, ValueTask<bool>>? pruefung, string? kuerzel, string? beschreibung, bool oeffentlich, int? nummer)
    {
        befehle.Add(new Befehl
        {
            Titel = titel,
            Ziel = ziel,
            Aktion = aktion,
            Art = art,
            Bereich = eigenerBereich ?? bereich,
            Stichwoerter = (stichwoerter ?? "").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Rolle = rolle,
            Richtlinie = richtlinie,
            Pruefung = pruefung,
            Kuerzel = kuerzel is null ? null : Tastenkuerzel.Lesen(kuerzel),
            Beschreibung = beschreibung,
            Oeffentlich = oeffentlich,
            Nummer = nummer,
        });
        return this;
    }
}

/// <summary>Route, die bewusst keinen Befehl hat.</summary>
public sealed record Routenausnahme(string Route, string Grund);

/// <summary>Kürzel, das nur in der Übersicht erscheint.</summary>
public sealed record Kuerzelhinweis(string Kuerzel, string Beschreibung);

/// <summary>Eingabefeld der Alles-Suche und die Kürzel dafür.</summary>
public sealed record Suchfeld(string Selektor, IReadOnlyList<Tastenkuerzel> Kuerzel);
