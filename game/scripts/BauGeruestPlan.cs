using V = System.Numerics.Vector3;

namespace Reichsgilde;

// Die Vorlagen aus requisiten/baugeruest.glb. Jede ist einen Meter lang und wird nur längs gestreckt.
internal enum Geruestform { Baum, Laengs, Quer, Bohle, Stab, BundKreuz, BundSchraeg, BundLeiter, BundQuer, Wandhalt }

// Was ein Teil im Gerüst ist (für Reihenfolge und Prüfung); Bünde gehören zu dem Holz, das sie halten.
internal enum Geruestart { Pfosten, Schwelle, Laengsstange, Querholz, Bohle, Strebe, Leiter, Rueckbindung }

// Fenster und Türen des fertigen Hauses (Raum der Baustelle). Vor einem Fenster steht kein Pfosten, vor einer Tür gar nichts.
internal readonly record struct Hausoeffnung(V Min, V Max, bool Tuer);

// Ein Teil in seiner Endlage. X, Y, Z: Spalten der Matrix samt Streckung. Feld, Stock: Gerüstfeld und Lage, zu denen es gehört.
// Ab: Das Feld muss so hoch gewachsen sein. Wand: Das Haus muss so hoch gemauert sein (Rückbindung und alles, was an ihr hängt).
// Pfosten: Ort ist der Fuß, Ab die Unterkante und Oben die Oberkante des Stücks; es wächst dazwischen. Feld2: das zweite Feld, das er trägt (−1: keines).
internal readonly record struct Geruestteil(Geruestform Form, Geruestart Art, int Feld, int Stock, V X, V Y, V Z, V Ort, float Ab, float Wand = 0, float Oben = 0, int Feld2 = -1, float Oben2 = 0);

// Ein Feld zwischen zwei Pfostenpaaren: Seite wie BauStellen.Nach, längs von S0 bis S1, Innen und Aussen: Achsen der beiden Pfostenreihen (Abstand von der Mitte).
// Hoch: oberste Lage (0 = unterste). Versatz: wann es an der Reihe ist (BauGeruest.FeldHoehe).
internal readonly record struct Planfeld(int Seite, float S0, float S1, float Innen, float Aussen, int Hoch, float Versatz);

// Eine begehbare Bohlenfläche; auf jede führt eine Leiter, im selben Feld oder von nebenan.
internal readonly record struct Belag(int Feld, int Seite, int Stock, float S0, float S1, float Innen, float Aussen, float Oben);

/// <summary>
/// Bauplan eines Holzgerüsts mit zwei Pfostenreihen aus den Maßen des Hauses (S2-22: nur vorn und links). Reine Rechnung ohne Szene.
/// Von der Seite gesehen wird das fertige Haus in ein Tiefenbild gezeichnet; kein Holz kommt weiter nach innen, als dort etwas steht.
/// Wo kein Platz ist, fehlt das Feld. Der Umriss (Modellmaß + 0,45 m) ist die Grenze nach außen; wo am Platz nichts im Weg ist (BauFreiraum),
/// liegt sie vorn oder links 20 cm weiter draußen (S2-24).
/// </summary>
internal sealed class BauGeruestPlan
{
    public const float Pfosten = 0.055f, Stange = 0.05f, Stab = 0.0365f;
    public const int Hoechstens = 32000; // Dreiecke je Baustelle in der Nähe
    private static readonly int[] Dreiecke = { 60, 60, 44, 28, 32, 32, 32, 32, 24, 64 }; // je Vorlage, Reihenfolge wie Geruestform
    private const float Raster = 0.05f, Anschluss = Pfosten + Stange, Querhoehe = 0.09f, Bohle = 0.05f, Rand = 0.0675f;
    private const float Schwelle = 0.07f, Neigung = 0.268f; // Leiter: rund 75 Grad
    // Belagbreiten, Zahl der Bohlen und Gewicht bei der Auswahl: die breiteste, die passt.
    private static readonly (float Breite, int Bahnen, float Wert)[] Breiten = { (1.20f, 5, 1.10f), (0.90f, 4, 1f), (0.72f, 3, 0.88f), (0.515f, 2, 0.70f), (0.41f, 2, 0.60f) };
    private const int NurWeit = 1; // so viele Breiten am Ende der Liste gibt es nur an der hinausgerückten Linie
    public const float Weiter = 0.20f; // so viel rückt die Linie hinaus, wo Platz ist
    private const float Einzelbelag = 1f; // ein einzelnes Feld mit kürzerem Belag wirkt verloren und wird nicht gebaut

    // Welche Netze und Marker des Modells für den Plan zählen. Wappen und Ausleger hängen vor der Wand, stehen aber nicht im Rohbau.
    public static bool IstSchild(string knoten) => knoten is "Wappen" or "Ausleger" or "Aufzug";
    public static bool IstFenster(string? stoff) => stoff is "Fenster" or "Glas" or "Bleinetz";
    public static bool IstTuer(string knoten) => knoten is "Haustuer" or "Holztuer" or "Einrichtung_Eisentuer" || knoten.EndsWith("Hoftor");
    public static bool IstTuermarke(string knoten) => knoten == "Anker_Tuer" || knoten.StartsWith("Tuer_wohnhaus");

    public float[] Lagen { get; private set; } = Array.Empty<float>();
    public List<Planfeld> Felder { get; } = new();
    public List<Geruestteil> Teile { get; } = new();
    public List<Belag> Belaege { get; } = new();

    // Gerüstlagen für den Außenbau: zu enge auslassen, sehr hohe Reste gleichmäßig teilen. Geschossbalken und Schnitt des Hauses bleiben davon unberührt.
    public static float[] Arbeitslagen(float[] lagen)
    {
        var liste = new List<float>();
        float unten = 0;
        foreach (float lage in lagen)
        {
            float weg = lage - unten;
            if (liste.Count > 0 && weg < 2.30f) continue;
            int teile = weg <= 3.30f ? 1 : (int)MathF.Ceiling(weg / 3.30f);
            if (weg / teile < 2.30f) teile = 1; // geht nicht auf
            if (teile == 1 && weg > 3.60f)
            {
                // Eine Lage wäre zu hoch, zwei zu eng: eine übliche Lage, der Rest darüber bleibt frei.
                liste.Add(unten += 3.30f);
                continue;
            }
            for (int i = 1; i <= teile; i++) liste.Add(unten + weg * i / teile);
            unten = lage;
        }
        return liste.ToArray();
    }

    // So weit liegt der Belag unter dem Ende seiner Lage: üblich 0,70 m, höher, wo sonst Läden im Weg sind. Eine Zahl je Seite.
    private static readonly float[] UnterLagen = { 0.70f, 0.60f, 0.50f };
    private float _unter = 0.70f;
    private float _ende = float.PositiveInfinity; // so weit darf die Seite an der Ecke reichen, ohne ins Gerüst der Vorderseite zu laufen
    private float Belaghoehe(int stock) => Lagen[stock] - _unter;
    public int Dreieckszahl => Teile.Sum(t => Dreiecke[(int)t.Form]);

