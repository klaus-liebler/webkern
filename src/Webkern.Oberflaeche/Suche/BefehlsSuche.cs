using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Webkern.Oberflaeche.Befehle;
using Webkern.Sprache;

namespace Webkern.Oberflaeche.Suche;

/// <summary>Ein gefundener Befehl mit Bewertung (0 bis 100, je höher, desto weiter oben).</summary>
public sealed record Befehlstreffer(Befehl Befehl, int Bewertung);

/// <summary>
/// Befehlssuche: filtert die Befehle nach den Rechten des angemeldeten Benutzers (was er nicht darf, erscheint nie) und sucht unscharf.
/// Treffer im Titel zählen mehr als in Stichwörtern, Stichwörter mehr als der Bereich. Als Scoped-Dienst registriert
/// (<see cref="BefehleErweiterungen.AddBefehle"/>), damit Prüfungen die Dienste der Anfrage bzw. Blazor-Verbindung nutzen.
/// </summary>
public sealed class BefehlsSuche(Befehlsregister register, IServiceProvider dienste)
{
    private readonly Texte texte = dienste.GetService<Texte>() ?? Texte.Aktuell;

    /// <summary>Gewicht eines Treffers in Stichwörtern bzw. im Bereich gegenüber dem Titel (1,0).</summary>
    public const double GewichtStichwort = 0.7, GewichtBereich = 0.5;

    public Befehlsregister Register { get; } = register;

    /// <summary>
    /// Alle Befehle, die <paramref name="benutzer"/> ausführen darf, in Registrierungsreihenfolge, übersetzt in die Sprache des
    /// aktuellen Ablaufs (<see cref="Befehl.Ausgang"/> hält die deutsche Fassung).
    /// </summary>
    public async Task<IReadOnlyList<Befehl>> ErlaubteAsync(ClaimsPrincipal benutzer, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(benutzer);
        var kontext = new BefehlsKontext(benutzer, dienste);
        var erlaubt = new List<Befehl>();
        foreach (var befehl in Register.Befehle)
        {
            abbruch.ThrowIfCancellationRequested();
            if (await DarfAsync(befehl, kontext))
            {
                erlaubt.Add(befehl.Uebersetzt(texte));
            }
        }

        return erlaubt;
    }

    /// <summary>Passende erlaubte Befehle, beste zuerst; bei Gleichstand in Registrierungsreihenfolge.</summary>
    public async Task<IReadOnlyList<Befehlstreffer>> SuchenAsync(string? eingabe, ClaimsPrincipal benutzer, int hoechstens = 5, CancellationToken abbruch = default,
        Schaerfe? schaerfe = null)
    {
        if (Unscharf.Woerter(eingabe).Count == 0)
        {
            return [];
        }

        return (await ErlaubteAsync(benutzer, abbruch))
            .Select((b, i) => (Treffer: new Befehlstreffer(b, Bewerten(eingabe!, b, schaerfe)), Platz: i))
            .Where(x => x.Treffer.Bewertung > 0)
            .OrderByDescending(x => x.Treffer.Bewertung).ThenBy(x => x.Platz)
            .Take(hoechstens)
            .Select(x => x.Treffer)
            .ToList();
    }

    /// <summary>
    /// Bewertung 0 bis 100: Jedes getippte Wort muss im Titel, in den Stichwörtern oder im Bereich vorkommen; es zählt der beste Treffer
    /// mit Gewicht (Titel 1,0, Stichwort 0,7, Bereich 0,5). Beginnt der Titel mit der ganzen Eingabe, gibt es einen Zuschlag.
    /// </summary>
    public static int Bewerten(string eingabe, Befehl befehl, Schaerfe? schaerfe = null)
    {
        ArgumentNullException.ThrowIfNull(befehl);
        return befehl.Ausgang is { } ausgang
            ? Math.Max(BewertenEinzeln(eingabe, befehl, schaerfe), BewertenEinzeln(eingabe, ausgang, schaerfe))
            : BewertenEinzeln(eingabe, befehl, schaerfe);
    }

    private static int BewertenEinzeln(string eingabe, Befehl befehl, Schaerfe? schaerfe)
    {
        var suche = Unscharf.Woerter(eingabe);
        if (suche.Count == 0)
        {
            return 0;
        }

        var titel = Unscharf.Woerter(befehl.Titel);
        var stichwoerter = befehl.Stichwoerter.SelectMany(Unscharf.Woerter).ToList();
        var bereich = Unscharf.Woerter(befehl.Bereich);
        double summe = 0;
        foreach (var s in suche)
        {
            var beste = Math.Max(Beste(s, titel, 1.0, schaerfe), Math.Max(Beste(s, stichwoerter, GewichtStichwort, schaerfe), Beste(s, bereich, GewichtBereich, schaerfe)));
            if (beste <= 0)
            {
                return 0;
            }

            summe += beste;
        }

        var wert = summe / suche.Count;
        if (Unscharf.Normalisieren(befehl.Titel).TrimStart().StartsWith(string.Join(' ', suche), StringComparison.Ordinal))
        {
            wert += 5;
        }

        return (int)Math.Round(Math.Min(100, wert), MidpointRounding.AwayFromZero);
    }

    private static double Beste(string s, IReadOnlyList<string> woerter, double gewicht, Schaerfe? schaerfe)
        => woerter.Count == 0 ? 0 : woerter.Max(w => Unscharf.Wortbewertung(s, w, schaerfe)) * gewicht;

    private static async ValueTask<bool> DarfAsync(Befehl befehl, BefehlsKontext kontext)
    {
        if (befehl.Oeffentlich)
        {
            return true;
        }

        if (!kontext.Angemeldet)
        {
            return false;
        }

        if (befehl.Rolle is { } rolle && !kontext.Benutzer.IsInRole(rolle))
        {
            return false;
        }

        if (befehl.Richtlinie is { } richtlinie)
        {
            var autorisierung = kontext.Dienste.GetService<IAuthorizationService>()
                ?? throw new InvalidOperationException($"„{befehl.Titel}“ verlangt die Richtlinie {richtlinie}, aber IAuthorizationService ist nicht registriert.");
            if (!(await autorisierung.AuthorizeAsync(kontext.Benutzer, richtlinie)).Succeeded)
            {
                return false;
            }
        }

        return befehl.Pruefung is null || await befehl.Pruefung(kontext);
    }
}
