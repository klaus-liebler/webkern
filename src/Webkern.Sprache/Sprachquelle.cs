using System.Reflection;

namespace Webkern.Sprache;

/// <summary>
/// Assembly mit eingebetteten PO-Dateien (<c>Sprachen/xx.po</c>). Jeder webkern-Baustein und jedes System registriert seine Quellen;
/// kleinerer <see cref="Rang"/> gewinnt bei gleichem Schlüssel (System 0 vor webkern 100).
/// </summary>
public sealed record Sprachquelle(Assembly Assembly, int Rang = 0)
{
    public const int RangSystem = 0, RangWebkern = 100;
}
