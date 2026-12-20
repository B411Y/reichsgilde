namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die eine Formel des Begleitschutzes (W-3, P6): Wie oft wird eine Fahrt angegriffen, und wie oft gelingt der Angriff?
/// Genutzt vom Zufallsüberfall (<see cref="Ueberfall"/>), vom bestellten Hinterhalt (<c>Unterwelt.HinterhaltAusloesen</c>)
/// und von der Vorschau der Fahrtkosten (<see cref="Kalkulation.ErwarteteFahrtkosten"/>).
///
/// Die Rechenreihenfolge ist wörtlich die alte, damit jeder Wurf bitgleich bleibt.
/// Wer einen Teil nicht mitrechnet (die Vorschau rechnet ohne Hausschutz, Nacht, Landstraße und Lebensweise),
/// schaltet ihn ausdrücklich ab: Faktor 1 bzw. <c>nacht: false</c>. Mal 1 ändert kein Bit.
/// </summary>
public static class Geleitrechnung
{
    /// <summary>Mehr Schutz als dies gibt es nicht, auch mit Eskorte und Hausschutz zusammen.</summary>
    public const double Schutzdeckel = 0.95;

    /// <summary>Chance, dass eine beladene Umlandfahrt angegriffen wird (höchstens 1).</summary>
    /// <param name="landstrassenfaktor">Wachtürme halten die Landstraße sicherer (<c>Wachwesen.Landstrassenfaktor</c>); 1 = abgeschaltet.</param>
    /// <param name="nacht">In der Dunklen Nacht mal <see cref="UeberfallDaten.FaktorNacht"/>.</param>
    public static double Angriffschance(UeberfallDaten daten, double landstrassenfaktor, bool nacht)
    {
        var chance = daten.ChanceTag * landstrassenfaktor;
        if (nacht)
            chance *= daten.FaktorNacht;
        return Math.Min(1, chance);
    }

    /// <summary>Schutz aus Eskorte und Hausschutz (Kampf des Oberhaupts), gedeckelt bei <see cref="Schutzdeckel"/>.</summary>
    public static double Schutz(double eskorte, double hausschutz) => Math.Min(Schutzdeckel, eskorte + hausschutz);

    /// <summary>
    /// Chance, dass ein Angriff gelingt: Stärke × (1 − Schutz) × Faktor der Wache × Faktor der Lebensweise.
    /// </summary>
    /// <param name="schutz">Aus <see cref="Schutz"/> oder, ohne Hausschutz und Deckel, der Schutz der Eskorte allein.</param>
    /// <param name="wacheFaktor">Geleit der Wache mit Kettenhemden (<c>Wachwesen.UeberfallFaktor</c>).</param>
    /// <param name="lebensFaktor">„Wegekundig“ (Lebensweise); 1 = abgeschaltet.</param>
    /// <param name="hoechstensEins">Zufallsüberfall und Vorschau deckeln bei 1, der bestellte Hinterhalt nicht.</param>
    public static double Erfolgschance(double staerke, double schutz, double wacheFaktor, double lebensFaktor, bool hoechstensEins)
    {
        var chance = staerke * (1 - schutz) * wacheFaktor * lebensFaktor;
        return hoechstensEins ? Math.Min(1, chance) : chance;
    }
}
