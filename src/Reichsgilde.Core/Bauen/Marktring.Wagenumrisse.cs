using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// Der ganze Pferdewagen auf einer Bahn: Zug und Kasten laufen dem Zugpunkt nach und schneiden die Bögen innen. Maße und Schleppkurve wie im Bild
// (game/scripts/Wegbogen.cs, Gespann und Umrisse) – die Kartenprüfung misst damit den Freiraum.
public sealed partial class Marktring
{
    /// <summary>Deichsel (Zugpunkt bis Drehpunkt), Radstand (0: eine Achse) und die Rechtecke von Kasten (ab der Hinterachse) und Zug (ab dem Drehpunkt).</summary>
    private readonly record struct Wagenbau(double Deichsel, double Radstand, double KastenHinten, double KastenVorn, double KastenBreite, double ZugBreite)
    {
        public static Wagenbau Von(Karrenklasse art) => art == Karrenklasse.Pferdekarren ? new(3.94, 0, 1.75, 1.75, 2.2, 1.2) : new(4.265, 2.2, 1.22, 2.9, 2.4, 2.4);
    }

    /// <summary>Alle Rechtecke, die Pferdekarren und große Wagen auf dem Platz einnehmen: hinein zu jedem Halt, vom Halt hinaus und hindurch (für <see cref="Marktmitte"/>).</summary>
    internal IEnumerable<IReadOnlyList<Kartenort>> Befahren()
    {
        foreach (var art in new[] { Karrenklasse.Pferdekarren, Karrenklasse.GrosserWagen })
            for (var a = 0; a < Anschluesse.Count; a++)
            {
                for (var halt = 0; halt < LangeHalte; halt++)
                {
                    foreach (var r in Umrisse(Bewegung(art, a, halt, -1))) yield return r;
                    foreach (var r in Umrisse(Bewegung(art, -1, halt, a))) yield return r;
                }
                for (var nach = 0; nach < Anschluesse.Count; nach++)
                    foreach (var r in Umrisse(Bewegung(art, a, -1, nach))) yield return r;
            }

        static List<IReadOnlyList<Kartenort>> Umrisse(Ringbewegung b) => Wagenumrisse(b.Ganz, b.Art, 0, b.Ganz.Laenge);
    }

    /// <summary>
    /// Kasten und Zug eines Pferdewagens auf seiner Bahn, je halben Meter von <paramref name="von"/> bis <paramref name="bis"/> (Meter des Zugpunkts). Am Anfang der
    /// Bahn steht er gerade dahinter. <paramref name="nah"/>: nur Stellen, deren Zugpunkt höchstens 20 m davon entfernt ist.
    /// </summary>
    private static List<IReadOnlyList<Kartenort>> Wagenumrisse(Ringbahn bahn, Karrenklasse art, double von, double bis, Kartenort? nah = null)
    {
        var w = Wagenbau.Von(art);
        var kopf = Karrenmasse.Von(art).Vorn;
        var liste = new List<IReadOnlyList<Kartenort>>();
        var p0 = bahn.Bei(0);
        var (rs, rc) = SinCos(p0.Blick);
        var (vx, vz) = (p0.X - rs * w.Deichsel, p0.Z + rc * w.Deichsel);
        var (hx, hz) = (vx - rs * w.Radstand, vz + rc * w.Radstand);
        var naechste = Math.Max(0, von);
        const double schritt = 0.1;
        for (var i = 0; ; i++)
        {
            var s = Math.Min(i * schritt, bahn.Laenge);
            var p = bahn.Bei(s);
            var (dx, dz) = Richtung(p.X - vx, p.Z - vz);
            (vx, vz) = (p.X - dx * w.Deichsel, p.Z - dz * w.Deichsel);
            var (kx, kz) = (dx, dz);
            if (w.Radstand > 0)
            {
                (kx, kz) = Richtung(vx - hx, vz - hz);
                (hx, hz) = (vx - kx * w.Radstand, vz - kz * w.Radstand);
            }
            else (hx, hz) = (vx, vz);
            if (s >= naechste - 1e-9 && s <= bis + 1e-9)
            {
                naechste += 0.5;
                if (nah is not { } n || n.Abstand(new Kartenort(p.X, p.Z)) <= 20)
                {
                    liste.Add(Rechteck(hx, hz, kx, kz, w.KastenHinten, w.KastenVorn, w.KastenBreite));
                    liste.Add(Rechteck(vx, vz, dx, dz, 0, w.Deichsel + kopf, w.ZugBreite));
                }
            }
            if (s >= bahn.Laenge || s > bis) return liste;
        }

        static (double X, double Z) Richtung(double x, double z)
        {
            var l = Math.Max(Abstand(x, z), 1e-9);
            return (x / l, z / l);
        }

        static IReadOnlyList<Kartenort> Rechteck(double x, double z, double dx, double dz, double hinten, double vorn, double breite)
        {
            Kartenort Ecke(double vor, double quer) => new(x + dx * vor - dz * quer, z + dz * vor + dx * quer);
            return new[] { Ecke(vorn, -breite / 2), Ecke(vorn, breite / 2), Ecke(-hinten, breite / 2), Ecke(-hinten, -breite / 2) };
        }
    }
}
