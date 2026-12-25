using Godot;

namespace Reichsgilde;

/// <summary>
/// Kommt eine Minute lang kein neues Bild, steht das einmal im Protokoll, mit dem Ladeschritt und den offenen Ladeaufträgen. Ein eigener Faden sieht nach,
/// denn der Hauptfaden steht dann ja. Nur eine Zeile fürs Protokoll: Das Spiel greift nicht ein, zu sehen ist nichts.
/// </summary>
public static class Ladewache
{
    private const int Takt = 5, Geduld = 60; // Sekunden

    private static System.Threading.Timer? _uhr;
    private static volatile int _bilder;
    private static int _gesehen, _still;

    public static void Starten()
    {
        if (DisplayServer.GetName() != "headless") _uhr ??= new(_ => Nachsehen(), null, Takt * 1000, Takt * 1000);
    }

    /// <summary>Jedes Bild einmal (Fenster.Grafik.cs).</summary>
    public static void Bild() => _bilder++;

    public static void Beenden()
    {
        _uhr?.Dispose();
        _uhr = null;
    }

    private static void Nachsehen()
    {
        _still = _bilder == _gesehen ? _still + Takt : 0;
        _gesehen = _bilder;
        if (_still != Geduld) return;
        GD.PushWarning($"[ladewache] Seit {Geduld} s kein neues Bild. Ladeschritt: {Ladebildschirm.Aktuell?.Abschnitt ?? "keiner"}. Bilder, die noch im Hintergrund laden: {Vorladen.Offen}.");
    }
}
