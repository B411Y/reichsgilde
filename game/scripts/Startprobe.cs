using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Vorwärmen für das Setzen der Startplätze: Die KI der Rivalen rechnet zum ersten Mal, wenn das letzte Haus steht. .NET übersetzt ihren Code erst dann,
/// und das hielt mitten im Spiel ein Bild lange an. Darum würfelt, setzt und rechnet eine Kopie der Partie einmal alles durch, während am Tisch gewürfelt
/// wird (Hauptszene.Wuerfeln.cs). Sie kommt aus dem Spielstand, teilt also nichts mit der echten Partie, und verfällt danach. Ohne Godot, damit sie im
/// Hintergrund und in den Tests läuft.
/// </summary>
public static class Startprobe
{
    /// <summary>Spielt die Kopie bis in die zweite Minute der Partie. Falsch, wenn ein Schritt nicht ging (dann ist nur weniger vorgewärmt).</summary>
    public static bool Durchspielen(string spielstand)
    {
        var (sim, _) = Speicherung.Laden(spielstand);
        if (sim.Wirtschaft is not { Startreihenfolge: { } s } w) return false;
        while (s.Haeuser.FirstOrDefault(k => s.IstMensch(k) && s.MussWerfen(k)) is { } haus)
            if (!sim.Bote.SofortAusfuehren(haus, new StartWerfen()).Erfolg) return false;
        var mensch = s.Haeuser.First(s.IstMensch);
        while (s.AmZug is { } dran)
        {
            var (wer, was) = s.WirdGesetzt ? (mensch, new RivalSetzen()) : (dran, (Befehl?)w.Bauen.Startorte(dran).FirstOrDefault());
            if (was is null || !sim.Bote.SofortAusfuehren(wer, was).Erfolg) return false;
        }
        for (var i = 0; i < 2; i++) sim.Tick();
        return true;
    }
}
