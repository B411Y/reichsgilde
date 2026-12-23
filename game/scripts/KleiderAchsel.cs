using Godot;

namespace Reichsgilde;

/// <summary>
/// Beruhigt die Achselfalte des Oberteils. Unter dem Stoff wird keine Haut gezeichnet, darum darf er dort von der Körperform
/// abweichen. Lage, Normalen, Achselformen und Gewichte werden im Umkreis des Schultergelenks über die Nachbarpunkte gemittelt.
/// Wie stark je Punkt, steht in <see cref="KleiderKragenplan.Anteile"/>, bei den Menschen nirgends.
/// </summary>
internal static class KleiderAchsel
{
    internal static void Glaetten(KleiderFlaeche[] flaechen, KleiderKragenplan plan, bool formenGanz, int runden)
    {
        var anteile = plan.AnteilListe();
        if (anteile.Length == 0) return;
        // Beteiligt sind die bewegten Punkte und ihre Nachbarn, nur sie bekommen einen Platz in der Tabelle.
        var stelle = new int[plan.Punkte];
        System.Array.Fill(stelle, -1);
        int ziele = anteile.Length / 2;
        for (int z = 0; z < ziele; z++) stelle[anteile[2 * z]] = z;
        var kanten = new List<ulong>();
        foreach (var f in flaechen)
            for (int d = 0; d < f.Index.Count; d += 3)
            {
                int a = f.Punkt[f.Index[d]], b = f.Punkt[f.Index[d + 1]], c = f.Punkt[f.Index[d + 2]];
                bool za = stelle[a] >= 0, zb = stelle[b] >= 0, zc = stelle[c] >= 0;
                if (za && a != b) kanten.Add((ulong)a << 32 | (uint)b);
                if (za && a != c) kanten.Add((ulong)a << 32 | (uint)c);
                if (zb && b != a) kanten.Add((ulong)b << 32 | (uint)a);
                if (zb && b != c) kanten.Add((ulong)b << 32 | (uint)c);
                if (zc && c != a) kanten.Add((ulong)c << 32 | (uint)a);
                if (zc && c != b) kanten.Add((ulong)c << 32 | (uint)b);
            }
        kanten.Sort();
        int plaetze = ziele, zahl = 0;
        var (anfang, nachbar) = (new int[ziele + 1], new int[kanten.Count]);
        ulong zuvor = ulong.MaxValue;
        // Die Zielpunkte stehen in der Datei aufsteigend, die sortierten Kanten also auch.
        int letzter = -1;
        for (int k = 0; k < kanten.Count; k++)
        {
            if (kanten[k] == zuvor) continue;
            zuvor = kanten[k];
            int p = (int)(zuvor >> 32), q = (int)(uint)zuvor;
            while (letzter < stelle[p]) anfang[++letzter] = zahl;
            if (stelle[q] < 0) stelle[q] = plaetze++;
            nachbar[zahl++] = stelle[q];
            anfang[letzter + 1] = zahl;
        }
        System.Array.Fill(anfang, zahl, letzter + 2, ziele - letzter - 1);

        // Je Punkt alle Größen in einer Reihe: Lage, Normale und beides je Achselform, danach die Gewichte nach Bindung.
        int spalten = flaechen[0].Orte.Length, kopf = 6 * spalten;
        var platz = new Dictionary<int, int>();
        foreach (var f in flaechen)
            for (int j = 0; j < f.Punkt.Count; j++)
                if (stelle[f.Punkt[j]] >= 0)
                    for (int k = j * f.Je; k < (j + 1) * f.Je; k++)
                        if (f.Gewichte[k] > 0) platz.TryAdd(f.Knochen[k], 0);
        var knochen = platz.Keys.Order().ToArray();
        for (int k = 0; k < knochen.Length; k++) platz[knochen[k]] = kopf + k;
        int breite = kopf + knochen.Length;
        var wert = new float[plaetze * breite];
        var belegt = new bool[plaetze];
        foreach (var f in flaechen)
            for (int j = 0; j < f.Punkt.Count; j++)
            {
                int s = stelle[f.Punkt[j]];
                if (s < 0 || belegt[s]) continue;
                belegt[s] = true;
                int w = s * breite;
                for (int k = 0; k < spalten; k++)
                {
                    var (v, n) = (f.Orte[k][j], f.Normalen[k][j]);
                    (wert[w], wert[w + 1], wert[w + 2], wert[w + 3], wert[w + 4], wert[w + 5]) = (v.X, v.Y, v.Z, n.X, n.Y, n.Z);
                    w += 6;
                }
                for (int k = j * f.Je; k < (j + 1) * f.Je; k++)
                    if (f.Gewichte[k] > 0) wert[s * breite + platz[f.Knochen[k]]] += f.Gewichte[k];
            }

        var neu = new float[ziele * breite];
        var summe = new float[breite];
        for (int runde = 0; runde < runden; runde++)
        {
            for (int z = 0; z < ziele; z++)
            {
                int von = anfang[z], bis = anfang[z + 1], w = z * breite;
                float menge = .6f * anteile[2 * z + 1] * KleiderKragenplan.Anteilmass, teil = bis > von ? 1f / (bis - von) : 0;
                if (bis == von) menge = 0;
                System.Array.Clear(summe);
                for (int n = von; n < bis; n++) Addieren(summe, wert, nachbar[n] * breite);
                for (int k = 0; k < breite; k++) neu[w + k] = wert[w + k] + menge * (summe[k] * teil - wert[w + k]);
            }
            System.Array.Copy(neu, wert, neu.Length);
        }

        foreach (var f in flaechen)
            for (int j = 0; j < f.Punkt.Count; j++)
            {
                int s = stelle[f.Punkt[j]];
                if (s < 0 || s >= ziele) continue;
                int w = s * breite;
                for (int k = 0; k < spalten; k++, w += 6)
                {
                    f.Orte[k][j] = new Vector3(wert[w], wert[w + 1], wert[w + 2]);
                    var n = new Vector3(wert[w + 3], wert[w + 4], wert[w + 5]);
                    f.Normalen[k][j] = k == 0 || formenGanz ? n.Normalized() : n;
                }
                f.Binden(j, wert.AsSpan(s * breite + kopf, knochen.Length), knochen);
            }
    }

    private static void Addieren(float[] summe, float[] wert, int ab)
    {
        int k = 0, je = System.Numerics.Vector<float>.Count;
        for (; k + je <= summe.Length; k += je)
            (new System.Numerics.Vector<float>(summe, k) + new System.Numerics.Vector<float>(wert, ab + k)).CopyTo(summe, k);
        for (; k < summe.Length; k++) summe[k] += wert[ab + k];
    }
}
