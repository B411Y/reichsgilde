namespace Reichsgilde;

/// <summary>Wie lange der Ladebildschirm auf die gebackenen Körper und ihre Stadtkleidung wartet (Hauptszene.KoerperAbwarten). Ohne Godot, damit ein Test es prüft (KoerperwartenTests.cs).</summary>
public static class Koerperwarteregel
{
    /// <summary>So viele Millisekunden wartet das Spiel höchstens, beide Aufrufstellen zusammen (Nutzer: höchstens 2 s mehr Ladezeit). Die Kleidung der Menschen entsteht wie zuvor schon beim Aufbau der Stadt und zählt nicht dazu.</summary>
    public const int Hoechstens = 2000;

    /// <param name="offen">Wartet noch eine Art auf das Backen?</param>
    /// <param name="gewartet">Millisekunden, die in dieser Partie schon auf die Körper gewartet wurde.</param>
    public static bool Weiter(bool offen, ulong gewartet) => offen && gewartet < Hoechstens;

    /// <summary>Rechenzeit bis zum nächsten Bild: wie gewünscht, aber nie über die Grenze hinaus.</summary>
    public static double Scheibe(double wunsch, ulong gewartet) => gewartet >= Hoechstens ? 0 : System.Math.Min(wunsch, Hoechstens - (double)gewartet);
}
