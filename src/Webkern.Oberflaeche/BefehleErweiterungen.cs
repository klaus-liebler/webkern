using Microsoft.Extensions.DependencyInjection;

using Webkern.Oberflaeche.Befehle;
using Webkern.Oberflaeche.Suche;

namespace Webkern.Oberflaeche;

public static class BefehleErweiterungen
{
    /// <summary>
    /// Registriert die Befehle des Systems: <see cref="Befehlsregister"/> (Singleton) und <see cref="BefehlsSuche"/> (Scoped).
    /// Ein fehlerhaftes Register (doppeltes Kürzel, Befehl ohne Ziel) fällt hier sofort beim Start auf.
    /// </summary>
    public static IServiceCollection AddBefehle(this IServiceCollection dienste, Action<BefehlsBauer> befehle)
    {
        ArgumentNullException.ThrowIfNull(dienste);
        dienste.AddSingleton(Befehlsregister.Erstellen(befehle));
        dienste.AddScoped<BefehlsSuche>();
        return dienste;
    }
}