    // Ansicht einer Seite: längs s (wie BauStellen.Laengs), nach außen o, Höhe y.
    private sealed class Ansicht
    {
        public readonly V Aussen, Laengs;
        public readonly float Lang, Linie, Oben;
        public readonly float[,] Haus, Alles; // äußerster Punkt je Zelle; −∞: nichts
        public readonly float[,] Vorstand; // äußerster Punkt vom Boden bis zu dieser Zelle, samt den beiden Nachbarspalten
        public readonly int Ns, Ny;
        private readonly IReadOnlyList<BauRohbau.Dreieck> _haus;

        public Ansicht(int seite, float breite, float tiefe, float weiter, float oben, IReadOnlyList<BauRohbau.Dreieck> haus, IReadOnlyList<BauRohbau.Dreieck> schilder)
        {
            Aussen = BauStellen.Nach[seite];
            Laengs = V.Cross(V.UnitY, Aussen);
            (Lang, Linie, Oben, _haus) = (seite % 2 == 0 ? breite : tiefe, (seite % 2 == 0 ? tiefe : breite) / 2 + weiter, oben, haus);
            (Ns, Ny) = ((int)MathF.Ceiling(Lang / Raster), (int)MathF.Ceiling(oben / Raster));
            Haus = new float[Ns, Ny];
            for (int i = 0; i < Ns; i++) for (int k = 0; k < Ny; k++) Haus[i, k] = float.NegativeInfinity;
            foreach (var d in haus) Zeichnen(Haus, d);
            Alles = (float[,])Haus.Clone();
            foreach (var d in schilder) Zeichnen(Alles, d);
            Vorstand = new float[Ns, Ny];
            for (int i = 0; i < Ns; i++)
            {
                float m = float.NegativeInfinity;
                for (int k = 0; k < Ny; k++) Vorstand[i, k] = m = Math.Max(m, Groesste(Alles, Math.Max(i - 1, 0), Math.Min(i + 1, Ns - 1), k, k));
            }
        }

        public int Is(float s) => Math.Clamp((int)MathF.Floor((s + Lang / 2) / Raster), 0, Ns - 1);
        public int Iy(float y) => Math.Clamp((int)MathF.Floor(y / Raster), 0, Ny - 1);
        public V Punkt(float s, float o, float y) => Laengs * s + Aussen * o + V.UnitY * y;

        private void Zeichnen(float[,] bild, in BauRohbau.Dreieck d)
        {
            if (Math.Max(V.Dot(d.A, Aussen), Math.Max(V.Dot(d.B, Aussen), V.Dot(d.C, Aussen))) < Linie - 3 || Math.Min(d.A.Y, Math.Min(d.B.Y, d.C.Y)) > Oben) return; // tief hinten: für das Gerüst ohne Belang
            // Mit einfachen Zahlen statt Vektoren: Diese Schleife ist der größte Teil der Rechenzeit.
            float s0 = V.Dot(d.A, Laengs) + Lang / 2, y0 = d.A.Y, o0 = V.Dot(d.A, Aussen);
            float sb = V.Dot(d.B, Laengs) + Lang / 2 - s0, yb = d.B.Y - y0, ob = V.Dot(d.B, Aussen) - o0;
            float sc = V.Dot(d.C, Laengs) + Lang / 2 - s0, yc = d.C.Y - y0, oc = V.Dot(d.C, Aussen) - o0;
            float mass = Math.Max(Math.Max(MathF.Abs(sb), MathF.Abs(yb)), Math.Max(Math.Max(MathF.Abs(sc), MathF.Abs(yc)), Math.Max(MathF.Abs(sb - sc), MathF.Abs(yb - yc))));
            int n = Math.Clamp((int)MathF.Ceiling(mass / (Raster * 0.5f)), 1, 900), ns = Ns - 1, ny = Ny - 1;
            float teil = 1f / n, oben = Oben;
            (sb, yb, ob, sc, yc, oc) = (sb * teil, yb * teil, ob * teil, sc * teil, yc * teil, oc * teil);
            for (int i = 0; i <= n; i++)
            {
                float si = s0 + sb * i, yi = y0 + yb * i, oi = o0 + ob * i;
                for (int k = 0; k <= n - i; k++)
                {
                    float y = yi + yc * k;
                    if (y < 0.02f || y >= oben) continue; // der Boden selbst zählt nicht
                    int a = (int)((si + sc * k) / Raster), b = (int)(y / Raster);
                    if (a < 0) a = 0; else if (a > ns) a = ns;
                    if (b > ny) b = ny;
                    float o = oi + oc * k;
                    if (o > bild[a, b]) bild[a, b] = o;
                }
            }
        }

        public static float Groesste(float[,] bild, int s0, int s1, int y0, int y1)
        {
            float m = float.NegativeInfinity;
            for (int i = s0; i <= s1; i++) for (int k = y0; k <= y1; k++) m = Math.Max(m, bild[i, k]);
            return m;
        }

        public float Groesste(float s0, float s1, float y0, float y1) => Groesste(Alles, Is(s0), Is(s1), Iy(y0), Iy(y1));

        // Je halbem Meter die Dreiecke, die dort stehen; tief hinten Liegendes fehlt.
        private List<BauRohbau.Dreieck>[]? _spalten;
        private int Spalte(float s) => Math.Clamp((int)MathF.Floor((s + Lang / 2) * 2), 0, _spalten!.Length - 1);

        private void Einordnen()
        {
            _spalten = new List<BauRohbau.Dreieck>[(int)MathF.Ceiling(Lang * 2)];
            for (int i = 0; i < _spalten.Length; i++) _spalten[i] = new();
            foreach (var d in _haus)
            {
                if (Math.Max(V.Dot(d.A, Aussen), Math.Max(V.Dot(d.B, Aussen), V.Dot(d.C, Aussen))) < Linie - 4) continue;
                float a = V.Dot(d.A, Laengs), b = V.Dot(d.B, Laengs), c = V.Dot(d.C, Laengs);
                int bis = Spalte(Math.Max(a, Math.Max(b, c)) + 0.01f);
                for (int i = Spalte(Math.Min(a, Math.Min(b, c)) - 0.01f); i <= bis; i++) _spalten[i].Add(d);
            }
        }

        // Äußerste Fläche des Hauses genau an dieser Stelle; −∞: nichts.
        public float Wand(float s, float y)
        {
            if (_spalten is null) Einordnen();
            float beste = float.NegativeInfinity;
            foreach (var (a, b, c) in _spalten![Spalte(s)])
            {
                float ay = a.Y - y, by = b.Y - y, cy = c.Y - y;
                if (ay > 0 && by > 0 && cy > 0 || ay < 0 && by < 0 && cy < 0) continue;
                float az = V.Dot(a, Laengs) - s, bz = V.Dot(b, Laengs) - s, cz = V.Dot(c, Laengs) - s;
                if (az > 0 && bz > 0 && cz > 0 || az < 0 && bz < 0 && cz < 0) continue;
                float flaeche = (bz - az) * (cy - ay) - (cz - az) * (by - ay);
                if (MathF.Abs(flaeche) < 1e-7f) continue;
                float u = (bz * cy - cz * by) / flaeche, v = (cz * ay - az * cy) / flaeche, w = 1 - u - v;
                if (u < -1e-4f || v < -1e-4f || w < -1e-4f) continue;
                beste = Math.Max(beste, u * V.Dot(a, Aussen) + v * V.Dot(b, Aussen) + w * V.Dot(c, Aussen));
            }
            return beste;
        }
    }

