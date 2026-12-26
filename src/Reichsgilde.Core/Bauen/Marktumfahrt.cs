using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Der Weg der Karren über einen Marktplatz (KW-22): Die Straßen treffen sich in der Mitte des Platzes, dort steht der Brunnen. Führt eine Fahrt hindurch, wird
/// ihr Stück auf dem Platz durch feste Stützpunkte ersetzt: von Norden nach Süden (und zurück) westlich zwischen Brunnen und Ständen hindurch, sonst außen um
/// Stände und Bänke herum, auf der kürzeren Seite. Eine Fahrt, die am Platz endet, bleibt unverändert (sie hält vor dem Pflaster, <see cref="Karrenweg.BisZumHalt"/>).
/// Die Stützpunkte gelten für das Modell <c>marktplatz</c> (Meter bei Maßstab 1, x nach Osten, z nach Süden, gedreht wie der Platz); die Stellplätze am Alten Markt
/// in Köln liegen östlich davon. Nur Grundrechenarten und die Drehung des Platzes, ohne Zufall.
/// </summary>
internal static class Marktumfahrt
{
    /// <summary>Kommt eine Fahrt der Platzmitte näher (Meter), führt sie durch den Brunnen und wird umgeleitet.</summary>
    internal const double Nah = 4.5;

    /// <summary>Im Süden ist die Runde zwischen Stand und Kreuz bzw. Bank eng: Von Westen nach Osten geht es über Norden, wenn das höchstens so viele Meter weiter ist.</summary>
    private const double SuedenEng = 5, EngAb = 8;

    /// <summary>Höchstens so weit neben der Achse des Platzes (Meter) gilt eine Straße als Nord- bzw. Südzufahrt des Durchgangs.</summary>
    private const double Zufahrt = 3.5;

    /// <summary>Von Norden nach Süden: neben dem Stand vor der Nordstraße vorbei, westlich um den Brunnen, zwischen den beiden südlichen Ständen hinaus.</summary>
    private static readonly Kartenort[] Durchgang =
        [new(-3.8, -10.8), new(-4.4, -8.9), new(-4.4, -4.6), new(-4.9, -0.5), new(-4.4, 2.2), new(-2.6, 4.5), new(-0.1, 5.9), new(0.8, 9)];

    /// <summary>Einmal außen herum, von Westen über Süden, Osten und Norden: außerhalb der Stände und Bänke, im Südwesten zwischen Marktkreuz und Stand hindurch. Ein
    /// Handkarren auf der rechten Spur passt dort knapp (im Südwesten und Südosten fehlen je nach Richtung einige Zentimeter), breitere Wagen streifen.</summary>
    private static readonly Kartenort[] Runde =
    [
        new(-12.8, 2.1), new(-12.1, 3.8), new(-11.1, 5.3), new(-9.5, 7.3), new(-7.4, 9.2), new(-5.6, 10.6), new(-2.6, 12),
        new(2.6, 12.2), new(5.2, 10.9), new(7.5, 8.6), new(9.8, 6.8), new(11.2, 5.3), new(12.1, 3.8), new(12.7, 1.8),
        new(13.2, -4.8), new(12.3, -8), new(10.4, -10.9), new(7.6, -12.4), new(2.6, -12.8),
        new(-2.6, -12.8), new(-7.7, -12.4), new(-10.5, -10.9), new(-12.4, -8), new(-13.2, -4.8),
    ];

