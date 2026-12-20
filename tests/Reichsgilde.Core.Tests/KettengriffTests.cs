using System.Numerics;
using static Reichsgilde.Griffgeometrie;
using static System.Numerics.Vector3;

static class KettengriffTests
{
    private static void Normiert(Quaternion q)
    {
        var x = Transform(UnitX, q);
        var y = Transform(UnitY, q);
        var z = Transform(UnitZ, q);
        Pruefe.Wahr(MathF.Abs(q.LengthSquared() - 1) < 1e-6f &&
            MathF.Abs(x.LengthSquared() - 1) < 3e-6f && MathF.Abs(y.LengthSquared() - 1) < 3e-6f &&
            MathF.Abs(z.LengthSquared() - 1) < 3e-6f && MathF.Abs(Dot(x, y)) < 2e-6f &&
            MathF.Abs(Dot(y, z)) < 2e-6f && MathF.Abs(Dot(z, x)) < 2e-6f &&
            Dot(Cross(x, y), z) > 0.999996f, "endliche, rechtshändige Einheitsbasis");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kettengriff: kurze und lange Bilder, Clipmaßstab und Gegenrichtung bleiben orthonormal", () =>
        {
            double[] delta = [0, 1e-9, 0.00007, 0.0004, 0.0013, 1.0 / 144, 1.0 / 60, 0.039, 0.21, 1.8, 24.9];
            // Längen der zehn GLB-Rigs vor der Größenwahl im Spiel.
            (float A, float B)[] arme = [(0.254f, 0.2629f), (0.2342f, 0.2129f), (0.3485f, 0.3415f),
                (0.3105f, 0.3199f), (0.2176f, 0.2207f), (0.2063f, 0.1792f), (0.2913f, 0.3022f),
                (0.2632f, 0.2496f), (0.2179f, 0.2268f), (0.1967f, 0.1756f)];
            double zeit = 0;
            for (int i = 0; i < 55000; i++)
            {
                zeit += delta[i % delta.Length];
                var t = (float)(zeit % 6.28);
                var (a, b) = arme[i % arme.Length];
                var mass = 0.63f + 0.85f * (i % 23) / 22;
                var d = Quaternion.CreateFromYawPitchRoll(t, t * 1.19f, t * 0.03f);
                var x = Transform(UnitX, d);
                var y = Transform(UnitY, d);
                var eltern = Rahmen(x * mass, y * (mass + 0.00001f) + x * 0.00003f);
                var oben = Rahmen(y, -x);
                var unten = Rahmen(x, -y);
                var faust = Rahmen(x, 0.4f * y + UnitZ);
                var s = new Vector3(170, 1.4f, -93);
                var e = s + Transform(UnitY * (a * mass), oben);
                var h = e + Transform(UnitY * (b * mass), unten);
                var ziel = new Bereich(s, (a + b) * mass - 0.002f).Begrenzen(s + new Vector3(0.7f * MathF.Sin(t), -0.32f, 0.19f));
                var pose = Loesen(s, e, h, ziel, new Vector3(1, -1.3f, -0.5f), eltern, oben, unten, faust);
                Normiert(pose.Oben);
                Normiert(pose.Unten);
                Normiert(pose.Hand);
                var o = eltern * pose.Oben;
                var u = o * pose.Unten;
                var ist = s + Transform(UnitY * (a * mass), o) + Transform(UnitY * (b * mass), u);
                var marke = new Vector3(0, 0.08f, 0.022f);
                Pruefe.Wahr(Distance(ist + Transform(marke, u * pose.Hand), ziel + Transform(marke, faust)) < 0.001f,
                    "vorwärts gerechnete Handmarke unter 1 mm");
                var gegen = Normalize(-x + y * (i % 64 * 0.000001f));
                var wenden = Ausrichten(x, gegen);
                Normiert(wenden);
                Pruefe.Wahr(Distance(Transform(x, wenden), gegen) < 1e-5f, "auch knapp vor 180 Grad");
            }
            Normiert(Rahmen(UnitX, UnitX));
            Normiert(Rahmen(Zero, Zero));
        }),
        ("Kettengriff: Finger schließen quer zum Bügel ohne das Eisen zu schneiden", () =>
        {
            foreach (var mass in new[] { 0.65f, 0.85f, 1, 1.25f })
            foreach (var laenge in new[] { 0.023f, 0.030f, 0.040f, 0.047f })
            {
                var radius = 0.012f / mass + 0.008f;
                var von = new Vector3(0.026f, 0.016f, -radius);
                var (eins, zwei) = Beugen(von, laenge, radius);
                Pruefe.Wahr(eins.X == 0 && zwei.X == 0 && eins.Z > 0 && zwei.Y < 0, "quer und zur Handfläche");
                Pruefe.Ungefaehr(1, eins.Length(), 1e-6);
                Pruefe.Ungefaehr(1, zwei.Length(), 1e-6);
                for (int j = 0; j <= 20; j++)
                {
                    var punkt = von + eins * (laenge * Math.Min(1, j / 10f)) + zwei * (Math.Max(0, j - 10) * 0.003f);
                    Pruefe.Wahr(MathF.Sqrt(punkt.Y * punkt.Y + punkt.Z * punkt.Z) * mass > 0.012f, "kein Glied im Eisen");
                }
            }
        }),
        ("Kettengriff: Bügel zum gemeinsamen Greifbereich führen, auch beim Füllen", () =>
        {
            var links = new Bereich(new(-0.41f, 1.18f, 0), 0.46f);
            var rechts = new Bereich(new(0.38f, 1.29f, 0), 0.5f);
            foreach (var ziel in new Vector3[] { new(0, 1.18f, 0), new(0.13f, 0.43f, 0.6f), new(-0.25f, 1.1f, 0.3f) })
            {
                var griff = Gemeinsam(ziel, links, rechts);
                Pruefe.Wahr(Distance(griff, links.Mitte) <= links.Radius + 1e-6f &&
                    Distance(griff, rechts.Mitte) <= rechts.Radius + 1e-6f, "beide erreichen denselben Bügel");
                Pruefe.Wahr(Distance(griff, Gemeinsam(ziel, rechts, links)) < 1e-5f, "stetig beim Besitzerwechsel");
            }
        })
    };
}