    // dreiecke: das fertige Haus; schilder: Wappen, Ausleger und Ähnliches, das vor der Wand hängt. breite, tiefe: Umriss des Gerüsts.
    // vornWeiter, linksWeiter: Dort ist am Platz frei, die Linie liegt um Weiter draußen.
    public static BauGeruestPlan Planen(IReadOnlyList<BauRohbau.Dreieck> dreiecke, IReadOnlyList<BauRohbau.Dreieck> schilder, IReadOnlyList<Hausoeffnung> oeffnungen,
        float breite, float tiefe, float[] lagen, bool vornWeiter = false, bool linksWeiter = false)
    {
        var plan = new BauGeruestPlan { Lagen = Arbeitslagen(lagen) };
        float oben = plan.Lagen[^1] + 1.5f, vorn = float.PositiveInfinity;
        var ansichten = new Ansicht[2];
        Parallel.For(0, 2, i => ansichten[i] = new Ansicht(i * 3, breite, tiefe, (i == 0 ? vornWeiter : linksWeiter) ? Weiter : 0, oben, dreiecke, schilder)); // vorn und links
        foreach (int seite in new[] { 0, 3 })
        {
            var ansicht = ansichten[seite / 3];
            int zuvor = plan.Felder.Count;
            plan.SeitePlanen(ansicht, seite, oeffnungen, o => TuerSeite(o, breite, tiefe) == seite, vorn, seite == 0 ? vornWeiter : linksWeiter);
            // Die Ecke gehört der Vorderseite, wenn ihr Gerüst bis dorthin reicht; die linke endet stumpf davor.
            if (seite == 0 && plan.Felder.Count > zuvor && plan.Felder.Min(f => f.S0) < -breite / 2 + 1.6f) vorn = plan.Felder[zuvor].Innen - 0.22f;
        }
        // Lagen, die kein Feld nutzt, fallen weg: Der Abbau verteilt sich dann auf das, was wirklich steht.
        int hoechste = plan.Felder.Select(f => f.Hoch).DefaultIfEmpty(0).Max();
        plan.Lagen = plan.Lagen[..(hoechste + 1)];
        // Zu viele Dreiecke: zuerst die Stricke der inneren Reihe von oben weglassen, die niemand sieht.
        for (int lage = hoechste; lage >= 0 && plan.Dreieckszahl > Hoechstens; lage--)
            plan.Teile.RemoveAll(t => t.Form == Geruestform.BundQuer && t.Stock == lage && V.Dot(-t.Z, BauStellen.Nach[plan.Felder[t.Feld].Seite]) < 0);
        return plan;
    }

    // Die Seite, der eine Tür am nächsten liegt. So zählt auch eine Tür hinten in einer Laube oder Bogenhalle.
    private static int TuerSeite(Hausoeffnung o, float breite, float tiefe)
    {
        var mitte = (o.Min + o.Max) / 2;
        return Enumerable.Range(0, 4).MinBy(i => (i % 2 == 0 ? tiefe : breite) / 2 - V.Dot(mitte, BauStellen.Nach[i]));
    }

    private void SeitePlanen(Ansicht a, int seite, IReadOnlyList<Hausoeffnung> oeffnungen, Func<Hausoeffnung, bool> eigen, float ende, bool weiter)
    {
        int n = a.Ns, k = Lagen.Length;
        _ende = ende;
        // Türen sperren den Streifen davor in ganzer Höhe, samt Schwelle und Stufen; Fenster nur die Pfosten.
        var tuer = new bool[n];
        var fenster = new float[n]; // Unterkante des tiefsten Fensters in dieser Spalte
        Array.Fill(fenster, float.PositiveInfinity);
        foreach (var o in oeffnungen)
        {
            float s0 = V.Dot(o.Min, a.Laengs), s1 = V.Dot(o.Max, a.Laengs), aussen = Math.Max(V.Dot(o.Min, a.Aussen), V.Dot(o.Max, a.Aussen));
            if (s0 > s1) (s0, s1) = (s1, s0);
            int i0 = a.Is(s0), i1 = a.Is(s1);
            float wand = Ansicht.Groesste(a.Haus, i0, i1, a.Iy(Math.Max(o.Min.Y, 0.6f)), a.Iy(Math.Max(o.Max.Y, 1.2f)));
            if (aussen < a.Linie - 3 || aussen < wand - 0.7f && !(o.Tuer && eigen(o))) continue; // liegt an einer anderen Seite oder innen
            if (!o.Tuer) { for (int i = a.Is(s0 - 0.08f); i <= a.Is(s1 + 0.08f); i++) fenster[i] = Math.Min(fenster[i], o.Min.Y); continue; }
            float mitte = (s0 + s1) / 2, halb = Math.Max((s1 - s0) / 2 + 0.1f, 0.8f), glatt = Mittlere(a, mitte);
            i0 = a.Is(mitte - halb); i1 = a.Is(mitte + halb);
            bool Stufe(int i) => Ansicht.Groesste(a.Haus, i, i, 0, a.Iy(0.45f)) > glatt + 0.12f;
            for (int schritt = 0; schritt < 40 && i0 > 0 && Stufe(i0 - 1); schritt++) i0--;
            for (int schritt = 0; schritt < 40 && i1 < n - 1 && Stufe(i1 + 1); schritt++) i1++;
            for (int i = i0; i <= i1; i++) tuer[i] = true;
        }

        // Eine Breite, ein Abstand von der Linie und eine Belaghöhe je Seite: die Wahl, die am meisten Haus erreicht.
        (float Wert, float Aussen, int Breite, float Unter, List<(int Von, int Bis, int Hoch)> Felder) beste = (0, 0, 0, 0, new());
        foreach (float unter in UnterLagen)
        {
            _unter = unter;
            // Je Lage und Spalte: äußerster Punkt neben Stangen und Belag, auf dem Weg darüber und der Wand dahinter.
            float[,] neben = new float[k, n], weg = new float[k, n], dahinter = new float[k, n];
            for (int lage = 0; lage < k; lage++)
            {
                float z = Belaghoehe(lage);
                for (int i = 0; i < n; i++)
                {
                    neben[lage, i] = Ansicht.Groesste(a.Alles, i, i, a.Iy(z - 0.24f), a.Iy(z - 0.005f));
                    weg[lage, i] = Ansicht.Groesste(a.Alles, i, i, a.Iy(z), a.Iy(z + 1.85f));
                    dahinter[lage, i] = Ansicht.Groesste(a.Haus, i, i, a.Iy(z + 0.5f), a.Iy(z + 1.3f));
                }
            }
            for (int b = 0; b < Breiten.Length - (weiter ? 0 : NurWeit); b++)
                for (float abstand = Breiten[b].Bahnen == 2 ? 0.10f : 0.155f; abstand < 1.7f; abstand += 0.05f)
                {
                    float achse = a.Linie - abstand;
                    var (wert, felder) = Verteilen(a, achse - Breiten[b].Breite - 2 * Rand, achse, Breiten[b].Wert, tuer, fenster, neben, weg, dahinter, ende);
                    if (wert > beste.Wert * 1.03f + 0.001f) beste = (wert, achse, b, unter, felder);
                }
        }
        _unter = beste.Unter;
        if (beste.Felder.Count > 0) Bauen(a, seite, beste.Aussen, Breiten[beste.Breite], beste.Felder);
    }

