using System.Numerics;
using Reichsgilde;

/// <summary>
/// Querdrift der Radaufstandspunkte (Darstellung, KW-1 21.12.2026: „der Karren driftet in Kurven, der Drehpunkt muss an der Radachse liegen“).
/// Echte Anhänger-Kinematik: Eine Achse rollt nur in ihre Laufrichtung. Gemessen wird je Schritt, wie weit die Achsmitte quer zur eigenen Laufrichtung
/// (Deichsel bei der Vorderachse, Kasten bei der Hinterachse) wandert, umgerechnet auf 5 Zentimeter Zugpunktweg. Längs (auch rückwärts, Schwenken
/// um die Achse) ist erlaubt, quer nicht. Handkarren sind ausgenommen: Der Zieher schiebt sie auch quer.
/// </summary>
static class KarrenDriftTests
{
    /// <summary>Sammelt die Querdrift (Millimeter je 5 cm Zugpunktweg) über viele Schritte.</summary>
    internal sealed class Querdrift
    {
        public int Schritte, UeberEinCm, UeberZweiMm;
        public double Summe, Groesste;
        public string Wo = "";

        public void Erfassen(double mm, string wo)
        {
            Schritte++;
            Summe += mm;
            if (mm > 10) UeberEinCm++;
            if (mm > 2) UeberZweiMm++;
            if (mm > Groesste) { Groesste = mm; Wo = wo; }
        }

        public override string ToString() =>
            $"{Schritte} Schritte, größte {Groesste:F2} mm, Mittel {(Schritte > 0 ? Summe / Schritte : 0):F3} mm, über 2 mm {UeberZweiMm * 100.0 / Math.Max(1, Schritte):F2} %, über 1 cm {UeberEinCm * 100.0 / Math.Max(1, Schritte):F2} % je 5 cm Zugweg ({Wo})";
    }

    internal static string Kennung = "";
    static readonly Dictionary<string, Querdrift> Faecher = new();
    /// <summary>Sammelfach je Karte (<see cref="Kennung"/>) und Karrenart.</summary>
    internal static Querdrift Fach(string typ)
    {
        var schluessel = Kennung + "|" + typ;
        if (!Faecher.TryGetValue(schluessel, out var f)) Faecher[schluessel] = f = new();
        return f;
    }

    static readonly Dictionary<string, int[]> Stufen = new();
    internal static void Stufe(string typ, int stufe, bool notbehelf)
    {
        var k = Kennung + "|" + typ;
        if (!Stufen.TryGetValue(k, out var z)) Stufen[k] = z = new int[7];
        z[Math.Min(stufe, 3)]++ ;
        if (notbehelf) z[4]++;
        z[5]++;
    }
    internal static string StufenText(string typ) => Stufen.TryGetValue(Kennung + "|" + typ, out var z) ? $"Planungen {z[5]}: Stufe 0 {z[0]}, 1 {z[1]}, 2 {z[2]}, alter Halbmesser {z[3]}, davon mit Notbehelf {z[4]}" : "";

    // Spuraufnahme für die Bilder (nur mit KARREN_SPUR=<Ordner>): je Karte die erste Wendebahn mit zwei Pferdekarren.
    static readonly HashSet<string> Aufgenommen = new();
    internal static System.Text.StringBuilder? Aufnahme(string ort)
    {
        if (Environment.GetEnvironmentVariable("KARREN_SPUR") is not { Length: > 0 } || !ort.Contains('<') || !Aufgenommen.Add(Kennung)) return null;
        Spurort = ort;
        return new System.Text.StringBuilder("bild;karren;hin;zugx;zugz;achsex;achsez;deichsel;kasten;tier;stufe\n");
    }
    static string Spurort = "";
    internal static void Schreiben(System.Text.StringBuilder? aufnahme, IReadOnlyList<Reichsgilde.Marktflaeche.Rechteck> sperren)
    {
        if (aufnahme is null) return;
        var ordner = Environment.GetEnvironmentVariable("KARREN_SPUR")!;
        var modus = Environment.GetEnvironmentVariable("KARREN_ALT") == "1" ? "alt" : "neu";
        Directory.CreateDirectory(ordner);
        File.WriteAllText(Path.Combine(ordner, $"spur_{Kennung}_{modus}.csv"), aufnahme.ToString());
        File.WriteAllText(Path.Combine(ordner, $"sperren_{Kennung}.csv"), "x;z;ux;uz;halbu;halbv\n" + string.Join("\n", sperren.Select(r => $"{r.X:F3};{r.Z:F3};{r.Ux:F4};{r.Uz:F4};{r.HalbU:F3};{r.HalbV:F3}")) + "\n");
        File.WriteAllText(Path.Combine(ordner, $"ort_{Kennung}.txt"), Spurort);
    }

