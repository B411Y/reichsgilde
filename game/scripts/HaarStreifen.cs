using System.Numerics;

namespace Reichsgilde;

/// <summary>Zeichengeometrie aus der eingepassten TFX-Ruheform. Die Physik behält alle 32 Punkte.</summary>
internal static class HaarStreifen
{
    internal enum Stufe { Editor, Nah, Fern }
    internal readonly record struct Plan(int Schritt, int Punkte, float Breite, bool Silberring = false, bool Flaum = false);
    internal static Plan Auswahl(string form, Stufe stufe)
    {
        bool fein = form.Length > 3 && !form.StartsWith("zwergin_") || form is "f01" or "f02" or "f04" or "f05" or "f06" or "f10" or "m07"
            or "zwergin_paar" or "zwergin_lang";
        bool kurz = form is "m01" or "m05" or "m06" or "m08" or "zwergin_flaum";
        Plan plan = stufe switch
        {
            Stufe.Editor => new(1, fein ? 24 : kurz ? 10 : 16, 1),
            Stufe.Nah => new(4, fein ? 16 : kurz ? 6 : 10, 1.8f),
            _ => new(20, fein ? 8 : 5, 4)
        };
        return plan with { Silberring = form == "zwergin_lang", Flaum = form == "zwergin_flaum" };
    }

    internal sealed record Netz(Vector3[] Ort, Vector3[] Tangente, Vector2[] Kennung, int[] Index);
    private static Vector3 Ort(Vector4 v) => new(v.X, v.Y, v.Z);

    // Gekrümmte Abschnitte zuerst verfeinern. Auch in der Ferne bleiben Ansatz und Spitze erhalten.
    private static void Unterteilen(ReadOnlySpan<Vector4> p, Span<int> teil, bool zopf, bool ring)
    {
        teil[0] = 0;
        teil[1] = zopf ? 5 : 31;
        teil[^1] = 31;
        if (zopf) teil[2] = 31;
        // Beide Ringränder und die Einschnürung auch in der Fernstufe behalten.
        if (ring)
        {
            teil[2] = 27; teil[3] = 28; teil[4] = 29; teil[5] = 31;
        }
        for (int n = ring ? 6 : zopf ? 3 : 2; n < teil.Length; n++)
        {
            float max = -1;
            int neu = 0, platz = 0;
            for (int i = 1; i < n; i++)
            {
                int a = teil[i - 1], b = teil[i];
                var start = Ort(p[a]);
                var schritt = (Ort(p[b]) - start) / (b - a);
                for (int k = a + 1; k < b; k++)
                {
                    float d = Vector3.DistanceSquared(Ort(p[k]), start + schritt * (k - a))
                        + 1e-11f * (b - k) * (k - a);
                    if (d > max) { max = d; neu = k; platz = i; }
                }
            }
            for (int i = n; i > platz; i--) teil[i] = teil[i - 1];
            teil[platz] = neu;
        }
    }

    internal static Netz Bauen(ReadOnlySpan<Vector4> p, Plan plan, int zopfAb, bool paar, bool vier = false)
    {
        int n = p.Length / 32;
        if (n is < 1 or > 8192 || n * 32 != p.Length || plan.Punkte is < 3 or > 32 ||
            plan.Schritt < 1 || (plan.Silberring && plan.Punkte < 6) || zopfAb < 0 || zopfAb > n) throw new InvalidDataException("Streifenmaße");
        int proHaar = plan.Flaum ? 2 : 1;
        int zahl = (n + plan.Schritt - 1) / plan.Schritt * proHaar;
        int v = zahl * plan.Punkte * 2;
        var netz = new Netz(new Vector3[v], new Vector3[v], new Vector2[v], new int[zahl * (plan.Punkte - 1) * 6]);
        Span<int> teil = stackalloc int[plan.Punkte];
        int e = 0, a = 0;
        for (int g = 0; g < n; g += plan.Schritt)
        {
            var haar = p.Slice(g * 32, 32);
            Unterteilen(haar, teil, g >= zopfAb, plan.Silberring && g >= zopfAb);
            // Bei Zöpfen wählt das Vorzeichen die Kette, beim Flaum das Begleithaar.
            int reihe = vier && g >= zopfAb && haar[5].Z >= -.04f ? 8192 : 0;
            int id = (paar && haar[0].X > 0 ? -1 : 1) * (g + 1 + reihe);
            for (int band = 0; band < proHaar; band++)
            foreach (int j in teil)
            {
                var t = Ort(haar[Math.Min(31, j + 1)]) - Ort(haar[Math.Max(0, j - 1)]);
                netz.Ort[e] = netz.Ort[e + 1] = Ort(haar[j]);
                netz.Tangente[e] = netz.Tangente[e + 1] = t.LengthSquared() > 1e-16f ? Vector3.Normalize(t) : -Vector3.UnitY;
                int kennung = band == 0 ? id : -id;
                netz.Kennung[e] = new(kennung, -(j + 1));
                netz.Kennung[e + 1] = new(kennung, j + 1);
                if (j != 31)
                {
                    netz.Index[a++] = e; netz.Index[a++] = e + 1; netz.Index[a++] = e + 2;
                    netz.Index[a++] = e + 2; netz.Index[a++] = e + 1; netz.Index[a++] = e + 3;
                }
                e += 2;
            }
        }
        return netz;
    }