    // Übliche Wand neben einer Tür (Median ohne die Stufen).
    private static float Mittlere(Ansicht a, float s)
    {
        var werte = new List<float>();
        for (int i = a.Is(s - 3); i <= a.Is(s + 3); i++)
        {
            float w = Ansicht.Groesste(a.Haus, i, i, a.Iy(0.9f), a.Iy(1.6f));
            if (w > a.Linie - 3) werte.Add(w);
        }
        werte.Sort();
        return werte.Count == 0 ? a.Linie : werte[werte.Count / 2];
    }

    // Beste Aufteilung einer Seite in Felder von 1,6 bis 2,2 m (Endfelder ab 1,4 m, sonst passt keine Leiter hinein), von links nach rechts gerechnet.
    private (float Wert, List<(int Von, int Bis, int Hoch)> Felder) Verteilen(Ansicht a, float innen, float aussen, float breitenwert, bool[] tuer, float[] fenster,
        float[,] neben, float[,] weg, float[,] dahinter, float ende)
    {
        int n = a.Ns, k = Lagen.Length;
        // Wie hoch kann an jeder Stelle ein Pfostenpaar stehen?
        var frei = Pfostenhoehen(a, innen, tuer, fenster);
        var sperre = new int[k, n + 1];
        var wand = new int[k, n + 1];
        var luecke = new float[k, n + 1];
        for (int lage = 0; lage < k; lage++)
            for (int i = 0; i < n; i++)
            {
                bool zu = tuer[i] || neben[lage, i] > innen + 0.035f || weg[lage, i] > aussen - Rand - Math.Min(0.45f, aussen - innen - 2 * Rand - 0.155f);
                bool steht = dahinter[lage, i] > innen - 0.60f;
                sperre[lage, i + 1] = sperre[lage, i] + (zu ? 1 : 0);
                wand[lage, i + 1] = wand[lage, i] + (steht ? 1 : 0);
                luecke[lage, i + 1] = luecke[lage, i] + (steht ? Math.Max(0, innen - dahinter[lage, i]) : 0);
            }
        int kurz = (int)MathF.Round(1.40f / Raster), lang = (int)MathF.Round(2.2f / Raster), rand = 4; // Platz für überstehende Enden bis zum Umriss
        int letzte = Math.Min(n - 1 - rand, float.IsPositiveInfinity(ende) ? n : a.Is(ende));
        var wert = new float[n];       // bestes Ergebnis bis zur Spalte i, ohne offenes Feld
        // Dasselbe, mit einem Pfostenpaar genau bei i als Ende eines Feldes. Art 1: Das Feld steht noch allein und ist zu kurz dafür, es braucht rechts einen Nachbarn.
        var pfosten = new float[2, n];
        var ausWert = new int[n];      // −1: nichts bei i, sonst Pfosten dort
        var aus = new (int Von, int Hoch, bool Kette, int Art)[2, n];
        for (int i = 0; i < n; i++) pfosten[0, i] = pfosten[1, i] = float.NegativeInfinity;
        // So lang muss ein einzelnes Feld sein, damit neben dem Loch der Leiter Einzelbelag bleibt.
        float allein = Einzelbelag + 0.2365f + (Belaghoehe(0) - 0.09f) * Neigung;
        for (int i = 0; i < n; i++)
        {
            wert[i] = i == 0 ? 0 : wert[i - 1];
            ausWert[i] = -1;
            if (i > letzte || i < rand + kurz || frei[i] <= 0) continue;
            for (int l = kurz; l <= lang && i - l >= rand; l++)
            {
                int j = i - l;
                if (frei[j] <= 0) continue;
                float meter = l * Raster, summe = 0;
                int hoch = -1;
                for (int lage = 0; lage < k; lage++)
                {
                    if (Math.Min(frei[i], frei[j]) < Belaghoehe(lage) - 0.08f || sperre[lage, Math.Min(i + 3, n)] > sperre[lage, Math.Max(j - 2, 0)]) break;
                    int zahl = wand[lage, i + 1] - wand[lage, j];
                    if (zahl < 0.45f * (l + 1)) break;
                    summe += meter * (0.5f + 0.5f * zahl / (l + 1)) - 0.8f * (luecke[lage, i + 1] - luecke[lage, j]) * Raster;
                    hoch = lage;
                }
                if (hoch < 0) continue;
                float guete = summe * breitenwert - 0.12f - 0.35f * MathF.Abs(meter - 1.9f) - (meter < 1.59f ? 0.15f : 0);
                int vor = pfosten[1, j] > pfosten[0, j] ? 1 : 0, neu = meter < allein ? 1 : 0;
                if (guete + pfosten[vor, j] > pfosten[0, i]) (pfosten[0, i], aus[0, i]) = (guete + pfosten[vor, j], (j, hoch, true, vor));
                float einzeln = guete + (j > 0 ? wert[j - 1] : 0) - 0.4f;
                if (einzeln > pfosten[neu, i]) (pfosten[neu, i], aus[neu, i]) = (einzeln, (j, hoch, false, 0));
            }
            if (pfosten[0, i] > wert[i]) (wert[i], ausWert[i]) = (pfosten[0, i], i);
        }
        var felder = new List<(int, int, int)>();
        for (int i = n - 1; i > 0;)
        {
            if (ausWert[i] < 0) { i--; continue; }
            int p = i, art = 0;
            while (true)
            {
                var (von, hoch, kette, zuvor) = aus[art, p];
                felder.Add((von, p, hoch));
                (p, art) = (von, zuvor);
                if (!kette) break;
            }
            i = p - 1;
        }
        felder.Reverse();
        return (wert[n - 1], felder);
    }

    // Freie Höhe für den inneren Pfosten je Spalte, ab dem Boden gemessen: der Stamm und je Seite eine Zelle Luft.
    private static float[] Pfostenhoehen(Ansicht a, float innen, bool[] tuer, float[] fenster)
    {
        var frei = new float[a.Ns];
        for (int i = 1; i < a.Ns - 1; i++)
        {
            if (tuer[i - 1] || tuer[i] || tuer[i + 1]) continue;
            int von = 0, bis = a.Ny; // erste Zelle, in der etwas zu weit vorsteht
            while (von < bis)
            {
                int m = (von + bis) / 2;
                if (a.Vorstand[i, m] <= innen - Pfosten - 0.01f) von = m + 1; else bis = m;
            }
            frei[i] = Math.Min(von * Raster, fenster[i] - 0.05f);
        }
        return frei;
    }

    // ── Aus Feldern werden Hölzer ──
    private void Bauen(Ansicht a, int seite, float aussen, (float Breite, int Bahnen, float Wert) mass, List<(int Von, int Bis, int Hoch)> felder)
    {
        float innen = aussen - mass.Breite - 2 * Rand;
        float S(int i) => (i + 0.5f) * Raster - a.Lang / 2;
        // Zusammenhängende Felder teilen sich die Pfosten.
        for (int von = 0; von < felder.Count;)
        {
            int bis = von;
            while (bis + 1 < felder.Count && felder[bis + 1].Von == felder[bis].Bis) bis++;
            Abschnitt(a, seite, innen, aussen, mass, felder.GetRange(von, bis - von + 1).Select(f => (S(f.Von), S(f.Bis), f.Hoch)).ToList());
            von = bis + 1;
        }
    }

