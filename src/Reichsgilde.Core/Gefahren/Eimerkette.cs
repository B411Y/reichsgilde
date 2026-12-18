using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gefahren;

public enum Loeschphase { Aufbau, Loeschen, Abbau }
public enum Wasserquellenart { Marktbrunnen, Ziehbrunnen, Ufer }

/// <summary>Entnahmestelle auf trockenem Boden. Bei Gewässern dient der Name als Kartenkennung.</summary>
public sealed record Wasserquelle(Wasserquellenart Art, string Kennung, int Kantenindex, Kartenort Ort);

/// <summary>Standplatz am Wasserweg und benachbarter Wegpunkt für den Leergutläufer.</summary>
public readonly record struct Kettenplatz(Kartenort Voll, Kartenort Leer);

/// <summary>Lesebild eines Ursprungsbrandes. BrandId und Start (Einschlagminute) identifizieren ihn zusammen.
/// Ende ist der Beginn der Glut. Der Weg läuft von der Quelle zum Schüttplatz.</summary>
public sealed record Eimerkette(string BrandId, long Start, long Ende, Loeschphase Phase, Wasserquelle Quelle,
    IReadOnlyList<Kartenort> Weg, IReadOnlyList<Kettenplatz> Plaetze, int Traeger, double LieferabstandSekunden, int Geliefert)
{
    // Lange Ketten reichen zügiger weiter, Schöpfen und Ausguss behalten ihren Takt.
    public static double Weitergabe(int anzahl, EimerketteDaten daten) =>
        daten.SchwallSekunden / 2 * Math.Clamp((double)daten.PlaetzeJeReihe / anzahl, 0.6, 1);

    // Vom Beginn des Schöpfens bis zum Abwurf, einschließlich Ausholen.
    public static double Vorlauf(int anzahl, EimerketteDaten daten) =>
        1.6 * daten.SchwallSekunden + Math.Max(0, anzahl - 2) * Weitergabe(anzahl, daten);

    public Brandhilfe? Hilfe { get; init; }
}

/// <summary>Einmal beim Einschlag festgelegt. Auch nach einem Umbau bleibt beim Laden derselbe Weg gültig.</summary>
internal sealed record Loeschplan(Wasserquelle Quelle, IReadOnlyList<Kartenort> Weg, IReadOnlyList<Kettenplatz> Plaetze, double Traegerweg, EimerketteDaten Daten)
{
    internal Brandhilfe? Hilfe { get; init; }
    private int Aufbau => Hilfe?.AufbauMinuten ?? Daten.AufbauMinuten;

    // Die frühere Reihenlänge bestimmt nur noch den Einzugsbereich je Läufer.
    internal int Traeger => Plaetze.Count == 1 ? 0 : Plaetze.Count <= Daten.PlaetzeJeReihe ? 1 :
        Math.Clamp((int)Math.Ceiling((Plaetze.Count - 1.0) / (Daten.PlaetzeJeReihe - 1)), Daten.TraegerMin, Daten.TraegerMax);

    // Auch bei einem kurzen Rückweg muss der Knecht den Eimer wechseln
    // und die volle Seillänge ab- und aufwickeln können.
    internal double Lieferabstand
    {
        get
        {
            var umlauf = Traeger == 0 ? 2 * Daten.SchwallSekunden :
                Math.Max(1.5 * Daten.SchwallSekunden, (2 * Traegerweg / Daten.TempoLeer + Daten.UmlaufSekunden) / Traeger);
            return Quelle.Art == Wasserquellenart.Ufer ? umlauf : Math.Max(6.6, umlauf);
        }
    }

    internal int Eimer(long minuten)
    {
        if (minuten < Aufbau) return 0;
        var sekunden = (minuten - Aufbau) * Taktgeber.SekundenJeSpielminute;
        return 1 + (int)Math.Floor((sekunden + 1e-8) / Lieferabstand);
    }

    /// <summary>Erste Minute, zu der Zeit und ausgeschüttete Eimer zusammen die gewürfelte Dauer erreichen.
    /// Wie bei der Schwere gilt die Dauer vor dem zusätzlichen Wächterbonus.</summary>
    internal int Loeschdauer(int dauer, int minimum)
    {
        int von = minimum, bis = dauer;
        while (von < bis)
        {
            var mitte = von + (bis - von) / 2;
            if (mitte + Eimer(mitte - 1) * Daten.MinutenJeEimer >= dauer) bis = mitte;
            else von = mitte + 1;
        }
        return bis;
    }

    internal LoeschplanStand Sichern()
    {
        static LoeschortStand Ort(Kartenort p) => new(p.X, p.Z);
        return new(new(Quelle.Art, Quelle.Kennung, Quelle.Kantenindex, Ort(Quelle.Ort)),
            Weg.Select(Ort).ToList(), Plaetze.Select(p => new KettenplatzStand(Ort(p.Voll), Ort(p.Leer))).ToList(), Traegerweg) { Hilfe = Hilfe };
    }

    internal static Loeschplan Laden(LoeschplanStand stand, EimerketteDaten daten)
    {
        static Kartenort Ort(LoeschortStand p) => new(p.X, p.Z);
        var q = stand.Quelle;
        var quelle = new Wasserquelle(q.Art, q.Kennung, q.Kantenindex, Ort(q.Ort));
        var weg = stand.Weg.Select(Ort).ToList();
        // Alte Doppelreihen beginnen seitlich oder erst unterwegs. Den gespeicherten
        // Weg ohne neue Kartensuche nutzen. Die alte Helferliste passt hier nicht mehr.
        if (stand.Plaetze.Count > 0 && Ort(stand.Plaetze[0].Voll) != quelle.Ort)
            return Loeschweg.Aufstellen(quelle, weg, daten, null);
        return new(quelle, weg.AsReadOnly(),
            stand.Plaetze.Select(p => new Kettenplatz(Ort(p.Voll), Ort(p.Leer))).ToList().AsReadOnly(), stand.Traegerweg, daten) { Hilfe = stand.Hilfe };
    }

    internal Eimerkette Lesen(Blitzeinschlag e, long jetzt)
    {
        var phase = jetzt >= e.BrandEnde ? Loeschphase.Abbau :
            jetzt - e.Minute < Aufbau ? Loeschphase.Aufbau : Loeschphase.Loeschen;
        return new(e.Ziel.Kennung, e.Minute, e.BrandEnde, phase, Quelle, Weg, Plaetze, Traeger, Lieferabstand,
            Eimer(Math.Min(jetzt, e.BrandEnde - 1) - e.Minute)) { Hilfe = Hilfe };
    }
}
