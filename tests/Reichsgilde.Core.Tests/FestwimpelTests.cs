namespace Reichsgilde.Core.Tests;

/// <summary>Wimpel zum Festmarkt (game/scripts/Festwimpel.cs): Durchhang und freie Höhe über jeder Stelle jeder Schnur.</summary>
public static class FestwimpelTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Festwimpel: die Durchfahrt liegt mindestens 0,40 m über dem höchsten Wagen", () =>
            Pruefe(Festwimpel.Frei >= Festwimpel.WagenHoehe + 0.40f, "Frei zu niedrig"));
        yield return ("Festwimpel: keine Wimpelspitze unter der Durchfahrt, auf der ganzen Länge jeder Schnur", () =>
        {
            foreach (var s in AlleSchnuere())
            {
                var durch = Festwimpel.Durchhang(s.A, s.B, s.Waagerecht, _ => 0f);
                Pruefe(durch is > 0.1f, $"Schnur {s.Nummer} ohne Durchhang");
                foreach (var w in Festwimpel.Aufreihen(s.Laenge, s.Nummer, 6, s.Frei))
                {
                    var hoehe = Festwimpel.Hoehe(s.A, s.B, durch!.Value, w.Mitte / s.Laenge);
                    Pruefe(hoehe - w.Tiefe >= Festwimpel.Frei, $"Schnur {s.Nummer}: Wimpel zu tief: {hoehe - w.Tiefe:0.00} m");
                }
            }
        });
        yield return ("Festwimpel: über ansteigendem Boden hängt die Schnur straffer, ohne Platz gar nicht", () =>
        {
            var eben = Festwimpel.Durchhang(5.15f, 5.15f, 15f, _ => 0f)!.Value;
            var steigt = Festwimpel.Durchhang(5.15f, 5.15f, 15f, t => 0.4f * t)!.Value;
            Pruefe(steigt < eben, "Durchhang über der Steigung nicht kleiner");
            Pruefe(Festwimpel.Durchhang(5.15f, 5.15f, 15f, _ => 1f) is null, "zu hoher Boden muss die Schnur verwerfen");
        });
    }

    /// <summary>Wie im Spiel (Stadtansicht.Festmarkt.cs): dieselbe Nummer, die Länge schräg gemessen, an Häusern das Ende um den Haken vor der Wand.</summary>
    private static IEnumerable<(float A, float B, float Waagerecht, float Laenge, int Nummer, float Frei)> AlleSchnuere()
    {
        (float, float, float, float, int, float) Schnur(float x1, float y1, float z1, float x2, float y2, float z2, float kuerzen, int nummer, float frei)
        {
            var (dx, dy, dz) = (x2 - x1, y2 - y1, z2 - z1);
            var l = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
            var k = (l - kuerzen) / l;
            return (y1, y1 + dy * k, k * MathF.Sqrt(dx * dx + dz * dz), k * l, nummer, frei);
        }
        for (var i = 0; i < Festwimpel.Schnuere.Length; i++)
        {
            var (p, q) = (Festwimpel.Stangen[Festwimpel.Schnuere[i].Von], Festwimpel.Stangen[Festwimpel.Schnuere[i].Nach]);
            yield return Schnur(p.X, Festwimpel.Stangenhoehe, p.Z, q.X, Festwimpel.Stangenhoehe, q.Z, 0f, i, Festwimpel.Randfrei);
        }
        for (var i = 0; i < Festwimpel.Hausschnuere.Length; i++)
        {
            var (von, x, y, z, frei) = Festwimpel.Hausschnuere[i];
            var p = Festwimpel.Stangen[von];
            yield return Schnur(p.X, Festwimpel.Stangenhoehe - 0.05f, p.Z, x, y, z, Festwimpel.Hakenlaenge, Festwimpel.Schnuere.Length + i, frei);
        }
    }

    private static void Pruefe(bool ok, string text)
    {
        if (!ok) throw new InvalidOperationException(text);
    }
}
