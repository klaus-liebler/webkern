using System.Security.Claims;

namespace Webkern.Oberflaeche.Sprache;

/// <summary>
/// Ablage der Sprachwahl am Konto (WK-702), vom System umgesetzt (Konto, Person). Ohne Registrierung gilt nur das Cookie.
/// Wo das System eine bevorzugte Korrespondenzsprache führt, liefert <see cref="LesenAsync"/> sie als Vorschlag, solange keine
/// Oberflächensprache gespeichert ist.
/// </summary>
public interface ISprachwahl
{
    /// <summary>Gespeicherte Sprache des angemeldeten Benutzers (Kürzel) oder <c>null</c>.</summary>
    ValueTask<string?> LesenAsync(ClaimsPrincipal benutzer, CancellationToken abbruch = default);

    /// <summary>Wahl des angemeldeten Benutzers speichern.</summary>
    ValueTask SpeichernAsync(ClaimsPrincipal benutzer, string sprache, CancellationToken abbruch = default);
}
