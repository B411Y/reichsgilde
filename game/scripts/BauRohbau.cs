using V = System.Numerics.Vector3;

namespace Reichsgilde;

// S2-16: Was im offenen Rohbau fest steht (Boden, Balken, Bauholz) und welche Flächen des Zielmodells erst unter dem fertigen Dach dazukommen.
// Reine Funktionen über die Dreiecke des Modells im Raum der Baustelle (Ursprung in der Mitte des Gerüsts, Y über dem Baugrund);
// so prüft ein Test jedes baubare Modell ohne Szene.
internal static class BauRohbau
{
    public readonly record struct Dreieck(V A, V B, V C);

    // Ein Holz als Quader (Mitte, Maße). Ab: Schnitthöhe, ab der es steht; 0 von Anfang an.
    public readonly record struct Holz(V Mitte, V Mass, float Ab);

    // Welche Netze des Zielmodells im Rohbau stehen. neubau: Wohnhaus mit Steinebenen (Haus, Dach, Scheiben), sonst Werkstatt oder Kirche auf Stufe 1.
    public static bool Steht(string name, bool neubau) => neubau ? name is "Haus" or "Dach" or "Scheiben"
        : name is not ("Geruest" or "Leerstand" or "Fahne" or "Wappen" or "Arbeit" or "Variante2" or "Variante3")
            && !name.EndsWith("Stufe2") && !name.EndsWith("Stufe3");

    // Dasselbe nach der Modelldatei. Gießerei und Schmiede sind Neubauten mit eigenen Knoten (Schmiedmodell.cs).
    public static bool StehtIn(string datei, string name) =>
        Schmiedmodell.IstNeubau(datei) ? Schmiedmodell.ImRohbau(name) : Steht(name, datei.Contains("/neubau/"));

    // Bäume im Hof gehören nicht zum Haus: Unter ihnen liegt kein Boden und kein Balken.
    public static bool Gewaechs(string name) => name.StartsWith("Laubkrone") || name.StartsWith("Winteraeste");

    // Blattkarten der Elbenhäuser (Stoff mit durchsichtigem Rand, Teil des Hausnetzes). Karten, die an Ästen hängen statt an der Wand, sind die
    // Krone eines Baums (Linde im Stadthof): Sie erscheint ganz wie jede Krone. Efeu rankt erst am fertigen Haus.
    public static bool IstBlatt(string? stoff) => stoff == "Efeublatt";

    // Einzelne Karten ohne Halt sind abstehender Efeu; eine Krone besteht aus vielen.
    public static bool IstKrone(int loseDreiecke) => loseDreiecke >= 100;

    private const float Paar = 1.5f; // so weit stehen zwei Wände eines Raumes mindestens auseinander
    private const float Raster = BauStaub.Hoehenfeld.Zelle;

    private static V Normale(in Dreieck d)
    {
        var n = V.Cross(d.B - d.A, d.C - d.A);
        float l = n.Length();
        return l < 1e-9f ? V.Zero : n / l;
    }

    // Was der offene Rohbau weglässt und erst unter dem fertigen Dach dazukommt: große innere Böden und Decken und alles, was frei hinge.
    public static bool[] Spaeter(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, IReadOnlyList<Holz> schaechte)
    {
        var spaeter = Innenflaechen(dreiecke, feld);
        var haengt = Haengendes(dreiecke, schaechte);
        for (int i = 0; i < spaeter.Length; i++) spaeter[i] |= haengt[i];
        return spaeter;
    }

    private const float Zelle = 0.1f;      // Raster, in dem sich zwei Teile berühren
    private const float Klein = 3;         // größere Teile (Mauern, Dächer, Decken) tragen und hängen nie als Ganzes
    public const float Luft = 0.3f;        // so weit darf ein Teil unter seinem Halt beginnen; mehr sähe man schweben

