using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.WebEncoders;

using Webkern.Sprache;

namespace Webkern.Oberflaeche.Sprache;

/// <summary>Merkmal: das System hat <see cref="SprachenErweiterungen.AddWebkernSprachen"/> aufgerufen.</summary>
public sealed class SprachenAktiv;

/// <summary>Mehrsprachige Oberfläche einbinden (Konzept: docs/mehrsprachigkeit/konzept.md).</summary>
public static class SprachenErweiterungen
{
    /// <summary>
    /// Registriert <see cref="Texte"/> (Singleton), <see cref="IStringLocalizerFactory"/> und die Optionen aus dem Abschnitt
    /// <c>Sprachen</c>. <paramref name="assemblies"/> sind die Assemblies des Systems mit eingebetteten PO-Dateien (Rang vor webkern).
    /// </summary>
    public static IServiceCollection AddWebkernSprachen(this IServiceCollection dienste, IConfiguration? konfiguration = null,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(dienste);
        var optionen = dienste.AddOptions<SprachOptionen>();
        if (konfiguration is not null)
        {
            optionen.Bind(konfiguration.GetSection("Sprachen"));
        }

        foreach (var a in assemblies)
        {
            dienste.AddSingleton(new Sprachquelle(a, Sprachquelle.RangSystem));
        }

        dienste.AddSprachquelle(typeof(SprachenErweiterungen).Assembly, Sprachquelle.RangWebkern);
        dienste.TryAddSingleton<SprachenAktiv>();
        // Übersetzte Texte (Umlaute, Arabisch, Kyrillisch) unverändert ausgeben statt als &#x…; – HTML-Sonderzeichen bleiben kodiert.
        dienste.AddWebEncoders(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
        dienste.RemoveAll<Texte>();
        dienste.AddSingleton(sp =>
        {
            var quellen = sp.GetServices<Sprachquelle>().OrderBy(q => q.Rang).Select(q => q.Assembly);
            var texte = new Texte(Sprachpakete.AusAssemblies(quellen));
            Texte.Aktuell = texte;
            return texte;
        });
        dienste.TryAddSingleton<IStringLocalizerFactory, WebkernStringLocalizerFactory>();
        dienste.TryAddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>));
        return dienste;
    }

    /// <summary>Weitere Assembly mit PO-Dateien (für webkern-Bausteine, Rang <see cref="Sprachquelle.RangWebkern"/>).</summary>
    public static IServiceCollection AddSprachquelle(this IServiceCollection dienste, Assembly assembly, int rang = Sprachquelle.RangWebkern)
    {
        ArgumentNullException.ThrowIfNull(dienste);
        if (!dienste.Any(d => d.ImplementationInstance is Sprachquelle q && q.Assembly == assembly))
        {
            dienste.AddSingleton(new Sprachquelle(assembly, rang));
        }

        return dienste;
    }

    /// <summary>
    /// Setzt je Anfrage Sprache und Formate (Konto, Cookie, Browser, Standard; WK-702) an Stelle von <c>UseRequestLocalization</c>.
    /// Nach <c>UseAuthentication</c> einsetzen, damit die Kontowahl greift. Meldet beim Start den Übersetzungsstand und protokolliert
    /// fehlende Übersetzungen einmal je Sprache und Text (WK-703).
    /// </summary>
    public static IApplicationBuilder UseWebkernSprachen(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var texte = app.ApplicationServices.GetRequiredService<Texte>();
        Texte.Aktuell = texte;
        var optionen = app.ApplicationServices.GetRequiredService<IOptions<SprachOptionen>>().Value;
        var log = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger("Webkern.Sprache");
        texte.Fehlend += (sprache, schluessel) => log.LogInformation("Übersetzung fehlt ({Sprache}): {Text}", sprache, schluessel.Replace('\u0004', '|'));
        foreach (var s in optionen.AngeboteneSprachen().Where(s => s.Kuerzel != Sprachen.Ausgangssprache && !s.IstPseudo))
        {
            var stand = texte.Pakete.Stand(s.Kuerzel);
            log.LogInformation("Sprache {Sprache}: {Uebersetzt} von {Gesamt} Texten übersetzt, davon {Maschinell} maschinell und ungeprüft",
                s.Kuerzel, stand.Uebersetzt, stand.Gesamt, stand.Maschinell);
        }

        return app.Use(async (http, weiter) =>
        {
            var sprache = await ErmittelnAsync(http, optionen);
            Kultur.Setzen(sprache, optionen.Formate);
            http.Features.Set<IRequestCultureFeature>(new RequestCultureFeature(
                new RequestCulture(System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture), null));
            await weiter(http);
        });
    }

    /// <summary>
    /// Endpunkte: <c>POST {pfad}</c> (Formular mit <c>sprache</c> und <c>zurueck</c>, Antiforgery) speichert die Wahl in Cookie und Konto
    /// und leitet zurück; <c>GET {pfad}/texte</c> liefert den Katalog der aktuellen Sprache als JSON für Oberflächen ohne Blazor.
    /// </summary>
    public static IEndpointRouteBuilder MapWebkernSprachen(this IEndpointRouteBuilder app, string pfad = "/webkern/sprache")
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapPost(pfad, async ([FromForm] string sprache, [FromForm] string? zurueck, HttpContext http, IOptions<SprachOptionen> optionen) =>
        {
            var o = optionen.Value;
            if (o.Angebotene(sprache) is { } gewaehlt)
            {
                http.Response.Cookies.Append(o.Cookie, gewaehlt.Kuerzel, new CookieOptions
                {
                    MaxAge = TimeSpan.FromDays(365),
                    HttpOnly = true,
                    IsEssential = true,          // technisch notwendig: die gewählte Sprache
                    SameSite = SameSiteMode.Lax,
                    Secure = http.Request.IsHttps,
                    Path = http.Request.PathBase.HasValue ? http.Request.PathBase.Value : "/",
                });
                if (http.User.Identity?.IsAuthenticated == true && http.RequestServices.GetService<ISprachwahl>() is { } wahl)
                {
                    await wahl.SpeichernAsync(http.User, gewaehlt.Kuerzel, http.RequestAborted);
                }
            }

            return Results.LocalRedirect(Zurueck(zurueck));
        });
        app.MapGet($"{pfad.TrimEnd('/')}/texte", (Texte texte) =>
        {
            var sprache = Texte.Sprache;
            var katalog = texte.Pakete.Katalog(sprache.Kuerzel);
            return Results.Json(new
            {
                sprache = sprache.Kuerzel,
                richtung = sprache.Richtung,
                texte = katalog?.Alle().ToDictionary(e => e.Key, e => e.Value) ?? [],
            }, JsonSerializerOptions.Web);
        });
        return app;
    }

    /// <summary>Rückweg nur innerhalb der Anwendung (relativ zur Basisadresse).</summary>
    internal static string Zurueck(string? zurueck) =>
        "~/" + (zurueck ?? "").Replace('\\', '/').TrimStart('/');

    /// <summary>Konto, Cookie, Browser, Standard – jeweils nur unter den angebotenen Sprachen.</summary>
    internal static async ValueTask<Sprachinfo> ErmittelnAsync(HttpContext http, SprachOptionen optionen)
    {
        if (http.User.Identity?.IsAuthenticated == true && http.RequestServices.GetService<ISprachwahl>() is { } wahl
            && optionen.Angebotene(await wahl.LesenAsync(http.User, http.RequestAborted)) is { } konto)
        {
            return konto;
        }

        if (optionen.Angebotene(http.Request.Cookies[optionen.Cookie]) is { } cookie)
        {
            return cookie;
        }

        foreach (var s in http.Request.GetTypedHeaders().AcceptLanguage.OrderByDescending(a => a.Quality ?? 1))
        {
            if (optionen.Angebotene(s.Value.Value) is { } browser && !browser.IstPseudo)
            {
                return browser;
            }
        }

        return optionen.Angebotene(optionen.Standard) ?? Sprachen.Deutsch;
    }
}