    private void Abschnitt(Ansicht a, int seite, float innen, float aussen, (float Breite, int Bahnen, float Wert) mass, List<(float S0, float S1, int Hoch)> roh)
    {
        var hoch = roh.Select(f => f.Hoch).ToArray();
        int erstes = Felder.Count, teile = Teile.Count, belaege = Belaege.Count;
        void Zurueck()
        {
            Felder.RemoveRange(erstes, Felder.Count - erstes);
            Teile.RemoveRange(teile, Teile.Count - teile);
            Belaege.RemoveRange(belaege, Belaege.Count - belaege);
        }
        // Noch einmal, einige Felder nur bis zur Lage darunter. Wo damit nichts bleibt, fehlt das Feld, und die Reihe zerfällt.
        void Kuerzen(Func<int, bool> welche, int lage)
        {
            Zurueck();
            var rest = roh.Select((q, g) => welche(g) ? (q.S0, q.S1, Hoch: lage - 1) : q).ToList();
            for (int von = 0, g = 0; g <= rest.Count; g++)
                if (g == rest.Count || rest[g].Hoch < 0)
                {
                    if (g > von) Abschnitt(a, seite, innen, aussen, mass, rest.GetRange(von, g - von));
                    von = g + 1;
                }
        }
        for (int f = 0; f < roh.Count; f++)
        {
            float mitte = (roh[f].S0 + roh[f].S1) / 2;
            int viertel = Math.Clamp((int)MathF.Floor((mitte / a.Lang + 0.5f) * 4), 0, 3);
            // Dieselben 16 Zeitfelder wie bisher; liegen mehrere Felder in einem, kommen sie kurz nacheinander.
            int gleiche = Felder.Count(q => q.Seite == seite && Math.Clamp((int)MathF.Floor(((q.S0 + q.S1) / 2 / a.Lang + 0.5f) * 4), 0, 3) == viertel);
            Felder.Add(new(seite, roh[f].S0, roh[f].S1, innen, aussen, hoch[f], Math.Min(1, (seite * 4 + viertel) * 7 % 16 / 15f + gleiche * 0.022f)));
        }

        Pfostenreihen(a, erstes, roh.Count, innen, aussen);
        var loecher = new HashSet<(int Feld, int Lage, int Richtung)>();
        for (int lage = 0; lage < Lagen.Length; lage++)
            for (int f = 0; f < roh.Count;)
            {
                if (hoch[f] < lage) { f++; continue; }
                int bis = f;
                while (bis + 1 < roh.Count && hoch[bis + 1] >= lage) bis++;
                float mauer = lage == 0 ? 0 : Belaghoehe(lage) + 0.1f; // obere Lage erst belegen, wenn die Mauer ihren Halt trägt
                // Das Loch einer Leiter ist so breit wie der Belag, darum steht sie am Ende der Reihe: abwechselnd links und rechts, damit die nächste auf vollen Bohlen steht.
                // Ist an beiden Enden etwas im Weg, rückt sie nach innen, und was hinter dem Loch liegt, bekommt eine eigene. Wohin keine führt, da fällt der Belag weg.
                var (leitern, versorgt) = (new Aufstieg?[roh.Count], new bool[roh.Count]);
                void Aufgaenge(int links, int rechts)
                {
                    for (int weiter = 0; weiter <= rechts - links; weiter++)
                        foreach (float ueber in new[] { 0.30f, 0.10f, 0.04f }) // die späteren Runden nur, wo sonst keine Leiter passt: Sie endet knapp unter der Dachkante
                            foreach (int r in lage % 2 == 0 ? new[] { -1, 1 } : new[] { 1, -1 })
                            {
                                int g = r < 0 ? links + weiter : rechts - weiter, von = r < 0 ? g : links, ende = r < 0 ? rechts : g;
                                // Der Fuß braucht volle Bohlen: nicht dort, wo darunter das Loch einer Leiter ist.
                                if (lage > 0 && loecher.Contains((g, lage - 1, r)) || Leiter(a, erstes + g, lage, r, mass.Breite, mauer, ueber) is not { } neu) continue;
                                leitern[g] = neu;
                                loecher.Add((g, lage, r));
                                Array.Fill(versorgt, true, von, ende - von + 1);
                                if (von > links) Aufgaenge(links, von - 1);
                                if (ende < rechts) Aufgaenge(ende + 1, rechts);
                                return;
                            }
                }
                Aufgaenge(f, bis);
                if (Array.IndexOf(versorgt, false, f, bis - f + 1) >= 0)
                {
                    Kuerzen(g => g >= f && g <= bis && !versorgt[g], lage);
                    return;
                }
                int gebunden = 0;
                for (int g = f; g <= bis; g++)
                {
                    bool strebe = (g - f + lage) % 2 == 0 || f == bis;
                    Lage(a, erstes + g, lage, mass, g == f, g == bis, strebe, leitern[g], mauer);
                    // Rückbindung in jedem zweiten Feld, wenigstens in einem.
                    if (((g - f) % 2 == 0 || gebunden == 0) && Halt(a, innen, roh[g].S0, roh[g].S1, lage, leitern[g]) is { } halt)
                    {
                        Rueckbinden(a, erstes + g, lage, halt.S, halt.Wand);
                        gebunden++;
                    }
                }
                if (gebunden == 0 && lage > 0)
                {
                    // Eine obere Lage ohne Halt am Haus wird nicht gebaut.
                    Kuerzen(g => g >= f && g <= bis, lage);
                    return;
                }
                f = bis + 1;
            }
        if (roh.Count == 1 && Belaege.Skip(belaege).All(b => b.S1 - b.S0 < Einzelbelag)) Zurueck();
    }

    // Wo die Rückbindung am Haus sitzt: ein ebenes, festes Stück Wand hinter dem Feld, möglichst nahe der Mitte.
    // Nicht dort, wo die Leiter durch den Belag kommt, und nicht unter einem Querholz.
    private (float S, float Wand)? Halt(Ansicht a, float innen, float s0, float s1, int lage, Aufstieg? leiter)
    {
        float y = Belaghoehe(lage) - Bohle - Querhoehe - 2 * Stange - Stab, laenge = s1 - s0;
        for (float weg = leiter is null ? 0.17f : 0; weg < laenge / 2 - 0.25f; weg += 0.05f)
            foreach (int r in new[] { 1, -1 })
            {
                float s = (s0 + s1) / 2 + r * weg;
                if (leiter is { } l && (s - l.Quer) * l.Richtung > -0.13f) continue;
                float wand = a.Wand(s, y);
                if (wand < innen - 0.75f || wand > innen + 0.02f) continue;
                bool eben = true;
                foreach (float ds in new[] { -0.05f, 0, 0.05f })
                    foreach (float dy in new[] { -0.05f, 0.05f, 0.15f })
                        eben &= MathF.Abs(a.Wand(s + ds, y + dy) - wand) < 0.035f;
                if (eben && a.Groesste(s - 0.06f, s + 0.06f, y - 0.05f, y + 0.15f) < wand + 0.04f) return (s, wand);
            }
        return null;
    }

