using V = System.Numerics.Vector3;

namespace Reichsgilde;

// Reine Darstellung (S2-20): leicht durchsichtige Staubhülle, die dem Haus folgt: Grundriss und Bauhöhe, nicht dem Grundstück.
// Vor den Wänden stehen flache Wolken, im offenen Rohbau und über dem Dach runde. Alle enden vor der Gerüstlinie, das Gerüst steht außen
// davor. Nur ein paar Schwaden ziehen an wechselnden Stellen darüber, höchstens einen halben Meter weiter als das Gerüst.
// Eine Quelle erwacht, sobald der Bau ihre Höhe erreicht. Wandernde Lichtungen geben den Rohbau an wechselnden Stellen deutlicher frei.
// Zufall nur aus dem Schlüssel der Baustelle; der Kern wird nicht gelesen.
internal static class BauHuelle
{
    // Bis: Schnitthöhe, ab der höhere Quellen die Stelle übernehmen (nur im Inneren). Haus: Höhe des Hauses an dieser Stelle.
    // Aussen: Richtung von der Wand weg; im Inneren null. Von und Ende: So weit reicht das Haus hier, vor einer Wand längs der Seite (in X),
    // im Inneren in X und Z. Dort endet auch der Staub, damit kein Hof und kein Garten darunter verschwindet.
    public readonly record struct Quelle(V Ort, V Aussen, float Radius, float Dauer, float Bis, float Haus, bool Unten, V Von, V Ende);

    // So deckend wird eine einzelne Wolke in der Mitte höchstens (mal 0,8 bis 1,2 je Wolke; Schwaden 1,7- bis 2,3-fach).
    public const float Deckkraft = 0.32f;

    // Wolken je Quelle, um ein Drittel der Lebenszeit versetzt.
    public const int Glieder = 3;

    // Unter Hoch weniger, dafür größere Wolken in größerem Abstand.
    public static float Groesse(int stufe) => stufe switch { <= 0 => 1.35f, 1 => 1.18f, _ => 1f };

    private struct Wuerfel(uint saat)
    {
        private uint _w = saat;
        public float Wurf()
        {
            _w = unchecked(_w * 1664525u + 1013904223u);
            return (BauStaub.Mischen(_w) >> 8) / 16777216f;
        }
        public float Beidseitig() => Wurf() * 2 - 1;
    }