    // Teile, die im fertigen Haus von oben gehalten werden (Schild, Laterne, Kräuterbündel, Rauchfang): Der Schnitt wächst von unten, sie
    // schwebten also, bis er ihren Halt erreicht. Teil = über gemeinsame Ecken verbundene Dreiecke. Von allem, was am Boden steht oder groß
    // ist, geht es über Berührungen weiter; jedes kleine Teil bekommt so die Höhe, ab der es gehalten ist. Liegt sie mehr als 30 cm über
    // seiner Unterkante, hängt es und trägt auch nichts anderes.
    public static bool[] Haengendes(IReadOnlyList<Dreieck> dreiecke, IReadOnlyList<Holz> schaechte)
    {
        var haengt = new bool[dreiecke.Count];
        if (dreiecke.Count == 0) return haengt;
        var (nummer, zahl) = Teile(dreiecke);
        var min = new V[zahl];
        var max = new V[zahl];
        Array.Fill(min, new V(float.PositiveInfinity));
        Array.Fill(max, new V(float.NegativeInfinity));
        for (int i = 0; i < dreiecke.Count; i++)
        {
            var d = dreiecke[i];
            int t = nummer[i];
            min[t] = V.Min(min[t], V.Min(d.A, V.Min(d.B, d.C)));
            max[t] = V.Max(max[t], V.Max(d.A, V.Max(d.B, d.C)));
        }
        var fest = new bool[zahl];
        for (int t = 0; t < zahl; t++)
        {
            var mass = max[t] - min[t];
            fest[t] = min[t].Y < Luft || Math.Max(mass.X, Math.Max(mass.Y, mass.Z)) > Klein
                || schaechte.Any(s => s.Mitte.X > min[t].X && s.Mitte.X < max[t].X && s.Mitte.Z > min[t].Z && s.Mitte.Z < max[t].Z
                    && s.Mitte.Y + s.Mass.Y / 2 > min[t].Y - 0.02f && s.Mitte.Y < max[t].Y); // steht auf dem Schacht
        }
        if (fest.All(f => f)) return haengt;

        // Raster der kleinen Teile: je Zelle die Teile, die darin oder gleich daneben liegen (halbe Zelle Abstand).
        var rahmen = (Min: new V(float.PositiveInfinity), Max: new V(float.NegativeInfinity));
        for (int t = 0; t < zahl; t++)
            if (!fest[t]) rahmen = (V.Min(rahmen.Min, min[t]), V.Max(rahmen.Max, max[t]));
        rahmen = (rahmen.Min - new V(Zelle), rahmen.Max + new V(Zelle));
        static long Ort(float x, float y, float z) =>
            ((long)MathF.Floor(x / Zelle) + 4096) << 40 | ((long)MathF.Floor(y / Zelle) + 4096) << 20 | (long)MathF.Floor(z / Zelle) + 4096;
        var zellen = new Dictionary<long, int>(1 << 14); // erster Eintrag der Kette
        var kette = new List<(int Teil, float Y, int Weiter)>(1 << 15);
        var punkte = new List<V>(256);
        for (int i = 0; i < dreiecke.Count; i++)
        {
            int t = nummer[i];
            if (fest[t]) continue;
            Punkte(dreiecke[i], punkte);
            foreach (var p in punkte)
                for (int k = 0; k < 8; k++)
                {
                    long ort = Ort(p.X + ((k & 1) == 0 ? -Zelle / 2 : Zelle / 2), p.Y + ((k & 2) == 0 ? -Zelle / 2 : Zelle / 2), p.Z + ((k & 4) == 0 ? -Zelle / 2 : Zelle / 2));
                    ref int kopf = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(zellen, ort, out bool da);
                    if (!da) kopf = -1;
                    int e = kopf;
                    while (e >= 0 && kette[e].Teil != t) e = kette[e].Weiter;
                    if (e >= 0) { if (p.Y < kette[e].Y) kette[e] = kette[e] with { Y = p.Y }; continue; }
                    kette.Add((t, p.Y, kopf));
                    kopf = kette.Count - 1;
                }
        }
        // Berührung je Teilepaar: die niedrigste Höhe, in der ein Punkt des einen in einer Zelle des anderen liegt.
        var nachbarn = new Dictionary<int, Dictionary<int, float>>();
        void Beruehrt(int t, int u, float h)
        {
            if (!nachbarn.TryGetValue(t, out var liste)) nachbarn[t] = liste = new();
            if (!liste.TryGetValue(u, out float bisher) || h < bisher) liste[u] = h;
        }
        for (int i = 0; i < dreiecke.Count; i++)
        {
            int u = nummer[i];
            var d = dreiecke[i];
            var (lo, hi) = (V.Min(d.A, V.Min(d.B, d.C)), V.Max(d.A, V.Max(d.B, d.C)));
            if (lo.X > rahmen.Max.X || lo.Y > rahmen.Max.Y || lo.Z > rahmen.Max.Z || hi.X < rahmen.Min.X || hi.Y < rahmen.Min.Y || hi.Z < rahmen.Min.Z) continue;
            Punkte(d, punkte);
            long letzte = -1;
            foreach (var p in punkte)
            {
                long ort = Ort(p.X, p.Y, p.Z);
                if (ort == letzte) continue;
                letzte = ort;
                if (!zellen.TryGetValue(ort, out int e)) continue;
                for (; e >= 0; e = kette[e].Weiter)
                {
                    int t = kette[e].Teil;
                    if (t == u) continue;
                    float h = Math.Max(p.Y, kette[e].Y);
                    Beruehrt(t, u, h);
                    if (!fest[u]) Beruehrt(u, t, h);
                }
            }
        }
        // Von den festen Teilen aus, niedrigster Halt zuerst.
        var ab = new float[zahl];
        Array.Fill(ab, float.PositiveInfinity);
        var offen = new PriorityQueue<int, (float, int)>();
        void Halten(int t, float h)
        {
            if (fest[t] || h >= ab[t]) return;
            ab[t] = h;
            offen.Enqueue(t, (h, t));
        }
        foreach (var (t, liste) in nachbarn.OrderBy(n => n.Key))
            foreach (var (u, h) in liste)
                if (fest[u]) Halten(t, h);
        while (offen.TryDequeue(out int t, out var rang))
        {
            if (rang.Item1 > ab[t] || ab[t] - min[t].Y > Luft) continue;
            if (nachbarn.TryGetValue(t, out var liste)) foreach (var (u, h) in liste) Halten(u, Math.Max(ab[t], h));
        }
        for (int i = 0; i < haengt.Length; i++) haengt[i] = !fest[nummer[i]] && ab[nummer[i]] - min[nummer[i]].Y > Luft;
        return haengt;
    }

