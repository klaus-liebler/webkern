using Microsoft.AspNetCore.Components;

namespace Webkern.Sicherheit;

/// <summary>
/// Aussehen der Anmeldeseiten aus der Anwendung: schlichtes Layout (ohne Navigation) und Kopf (Marke, Name der Einrichtung; bekommt den
/// Parameter <c>Titel</c>). Ohne Angabe rendern die Seiten nur ihren Inhalt mit einer Überschrift.
/// </summary>
public sealed class AnmeldeOberflaeche
{
    /// <summary>Layout der Anmeldeseiten (<see cref="LayoutComponentBase"/>), z. B. das leere Layout der Anwendung.</summary>
    public Type? Layout { get; init; }

    /// <summary>Kopf der Anmeldeseiten; Komponente mit dem Parameter <c>string Titel</c>.</summary>
    public Type? Kopf { get; init; }

    /// <summary>Baugruppe mit den Seiten des Bausteins – für Router (<c>AdditionalAssemblies</c>) und <c>MapRazorComponents</c>.</summary>
    public static System.Reflection.Assembly Seiten => typeof(AnmeldeOberflaeche).Assembly;
}

public static class AnmeldeOberflaecheRegistrierung
{
    /// <summary>Layout und Kopf der Anmeldeseiten festlegen.</summary>
    public static IServiceCollection AddAnmeldeOberflaeche<TLayout, TKopf>(this IServiceCollection dienste)
        where TLayout : LayoutComponentBase
        where TKopf : IComponent
        => dienste.AddSingleton(new AnmeldeOberflaeche { Layout = typeof(TLayout), Kopf = typeof(TKopf) });
}
