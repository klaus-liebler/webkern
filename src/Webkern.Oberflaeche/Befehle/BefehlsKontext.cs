using System.Security.Claims;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Gegeben an <see cref="Befehl.Pruefung"/>: angemeldeter Benutzer und die Dienste des aktuellen Bereichs (Anfrage oder Blazor-Verbindung).
/// Teure Werte (z. B. eigene Rollen aus der Datenbank) holt <see cref="EinmalAsync{T}"/> nur einmal je Filterlauf.
/// </summary>
public sealed class BefehlsKontext(ClaimsPrincipal benutzer, IServiceProvider dienste)
{
    private readonly Dictionary<string, object?> zwischenspeicher = new(StringComparer.Ordinal);

    public ClaimsPrincipal Benutzer { get; } = benutzer;

    public IServiceProvider Dienste { get; } = dienste;

    public bool Angemeldet => Benutzer.Identity?.IsAuthenticated == true;

    public async ValueTask<T> EinmalAsync<T>(string schluessel, Func<ValueTask<T>> laden)
    {
        ArgumentNullException.ThrowIfNull(laden);
        if (zwischenspeicher.TryGetValue(schluessel, out var wert))
        {
            return (T)wert!;
        }

        var neu = await laden();
        zwischenspeicher[schluessel] = neu;
        return neu;
    }
}
