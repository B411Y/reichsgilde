using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Riemen der Augenklappe im gemalten Porträt: reine Rechnung ohne Godot (PortraetRiemenTests übersetzt die Datei mit)
//
//  Das ausgefranste Ende springt entlang des Riemens zurück. Bei kurzem Schläfenriemen und kleinem Bild ist der Riemen kürzer als der Rücksprung, das
//  Vieleck überschnitte sich und Godot könnte es nicht füllen. Darum wird der Rücksprung nur so weit zurückgenommen, bis das Vieleck einfach ist;
//  wo er schon passt (große Bilder), bleibt alles wie gezeichnet.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Kanten <paramref name="Oben"/> und <paramref name="Unten"/> (Umriss) und die Lederfüllung; <paramref name="Stufe"/> 0 = ganz ausgefranst, höher = vereinfacht.</summary>
public sealed record Riemenbild(Vector2[] Oben, Vector2[] Unten, Vector2[] Fuellung, int Stufe);

public static class PortraetRiemen
{
    private const int Glieder = 9;
    private static readonly float[] Ruecksprung = { 1.1f, 0.6f, 0.25f, 0f };

    /// <summary>Strichstärke der Klappe für ein Bild der Breite <paramref name="breite"/> mit Augenabstand <paramref name="d"/> (Pixel).</summary>
    public static float Strich(float breite, float d) => MathF.Max(MathF.Max(1f, breite / 110f), d / 26f);

    /// <summary>Riemenlinie vom Auge aus (wie portraet_anker.py): <paramref name="d"/> Augenabstand, <paramref name="aussen"/> Schläfenseite im Bild.</summary>
    private static Vector2 Kurve(int aussen, float d, bool stirn, float t) => stirn
        ? new Vector2(-aussen * d * (0.28f + 1.55f * t), -d * (0.10f + 1.02f * t - 0.10f * t * t))
        : new Vector2(aussen * d * (0.30f + 0.95f * t), -d * (0.06f + 0.20f * t + 0.12f * t * t));

    /// <summary>Der Riemen vom Auge <paramref name="mitte"/> bis zum Anteil <paramref name="ende"/> der Riemenlinie. Die Füllung ist leer oder ein einfaches Vieleck mit positivem Umlaufsinn.</summary>
    public static Riemenbild Rechnen(Vector2 mitte, int aussen, float d, bool stirn, float ende, float strich)
    {
        var oben = new Vector2[Glieder];
        var unten = new Vector2[Glieder];
        for (var i = 0; i < Glieder; i++)
        {
            var t = MathF.Max(ende, 0.05f) * i / (Glieder - 1);
            var richtung = Vector2.Normalize(Kurve(aussen, d, stirn, t + 0.01f) - Kurve(aussen, d, stirn, t - 0.01f));
            var quer = new Vector2(richtung.Y, -richtung.X) * strich * 1.6f;
            oben[i] = mitte + Kurve(aussen, d, stirn, t) + quer;
            unten[i] = mitte + Kurve(aussen, d, stirn, t) - quer;
        }
        var versatz = new Vector2(strich * 0.7f, strich * 0.5f); // Handfarbe neben der Linie
        // Das Ende verschwindet unter Haar bzw. Hut: ausgefranst wie von Strähnen überdeckt, nicht gerade abgeschnitten
        var spitze = (oben[^1] + unten[^1]) / 2;
        var quer1 = (oben[^1] - unten[^1]) / 2;
        var laengs = Vector2.Normalize(oben[^1] + unten[^1] - oben[^2] - unten[^2]) * strich * 1.6f;
        Vector2[] Verschoben(IEnumerable<Vector2> p) => p.Select(q => q + versatz).ToArray();

        for (var stufe = 0; stufe < Ruecksprung.Length; stufe++)
        {
            var enden = new[] { spitze + quer1 * 0.35f - laengs * Ruecksprung[stufe], spitze - quer1 * 0.3f + laengs * 0.5f };
            var f = Verschoben(oben.Concat(enden).Concat(unten.Reverse()));
            if (IstGueltig(f)) return new Riemenbild(oben, unten, f, stufe);
        }
        var gerade = Verschoben(oben.Concat(unten.Reverse()));
        if (IstGueltig(gerade)) return new Riemenbild(oben, unten, gerade, Ruecksprung.Length);
        var huelle = Huelle(Verschoben(oben.Concat(unten))); // Riemen kürzer als breit (winzige Bilder)
        return new Riemenbild(oben, unten, IstGueltig(huelle) ? huelle : Array.Empty<Vector2>(), Ruecksprung.Length + 1);
    }

