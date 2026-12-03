using System.Globalization;

namespace Webkern.Sprache;

/// <summary>Wie Datum, Zahlen und Beträge aussehen.</summary>
public enum Formatregel
{
    /// <summary>Wie in Deutschland (03.12.2026, 1.234,50 €), Monats- und Tagesnamen in der gewählten Sprache. Voreinstellung.</summary>
    Deutschland,

    /// <summary>Nach der gewählten Sprache (mit Region Deutschland, wo .NET sie kennt); Euro und gregorianischer Kalender bleiben.</summary>
    Sprache,
}

/// <summary>Kultur mit der webkern-Sprache, zu der sie gehört (auch für Pseudosprachen, die .NET nicht kennt).</summary>
public sealed class WebkernKultur : CultureInfo
{
    internal WebkernKultur(string name, Sprachinfo sprache)
        : base(name, useUserOverride: false) => Sprache = sprache;

    public Sprachinfo Sprache { get; }
}

/// <summary>Bildet die Kulturen für eine Oberflächensprache: <c>CurrentUICulture</c> (Texte) und <c>CurrentCulture</c> (Formate).</summary>
public static class Kultur
{
    /// <summary>Kultur für Texte (<c>CurrentUICulture</c>) und für Formate (<c>CurrentCulture</c>).</summary>
    public static (WebkernKultur Formate, WebkernKultur Texte) Fuer(Sprachinfo sprache, Formatregel regel = Formatregel.Deutschland)
    {
        ArgumentNullException.ThrowIfNull(sprache);
        var textName = sprache.IstPseudo ? "de-DE" : sprache.Kuerzel;
        var texte = new WebkernKultur(textName, sprache);
        Gregorianisch(texte);
        Euro(texte);

        WebkernKultur formate;
        if (regel == Formatregel.Deutschland || sprache.IstPseudo || sprache.Kuerzel == Sprachen.Ausgangssprache)
        {
            formate = new WebkernKultur("de-DE", sprache);
            if (!sprache.IstPseudo && sprache.Kuerzel != Sprachen.Ausgangssprache)
            {
                Namen(formate.DateTimeFormat, texte.DateTimeFormat);
            }
        }
        else
        {
            formate = new WebkernKultur(MitRegionDeutschland(sprache.Kuerzel), sprache);
            Gregorianisch(formate);
        }

        Euro(formate);
        texte.DateTimeFormat = (DateTimeFormatInfo)formate.DateTimeFormat.Clone();
        return (formate, texte);
    }

    /// <summary>Setzt beide Kulturen für den aktuellen Ablauf (Anfrage, Verbindung, Hintergrundauftrag).</summary>
    public static void Setzen(Sprachinfo sprache, Formatregel regel = Formatregel.Deutschland)
    {
        var (formate, texte) = Fuer(sprache, regel);
        CultureInfo.CurrentCulture = formate;
        CultureInfo.CurrentUICulture = texte;
    }

    /// <summary>Sprache des aktuellen Ablaufs laut <c>CurrentUICulture</c>; Deutsch, wenn sie keine bekannte Sprache ist.</summary>
    public static Sprachinfo Aktuell =>
        CultureInfo.CurrentUICulture is WebkernKultur w ? w.Sprache : Sprachen.Finden(CultureInfo.CurrentUICulture.Name) ?? Sprachen.Deutsch;

    private static string MitRegionDeutschland(string sprache)
    {
        try
        {
            var c = CultureInfo.GetCultureInfo($"{sprache}-DE", predefinedOnly: true);
            return c.Name;
        }
        catch (CultureNotFoundException)
        {
            return sprache;
        }
    }

    private static void Gregorianisch(CultureInfo kultur)
    {
        if (kultur.DateTimeFormat.Calendar is GregorianCalendar)
        {
            return;
        }

        var gregorianisch = kultur.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() ?? new GregorianCalendar();
        kultur.DateTimeFormat.Calendar = gregorianisch;
    }

    private static void Euro(CultureInfo kultur)
    {
        kultur.NumberFormat.CurrencySymbol = "€";
    }

    private static void Namen(DateTimeFormatInfo ziel, DateTimeFormatInfo quelle)
    {
        ziel.MonthNames = quelle.MonthNames;
        ziel.AbbreviatedMonthNames = quelle.AbbreviatedMonthNames;
        ziel.MonthGenitiveNames = quelle.MonthGenitiveNames;
        ziel.AbbreviatedMonthGenitiveNames = quelle.AbbreviatedMonthGenitiveNames;
        ziel.DayNames = quelle.DayNames;
        ziel.AbbreviatedDayNames = quelle.AbbreviatedDayNames;
        ziel.ShortestDayNames = quelle.ShortestDayNames;
    }
}
