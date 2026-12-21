using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Ausholen an engen Straßenecken (Darstellung, 21.12.2026, Nutzer KW-2: „Das Pferd holt aus, wenn Platz ist“), nur Rechnung ohne Godot (<c>WegbogenTests</c>).
/// Ein Gespann mit rollenden Rädern (<see cref="Gespannlauf"/>) kann den Zugpunkt nur auf Bögen führen, deren Halbmesser mindestens
/// Deichsel / sin(<see cref="Gespannlauf.KnickMax"/>) ist (rund 8 m); in engeren Ecken wird der Knick begrenzt und die Achse rutscht seitlich (Querdrift).
/// <see cref="Ausholen"/> ersetzt so eine Ecke des Wegs durch einen Kreisbogen mit diesem Halbmesser, der die beiden geraden Wegstücke berührt,
/// wenn der Streifen entlang des neuen Bogens frei ist (Mauern, Tore, Häuser). Sonst bleibt der Weg, wie er ist.
/// </summary>
internal static class Wegbogen
{
    /// <summary>Kleinster Zugpunkthalbmesser ohne Querdrift (Meter), mit etwas Reserve.</summary>
    internal static float KleinsterHalbmesser(Gespannlauf g) =>
        (float)(g.Deichsel / Math.Sin(Math.Min(g.KnickMax, 60 * Math.PI / 180)) * 1.05);

    /// <summary>
    /// Ersetzt enge Ecken (örtlicher Halbmesser unter <paramref name="rmin"/>, Drehung mindestens 12 Grad, höchstens 150 Grad) durch Bögen mit <paramref name="rmin"/>.
    /// <paramref name="frei"/> fragt, ob der Streifen um einen Punkt (Zugpunkt des Wegs, Meter Halbbreite) frei ist; die Ecke bleibt, wenn der neue Bogen nirgends frei ist.
    /// </summary>
    internal static Vector2[] Ausholen(IReadOnlyList<Vector2> weg, float rmin, Func<Vector2, float, bool> frei)
    {
        if (weg.Count < 3) return weg.ToArray();
        const float Schritt = 0.5f;
        var p = Gleichmaessig(weg, Schritt);
        int n = p.Count;
        if (n < 12) return weg.ToArray();
        // Kurs und Halbmesser je Probe (Fenster 2 m vor und zurück)
        var halb = (int)MathF.Round(2f / Schritt);
        var kruemm = new float[n];
        for (int i = halb; i < n - halb; i++)
        {
            var a = p[i] - p[i - halb];
            var b = p[i + halb] - p[i];
            float w = MathF.Abs(Winkel(a, b));
            kruemm[i] = w / (halb * Schritt); // Richtungsänderung zwischen zwei Sehnen im Abstand von halb * Schritt
        }
        var ergebnis = new List<Vector2>();
        int naechster = 0;
        for (int i = halb; i < n - halb;)
        {
            if (kruemm[i] * rmin <= 1) { i++; continue; }
            // Lauf enger Probestellen (kleine Lücken zusammenfassen)
            int a0 = i, b0 = i;
            for (int j = i; j < n - halb && j <= b0 + 4; j++)
                if (kruemm[j] * rmin > 1) b0 = j;
            i = b0 + 1;
            var ersatz = Ersetzen(p, a0, b0, rmin, Schritt, frei);
            if (ersatz is null) continue;
            var (von, bis, bogen) = ersatz.Value;
            if (von < naechster) continue;
            for (int k = naechster; k < von; k++) ergebnis.Add(p[k]);
            ergebnis.AddRange(bogen);
            naechster = bis;
        }
        if (naechster == 0) return weg.ToArray();
        for (int k = naechster; k < n; k++) ergebnis.Add(p[k]);
        return ergebnis.ToArray();
    }

