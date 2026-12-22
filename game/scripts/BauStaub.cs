using V = System.Numerics.Vector3;

namespace Reichsgilde;

// Reine Darstellung (S2-16): lockerer Staub nur dort, wo gerade gearbeitet wird (BauStellen).
// Zwei bis vier Plätze stauben zugleich, jeder für 9 bis 15 s an einer Stelle, dann zufällig an einer anderen. Dort entstehen in
// ungleichen Abständen einzelne Wolken, steigen auf, treiben ab, wachsen und lösen sich auf. Ihr Startpunkt bleibt stehen, auch wenn
// der Bau wächst. Zufall nur aus dem Schlüssel der Baustelle, dem Platz und der Nummer der Wolke. Der Kern wird nicht gelesen.
internal static class BauStaub
{
    // Eine Wolke im Alter 0 bis 1. Abstände zum Werkstück in Metern. Deckung: Verlauf über das Leben (0 bis 1),
    // Spitze: so deckend wird die Mitte höchstens. Saat: Form, Muster und Drehung (0 bis 1).
    public readonly record struct Flug(float Alter, float Laengs, float Aussen, float Hoch, float Radius, float Deckung, float Spitze, float Hell, float Saat);

    // Plätze gleichzeitig nach Umfang des Gerüsts; ein Umbau hat höchstens zwei, Niedrig einen weniger.
    public static int Plaetze(int stufe, bool neubau, float umfang) =>
        !neubau ? (stufe <= 0 ? 1 : 2) : Math.Max(2, (umfang < 45 ? 3 : 4) - (stufe <= 0 ? 1 : 0));
    public const int MaxPlaetze = 4, MaxJePlatz = 7, MaxWolken = MaxPlaetze * MaxJePlatz;

    // Kleine Häuser bekommen kleinere Wolken, sonst deckte eine einzige die halbe Front zu.
    public static float Mass(float umfang) => Math.Clamp(MathF.Sqrt(umfang / 55), 0.78f, 1.05f);

    // Mittlerer Abstand zweier Wolken eines Platzes in Sekunden und Vergrößerung: unter Hoch weniger, dafür größere Wolken.
    public static (float Takt, float Groesse) Dichte(int stufe) => stufe switch
    {
        <= 0 => (2.2f, 1.12f),
        1 => (2.05f, 1.06f),
        2 => (1.86f, 1),
        _ => (1.62f, 1)
    };
    // Halbmesser am Ende (Durchmesser ein Drittel bis ein ganzes Geschoss), Deckkraft der Mitte, Leben in Sekunden.
    public const float Klein = 0.95f, Gross = 2.4f, Zart = 0.40f, Kraeftig = 0.52f, Kurz = 3.2f, Lang = 6.5f;

    // Höhen des Modells im Raster von oben gesehen, Ursprung in der Mitte.
    public sealed class Hoehenfeld
    {
        public const float Zelle = 0.5f;
        private readonly float[,] _h;
        private readonly float _breite, _tiefe;
        public Hoehenfeld(float breite, float tiefe)
        {
            (_breite, _tiefe) = (breite, tiefe);
            _h = new float[Math.Max(1, (int)MathF.Ceiling(breite / Zelle)), Math.Max(1, (int)MathF.Ceiling(tiefe / Zelle))];
        }

        private int Ix(float x) => (int)MathF.Floor((x + _breite / 2) / Zelle);
        private int Iz(float z) => (int)MathF.Floor((z + _tiefe / 2) / Zelle);

        private void Punkt(float x, float y, float z)
        {
            int i = Math.Clamp(Ix(x), 0, _h.GetLength(0) - 1), k = Math.Clamp(Iz(z), 0, _h.GetLength(1) - 1);
            if (y > _h[i, k]) _h[i, k] = y;
        }