    private Geruestteil Teil(Geruestform form, Geruestart art, int feld, int stock, V x, V aussen, V hoch, V ort, float ab, float wand = 0, float lang = 1, float quer = 1, float dick = 1) =>
        // Die Vorlagen sind mit z nach oben gebaut und mit y nach oben gespeichert: gespeichertes Y ist gebautes z, gespeichertes Z ist gebautes −y.
        new(form, art, feld, stock, x * lang, hoch * dick, -aussen * quer, ort, ab, wand);

    // Durchgehende Stämme aus Stücken je Lage. Das unterste steht auf einer Schwelle oder, wo dafür kein Platz ist, im Boden.
    private void Pfostenreihen(Ansicht a, int erstes, int zahl, float innen, float aussen)
    {
        for (int p = 0; p <= zahl; p++)
        {
            int links = p > 0 ? erstes + p - 1 : -1, rechts = p < zahl ? erstes + p : -1, eins = links >= 0 ? links : rechts, zwei = links >= 0 ? rechts : -1;
            float s = p < zahl ? Felder[erstes + p].S0 : Felder[erstes + p - 1].S1;
            foreach (float o in new[] { innen, aussen })
            {
                float frei = 0;
                int zelle = 0; // geprüft wird in ganzen Zellen: aufaddierte Kommazahlen überspringen eine, und der Kopf steckt im Haus
                while (zelle < a.Ny - 1 && Ansicht.Groesste(a.Alles, a.Is(s - 0.05f), a.Is(s + 0.05f), zelle, zelle) <= o - Pfosten - 0.01f) (zelle, frei) = (zelle + 1, frei + Raster);
                float Ende(int feld) => feld < 0 ? 0 : Math.Min(Belaghoehe(Felder[feld].Hoch) + (o == innen ? 0.30f : 0.42f) + 0.06f * ((p * 5 + feld) % 4), Math.Min(frei - 0.02f, Lagen[Felder[feld].Hoch]));
                float e1 = Ende(eins), e2 = Ende(zwei);
                bool schwelle = a.Groesste(s - 0.19f, s + 0.19f, 0, Schwelle) <= o - 0.1f;
                float fuss = schwelle ? Schwelle : -0.15f;
                // Eine Schwelle ist kürzer, wo der Umriss, an der Ecke die Schwelle der Vorderseite oder dicht daneben die Schwelle der vorigen Feldreihe liegt.
                float von = Math.Max(s - 0.18f, 0.01f - a.Lang / 2), bis = Math.Min(s + 0.18f, Math.Min(a.Lang / 2 - 0.01f, _ende + 0.12f));
                if (p == 0 && erstes > 0 && Felder[erstes - 1].Seite == Felder[erstes].Seite) von = Math.Max(von, Felder[erstes - 1].S1 + 0.19f);
                float laenge = bis - von > 0.3599f ? 0.36f : bis - von;
                if (schwelle) Teile.Add(Teil(Geruestform.Bohle, Geruestart.Schwelle, eins, 0, a.Laengs, V.Cross(V.UnitY, a.Laengs), V.UnitY, a.Punkt(von, o, 0), 0.25f, 0, laenge, 0.18f / 0.205f, Schwelle / Bohle) with { Feld2 = zwei });
                float unten = fuss;
                for (int lage = 0; lage < Lagen.Length && unten < Math.Max(e1, e2) - 0.01f; lage++)
                {
                    float oben = Math.Min(Lagen[lage], Math.Max(e1, e2));
                    var x = (p + lage) % 2 == 0 ? a.Laengs : -a.Laengs;
                    Teile.Add(new(Geruestform.Baum, Geruestart.Pfosten, eins, lage, x, V.UnitY, -V.Cross(V.UnitY, x), a.Punkt(s, o, unten), unten, 0, Math.Min(oben, e1), zwei, Math.Min(oben, e2)));
                    unten = oben;
                }
            }
        }
    }

    // Loch am Ende eines Feldes: Bis hierher (von der anderen Seite) liegen die Bohlen; dort lehnt die Leiter am Querholz.
    private readonly record struct Aufstieg(float Quer, int Richtung);

    private Aufstieg? Leiter(Ansicht a, int feld, int lage, int richtung, float belag, float wand, float ueber)
    {
        var f = Felder[feld];
        float z = Belaghoehe(lage), unten = lage == 0 ? 0 : Belaghoehe(lage - 1), quer = z - Bohle - Querhoehe + 0.05f;
        float anlage = 0.0865f, ende = richtung > 0 ? f.S1 : f.S0;
        // Fuß 20 cm vor dem letzten Pfosten, das Randquerholz so weit davor, wie die Neigung verlangt.
        float q = ende - richtung * (0.20f + anlage + (quer - unten) * Neigung);
        if (MathF.Abs(q - (richtung > 0 ? f.S0 : f.S1)) < 0.30f) return null;
        float Ort(float y) => q + richtung * (anlage + (quer - y) * Neigung);
        // Im kurzen Feld bleiben die Holme niedrig: Gleich daneben beginnt die nächste Leiter. Unter einem Dachüberstand enden die Holme früher; reicht das nicht, wird die Leiter schmaler.
        float breite = 0, mitte = 0, spitze = 0;
        // Unter dem Belag kann etwas vorstehen, das die Pfosten umgehen, zum Beispiel eine Strebe oder ein Beet.
        bool Verbaut(float o)
        {
            for (float y = unten + 0.05f; y < z; y += Raster) if (a.Groesste(Ort(y) - 0.05f, Ort(y) + 0.05f, y, y) > o) return true;
            return false;
        }
        foreach (float b in belag < 0.5f ? new[] { 0.185f } : belag < 0.6f ? new[] { 0.27f } : belag < 0.8f ? new[] { 0.36f, 0.30f } : new[] { 0.42f, 0.36f, 0.30f })
        {
            (breite, mitte, spitze) = (b, f.Aussen - Anschluss - Stange - (belag < 0.5f ? 0.026f : 0.035f) - b / 2, z + (MathF.Abs(q - (richtung > 0 ? f.S0 : f.S1)) < 0.75f ? 0.42f : 0.70f));
            while (spitze > z + ueber && a.Groesste(Math.Min(q, Ort(spitze)) - 0.05f, Math.Max(q, Ort(spitze)) + 0.05f, z, spitze) > mitte - b / 2 - 0.02f) spitze -= Raster;
            if (spitze > z + ueber && Verbaut(mitte - b / 2 - 0.02f)) spitze = z;
            if (spitze > z + ueber) break;
        }
        if (spitze <= z + ueber) return null;
        float ab = z + 0.35f, dicke = 0.85f;
        V unterer = a.Laengs * Ort(unten), oberer = a.Laengs * Ort(spitze);
        foreach (int r in new[] { -1, 1 })
        {
            float o = mitte + r * (breite / 2 - 0.03f), kopf = spitze - (r > 0 ? 0 : 0.05f);
            V fuss = a.Punkt(Ort(unten - (lage == 0 ? 0.04f : -0.008f)), o, unten - (lage == 0 ? 0.04f : -0.008f)), oben = a.Punkt(Ort(kopf), o, kopf), x = V.Normalize(oben - fuss);
            V y = V.Normalize(a.Laengs * richtung - x * V.Dot(a.Laengs * richtung, x));
            Teile.Add(Teil(Geruestform.Stab, Geruestart.Leiter, feld, lage, x, y, V.Cross(x, y), fuss, ab, wand, V.Distance(fuss, oben), dicke, dicke));
            V zu = a.Laengs * richtung;
            Teile.Add(Teil(Geruestform.BundLeiter, Geruestart.Leiter, feld, lage, V.Cross(zu, a.Aussen), zu, a.Aussen, a.Punkt(q, o, quer - 0.005f), ab, wand));
        }
        for (float y = unten + 0.27f; y < spitze - 0.08f; y += 0.27f)
            Teile.Add(Teil(Geruestform.Stab, Geruestart.Leiter, feld, lage, a.Aussen, V.Cross(V.UnitY, a.Aussen), V.UnitY, a.Punkt(Ort(y), mitte - breite / 2 - 0.02f, y), ab, wand, breite + 0.04f, 0.5f, 0.5f));
        return new(q, richtung);
    }