    // Einen engen Lauf p[a0..b0] durch Gerade, Bogen, Gerade ersetzen: Rückgabe (erste behaltene Probe nach dem Ersatz, ...), oder null.
    private static (int Von, int Bis, List<Vector2> Ersatz)? Ersetzen(List<Vector2> p, int a0, int b0, float rmin, float schritt, Func<Vector2, float, bool> frei)
    {
        int vor = Math.Max(0, a0 - (int)(6 / schritt)), nach = Math.Min(p.Count - 1, b0 + (int)(6 / schritt));
        var ta = Vector2.Normalize(p[a0] - p[vor]);
        var tb = Vector2.Normalize(p[nach] - p[b0]);
        float theta = MathF.Abs(Winkel(ta, tb));
        if (theta < 12 * MathF.PI / 180 || theta > 150 * MathF.PI / 180) return null;
        // Schnittpunkt der beiden Geraden (p[a0] + s * ta, p[b0] + t * tb)
        float kreuz = ta.X * tb.Y - ta.Y * tb.X;
        if (MathF.Abs(kreuz) < 1e-4f) return null;
        var d = p[b0] - p[a0];
        float s = (d.X * tb.Y - d.Y * tb.X) / kreuz;
        var ecke = p[a0] + ta * s;
        float tang = rmin * MathF.Tan(theta / 2);
        var start = ecke - ta * tang;
        var ende = ecke + tb * tang;
        float links = Winkel(ta, tb) > 0 ? 1 : -1;
        var mitte = start + new Vector2(-ta.Y, ta.X) * (links * rmin);
        // Stücke: von der letzten behaltenen Probe vor dem Lauf bis start (gerade), Bogen, ende bis zur ersten behaltenen Probe nach dem Lauf (gerade)
        int ersteWeg = a0;
        while (ersteWeg > 0 && Vector2.Dot(p[ersteWeg] - start, ta) > 0) ersteWeg--;
        int letzteWeg = b0;
        while (letzteWeg < p.Count - 1 && Vector2.Dot(p[letzteWeg] - ende, tb) < 0) letzteWeg++;
        var ersatz = new List<Vector2>();
        Gerade(ersatz, p[ersteWeg], start, schritt);
        float winkelStart = MathF.Atan2(start.Y - mitte.Y, start.X - mitte.X);
        int m = Math.Max(2, (int)MathF.Ceiling(rmin * theta / schritt));
        for (int k = 1; k < m; k++)
        {
            float w = winkelStart + links * theta * k / m;
            ersatz.Add(mitte + new Vector2(MathF.Cos(w), MathF.Sin(w)) * rmin);
        }
        Gerade(ersatz, ende, p[letzteWeg], schritt);
        // Der Streifen entlang des neuen Wegs muss frei sein (Wagen, Deichsel und das Ausschwenken nach innen)
        foreach (var q in ersatz)
            if (!frei(q, 2.6f)) return null;
        // Die alte Ecke muss kürzer gewesen sein als der neue Bogen ist breit: es wird nur dort ersetzt, wo der Kreisbogen den Weg wirklich ändert.
        return (ersteWeg, letzteWeg + 1, ersatz);
    }

    private static void Gerade(List<Vector2> liste, Vector2 von, Vector2 nach, float schritt)
    {
        int m = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(von, nach) / schritt));
        for (int k = 0; k <= m; k++) liste.Add(Vector2.Lerp(von, nach, (float)k / m));
        liste.RemoveAt(liste.Count - 1);
    }

    private static float Winkel(Vector2 a, Vector2 b) => MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b));

    private static List<Vector2> Gleichmaessig(IReadOnlyList<Vector2> weg, float schritt)
    {
        var liste = new List<Vector2> { weg[0] };
        float rest = schritt;
        for (int i = 1; i < weg.Count; i++)
        {
            var (a, b) = (weg[i - 1], weg[i]);
            float laenge = Vector2.Distance(a, b);
            float pos = 0;
            while (laenge - pos >= rest)
            {
                pos += rest;
                liste.Add(Vector2.Lerp(a, b, pos / laenge));
                rest = schritt;
            }
            rest -= laenge - pos;
        }
        if (Vector2.Distance(liste[^1], weg[^1]) > 0.01f) liste.Add(weg[^1]);
        return liste;
    }
}
