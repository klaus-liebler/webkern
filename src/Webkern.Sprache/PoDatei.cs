using System.Text;

namespace Webkern.Sprache;

/// <summary>Ein Eintrag einer PO-Datei (gettext): deutscher Ausgangstext als Schlüssel, Übersetzung(en), Kommentare und Vermerke.</summary>
public sealed class PoEintrag
{
    /// <summary>Kontext (<c>msgctxt</c>) zur Unterscheidung gleich lautender Ausgangstexte; leer = ohne Kontext.</summary>
    public string Kontext { get; set; } = string.Empty;

    /// <summary>Deutscher Ausgangstext (<c>msgid</c>), bei Plural die Einzahl.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Deutsche Mehrzahl (<c>msgid_plural</c>) oder <c>null</c>.</summary>
    public string? Mehrzahl { get; set; }

    /// <summary>Übersetzungen: ohne Plural genau eine, mit Plural so viele, wie die Pluralregel der Sprache verlangt. Leer = nicht übersetzt.</summary>
    public List<string> Uebersetzungen { get; } = [];

    /// <summary>Vermerke (<c>#,</c>), z. B. <c>maschinell</c>, <c>fuzzy</c>, <c>csharp-format</c>.</summary>
    public SortedSet<string> Vermerke { get; } = new(StringComparer.Ordinal);

    /// <summary>Kommentare des Übersetzers (<c># …</c>).</summary>
    public List<string> Kommentare { get; } = [];

    /// <summary>Kommentare aus dem Code (<c>#. …</c>), z. B. die Bedeutung der Platzhalter.</summary>
    public List<string> Hinweise { get; } = [];

    /// <summary>Fundstellen (<c>#: Datei:Zeile</c>).</summary>
    public List<string> Fundstellen { get; } = [];

    /// <summary>Vorheriger Ausgangstext (<c>#| msgid</c>) bei „fuzzy“.</summary>
    public string? VorherigerText { get; set; }

    /// <summary>Entfallener Eintrag (<c>#~</c>): steht nicht mehr im Code, wird zur Wiederverwendung aufbewahrt.</summary>
    public bool Veraltet { get; set; }

    public bool IstPlural => Mehrzahl is not null;

    public bool IstUebersetzt => Uebersetzungen.Count > 0 && Uebersetzungen.TrueForAll(u => u.Length > 0);

    /// <summary>Maschinell übersetzt und noch nicht von einem Menschen geprüft.</summary>
    public bool IstMaschinell => Vermerke.Contains(PoDatei.Maschinell);

    public bool IstFuzzy => Vermerke.Contains(PoDatei.Fuzzy);

    /// <summary>Wird zur Laufzeit verwendet: übersetzt, nicht „fuzzy“, nicht veraltet und nicht der Kopfeintrag.</summary>
    public bool IstGueltig => !Veraltet && !IstFuzzy && Text.Length > 0 && IstUebersetzt;

    public string Schluessel => Katalog.Schluessel(Kontext, Text);
}

/// <summary>
/// Liest und schreibt PO-Dateien (gettext) im Umfang, den webkern braucht: Kontext, Plural, Vermerke, Kommentare, Fundstellen,
/// veraltete Einträge, mehrzeilige Zeichenketten mit den üblichen Escapes. Der Kopfeintrag (leere <c>msgid</c>) steht in <see cref="Kopf"/>.
/// </summary>
public sealed class PoDatei
{
    /// <summary>Vermerk für maschinelle, noch ungeprüfte Übersetzungen.</summary>
    public const string Maschinell = "maschinell";

    public const string Fuzzy = "fuzzy";

    /// <summary>Kopfzeilen (<c>Language: ar</c> usw.) in der Reihenfolge der Datei.</summary>
    public List<KeyValuePair<string, string>> Kopf { get; } = [];

    public List<PoEintrag> Eintraege { get; } = [];

    /// <summary>Sprache laut Kopf (<c>Language</c>) oder leer.</summary>
    public string Sprache
    {
        get => Kopf.FirstOrDefault(k => k.Key == "Language").Value ?? string.Empty;
        set => KopfSetzen("Language", value);
    }

    public void KopfSetzen(string name, string wert)
    {
        var i = Kopf.FindIndex(k => k.Key == name);
        if (i >= 0)
        {
            Kopf[i] = new(name, wert);
        }
        else
        {
            Kopf.Add(new(name, wert));
        }
    }

    public static PoDatei Lesen(string inhalt) => Lesen(new StringReader(inhalt));

