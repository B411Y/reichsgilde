using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck; // „Rechteck“ ist im Spielprojekt schon vergeben (TooltipLage.cs)

namespace Reichsgilde;

/// <summary>Ein Stadttor für die Karren: Mitte der Durchfahrt, Richtung zum Feld, was sie einengt und wie weit (Meter) das zur Stadt und zum Feld hin reicht.</summary>
internal sealed record Stadttor(Vector2 Mitte, Vector2 Feld, IReadOnlyList<Huelle> Laibung, float Stadtseite, float Feldseite);

/// <summary>
/// Die freie Durchfahrt einer Torburg für Karren (Darstellung, ohne Godot): Laibungen, offene Torflügel und Feuerkörbe als Sperrflächen, gelesen aus dem Netz des Tormodells. So steht
/// die Breite nur im Modell: Das allgemeine Tor ist 3,6 m breit, die drei Kölner Torburgen 3,4 m, zwischen den Torflügeln auf der Stadtseite bleiben 2,9 bzw. 2,7 m.
/// Für Fußgänger gilt weiter die breitere Gasse der <c>Begehbarkeit</c> (<c>EgoTorDurchfahrt</c>).
/// </summary>
internal static class Torlaibung
{
    /// <summary>In dieser Höhe (Meter) kann ein Wagen etwas berühren: über dem Pflaster, bis über den Kopf des Kutschers (2,81 m).</summary>
    const float Unten = 0.15f, Oben = 2.9f;
    /// <summary>Scheibendicke entlang der Durchfahrt; was weiter als <see cref="Weit"/> neben der Mitte steht, engt sie nicht ein; so dick (Meter) ist die Sperrfläche dahinter.</summary>
    const float Scheibe = 0.5f, Weit = 2.9f, Dick = 1f;
    /// <summary>Halbe Breite eines Feuerkorbs (<c>lichter.glb</c>).</summary>
    const float Feuerkorb = 0.34f;

    /// <summary>
    /// Wie weit (Meter) die Durchfahrt links und rechts der Mitte frei ist, je Scheibe von der Stadt- zur Feldseite.
    /// </summary>
    /// <param name="ecken">Die Dreiecke des Netzes, je drei Ecken: x entlang der Mauer, y hoch, z zum Feld, Ursprung in der Mitte der Durchfahrt.</param>
    internal static List<(float Von, float Bis, float Links, float Rechts)> Profil(IReadOnlyList<Vector3> ecken)
    {
        if (ecken.Count < 3) return new();
        var (stadt, feld) = (ecken.Min(e => e.Z), ecken.Max(e => e.Z));
        var frei = new (float Links, float Rechts)[Math.Max(1, (int)MathF.Ceiling((feld - stadt) / Scheibe))];
        Array.Fill(frei, (float.MaxValue, float.MaxValue));
        var (a, b) = (new List<Vector3>(), new List<Vector3>());
        for (var i = 0; i + 2 < ecken.Count; i += 3)
        {
            var (p, q, r) = (ecken[i], ecken[i + 1], ecken[i + 2]);
            if (Math.Max(p.Y, Math.Max(q.Y, r.Y)) < Unten || Math.Min(p.Y, Math.Min(q.Y, r.Y)) > Oben) continue;
            var (von, bis) = (Math.Min(p.Z, Math.Min(q.Z, r.Z)), Math.Max(p.Z, Math.Max(q.Z, r.Z)));
            for (var s = Math.Max(0, (int)((von - stadt) / Scheibe)); s < frei.Length && stadt + s * Scheibe <= bis; s++)
            {
                a.Clear();
                a.AddRange([p, q, r]);
                Schneiden(a, b, e => e.Y - Unten);
                Schneiden(b, a, e => Oben - e.Y);
                Schneiden(a, b, e => e.Z - (stadt + s * Scheibe));
                Schneiden(b, a, e => stadt + (s + 1) * Scheibe - e.Z);
                if (a.Count == 0) continue;
                var (links, rechts) = (a.Min(e => e.X), a.Max(e => e.X));
                if (links + rechts < 0) frei[s].Links = Math.Min(frei[s].Links, Math.Max(0f, -rechts));
                else frei[s].Rechts = Math.Min(frei[s].Rechts, Math.Max(0f, links));
            }
        }
        return frei.Select((f, s) => (stadt + s * Scheibe, Math.Min(feld, stadt + (s + 1) * Scheibe), f.Links, f.Rechts)).ToList();
    }

    // Der Teil des Vielecks, in dem der Wert nicht negativ ist
    static void Schneiden(List<Vector3> vieleck, List<Vector3> teil, Func<Vector3, float> wert)
    {
        teil.Clear();
        for (var i = 0; i < vieleck.Count; i++)
        {
            var (von, nach) = (vieleck[i], vieleck[(i + 1) % vieleck.Count]);
            var (v, n) = (wert(von), wert(nach));
            if (v >= 0) teil.Add(von);
            if (v >= 0 != n >= 0) teil.Add(Vector3.Lerp(von, nach, v / (v - n)));
        }
    }

    /// <summary>Das Tor im Grundriss der Stadt; null, wenn am Modell nichts die Durchfahrt einengt.</summary>
    /// <param name="feuer">Wo die Feuerkörbe neben der Durchfahrt stehen (x entlang der Mauer, z zum Feld).</param>
    /// <param name="mitte">Wo das Tor steht.</param>
    /// <param name="entlang">Richtung entlang der Mauer (Einheitsvektor); das Feld liegt bei (−z, x).</param>
    internal static Stadttor? Tor(IReadOnlyList<(float Von, float Bis, float Links, float Rechts)> profil, IEnumerable<(float X, float Z)> feuer, Vector2 mitte, Vector2 entlang)
    {
        var liste = new List<Huelle>();
        void Dazu(float x, float z, float halbX, float halbZ) =>
            liste.Add(new(mitte.X + entlang.X * x - entlang.Y * z, mitte.Y + entlang.Y * x + entlang.X * z, entlang.X, entlang.Y, halbX, halbZ));
        var (stadt, feld) = (0f, 0f);
        foreach (var (von, bis, links, rechts) in profil)
        {
            if (links < Weit) Dazu(-links - Dick / 2, (von + bis) / 2, Dick / 2, (bis - von) / 2);
            if (rechts < Weit) Dazu(rechts + Dick / 2, (von + bis) / 2, Dick / 2, (bis - von) / 2);
            if (links < Weit || rechts < Weit) (stadt, feld) = (Math.Max(stadt, -von), Math.Max(feld, bis));
        }
        if (liste.Count == 0) return null;
        foreach (var (x, z) in feuer) Dazu(x, z, Feuerkorb, Feuerkorb);
        return new(mitte, new(-entlang.Y, entlang.X), liste, stadt, feld);
    }
}
