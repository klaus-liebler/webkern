namespace Webkern.Oberflaeche.Suche;

/// <summary>
/// Wie streng <see cref="Unscharf"/> vergleicht. Exakte Wörter, Präfixe und Umlaut-Varianten zählen immer; die Schärfe regelt nur,
/// ab wie vielen getippten Buchstaben Teilwörter und Tippfehler gelten. Kurze Eingaben (Abkürzungen wie „PID“) brauchen das:
/// Ein Tippfehler bei drei Buchstaben passt auf fast alles („pi“, „pip“, „print“).
/// </summary>
/// <param name="TeilwortAb">Mitten im Wort gefunden („end“ in Kalender) ab so vielen Buchstaben.</param>
/// <param name="TippfehlerAb">Ein Tippfehler gegen das ganze Wort („Wein“ → Wien) ab so vielen Buchstaben.</param>
/// <param name="TippfehlerAmAnfangAb">Ein Tippfehler gegen den gleich langen Wortanfang („Kalendr“ → Kalenderansicht) ab so vielen Buchstaben.</param>
/// <param name="ZweiTippfehlerAb">Zwei Tippfehler ab so vielen Buchstaben.</param>
public sealed record Schaerfe(int TeilwortAb, int TippfehlerAb, int TippfehlerAmAnfangAb, int ZweiTippfehlerAb)
{
    /// <summary>Großzügig, für kurze Listen (Befehle, Menüs): Tippfehler schon ab 3 Buchstaben (frühere Voreinstellung).</summary>
    public static Schaerfe Locker { get; } = new(TeilwortAb: 3, TippfehlerAb: 3, TippfehlerAmAnfangAb: 3, ZweiTippfehlerAb: 8);

    /// <summary>Voreinstellung: Tippfehler ab 4 Buchstaben, am Wortanfang ab 5, zwei ab 8.</summary>
    public static Schaerfe Normal { get; } = new(TeilwortAb: 3, TippfehlerAb: 4, TippfehlerAmAnfangAb: 5, ZweiTippfehlerAb: 8);

    /// <summary>Für viel Text (Fragen, Beschreibungen): Teilwörter ab 4, Tippfehler ab 5, am Wortanfang ab 6, zwei ab 9.</summary>
    public static Schaerfe Streng { get; } = new(TeilwortAb: 4, TippfehlerAb: 5, TippfehlerAmAnfangAb: 6, ZweiTippfehlerAb: 9);

    /// <summary>Nur ganze Wörter, Präfixe und Umlaut-Varianten – keine Teilwörter, keine Tippfehler.</summary>
    public static Schaerfe Exakt { get; } = new(TeilwortAb: int.MaxValue, TippfehlerAb: int.MaxValue, TippfehlerAmAnfangAb: int.MaxValue, ZweiTippfehlerAb: int.MaxValue);

    /// <summary>Die Stufen nach Namen, z. B. für Einstellungen („Locker“, „Normal“, „Streng“, „Exakt“).</summary>
    public static IReadOnlyDictionary<string, Schaerfe> Stufen { get; } = new Dictionary<string, Schaerfe>(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(Locker)] = Locker,
        [nameof(Normal)] = Normal,
        [nameof(Streng)] = Streng,
        [nameof(Exakt)] = Exakt,
    };

    /// <summary>Stufe nach Namen; leer oder unbekannt → <paramref name="ersatz"/> (sonst <see cref="Normal"/>).</summary>
    public static Schaerfe AusName(string? name, Schaerfe? ersatz = null)
        => name is not null && Stufen.TryGetValue(name.Trim(), out var s) ? s : ersatz ?? Normal;
}