    private static float Weich(float von, float bis, float x)
    {
        float t = Math.Clamp((x - von) / (bis - von), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // So weit vor der Gerüstlinie (nach innen) endet der Staub: Pfosten und Außenkante der Bohlen bleiben frei.
    public const float Frei = 0.30f;
    // Weiter als so viel ragt auch eine Schwade nicht über das Gerüst.
    public const float Ueberstand = 0.5f;
    // Stärke der flachen Wolken vor der Wand, halb.
    internal const float Flach = 0.55f;

    // Niedrigeres ist Hofmauer, Zaun oder Beet, kein Haus.
    private static float Hausgrenze(float hoehe) => Math.Min(1.9f, 0.5f * hoehe);

    // Von start aus in beide Richtungen, solange dort noch Haus ist.
    private static (float Von, float Ende) Spanne(Func<float, bool> haus, float start, float grenze)
    {
        float von = start, ende = start;
        while (von > -grenze && haus(von - 0.25f)) von -= 0.25f;
        while (ende < grenze && haus(ende + 0.25f)) ende += 0.25f;
        return (Math.Max(von, -grenze), Math.Min(ende, grenze));
    }

    // Abstand der Wand von der Gerüstlinie in dieser Höhe; unendlich, wo dahinter nichts steht (Hof, einspringende Ecke).
    private static float Wand(BauStaub.Hoehenfeld feld, V aussen, V laengs, float tief, float s, float y, float niedrig)
    {
        for (float d = 0.25f; d < tief; d += 0.5f)
        {
            var o = aussen * (tief - d) + laengs * s;
            if (feld.Spitze(o.X, o.Z, 0.01f).Hoehe >= Math.Max(y - 0.6f, niedrig)) return Math.Max(d - 0.25f, Frei);
        }
        return float.PositiveInfinity;
    }

    public static Quelle[] Quellen(BauStaub.Hoehenfeld feld, float breite, float tiefe, float hoehe, int stufe, uint schluessel)
    {
        float g = Groesse(stufe), hoch = 1.8f * MathF.Sqrt(g);
        var w = new Wuerfel(BauStaub.Mischen(schluessel + 19u));
        var liste = new List<Quelle>();
        float niedrig = Hausgrenze(hoehe);
        // Vor den Wänden: je Seite Reihen alle hoch Meter, versetzt und unregelmäßig, bis zur Traufe bzw. zum Giebel.
        for (int seite = 0; seite < 4; seite++)
        {
            V aussen = BauStellen.Nach[seite], laengs = new(aussen.Z, 0, -aussen.X);
            float lang = seite % 2 == 0 ? breite : tiefe, tief = (seite % 2 == 0 ? tiefe : breite) / 2;
            int n = Math.Max(2, (int)MathF.Round(lang / (1.9f * g)));
            for (int lage = 0; lage == 0 || lage * hoch < hoehe; lage++)
                for (int i = 0; i < n; i++)
                {
                    float r = (1.55f + 0.75f * w.Wurf()) * g, s = lang * ((i + 0.5f + (lage & 1) * 0.4f + 0.35f * w.Beidseitig()) / n - 0.5f);
                    float y = lage == 0 ? 0.35f + 0.6f * w.Wurf() : lage * hoch + w.Beidseitig() * 0.6f, dauer = (lage == 0 ? 13 : 10) + 9 * w.Wurf();
                    // Seitlich bleibt der sichtbare Teil der Wolke an der Hausecke.
                    float platz = Math.Max(0, lang / 2 - Frei - 0.6f * r);
                    s = Math.Clamp(s, -platz, platz);
                    float d = Wand(feld, aussen, laengs, tief, s, y, niedrig);
                    if (float.IsPositiveInfinity(d)) continue;
                    var (von, ende) = Spanne(q => Math.Abs(q) < lang / 2 && Wand(feld, aussen, laengs, tief, q, y, niedrig) < d + 1.2f, s, lang / 2);
                    var ort = aussen * (tief - d - Flach) + laengs * s;
                    liste.Add(new(ort with { Y = y }, aussen, r, dauer, float.PositiveInfinity, Oertlich(feld, ort.X, ort.Z), lage == 0, new(von, 0, 0), new(ende, 0, 0)));
                }
        }
        // Inneres: je Feld eine Säule von Nestern bis zur Dachfläche; das Nest am Schnitt löst das darunter ab.
        int nx = Math.Max(1, (int)MathF.Round(breite / (2.5f * g))), nz = Math.Max(1, (int)MathF.Round(tiefe / (2.5f * g)));
        float zx = breite / nx, zz = tiefe / nz;
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                float mx = -breite / 2 + zx * (i + 0.5f), mz = -tiefe / 2 + zz * (k + 0.5f), oben = Math.Max((feld.Mittel(mx, mz, Math.Max(zx, zz) * 0.3f) + feld.Spitze(mx, mz, 0.9f).Hoehe) / 2, 0.45f);
                bool Haus(float x, float z) => feld.Spitze(x, z, 0.3f).Hoehe >= niedrig;
                if (!Haus(mx, mz)) continue;
                var (x0, x1) = Spanne(x => Haus(x, mz), mx, breite / 2 - Frei);
                var (z0, z1) = Spanne(z => Haus(mx, z), mz, tiefe / 2 - Frei);
                V von = new(x0, 0, z0), ende = new(x1, 0, z1);
                int stufen = Math.Max(1, (int)MathF.Ceiling((oben - 0.6f) / hoch) + 1);
                float haus = Oertlich(feld, mx, mz);
                for (int s = 0; s < stufen; s++)
                {
                    bool letzte = s == stufen - 1;
                    float y = letzte ? oben + 0.5f : Math.Min(0.6f + s * hoch + w.Beidseitig() * 0.4f, oben);
                    liste.Add(new(new V(mx + w.Beidseitig() * zx * 0.3f, y, mz + w.Beidseitig() * zz * 0.3f), V.Zero, (2.2f + 0.9f * w.Wurf()) * g, 11 + 8 * w.Wurf(),
                        letzte ? float.PositiveInfinity : y + hoch + 1.4f, haus, y < 1.1f, von, ende));
                }
                // Schmale Spitzen (Schornstein, Turmhelm) über der mittleren Höhe des Feldes.
                var spitze = feld.Spitze(mx, mz, Math.Max(zx, zz) * 0.5f);
                for (float y = oben + 1.6f; y < spitze.Hoehe + 0.5f && feld.Spitze(spitze.X, spitze.Z, 1.6f).Hoehe <= spitze.Hoehe; y += 1.5f * g)
                    liste.Add(new(new V(spitze.X, y, spitze.Z), V.Zero, (1.6f + 0.6f * w.Wurf()) * g, 10 + 6 * w.Wurf(), float.PositiveInfinity, haus, false, von, ende));
            }
        return liste.ToArray();
    }

    // Stärke beim aktuellen Schnitt. Die Oberkante schwankt langsam, damit sie keine gerade Linie bildet.
    public static float Staerke(in Quelle q, float schnitt, double sekunden)
    {
        float oben = schnitt + 0.7f * MathF.Sin((float)(sekunden * 0.23 % Math.Tau) + q.Ort.X * 0.9f + q.Ort.Z * 0.7f);
        float an = q.Unten ? 1 : Weich(q.Ort.Y - 2.0f, q.Ort.Y - 0.7f, oben);
        return float.IsPositiveInfinity(q.Bis) ? an : an * (1 - Weich(q.Bis, q.Bis + 1, schnitt));
    }

    // Wandernde Lichtungen: 1 dicht, sonst bis auf ein gutes Drittel dünner.
    public static float Lichtung(V ort, double sekunden, uint schluessel)
    {
        float p = (schluessel >> 8) / 16777216f * MathF.Tau, a = (float)(sekunden * 0.11 % Math.Tau), b = (float)(sekunden * 0.08 % Math.Tau), c = (float)(sekunden * 0.17 % Math.Tau);
        float n = MathF.Sin(ort.X * 0.62f + a + p) * MathF.Sin(ort.Z * 0.55f - b + 2.3f * p) + 0.6f * MathF.Sin(ort.Y * 0.7f + (ort.X - ort.Z) * 0.35f + c + 4.1f * p);
        return 0.35f + 0.65f * Weich(-1.0f, 0.3f, n);
    }

    public static float Oertlich(BauStaub.Hoehenfeld feld, float x, float z) => feld.Spitze(x, z, 2.8f).Hoehe;

    // Am fertigen Dach (86 bis 90 %) verfliegt der Staub von oben nach unten und gibt Haus und Gerüst frei. Unter 60 % der Bauhöhe sinkt
    // die Grenze überall gleich, darüber beginnt sie an jeder Stelle über dem Haus: Dach, Schornstein und Turm werden zugleich frei.
    public static float Verfliegen(float y, float anteil, float oertlich, float hoehe)
    {
        if (anteil <= BauHoehe.DachFertig) return 1;
        float t = Math.Clamp((anteil - BauHoehe.DachFertig) / 0.04f, 0, 1), gemeinsam = 0.6f * hoehe, ueber = hoehe - (hoehe + 3f) * t - gemeinsam;
        if (ueber > 0) ueber *= Math.Clamp((oertlich - gemeinsam) / (hoehe - gemeinsam), 0, 1);
        float grenze = gemeinsam + ueber + 1.5f;
        return (1 - Weich(grenze - 1, grenze + 1.5f, y)) * (1 - Weich(0.89f, 0.90f, anteil));
    }

    // Alle sichtbaren Wolken zu dieser Zeit.
    // breite und tiefe: Umriss des Gerüsts. seiten: Stücke gleicher Länge je Seite mit der Höhe des Gerüsts dort (BauGeruestPlan.Zellen).
    public static void Lebende(List<Staubwolken.Wolke> liste, Quelle[] quellen, GeruestFeld[][] seiten, uint schluessel, float schnitt, float anteil, float breite, float tiefe, float hoehe,
        double sekunden)
    {
        liste.Clear();
        for (int i = 0; i < quellen.Length; i++)
        {
            ref readonly var q = ref quellen[i];
            float wach = Staerke(q, schnitt, sekunden) * Verfliegen(q.Ort.Y, anteil, q.Haus, hoehe);
            if (wach < 0.02f) continue;
            uint fest = BauStaub.Mischen(unchecked(schluessel + (uint)i * 2246822519u));
            for (int glied = 0; glied < Glieder; glied++)
            {
                double zeit = sekunden / q.Dauer + (fest >> 8) / 16777216.0 + (double)glied / Glieder;
                long runde = (long)Math.Floor(zeit);
                float t = (float)(zeit - runde);
                var w = new Wuerfel(BauStaub.Mischen(unchecked(fest + (uint)runde * 3266489917u + (uint)glied * 668265263u)));
                float weg = 1 - (1 - t) * (1 - t), radius = q.Radius * (0.75f + 0.5f * w.Wurf()) * (0.82f + 0.28f * t), form = w.Wurf(), drehung = 0;
                var ort = q.Ort + V.UnitY * (0.5f * w.Beidseitig() + 0.6f * w.Wurf() * weg);
                V mass;
                if (q.Aussen == V.Zero)
                {
                    // Rund, aber nie über das Haus hinaus: Am Rand werden die Wolken schmaler.
                    ort += new V(0.7f * w.Beidseitig(), 0, 0.7f * w.Beidseitig());
                    ort = new(Innen(ort.X, q.Von.X, q.Ende.X), ort.Y, Innen(ort.Z, q.Von.Z, q.Ende.Z));
                    mass = new(Math.Min(1.12f * radius, Math.Max(Math.Min(ort.X - q.Von.X, q.Ende.X - ort.X), 0.7f)), (0.62f + 0.22f * form) * radius,
                        Math.Min(1.0f * radius, Math.Max(Math.Min(ort.Z - q.Von.Z, q.Ende.Z - ort.Z), 0.7f)));
                }
                else
                {
                    var laengs = new V(q.Aussen.Z, 0, -q.Aussen.X);
                    // Flach vor der Wand, meist hinter den Bohlen, jede vierte ragt durch das Gerüst.
                    ort += laengs * (0.5f * w.Beidseitig()) + q.Aussen * (w.Wurf() < 0.25f ? 0.6f : -0.3f * w.Wurf());
                    mass = new((0.95f + 0.25f * form) * radius, (0.70f + 0.25f * form) * radius, Flach);
                    ort += laengs * AnEcke(V.Dot(ort, laengs), mass.X, q.Von.X, q.Ende.X);
                    drehung = MathF.Atan2(q.Aussen.X, q.Aussen.Z);
                }
                // Nach oben endet die Wolke bald über der Bauhöhe, an jeder Stelle etwas anders.
                mass.Y = Math.Min(mass.Y, Math.Max(schnitt + 1.4f + 0.9f * form - ort.Y, 0.8f));
                float deckung = Weich(0, 0.25f, t) * (1 - Weich(0.5f, 1, t)) * wach * Lichtung(ort, sekunden, schluessel);
                float spitze = Deckkraft * (0.8f + 0.4f * w.Wurf()), hell = 0.13f * w.Beidseitig() - (q.Unten ? 0.05f : 0);
                if (deckung * spitze < 0.004f) continue;
                liste.Add(new(ort, mass, drehung, new(t, 0, 0, 0, radius, deckung, spitze, hell, form)));
            }
        }
        Schwaden(liste, seiten, schluessel, schnitt, anteil, breite, tiefe, hoehe, sekunden);
    }

    // Mittelpunkt einer Wolke mindestens 0,5 m im Haus, an einem schmalen Flügel in dessen Mitte.
    private static float Innen(float x, float von, float ende) => ende - von < 1 ? (von + ende) / 2 : Math.Clamp(x, von + 0.5f, ende - 0.5f);

    // Verschiebung längs der Seite, damit der sichtbare Teil einer Wolke (rund acht Zehntel) höchstens 0,3 m über die Hausecke ragt.
    internal static float AnEcke(float s, float halb, float von, float ende)
    {
        float mitte = (von + ende) / 2, platz = Math.Max(0, (ende - von) / 2 + 0.3f - 0.8f * halb);
        return Math.Clamp(s, mitte - platz, mitte + platz) - s;
    }

    // Halbe Breite einer Wolke, deren sichtbarer Teil zwischen von und ende passt (auf jeder Seite 0,3 m mehr).
    internal static float Schmal(float halb, float von, float ende) => Math.Min(halb, ((ende - von) / 2 + 0.3f) / 0.8f);

    // Wand hinter einer Stelle der Seite: Abstand von der Gerüstlinie und die Strecke, auf der dort das Haus steht. Unendlich: nichts dahinter.
    internal static (float Abstand, float Von, float Ende) Hauswand(BauStaub.Hoehenfeld feld, int seite, float breite, float tiefe, float hoehe, float s, float y)
    {
        V aussen = BauStellen.Nach[seite], laengs = new(aussen.Z, 0, -aussen.X);
        float lang = seite % 2 == 0 ? breite : tiefe, tief = (seite % 2 == 0 ? tiefe : breite) / 2, niedrig = Hausgrenze(hoehe), d = Wand(feld, aussen, laengs, tief, s, y, niedrig);
        if (float.IsPositiveInfinity(d)) return (d, 0, 0);
        var (von, ende) = Spanne(q => Math.Abs(q) < lang / 2 && Wand(feld, aussen, laengs, tief, q, y, niedrig) < d + 1.2f, s, lang / 2);
        return (d, von, ende);
    }

    // Einzelne Schwaden, die vor dem Gerüst entlangziehen: je 3 m Umfang ein Platz, jeder ein Drittel der Zeit leer und danach an anderer Stelle.
    public static int Schwadenplaetze(float breite, float tiefe) => Math.Clamp((int)MathF.Round(2 * (breite + tiefe) / 3), 6, 24);

    private static void Schwaden(List<Staubwolken.Wolke> liste, GeruestFeld[][] seiten, uint schluessel, float schnitt, float anteil, float breite, float tiefe, float hoehe, double sekunden)
    {
        int n = Schwadenplaetze(breite, tiefe);
        float gross = Math.Clamp(MathF.Sqrt((breite + tiefe) / 15), 1, 1.5f); // am großen Bau größere Schwaden
        for (int i = 0; i < n; i++)
        {
            uint fest = BauStaub.Mischen(unchecked(schluessel + 71u + (uint)i * 2246822519u));
            double zeit = sekunden / 15 + (fest >> 8) / 16777216.0;
            long runde = (long)Math.Floor(zeit);
            float t = (float)(zeit - runde) * 1.5f;
            if (t >= 1) continue;
            var w = new Wuerfel(BauStaub.Mischen(unchecked(fest + (uint)runde * 3266489917u)));
            float stelle = w.Wurf() * 2 * (breite + tiefe);
            int seite = stelle < breite ? 0 : stelle < breite + tiefe ? 1 : stelle < 2 * breite + tiefe ? 2 : 3;
            V aussen = BauStellen.Nach[seite], laengs = new(aussen.Z, 0, -aussen.X);
            float lang = seite % 2 == 0 ? breite : tiefe, tief = (seite % 2 == 0 ? tiefe : breite) / 2, r = (1.1f + 0.6f * w.Wurf()) * gross, dick = 0.45f + 0.15f * w.Wurf();
            // Ein Stück an der Wand entlang, dabei leicht steigend.
            float s = lang * (w.Wurf() - 0.5f);
            // Nur wo das Gerüst wirklich steht: Der Umriss umfasst auch Hof und Garten, dort hinge die Schwade frei in der Luft.
            var felder = seiten[seite];
            int Feld(float q) => Math.Clamp((int)MathF.Floor((q / lang + 0.5f) * felder.Length), 0, felder.Length - 1);
            int von = Feld(s), bis = von;
            if (felder[von].Traegt <= 0) continue;
            while (von > 0 && felder[von - 1].Traegt > 0) von--;
            while (bis < felder.Length - 1 && felder[bis + 1].Traegt > 0) bis++;
            s += (w.Wurf() < 0.5f ? -1 : 1) * 2.2f * (t - 0.5f);
            // Vor einem schmalen Gerüst ist auch die Schwade schmal.
            float anfang = lang * ((float)von / felder.Length - 0.5f), ende = lang * ((bis + 1f) / felder.Length - 0.5f), halb = Schmal(1.25f * r, anfang, ende);
            s += AnEcke(s, halb, anfang, ende);
            var ort = aussen * (tief + Ueberstand - dick) + laengs * s;
            // Nur so hoch, wie das Gerüst dahinter reicht.
            float oben = schnitt;
            for (int f = Math.Max(von, Feld(s - r)); f <= Math.Min(bis, Feld(s + r)); f++) oben = Math.Min(oben, felder[f].Traegt);
            float y = 0.6f + w.Wurf() * Math.Max(0, oben - 0.9f) + 0.5f * t;
            ort.Y = y;
            float deckung = Weich(0, 0.3f, t) * (1 - Weich(0.55f, 1, t)) * Verfliegen(y, anteil, hoehe, hoehe), saat = w.Wurf();
            float spitze = Deckkraft * (1.7f + 0.6f * w.Wurf());
            if (deckung * spitze < 0.004f) continue;
            liste.Add(new(ort, new V(halb, 0.6f * r, dick), MathF.Atan2(aussen.X, aussen.Z), new(t, 0, 0, 0, r, deckung, spitze, 0.05f * w.Beidseitig(), saat)));
        }
    }
}
