using System.Reflection;

using Microsoft.AspNetCore.Components;

namespace Webkern.Oberflaeche.Befehle;

/// <summary>
/// Für einen Test je System: Jede <c>@page</c>-Route hat einen Befehl oder ist bewusst ausgenommen (<see cref="BefehlsBauer.Ausnehmen"/>).
/// Routen mit Pflichtparametern (<c>personen/{id}</c>) sind Detailansichten und zählen nicht; optionale Parameter werden abgeschnitten.
/// </summary>
public static class Routenabdeckung
{
    /// <summary>Normalisierte Routen ohne Pflichtparameter aus den Komponenten der Assemblies.</summary>
    public static IReadOnlyList<string> Routen(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        return assemblies.SelectMany(a => a.GetTypes())
            .Where(t => typeof(IComponent).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetCustomAttributes<RouteAttribute>(inherit: false))
            .Select(r => OhneOptionaleParameter(r.Template))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Routen ohne Befehl und ohne Ausnahme; leer, wenn alles abgedeckt ist.</summary>
    public static IReadOnlyList<string> Fehlende(Befehlsregister register, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(register);
        var abgedeckt = register.Befehle.Select(b => b.Pfad).OfType<string>()
            .Concat(register.Ausnahmen.Select(a => a.Route))
            .ToHashSet(StringComparer.Ordinal);
        return Routen(assemblies).Where(r => !abgedeckt.Contains(r)).ToList();
    }

    /// <summary>Routen (ohne Ausnahme), für die kein Befehl mit Nummer existiert – jede Ansicht soll per Alt+Nummer erreichbar sein.</summary>
    public static IReadOnlyList<string> OhneNummer(Befehlsregister register, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(register);
        var nummeriert = register.Befehle.Where(b => b.Nummer is not null).Select(b => b.Pfad).OfType<string>()
            .Concat(register.Ausnahmen.Select(a => a.Route))
            .ToHashSet(StringComparer.Ordinal);
        return Routen(assemblies).Where(r => !nummeriert.Contains(r)).ToList();
    }

    /// <summary>Ausnahmen, deren Route es nicht (mehr) gibt – damit die Liste nicht veraltet.</summary>
    public static IReadOnlyList<string> VerwaisteAusnahmen(Befehlsregister register, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(register);
        var routen = Routen(assemblies).ToHashSet(StringComparer.Ordinal);
        return register.Ausnahmen.Select(a => a.Route).Where(r => !routen.Contains(r)).ToList();
    }

    private static string? OhneOptionaleParameter(string vorlage)
    {
        var teile = new List<string>();
        foreach (var teil in vorlage.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (teil.StartsWith('{'))
            {
                if (teil.Contains('?', StringComparison.Ordinal) || teil.StartsWith("{*", StringComparison.Ordinal) || teil.StartsWith("{**", StringComparison.Ordinal))
                {
                    break;
                }

                return null;
            }

            teile.Add(teil);
        }

        return Pfade.Normalisieren(string.Join('/', teile));
    }
}
