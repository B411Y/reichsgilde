using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gefahren;

public enum Loeschphase { Aufbau, Loeschen, Abbau }
public enum Wasserquellenart { Marktbrunnen, Ziehbrunnen, Ufer }

/// <summary>Entnahmestelle auf trockenem Boden. Bei Gewässern dient der Name als Kartenkennung.</summary>
public sealed record Wasserquelle(Wasserquellenart Art, string Kennung, int Kantenindex, Kartenort Ort);

/// <summary>Ein Platzpaar, von der Quelle zum Haus gezählt. Leer läuft in umgekehrter Richtung.</summary>
public readonly record struct Kettenplatz(Kartenort Voll, Kartenort Leer);

/// <summary>Lesebild eines Ursprungsbrandes. BrandId und Start (Einschlagminute) identifizieren ihn zusammen.
/// Ende ist der Beginn der Glut. Der Weg läuft von der Quelle zum Schüttplatz.</summary>
public sealed record Eimerkette(string BrandId, long Start, long Ende, Loeschphase Phase, Wasserquelle Quelle,
    IReadOnlyList<Kartenort> Weg, IReadOnlyList<Kettenplatz> Plaetze, int Traeger, double LieferabstandSekunden, int Geliefert);

/// <summary>Einmal beim Einschlag festgelegt. Auch nach einem Umbau bleibt beim Laden derselbe Weg gültig.</summary>
public sealed record Loeschplan(Wasserquelle Quelle, IReadOnlyList<Kartenort> Weg, IReadOnlyList<Kettenplatz> Plaetze, double Traegerweg)
{
    // Anmarsch der ersten Geber mit Last aus 12 m, Aufstellen und erster Schwall.
    internal static readonly int Aufbau = (int)Math.Ceiling((12 / 0.95 + 0.5 + 1.3) / Taktgeber.SekundenJeSpielminute);
    internal const int Abbau = 6;
    internal int Traeger => Traegerweg <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(Traegerweg / 5), 2, 4);

    // Ein Umlauf umfasst den vollen Hinweg, den leeren Rückweg und vier Sekunden Füllen und Wechsel.
    internal double Lieferabstand => Traeger == 0 ? 2 : Math.Max(2, (Traegerweg / 0.95 + Traegerweg / 2.6 + 4) / Traeger);

    internal int Eimer(long minuten)
    {
        if (minuten < Aufbau) return 0;
        var sekunden = (minuten - Aufbau) * Taktgeber.SekundenJeSpielminute;
        var takt = 1 + (int)(sekunden / 2);
        // Mitgebrachte Eimer an jedem zweiten Platz. Der erste Nachschub muss erst bis zum Haus gelangen.
        var vorrat = Math.Max(1, Plaetze.Count / 2);
        var nachschub = sekunden - (Traegerweg / 0.95 + 2 + Plaetze.Count - 1);
        return Math.Min(takt, vorrat + (nachschub < 0 ? 0 : 1 + (int)(nachschub / Lieferabstand)));
    }

    /// <summary>Erste Minute, zu der Zeit und ausgeschüttete Eimer zusammen die gewürfelte Dauer erreichen.
    /// Wie bei der Schwere gilt die Dauer vor dem zusätzlichen Wächterbonus.</summary>
    internal int Loeschdauer(int dauer, int minimum)
    {
        int von = minimum, bis = dauer;
        while (von < bis)
        {
            var mitte = von + (bis - von) / 2;
            if (mitte + Eimer(mitte - 1) >= dauer) bis = mitte;
            else von = mitte + 1;
        }
        return bis;
    }

    internal Eimerkette Lesen(Blitzeinschlag e, long jetzt)
    {
        var phase = jetzt >= e.BrandEnde ? Loeschphase.Abbau :
            jetzt - e.Minute < Aufbau ? Loeschphase.Aufbau : Loeschphase.Loeschen;
        return new(e.Ziel.Kennung, e.Minute, e.BrandEnde, phase, Quelle, Weg, Plaetze, Traeger, Lieferabstand,
            Eimer(Math.Min(jetzt, e.BrandEnde - 1) - e.Minute));
    }
}
