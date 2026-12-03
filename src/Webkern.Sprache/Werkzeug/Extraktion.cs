using System.Text;
using System.Text.RegularExpressions;

namespace Webkern.Sprache.Werkzeug;

/// <summary>Ein im Code gefundener Text: Schlüssel (Kontext, Text, Mehrzahl), Fundstelle und Bedeutung der Platzhalter.</summary>
public sealed record Fundtext(string Kontext, string Text, string? Mehrzahl, string Fundstelle, IReadOnlyList<string> Hinweise)
{
    public string Schluessel => Katalog.Schluessel(Kontext, Text);
}

/// <summary>Stelle, an der ein Text nicht nachgeschlagen werden kann (interpolierter String, Variable statt Literal).</summary>
public sealed record Extraktionsfehler(string Fundstelle, string Meldung);

/// <summary>
/// Liest übersetzbare Texte aus <c>.razor</c>- und <c>.cs</c>-Dateien (Konzept Abschnitt 5). Erkannt werden:
/// <list type="bullet">
/// <item><c>T["…"]</c>, <c>T.Kontext("k", "…")</c>, <c>T.Plural(n, "…", "…")</c>, <c>T.PluralKontext("k", n, "…", "…")</c>,
/// <c>T.Ansprache(du, "Sie-Text", "Du-Text")</c>, <c>Texte.N("…")</c>;</item>
/// <item>ein Kommentar <c>// T["…"]</c> oder <c>@* T["…"] *@</c> (für Konstanten);</item>
/// <item>in Dateien mit Befehlsregister (<c>AddBefehle</c>, <c>BefehlsBauer</c>): Titel, Bereiche, Stichwörter (Kontext
/// „Stichwörter“), Beschreibungen und Kürzelhinweise.</item>
/// </list>
/// Die Texte-Instanz heißt überall <c>T</c> (Razor: <c>@inject Texte T</c>; C#: Feld, Parameter oder <c>Texte T =&gt; Texte.Aktuell</c>).
/// </summary>
public static partial class Extraktion
{
    public const string KontextStichwoerter = "Stichwörter";

    /// <summary>Weitere Quellordner eines Projekts: je Zeile ein Pfad relativ zum Projektordner, <c>#</c> leitet Kommentare ein.</summary>
    public const string Quellen = "quellen.txt";

    /// <summary>
    /// Alle Texte eines Projektordners (ohne <c>bin</c>, <c>obj</c>, <c>Sprachen</c>, <c>wwwroot</c>), sortiert nach Datei und Zeile;
    /// dazu die Ordner aus <c>Sprachen/quellen.txt</c> (z. B. die Anwendungsschicht mit Menü- und Befehlstexten).
    /// </summary>
    public static (IReadOnlyList<Fundtext> Texte, IReadOnlyList<Extraktionsfehler> Fehler) Ordner(string ordner)
    {
        var texte = new List<Fundtext>();
        var fehler = new List<Extraktionsfehler>();
        foreach (var datei in Dateien(ordner).Concat(WeitereQuellen(ordner).SelectMany(Dateien)))
        {
            var relativ = Path.GetRelativePath(ordner, datei).Replace('\\', '/');
            var (t, f) = Datei(File.ReadAllText(datei), relativ);
            texte.AddRange(t);
            fehler.AddRange(f);
        }

        return (texte, fehler);
    }

    /// <summary>Ordner aus <c>Sprachen/quellen.txt</c>, als volle Pfade.</summary>
    public static IEnumerable<string> WeitereQuellen(string ordner)
    {
        var liste = Path.Combine(ordner, "Sprachen", Quellen);
        if (!File.Exists(liste))
        {
            return [];
        }

        return File.ReadAllLines(liste)
            .Select(z => z.Split('#')[0].Trim())
            .Where(z => z.Length > 0)
            .Select(z => Path.GetFullPath(Path.Combine(ordner, z)))
            .Where(Directory.Exists)
            .ToList();
    }

    /// <summary>Quelldateien eines Projektordners in fester Reihenfolge.</summary>
    public static IEnumerable<string> Dateien(string ordner) =>
        Directory.EnumerateFiles(ordner, "*.*", SearchOption.AllDirectories)
            .Where(d => d.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || d.EndsWith(".razor", StringComparison.OrdinalIgnoreCase))
            .Where(d => !Path.GetRelativePath(ordner, d).Replace('\\', '/').Split('/').Any(t => t is "bin" or "obj" or "Sprachen" or "wwwroot" or "Migrations"))
            .Order(StringComparer.Ordinal);

    /// <summary>Texte einer Datei.</summary>
    public static (IReadOnlyList<Fundtext> Texte, IReadOnlyList<Extraktionsfehler> Fehler) Datei(string inhalt, string name)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var texte = new List<Fundtext>();
        var fehler = new List<Extraktionsfehler>();
        var befehle = inhalt.Contains("AddBefehle(", StringComparison.Ordinal) || inhalt.Contains("BefehlsBauer", StringComparison.Ordinal);
        inhalt = DokuOhneInhalt(inhalt);