    // Eine Lage eines Feldes: Längsstangen, Querhölzer, Bohlen, Strebe, alle mit ihren Bünden.
    private void Lage(Ansicht a, int feld, int lage, (float Breite, int Bahnen, float Wert) mass, bool erstes, bool letztes, bool strebe, Aufstieg? leiter, float wand)
    {
        var f = Felder[feld];
        float z = Belaghoehe(lage), stange = z - Bohle - Querhoehe - Stange, laenge = f.S1 - f.S0;
        // Stangen stoßen auf den Pfosten stumpf aneinander, unter dem Bund; am freien Ende stehen sie über.
        float Ueber(int r) => a.Groesste(r < 0 ? f.S0 - 0.16f : f.S1 + 0.1f, r < 0 ? f.S0 - 0.1f : f.S1 + 0.16f, stange - 0.08f, stange + 0.08f) > f.Innen + 0.02f ? 0.09f : 0.13f;
        float s0 = f.S0 - (erstes ? Ueber(-1) : 0), s1 = f.S1 + (letztes ? Ueber(1) : 0);
        foreach (bool innen in new[] { true, false })
        {
            V y = innen ? a.Aussen : -a.Aussen, x = V.Cross(y, V.UnitY);
            float o = innen ? f.Innen + Anschluss : f.Aussen - Anschluss, start = V.Dot(x, a.Laengs) > 0 ? s0 : s1;
            Teile.Add(Teil(Geruestform.Laengs, Geruestart.Laengsstange, feld, lage, x, y, V.UnitY, a.Punkt(start, o, stange), stange + 0.12f, 0, s1 - s0));
            // Ein Bund je Pfosten: am gemeinsamen Pfosten gehört er dem linken Feld, dem rechten nur, wo links keines so hoch reicht.
            foreach (float s in erstes ? new[] { f.S0, f.S1 } : new[] { f.S1 })
                Teile.Add(Teil(Geruestform.BundKreuz, Geruestart.Laengsstange, feld, lage, x, y, V.UnitY, a.Punkt(s, innen ? f.Innen : f.Aussen, stange), stange + 0.12f));
        }

        var querhoelzer = new List<float> { f.S0 + 0.13f, f.S1 - 0.13f };
        if (leiter is { } l) { querhoelzer.Add(l.Quer); if (MathF.Abs(l.Quer - (l.Richtung > 0 ? f.S0 : f.S1)) > 1.45f) querhoelzer.Add((l.Quer + (l.Richtung > 0 ? f.S0 : f.S1)) / 2); }
        else if (laenge > 1.5f) querhoelzer.Add((f.S0 + f.S1) / 2);
        querhoelzer.Sort();
        for (int i = 0; i < querhoelzer.Count; i++)
        {
            float s = querhoelzer[i], ab = stange + 0.17f + 0.01f * i;
            V x = (i + feld) % 2 == 0 ? a.Aussen : -a.Aussen;
            Teile.Add(Teil(Geruestform.Quer, Geruestart.Querholz, feld, lage, x, V.Cross(V.UnitY, x), V.UnitY, a.Punkt(s, (i + feld) % 2 == 0 ? f.Innen + 0.04f : f.Aussen - 0.02f, stange + Stange), ab, 0, f.Aussen - f.Innen - 0.06f));
            foreach (bool innen in new[] { true, false })
            {
                V y = innen ? -a.Aussen : a.Aussen;
                Teile.Add(Teil(Geruestform.BundQuer, Geruestart.Querholz, feld, lage, V.Cross(y, V.UnitY), y, V.UnitY, a.Punkt(s, innen ? f.Innen + Anschluss : f.Aussen - Anschluss, stange + Stange), ab));
            }
        }

        float b0 = f.S0 + (erstes ? -0.02f : 0.005f), b1 = f.S1 - (letztes ? -0.02f : 0.005f);
        if (leiter is { } auf) (b0, b1) = auf.Richtung > 0 ? (b0, auf.Quer + 0.03f) : (auf.Quer - 0.03f, b1);
        float bahn = mass.Breite / mass.Bahnen;
        for (int i = 0; i < mass.Bahnen; i++)
        {
            float o = f.Innen + Rand + (i + 0.5f) * bahn;
            bool vor = (i + feld + lage) % 3 != 0;
            // Ungleiche Enden, aber nie kürzer als bis zum letzten Querholz.
            float kurz = 0.007f * ((i * 3 + feld + lage) % 4), e0 = b0 + (erstes ? kurz : 0), e1 = b1 - (letztes ? kurz : 0);
            Teile.Add(Teil(Geruestform.Bohle, Geruestart.Bohle, feld, lage, vor ? a.Laengs : -a.Laengs, V.Cross(V.UnitY, vor ? a.Laengs : -a.Laengs), V.UnitY, a.Punkt(vor ? e0 : e1, o, z - Bohle), z + 0.05f + 0.05f * i, wand, e1 - e0, (bahn - 0.01f) / 0.205f));
        }
        Belaege.Add(new(feld, f.Seite, lage, b0, b1, f.Innen + Rand, f.Aussen - Rand, z));

        float fuss = lage == 0 ? 0.35f : Belaghoehe(lage - 1) + 0.25f, kopf = Math.Min(stange - 0.16f, fuss + laenge * 1.05f);
        if (strebe) Streben(a, feld, lage, f, fuss, kopf, (feld + lage) % 2 == 0);
        // Am freien Ende ohne Leiter hält ein Kopfband die beiden Reihen auseinander.
        foreach (int r in new[] { -1, 1 })
            if ((r < 0 ? erstes : letztes) && leiter?.Richtung != r) Kopfband(a, feld, lage, f, r, stange - 0.16f);
    }

    // Diagonale von Pfosten zu Pfosten: außen vor den Stämmen, am schmalen Stand innen davor (außen wäre sie über der Linie).
    private void Streben(Ansicht a, int feld, int lage, Planfeld f, float fuss, float kopf, bool steigend)
    {
        bool schmal = a.Linie - f.Aussen < 0.15f;
        V nach = schmal ? -a.Aussen : a.Aussen;
        float o = f.Aussen + (schmal ? -1 : 1) * (Pfosten + Stab);
        V p = a.Punkt(steigend ? f.S0 : f.S1, o, fuss), q = a.Punkt(steigend ? f.S1 : f.S0, o, kopf);
        Schraeg(a, feld, lage, p, q, nach, kopf + 0.12f);
    }

