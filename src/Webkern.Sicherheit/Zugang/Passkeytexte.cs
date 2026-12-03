using Webkern.Sprache;

namespace Webkern.Sicherheit;

/// <summary>Texte für anmeldung.js als Attribute des Passkey-Formulars (das Skript hat keine eigenen Übersetzungen).</summary>
public static class Passkeytexte
{
    public static Dictionary<string, object> Attribute(Texte T)
    {
        ArgumentNullException.ThrowIfNull(T);
        return new()
        {
            ["data-text-nicht-unterstuetzt"] = T["Dieser Browser unterstützt keine Passkeys. Bitte einen aktuellen Browser verwenden oder ein anderes Verfahren wählen."],
            ["data-text-bestaetigen"] = T["Bitte am Gerät bestätigen …"],
            ["data-text-abgebrochen"] = T["Abgebrochen oder kein passender Passkey auf diesem Gerät."],
            ["data-text-fehler"] = T["Passkey nicht möglich: {0}"],
        };
    }
}
