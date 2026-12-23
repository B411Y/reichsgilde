using System.Text.Json;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Gugel liegt nur wenige Millimeter über der Schulter. Seit der Kragen starr an der oberen Brust hängt (KleiderKragenbindung), muss sie
/// ihm dort folgen, sonst sticht im Gang das Oberteil durch. Je Punkt des Kopfschnitts steht dafür ein Anteil für spine_03 in
/// <c>game/daten/kopfbindung_&lt;Schnitt&gt;.json</c>. Form und Bindung im Schnitt selbst bleiben, wie sie sind.
/// Neu schreiben: tools/modelle/g1_kragendatei.py.
/// </summary>
internal static class KleiderKopfbindung
{
    // Voll bis 25 mm Abstand zum Körper ohne Stoffzugabe, keine Wirkung ab 45 mm
    private const float Nah = .025f, Fern = .045f;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, float[]> Gelesen = new();

    internal static string Datei(string schnitt) => $"kopfbindung_{schnitt}.json";

    /// <summary>Anteile je Punkt, leer wenn der Schnitt keine Datei hat.</summary>
    internal static float[] Anteile(string schnitt)
    {
        if (Gelesen.TryGetValue(schnitt, out var anteile)) return anteile;
        string pfad = "res://daten/" + Datei(schnitt);
        return Gelesen[schnitt] = Godot.FileAccess.FileExists(pfad) ? JsonSerializer.Deserialize<float[]>(Godot.FileAccess.GetFileAsString(pfad))! : [];
    }

    /// <summary>Verschiebt die vier Gewichte einer Ecke zum Knochen <paramref name="brust"/>. Fehlt er, weicht der schwächste.</summary>
    internal static void Mischen(int[] knochen, float[] gewicht, int brust, float anteil)
    {
        if (anteil <= 0) return;
        int platz = System.Array.FindIndex(knochen, k => k == brust);
        if (platz < 0 || gewicht[platz] <= 0)
        {
            platz = System.Array.IndexOf(gewicht, gewicht.Min());
            float rest = 1 - gewicht[platz];
            for (int k = 0; k < gewicht.Length; k++) gewicht[k] = k == platz ? 0 : gewicht[k] / rest;
            knochen[platz] = brust;
        }
        for (int k = 0; k < gewicht.Length; k++) gewicht[k] = gewicht[k] * (1 - anteil) + (k == platz ? anteil : 0);
    }

    /// <summary>Rechnet die Anteile aus dem nächsten Punkt des Oberteils vor der Stoffzugabe in der Ruhelage. Nur für die Kleiderprobe.</summary>
    internal static float[] Rechnen(Vector3[] punkte, KleiderFlaeche[] flaechen)
    {
        var anteile = new float[punkte.Length];
        for (int i = 0; i < punkte.Length; i++)
        {
            float weit = float.PositiveInfinity, anteil = 0;
            foreach (var f in flaechen)
                for (int d = 0; d < f.Index.Count; d += 3)
                {
                    var (a, b, c) = (f.Index[d], f.Index[d + 1], f.Index[d + 2]);
                    var (u, v, w) = Naechster(punkte[i], f.Orte[0][a], f.Orte[0][b], f.Orte[0][c]);
                    float s = punkte[i].DistanceTo(f.Orte[0][a] * u + f.Orte[0][b] * v + f.Orte[0][c] * w);
                    if (s < weit) (weit, anteil) = (s, 1 - (f.Frei[a] * u + f.Frei[b] * v + f.Frei[c] * w));
                }
            anteile[i] = Mathf.Snapped(anteil * (1 - Mathf.SmoothStep(Nah, Fern, weit)), .0001f);
        }
        return anteile;
    }

    /// <summary>Nächster Punkt eines Dreiecks als Anteile seiner Ecken.</summary>
    private static (float, float, float) Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        static float Strecke(Vector3 p, Vector3 a, Vector3 b) => a == b ? 0 : Mathf.Clamp((p - a).Dot(b - a) / a.DistanceSquaredTo(b), 0, 1);
        var n = (b - a).Cross(c - a);
        float q = n.LengthSquared();
        if (q > 0)
        {
            float v = (p - a).Cross(c - a).Dot(n) / q, w = (b - a).Cross(p - a).Dot(n) / q;
            if (v >= 0 && w >= 0 && v + w <= 1) return (1 - v - w, v, w);
        }
        float x = Strecke(p, a, b), y = Strecke(p, b, c), z = Strecke(p, c, a);
        float dx = p.DistanceSquaredTo(a.Lerp(b, x)), dy = p.DistanceSquaredTo(b.Lerp(c, y)), dz = p.DistanceSquaredTo(c.Lerp(a, z));
        return dx <= dy && dx <= dz ? (1 - x, x, 0) : dy <= dz ? (0, 1 - y, y) : (z, 0, 1 - z);
    }
}
