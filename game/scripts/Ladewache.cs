using Godot;

namespace Reichsgilde;

/// <summary>
/// Kommt eine Minute lang kein neues Bild, steht das einmal im Protokoll, mit dem Ladeschritt und den offenen Ladeaufträgen. Das kann ein Stillstand sein oder
/// nur ein langsamer Rechner beim ersten Start. Ein eigener Faden sieht nach, denn der Hauptfaden ist dann ja beschäftigt. Das Spiel greift nicht ein, zu sehen
/// ist nichts.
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
        // PrintErr hat anders als PushWarning keinen C#-Stapel, und anders als bei Print steht die Zeile sofort in der Datei, auch wenn das Spiel gleich darauf
        // abgebrochen wird.
        GD.PrintErr($"[ladewache] Seit {Geduld} s kein neues Bild: Das Spiel lädt langsam oder steht. Ladeschritt: {Ladebildschirm.Aktuell?.Abschnitt ?? "keiner"}. Offene Ladeaufträge im Hintergrund: {Vorladen.Offen}.");
    }
}
