namespace Reichsgilde;

/// <summary>Wann das Spiel nach dem Wunsch zu beenden wirklich schließen darf (Fenster.Beenden.cs). Ohne Godot, damit ein Test es prüft.</summary>
public static class Beendenregel
{
    /// <summary>Länger wird auf nichts gewartet (Sekunden).</summary>
    public const double Hoechstens = 15;

    /// <summary>Im laufenden Spiel: So lange darf das Nachbacken einer Kleidung noch fertig werden, sonst wird es abgebrochen.</summary>
    public const double Nachbacken = 0.4;

    /// <summary>
    /// Letzte Sicherung: So lange (Sekunden) darf das Schließen nach dem Warten auf das Laden dauern, dann wird der Prozess beendet. Der längste gemessene
    /// ordentliche Abschluss brauchte 190 s (NAS, Kaltstart, Last über 30).
    /// </summary>
    public const int Notgrenze = 300;

    /// <summary>Darf der Kern rechnen? Nach dem Wunsch zu beenden nur noch, wenn der Einzug beim Laden auf seinen ersten Takt wartet (sonst bliebe das Laden stecken).</summary>
    public static bool ZeitLaeuft(bool wirdBeendet, bool einzugWartet) => !wirdBeendet || einzugWartet;

    /// <summary>
    /// Rechnet die Hauptszene ihr Bild noch? Nach dem Wunsch nur, solange das Beenden auf Arbeit wartet, die sie selbst voranbringt: Aufbau oder Nachbacken.
    /// Sonst würde bis <see cref="Hoechstens"/> umsonst gewartet. Die Zeit der Partie regelt <see cref="ZeitLaeuft"/>.
    /// </summary>
    public static bool BildRechnen(bool wirdBeendet, bool aufbau, bool nachbacken) => !wirdBeendet || aufbau || nachbacken;

    /// <summary>Darf der Jahreswechsel den automatischen Spielstand überschreiben? Nach dem Wunsch zu beenden nie, auch nicht im Takt für den Einzug.</summary>
    public static bool AutomatischSpeichern(bool probepartie, bool gestoert, bool wirdBeendet) => !probepartie && !gestoert && !wirdBeendet;

    /// <param name="sekunden">Seit dem Wunsch zu beenden.</param>
    /// <param name="laden">Aufbau der Stadt, Ladeaufträge oder Brandvolumen laufen noch.</param>
    /// <param name="nachbacken">Eine Kleidung wird gerade nachgebacken.</param>
    /// <param name="beimLaden">Der Wunsch kam während des Ladens: Dann wird auch das Nachbacken abgewartet.</param>
    public static bool Jetzt(double sekunden, bool laden, bool nachbacken, bool beimLaden) =>
        sekunden >= Hoechstens || (!laden && (!nachbacken || (!beimLaden && sekunden >= Nachbacken)));
}
