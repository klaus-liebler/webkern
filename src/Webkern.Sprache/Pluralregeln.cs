namespace Webkern.Sprache;

/// <summary>
/// Pluralregeln der bekannten Sprachen, wie gettext sie zählt (Index der Form in <c>msgstr[n]</c>). Fest hinterlegt statt aus der
/// Kopfzeile <c>Plural-Forms</c> berechnet, damit keine Formel aus einer Datei ausgewertet werden muss.
/// </summary>
public static class Pluralregeln
{
    /// <summary>Anzahl der Pluralformen einer Sprache (unbekannte Sprachen: zwei).</summary>
    public static int Anzahl(string sprache) => Sprachen.Finden(sprache)?.Pluralformen ?? 2;

    /// <summary>Kopfzeile <c>Plural-Forms</c> für PO-Dateien (nur zur Information für Bearbeitungsprogramme).</summary>
    public static string Kopfzeile(string sprache) => Basis(sprache) switch
    {
        "ar" => "nplurals=6; plural=(n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5);",
        "uk" => "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);",
        _ => "nplurals=2; plural=(n != 1);",
    };

    /// <summary>Index der Pluralform für die Anzahl <paramref name="n"/>.</summary>
    public static int Form(string sprache, long n)
    {
        n = Math.Abs(n);
        return Basis(sprache) switch
        {
            "ar" => n switch
            {
                0 => 0,
                1 => 1,
                2 => 2,
                _ when n % 100 is >= 3 and <= 10 => 3,
                _ when n % 100 >= 11 => 4,
                _ => 5,
            },
            "uk" => n % 10 == 1 && n % 100 != 11 ? 0
                : n % 10 is >= 2 and <= 4 && (n % 100 < 10 || n % 100 >= 20) ? 1
                : 2,
            _ => n == 1 ? 0 : 1,
        };
    }

    private static string Basis(string sprache) => Sprachen.Finden(sprache)?.Kuerzel ?? sprache;
}
