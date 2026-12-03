using System.Text;
using System.Text.RegularExpressions;

using Webkern.Sprache;
using Webkern.Sprache.Werkzeug;

// texte – Übersetzungen eines Projekts pflegen (Konzept: docs/mehrsprachigkeit/konzept.md, Abschnitt 5)
Console.OutputEncoding = Encoding.UTF8;
string[] standardSprachen = ["en", "es", "ar", "uk"];

if (args.Length < 2)
{
    Console.WriteLine("""
        texte <befehl> <projektordner> [optionen]

          extrahieren <ordner> [--sprachen en,es,ar,uk]   Texte aus dem Code lesen, Sprachen/texte.pot schreiben, PO-Dateien abgleichen
          pruefen     <ordner> [--sprachen …] [--fehlend-erlaubt]   Abdeckung, Platzhalter, Plural, HTML; Rückgabe 1 bei Fehlern
          stand       <ordner> [--sprachen …]             übersetzt / maschinell / fehlend je Sprache
          offen       <ordner> <sprache> <datei.tsv> [--alle]   noch nicht übersetzte Texte als Tabelle ausgeben
          einspielen  <ordner> <sprache> <datei.tsv> [--geprueft]   Übersetzungen aus einer Tabelle übernehmen (sonst Vermerk „maschinell“)
          literale    <ordner>                            Texte in .razor-Dateien ohne T[…] auflisten (Hilfe beim Umstellen)
        """);
    return 2;
}

var befehl = args[0];
var ordner = Path.GetFullPath(args[1]);
var sprachen = Option("--sprachen")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? standardSprachen;
var sprachordner = Path.Combine(ordner, "Sprachen");

switch (befehl)
{
    case "extrahieren":
    {
        var (texte, fehler) = Extraktion.Ordner(ordner);
        foreach (var f in fehler)
        {
            Console.Error.WriteLine($"FEHLER {f.Fundstelle}: {f.Meldung}");
        }

        var vorlage = Abgleich.VorlageErstellen(texte);
        if (vorlage.Eintraege.Count == 0)
        {
            Console.WriteLine("Keine Texte gefunden.");
            return fehler.Count > 0 ? 1 : 0;
        }

        Melden(Abgleich.Schreiben(Path.Combine(sprachordner, Abgleich.Vorlage), vorlage), Abgleich.Vorlage, vorlage.Eintraege.Count);
        foreach (var s in sprachen)
        {
            var pfad = Path.Combine(sprachordner, $"{s}.po");
            var bisher = File.Exists(pfad) ? PoDatei.Lesen(File.ReadAllText(pfad)) : null;
            var neu = Abgleich.Abgleichen(vorlage, bisher, s);
            Melden(Abgleich.Schreiben(pfad, neu), $"{s}.po", neu.Eintraege.Count(e => !e.Veraltet));
        }

        return fehler.Count > 0 ? 1 : 0;
    }

    case "pruefen":
    {
        var befunde = Pruefung.Projekt(ordner, sprachen, !args.Contains("--fehlend-erlaubt"));
        foreach (var b in befunde)
        {
            (b.Fehler ? Console.Error : Console.Out).WriteLine(b);
        }

        var anzahl = befunde.Count(b => b.Fehler);
        Console.WriteLine(anzahl == 0 ? "Keine Fehler." : $"{anzahl} Fehler.");
        return anzahl == 0 ? 0 : 1;
    }

    case "stand":
    {
        var pakete = new Sprachpakete(sprachen.Where(s => File.Exists(Path.Combine(sprachordner, $"{s}.po")))
            .Select(s => (s, PoDatei.Lesen(File.ReadAllText(Path.Combine(sprachordner, $"{s}.po"))))));
        Console.WriteLine("Sprache  Texte  übersetzt  maschinell  geprüft  fehlend");
        foreach (var s in sprachen)
        {
            var st = pakete.Stand(s);
            Console.WriteLine($"{s,-8} {st.Gesamt,5}  {st.Uebersetzt,9}  {st.Maschinell,10}  {st.Geprueft,7}  {st.Gesamt - st.Uebersetzt,7}");
        }

        return 0;
    }

    case "offen" when args.Length >= 4:
    {
        var po = PoDatei.Lesen(File.ReadAllText(Path.Combine(sprachordner, $"{args[2]}.po")));
        File.WriteAllText(args[3], Tabelle.Offen(po, args.Contains("--alle")), new UTF8Encoding(false));
        Console.WriteLine($"{File.ReadAllLines(args[3]).Length - 1} Einträge nach {args[3]}");
        return 0;
    }

    case "einspielen" when args.Length >= 4:
    {
        var pfad = Path.Combine(sprachordner, $"{args[2]}.po");
        var po = PoDatei.Lesen(File.ReadAllText(pfad));
        var (anzahl, unbekannt) = Tabelle.Einspielen(po, File.ReadAllText(args[3]), maschinell: !args.Contains("--geprueft"));
        Abgleich.Schreiben(pfad, po);
        Console.WriteLine($"{anzahl} Übersetzungen übernommen in {args[2]}.po.");
        foreach (var u in unbekannt)
        {
            Console.Error.WriteLine($"unbekannt (nicht im Code): {u}");
        }

        return unbekannt.Count > 0 ? 1 : 0;
    }

    case "literale":
    {
        var anzahl = 0;
        foreach (var datei in Extraktion.Dateien(ordner).Where(d => d.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var (zeile, text) in Literale.Finden(File.ReadAllText(datei)))
            {
                Console.WriteLine($"{Path.GetRelativePath(ordner, datei).Replace('\\', '/')}:{zeile}: {text}");
                anzahl++;
            }
        }

        Console.WriteLine($"{anzahl} Stellen.");
        return 0;
    }

    default:
        Console.Error.WriteLine($"Unbekannter Befehl „{befehl}“ oder Angaben fehlen.");
        return 2;
}

