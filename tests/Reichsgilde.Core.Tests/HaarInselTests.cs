using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;
using static System.Numerics.Vector3;

static class HaarInselTests
{
    static string Ordner()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            string pfad = Path.Combine(d.FullName, "game/assets/modelle/figuren/frisuren");
            if (Directory.Exists(pfad)) return pfad;
        }
        throw new DirectoryNotFoundException("Frisuren");
    }

    // Karten sind getrennte Dreiecksstreifen. Gemeinsame Indizes fehlen auch an
    // überlappenden Nähten. Deshalb prüfen wir den Abstand zur Nachbarfläche.
    const float Naht = .003f;

    static bool Kante(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = Math.Clamp(Dot(p - a, ab) / Math.Max(ab.LengthSquared(), 1e-16f), 0, 1);
        return DistanceSquared(p, a + ab * t) <= Naht * Naht;
    }

    static bool Kontakt(Vector3[] punkte, Vector3[] band)
    {
        for (int j = 2; j < band.Length; j++)
        {
            var a = band[j - 2];
            var b = band[j - 1];
            var c = band[j];
            var rand = new Vector3(Naht);
            var min = Min(a, Min(b, c)) - rand;
            var max = Max(a, Max(b, c)) + rand;
            var n = Cross(b - a, c - a);
            foreach (var p in punkte)
            {
                if (Clamp(p, min, max) != p) continue;
                if (Kante(p, a, b) || Kante(p, b, c) || Kante(p, c, a)) return true;
                float lot = Dot(p - a, n);
                if (n.LengthSquared() > 0 && lot * lot <= Naht * Naht * n.LengthSquared()
                    && Dot(n, Cross(b - a, p - a)) >= 0
                    && Dot(n, Cross(c - b, p - b)) >= 0
                    && Dot(n, Cross(a - c, p - c)) >= 0) return true;
            }
        }
        return false;
    }

    static int[] Lose(HaarRuhe.Karte[] netz)
    {
        int[] gruppe = Enumerable.Range(0, netz.Length).ToArray();
        int Wurzel(int i)
        {
            while (gruppe[i] != i) i = gruppe[i];
            return i;
        }
        var min = netz.Select(k => k.Punkte.Aggregate(Min) - new Vector3(Naht)).ToArray();
        var max = netz.Select(k => k.Punkte.Aggregate(Max)).ToArray();
        for (int i = 1; i < netz.Length; i++)
            for (int j = 0; j < i; j++)
            {
                int a = Wurzel(i), b = Wurzel(j);
                if (a == b) continue;
                var unten = Max(min[i], min[j]);
                var oben = Min(max[i], max[j]);
                if (unten.X > oben.X || unten.Y > oben.Y || unten.Z > oben.Z) continue;
                var p = netz[i].Punkte;
                var q = netz[j].Punkte;
                if (Kontakt(p, q) || Kontakt(q, p)) gruppe[a] = b;
            }
        int gesamt = netz.Sum(k => k.Punkte.Length - 2);
        // Kappe aus den ersten 28 Karten, weitere deckende Karten sind z.B. Zöpfe.
        var teile = Enumerable.Range(0, netz.Length).GroupBy(Wurzel).ToArray();
        int kappe = teile.MaxBy(g => g.Count(i => netz[i].Nummer < 28))!.Key;
        return teile.Where(g => g.Key != kappe &&
                100 * g.Sum(i => netz[i].Punkte.Length - 2) < gesamt)
            .SelectMany(g => g.Select(i => netz[i].Nummer)).ToArray();
    }

    static void Katalog()
    {
        var dateien = Directory.GetFiles(Path.Combine(Ordner(), "karten"), "*.karte.gz");
        Pruefe.Gleich(79, dateien.Length);
        var fehler = new List<string>();
        foreach (var pfad in dateien)
        {
            var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(pfad));
            var netz = HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Frei, HaarRuhe.Stufe.Nah).ToArray();
            var lose = Lose(netz);
            if (lose.Length > 0) fehler.Add($"{Path.GetFileName(pfad)} [{string.Join(",", lose)}]");
        }
        Pruefe.Wahr(fehler.Count == 0, "Lose Karten unter 1 %: " + string.Join(" / ", fehler));
    }

    static void Gegenprobe()
    {
        var pfad = Path.Combine(Ordner(), "karten", "hw04.karte.gz");
        var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(pfad));
        var netz = HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Frei, HaarRuhe.Stufe.Nah).ToArray();
        var band = netz[0].Punkte.Take(4).ToArray();
        var extra = new HaarRuhe.Karte(netz.Length, false, band);
        Pruefe.Gleich(0, Lose([.. netz, extra]).Length);
        var frei = extra with { Punkte = band.Select(p => p - UnitY * .45f).ToArray() };
        Pruefe.Gleich(extra.Nummer, Lose([.. netz, frei]).Single());
    }

    static void Spitzen()
    {
        // Verdeckte Mittelstücke lassen die Enden auf der Schulter wie Inseln aussehen,
        // selbst wenn der Streifen verbunden ist. Grenzwerte im lokalen Kopfraum.
        foreach (var (id, grenze) in new[] { ("hw04", -.095f), ("hw06", -.085f) })
        {
            var pfad = Path.Combine(Ordner(), "halbling_w", id + ".tfx.gz");
            var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(pfad));
            var punkte = MemoryMarshal.Cast<byte, Vector4>(roh.AsSpan(160, BitConverter.ToInt32(roh, 4) * 512));
            foreach (var p in punkte) if (!(p.Y >= grenze)) throw new Exception($"{id} Schulterhöhe {p.Y}");
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Haar – alle 79 Netze ohne kleine lose Inseln", Katalog);
        yield return ("Haar – zusätzliche Insel frei und angebunden", Gegenprobe);
        yield return ("Haar – Zöpfe und Korkenzieher oberhalb der Schulter", Spitzen);
    }
}