        // Dreieck dicht genug abtasten (halbe Zelle).
        public void Dreieck((float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c)
        {
            float Lang((float X, float Y, float Z) p, (float X, float Y, float Z) q) => MathF.Max(MathF.Abs(p.X - q.X), MathF.Abs(p.Z - q.Z));
            int n = Math.Clamp((int)MathF.Ceiling(MathF.Max(Lang(a, b), MathF.Max(Lang(b, c), Lang(c, a))) / (Zelle * 0.5f)), 1, 120);
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= n - i; k++)
                {
                    float u = (float)i / n, v = (float)k / n, w = 1 - u - v;
                    Punkt(a.X * w + b.X * u + c.X * v, a.Y * w + b.Y * u + c.Y * v, a.Z * w + b.Z * u + c.Z * v);
                }
        }

        // Höchster Punkt im Umkreis (Quadrat) samt Ort.
        public (float Hoehe, float X, float Z) Spitze(float x, float z, float radius)
        {
            (float, float, float) best = (0, x, z);
            for (int i = Math.Max(0, Ix(x - radius)); i <= Math.Min(_h.GetLength(0) - 1, Ix(x + radius)); i++)
                for (int k = Math.Max(0, Iz(z - radius)); k <= Math.Min(_h.GetLength(1) - 1, Iz(z + radius)); k++)
                    if (_h[i, k] > best.Item1)
                        best = (_h[i, k], (i + 0.5f) * Zelle - _breite / 2, (k + 0.5f) * Zelle - _tiefe / 2);
            return best;
        }

        // Niedrigste Höhe im Umkreis; außerhalb des Feldes steht nichts.
        public float Tiefste(float x, float z, float radius)
        {
            int i0 = Ix(x - radius), i1 = Ix(x + radius), k0 = Iz(z - radius), k1 = Iz(z + radius);
            if (i0 < 0 || k0 < 0 || i1 >= _h.GetLength(0) || k1 >= _h.GetLength(1)) return 0;
            float tief = float.PositiveInfinity;
            for (int i = i0; i <= i1; i++)
                for (int k = k0; k <= k1; k++)
                    tief = Math.Min(tief, _h[i, k]);
            return tief;
        }

        // Mittlere Höhe im Umkreis: ein Schornstein zählt kaum.
        public float Mittel(float x, float z, float radius)
        {
            float summe = 0;
            int n = 0;
            for (int i = Math.Max(0, Ix(x - radius)); i <= Math.Min(_h.GetLength(0) - 1, Ix(x + radius)); i++)
                for (int k = Math.Max(0, Iz(z - radius)); k <= Math.Min(_h.GetLength(1) - 1, Iz(z + radius)); k++, n++)
                    summe += _h[i, k];
            return n == 0 ? 0 : summe / n;
        }
    }

    // Wie hoch das Haus hinter einer Stelle des Umrisses reicht: so hoch steht dort das Gerüst.
    public static float RandHoehe(Hoehenfeld feld, float x, float z) => feld.Spitze(x, z, 2.2f).Hoehe;

    internal static uint Mischen(uint w)
    {
        w = unchecked((w ^ (w >> 16)) * 0x7feb352du);
        w = unchecked((w ^ (w >> 15)) * 0x846ca68bu);
        return w ^ (w >> 16);
    }

    private struct Wuerfel(uint saat)
    {
        private uint _w = saat;
        public float Wurf()
        {
            _w = unchecked(_w * 1664525u + 1013904223u);
            return (Mischen(_w) >> 8) / 16777216f;
        }
        // −1 bis 1
        public float Beidseitig() => Wurf() * 2 - 1;
    }

    // Uhr des Staubs: steht in der Pause und überspringt nach einem Hänger höchstens ein Zehntel Sekunde.
    public static double Uhr(double sekunden, double delta, bool pause) => pause ? sekunden : sekunden + Math.Clamp(delta, 0, 0.1);

    // Bauart und Nummer der Baustelle.
    public static uint Schluessel(int nummer, bool neubau) => Mischen(unchecked((uint)nummer * 2654435761u + (neubau ? 1616u : 77u)));

    private static uint Mischen(uint schluessel, uint a, uint b) => Mischen(unchecked(Mischen(schluessel + a * 2246822519u) + b * 3266489917u));

