using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Eine Zeile im Fenster „Die Reihenfolge“.</summary>
/// <param name="Platz">Platz in der Reihenfolge ab 1.</param>
/// <param name="Wuerfe">Je Runde die Augen (null: in dieser Runde nicht dabei).</param>
public sealed record WuerfelZeile(Konto Haus, int Platz, IReadOnlyList<Augen?> Wuerfe);

/// <summary>Ein Eintrag der Leiste „wer ist dran“.</summary>
public sealed record LeistenEintrag(Konto Haus, bool Steht, bool Dran);

/// <summary>
/// Die Logik hinter der Anzeige des Würfelns um die Startplätze (<see cref="WuerfelAnzeige"/>) ohne Godot, damit sie getestet werden kann.
/// Sie liest nur die Abfragen der <see cref="Startreihenfolge"/>; die Würfe sind erst zu sehen, wenn die Reihenfolge feststeht.
/// </summary>
public static class Wuerfeltafel
{
    /// <summary>„Meier“, „Pasch“ oder die beiden Augen.</summary>
    public static string Benennung(Augen a) => a.IstMeier ? "Meier" : a.IstPasch ? "Pasch" : $"{a.Hoch} und {a.Tief}";

    /// <summary>Um wie viel das Fenster „Die Reihenfolge“ kleiner gezeichnet wird, damit es mit Abstand zum Bildrand ins Bild passt (1: gar nicht).</summary>
    /// <param name="seite">Abstand links und rechts (dort steht das „?“).</param>
    /// <param name="rand">Abstand oben und unten.</param>
    public static float Verkleinerung(float breite, float hoehe, float bildBreite, float bildHoehe, float seite, float rand) =>
        Math.Min(1f, Math.Min((bildBreite - 2 * seite) / breite, (bildHoehe - 2 * rand) / hoehe));

    /// <summary>
    /// Eine geladene Partie steht in der Pause des Spielers. Mitten in der Platzwahl geht die Pause hier gleich weg: Dort hält das Spiel die Zeit selbst an, und Leertaste und
    /// Pausenknopf wirken nicht. Bliebe sie, stünde die Zeit auch nach dem letzten Gebäude, und die Bürger, die mit dem ersten Takt einziehen, kämen nie.
    /// </summary>
    public static void PauseNachDemLaden(Simulation simulation, Konto spieler)
    {
        if (simulation.Wirtschaft is { } w && (w.StartreihenfolgeOffen || w.Bauen.StartwahlVon(spieler) is not null)) simulation.Takt.IstPausiert = false;
    }

    /// <summary>
    /// Die Bürger ziehen mit dem ersten Takt der Partie ein. Steht die Zeit in der Pause des Spielers, käme er nie: Das Spielmenü ging gleich nach dem letzten Gebäude auf, oder
    /// der geladene Stand ist dort gespeichert. Der Einzug lässt die Pause darum bis zu diesem Takt ruhen. Wahr: Danach muss sie wieder gelten.
    /// </summary>
    public static bool PauseRuhenLassen(Taktgeber takt)
    {
        var pause = takt.Spielerpause;
        takt.IstPausiert = false;
        return pause;
    }

    /// <summary>Alle Häuser in ihrer Reihenfolge mit allen Würfen; leer, solange gewürfelt wird.</summary>
    public static IReadOnlyList<WuerfelZeile> Zeilen(Startreihenfolge s) =>
        s.Reihenfolge.Select((haus, i) => new WuerfelZeile(haus, i + 1, Enumerable.Range(1, s.FertigeRunden).Select(r => s.EigenerWurf(haus, r)?.Augen).ToList())).ToList();

    /// <summary>Die Reihenfolge des Setzens; leer, solange gewürfelt wird. „Steht“: Wohnhaus und Betrieb sind gesetzt.</summary>
    public static IReadOnlyList<LeistenEintrag> Leiste(Startreihenfolge s)
    {
        var amZug = s.AmZug;
        var reihe = s.Reihenfolge;
        return reihe.Select(haus => new LeistenEintrag(haus, s.Setzungen.Count(x => x.Haus == haus) >= 2, haus == amZug)).ToList();
    }
}

/// <summary>
/// Das Tempo der Rivalen beim Setzen: nach dem letzten Ereignis eine kurze Pause, dann genau ein <see cref="RivalSetzen"/>. Zwei Gebäude je
/// Rivale ergeben mit der Vorgabe rund 2 Sekunden.
/// </summary>
public sealed class Setztakt
{
    private double _gewartet;

    public Setztakt(double pauseSekunden) => Pause = pauseSekunden;

    public double Pause { get; }

    /// <summary>Jedes Bild. True genau dann, wenn jetzt gesetzt werden soll; die Uhr beginnt dann von vorn.</summary>
    public bool Faellig(double delta, bool darf)
    {
        if (!darf)
        {
            _gewartet = 0;
            return false;
        }
        _gewartet += delta;
        if (_gewartet < Pause) return false;
        _gewartet = 0;
        return true;
    }
}
