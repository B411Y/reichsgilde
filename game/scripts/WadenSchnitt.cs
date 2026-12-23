using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Quere Schnitte durch das grobe Bein des Arbeitsmodells für den Beinverband: reine Rechnung ohne Godot (WadenSchnittTests übersetzt die Datei mit)
//
//  Geteilt werden nur Dreiecke, die ganz am Unterschenkel hängen. Der Nachbar einer geteilten Kante bekommt dieselben Punkte auf dieser Kante, sonst
//  stünden dort zwei Punkte einer geraden Kante gegenüber und die Hose risse beim Beugen am Knie auf.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Eine Netzoberfläche für <see cref="WadenSchnitt"/>. Hoehe: Lage je Punkt entlang der Wade (0 = Knie, 1 = Knöchel), Anteil: Gewicht am Unterschenkel.</summary>
public sealed record Wadenflaeche(Vector3[] Ort, int[] Ecken, float[] Hoehe, float[] Anteil);

/// <summary>Neue Punkte als Mischung alter Punkte (Nummer, Anteil), ihre Nummern folgen auf die alten; dazu alle Dreiecke.</summary>
public sealed record Wadenteilung(List<Dictionary<int, float>> Misch, List<int> Dreiecke);

public static class WadenSchnitt
{
    public static readonly float[] Schnitte = { .12f, .22f, .34f, .46f, .58f, .70f, .82f };

    /// <summary>Wie fest ein neuer Punkt in dieser Höhe mindestens am Unterschenkel hängt (0 bis 1).</summary>
    public static float Fest(float hoehe)
    {
        var t = Math.Clamp((hoehe - .05f) / .22f, 0, 1);
        return t * t * (3 - 2 * t);
    }

    static (Vector3, Vector3) Kante(Vector3 a, Vector3 b) =>
        (a.X, a.Y, a.Z).CompareTo((b.X, b.Y, b.Z)) <= 0 ? (a, b) : (b, a);

    /// <summary>Teilt alle Oberflächen eines Netzes gemeinsam: Nachbarn können an einer Naht in verschiedenen Oberflächen liegen.</summary>
    public static Wadenteilung[] Teilen(IReadOnlyList<Wadenflaeche> flaechen)
    {
        // Kanten der Dreiecke, die quer geteilt werden. Nach Lage statt nach Punktnummer, weil Texturnähte Punkte doppelt führen.
        var geteilt = new HashSet<(Vector3, Vector3)>();
        foreach (var f in flaechen)
            for (var t = 0; t + 2 < f.Ecken.Length; t += 3)
                if (AnDerWade(f, t))
                    for (var e = 0; e < 3; e++) geteilt.Add(Kante(f.Ort[f.Ecken[t + e]], f.Ort[f.Ecken[t + (e + 1) % 3]]));
        return flaechen.Select(f => Teilen(f, geteilt)).ToArray();
    }

    static bool AnDerWade(Wadenflaeche f, int t)
    {
        int a = f.Ecken[t], b = f.Ecken[t + 1], c = f.Ecken[t + 2];
        return f.Anteil[a] > .2f && f.Anteil[b] > .2f && f.Anteil[c] > .2f && Math.Max(f.Hoehe[a], Math.Max(f.Hoehe[b], f.Hoehe[c])) > .5f;
    }

    static Wadenteilung Teilen(Wadenflaeche f, HashSet<(Vector3, Vector3)> geteilt)
    {
        var alt = f.Ort.Length;
        var misch = new List<Dictionary<int, float>>();
        var dreiecke = new List<int>();
        for (var t = 0; t + 2 < f.Ecken.Length; t += 3)
        {
            int[] ecken = { f.Ecken[t], f.Ecken[t + 1], f.Ecken[t + 2] };
            var stuecke = new List<int[]> { ecken };
            if (AnDerWade(f, t))
                foreach (var schnitt in Schnitte) stuecke = stuecke.SelectMany(d => Quer(d, schnitt)).ToList();
            else
                for (var e = 0; e < 3; e++)
                    if (geteilt.Contains(Kante(f.Ort[ecken[e]], f.Ort[ecken[(e + 1) % 3]]))) stuecke = NurKante(stuecke, ecken[e], ecken[(e + 1) % 3]);
            foreach (var d in stuecke) dreiecke.AddRange(d);
        }
        return new Wadenteilung(misch, dreiecke);

        Dictionary<int, float> Anteile(int v) => v < alt ? new Dictionary<int, float> { [v] = 1 } : misch[v - alt];
        float Hoehe(int v) => v < alt ? f.Hoehe[v] : misch[v - alt].Sum(m => f.Hoehe[m.Key] * m.Value);
        int Punkt(int p, int q, float u) // zwischen p (u = 0) und q (u = 1)
        {
            var m = new Dictionary<int, float>();
            foreach (var (v, w) in new[] { (p, 1 - u), (q, u) })
                foreach (var (k, g) in Anteile(v)) m[k] = m.GetValueOrDefault(k) + g * w;
            misch.Add(m);
            return alt + misch.Count - 1;
        }

        IEnumerable<int[]> Quer(int[] d, float schnitt)
        {
            var h = d.Select(v => Hoehe(v) - schnitt).ToArray();
            if (h.All(v => v >= -1e-5f) || h.All(v => v <= 1e-5f)) { yield return d; yield break; }
            List<int> unten = new(), oben = new();
            for (var e = 0; e < 3; e++)
            {
                int p = d[e], q = d[(e + 1) % 3];
                float hp = h[e], hq = h[(e + 1) % 3];
                (hp > 0 ? oben : unten).Add(p);
                if (hp > 0 == hq > 0) continue;
                var neu = Punkt(p, q, hp / (hp - hq));
                oben.Add(neu); unten.Add(neu);
            }
            foreach (var v in new[] { unten, oben })
                for (var e = 1; e + 1 < v.Count; e++) yield return new[] { v[0], v[e], v[e + 1] };
        }

        // Das Nachbardreieck: nur die Punkte auf der gemeinsamen Kante a–b, je ein Streifen zur Gegenecke; keine Ringe quer durch das Dreieck.
        List<int[]> NurKante(List<int[]> stuecke, int a, int b)
        {
            float ha = f.Hoehe[a], hb = f.Hoehe[b];
            var lagen = Schnitte.Where(s => ha > s != hb > s).Select(s => (ha - s) / (ha - hb)).OrderBy(u => u).ToArray();
            if (lagen.Length == 0) return stuecke;
            var neu = new List<int[]>();
            foreach (var d in stuecke)
            {
                var e = Array.FindIndex(new[] { 0, 1, 2 }, i => d[i] == a && d[(i + 1) % 3] == b);
                if (e < 0) { neu.Add(d); continue; }
                var spitze = d[(e + 2) % 3];
                var vorher = a;
                foreach (var u in lagen)
                {
                    var p = Punkt(a, b, u);
                    neu.Add(new[] { vorher, p, spitze });
                    vorher = p;
                }
                neu.Add(new[] { vorher, b, spitze });
            }
            return neu;
        }
    }
}