    public static PoDatei Lesen(TextReader leser)
    {
        ArgumentNullException.ThrowIfNull(leser);
        var datei = new PoDatei();
        var eintrag = new PoEintrag();
        var hatInhalt = false;      // Eintrag hat Kommentare oder Felder
        var hatMsgstr = false;      // Eintrag ist vollständig; jede weitere Kommentar-/msgctxt-/msgid-Zeile beginnt einen neuen
        string? feld = null;        // msgctxt, msgid, msgid_plural, msgstr, prev
        var index = 0;
        var zeilenNr = 0;

        void Abschliessen()
        {
            if (hatMsgstr)
            {
                if (eintrag.Text.Length == 0 && eintrag.Kontext.Length == 0 && !eintrag.Veraltet)
                {
                    KopfLesen(datei, eintrag.Uebersetzungen.FirstOrDefault() ?? string.Empty);
                }
                else
                {
                    datei.Eintraege.Add(eintrag);
                }
            }
            else if (hatInhalt && eintrag.Text.Length > 0)
            {
                throw new FormatException($"PO-Datei, Zeile {zeilenNr}: Eintrag „{eintrag.Text}“ ohne msgstr.");
            }

            eintrag = new PoEintrag();
            hatInhalt = hatMsgstr = false;
            feld = null;
        }

        while (leser.ReadLine() is { } roh)
        {
            zeilenNr++;
            var zeile = roh.Trim();
            if (zeile.Length == 0)
            {
                if (hatMsgstr)
                {
                    Abschliessen();
                }

                continue;
            }

            var veraltet = false;
            if (zeile.StartsWith("#~", StringComparison.Ordinal))
            {
                veraltet = true;
                zeile = zeile[2..].TrimStart();
                if (zeile.Length == 0 || zeile.StartsWith('#'))
                {
                    continue;
                }
            }
            else if (zeile.StartsWith('#'))
            {
                if (hatMsgstr)
                {
                    Abschliessen();
                }

                hatInhalt = true;
                var art = zeile.Length > 1 ? zeile[1] : ' ';
                var text = zeile.Length > 2 ? zeile[2..].Trim() : string.Empty;
                switch (art)
                {
                    case ',':
                        foreach (var v in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            eintrag.Vermerke.Add(v);
                        }

                        break;
                    case '.':
                        eintrag.Hinweise.Add(text);
                        break;
                    case ':':
                        eintrag.Fundstellen.AddRange(text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                        break;
                    case '|':
                        if (text.StartsWith("msgid ", StringComparison.Ordinal))
                        {
                            eintrag.VorherigerText = Zeichenkette(text[6..].Trim(), zeilenNr);
                            feld = "prev";
                        }
                        else if (text.StartsWith('"') && feld == "prev")
                        {
                            eintrag.VorherigerText += Zeichenkette(text, zeilenNr);
                        }

                        break;
                    default:
                        eintrag.Kommentare.Add(zeile.Length > 1 ? zeile[1..].TrimStart() : string.Empty);
                        break;
                }

                continue;
            }

            if (zeile.StartsWith('"'))
            {
                var stueck = Zeichenkette(zeile, zeilenNr);
                switch (feld)
                {
                    case "msgctxt": eintrag.Kontext += stueck; break;
                    case "msgid": eintrag.Text += stueck; break;
                    case "msgid_plural": eintrag.Mehrzahl += stueck; break;
                    case "msgstr": eintrag.Uebersetzungen[index] += stueck; break;
                    default: throw new FormatException($"PO-Datei, Zeile {zeilenNr}: Fortsetzung ohne Feld.");
                }

                continue;
            }

            var leer = zeile.IndexOf(' ', StringComparison.Ordinal);
            if (leer < 0)
            {
                throw new FormatException($"PO-Datei, Zeile {zeilenNr}: unbekannte Zeile „{zeile}“.");
            }

            var schluesselwort = zeile[..leer];
            var wert = Zeichenkette(zeile[(leer + 1)..].Trim(), zeilenNr);
            if (hatMsgstr && schluesselwort is "msgctxt" or "msgid")
            {
                Abschliessen();
            }

            hatInhalt = true;
            eintrag.Veraltet |= veraltet;
            switch (schluesselwort)
            {
                case "msgctxt":
                    eintrag.Kontext = wert;
                    feld = "msgctxt";
                    break;
                case "msgid":
                    eintrag.Text = wert;
                    feld = "msgid";
                    break;
                case "msgid_plural":
                    eintrag.Mehrzahl = wert;
                    feld = "msgid_plural";
                    break;
                case "msgstr" when eintrag.Uebersetzungen.Count == 0:
                    eintrag.Uebersetzungen.Add(wert);
                    index = 0;
                    feld = "msgstr";
                    hatMsgstr = true;
                    break;
                default:
                    if (schluesselwort.StartsWith("msgstr[", StringComparison.Ordinal) && schluesselwort.EndsWith(']')
                        && int.TryParse(schluesselwort.AsSpan(7, schluesselwort.Length - 8), out var n) && n == eintrag.Uebersetzungen.Count)
                    {
                        eintrag.Uebersetzungen.Add(wert);
                        index = n;
                        feld = "msgstr";
                        hatMsgstr = true;
                        break;
                    }

                    throw new FormatException($"PO-Datei, Zeile {zeilenNr}: unerwartetes Feld „{schluesselwort}“.");
            }
        }

        Abschliessen();
        return datei;
    }

    private static void KopfLesen(PoDatei datei, string kopf)
    {
        foreach (var zeile in kopf.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var dp = zeile.IndexOf(':', StringComparison.Ordinal);
            if (dp > 0)
            {
                datei.Kopf.Add(new(zeile[..dp].Trim(), zeile[(dp + 1)..].Trim()));
            }
        }
    }

    private static string Zeichenkette(string roh, int zeilenNr)
    {
        if (roh.Length < 2 || roh[0] != '"' || roh[^1] != '"')
        {
            throw new FormatException($"PO-Datei, Zeile {zeilenNr}: Zeichenkette erwartet.");
        }

        var sb = new StringBuilder(roh.Length);
        for (var i = 1; i < roh.Length - 1; i++)
        {
            var c = roh[i];
            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            if (++i >= roh.Length - 1)
            {
                throw new FormatException($"PO-Datei, Zeile {zeilenNr}: Escape am Ende.");
            }

            sb.Append(roh[i] switch
            {
                'n' => '\n',
                't' => '\t',
                'r' => '\r',
                '"' => '"',
                '\\' => '\\',
                _ => throw new FormatException($"PO-Datei, Zeile {zeilenNr}: unbekanntes Escape „\\{roh[i]}“."),
            });
        }

        return sb.ToString();
    }

    /// <summary>Schreibt die Datei im üblichen Aufbau (UTF-8, LF, lange Texte nicht umbrochen, mehrzeilige an \n geteilt).</summary>
    public string Schreiben()
    {
        var sb = new StringBuilder();
        sb.Append("msgid \"\"\nmsgstr \"\"\n");
        foreach (var (name, wert) in Kopf)
        {
            sb.Append('"').Append(Escape($"{name}: {wert}\n")).Append("\"\n");
        }

        foreach (var e in Eintraege)
        {
            sb.Append('\n');
            foreach (var k in e.Kommentare)
            {
                sb.Append(k.Length == 0 ? "#\n" : $"# {k}\n");
            }

            foreach (var h in e.Hinweise)
            {
                sb.Append("#. ").Append(h).Append('\n');
            }

            foreach (var f in e.Fundstellen)
            {
                sb.Append("#: ").Append(f).Append('\n');
            }

            if (e.Vermerke.Count > 0)
            {
                sb.Append("#, ").AppendJoin(", ", e.Vermerke).Append('\n');
            }

            var p = e.Veraltet ? "#~ " : string.Empty;
            if (e.VorherigerText is not null && !e.Veraltet)
            {
                Feld(sb, "#| ", "msgid", e.VorherigerText);
            }

            if (e.Kontext.Length > 0)
            {
                Feld(sb, p, "msgctxt", e.Kontext);
            }

            Feld(sb, p, "msgid", e.Text);
            if (e.Mehrzahl is not null)
            {
                Feld(sb, p, "msgid_plural", e.Mehrzahl);
                var formen = Math.Max(e.Uebersetzungen.Count, 1);
                for (var i = 0; i < formen; i++)
                {
                    Feld(sb, p, $"msgstr[{i}]", i < e.Uebersetzungen.Count ? e.Uebersetzungen[i] : string.Empty);
                }
            }
            else
            {
                Feld(sb, p, "msgstr", e.Uebersetzungen.FirstOrDefault() ?? string.Empty);
            }
        }

        return sb.ToString();
    }

    private static void Feld(StringBuilder sb, string praefix, string name, string wert)
    {
        var teile = wert.Split('\n');
        if (teile.Length == 1)
        {
            sb.Append(praefix).Append(name).Append(" \"").Append(Escape(wert)).Append("\"\n");
            return;
        }

        sb.Append(praefix).Append(name).Append(" \"\"\n");
        for (var i = 0; i < teile.Length; i++)
        {
            var stueck = i < teile.Length - 1 ? teile[i] + "\n" : teile[i];
            if (stueck.Length > 0)
            {
                sb.Append(praefix).Append('"').Append(Escape(stueck)).Append("\"\n");
            }
        }
    }

    private static string Escape(string s) =>
        s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal);
}
