using V = System.Numerics.Vector3;

namespace Reichsgilde;

internal enum Stellenart { Material, Wand, Bohle, Dach }

// Eine feste Stelle, an der gearbeitet wird (Raum der Baustelle, Ursprung in der Mitte des Gerüsts).
// Seite: 0 vorn (+Z), 1 rechts, 2 hinten, 3 links wie beim Gerüst, 4 innen. Laengs und Aussen: waagrechte Richtungen am Werkstück entlang und davon weg.
// Ab und Bis: Schnitthöhen, zwischen denen dort gearbeitet werden kann. Die Stellen wandern nie mit dem Bau.
// Von und Ende: So weit reicht das Haus dort längs der Seite; weiter zieht auch der Staub nicht.
internal readonly record struct Arbeitsstelle(Stellenart Art, int Seite, V Ort, V Laengs, V Aussen, float Ab, float Bis, float Von = -1000, float Ende = 1000)
{
    public bool Offen(float schnitt) => schnitt >= Ab && schnitt < Bis;
}

// S2-16: Alle Arbeitsstellen einer Baustelle, einmal beim Aufstellen aus Modell und Gerüst gelesen. Reine Funktionen ohne Szene.
internal static class BauStellen
{
    public static readonly V[] Nach = { new(0, 0, 1), new(1, 0, 0), new(0, 0, -1), new(-1, 0, 0) };
    // Oberkante der Bohlen als Anteil einer Gerüstlage und ihre Mitte vor der Gerüstlinie nach innen; nur noch für die Stellen am Neubau. Die Beläge beim Umbau kommen aus dem BauGeruestPlan.
    public const float Bohlenhoehe = 1.8135f / 2.329f, Bohlenmitte = 0.26f;
    private const float Reichweite = 2.2f; // so weit reicht ein Maurer von der Bohle nach oben und zur Wand