    /// <summary>Die Fahrt um den Brunnen dieses Marktplatzes herum; dieselbe, wenn sie ihm nicht nahe kommt oder am Platz beginnt oder endet.</summary>
    internal static Netzfahrt Um(Netzfahrt fahrt, Kartengebaeude markt, Gelaendeform gelaende)
    {
        var p = fahrt.Punkte;
        if (p.Count < 2 || markt.Baustein?.Groesse is not { Length: 2 }) return fahrt;
        var halt = Karrenweg.Halt(markt);
        if (p[0].Abstand(halt.Mitte) < Nah || p[^1].Abstand(halt.Mitte) < Nah) return fahrt;
        var (naechstes, abstand) = (0, double.MaxValue);
        for (var i = 0; i + 1 < p.Count; i++)
            if (halt.Mitte.Abstand(Auf(p[i], p[i + 1], halt.Mitte)) is var d && d < abstand) (naechstes, abstand) = (i, d);
        if (abstand >= Nah) return fahrt;

        // Wo die Fahrt das Quadrat des Halts betritt und verlässt (Stück und Anteil darauf); beginnt oder endet sie darin, dort
        var (ein, tEin) = (0, 0.0);
        for (var i = naechstes; i >= 0; i--)
            if (Karrenweg.Randabstand(p[i], halt) >= halt.Halb) { (ein, tEin) = (i, Rand(p[i], p[i + 1])); break; }
        var (aus, tAus) = (p.Count - 2, 1.0);
        for (var i = naechstes + 1; i < p.Count; i++)
            if (Karrenweg.Randabstand(p[i], halt) >= halt.Halb) { (aus, tAus) = (i - 1, 1 - Rand(p[i], p[i - 1])); break; }
        var (start, ziel) = (Zwischen(p[ein], p[ein + 1], tEin), Zwischen(p[aus], p[aus + 1], tAus));

        var massstab = markt.Massstab;
        Kartenort Lokal(Kartenort o)
        {
            var l = Kartengeometrie.Dreh(o.X - halt.Mitte.X, o.Z - halt.Mitte.Z, -halt.DrehungGrad);
            return new Kartenort(l.X / massstab, l.Z / massstab);
        }
        Kartenort Welt(Kartenort o)
        {
            var w = Kartengeometrie.Dreh(o.X * massstab, o.Z * massstab, halt.DrehungGrad);
            return new Kartenort(halt.Mitte.X + w.X, halt.Mitte.Z + w.Z);
        }
        var umweg = Karrenweg.Gerade(Stuetzpunkte(Lokal(start), Lokal(ziel)).Select(Welt).Prepend(start).Append(ziel).ToList(), gelaende);

        // Davor und dahinter die Fahrt wie sie war, die angeschnittenen Stücke anteilig; die Stücke auf dem Platz gehören zu keinem Weg der Karte
        var stuecke = fahrt.Stuecke.Take(ein).ToList();
        var punkte = p.Take(ein + 1).ToList();
        Dazu(fahrt.Stuecke[ein], tEin, start);
        stuecke.AddRange(umweg.Stuecke);
        punkte.AddRange(umweg.Punkte.Skip(1));
        Dazu(fahrt.Stuecke[aus], 1 - tAus, p[aus + 1]);
        stuecke.AddRange(fahrt.Stuecke.Skip(aus + 1));
        punkte.AddRange(p.Skip(aus + 2));
        return new Netzfahrt(stuecke, punkte);

        void Dazu(Fahrtstueck s, double anteil, Kartenort bis)
        {
            if (s.Laenge * anteil <= 1e-9) return;
            stuecke.Add(s with { Laenge = s.Laenge * anteil, Anstieg = s.Anstieg * anteil });
            punkte.Add(bis);
        }

        // Anteil der Strecke, bei dem sie von außen den Rand des Halts erreicht (halbiert wie in Karrenweg.BisZumHalt)
        double Rand(Kartenort aussen, Kartenort innen)
        {
            double klein = 0, gross = 1;
            for (var n = 0; n < 50; n++)
            {
                var t = (klein + gross) / 2;
                if (Karrenweg.Randabstand(Zwischen(aussen, innen, t), halt) >= halt.Halb) klein = t; else gross = t;
            }
            return klein;
        }
    }

    /// <summary>Die Stützpunkte zwischen Eintritt und Austritt (alles in Metern des Platzmodells).</summary>
    private static IEnumerable<Kartenort> Stuetzpunkte(Kartenort start, Kartenort ziel)
    {
        if (Math.Abs(start.X) <= Zufahrt && Math.Abs(ziel.X) <= Zufahrt && Math.Abs(start.Z) > Durchgang[^1].Z && Math.Abs(ziel.Z) > Durchgang[^1].Z && start.Z > 0 != ziel.Z > 0)
            return start.Z < 0 ? Durchgang : Durchgang.Reverse();
        var n = Runde.Length;
        var (a, b) = (Kante(start), Kante(ziel)); // Kante i führt von Punkt i nach Punkt i + 1
        if (a == b) return [];
        var vor = Enumerable.Range(1, (b - a + n) % n).Select(i => Runde[(a + i) % n]).ToList();
        var zurueck = Enumerable.Range(0, (a - b + n) % n).Select(i => Runde[(a - i + n) % n]).ToList();
        return Lang(vor) <= Lang(zurueck) ? vor : zurueck;

        double Lang(List<Kartenort> l)
        {
            var summe = start.Abstand(l[0]) + l[^1].Abstand(ziel) + (l.Any(p => p.Z > EngAb) ? SuedenEng : 0);
            for (var i = 1; i < l.Count; i++) summe += l[i - 1].Abstand(l[i]);
            return summe;
        }

        int Kante(Kartenort o)
        {
            var (best, abstand) = (0, double.MaxValue);
            for (var i = 0; i < n; i++)
                if (o.Abstand(Auf(Runde[i], Runde[(i + 1) % n], o)) is var d && d < abstand) (best, abstand) = (i, d);
            return best;
        }
    }

    /// <summary>Der nächste Punkt der Strecke a–b zu <paramref name="o"/>.</summary>
    private static Kartenort Auf(Kartenort a, Kartenort b, Kartenort o)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var l2 = dx * dx + dz * dz;
        return Zwischen(a, b, l2 <= 0 ? 0 : Math.Clamp(((o.X - a.X) * dx + (o.Z - a.Z) * dz) / l2, 0, 1));
    }

    private static Kartenort Zwischen(Kartenort a, Kartenort b, double t) => new(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
}
