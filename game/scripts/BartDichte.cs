using V = System.Numerics.Vector3;

namespace Reichsgilde;

/// <summary>
/// Die Bärte des Zwergenkopfs haben auf jeder Wange nur rund 80 Strähnen. In Ruheform stehen sie sonst einzeln und hell über der gemalten Haut (Nutzer, 27.12.2026).
/// Zwischen den Nachbarn wachsen deshalb weitere, und die Haare der Oberlippe enden vor dem Lippenrot. Kennt Godot nicht; Maße in Metern im Kopfraum.
/// </summary>
internal static class BartDichte
{
    private const float Wange = .034f, WangeUnten = -.045f;     // seitlich der Mundwinkel, über dem Kiefer

    internal static bool Betrifft(string bart) => bart is "zwerg_vollbart_41d" or "kurzbart9" or "bartzopf" or "gabelbart";

    /// <summary>Setzt zwischen die Strähnen der Wange je <paramref name="mehr"/> neue, gemischt aus drei Nachbarn derselben Seite. Die alten bleiben vorn stehen.</summary>
    internal static V[] Verdichten(V[] v, int schritt, int mehr)
    {
        int n = v.Length / schritt;
        const int Grenze = 8192;                                // mehr trägt ein Teil nicht (HaarStreifen)
        var wange = Enumerable.Range(0, n).Where(i => Math.Abs(v[i * schritt].X) > Wange && v[i * schritt].Y > WangeUnten).ToList();
        if (wange.Count < 8) return v;
        if (wange.Count < n) mehr = (mehr + 1) / 2;             // der Hauptteil ist auch an der Wange dichter als die Koteletten
        var aus = new List<V>(v);
        var zufall = new Random(27);                            // fester Keim: jedes Bild gleich
        foreach (int i in wange)
        {
            var ort = v[i * schritt];
            var nah = wange.Where(k => k != i && v[k * schritt].X * ort.X > 0 && V.DistanceSquared(v[k * schritt], ort) < .009f * .009f)
                .OrderBy(k => V.DistanceSquared(v[k * schritt], ort)).Take(6).ToList();
            if (nah.Count < 2) continue;
            for (int m = 0; m < mehr && aus.Count / schritt < Grenze; m++)
            {
                int a = zufall.Next(nah.Count), b = (a + 1 + zufall.Next(nah.Count - 1)) % nah.Count;
                float x = zufall.NextSingle(), y = zufall.NextSingle();
                if (x + y > 1) (x, y) = (1 - x, 1 - y);
                for (int j = 0; j < schritt; j++)
                    aus.Add(v[i * schritt + j] * (1 - x - y) + v[nah[a] * schritt + j] * x + v[nah[b] * schritt + j] * y);
            }
        }
        return aus.ToArray();
    }

    /// <summary>Strähnen vor dem Ohr endeten alle auf gleicher Höhe und standen als Büschel ab. Sie werden verschieden lang und liegen an der Wange an.</summary>
    internal static void WangeAuslaufen(V[] v, int schritt)
    {
        var zufall = new Random(28);
        var linie = new V[schritt];
        for (int i = 0; i < v.Length; i += schritt)
        {
            var w = v[i];
            if (Math.Abs(w.X) <= Wange || w.Y <= WangeUnten) continue;
            // Zum Kiefer hin gehen die Haare in den Bart über und behalten ihre Länge
            float oben = Math.Clamp((w.Y - WangeUnten) / .02f, 0, 1);
            float lang = 1 - oben * (.60f * zufall.NextSingle()), aussen = Math.Abs(w.X) + .0015f;
            for (int j = 0; j < schritt; j++)
            {
                float t = lang * j;
                int a = Math.Min((int)t, schritt - 2);
                var p = V.Lerp(v[i + a], v[i + a + 1], t - a);
                float zuviel = Math.Abs(p.X) - aussen;
                if (zuviel > 0) p.X -= Math.Sign(p.X) * zuviel * .8f * oben;
                linie[j] = p;
            }
            linie.CopyTo(v, i);
        }
    }

    /// <summary>Krause Bärte: Nachbarn schließen sich zum Büschel zusammen, enge Knicke werden rund. Sonst zeichnen die schmalen Bänder eckige Drähte.</summary>
    internal static void Bueschel(V[] v, int schritt)
    {
        const int Je = 9;
        int n = v.Length / schritt;
        var zufall = new Random(29);
        var alt = (V[])v.Clone();
        var fuehrer = Enumerable.Range(0, n).OrderBy(_ => zufall.Next()).Take(Math.Max(1, n / Je)).ToArray();
        for (int i = 0; i < n; i++)
        {
            int f = fuehrer.MinBy(k => V.DistanceSquared(alt[k * schritt], alt[i * schritt]));
            var ab = alt[i * schritt] - alt[f * schritt];
            for (int j = 1; j < schritt; j++)
            {
                float u = j / (schritt - 1f);
                v[i * schritt + j] = V.Lerp(alt[i * schritt + j], alt[f * schritt + j] + ab * (1 - .5f * u), .75f * Math.Min(1, 3 * u));
            }
            for (int runde = 0; runde < 4; runde++)
            {
                var vor = v[i * schritt];
                for (int j = 1; j < schritt - 1; j++)
                {
                    var hier = v[i * schritt + j];
                    v[i * schritt + j] = (vor + 2 * hier + v[i * schritt + j + 1]) / 4;
                    vor = hier;
                }
            }
        }
    }

    /// <summary>Kürzt die Haare über dem Mund, bis keine Spitze tiefer hängt als die untersten Wurzeln daneben. Zu den Mundwinkeln hin fällt der Bart frei.</summary>
    internal static void LippeFrei(V[] v, int schritt)
    {
        int n = v.Length / schritt;
        var wurzel = Enumerable.Range(0, n).Select(i => v[i * schritt]).ToArray();
        if (wurzel.Any(w => Math.Abs(w.X) > .025f || w.Y < -.028f)) return;     // nur der Teil auf der Oberlippe
        var linie = new V[schritt];
        for (int i = 0; i < n; i++)
        {
            if (Math.Abs(wurzel[i].X) > .017f) continue;
            float grenze = wurzel.Where(w => Math.Abs(w.X - wurzel[i].X) < .003f).Min(w => w.Y);
            int ab = 1;
            while (ab < schritt && v[i * schritt + ab].Y >= grenze) ab++;
            if (ab == schritt) continue;
            float ende = Math.Max(ab, 2);
            for (int j = 0; j < schritt; j++)
            {
                float t = ende * j / (schritt - 1);
                int a = Math.Min((int)t, schritt - 2);
                linie[j] = V.Lerp(v[i * schritt + a], v[i * schritt + a + 1], t - a);
            }
            linie.CopyTo(v, i * schritt);
        }
    }
}