    // seiten: Gerüstfelder je Seite (BauGeruest.Seite). neubau: Ein Umbau hat Stellen auf den Belägen des Gerüsts, und wo keines steht, an der Hauswand.
    public static Arbeitsstelle[] Lesen(IReadOnlyList<BauRohbau.Dreieck> dreiecke, BauStaub.Hoehenfeld feld, float breite, float tiefe, float hoehe,
        float[] lagen, GeruestFeld[][] seiten, IReadOnlyList<BauRohbau.Holz> bauholz, bool neubau, IReadOnlyList<Belag>? belaege = null)
    {
        var liste = new List<Arbeitsstelle>();
        if (!neubau) return Umbau(feld, breite, tiefe, hoehe, lagen, seiten, belaege ?? Array.Empty<Belag>());
        // Mitte eines Gerüstfelds auf der Gerüstlinie.
        V Feldmitte(int seite, int f)
        {
            float lang = seite % 2 == 0 ? breite : tiefe, tief = seite % 2 == 0 ? tiefe : breite;
            return Nach[seite] * (tief / 2) + Laengs(seite) * ((-3 + 2 * f) * lang / 8);
        }

        // Bohlen: nur in Feldern, in denen die ganze Lage steht.
        for (int seite = 0; seite < 4; seite++)
            for (int f = 0; f < 4; f++)
                for (int stock = 0; stock < lagen.Length; stock++)
                {
                    if (lagen[stock] > seiten[seite][f].Traegt + 0.001f) continue;
                    var ort = Feldmitte(seite, f) - Nach[seite] * Bohlenmitte + V.UnitY * Bohle(lagen, stock);
                    liste.Add(new(Stellenart.Bohle, seite, ort, Laengs(seite), Nach[seite],
                        BauHoehe.LageFertig(stock, hoehe, lagen), float.PositiveInfinity));
                }

        // Wände: an acht Stellen je Seite alle 40 cm Höhe die Außenwand dahinter, wenn sie vom Boden, innen vom Geschoss darunter oder
        // außen von einer stehenden Bohle aus erreichbar ist. Dazu der Platz am Fuß der Wand (Mörtel, Steine), solange gebaut wird.
        for (int seite = 0; seite < 4; seite++)
            for (int k = 0; k < 8; k++)
            {
                bool laengsX = seite % 2 == 1; // die Gerade steht senkrecht auf der Seite
                int f = k / 2;
                var linie = Nach[seite] * ((seite % 2 == 0 ? tiefe : breite) / 2) + Laengs(seite) * ((-3.5f + k) * (seite % 2 == 0 ? breite : tiefe) / 8);
                float quer = laengsX ? linie.Z : linie.X, richtung = laengsX ? Nach[seite].X : Nach[seite].Z, rand = laengsX ? breite / 2 : tiefe / 2;
                var nah = dreiecke.Where(d =>
                {
                    float a = laengsX ? d.A.Z : d.A.X, b = laengsX ? d.B.Z : d.B.X, c = laengsX ? d.C.Z : d.C.X;
                    return Math.Min(a, Math.Min(b, c)) <= quer && Math.Max(a, Math.Max(b, c)) >= quer;
                }).ToList();
                bool fuss = false;
                for (float y = 0.7f; y < hoehe - 0.4f; y += 0.4f)
                {
                    float beste = float.NaN;
                    foreach (float s in BauRohbau.Wandstellen(nah, laengsX, quer, y, true))
                    {
                        // Die äußerste Wand, hinter der das Haus steht (nicht Zaun oder Schuppen).
                        float dahinter = s - richtung * 0.4f;
                        if ((laengsX ? feld.Mittel(dahinter, quer, 0.3f) : feld.Mittel(quer, dahinter, 0.3f)) < lagen[0] + 0.2f) continue;
                        if (float.IsNaN(beste) || s * richtung > beste * richtung) beste = s;
                    }
                    if (float.IsNaN(beste)) continue;
                    var ort = laengsX ? new V(beste, y, quer) : new V(quer, y, beste);
                    if (!fuss && y < 1.6f) liste.Add(new(Stellenart.Material, seite, new V(ort.X, 0.3f, ort.Z) + Nach[seite] * 0.6f, Laengs(seite), Nach[seite], 0, float.PositiveInfinity));
                    fuss = true;
                    bool erreichbar = y <= Reichweite || lagen[..^1].Any(l => y - l is > 0.1f and < Reichweite);
                    if (rand - beste * richtung < Reichweite)
                        for (int stock = 0; stock < lagen.Length; stock++)
                            erreichbar |= lagen[stock] <= seiten[seite][f].Traegt + 0.001f && y - Bohle(lagen, stock) is > 0.1f and < Reichweite
                                && BauHoehe.LageFertig(stock, hoehe, lagen) < y + 0.95f;
                    if (erreichbar) liste.Add(new(Stellenart.Wand, seite, ort, Laengs(seite), Nach[seite], y + 0.15f, y + 0.95f));
                }
            }

        // Turm über dem letzten Geschoss: Dort steht der Maurer innen auf dem Balkenkreuz, im Helm der Zimmermann im Gebälk.
        var balken = BauRohbau.Balken(dreiecke, feld, breite, tiefe, hoehe, lagen);
        float oberster = balken.Select(h => h.Mitte.Y).DefaultIfEmpty(0).Max();
        foreach (var h in balken)
        {
            if (h.Mitte.Y < (lagen.Length > 1 ? lagen[^2] : lagen[0]) + 1) continue;
            bool laengsX = h.Mass.X > h.Mass.Z;
            float quer = laengsX ? h.Mitte.Z : h.Mitte.X, ende = (laengsX ? h.Mass.X : h.Mass.Z) / 2, mitte = laengsX ? h.Mitte.X : h.Mitte.Z;
            for (float y = h.Mitte.Y + 0.5f; y < (h.Mitte.Y > oberster - 0.5f ? hoehe - 1 : h.Mitte.Y + 2.9f); y += 0.6f)
            {
                bool helm = y >= h.Mitte.Y + Reichweite;
                foreach (int richtung in new[] { 1, -1 })
                foreach (float neben in new[] { 0, 0.65f * ende, -0.65f * ende })
                {
                    // Außenseite von Turmwand oder Helm, vor einer Öffnung daneben.
                    var wand = BauRohbau.Wandstellen(dreiecke, laengsX, quer + neben, y, !helm);
                    var aussen = wand.Where(w => (w - mitte) * richtung > 0.1f && (w - mitte) * richtung < ende + 1.2f).ToList();
                    if (aussen.Count == 0) continue;
                    float s = richtung > 0 ? aussen.Max() : aussen.Min();
                    int seite = laengsX ? (richtung > 0 ? 1 : 3) : richtung > 0 ? 0 : 2;
                    liste.Add(new(helm ? Stellenart.Dach : Stellenart.Wand, seite, laengsX ? new(s, y, quer + neben) : new(quer + neben, y, s), Laengs(seite), Nach[seite], Math.Max(y + 0.15f, h.Ab), y + (helm ? 1.5f : 0.95f)));
                    break;
                }
            }
        }

        // Gedecktes Dach: ebene Stellen von mindestens 0,9 × 0,9 m mit 11 bis 76° Neigung (auch ein Turmhelm), 20 cm unter dem Schnitt.
        for (float x = -breite / 2 + 1; x <= breite / 2 - 1; x++)
            for (float z = -tiefe / 2 + 1; z <= tiefe / 2 - 1; z++)
            {
                if (feld.Tiefste(x, z, 0.5f) < lagen[0]) continue;
                float mitte = Oben(dreiecke, x, z), rechts = Oben(dreiecke, x + 0.45f, z), links = Oben(dreiecke, x - 0.45f, z),
                    vorn = Oben(dreiecke, x, z + 0.45f), hinten = Oben(dreiecke, x, z - 0.45f);
                if (Math.Abs(rechts + links - 2 * mitte) > 0.15f || Math.Abs(vorn + hinten - 2 * mitte) > 0.15f) continue;
                var gefaelle = new V((links - rechts) / 0.9f, 0, (hinten - vorn) / 0.9f); // zeigt bergab
                float neigung = gefaelle.Length();
                if (neigung is < 0.2f or > 4) continue;
                var ab = gefaelle / neigung;
                int seite = MathF.Abs(ab.Z) >= MathF.Abs(ab.X) ? (ab.Z > 0 ? 0 : 2) : ab.X > 0 ? 1 : 3;
                liste.Add(new(Stellenart.Dach, seite, new(x, mitte, z), new(ab.Z, 0, -ab.X), ab, mitte + 0.2f + 0.45f * neigung, mitte + 2.4f));
            }

        // Bauholz im Inneren, solange der Bau darüber offen ist.
        foreach (var h in bauholz)
            if (h.Mass.X > 1.3f && h.Mitte.Y > 0.4f && !liste.Any(s => s.Art == Stellenart.Material && s.Seite == 4 && V.Distance(s.Ort, h.Mitte) < 1))
                liste.Add(new(Stellenart.Material, 4, h.Mitte + V.UnitY * h.Mass.Y / 2, V.UnitX, V.UnitZ, 0, lagen[0] + 0.5f));
        return liste.ToArray();
    }