    // Auswahl aus vollständigen Bändern. UV behält die ursprüngliche Position
    // der Leitsträhne in der TressFX-Textur. Auch die Endpunkte bleiben identisch.
    internal static Netz EditorM04(Netz netz, string auswahl)
    {
        const int punkte = 16, proBand = 6 * (punkte - 1);
        var bits = Convert.FromBase64String(auswahl);
        if (bits.Length * 8 * 2 * punkte != netz.Ort.Length || bits.Length * 8 * proBand != netz.Index.Length)
            return netz;
        var index = new List<int>(netz.Index.Length);
        for (int i = 0; i < bits.Length * 8; i++)
            if ((bits[i >> 3] & (1 << (i & 7))) != 0)
                for (int k = 0; k < proBand; k++) index.Add(netz.Index[i * proBand + k]);
        return index.Count > 0 ? netz with { Index = index.ToArray() } : netz;
    }

    // F08. Die ersten 1664 Leitsträhnen bilden das gekämmte Haar, der Knoten bleibt außerhalb.
    // Eine zusammenhängende Haube mit Pol am Hinterkopf. Maximalradius je Winkelzelle,
    // kleine Lücken mit dem Nachbarwert überbrücken. UV in Bogenmaß, ohne Naht am Pol.
    internal static Netz Haube(ReadOnlySpan<Vector4> p)
    {
        const int sektoren = 80, ringe = 24;
        const float winkel = MathF.Tau / sektoren;
        var mitte = new Vector3(0, .036f, .010f);
        var achse = Vector3.Normalize(new Vector3(0, .62f, -.785f));
        var oben = new Vector3(0, -achse.Z, achse.Y);
        static float Rand(float s) => 1.37f - .09f * Math.Max(0, s) - .31f * Math.Max(0, -s);
        static int Feld(int r, int i) => r == 0 ? 0 : 1 + (r - 1) * sektoren + (i + sektoren) % sektoren;
        int n = 1 + sektoren * ringe;
        var netz = new Netz(new Vector3[n], new Vector3[n], new Vector2[n], new int[3 * sektoren * (2 * ringe - 1)]);
        var radius = new float[n];
        foreach (var punkt in p[..(1664 * 32)])
        {
            var d = Ort(punkt) - mitte;
            float l = d.Length();
            if (l < .04f) continue;
            float a = MathF.Atan2(Vector3.Dot(d, oben), d.X);
            float r = MathF.Acos(Math.Clamp(Vector3.Dot(d, achse) / l, -1, 1)) * ringe / Rand(MathF.Sin(a));
            if (r > ringe + 1) continue;
            int i = (int)MathF.Round(a / winkel);
            for (int j = Math.Max(0, (int)r - 1); j <= Math.Min(ringe, (int)r + 1); j++)
                for (int k = i - 1; k <= i + 1; k++)
                {
                    int f = Feld(j, k);
                    radius[f] = Math.Max(radius[f], l);
                }
        }
        netz.Ort[0] = mitte + achse * (radius[0] + .002f);
        netz.Tangente[0] = achse;
        int pos = 0;
        for (int j = 1; j <= ringe; j++)
        for (int i = 0; i < sektoren; i++)
        {
            float x = MathF.Cos(i * winkel), y = MathF.Sin(i * winkel), t = Rand(y) * j / ringe;
            var d = achse * MathF.Cos(t) + (Vector3.UnitX * x + oben * y) * MathF.Sin(t);
            int f = Feld(j, i), g = Feld(j, i + 1), a = Feld(j - 1, i), b = Feld(j - 1, i + 1);
            if (radius[f] == 0) radius[f] = radius[a];
            float l = (2 * radius[f] + radius[Feld(j, i - 1)] + radius[g]) * .25f;
            netz.Ort[f] = mitte + d * (Math.Max(l, radius[f] - .001f) + .002f);
            netz.Tangente[f] = d;
            netz.Kennung[f] = new(x * t, y * t);
            netz.Index[pos++] = a; netz.Index[pos++] = f; netz.Index[pos++] = g;
            if (j == 1) continue;
            netz.Index[pos++] = a; netz.Index[pos++] = g; netz.Index[pos++] = b;
        }
        return netz;
    }
}
