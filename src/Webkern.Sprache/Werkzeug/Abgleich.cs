using System.Text;

namespace Webkern.Sprache.Werkzeug;

/// <summary>Bringt <c>texte.pot</c> und die PO-Dateien eines Projekts auf den Stand des Codes (Konzept Abschnitt 5).</summary>
public static class Abgleich
{
    public const string Vorlage = "texte.pot";

    /// <summary>Vorlage aus den gefundenen Texten (gleiche Schlüssel zusammengefasst, Fundstellen gesammelt, Reihenfolge des ersten Fundes).</summary>
    public static PoDatei VorlageErstellen(IEnumerable<Fundtext> texte)
    {
        var pot = new PoDatei();
        Kopf(pot, "");
        var nachSchluessel = new Dictionary<string, PoEintrag>(StringComparer.Ordinal);
        foreach (var t in texte)
        {
            if (!nachSchluessel.TryGetValue(t.Schluessel, out var e))
            {
                e = new PoEintrag { Kontext = t.Kontext, Text = t.Text, Mehrzahl = t.Mehrzahl };
                nachSchluessel.Add(t.Schluessel, e);
                pot.Eintraege.Add(e);
            }

            e.Mehrzahl ??= t.Mehrzahl;
            e.Fundstellen.Add(t.Fundstelle);
            foreach (var h in t.Hinweise.Where(h => !e.Hinweise.Contains(h)))
            {
                e.Hinweise.Add(h);
            }

            if (Platzhalter.Nummern(t.Text).Count > 0 || t.Mehrzahl is not null)
            {
                e.Vermerke.Add("csharp-format");
            }
        }

        return pot;
    }

    /// <summary>
    /// Gleicht eine Sprachdatei mit der Vorlage ab: Übersetzungen und Vermerke bleiben, Fundstellen und Hinweise kommen aus der Vorlage,
    /// neue Einträge sind leer (oder „fuzzy“ mit der Übersetzung eines sehr ähnlichen entfallenen Textes), entfallene werden veraltet.
    /// </summary>
    public static PoDatei Abgleichen(PoDatei vorlage, PoDatei? bisher, string sprache)
    {
        ArgumentNullException.ThrowIfNull(vorlage);
        var neu = new PoDatei();
        Kopf(neu, sprache);
        var alt = (bisher?.Eintraege ?? []).GroupBy(e => e.Schluessel, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var formen = Pluralregeln.Anzahl(sprache);
        var benutzt = new HashSet<string>(StringComparer.Ordinal);
        var imCode = vorlage.Eintraege.Select(e => e.Schluessel).ToHashSet(StringComparer.Ordinal);
        var entfallen = alt.Values.Where(a => !imCode.Contains(a.Schluessel)).ToList();
        foreach (var v in vorlage.Eintraege)
        {
            var e = new PoEintrag { Kontext = v.Kontext, Text = v.Text, Mehrzahl = v.Mehrzahl };
            e.Fundstellen.AddRange(v.Fundstellen);
            e.Hinweise.AddRange(v.Hinweise);
            foreach (var f in v.Vermerke)
            {
                e.Vermerke.Add(f);
            }

            if (alt.TryGetValue(v.Schluessel, out var a))
            {
                benutzt.Add(a.Schluessel);
                e.Uebersetzungen.AddRange(a.Uebersetzungen);
                e.Kommentare.AddRange(a.Kommentare);
                e.VorherigerText = a.VorherigerText;
                foreach (var f in a.Vermerke.Where(f => f is PoDatei.Maschinell or PoDatei.Fuzzy))
                {
                    e.Vermerke.Add(f);
                }
            }
            else if (Aehnlichster(v, entfallen) is { } aehnlich)
            {
                e.Uebersetzungen.AddRange(aehnlich.Uebersetzungen);
                e.Vermerke.Add(PoDatei.Fuzzy);
                e.VorherigerText = aehnlich.Text;
                if (aehnlich.IstMaschinell)
                {
                    e.Vermerke.Add(PoDatei.Maschinell);
                }
            }

            var soll = e.IstPlural ? formen : 1;
            while (e.Uebersetzungen.Count < soll)
            {
                e.Uebersetzungen.Add("");
            }

            if (e.Uebersetzungen.Count > soll)
            {
                e.Uebersetzungen.RemoveRange(soll, e.Uebersetzungen.Count - soll);
            }

            if (!e.IstFuzzy)
            {
                e.VorherigerText = null;
            }

            neu.Eintraege.Add(e);
        }

        // Entfallene mit Übersetzung aufbewahren (zur Wiederverwendung), ohne Fundstellen
        foreach (var a in alt.Values.Where(a => !benutzt.Contains(a.Schluessel) && a.Uebersetzungen.Any(u => u.Length > 0)))
        {
            var e = new PoEintrag { Kontext = a.Kontext, Text = a.Text, Mehrzahl = a.Mehrzahl, Veraltet = true };
            e.Uebersetzungen.AddRange(a.Uebersetzungen);
            foreach (var f in a.Vermerke.Where(f => f == PoDatei.Maschinell))
            {
                e.Vermerke.Add(f);
            }

            neu.Eintraege.Add(e);
        }

        return neu;
    }

    private static PoEintrag? Aehnlichster(PoEintrag neu, IEnumerable<PoEintrag> kandidaten)
    {
        PoEintrag? beste = null;
        var besterAbstand = double.MaxValue;
        foreach (var k in kandidaten.Where(k => k.Kontext == neu.Kontext && k.IstPlural == neu.IstPlural && k.Uebersetzungen.Any(u => u.Length > 0)))
        {
            var abstand = (double)Abstand(neu.Text, k.Text) / Math.Max(neu.Text.Length, k.Text.Length);
            if (abstand < besterAbstand)
            {
                besterAbstand = abstand;
                beste = k;
            }
        }

        return besterAbstand <= 0.2 ? beste : null;
    }

    internal static int Abstand(string a, string b)
    {
        var vorher = new int[b.Length + 1];
        var jetzt = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            vorher[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            jetzt[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                jetzt[j] = Math.Min(Math.Min(jetzt[j - 1] + 1, vorher[j] + 1), vorher[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            }

            (vorher, jetzt) = (jetzt, vorher);
        }

        return vorher[b.Length];
    }

    private static void Kopf(PoDatei d, string sprache)
    {
        d.KopfSetzen("Project-Id-Version", "webkern texte");
        d.KopfSetzen("Language", sprache);
        d.KopfSetzen("MIME-Version", "1.0");
        d.KopfSetzen("Content-Type", "text/plain; charset=UTF-8");
        d.KopfSetzen("Content-Transfer-Encoding", "8bit");
        if (sprache.Length > 0)
        {
            d.KopfSetzen("Plural-Forms", Pluralregeln.Kopfzeile(sprache));
        }

        d.KopfSetzen("X-Generator", "webkern texte (werkzeuge/Webkern.Texte)");
    }

    /// <summary>Datei als UTF-8 ohne BOM mit LF schreiben (nur, wenn sich der Inhalt ändert).</summary>
    public static bool Schreiben(string pfad, PoDatei datei)
    {
        ArgumentNullException.ThrowIfNull(datei);
        var inhalt = datei.Schreiben();
        if (File.Exists(pfad) && File.ReadAllText(pfad).Replace("\r\n", "\n", StringComparison.Ordinal) == inhalt)
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        File.WriteAllText(pfad, inhalt, new UTF8Encoding(false));
        return true;
    }
}