        foreach (Match m in Kopf().Matches(inhalt))
        {
            var stelle = $"{name}:{Zeile(inhalt, m.Index)}";
            var art = m.Groups["art"].Value;
            if (art.Length == 0 && m.Groups["kommentar"].Success)
            {
                if (Literal(m.Groups["kommentar"].Value) is { } k)
                {
                    texte.Add(new("", k, null, stelle, []));
                }

                continue;
            }

            var befehlsart = m.Groups["befehl"].Value;
            if (befehlsart.Length > 0 && !befehle)
            {
                continue;
            }

            var schliessend = m.Value.EndsWith('[') ? ']' : ')';
            var args = Argumente(inhalt, m.Index + m.Length, schliessend);
            string? A(int i) => i < args.Count ? Literal(args[i]) : null;
            string? Benannt(string name) => args.Select(a => a.Trim()).Where(a => a.StartsWith(name + ":", StringComparison.Ordinal))
                .Select(a => Literal(a[(name.Length + 1)..])).FirstOrDefault();
            IReadOnlyList<string> Werte(int ab, bool anzahlAlsNull = false, int anzahl = -1)
            {
                var h = new List<string>();
                if (anzahlAlsNull && args.Count <= ab && anzahl >= 0)
                {
                    h.Add($"{{0}} = {args[anzahl].Trim()}");
                }

                for (var i = ab; i < args.Count; i++)
                {
                    h.Add($"{{{i - ab}}} = {args[i].Trim()}");
                }

                return h;
            }

            void Pflicht(string? wert, int index, string was)
            {
                if (wert is null)
                {
                    var roh = index < args.Count ? args[index].Trim() : "";
                    fehler.Add(new(stelle, roh.StartsWith('$')
                        ? $"{was}: interpolierter String lässt sich nicht nachschlagen; Platzhalter {{0}} verwenden ({roh})"
                        : $"{was}: kein Literal ({roh}); Text mit Texte.N(\"…\") oder // T[\"…\"] markieren"));
                }
            }

            switch (befehlsart.Length > 0 ? befehlsart : art)
            {
                case "[":
                    if (A(0) is { } t)
                    {
                        texte.Add(new("", t, null, stelle, Werte(1)));
                    }
                    else if (!Ausgenommen(args))
                    {
                        Pflicht(null, 0, "T[…]");
                    }

                    break;
                case "Kontext":
                    Pflicht(A(0), 0, "Kontext");
                    Pflicht(A(1), 1, "T.Kontext");
                    if (A(0) is { } k && A(1) is { } kt)
                    {
                        texte.Add(new(k, kt, null, stelle, Werte(2)));
                    }

                    break;
                case "Plural":
                    Pflicht(A(1), 1, "T.Plural");
                    Pflicht(A(2), 2, "T.Plural");
                    if (A(1) is { } e && A(2) is { } p)
                    {
                        texte.Add(new("", e, p, stelle, Werte(3, true, 0)));
                    }

                    break;
                case "PluralKontext":
                    Pflicht(A(0), 0, "Kontext");
                    if (A(0) is { } pk && A(2) is { } pe && A(3) is { } pm)
                    {
                        texte.Add(new(pk, pe, pm, stelle, Werte(4, true, 1)));
                    }
                    else
                    {
                        Pflicht(null, 2, "T.PluralKontext");
                    }

                    break;
                case "Ansprache":
                    var sie = Benannt("sie") ?? A(1);
                    var du = Benannt("du") ?? A(2);
                    Pflicht(sie, 1, "T.Ansprache (Sie)");
                    Pflicht(du, 2, "T.Ansprache (Du)");
                    var w = Werte(3);
                    if (sie is not null)
                    {
                        texte.Add(new("", sie, null, stelle, w));
                    }

                    if (du is not null)
                    {
                        texte.Add(new("", du, null, stelle, w));
                    }

                    break;
                case "N" when args.Count >= 2:
                    Pflicht(A(0), 0, "Kontext");
                    Pflicht(A(1), 1, "Texte.N");
                    if (A(0) is { } nk && A(1) is { } nt)
                    {
                        texte.Add(new(nk, nt, null, stelle, nk == KontextStichwoerter
                            ? ["Suchwörter, durch Leerzeichen getrennt; Synonyme sind willkommen"] : []));
                    }

                    break;
                case "N":
                    Pflicht(A(0), 0, "Texte.N");
                    if (A(0) is { } n)
                    {
                        texte.Add(new("", n, null, stelle, []));
                    }

                    break;
                case "Ansicht" or "Formular" or "Aktion":
                    if (A(0) is { } titel)
                    {
                        texte.Add(new("", titel, null, stelle, []));
                    }

                    if ((Benannt("stichwoerter") ?? (args.Count > 2 && !args[2].Contains(':', StringComparison.Ordinal) ? A(2) : null)) is { Length: > 0 } sw)
                    {
                        texte.Add(new(KontextStichwoerter, sw, null, stelle, ["Suchwörter, durch Leerzeichen getrennt; Synonyme sind willkommen"]));
                    }

                    if (Benannt("bereich") is { Length: > 0 } b)
                    {
                        texte.Add(new("", b, null, stelle, []));
                    }

                    if (Benannt("beschreibung") is { Length: > 0 } be)
                    {
                        texte.Add(new("", be, null, stelle, []));
                    }

                    break;
                case "Bereich":
                    if (A(0) is { } bereich)
                    {
                        texte.Add(new("", bereich, null, stelle, []));
                    }

                    break;
                case "Hinweis":
                    if (A(1) is { } hinweis)
                    {
                        texte.Add(new("", hinweis, null, stelle, []));
                    }

                    break;
            }
        }