    static double Quer(Vector2 weg, Vector2 richtung) => Math.Abs(weg.X * richtung.Y - weg.Y * richtung.X);

    static Vector2 Mittel(Vector2 a, Vector2 b)
    {
        var m = a + b;
        return m.LengthSquared() < 1e-9f ? a : Vector2.Normalize(m);
    }

    /// <summary>Schritt von <paramref name="a"/> nach <paramref name="b"/> der Wendebahn (Karrenfreiraum): Vorderachse gegen die Deichsel, Hinterachse gegen den Kasten.</summary>
    internal static void Erfassen(Querdrift summe, Karrenfreiraum k, Karrenfreiraum.Pose a, Karrenfreiraum.Pose b, float radstand, string wo)
    {
        var zug = Vector2.Distance(k.Zug(a), k.Zug(b));
        var va = k.Achse(a);
        var vb = k.Achse(b);
        var norm = Math.Max(Math.Max(zug, Vector2.Distance(va, vb)), 0.01f);
        if (zug < 1e-5f && Vector2.Distance(va, vb) < 1e-5f && a.Wagen == b.Wagen) return;
        summe.Erfassen(Quer(vb - va, Mittel(a.Vor, b.Vor)) / norm * 50, wo);
        if (radstand > 0)
        {
            var ha = va - a.Wagen * radstand;
            var hb = vb - b.Wagen * radstand;
            summe.Erfassen(Quer(hb - ha, Mittel(a.Wagen, b.Wagen)) / norm * 50, wo + " hinten");
        }
    }

    /// <summary>Wegpunkte: 20 m geradeaus, Bogen (Halbmesser r, Winkel grad), 20 m geradeaus; alle 5 cm ein Punkt.</summary>
    internal static List<(double X, double Z)> Kurve(double r, bool links, double grad = 90)
    {
        var p = new List<(double X, double Z)>();
        for (var z = 0.0; z < 20; z += 0.05) p.Add((0, z));
        var w1 = grad * Math.PI / 180;
        var n = (int)(w1 * r / 0.05);
        double vz = 1, vx = 0;
        double x1 = 0, z1 = 20;
        for (var i = 0; i <= n; i++)
        {
            var w = i * 0.05 / r;
            p.Add(((r * (1 - Math.Cos(w))) * (links ? 1 : -1), 20 + r * Math.Sin(w)));
        }
        (x1, z1) = p[^1];
        var wend = n * 0.05 / r;
        (vx, vz) = (Math.Sin(wend) * (links ? 1 : -1), Math.Cos(wend));
        for (var s = 0.05; s <= 20; s += 0.05) p.Add((x1 + vx * s, z1 + vz * s));
        return p;
    }