    // Punkte auf einem Dreieck, höchstens eine Zelle auseinander: Reihen neben der längsten Seite bis zur Spitze.
    private static void Punkte(Dreieck d, List<V> ziel)
    {
        ziel.Clear();
        var (a, b, c) = (d.A, d.B, d.C);
        float ab = (b - a).LengthSquared(), bc = (c - b).LengthSquared(), ca = (a - c).LengthSquared();
        if (bc >= ab && bc >= ca) (a, b, c) = (b, c, a);
        else if (ca >= ab) (a, b, c) = (c, a, b);
        float lang = (b - a).Length();
        float hoch = lang < 1e-6f ? 0 : V.Cross(b - a, c - a).Length() / lang;
        int reihen = Math.Max(1, (int)MathF.Ceiling(hoch / Zelle));
        for (int r = 0; r <= reihen; r++)
        {
            float t = (float)r / reihen;
            var (von, bis) = (V.Lerp(a, c, t), V.Lerp(b, c, t));
            int n = Math.Max(1, (int)MathF.Ceiling(lang * (1 - t) / Zelle));
            for (int k = 0; k <= n; k++) ziel.Add(V.Lerp(von, bis, (float)k / n));
        }
    }

    // Zusammenhängende Teile (gemeinsame Ecken auf 2 cm): Nummer je Dreieck und Anzahl.
    private static (int[] Nummer, int Zahl) Teile(IReadOnlyList<Dreieck> dreiecke)
    {
        var eltern = Enumerable.Range(0, dreiecke.Count).ToArray();
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        var ecke = new Dictionary<(int, int, int), int>();
        for (int i = 0; i < dreiecke.Count; i++)
        {
            var d = dreiecke[i];
            foreach (var p in new[] { d.A, d.B, d.C })
            {
                var ort = ((int)MathF.Round(p.X * 50), (int)MathF.Round(p.Y * 50), (int)MathF.Round(p.Z * 50));
                if (ecke.TryGetValue(ort, out int j)) eltern[Wurzel(i)] = Wurzel(j);
                else ecke[ort] = i;
            }
        }
        var name = new Dictionary<int, int>();
        var nummer = new int[dreiecke.Count];
        for (int i = 0; i < nummer.Length; i++)
        {
            int w = Wurzel(i);
            if (!name.TryGetValue(w, out int k)) name[w] = k = name.Count;
            nummer[i] = k;
        }
        return (nummer, name.Count);
    }

