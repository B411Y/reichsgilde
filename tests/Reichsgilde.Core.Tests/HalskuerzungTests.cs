using System.Numerics;
using Reichsgilde;

/// <summary>Langes Haar über dem gekürzten Hals von Menschenfrau und Elbin (Halskuerzung.cs).</summary>
static class HalskuerzungTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Halskürzung: nur Menschenfrau und Elbin", NurZweiKoerper);
        yield return ("Halskürzung: Gesicht bleibt, Schulterhaar steigt um das ganze Maß, dazwischen kein Knick", Verlauf);
    }

    private static void Pruefe(bool gut, string text) { if (!gut) throw new Exception(text); }

    private static void NurZweiKoerper()
    {
        foreach (var id in new[] { "m_m1", "z_m1", "z_w1", "e_m1", "h_m1", "h_w1" }) Pruefe(Halskuerzung.Fuer(id) is null, id);
        // Hub im Kopfraum mal Maßstab des Kopfs = Kürzung am Körper in Metern.
        Pruefe(MathF.Abs(Halskuerzung.Fuer("m_w1")!.Value.Hub * .971f - .0164f) < .0001f, "Menschenfrau 16,4 mm");
        Pruefe(MathF.Abs(Halskuerzung.Fuer("e_w1")!.Value.Hub * 1.085f - .0118f) < .0001f, "Elbin 11,8 mm");
    }

    private static void Verlauf()
    {
        foreach (var id in new[] { "m_w1", "e_w1" })
        {
            var h = Halskuerzung.Fuer(id)!.Value;
            Pruefe(h.Anheben(new(.05f, .02f, .03f)) == new Vector3(.05f, .02f, .03f), $"{id}: Haar am Ohr verschoben");
            Pruefe(MathF.Abs(h.Anheben(new(0, -.3f, 0)).Y + .3f - h.Hub) < 1e-6f, $"{id}: Spitze nicht um den ganzen Hub gehoben");
            float vorher = 1;
            for (float y = 0; y > -.3f; y -= .002f)
            {
                float steigung = (h.Anheben(new(0, y, 0)).Y - h.Anheben(new(0, y - .002f, 0)).Y) / .002f;
                Pruefe(steigung is > .75f and < 1.01f, $"{id}: Haar bei {y} auf {steigung} gestaucht");
                Pruefe(MathF.Abs(steigung - vorher) < .02f, $"{id}: Knick bei {y}");
                vorher = steigung;
            }
        }
    }
}