    // Jeder Platz hat eine eigene Phase, sonst stäubte es überall im selben Takt.
    private static double Phase(uint schluessel, int platz) => ((schluessel >> 8) / 16777216.0 + platz * 0.381966) % 1;

    // Nummer der jüngsten Wolke, die schon da sein kann.
    public static long Nummer(uint schluessel, int platz, double sekunden, int stufe) => (long)Math.Floor(sekunden / Dichte(stufe).Takt + Phase(schluessel, platz));

    public static double Beginn(uint schluessel, int platz, long nummer, int stufe) =>
        Dichte(stufe).Takt * (nummer - Phase(schluessel, platz) + 0.85 * new Wuerfel(Mischen(schluessel, (uint)platz, (uint)nummer)).Wurf());

    // Eine Wolke zu dieser Zeit; null: noch nicht da oder schon zerfallen.
    public static Flug? Wolke(uint schluessel, int platz, long nummer, double sekunden, int stufe, float mass = 1)
    {
        var w = new Wuerfel(Mischen(schluessel, (uint)platz, (uint)nummer));
        w.Wurf();
        float t = (float)((sekunden - Beginn(schluessel, platz, nummer, stufe)) / (Kurz + (Lang - Kurz) * w.Wurf()));
        if (t is < 0 or >= 1) return null;
        float weg = 1 - (1 - t) * (1 - t), seitlich = (w.Wurf() < 0.5f ? -1 : 1) * (0.1f + 0.4f * w.Wurf());
        float laengs = 0.45f * w.Beidseitig(), aussen = 0.1f + 0.2f * w.Wurf(), hoch = 0.25f * w.Beidseitig(), steigt = 0.35f + 0.95f * w.Wurf(), ab = 0.6f * w.Wurf();
        // Gemischte Größen; die kräftigsten Wolken sind nicht die größten.
        float gross = w.Wurf(), radius = (Klein + (Gross - Klein) * gross) * Dichte(stufe).Groesse * mass;
        float spitze = Zart + (Kraeftig - Zart) * Math.Clamp(w.Wurf() * 1.4f - 0.4f * gross, 0, 1);
        radius *= 0.45f + 0.55f * MathF.Sqrt(t);
        return new(t, laengs + seitlich * weg, aussen + 0.75f * radius + ab * weg, hoch + steigt * weg, radius,
            Weich(0, 0.14f, t) * (1 - Weich(0.45f, 1, t)), spitze, 0.10f * w.Beidseitig(), w.Wurf());
    }

    // Welche Stelle jeder Platz zu dieser Zeit hat (−1: keine). Der zweite Platz liegt dem ersten gegenüber, damit aus jeder Blickrichtung
    // einer vor dem Haus staubt; zusammen sind es höchstens drei Seiten (kein Ring). Die Plätze halten Abstand.
    // Die ersten Plätze hängen nicht an der Zahl der Plätze: Ein Wechsel der Grafikstufe lässt sie stehen.
    public static int[] Belegung(uint schluessel, Arbeitsstelle[] stellen, float schnitt, double sekunden, int plaetze)
    {
        var wahl = new int[plaetze];
        uint seiten = 0;
        for (int platz = 0; platz < plaetze; platz++)
        {
            wahl[platz] = -1;
            double dauer = 9 + 6 * new Wuerfel(Mischen(schluessel, 700u + (uint)platz, 0)).Wurf();
            uint aufenthalt = (uint)(long)Math.Floor(sekunden / dauer + Phase(schluessel, platz + 5));
            // Bevorzugt, aber nicht immer: Mauer, Mauer, Dach, Bohle.
            var wunsch = platz switch { 2 => Stellenart.Dach, 3 => Stellenart.Bohle, _ => Stellenart.Wand };
            int gegenueber = platz == 1 && wahl[0] >= 0 && stellen[wahl[0]].Seite < 4 ? (stellen[wahl[0]].Seite + 2) % 4 : -1;
            foreach (float abstand in new[] { 3f, 1.4f })
            {
                ulong bester = 0;
                for (int i = 0; i < stellen.Length; i++)
                {
                    var s = stellen[i];
                    if (!s.Offen(schnitt)) continue;
                    if (s.Seite < 4 && (seiten & (1u << s.Seite)) == 0 && System.Numerics.BitOperations.PopCount(seiten) >= 3) continue;
                    bool frei = true;
                    for (int q = 0; q < platz && frei; q++) frei = wahl[q] < 0 || V.Distance(stellen[wahl[q]].Ort, s.Ort) >= abstand;
                    if (!frei) continue;
                    ulong wert = 1 + Mischen(schluessel, (uint)(i * 8 + platz), aufenthalt) + (s.Art == wunsch ? 3ul << 29 : 0) + (s.Seite == gegenueber ? 1ul << 41 : 0);
                    if (wert > bester) (wahl[platz], bester) = (i, wert);
                }
                if (wahl[platz] >= 0) break;
            }
            if (wahl[platz] >= 0 && stellen[wahl[platz]].Seite < 4) seiten |= 1u << stellen[wahl[platz]].Seite;
        }
        return wahl;
    }