    // Große innere Böden und Decken: zusammenhängende waagrechte Flächen über 1,2 m mit Haus darüber. Simse, Stufen und Vordächer
    // sind schmal oder liegen frei und gehören nicht dazu. Ebenso (schon ab 60 cm, darunter liegen Stufen) die Oberseiten von Ecksteinen, die im fertigen Haus in der Mauer
    // stecken und im offenen Turm wie schwebende Platten aussähen. Ergebnis je Dreieck in der Reihenfolge der Liste.
    public static bool[] Innenflaechen(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld)
    {
        var innen = new bool[dreiecke.Count];
        var eltern = new int[dreiecke.Count];
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        var ecke = new Dictionary<(int, int, int), int>();
        var flach = new List<int>();
        for (int i = 0; i < dreiecke.Count; i++)
        {
            eltern[i] = i;
            var d = dreiecke[i];
            if (Math.Min(d.A.Y, Math.Min(d.B.Y, d.C.Y)) < 0.6f || MathF.Abs(Normale(d).Y) < 0.95f) continue;
            flach.Add(i);
            foreach (var p in new[] { d.A, d.B, d.C })
            {
                var ort = ((int)MathF.Round(p.X * 50), (int)MathF.Round(p.Y * 50), (int)MathF.Round(p.Z * 50));
                if (ecke.TryGetValue(ort, out int j)) eltern[Wurzel(i)] = Wurzel(j);
                else ecke[ort] = i;
            }
        }
        foreach (var gruppe in flach.GroupBy(Wurzel))
        {
            float ganz = 0, bedeckt = 0;
            V min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int i in gruppe)
            {
                var d = dreiecke[i];
                min = V.Min(min, V.Min(d.A, V.Min(d.B, d.C)));
                max = V.Max(max, V.Max(d.A, V.Max(d.B, d.C)));
                float flaeche = V.Cross(d.B - d.A, d.C - d.A).Length() / 2;
                const int n = 8;
                int ueber = 0, alle = 0;
                for (int a = 0; a <= n; a++)
                    for (int b = 0; b <= n - a; b++, alle++)
                    {
                        var p = d.A + (d.B - d.A) * ((float)a / n) + (d.C - d.A) * ((float)b / n);
                        if (feld.Spitze(p.X, p.Z, 0.01f).Hoehe > p.Y + 0.5f) ueber++;
                    }
                ganz += flaeche;
                bedeckt += flaeche * ueber / alle;
            }
            var mass = max - min;
            if (bedeckt < 0.6f * ganz) continue;
            float kurz = Math.Min(mass.X, mass.Z);
            if (kurz >= 1.2f ? min.Y < 1.2f || ganz < 0.4f * mass.X * mass.Z : !Eckstein(dreiecke, min, max)) continue;
            foreach (int i in gruppe) innen[i] = true;
        }
        return innen;
    }

    // Eine kleine Platte ab 30 cm Breite, die ringsum hinter einer Mauer liegt (Fensterbänke sind schmaler und ragen hinaus).
    private static bool Eckstein(IReadOnlyList<Dreieck> dreiecke, V min, V max)
    {
        var mass = max - min;
        if (Math.Min(mass.X, mass.Z) < 0.3f || Math.Max(mass.X, mass.Z) > 1) return false;
        var m = (min + max) / 2;
        bool Zwischen(bool laengsX, float quer, float s)
        {
            var w = Wandstellen(dreiecke, laengsX, quer, m.Y - 0.1f, true);
            return w.Any(q => q > s + 0.15f && q < s + 0.6f || q < s - 0.15f && q > s - 0.6f) && w.Any(q => q > s + 0.15f) && w.Any(q => q < s - 0.15f);
        }
        return Zwischen(true, m.Z, m.X) && Zwischen(false, m.X, m.Z);
    }

    // Wo eine waagrechte Gerade in der Höhe y auf Wände trifft, sortiert. laengsX: Die Gerade läuft entlang X bei Z = quer, sonst entlang Z bei X = quer.
    // senkrecht: nur echte Mauern, sonst auch Dachschrägen.
    public static List<float> Wandstellen(IReadOnlyList<Dreieck> dreiecke, bool laengsX, float quer, float y, bool senkrecht = false)
    {
        var stellen = new List<float>();
        Span<V> punkte = stackalloc V[3];
        foreach (var d in dreiecke)
        {
            float Q(V p) => laengsX ? p.Z : p.X;
            float L(V p) => laengsX ? p.X : p.Z;
            if (Math.Min(d.A.Y, Math.Min(d.B.Y, d.C.Y)) > y || Math.Max(d.A.Y, Math.Max(d.B.Y, d.C.Y)) < y) continue;
            if (Math.Min(Q(d.A), Math.Min(Q(d.B), Q(d.C))) > quer || Math.Max(Q(d.A), Math.Max(Q(d.B), Q(d.C))) < quer) continue;
            if (MathF.Abs(Normale(d).Y) > (senkrecht ? 0.3f : 0.95f)) continue;
            // Schnitt mit der Ebene Y = y ist eine Strecke, diese mit der Geraden ein Punkt.
            int n = 0;
            void Kante(V a, V b, Span<V> ziel)
            {
                if (a.Y > y == b.Y > y || n > 1) return;
                ziel[n++] = a + (b - a) * ((y - a.Y) / (b.Y - a.Y));
            }
            Kante(d.A, d.B, punkte);
            Kante(d.B, d.C, punkte);
            Kante(d.C, d.A, punkte);
            if (n < 2) continue;
            float q0 = Q(punkte[0]), q1 = Q(punkte[1]);
            if (q0 > quer == q1 > quer) continue;
            stellen.Add(L(punkte[0]) + (L(punkte[1]) - L(punkte[0])) * ((quer - q0) / (q1 - q0)));
        }
        stellen.Sort();
        return stellen;
    }

    // Räume entlang der Geraden: Paare aufeinanderfolgender Wände, dazwischen überall Haus über der Höhe „ueber“. Hof, Zaun und
    // die Lücke zwischen Haus und Schuppen fallen damit weg.
    private static IEnumerable<(float Von, float Bis)> Raeume(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, bool laengsX, float quer, float y, float ueber, bool senkrecht)
    {
        var w = Wandstellen(dreiecke, laengsX, quer, y, senkrecht);
        for (int i = 0; i + 1 < w.Count; i++)
        {
            if (w[i + 1] - w[i] < Paar) continue;
            bool haus = true;
            for (float s = w[i] + 0.4f; s <= w[i + 1] - 0.4f && haus; s += Raster / 2)
                haus = (laengsX ? feld.Mittel(s, quer, 0.3f) : feld.Mittel(quer, s, 0.3f)) > ueber;
            if (haus) yield return (w[i], w[i + 1]);
        }
    }

    // Einzelne Geschossbalken, etwa alle 2,2 m, jeder an beiden Enden auf einer Wand. Sie erscheinen nacheinander, frühestens
    // 30 cm nachdem die Mauer über den Fußboden gewachsen ist. In einem hohen, offenen Turm liegt alle 2,75 m ein Balkenkreuz.
    // lagen: Gerüstlagen; die oberste ist die Arbeitslage unter dem First, kein Geschoss.
    public static List<Holz> Balken(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, float breite, float tiefe, float hoehe, float[] lagen)
    {
        var liste = new List<Holz>();
        float bz = Math.Max(tiefe - 1.2f, 0.5f);
        int anzahl = Math.Max(2, (int)MathF.Round(bz / 2.2f));
        foreach (float lage in lagen[..^1])
            for (int i = 0; i < anzahl; i++)
            {
                float z = -bz / 2 + bz * (i + 0.5f) / anzahl, y = lage - 0.12f;
                foreach (var (von, bis) in Raeume(dreiecke, feld, true, z, y, lage + 0.2f, false))
                    liste.Add(new(new((von + bis) / 2, y, z), new(bis - von + 0.04f, 0.2f, 0.16f), lage + 0.3f + 0.13f * (i * 3 % anzahl)));
            }

        for (float lage = (lagen.Length > 1 ? lagen[^2] : lagen[0]) + 2.75f; lage < hoehe - 1; lage += 2.75f)
            foreach (var (x, z) in Turmmitten(feld, breite, tiefe, lage + 0.5f))
            {
                float y = lage - 0.12f;
                var laengs = Raeume(dreiecke, feld, true, z, y, lage + 0.2f, true).Where(r => r.Von < x && r.Bis > x).ToList();
                var quer = Raeume(dreiecke, feld, false, x, y, lage + 0.2f, true).Where(r => r.Von < z && r.Bis > z).ToList();
                if (laengs.Count == 0 || quer.Count == 0) continue;
                var (a, b) = (laengs[0], quer[0]);
                if (Math.Max(a.Bis - a.Von, b.Bis - b.Von) > 6) continue; // Giebelraum, kein Turm
                liste.Add(new(new((a.Von + a.Bis) / 2, y, z), new(a.Bis - a.Von + 0.04f, 0.2f, 0.16f), lage + 0.3f));
                liste.Add(new(new(x, y + 0.2f, (b.Von + b.Bis) / 2), new(0.16f, 0.2f, b.Bis - b.Von + 0.04f), lage + 0.45f));
            }
        return liste;
    }

    // Mitten der zusammenhängenden Hausteile, die höher als y sind (Turm; ein Schornstein ist zu schmal).
    private static IEnumerable<(float X, float Z)> Turmmitten(BauStaub.Hoehenfeld feld, float breite, float tiefe, float y)
    {
        int nx = (int)MathF.Ceiling(breite / Raster), nz = (int)MathF.Ceiling(tiefe / Raster);
        float X(int i) => -breite / 2 + Raster * (i + 0.5f);
        float Z(int k) => -tiefe / 2 + Raster * (k + 0.5f);
        var besucht = new bool[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                if (besucht[i, k] || feld.Spitze(X(i), Z(k), 0.01f).Hoehe <= y) continue;
                var offen = new Stack<(int, int)>(new[] { (i, k) });
                besucht[i, k] = true;
                var (i0, i1, k0, k1) = (i, i, k, k);
                while (offen.TryPop(out var p))
                {
                    (i0, i1, k0, k1) = (Math.Min(i0, p.Item1), Math.Max(i1, p.Item1), Math.Min(k0, p.Item2), Math.Max(k1, p.Item2));
                    foreach (var (a, b) in new[] { (p.Item1 + 1, p.Item2), (p.Item1 - 1, p.Item2), (p.Item1, p.Item2 + 1), (p.Item1, p.Item2 - 1) })
                    {
                        if (a < 0 || b < 0 || a >= nx || b >= nz || besucht[a, b] || feld.Spitze(X(a), Z(b), 0.01f).Hoehe <= y) continue;
                        besucht[a, b] = true;
                        offen.Push((a, b));
                    }
                }
                if (Math.Min(i1 - i0, k1 - k0) + 1 >= Paar / Raster) yield return ((X(i0) + X(i1)) / 2, (Z(k0) + Z(k1)) / 2);
            }
    }

    // Dunkler Boden im Rohbau: Streifen von Wand zu Wand (Mitte, Maße), nur in umschlossenen Räumen unter dem Haus; nie unter Hof, Zaun,
    // Dachüberstand, zwischen Strebepfeilern oder unter einem flachen Anbau. geschoss: Fußboden des ersten Geschosses.
    public static List<(float X, float Z, float Breite, float Tiefe)> Boden(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, float breite, float tiefe, float geschoss)
    {
        const float schritt = Raster / 2;
        int nx = (int)MathF.Ceiling(breite / schritt), nz = (int)MathF.Ceiling(tiefe / schritt);
        float X(int i) => -breite / 2 + schritt * (i + 0.5f);
        float Z(int k) => -tiefe / 2 + schritt * (k + 0.5f);
        // Zwei Höhen: Über einer Türöffnung ist die Wand zu, unter einem Fenstersturz ebenso.
        List<float> Waende(bool laengsX, float quer)
        {
            var w = Wandstellen(dreiecke, laengsX, quer, 0.8f, true);
            w.AddRange(Wandstellen(dreiecke, laengsX, quer, geschoss - 0.3f, true));
            w.Sort();
            return w;
        }
        bool Haus(float x, float z) => feld.Spitze(x, z, 0.01f).Hoehe > geschoss + 0.2f;
        // Nächste Wand auf beiden Seiten, dazwischen nur Haus.
        (float, float)? Umschlossen(List<float> w, float s, Func<float, bool> haus)
        {
            int nach = w.FindIndex(q => q >= s);
            if (nach <= 0 || w[nach] - w[nach - 1] < Paar) return null; // Nische zwischen Strebepfeilern
            for (float p = w[nach - 1] + 0.05f; p < w[nach]; p += schritt)
                if (!haus(p)) return null;
            return (w[nach - 1], w[nach]);
        }
        var laengsZ = Enumerable.Range(0, nx).Select(i => Waende(false, X(i))).ToArray();
        var streifen = new List<(float, float, float, float)>();
        for (int k = 0; k < nz; k++)
        {
            float z = Z(k);
            var w = Waende(true, z);
            float von = float.NaN, bis = 0;
            for (int i = 0; i <= nx; i++)
            {
                (float Von, float Bis)? raum = i < nx && Haus(X(i), z) && Umschlossen(laengsZ[i], z, p => Haus(X(i), p)) != null ? Umschlossen(w, X(i), p => Haus(p, z)) : null;
                if (raum is { } r)
                {
                    // Der Streifen reicht bis an die Wand, wenn sie an der Zelle liegt.
                    float a = Math.Max(r.Von, X(i) - schritt / 2 - (float.IsNaN(von) ? schritt : 0)), b = Math.Min(r.Bis, X(i) + schritt * 1.5f);
                    if (float.IsNaN(von)) von = a;
                    bis = b;
                    continue;
                }
                if (!float.IsNaN(von)) streifen.Add(((von + bis) / 2, z, bis - von, schritt));
                von = float.NaN;
            }
        }
        return streifen;
    }

    // Oberkante des Bodens im Haus: der eigene Fußboden des Modells (bis 0,7 m), sonst der dunkle Boden.
    public static float Bodenhoehe(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, float geschoss) => dreiecke
        .Where(d => MathF.Abs(Normale(d).Y) > 0.95f && d.A.Y is > 0.14f and < 0.7f)
        .Select(d => (Y: MathF.Round(d.A.Y * 50) / 50, Ort: (d.A + d.B + d.C) / 3, Flaeche: V.Cross(d.B - d.A, d.C - d.A).Length() / 2))
        .Where(d => feld.Spitze(d.Ort.X, d.Ort.Z, 0.01f).Hoehe > geschoss).GroupBy(d => d.Y).Where(g => g.Sum(d => d.Flaeche) > 20)
        .Select(g => g.Key).DefaultIfEmpty(0.14f).Max();

    // Schornsteine, die im Modell erst unter dem Dach beginnen (im fertigen Haus verdeckt): schmale, zusammenhängende Teile ohne Boden unter sich,
    // die über das Dach hinausragen. Im Rohbau steht darunter der gemauerte Schacht, sonst schwebte der Schornstein. unten: Bodenhoehe.
    public static List<Holz> Schaechte(IReadOnlyList<Dreieck> dreiecke, BauStaub.Hoehenfeld feld, float unten = 0.14f)
    {
        var eltern = new int[dreiecke.Count];
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        var ecke = new Dictionary<(int, int, int), int>();
        for (int i = 0; i < dreiecke.Count; i++)
        {
            eltern[i] = i;
            var d = dreiecke[i];
            foreach (var p in new[] { d.A, d.B, d.C })
            {
                var ort = ((int)MathF.Round(p.X * 50), (int)MathF.Round(p.Y * 50), (int)MathF.Round(p.Z * 50));
                if (ecke.TryGetValue(ort, out int j)) eltern[Wurzel(i)] = Wurzel(j);
                else ecke[ort] = i;
            }
        }
        float ganzhoch = dreiecke.Count == 0 ? 0 : dreiecke.Max(d => Math.Max(d.A.Y, Math.Max(d.B.Y, d.C.Y)));
        var liste = new List<Holz>();
        foreach (var gruppe in Enumerable.Range(0, dreiecke.Count).GroupBy(Wurzel))
        {
            V min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int i in gruppe)
            {
                var d = dreiecke[i];
                min = V.Min(min, V.Min(d.A, V.Min(d.B, d.C)));
                max = V.Max(max, V.Max(d.A, V.Max(d.B, d.C)));
            }
            var mass = max - min;
            var mitte = (min + max) / 2;
            if (min.Y < 1.2f || mass.Y < 1.2f || Math.Min(mass.X, mass.Z) < 0.35f || Math.Max(mass.X, mass.Z) > 2.2f) continue;
            if (max.Y < 0.6f * ganzhoch || feld.Mittel(mitte.X, mitte.Z, Math.Max(mass.X, mass.Z) / 2 + 0.8f) > max.Y - 0.3f) continue; // Strebepfeiler; steckt ganz im Dach
            // Eine Gaube hat ein schräges Dach, ein Schornstein nicht.
            float alles = 0, schraeg = 0;
            foreach (int i in gruppe)
            {
                var d = dreiecke[i];
                float f = V.Cross(d.B - d.A, d.C - d.A).Length() / 2;
                alles += f;
                if (MathF.Abs(Normale(d).Y) is > 0.2f and < 0.95f) schraeg += f;
            }
            if (schraeg > 0.12f * alles) continue;
            // Lagen aus Steinen, abwechselnd ein wenig zurückgesetzt.
            float hoch = min.Y + 0.1f - unten;
            int n = Math.Max(1, (int)MathF.Round(hoch / 0.32f));
            for (int i = 0; i < n; i++)
            {
                float rand = i % 2 == 0 ? 0.06f : 0.1f;
                liste.Add(new(new(mitte.X, unten + hoch * (i + 0.5f) / n, mitte.Z), new(mass.X - rand, hoch / n, mass.Z - rand), 0));
            }
        }
        return liste;
    }

    // Bauholz im Inneren, von Anfang an und nur auf dem Boden: kurze Stapel und Stützböcke, bis 1,2 m hoch. Lage nur aus der Baustellennummer,
    // mit Abstand zu Wänden und untereinander. oben: Bodenhoehe.
    public static List<Holz> Bauholz(IReadOnlyList<Dreieck> dreiecke, List<(float X, float Z, float Breite, float Tiefe)> boden, int nummer, float oben = 0.14f, IReadOnlyList<Holz>? schaechte = null)
    {
        var plaetze = new List<(float X, float Z)>();
        float flaeche = 0;
        foreach (var s in boden)
        {
            flaeche += s.Breite * s.Tiefe;
            for (float x = s.X - s.Breite / 2 + 1.1f; x <= s.X + s.Breite / 2 - 1.1f; x += 0.25f) plaetze.Add((x, s.Z));
        }
        uint w = unchecked((uint)nummer * 2654435761u + 1616u);
        float Wurf()
        {
            w = unchecked(w * 1664525u + 1013904223u);
            return (BauStaub.Mischen(w) >> 8) / 16777216f;
        }
        var gesetzt = new List<(float X, float Z)>();
        var liste = new List<Holz>();
        int ziel = Math.Clamp((int)MathF.Round(flaeche / 11), 2, 7);
        for (int versuch = 0; versuch < 60 && gesetzt.Count < ziel && plaetze.Count > 0; versuch++)
        {
            var (x, z) = plaetze[(int)(Wurf() * plaetze.Count)];
            float hell = Wurf();
            if (gesetzt.Any(p => MathF.Abs(p.X - x) < 2.1f && MathF.Abs(p.Z - z) < 1.3f)) continue;
            if (schaechte != null && schaechte.Any(s => MathF.Abs(s.Mitte.X - x) < s.Mass.X / 2 + 0.9f && MathF.Abs(s.Mitte.Z - z) < s.Mass.Z / 2 + 0.5f)) continue;
            bool Frei(float y) => Wandstellen(dreiecke, false, x, y).All(q => MathF.Abs(q - z) > 0.65f)
                && Wandstellen(dreiecke, false, x - 0.8f, y).All(q => MathF.Abs(q - z) > 0.5f)
                && Wandstellen(dreiecke, false, x + 0.8f, y).All(q => MathF.Abs(q - z) > 0.5f)
                && Wandstellen(dreiecke, true, z, y).All(q => MathF.Abs(q - x) > 1.0f);
            if (!Frei(0.4f) || !Frei(1f)) continue;
            gesetzt.Add((x, z));
            if (gesetzt.Count % 2 == 1)
            {
                // Stapel: zwei Lagerhölzer, darauf zwei Lagen Balken.
                foreach (float s in new[] { -0.5f, 0.5f }) liste.Add(new(new(x + s, oben + 0.05f, z), new(0.12f, 0.1f, 0.66f), 0));
                for (int b = 0; b < 3; b++) liste.Add(new(new(x + 0.04f * (b - 1), oben + 0.18f, z + 0.21f * (b - 1)), new(1.55f - 0.1f * b, 0.16f, 0.17f), 0));
                for (int b = 0; b < 2; b++) liste.Add(new(new(x - 0.05f + 0.1f * hell, oben + 0.34f, z + 0.2f * (b - 0.5f)), new(1.4f + 0.1f * b, 0.16f, 0.17f), 0));
            }
            else
            {
                // Stützbock: zwei Stützen auf Schwellen, Querholz darüber.
                float h = 0.8f + 0.2f * hell;
                foreach (float s in new[] { -0.55f, 0.55f })
                {
                    liste.Add(new(new(x + s, oben + 0.06f, z), new(0.14f, 0.12f, 0.7f), 0));
                    liste.Add(new(new(x + s, oben + 0.12f + h / 2, z), new(0.13f, h, 0.13f), 0));
                }
                liste.Add(new(new(x, oben + 0.12f + h + 0.07f, z), new(1.5f, 0.14f, 0.15f), 0));
            }
        }
        return liste;
    }
}
