namespace Webkern.Oberflaeche.Befehle;

/// <summary>Was ein Befehl öffnet: eine Ansicht (Seite), ein Formular (Seite mit Neuanlage) oder eine Aktion im Browser.</summary>
public enum Befehlsart
{
    Ansicht,
    Formular,
    Aktion,
}

/// <summary>
/// Ein Befehl der Befehlssuche: öffnet eine Ansicht oder ein Formular (<see cref="Ziel"/>) oder führt eine Aktion im Browser aus
/// (<see cref="Aktion"/>, z. B. <c>webkern:kuerzel</c>). Angeboten wird er nur, wenn alle angegebenen Rechte erfüllt sind:
/// <see cref="Rolle"/>, <see cref="Richtlinie"/> und <see cref="Pruefung"/>. Ohne Angabe genügt eine Anmeldung, außer <see cref="Oeffentlich"/>.
/// </summary>
public sealed record Befehl
{
    public required string Titel { get; init; }

    /// <summary>Adresse relativ zur Basisadresse, z. B. <c>kalender</c> oder <c>antraege?neu=1</c>; <c>""</c> ist die Startseite.</summary>
    public string? Ziel { get; init; }

    /// <summary>Name einer Aktion im Browser (<c>window.webkern.aktion(name, fn)</c>), wenn der Befehl keine Seite öffnet.</summary>
    public string? Aktion { get; init; }

    public Befehlsart Art { get; init; } = Befehlsart.Ansicht;

    /// <summary>Gruppe in Listen und Übersichten, z. B. die Menügruppe.</summary>
    public string Bereich { get; init; } = "";

    /// <summary>Stichwörter und Synonyme; sie zählen bei der Suche weniger als der Titel.</summary>
    public IReadOnlyList<string> Stichwoerter { get; init; } = [];

    /// <summary>Stichwörter, wie sie registriert wurden (ein Text); Schlüssel ihrer Übersetzung (Kontext „Stichwörter“).</summary>
    public string StichwoerterText { get; init; } = "";

    public string? Beschreibung { get; init; }

    /// <summary>
    /// Bei einem übersetzten Befehl (<see cref="Suche.BefehlsSuche"/>) der Befehl in der Ausgangssprache, sonst <c>null</c>. Die Suche
    /// prüft beide Fassungen (WK-708).
    /// </summary>
    public Befehl? Ausgang { get; init; }

    /// <summary>Der Befehl in der Sprache des aktuellen Ablaufs (Titel, Bereich, Stichwörter, Beschreibung).</summary>
    public Befehl Uebersetzt(Webkern.Sprache.Texte texte)
    {
        ArgumentNullException.ThrowIfNull(texte);
        if (Ausgang is not null || Webkern.Sprache.Texte.Sprache.Kuerzel == Webkern.Sprache.Sprachen.Ausgangssprache)
        {
            return this;
        }

        var stichwoerter = StichwoerterText.Length == 0 ? "" : texte.Kontext("Stichwörter", StichwoerterText);
        return this with
        {
            Titel = texte[Titel],
            Bereich = Bereich.Length == 0 ? "" : texte[Bereich],
            StichwoerterText = stichwoerter,
            Stichwoerter = StichwoerterLesen(stichwoerter),
            Beschreibung = Beschreibung is null ? null : texte[Beschreibung],
            Ausgang = this,
        };
    }

    internal static string[] StichwoerterLesen(string? text) =>
        (text ?? "").Split([' ', ',', ';', '،'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Benötigte Rolle (<see cref="System.Security.Claims.ClaimsPrincipal.IsInRole"/>).</summary>
    public string? Rolle { get; init; }

    /// <summary>Benötigte Autorisierungsrichtlinie (<c>IAuthorizationService</c>).</summary>
    public string? Richtlinie { get; init; }

    /// <summary>Eigene Rechteprüfung des Systems (z. B. aktive Rolle, Rechteprüfer); muss <c>true</c> liefern.</summary>
    public Func<BefehlsKontext, ValueTask<bool>>? Pruefung { get; init; }

    /// <summary>Auch ohne Anmeldung anbieten (nur, wenn keine Rolle, Richtlinie oder Prüfung angegeben ist).</summary>
    public bool Oeffentlich { get; init; }

    /// <summary>Weiteres Tastenkürzel (z. B. <c>Strg+Umschalt+N</c>); Alt+Ziffern sind den <see cref="Nummer"/>n vorbehalten.</summary>
    public Tastenkuerzel? Kuerzel { get; init; }

    /// <summary>
    /// Feste Nummer im System (je System eindeutig): Alt gedrückt halten, die Nummer auf der oberen Ziffernreihe tippen, Alt loslassen.
    /// Fest im Register vergeben, nicht aus der Menüreihenfolge errechnet, damit sie stabil bleibt.
    /// </summary>
    public int? Nummer { get; init; }

    /// <summary>Anzeige des Kürzels: <c>Alt+12</c> für die Nummer, sonst das weitere Kürzel, sonst <c>null</c>.</summary>
    public string? KuerzelText => Nummer is { } n ? $"Alt+{n}" : Kuerzel?.ToString();

    /// <summary>
    /// Wert für <c>aria-keyshortcuts</c>: <c>Alt+5</c> bei einstelliger Nummer, sonst das weitere Kürzel. Mehrstellige Nummern sind eine
    /// Tastenfolge, die <c>aria-keyshortcuts</c> nicht ausdrücken kann; sie stehen im Tooltip.
    /// </summary>
    public string? Aria => Nummer is { } n ? (n < 10 ? $"Alt+{n}" : Kuerzel?.Aria) : Kuerzel?.Aria;

    /// <summary>Pfad des Ziels ohne Abfrage und Anker, ohne Schrägstriche am Rand, in Kleinbuchstaben (für Vergleiche).</summary>
    public string? Pfad => Ziel is null ? null : Pfade.Normalisieren(Ziel);
}

/// <summary>Vergleich von Adressen und Routen.</summary>
public static class Pfade
{
    /// <summary><c>/Kalender/?neu=1#x</c> → <c>kalender</c>.</summary>
    public static string Normalisieren(string adresse)
    {
        ArgumentNullException.ThrowIfNull(adresse);
        var ende = adresse.IndexOfAny(['?', '#']);
        var pfad = ende >= 0 ? adresse[..ende] : adresse;
        return pfad.Trim('/').ToLowerInvariant();
    }
}
