using System.Text.RegularExpressions;

namespace Webkern.Sprache.Werkzeug;

/// <summary>Ein Befund der Prüfung; <see cref="Fehler"/> lassen den Abdeckungstest scheitern, Hinweise nicht.</summary>
public sealed record Befund(bool Fehler, string Sprache, string Meldung)
{
    public override string ToString() => $"{(Fehler ? "FEHLER" : "Hinweis")} [{(Sprache.Length == 0 ? "–" : Sprache)}] {Meldung}";
}

/// <summary>
/// Prüft die Übersetzungen eines Projekts gegen den Code (WK-703, WK-707): Vorlage aktuell, jeder Text in jeder Sprache übersetzt,
/// Platzhalter und Pluralformen stimmig, kein HTML in Übersetzungen, keine interpolierten Strings. Für den Abdeckungstest der Systeme:
/// <code>Pruefung.Projekt(ordner, ["en", "es", "ar", "uk"]).Where(b => b.Fehler).ShouldBeEmpty();</code>
/// </summary>
public static partial class Pruefung
{
    public static IReadOnlyList<Befund> Projekt(string projektordner, IEnumerable<string> sprachen, bool fehlendIstFehler = true)
    {
        ArgumentNullException.ThrowIfNull(sprachen);
        var befunde = new List<Befund>();
        var (texte, fehler) = Extraktion.Ordner(projektordner);
        befunde.AddRange(fehler.Select(f => new Befund(true, "", $"{f.Fundstelle}: {f.Meldung}")));
        var vorlage = Abgleich.VorlageErstellen(texte);
        var sprachordner = Path.Combine(projektordner, "Sprachen");
        var potPfad = Path.Combine(sprachordner, Abgleich.Vorlage);
        var pot = File.Exists(potPfad) ? PoDatei.Lesen(File.ReadAllText(potPfad)) : null;
        if (pot is null || !pot.Eintraege.Select(e => e.Schluessel).SequenceEqual(vorlage.Eintraege.Select(e => e.Schluessel)))
        {
            befunde.Add(new(true, "", $"{Abgleich.Vorlage} ist nicht auf dem Stand des Codes: „texte extrahieren“ ausführen."));
        }

        foreach (var sprache in sprachen)
        {
            var pfad = Path.Combine(sprachordner, $"{sprache}.po");
            if (!File.Exists(pfad))
            {
                if (vorlage.Eintraege.Count > 0)
                {
                    befunde.Add(new(fehlendIstFehler, sprache, $"{sprache}.po fehlt."));
                }

                continue;
            }

            var po = PoDatei.Lesen(File.ReadAllText(pfad));
            befunde.AddRange(Datei(vorlage, po, sprache, fehlendIstFehler));
        }

        return befunde;
    }

    /// <summary>Prüft eine Sprachdatei gegen die Vorlage.</summary>
    public static IEnumerable<Befund> Datei(PoDatei vorlage, PoDatei po, string sprache, bool fehlendIstFehler = true)
    {
        ArgumentNullException.ThrowIfNull(vorlage);
        ArgumentNullException.ThrowIfNull(po);
        var eintraege = po.Eintraege.Where(e => !e.Veraltet).GroupBy(e => e.Schluessel, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var formen = Pluralregeln.Anzahl(sprache);
        var fehlend = 0;
        var maschinell = 0;
        foreach (var v in vorlage.Eintraege)
        {
            var name = Anzeige(v);
            if (!eintraege.TryGetValue(v.Schluessel, out var e) || !e.IstGueltig)
            {
                fehlend++;
                if (fehlend <= 20)
                {
                    yield return new(fehlendIstFehler, sprache, $"nicht übersetzt{(e?.IstFuzzy == true ? " (fuzzy)" : "")}: {name}");
                }

                continue;
            }

            if (e.IstMaschinell)
            {
                maschinell++;
            }

            if (v.IstPlural && e.Uebersetzungen.Count != formen)
            {
                yield return new(true, sprache, $"{e.Uebersetzungen.Count} statt {formen} Pluralformen: {name}");
            }

            foreach (var u in e.Uebersetzungen)
            {
                var ausgang = v.IstPlural ? v.Mehrzahl! : v.Text;
                if (!Platzhalter.Passend(ausgang, u, v.IstPlural))
                {
                    yield return new(true, sprache, $"Platzhalter passen nicht: {name} → {u}");
                }

                if (Html().IsMatch(u) && !Html().IsMatch(v.Text))
                {
                    yield return new(true, sprache, $"HTML in der Übersetzung: {name} → {u}");
                }

                if (v.Text.StartsWith(' ') != u.StartsWith(' ') || v.Text.EndsWith(' ') != u.EndsWith(' '))
                {
                    yield return new(true, sprache, $"Leerzeichen am Rand anders als im Ausgangstext: {name} → „{u}“");
                }
            }
        }

        if (fehlend > 20)
        {
            yield return new(fehlendIstFehler, sprache, $"… insgesamt {fehlend} Texte nicht übersetzt.");
        }

        if (maschinell > 0)
        {
            yield return new(false, sprache, $"{maschinell} von {vorlage.Eintraege.Count} Übersetzungen maschinell und ungeprüft.");
        }
    }

    private static string Anzeige(PoEintrag e) => e.Kontext.Length > 0 ? $"„{e.Text}“ (Kontext {e.Kontext})" : $"„{e.Text}“";

    [GeneratedRegex(@"<\s*/?\s*[a-zA-Z][^>]*>")]
    private static partial Regex Html();
}
