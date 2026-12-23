using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Der Riemen der Augenklappe im gemalten Porträt (PortraetRiemen.cs): Die Lederfüllung ist in jeder Größe ein einfaches Vieleck mit gleichem
/// Umlaufsinn, sonst kann Godot sie nicht zeichnen („triangulation failed“).
/// </summary>
static class PortraetRiemenTests
{
    static Dictionary<string, float[]> Anker() => JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "portraet_anker.json")))!;

    static double Kreuz(Vector2 o, Vector2 a, Vector2 b) => ((double)a.X - o.X) * ((double)b.Y - o.Y) - ((double)a.Y - o.Y) * ((double)b.X - o.X);

    /// <summary>Eigene Gegenrechnung des Tests: kreuzen sich zwei nicht benachbarte Kanten?</summary>
    static bool Ueberschnitten(Vector2[] p)
    {
        var n = p.Length;
        for (var i = 0; i < n; i++)
            for (var j = i + 2; j < n; j++)
            {
                if (i == 0 && j == n - 1) continue;
                Vector2 a = p[i], b = p[(i + 1) % n], c = p[j], d = p[(j + 1) % n];
                if (Kreuz(a, b, c) * Kreuz(a, b, d) < 0 && Kreuz(c, d, a) * Kreuz(c, d, b) < 0) return true;
            }
        return false;
    }

    static double Flaeche(Vector2[] p) => Enumerable.Range(0, p.Length).Sum(i => Kreuz(p[0], p[i], p[(i + 1) % p.Length])) / 2;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Porträtriemen: alle Anker, beide Augen, 20 bis 400 px – Füllung nie überschnitten, gleicher Umlaufsinn, links und ab 96 px unverändert", () =>
        {
            var anker = Anker();
            if (anker.Count < 80) throw new Exception($"nur {anker.Count} Anker");
            var vereinfacht = 0;
            foreach (var (name, z) in anker)
                for (var breite = 20; breite <= 400; breite++)
                    foreach (var bildRechts in new[] { false, true }) // Bild rechts = linkes Auge der Person
                        foreach (var stirn in new[] { false, true })
                        {
                            var mitte = new Vector2(z[bildRechts ? 2 : 0] * breite, z[bildRechts ? 3 : 1] * breite);
                            var d = (z[2] - z[0]) * breite;
                            var ende = z[(bildRechts ? 6 : 4) + (stirn ? 1 : 0)];
                            var r = PortraetRiemen.Rechnen(mitte, bildRechts ? 1 : -1, d, stirn, ende, PortraetRiemen.Strich(breite, d));
                            var fall = $"{name}, {breite} px, Bild {(bildRechts ? "rechts" : "links")}, {(stirn ? "Stirn" : "Schläfe")}, Stufe {r.Stufe}";
                            var f = r.Fuellung;
                            if (f.Length == 0)
                            {
                                if (breite >= 28) throw new Exception("ohne Füllung: " + fall);
                                continue;
                            }
                            if (Ueberschnitten(f)) throw new Exception("überschnitten: " + fall);
                            if (Flaeche(f) <= 0) throw new Exception("falscher Umlaufsinn: " + fall);
                            if (r.Stufe > 0)
                            {
                                vereinfacht++;
                                if (breite >= 96 || breite >= 28 && (bildRechts || stirn)) throw new Exception("unnötig vereinfacht: " + fall);
                            }
                        }
            if (vereinfacht == 0) throw new Exception("kein Fall musste vereinfacht werden – der Test träfe den Fehler nicht");
        }),
    };
}
