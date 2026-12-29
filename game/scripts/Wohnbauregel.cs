using System;
using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>
/// Der Bau der Wohnhäuser über viele Bilder (Stadtansicht.Wohnviertel.cs, Hauptszene.Einzug.cs): wie lange je Bild gebaut wird und wie lange der
/// Ladebildschirm darauf wartet. Ohne Godot, damit ein Test es prüft (WohnbauregelTests.cs).
/// </summary>
public static class Wohnbauregel
{
    /// <summary>Hinter dem Ladebild: Nach so vielen Millisekunden beginnt in diesem Bild kein weiterer Teil. Lang genug, dass die Bilder dazwischen kaum aufhalten.</summary>
    public const double Verdeckt = 100;

    /// <summary>Ohne Ladebild, im laufenden Spiel (wie die Baustellen, Stadtansicht.Bauauftrag.cs).</summary>
    public const double Sichtbar = 8;

    /// <summary>Ein Teil ist getan, der nächste darf im selben Bild folgen.</summary>
    public const int Getan = 0;

    /// <summary>Der Bau wartet auf etwas, in diesem Bild geht es nicht weiter.</summary>
    public const int Wartet = 1;

    /// <summary>
    /// Ein Bild lang bauen: mindestens ein Teil, dann weitere, bis das Budget verbraucht ist oder ein Teil wartet. <c>false</c>: Alles steht.
    /// Der letzte angefangene Teil darf das Budget überziehen, er lässt sich nicht unterbrechen.
    /// </summary>
    /// <param name="vergangen">Millisekunden seit dem Beginn der Arbeit in diesem Bild.</param>
    public static bool Weiter(IEnumerator<int> teile, double budget, Func<double> vergangen)
    {
        do
            if (!teile.MoveNext()) return false;
        while (teile.Current == Getan && vergangen() < budget);
        return true;
    }

    /// <summary>
    /// Wartet der Ladebildschirm noch auf die Häuser? Ein begonnener Bau darf dauern, solange er will, denn das Fenster bleibt dabei bedienbar.
    /// Die Grenze gilt nur, wenn er gar nicht erst beginnt.
    /// </summary>
    /// <param name="steht">Alle Wohnhäuser stehen (oder der Bau ist gescheitert und gemeldet).</param>
    /// <param name="imBau">Der Bau hat begonnen.</param>
    /// <param name="vergeben">Der Kern hat die Häuser vergeben.</param>
    /// <param name="sekunden">Seit der Freigabe des Baus.</param>
    public static bool Warten(bool steht, bool imBau, bool vergeben, double sekunden, double grenze) =>
        !steht && (imBau || (vergeben && sekunden < grenze));

    /// <summary>So lange (Millisekunden) wartet der Ladebildschirm höchstens darauf, dass die Gärten zu den fertigen Häusern passen; der Rest kommt im Spiel.</summary>
    public const double GaertenHoechstens = 1500;

    /// <summary>Wartet der Ladebildschirm noch auf die Gärten? Meist sind sie schon fertig, wenn die Körper der Passanten es sind. Wer beendet, wartet nie darauf.</summary>
    public static bool GaertenWarten(bool offen, bool wirdBeendet, double millisekunden) => offen && !wirdBeendet && millisekunden < GaertenHoechstens;

    /// <summary>
    /// Hört der Aufbau vor dem nächsten Teil auf? Beim Beenden, solange noch Häuser fehlen. Stehen sie schon, läuft das Laden wie überall zu Ende (<see cref="Beendenregel"/>).
    /// </summary>
    public static bool Aufgeben(bool wirdBeendet, bool haeuserOffen) => wirdBeendet && haeuserOffen;
}
