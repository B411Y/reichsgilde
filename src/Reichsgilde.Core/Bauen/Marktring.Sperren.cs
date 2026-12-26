namespace Reichsgilde.Core.Bauen;

// Der Ring (Regel 5 der Marktbuchungen): Welche Zeitabstände zwischen zwei Bewegungen verboten sind, weil sich die Wagen sonst berührten.
//
// Zwei Stellen gehören zusammen, wenn sie näher als die halbe Summe der Breiten + 0,10 m liegen. Eine Stelle ist belegt von der Nase bis zum Heck, bei
// gleicher Richtung (unter 60 Grad) noch 1,50 m dahinter, am Halt 20 Minuten vor der Abfahrt und nach der Ankunft. Diese Abstände gelten für jede Standzeit:
// Wer länger am selben Halt steht, den trennt Regel 1 (ein Halt gehört einem Karren), an allen anderen Halten kommt jeder Wagen vorbei.
public sealed partial class Marktring
{
    /// <summary>Verbotene Zeitabstände „Zeit der ersten minus Zeit der zweiten Bewegung“ in Minuten (Ankunft am Halt, Abfahrt vom Halt bzw. bei einer
    /// Durchfahrt die Minute an der Platzkante hinein).</summary>
    public readonly record struct Sperre(double Von, double Bis);

    private const double Seitenluft = 0.10, Folgeabstand = 1.50, Haltminuten = 20;

    private readonly record struct Stelle(double X, double Z, double Rx, double Rz, double Von, double Bis, double BisGleich);

    private readonly Dictionary<(Karrenklasse, int, int, int, Karrenklasse, int, int, int, double, double), IReadOnlyList<Sperre>> _sperren = new();

    /// <summary>Die verbotenen Zeitabstände zweier Bewegungen, wenn beide Karrenarten ihr Tempo mal <paramref name="tempofaktor"/> fahren (Prüfung gegen die Tafel).</summary>
    internal IReadOnlyList<Sperre> Sperren(Ringbewegung a, Ringbewegung b, double tempofaktor)
    {
        double Tempo(Karrenklasse k) => (k == Karrenklasse.Pferdekarren ? 0.8 : 1.3) * tempofaktor * 900 / 1140;
        return Sperren(a, Tempo(a.Art), b, Tempo(b.Art));
    }

    /// <summary>Die verbotenen Zeitabstände (ohne die eine Minute Zuschlag an jedem Ende). Je Paar einmal gerechnet und dann gemerkt.</summary>
    /// <param name="meterA">Meter je Spielminute der ersten Bewegung.</param>
    public IReadOnlyList<Sperre> Sperren(Ringbewegung a, double meterA, Ringbewegung b, double meterB)
    {
        lock (_sperre)
        {
            var schluessel = (a.Art, a.Von, a.Halt, a.Nach, b.Art, b.Von, b.Halt, b.Nach, meterA, meterB);
            if (!_sperren.TryGetValue(schluessel, out var s)) _sperren[schluessel] = s = SperrenRechnen(a, meterA, b, meterB);
            return s;
        }
    }

    private static IReadOnlyList<Sperre> SperrenRechnen(Ringbewegung a, double meterA, Ringbewegung b, double meterB)
    {
        var (sa, sb) = (Stellen(a, meterA), Stellen(b, meterB));
        var nah = (Karrenmasse.Von(a.Art).Breite + Karrenmasse.Von(b.Art).Breite) / 2 + Seitenluft;
        var liste = new List<(double Von, double Bis)>();
        foreach (var p in sa)
            foreach (var q in sb)
            {
                var (dx, dz) = (p.X - q.X, p.Z - q.Z);
                if (dx * dx + dz * dz >= nah * nah) continue;
                var gleich = p.Rx * q.Rx + p.Rz * q.Rz > 0.5;
                liste.Add((q.Von - (gleich ? p.BisGleich : p.Bis), (gleich ? q.BisGleich : q.Bis) - p.Von));
            }
        liste.Sort((x, y) => x.Von != y.Von ? x.Von.CompareTo(y.Von) : x.Bis.CompareTo(y.Bis));
        var ergebnis = new List<Sperre>();
        foreach (var (von, bis) in liste)
        {
            if (ergebnis.Count > 0 && von <= ergebnis[^1].Bis) ergebnis[^1] = new Sperre(ergebnis[^1].Von, Math.Max(ergebnis[^1].Bis, bis));
            else ergebnis.Add(new Sperre(von, bis));
        }
        return ergebnis;
    }

    /// <summary>Die Stellen einer Bewegung alle 0,25 m mit der Zeit, in der sie belegt sind (Minuten gegen den Anker der Bewegung).</summary>
    private static List<Stelle> Stellen(Ringbewegung b, double meterJeMinute)
    {
        var m = Karrenmasse.Von(b.Art);
        var (vorn, hinten) = (m.Vorn, m.Laenge - m.Vorn);
        var anker = b.Nach < 0 ? b.Laenge : 0;
        var p = b.Punkte;
        var liste = new List<Stelle>();
        for (var i = 0; i < p.Count; i++)
        {
            var s = i * Raster;
            if (s > b.Laenge + 1e-9) break;
            var (rx, rz) = SinCos(p[i].Blick);
            var weg = s - anker;
            var (von, bis) = ((weg - vorn) / meterJeMinute, (weg + hinten) / meterJeMinute);
            var gleich = bis + Folgeabstand / meterJeMinute;
            if (b.Nach < 0 && weg >= -hinten) (bis, gleich) = (Haltminuten, Haltminuten);   // steht am Halt noch darauf
            if (b.Von < 0 && s <= vorn) von = -Haltminuten;                                 // stand schon darauf
            liste.Add(new Stelle(p[i].X, p[i].Z, rx, -rz, von, bis, gleich));
        }
        if (b.Nach < 0)
        {
            // der Wagen vor dem Zugpunkt am Halt
            var e = liste[^1];
            for (var x = Raster; x <= vorn + 0.01; x += Raster)
                liste.Add(e with { X = e.X + x * e.Rx, Z = e.Z + x * e.Rz, Von = (x - vorn) / meterJeMinute, Bis = Haltminuten, BisGleich = Haltminuten });
        }
        if (b.Von < 0)
        {
            // der Wagen hinter dem Zugpunkt am Halt
            var e = liste[0];
            for (var x = hinten; x > 0.01; x -= Raster)
                liste.Add(e with
                {
                    X = e.X - x * e.Rx, Z = e.Z - x * e.Rz, Von = -Haltminuten, Bis = (hinten - x) / meterJeMinute, BisGleich = (hinten - x + Folgeabstand) / meterJeMinute,
                });
        }
        return liste;
    }
}
