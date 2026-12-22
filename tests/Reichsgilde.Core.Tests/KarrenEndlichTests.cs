using System.Numerics;
using Reichsgilde;

/// <summary>
/// Endliche Lagen (KW-9): Köln, drei Pferdekarren am Bauernhof an der Mühle – nach dem Einparken stand ein Begleiter genau auf seinem Platz, ging aber noch
/// (Tempo über 0,3 m/s); <see cref="Geleitfolge.Schritt"/> teilte durch den Abstand null, Lage NaN. <see cref="Pruefen"/> läuft in jeder Rundfahrt von
/// <c>KarrenWendeTests</c> mit: Lage jedes Wagens und zweier Begleiter, die wie im Spiel (<c>Stadtansicht.Begleitschutz.cs</c>) neben der Deichsel mitgehen.
/// </summary>
static class KarrenEndlichTests
{
    static bool Endlich(params float[] werte) => werte.All(float.IsFinite);

    /// <summary>Begleiter je Wagen (Schlüssel: Wagen), zwei je Wagen wie im Spiel.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Karrenfreiraum, Geleitfolge.Stand[]> Geleit = new();
    internal static int Geprueft;

    /// <summary>Prüft Lage <paramref name="p"/> des Wagens und führt seine Begleiter einen Schritt von <paramref name="sekunden"/> nach; wirft bei NaN oder Unendlich.</summary>
    internal static void Pruefen(Karrenfreiraum k, Karrenfreiraum.Pose p, float sekunden, string ort, string typ, int wagen, int schritt)
    {
        string Wo() => $"{ort} {typ} Wagen {wagen} bei {schritt}";
        var zug = k.Zug(p);
        if (!Endlich(p.Mitte.X, p.Mitte.Y, p.Winkel, p.Knick, p.Blick, p.Lauf ?? 0, zug.X, zug.Y))
            throw new Exception($"Wagenlage nicht endlich {Wo()}: {p}");
        var geleit = Geleit.GetValue(k, _ => new Geleitfolge.Stand[2]);
        var (deichsel, kurs) = (p.Vor, p.Tier);
        var ruhe = MathF.Atan2(deichsel.X, deichsel.Y);
        for (int s = 0; s < 2; s++)
        {
            int seite = s == 0 ? 1 : -1;
            var (px, pz) = Geleitfolge.Platz(zug.X, zug.Y, deichsel.X, deichsel.Y, kurs.X, kurs.Y, seite, 1.08f, -0.7f);
            var lage = geleit[s] == default ? new Geleitfolge.Stand(px, pz, ruhe, false, 0) : Geleitfolge.Schritt(geleit[s], px, pz, ruhe, 1.4f, sekunden);
            var (fx, fz) = Geleitfolge.Freihalten(lage.X, lage.Z, zug.X, zug.Y, deichsel.X, deichsel.Y, seite, 1.0f, -(k.Deichsel + 0.6f), 0.6f);
            geleit[s] = lage with { X = fx, Z = fz };
            if (!Endlich(fx, fz, lage.Blick, lage.Tempo))
                throw new Exception($"Begleiter {s} nicht endlich {Wo()}: {lage}");
        }
        Geprueft++;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Geleitfolge: Steht ein gehender Begleiter genau auf seinem Platz, bleibt seine Lage endlich (KW-9, Köln Bauernhof)", () =>
        {
            // Werte aus dem Lauf Köln Bauernhof an der Mühle, Wagen 0, Bild 12329: Ort gleich Platz, Tempo 0,64 m/s
            var s = new Geleitfolge.Stand(-24.832096f, -172.92458f, -2.9117484f, true, 0.6393227f);
            var n = Geleitfolge.Schritt(s, -24.832096f, -172.92458f, -2.957f, 1.4f, 1f / 60);
            if (!Endlich(n.X, n.Z, n.Blick, n.Tempo)) throw new Exception($"nicht endlich: {n}");
            if (Vector2.Distance(new(n.X, n.Z), new(s.X, s.Z)) > 1e-6f) throw new Exception("rutscht vom Platz");
        });
        yield return ("Geleitfolge: Ein Begleiter, der auf seinen Platz zugeht und ankommt, bleibt über 2000 Schritte endlich und am Platz", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, false, 0);
            for (int i = 0; i < 2000; i++)
            {
                s = Geleitfolge.Schritt(s, 0.5f, 3f, 0, 1.4f, 1f / 60);
                if (!Endlich(s.X, s.Z, s.Blick, s.Tempo)) throw new Exception($"Schritt {i}: {s}");
            }
            if (Vector2.Distance(new(s.X, s.Z), new(0.5f, 3f)) > Geleitfolge.Ankommen) throw new Exception($"nicht angekommen: {s}");
        });
    }
}