    private static float Weich(float von, float bis, float x)
    {
        float t = Math.Clamp((x - von) / (bis - von), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // Am fertigen Dach (86 %) schlägt niemand mehr; was noch schwebt, verfliegt bis 90 %.
    public static float Verfliegen(float anteil) => 1 - Weich(BauHoehe.DachFertig, 0.90f, anteil);
}

// Die lebenden Wolken einer Baustelle. Jede Wolke merkt sich ihre Stelle bei der Geburt; danach wandert nichts mit dem Bau.
internal sealed class Staubwolken(Arbeitsstelle[] stellen, uint schluessel, bool neubau, float umfang)
{
    private readonly (long Nummer, int Stelle)[] _stelle = Enumerable.Repeat((long.MinValue, -1), BauStaub.MaxWolken).ToArray();
    private int _stufe = -1;

    // Mitte, Halbmesser und Drehung (Bogenmaß um die Senkrechte) im Raum der Baustelle.
    public readonly record struct Wolke(V Ort, V Mass, float Winkel, BauStaub.Flug Flug);
    public List<Wolke> Lebende { get; } = new(BauStaub.MaxWolken);

    // Nach Laden oder Sprung: Alle Wolken suchen sich eine Stelle, die jetzt gilt.
    public void NeuBeginnen() => Array.Fill(_stelle, (long.MinValue, -1));

    // arbeit: Es entstehen neue Wolken, sonst treiben nur die alten aus.
    public void Setzen(float schnitt, double sekunden, int stufe, bool arbeit)
    {
        if (_stufe != stufe) NeuBeginnen();
        _stufe = stufe;
        Lebende.Clear();
        int plaetze = BauStaub.Plaetze(stufe, neubau, umfang);
        for (int platz = 0; platz < plaetze; platz++)
        {
            long jetzt = BauStaub.Nummer(schluessel, platz, sekunden, stufe);
            for (long nummer = jetzt - BauStaub.MaxJePlatz + 1; nummer <= jetzt; nummer++)
            {
                if (BauStaub.Wolke(schluessel, platz, nummer, sekunden, stufe, BauStaub.Mass(umfang)) is not { } f) continue;
                ref var gemerkt = ref _stelle[platz * BauStaub.MaxJePlatz + (int)(((nummer % BauStaub.MaxJePlatz) + BauStaub.MaxJePlatz) % BauStaub.MaxJePlatz)];
                if (gemerkt.Nummer != nummer)
                    gemerkt = (nummer, arbeit ? BauStaub.Belegung(schluessel, stellen, schnitt, BauStaub.Beginn(schluessel, platz, nummer, stufe), plaetze)[platz] : -1);
                if (gemerkt.Stelle < 0 || f.Deckung < 0.01f) continue;
                ref readonly var s = ref stellen[gemerkt.Stelle];
                Lebende.Add(new(s.Ort + s.Laengs * f.Laengs + s.Aussen * f.Aussen + V.UnitY * f.Hoch,
                    new V(1.15f, 0.7f + 0.25f * f.Saat, 0.85f) * f.Radius, f.Saat * MathF.Tau, f));
            }
        }
    }
}
