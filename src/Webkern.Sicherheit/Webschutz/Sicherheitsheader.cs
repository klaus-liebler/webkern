using System.Threading.RateLimiting;

namespace Webkern.Sicherheit;

/// <summary>
/// Einstellungen des Webschutzes einer Anwendung: öffentliche Pfade (Rate-Limit je IP), Pfade ohne Cache, Ergänzungen der
/// Content-Security-Policy und der Permissions-Policy. Rate-Limit je Minute aus <c>Sicherheit:RateLimitProMinute</c> (Standard 60).
/// </summary>
public sealed class WebschutzOptionen
{
    /// <summary>Ohne Anmeldung erreichbar: hier greift das Rate-Limit je Pfad und IP-Adresse.</summary>
    public IList<string> OeffentlichePfade { get; } = ["/anmelden", "/zugang"];

    /// <summary>Seiten mit Personendaten: nie im Browser- oder Proxy-Cache ablegen (<c>Cache-Control: no-store</c>).</summary>
    public IList<string> OhneCache { get; } = [];

    /// <summary>
    /// Direktiven der Content-Security-Policy außer <c>script-src</c> (die enthält immer nur 'self' und den Hash der Import-Map).
    /// Eine Anwendung ändert einzelne Einträge, z. B. <c>Csp["img-src"] += " https://tile.openstreetmap.org"</c>.
    /// </summary>
    public IDictionary<string, string> Csp { get; } = new OrderedDictionary<string, string>
    {
        ["default-src"] = "'self'",
        ["style-src"] = "'self' 'unsafe-inline'",
        ["style-src-elem"] = "'self'",
        ["style-src-attr"] = "'unsafe-inline'",
        ["img-src"] = "'self' data: blob:",
        ["font-src"] = "'self' data:",
        ["connect-src"] = "'self' ws: wss:",
        ["worker-src"] = "'self'",
        ["manifest-src"] = "'self'",
        ["frame-ancestors"] = "'none'",
        ["base-uri"] = "'self'",
        ["form-action"] = "'self'",
        ["object-src"] = "'none'",
    };

    /// <summary>Permissions-Policy; Standard: Kamera, Mikrofon, Ort, Zahlung und USB aus.</summary>
    public string PermissionsPolicy { get; set; } = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

    /// <summary>Systemeigene Header je Anfrage (z. B. CORS für eine eingebettete Web-Komponente); läuft nach den Standardheadern.</summary>
    public Action<HttpContext, IHeaderDictionary>? Ergaenzen { get; set; }
}

/// <summary>
/// Sicherheitsheader (OWASP Secure Headers) und Rate-Limits für die öffentlich erreichbaren Pfade (WK-202, WK-203).
/// Registrierung: <c>AddWebschutz</c>, Pipeline: <c>UseSicherheitsheader</c> und <c>UseRateLimiter</c>.
/// </summary>
public static class Sicherheitsheader
{
    private static readonly WebschutzOptionen Standard = new();

    /// <summary>
    /// Content-Security-Policy ohne 'unsafe-inline' für Skripte: nur eigene Dateien plus der SHA-256-Hash der Import-Map, die Blazor
    /// inline ausgibt. Style-Elemente nur aus eigenen Dateien; Style-Attribute bleiben erlaubt (style-src-attr), weil Blazor und Radzen
    /// Stile über setAttribute setzen – ohne Skriptausführung ist das unkritisch. 'unsafe-inline' in style-src gilt nur für alte Browser,
    /// die style-src-elem/-attr nicht kennen.
    /// </summary>
    public static string Csp(string? importMapHash, WebschutzOptionen? optionen = null)
    {
        var direktiven = (optionen ?? Standard).Csp;
        var skripte = $"script-src 'self'{(importMapHash is null ? "" : $" 'sha256-{importMapHash}'")}";
        return string.Join("; ", direktiven.Take(1).Select(d => $"{d.Key} {d.Value}")
            .Append(skripte)
            .Concat(direktiven.Skip(1).Where(d => d.Key != "script-src").Select(d => $"{d.Key} {d.Value}")));
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, string> Hashes = new();

    /// <summary>SHA-256 (Base64) des Inhalts der Import-Map, wie <c>&lt;ImportMap /&gt;</c> ihn ausgibt – mit LF-Zeilenenden, weil der
    /// HTML-Parser CRLF vor der Hash-Prüfung zu LF normalisiert.</summary>
    public static string? ImportMapHash(HttpContext kontext)
    {
        ArgumentNullException.ThrowIfNull(kontext);
        var definition = kontext.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Components.ImportMapDefinition>();
        return definition is null
            ? null
            : Hashes.GetValue(definition, d => HashVon(((Microsoft.AspNetCore.Components.ImportMapDefinition)d).ToString()));
    }

    /// <summary>CSP-Hash eines Inline-Skripts (Zeilenenden wie im Browser normalisiert).</summary>
    public static string HashVon(string inhalt)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var normalisiert = inhalt.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalisiert)));
    }

    /// <summary>Webschutz registrieren: Einstellungen (<paramref name="einrichten"/>) und Rate-Limits je Pfad und IP.</summary>
    public static IServiceCollection AddWebschutz(this IServiceCollection dienste, IConfiguration konfiguration, Action<WebschutzOptionen>? einrichten = null)
    {
        var optionen = new WebschutzOptionen();
        einrichten?.Invoke(optionen);
        dienste.AddSingleton(optionen);
        var proMinute = konfiguration.GetValue("Sicherheit:RateLimitProMinute", 60);
        var pfade = optionen.OeffentlichePfade.ToArray();
        return dienste.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (k, _) =>
            {
                k.HttpContext.Response.Headers.RetryAfter = "60";
                return ValueTask.CompletedTask;
            };
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(k =>
            {
                var pfad = pfade.FirstOrDefault(p => k.Request.Path.StartsWithSegments(p));
                return pfad is null
                    ? RateLimitPartition.GetNoLimiter("frei")
                    : RateLimitPartition.GetFixedWindowLimiter($"{pfad}|{k.Connection.RemoteIpAddress}", _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = proMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });
        });
    }

    /// <summary>Sicherheitsheader an jede Antwort (Einstellungen aus <see cref="AddWebschutz"/>, sonst Standard).</summary>
    public static IApplicationBuilder UseSicherheitsheader(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var optionen = app.ApplicationServices.GetService<WebschutzOptionen>() ?? Standard;
        return app.Use(async (kontext, weiter) =>
        {
            kontext.Response.OnStarting(() =>
            {
                var h = kontext.Response.Headers;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "DENY";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = optionen.PermissionsPolicy;
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h["Content-Security-Policy"] = Csp(ImportMapHash(kontext), optionen);
                if (optionen.OhneCache.Any(p => kontext.Request.Path.StartsWithSegments(p)))
                {
                    h["Cache-Control"] = "no-store";
                }

                optionen.Ergaenzen?.Invoke(kontext, h);
                return Task.CompletedTask;
            });
            await weiter();
        });
    }
}