    /// <summary>Einfach (keine Kante berührt eine nicht benachbarte, keine läuft in sich zurück) und mit positiver Fläche (Umlaufsinn wie der Riemen).</summary>
    public static bool IstGueltig(Vector2[] p) => p.Length >= 3 && Flaeche(p) > 0.1f && IstEinfach(p);

    /// <summary>Vorzeichenbehaftete Fläche (Gauß); positiv = im Bild (y nach unten) im Uhrzeigersinn.</summary>
    public static float Flaeche(Vector2[] p)
    {
        var summe = 0.0;
        for (var i = 0; i < p.Length; i++) // um den ersten Punkt gerechnet: genau auch weit vom Ursprung
            summe += Kreuz(p[0], p[i], p[(i + 1) % p.Length]);
        return (float)(summe / 2);
    }

    private static bool IstEinfach(Vector2[] p)
    {
        var n = p.Length;
        for (var i = 0; i < n; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % n], c = p[(i + 2) % n];
            if (Vector2.DistanceSquared(a, b) < 1e-6f) return false;
            if (Math.Abs(Kreuz(a, b, c)) < 1e-6 && Vector2.Dot(b - a, c - b) < 0) return false; // läuft auf derselben Linie zurück
            for (var j = i + 2; j < n; j++)
                if ((i > 0 || j < n - 1) && Schneiden(a, b, p[j], p[(j + 1) % n])) return false;
        }
        return true;
    }

    private static double Kreuz(Vector2 o, Vector2 a, Vector2 b) => ((double)a.X - o.X) * ((double)b.Y - o.Y) - ((double)a.Y - o.Y) * ((double)b.X - o.X);

    /// <summary>Haben die Strecken ab und cd einen Punkt gemeinsam (auch bloßes Berühren)?</summary>
    private static bool Schneiden(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        static int Seite(double k) => k > 1e-6 ? 1 : k < -1e-6 ? -1 : 0;
        static bool Darauf(Vector2 a, Vector2 b, Vector2 q) =>
            q.X >= Math.Min(a.X, b.X) - 1e-4f && q.X <= Math.Max(a.X, b.X) + 1e-4f && q.Y >= Math.Min(a.Y, b.Y) - 1e-4f && q.Y <= Math.Max(a.Y, b.Y) + 1e-4f;
        int s1 = Seite(Kreuz(a, b, c)), s2 = Seite(Kreuz(a, b, d)), s3 = Seite(Kreuz(c, d, a)), s4 = Seite(Kreuz(c, d, b));
        if (s1 * s2 < 0 && s3 * s4 < 0) return true;
        return (s1 == 0 && Darauf(a, b, c)) || (s2 == 0 && Darauf(a, b, d)) || (s3 == 0 && Darauf(c, d, a)) || (s4 == 0 && Darauf(c, d, b));
    }

    /// <summary>Konvexe Hülle (Andrew), Umlaufsinn positiv.</summary>
    private static Vector2[] Huelle(Vector2[] punkte)
    {
        var p = punkte.OrderBy(q => q.X).ThenBy(q => q.Y).ToArray();
        var h = new List<Vector2>();
        foreach (var lauf in new[] { p, p.Reverse().ToArray() })
        {
            var anfang = h.Count;
            foreach (var q in lauf)
            {
                while (h.Count >= anfang + 2 && Kreuz(h[^2], h[^1], q) <= 1e-6) h.RemoveAt(h.Count - 1);
                h.Add(q);
            }
            h.RemoveAt(h.Count - 1);
        }
        return h.ToArray();
    }
}
