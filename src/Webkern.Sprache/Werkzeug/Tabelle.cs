using System.Text;

namespace Webkern.Sprache.Werkzeug;

/// <summary>
/// Austausch mit Übersetzern als Tabelle (TSV, UTF-8): Kontext, Text, Mehrzahl, dann die Übersetzung(en). Tabulator, Zeilenumbruch
/// und Rückstrich sind als <c>\t</c>, <c>\n</c>, <c>\\</c> geschrieben.
/// </summary>
public static class Tabelle
{
    /// <summary>Alle noch nicht gültig übersetzten Einträge (fehlend oder „fuzzy“), mit der bisherigen Übersetzung als Vorschlag.</summary>
    public static string Offen(PoDatei po, bool alle = false)
    {
        ArgumentNullException.ThrowIfNull(po);
        var sb = new StringBuilder("kontext\ttext\tmehrzahl\tuebersetzungen…\n");
        foreach (var e in po.Eintraege.Where(e => !e.Veraltet && (alle || !e.IstGueltig)))
        {
            sb.AppendJoin('\t', new[] { e.Kontext, e.Text, e.Mehrzahl ?? "" }.Concat(e.Uebersetzungen).Select(Maskieren)).Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>
    /// Übernimmt Übersetzungen aus einer Tabelle in die Sprachdatei. Unbekannte Zeilen werden gemeldet, leere Übersetzungen
    /// übergangen. <paramref name="maschinell"/> setzt den Vermerk „maschinell“, sonst wird er entfernt (geprüft).
    /// </summary>
    public static (int Uebernommen, IReadOnlyList<string> Unbekannt) Einspielen(PoDatei po, string tabelle, bool maschinell)
    {
        ArgumentNullException.ThrowIfNull(po);
        ArgumentNullException.ThrowIfNull(tabelle);
        var nachSchluessel = po.Eintraege.Where(e => !e.Veraltet).ToDictionary(e => e.Schluessel, StringComparer.Ordinal);
        var unbekannt = new List<string>();
        var anzahl = 0;
        foreach (var zeile in tabelle.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Skip(1))
        {
            if (zeile.Trim().Length == 0)
            {
                continue;
            }

            var spalten = zeile.Split('\t').Select(Lesen).ToArray();
            if (spalten.Length < 4)
            {
                unbekannt.Add(zeile);
                continue;
            }

            if (!nachSchluessel.TryGetValue(Katalog.Schluessel(spalten[0], spalten[1]), out var e))
            {
                unbekannt.Add(spalten[1]);
                continue;
            }

            var uebersetzungen = spalten.Skip(3).ToList();
            if (uebersetzungen.All(u => u.Length == 0))
            {
                continue;
            }

            e.Uebersetzungen.Clear();
            e.Uebersetzungen.AddRange(uebersetzungen);
            e.Vermerke.Remove(PoDatei.Fuzzy);
            e.VorherigerText = null;
            if (maschinell)
            {
                e.Vermerke.Add(PoDatei.Maschinell);
            }
            else
            {
                e.Vermerke.Remove(PoDatei.Maschinell);
            }

            anzahl++;
        }

        return (anzahl, unbekannt);
    }

    private static string Maskieren(string s) =>
        s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    private static string Lesen(string s)
    {
        var sb = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && i + 1 < s.Length)
            {
                i++;
                sb.Append(s[i] switch { 't' => '\t', 'n' => '\n', _ => s[i] });
            }
            else
            {
                sb.Append(s[i]);
            }
        }

        return sb.ToString();
    }
}
