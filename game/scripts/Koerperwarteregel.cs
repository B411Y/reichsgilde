namespace Reichsgilde;

/// <summary>Wie lange der Ladebildschirm auf die gebackenen Körper wartet (Hauptszene.KoerperAbwarten). Ohne Godot, damit ein Test es prüft (KoerperwartenTests.cs).</summary>
public static class Koerperwarteregel
{
    /// <summary>So viele Millisekunden wartet das Spiel höchstens, beide Aufrufstellen zusammen (Nutzer: höchstens 2 s mehr Ladezeit).</summary>
    public const int Hoechstens = 2000;

    /// <param name="offen">Wartet noch eine Art auf das Backen?</param>
    /// <param name="gewartet">Millisekunden, die in dieser Partie schon auf die Körper gewartet wurde.</param>
    public static bool Weiter(bool offen, ulong gewartet) => offen && gewartet < Hoechstens;
}