    /// <summary>Fährt den Weg wie die Stadtansicht (60 Bilder, 1,3 m/s) und misst je Bild die Querdrift der Achsen (Vorderachse gegen Deichsel, Hinterachse gegen Kasten).</summary>
    internal static Querdrift Strasse(Gespannlauf g, List<(double X, double Z)> weg)
    {
        var summe = new Querdrift();
        var (p0, p1) = (weg[0], weg[1]);
        g.Setzen(p0.X, p0.Z, p1.X - p0.X, p1.Z - p0.Z);
        double dt = 1.0 / 60, tempo = 1.3;
        for (var s = 0.0; s < (weg.Count - 21) * 0.05; s += tempo * dt)
        {
            var i = (int)(s / 0.05);
            var j = Math.Min(i + 20, weg.Count - 1);
            var (vx, vz, hx, hz, dx, dz, wx, wz, zx, zz) = (g.VorneX, g.VorneZ, g.HintenX, g.HintenZ, g.DeichselX, g.DeichselZ, g.WagenX, g.WagenZ, g.ZugX, g.ZugZ);
            g.Weiter(weg[i].X, weg[i].Z, weg[j].X - weg[i].X, weg[j].Z - weg[i].Z, tempo * dt * 2);
            var zug = Math.Sqrt((g.ZugX - zx) * (g.ZugX - zx) + (g.ZugZ - zz) * (g.ZugZ - zz));
            double Mm(double ax, double az, double bx, double bz, double rx, double rz, double sx, double sz)
            {
                var (mx, mz) = (rx + sx, rz + sz);
                var l = Math.Sqrt(mx * mx + mz * mz);
                (mx, mz) = l < 1e-9 ? (rx, rz) : (mx / l, mz / l);
                var quer = Math.Abs((bx - ax) * mz - (bz - az) * mx);
                var norm = Math.Max(Math.Max(zug, Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az))), 0.01);
                return quer / norm * 50;
            }
            if (zug < 1e-6) continue;
            var wo = $"Zugweg {s:F1} m";
            summe.Erfassen(Mm(vx, vz, g.VorneX, g.VorneZ, dx, dz, g.DeichselX, g.DeichselZ), wo);
            if (g.Radstand > 0) summe.Erfassen(Mm(hx, hz, g.HintenX, g.HintenZ, wx, wz, g.WagenX, g.WagenZ), wo + " hinten");
        }
        return summe;
    }

    internal static IEnumerable<(string Name, Func<Gespannlauf> Neu)> Gespanne()
    {
        yield return ("Pferdekarren (Deichsel 3,94)", () => new Gespannlauf(3.94, 0, 30, 3.0));
        yield return ("Ein-Pferd (Deichsel 4,19)", () => new Gespannlauf(4.19, 0, 30, 3.0));
        yield return ("Großer Pferdekarren (4,27, Radstand 2,2)", () => new Gespannlauf(4.27, 2.2, 30, 3.0, 40));
        yield return ("Zugtier 45 Grad", () => new Gespannlauf(3.94, 0, 45, 3.0));
        yield return ("Ochsenkarren", () => new Gespannlauf(3.2, 0, 50, 2.5));
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren Querdrift auf der Straße: Räder rutschen in Kurven nicht seitlich", () =>
        {
            foreach (var (name, neu) in Gespanne())
            {
                var gesamt = new Querdrift();
                foreach (var r in new[] { 3.0, 4.0, 6.0, 10.0, 20.0 })
                foreach (var links in new[] { true, false })
                foreach (var grad in new[] { 90.0, 180.0 })
                {
                    var q = Strasse(neu(), Kurve(r, links, grad));
                    if (grad == 90 && links) Console.WriteLine($"  Halbmesser {r} 90 Grad {name}: {q}");
                    gesamt.Schritte += q.Schritte; gesamt.Summe += q.Summe; gesamt.UeberEinCm += q.UeberEinCm; gesamt.UeberZweiMm += q.UeberZweiMm;
                    if (q.Groesste > gesamt.Groesste) { gesamt.Groesste = q.Groesste; gesamt.Wo = $"Halbmesser {r}, {(links ? "links" : "rechts")}, {grad} Grad, {q.Wo}"; }
                }
                Console.WriteLine($"DRIFT Straße {name}: {gesamt}");
            }
        });
    }
}
