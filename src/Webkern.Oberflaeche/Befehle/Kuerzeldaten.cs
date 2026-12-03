using System.Text.Json;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Daten für <c>webkern.js</c> (Suchfeld, Nummern, weitere Kürzel, Zeilen der Übersicht) als JSON – für Blazor über die Komponente
/// <c>WebkernKuerzel</c>, für andere Oberflächen (z. B. eine Single-Page-App) über <see cref="BefehleErweiterungen.MapWebkernKuerzel"/>.
/// </summary>
public static class Kuerzeldaten
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Texte des Dialogs und der Anzeige in <c>webkern.js</c>, in der Sprache des aktuellen Ablaufs.</summary>
    private static Webkern.Sprache.Texte T => Webkern.Sprache.Texte.Aktuell;

    private static Dictionary<string, string> Texte()
    {
        return new()
        {
            ["titel"] = T["Tastenkürzel"],
            ["kuerzel"] = T["Kürzel"],
            ["wirkung"] = T["Wirkung"],
            ["oder"] = T[Kuerzeluebersicht.Trenner],
            ["fuss"] = T["Alt-Kürzel greifen nicht, solange ein Eingabefeld den Fokus hat. Esc schließt."],
            ["schliessen"] = T["Schließen"],
            ["ansicht"] = T["Ansicht {0}: {1}"],
            ["keineAnsicht"] = T["Keine Ansicht {0}"],
            ["Strg"] = Tasten.Taste("Strg"),
            ["Alt"] = Tasten.Taste("Alt"),
            ["Umschalt"] = Tasten.Taste("Umschalt"),
        };
    }

    /// <summary>JSON nur mit den Befehlen, die der Benutzer ausführen darf (<paramref name="erlaubte"/>).</summary>
    public static string AlsJson(Befehlsregister register, IReadOnlyList<Befehl> erlaubte)
    {
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(erlaubte);
        return JsonSerializer.Serialize(new
        {
            suche = register.Suchfeld is { } s ? new { selektor = s.Selektor, kuerzel = s.Kuerzel.Select(k => k.ToString()) } : null,
            befehle = erlaubte.Where(b => b.Kuerzel is not null).Select(b => new { titel = b.Titel, ziel = b.Ziel, aktion = b.Aktion, kuerzel = b.Kuerzel!.ToString() }),
            nummern = erlaubte.Where(b => b.Nummer is not null).Select(b => new { nummer = b.Nummer, titel = b.Titel, ziel = b.Ziel, aktion = b.Aktion, tooltip = register.Tooltip(b.Ziel ?? "") }),
            zeilen = Kuerzeluebersicht.Zeilen(register, erlaubte),
            texte = Texte(),
        }, Json);
    }
}
