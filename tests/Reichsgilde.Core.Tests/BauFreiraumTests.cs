using KernRechteck = Reichsgilde.Core.Bauen.Rechteck;

namespace Reichsgilde.Core.Tests;

// Ob das Gerüst 20 cm weiter hinausrücken darf (BauFreiraum, S2-24). Haus: Umriss 8 × 6 m, Mitte (100, 50).
static class BauFreiraumTests
{
    static readonly (double X, double Z) Mitte = (100, 50);

    // Gedreht wie Godot Rotation.Y: X-Achse (cos, −sin), Z-Achse (sin, cos).
    static KernRechteck Streifen(int seite, double grad = 0, double streckung = 1)
    {
        double w = grad * Math.PI / 180, c = Math.Cos(w) * streckung, s = Math.Sin(w) * streckung;
        return BauFreiraum.Streifen(seite, Mitte, (c, -s), (s, c), 8, 6, 0.2);
    }

    static string? ImWeg(KernRechteck streifen, params KernRechteck[] hindernisse) => BauFreiraum.ImWeg(streifen, Mitte, hindernisse.Select(h => ("Nachbar", h)));
    static KernRechteck Kasten(double x, double z, double breite, double tiefe) => BauFreiraum.Um(x, z, 1, 0, 0, 1, breite / 2, tiefe / 2);
    static bool Nah(double a, double b) => Math.Abs(a - b) < 1e-9;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Freiraum fürs Baugerüst: der Streifen liegt vorn und links vor dem Umriss, auch gedreht und gestreckt", () =>
        {
            var v = Streifen(0);
            Pruefe.Wahr(Nah(v.X, 100) && Nah(v.Z, 53.1) && Nah(v.Breite, 7.55) && Nah(v.Tiefe, 0.2), $"vorn {v}");
            var l = Streifen(3);
            Pruefe.Wahr(Nah(l.X, 95.9) && Nah(l.Z, 50) && Nah(l.Breite, 0.2) && Nah(l.Tiefe, 5.55), $"links {l}");
            // Um 90 Grad gedreht zeigt die Vorderseite nach +X, die linke nach +Z.
            var (v90, l90) = (Streifen(0, 90), Streifen(3, 90));
            Pruefe.Wahr(Nah(v90.X, 103.1) && Nah(v90.Z, 50) && Nah(l90.X, 100) && Nah(l90.Z, 54.1), $"gedreht {v90} {l90}");
            var gross = Streifen(0, 0, 1.5);
            Pruefe.Wahr(Nah(gross.Z, 54.65) && Nah(gross.Tiefe, 0.3), $"gestreckt {gross}");
        });
        yield return ("Freiraum fürs Baugerüst: Nachbar, Weg und Garten im Streifen sperren, daneben nicht, das eigene Grundstück nie", () =>
        {
            Pruefe.Gleich(null, ImWeg(Streifen(3)));
            Pruefe.Gleich("Nachbar", ImWeg(Streifen(3), Kasten(92.9, 50, 6, 8)));  // reicht bis 95,9
            Pruefe.Gleich(null, ImWeg(Streifen(3), Kasten(92.7, 50, 6, 8)));       // reicht bis 95,7
            Pruefe.Gleich(null, ImWeg(Streifen(0), Kasten(92.9, 50, 6, 8)));       // die andere Seite bleibt frei
            Pruefe.Gleich(null, ImWeg(Streifen(0), Kasten(93.1, 52, 6, 4)));       // nur an der Ecke, wo schon die heutige Linie steht
            Pruefe.Gleich(null, ImWeg(Streifen(0), Kasten(100, 50, 10, 10)));      // das eigene Grundstück
            Pruefe.Gleich("Nachbar", ImWeg(Streifen(0), BauFreiraum.Strecke(80, 55.6, 120, 55.6, 2.5))); // Weg, Rand bei 53,1
            Pruefe.Gleich(null, ImWeg(Streifen(0), BauFreiraum.Strecke(80, 55.8, 120, 55.8, 2.5)));
            Pruefe.Gleich("Nachbar", ImWeg(Streifen(0), BauFreiraum.Strecke(101, 53.1, 101, 53.1, 0.3))); // Wegstück ohne Länge
        });
        yield return ("Freiraum fürs Baugerüst: Fällt der Boden im Streifen ab, bleibt das Gerüst an der Linie von vorher", () =>
        {
            // Haus auf 2,00 m; der linke Streifen reicht von z = 47,2 bis 52,8
            bool Hang(Func<double, double, double> boden, double grad = 0) => BauFreiraum.AmHang(Streifen(3, grad), 2, boden);
            Pruefe.Wahr(!Hang((_, _) => 2) && !Hang((_, _) => 1.96) && !Hang((_, _) => 2.5), "eben, 4 cm tiefer und höher");
            Pruefe.Wahr(Hang((_, _) => 1.9), "überall 10 cm tiefer");
            Pruefe.Wahr(Hang((_, z) => z > 52.7 ? 1.67 : 2) && Hang((_, z) => z < 47.3 ? 1.67 : 2), "nur an einem Ende tiefer");
            Pruefe.Wahr(Hang((_, z) => z is > 49.4 and < 50.5 ? 1.67 : 2), "nur in der Mitte tiefer");
            Pruefe.Wahr(Hang((x, _) => x < 95.85 ? 1.67 : 2), "nur am äußeren Rand tiefer");
            Pruefe.Wahr(!Hang((x, _) => x > 96.1 ? 1.67 : 2), "tiefer nur unter dem Haus");
            Pruefe.Wahr(Hang((_, z) => z > 54.1 ? 1.67 : 2, 90) && !Hang((x, _) => x < 96 ? 1.67 : 2, 90), "gedreht zählt der gedrehte Streifen");
        });
    }
}