        return (texte, fehler);
    }

    // XML-Dokukommentare (///) enthalten Beispiele, keine Texte: durch Leerzeichen ersetzen (Zeilennummern bleiben).
    private static string DokuOhneInhalt(string inhalt) =>
        DokuZeile().Replace(inhalt, m => new string(' ', m.Length));

    [GeneratedRegex(@"///[^
]*")]
    private static partial Regex DokuZeile();

    // T[Konstante] und T[variable] sind erlaubt, wenn die Konstante anderswo markiert ist; gemeldet werden nur interpolierte Strings.
    private static bool Ausgenommen(IReadOnlyList<string> args) => args.Count > 0 && !args[0].TrimStart().StartsWith('$');

    private static int Zeile(string inhalt, int index)
    {
        var zeile = 1;
        for (var i = 0; i < index; i++)
        {
            if (inhalt[i] == '\n')
            {
                zeile++;
            }
        }

        return zeile;
    }

    /// <summary>Argumente bis zur schließenden Klammer, an Kommas der obersten Ebene getrennt (Strings und Klammern beachtet).</summary>
    internal static List<string> Argumente(string s, int start, char schliessend)
    {
        var args = new List<string>();
        var sb = new StringBuilder();
        var tiefe = 0;
        for (var i = start; i < s.Length; i++)
        {
            var c = s[i];
            if (c == '"')
            {
                var ende = StringEnde(s, i);
                sb.Append(s, i, ende - i + 1);
                i = ende;
                continue;
            }

            if (c == '\'' && i + 2 < s.Length)
            {
                var ende = s.IndexOf('\'', i + (s[i + 1] == '\\' ? 3 : 2));
                if (ende > i && ende - i <= 8)
                {
                    sb.Append(s, i, ende - i + 1);
                    i = ende;
                    continue;
                }
            }

            if (c is '(' or '[' or '{')
            {
                tiefe++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (tiefe == 0)
                {
                    // schließende Klammer des Aufrufs (']' bzw. ')'); andere Klammern auf oberster Ebene beenden ebenfalls
                    _ = schliessend;
                    if (sb.ToString().Trim().Length > 0 || args.Count > 0)
                    {
                        args.Add(sb.ToString());
                    }

                    return args;
                }

                tiefe--;
            }
            else if (c == ',' && tiefe == 0)
            {
                args.Add(sb.ToString());
                sb.Clear();
                continue;
            }

            sb.Append(c);
        }

        return args;
    }

    private static int StringEnde(string s, int anfang)
    {
        // verbatim (@"…"), interpoliert ($"…", $@"…") und normal; bei interpolierten Strings Klammern ignorieren genügt hier
        var verbatim = anfang > 0 && s[anfang - 1] == '@';
        for (var i = anfang + 1; i < s.Length; i++)
        {
            if (!verbatim && s[i] == '\\')
            {
                i++;
                continue;
            }

            if (s[i] == '"')
            {
                if (verbatim && i + 1 < s.Length && s[i + 1] == '"')
                {
                    i++;
                    continue;
                }

                return i;
            }
        }

        return s.Length - 1;
    }

    /// <summary>Wert eines C#-String-Literals (<c>"…"</c> mit Escapes) oder <c>null</c>, wenn das Argument kein reines Literal ist.</summary>
    internal static string? Literal(string argument)
    {
        var a = argument.Trim();
        if (a.Length < 2 || a[0] != '"' || a[^1] != '"' || StringEnde(a, 0) != a.Length - 1)
        {
            return null;
        }

        var sb = new StringBuilder();
        for (var i = 1; i < a.Length - 1; i++)
        {
            var c = a[i];
            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            i++;
            switch (a[i])
            {
                case 'n': sb.Append('\n'); break;
                case 't': sb.Append('\t'); break;
                case 'r': sb.Append('\r'); break;
                case '0': sb.Append('\0'); break;
                case 'u':
                    sb.Append((char)Convert.ToInt32(a.Substring(i + 1, 4), 16));
                    i += 4;
                    break;
                default: sb.Append(a[i]); break;
            }
        }

        return sb.ToString();
    }

    [GeneratedRegex("""(?<![\w.])(?:T(?:(?<art>\[)|\.(?<art>Kontext|Plural|PluralKontext|Ansprache)\()|(?:Webkern\.Sprache\.)?Texte\.(?<art>N)\()|\.(?<befehl>Ansicht|Formular|Aktion|Bereich|Hinweis)\((?=\s*")|(?://|@\*)\s*T\[(?<kommentar>"(?:[^"\\]|\\.)*")\]""")]
    private static partial Regex Kopf();
}