    private void Schraeg(Ansicht a, int feld, int lage, V p, V q, V nach, float ab)
    {
        V x = V.Normalize(q - p), start = p - x * 0.09f, y = V.Normalize(nach - x * V.Dot(nach, x));
        Teile.Add(Teil(Geruestform.Stab, Geruestart.Strebe, feld, lage, x, y, V.Cross(x, y), start, ab, 0, V.Distance(p, q) + 0.18f));
        V xl = V.Cross(nach, V.UnitY);
        float s = V.Dot(x, xl) * x.Y > 0 ? 1 : -1; // gespiegelter Bund für die andere Richtung (der Shader kennt Spiegelungen)
        foreach (var e in new[] { p, q })
            Teile.Add(Teil(Geruestform.BundSchraeg, Geruestart.Strebe, feld, lage, xl * s, nach, V.UnitY, e - nach * (Pfosten + Stab), ab));
    }

    // Kurzes Holz unter 45 Grad quer zur Wand, an der freien Seite der beiden Endpfosten.
    private void Kopfband(Ansicht a, int feld, int lage, Planfeld f, int r, float oben)
    {
        float weite = f.Aussen - f.Innen, s = r < 0 ? f.S0 : f.S1, unten = oben - Math.Min(weite * 1.05f, oben - (lage == 0 ? 0.4f : Belaghoehe(lage - 1) + 0.3f));
        float flanke = s + r * (Pfosten + Stab);
        if (a.Groesste(flanke - 0.05f, flanke + 0.05f, unten - 0.1f, oben + 0.1f) > f.Innen - Pfosten - 0.05f) return;
        // Die Stämme sind längs der Reihe gekrümmt; erst der ausgewachsene Stamm liegt überall an.
        V p = a.Punkt(s + r * (Flanke(a, s, f.Aussen, unten, r) + Stab), f.Aussen, unten), q = a.Punkt(s + r * (Flanke(a, s, f.Innen, oben, r) + Stab), f.Innen, oben);
        Schraeg(a, feld, lage, p, q, a.Laengs * r, Lagen[lage]);
    }

    // So weit steht der Stamm an dieser Höhe längs der Reihe vor (nach r = 1 oder −1), aus dem Umriss der Vorlage „baum“.
    private float Flanke(Ansicht a, float s, float o, float y, int r)
    {
        var ort = a.Punkt(s, o, 0);
        foreach (var t in Teile)
        {
            float oben = Math.Max(t.Oben, t.Oben2);
            if (t.Art != Geruestart.Pfosten || y < t.Ab || y > oben || V.DistanceSquared(t.Ort with { Y = 0 }, ort) > 1e-6f) continue;
            float h = (y - t.Ab) / (oben - t.Ab), richtung = V.Dot(t.X, a.Laengs) * r;
            for (int i = 1; i < Stamm.Length; i++)
            {
                if (h > Stamm[i].Hoehe) continue;
                var (h0, m0, r0) = Stamm[i - 1];
                var (h1, m1, r1) = Stamm[i];
                float u = (h - h0) / (h1 - h0);
                return richtung * (m0 + (m1 - m0) * u) + (r0 + (r1 - r0) * u) * (richtung > 0 ? 1 : 1.03f);
            }
        }
        return Pfosten;
    }

    // Ringe der Vorlage „baum“: Höhe, Versatz der Mitte, Halbmesser.
    private static readonly (float Hoehe, float Mitte, float Halb)[] Stamm = { (0, 0, 0.062f), (0.31f, 0.010f, 0.057f), (0.68f, -0.008f, 0.054f), (1, 0.002f, 0.049f) };

    private void Rueckbinden(Ansicht a, int feld, int lage, float s, float wand)
    {
        var f = Felder[feld];
        float z = Belaghoehe(lage), stange = z - Bohle - Querhoehe - Stange, y = stange - Stange - Stab, mauer = z + 0.05f, ende = f.Aussen - 0.005f;
        V hoch = -V.UnitY; // liegt von unten an den Stangen an
        Teile.Add(Teil(Geruestform.Stab, Geruestart.Rueckbindung, feld, lage, a.Aussen, hoch, V.Cross(a.Aussen, hoch), a.Punkt(s, wand, y), stange + 0.18f, mauer, ende - wand));
        foreach (float o in new[] { f.Innen + Anschluss, f.Aussen - Anschluss })
            Teile.Add(Teil(Geruestform.BundLeiter, Geruestart.Rueckbindung, feld, lage, V.Cross(hoch, a.Laengs), hoch, a.Laengs, a.Punkt(s, o, stange), stange + 0.18f, mauer));
        Teile.Add(Teil(Geruestform.Wandhalt, Geruestart.Rueckbindung, feld, lage, V.Cross(a.Aussen, V.UnitY), a.Aussen, V.UnitY, a.Punkt(s, wand + 0.024f, y), stange + 0.18f, mauer));
    }

    // Eine Seite in Stücken von rund einem halben Meter: Traegt sagt, wie hoch dort Gerüst steht (0: keines). Für die Schwaden vor dem Gerüst (BauHuelle).
    public GeruestFeld[] Zellen(int seite, float lang)
    {
        var zellen = new GeruestFeld[Math.Max(4, (int)MathF.Round(lang * 2))];
        foreach (var f in Felder)
            for (int i = 0; f.Seite == seite && i < zellen.Length; i++)
                if (lang * ((i + 0.5f) / zellen.Length - 0.5f) is var s && s > f.S0 && s < f.S1) zellen[i] = new(Lagen[f.Hoch], Lagen[f.Hoch], Lagen[f.Hoch], f.Versatz);
        return zellen;
    }

    // ── Bauzustand ──

    // Wie hoch das Gerüst in einem Feld gewachsen ist (0: nichts) und wie hoch das Haus steht.
    public float Feldhoehe(int feld, float hoehe) => BauGeruest.FeldHoehe(Lagen, hoehe, Felder[feld].Versatz);

    // 0: nicht zu sehen. Ein Pfostenstück: seine sichtbare Länge in Metern, alles andere steht ganz (1). hoehe: BauHoehe.GeruestHoehe über Lagen, schnitt: so hoch steht das Haus.
    public float Laenge(in Geruestteil t, float hoehe, float schnitt)
    {
        if (hoehe <= 0) return 0;
        float eins = Feldhoehe(t.Feld, hoehe), zwei = t.Feld2 < 0 ? 0 : Feldhoehe(t.Feld2, hoehe);
        if (t.Art == Geruestart.Schwelle) return Math.Max(eins, zwei) >= t.Ab ? 1 : 0;
        if (t.Art != Geruestart.Pfosten) return eins >= t.Ab - 0.001f && schnitt >= t.Wand + (t.Wand > 0 ? 0.35f * Felder[t.Feld].Versatz : 0) - 0.001f ? 1 : 0;
        float oben = Math.Max(Math.Min(eins, t.Oben), Math.Min(zwei, t.Oben2));
        if (oben < 0.25f || oben <= t.Ab + 0.01f) return 0;
        return oben - t.Ab;
    }
}