string? Option(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static void Melden(bool geaendert, string datei, int anzahl) =>
    Console.WriteLine($"{datei}: {anzahl} Einträge{(geaendert ? " (geschrieben)" : " (unverändert)")}");

/// <summary>Grobe Suche nach Text in Razor-Markup, der nicht über T[…] läuft (Textknoten und Textattribute außerhalb von @code).</summary>
internal static partial class Literale
{
    public static IEnumerable<(int Zeile, string Text)> Finden(string inhalt)
    {
        var zeilen = inhalt.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var imCode = false;
        var tiefe = 0;
        var imKommentar = false;
        for (var i = 0; i < zeilen.Length; i++)
        {
            var z = zeilen[i];
            if (!imCode && z.TrimStart().StartsWith("@code", StringComparison.Ordinal))
            {
                imCode = true;
                tiefe = 0;
            }

            if (imCode)
            {
                tiefe += z.Count(c => c == '{') - z.Count(c => c == '}');
                if (tiefe <= 0 && z.Contains('}', StringComparison.Ordinal))
                {
                    imCode = false;
                }

                continue;
            }

            var getrimmt = z.TrimStart();
            if (getrimmt.StartsWith('@') && System.Text.RegularExpressions.Regex.IsMatch(getrimmt, @"^@(inject|using|attribute|page|layout|inherits|implements|rendermode|namespace|typeparam)"))
            {
                continue;
            }

            if (z.Contains("@*", StringComparison.Ordinal))
            {
                imKommentar = !z.Contains("*@", StringComparison.Ordinal);
                continue;
            }

            if (imKommentar)
            {
                imKommentar = !z.Contains("*@", StringComparison.Ordinal);
                continue;
            }

            foreach (Match m in Knoten().Matches(z))
            {
                var t = m.Groups["t"].Value.Trim();
                if (Buchstaben().IsMatch(t) && !t.StartsWith('@') && !t.Contains("T[", StringComparison.Ordinal) && !Code().IsMatch(t))
                {
                    yield return (i + 1, t);
                }
            }

            foreach (Match m in Attribut().Matches(z))
            {
                var t = m.Groups["t"].Value;
                if (Buchstaben().IsMatch(t) && !t.StartsWith('@'))
                {
                    yield return (i + 1, $"{m.Groups["a"].Value}=\"{t}\"");
                }
            }
        }
    }

    [GeneratedRegex(@">(?<t>[^<>]*?)(?=<|$)")]
    private static partial Regex Knoten();

    [GeneratedRegex(@"\b(?<a>title|placeholder|aria-label|alt|label|Text|Title|Placeholder|Label|EmptyText|data-why)=""(?<t>[^""@]*)""")]
    private static partial Regex Attribut();

    [GeneratedRegex(@"=>|!=|==|\)\)|&&|\|\||\.ToString\(")]
    private static partial Regex Code();

    [GeneratedRegex(@"\p{L}{2,}")]
    private static partial Regex Buchstaben();
}
