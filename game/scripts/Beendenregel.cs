namespace Reichsgilde;

/// <summary>Wann das Spiel nach dem Wunsch zu beenden wirklich schließen darf (Fenster.Beenden.cs). Ohne Godot, damit ein Test es prüft.</summary>
public static class Beendenregel
{
    /// <summary>Länger wird auf nichts gewartet (Sekunden).</summary>
    public const double Hoechstens = 15;

    /// <summary>Im laufenden Spiel: So lange darf das Nachbacken einer Kleidung noch fertig werden, sonst wird es abgebrochen.</summary>
    public const double Nachbacken = 0.4;

    /// <param name="sekunden">Seit dem Wunsch zu beenden.</param>
    /// <param name="laden">Aufbau der Stadt, Ladeaufträge oder Brandvolumen laufen noch.</param>
    /// <param name="nachbacken">Eine Kleidung wird gerade nachgebacken.</param>
    /// <param name="beimLaden">Der Wunsch kam während des Ladens: Dann wird auch das Nachbacken abgewartet.</param>
    public static bool Jetzt(double sekunden, bool laden, bool nachbacken, bool beimLaden) =>
        sekunden >= Hoechstens || (!laden && (!nachbacken || (!beimLaden && sekunden >= Nachbacken)));
}
