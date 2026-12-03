using System.Text;

namespace Webkern.Sprache;

/// <summary>
/// Pseudoübersetzung für die Entwicklung: Buchstaben mit Akzenten, etwa 40 % länger, in ⟦ ⟧ eingeklammert. Platzhalter wie
/// <c>{0}</c> oder <c>{0:d}</c> bleiben unverändert. Was in der Pseudosprache normal aussieht, ist nicht umgestellt.
/// </summary>
internal static class Pseudo
{
    private const string Von = "aAcCeEgGiIkKlLnNoOrRsSuUyYzZ";
    private const string Nach = "ãÅçÇéÉĝĜîÎķĶĺĻñÑöÖŕŔšŠûÛýÝžŽ";

    public static string Uebersetzen(string text)
    {
        var sb = new StringBuilder(text.Length * 2);
        sb.Append('⟦');
        var buchstaben = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '{')
            {
                var ende = text.IndexOf('}', i);
                if (ende > i)
                {
                    sb.Append(text, i, ende - i + 1);
                    i = ende;
                    continue;
                }
            }

            var pos = Von.IndexOf(c, StringComparison.Ordinal);
            sb.Append(pos >= 0 ? Nach[pos] : c);
            if (char.IsLetter(c))
            {
                buchstaben++;
            }
        }

        // Verlängerung: andere Sprachen brauchen oft mehr Platz.
        for (var i = 0; i < (buchstaben * 2 + 4) / 5; i++)
        {
            sb.Append(i % 2 == 0 ? '·' : '~');
        }

        return sb.Append('⟧').ToString();
    }
}