    // Beim Umbau staubt es zwischen Wand und Gerüst, nicht davor auf der Straße.
    private static Arbeitsstelle[] Umbau(BauStaub.Hoehenfeld feld, float breite, float tiefe, float hoehe, float[] lagen, GeruestFeld[][] seiten, IReadOnlyList<Belag> belaege)
    {
        var liste = new List<Arbeitsstelle>();
        void Dazu(int seite, float s, float aussen, float y, float von, float ende) => liste.Add(new(Stellenart.Bohle, seite,
            Nach[seite] * aussen + Laengs(seite) * s + V.UnitY * y, Laengs(seite), Nach[seite], 0, float.PositiveInfinity, von, ende));
        foreach (var b in belaege)
        {
            float mitte = (b.S0 + b.S1) / 2, weg = Math.Min((b.S1 - b.S0) / 2 - 0.2f, 0.75f);
            foreach (float s in new[] { mitte - weg, mitte + weg })
            {
                var (d, von, ende) = BauHuelle.Hauswand(feld, b.Seite, breite, tiefe, hoehe, s, b.Oben);
                if (float.IsPositiveInfinity(d)) (von, ende) = (b.S0, b.S1);
                Dazu(b.Seite, s, (b.Innen + b.Aussen) / 2 - 0.15f, b.Oben, Math.Min(von, b.S0), Math.Max(ende, b.S1));
            }
        }
        for (int seite = 0; seite < 4; seite++)
            for (int f = 0; f < 4; f++)
                for (int stock = 0; stock < lagen.Length; stock++)
                {
                    float lang = seite % 2 == 0 ? breite : tiefe, linie = (seite % 2 == 0 ? tiefe : breite) / 2, s = (-3 + 2 * f) * lang / 8, y = Bohle(lagen, stock);
                    if (lagen[stock] > seiten[seite][f].Ende + 0.001f || belaege.Any(b => b.Seite == seite && b.S1 > s - lang / 8 && b.S0 < s + lang / 8)) continue;
                    var (d, von, ende) = BauHuelle.Hauswand(feld, seite, breite, tiefe, hoehe, s, y);
                    if (!float.IsPositiveInfinity(d)) Dazu(seite, s, linie - Math.Max(d - 0.25f, BauHuelle.Frei + 0.8f * BauHuelle.Flach), y, von, ende);
                }
        return liste.ToArray();
    }

    private static V Laengs(int seite) => V.Cross(V.UnitY, Nach[seite]);

    private static float Bohle(float[] lagen, int stock)
    {
        float unten = stock == 0 ? 0 : lagen[stock - 1];
        return unten + (lagen[stock] - unten) * Bohlenhoehe;
    }

    // Höchste Fläche senkrecht über einer Stelle; 0: nichts.
    private static float Oben(IReadOnlyList<BauRohbau.Dreieck> dreiecke, float x, float z)
    {
        float oben = 0;
        foreach (var (a, b, c) in dreiecke)
        {
            float nenner = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
            if (MathF.Abs(nenner) < 1e-7f) continue;
            float u = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / nenner, v = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / nenner;
            if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
            oben = Math.Max(oben, u * a.Y + v * b.Y + (1 - u - v) * c.Y);
        }
        return oben;
    }
}
