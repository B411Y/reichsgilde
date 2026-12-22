namespace Reichsgilde;

// Reine Darstellung (S2-8 Runde 11): ortsfeste Staubhülle über die ganze Bauhöhe.
// Statt einer Schicht über dem Schnitt hat jede Baustelle feste Quellen: am Sockel, an den Flanken (alle 2–3 m Umfang und
// 1,5–2 m Höhe) und im offenen Rohbau bzw. auf dem Dach (nach dem Höhenfeld des Modells, Türme bleiben schmal). Eine Quelle
// erwacht, sobald der Bau ihre Höhe erreicht; ihre Wolken behalten die Geburtshöhe, sinken leicht und verblassen.
// Oben kommen einzelne neue Stöße dazu. Nur Baustellennummer, Quelle und Durchgang bestimmen die Bahn; der Kern wird nicht gelesen.
internal static class BauStaub
{
    public enum Art { Sockel, Flanke, Innen }

    // Y: Geburtshöhe über dem Baugrund. Bis: Schnitthöhe, ab der höhere Quellen die Stelle übernehmen (nur im Inneren, sonst unendlich).
    public readonly record struct Quelle(Art Art, float X, float Y, float Z, float Radius, float Dauer, float Bis);

    // Eine Wolke zur Zeit t. Alter 0 bis 1. Drehung zugleich Saat für Form und Muster (0 bis 1).
    public readonly record struct Flug(int Runde, float Alter, float X, float Y, float Z, float Radius, float Deckung, float Hell, float Drehung);

    // S2-13: ab Niedrig. Stufe 0 Niedrig, 1 Mittel, 2 Hoch, 3 Ultra. Unter Hoch weniger, dafür größere Wolken in größerem Abstand.
    public static float Groesse(int stufe) => stufe switch { <= 0 => 1.35f, 1 => 1.18f, _ => 1f };

    public const float AbstandUmfang = 2.5f;
    public const float AbstandHoehe = 1.75f;
    public const float AbstandInnen = 2.4f;
    // Quellen am Umriss liegen so weit vor der Gerüstlinie.
    public const float Vor = 0.35f;
    // So viele Wolken je Quelle, um eine halbe Lebenszeit versetzt: immer mindestens eine dichte.
    public const int Glieder = 2;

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

    // Wie hoch das Haus hinter einer Stelle des Umrisses reicht: so hoch steht dort Staub und Gerüst.
    public static float RandHoehe(Hoehenfeld feld, float x, float z) => feld.Spitze(x, z, 2.2f).Hoehe;

    private static uint Mischen(uint w)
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

    // Alle Quellen einer Baustelle. breite und tiefe: Umriss des Gerüsts. Das Ergebnis hängt nur von den Maßen, der Stufe und der Nummer ab.
    public static Quelle[] Quellen(Hoehenfeld feld, float breite, float tiefe, float hoehe, int stufe, int nummer)
    {
        float g = Groesse(stufe);
        var w = new Wuerfel(Mischen(unchecked((uint)nummer * 2654435761u + 77u)));
        var liste = new List<Quelle>();
        float bx = breite / 2 + Vor, bz = tiefe / 2 + Vor;

        // Sockel und Flanken: Lage für Lage um den Umriss, jede zweite Lage um einen halben Schritt versetzt, die Ecken immer besetzt.
        float schrittHoch = AbstandHoehe * MathF.Sqrt(g);
        for (int lage = 0; lage == 0 || lage * schrittHoch < hoehe; lage++)
            for (int seite = 0; seite < 4; seite++)
            {
                bool quer = seite % 2 == 0;
                float lang = quer ? 2 * bx : 2 * bz;
                int n = Math.Max(2, (int)MathF.Ceiling(lang / (AbstandUmfang * g)));
                for (int i = 0; i < n; i++)
                {
                    bool ecke = i == 0;
                    float s = -lang / 2 + lang * (i + (ecke ? 0 : (lage & 1) * 0.4f + w.Beidseitig() * 0.18f)) / n;
                    float aussen = w.Beidseitig() * 0.25f + (ecke ? -0.15f : 0);
                    // Umlaufend: vorn, rechts, hinten, links; jede Seite beginnt an ihrer Ecke.
                    var (x, z) = seite switch
                    {
                        0 => (s, bz + aussen), 1 => (bx + aussen, -s), 2 => (-s, -bz - aussen), _ => (-bx - aussen, s)
                    };
                    float y = lage == 0 ? 0.35f + 0.5f * w.Wurf() : lage * schrittHoch + w.Beidseitig() * 0.4f;
                    float r = (ecke ? 1.45f : 1.55f + 0.35f * w.Wurf()) * g, dauer = lage == 0 ? 18 + 12 * w.Wurf() : 12 + 10 * w.Wurf();
                    if (lage > 0 && y > RandHoehe(feld, Math.Clamp(x, -breite / 2, breite / 2), Math.Clamp(z, -tiefe / 2, tiefe / 2)) + 0.5f) continue;
                    liste.Add(new(lage == 0 ? Art.Sockel : Art.Flanke, x, y, z, r, dauer, float.PositiveInfinity));
                }
            }

        // Inneres: je Feld eine Säule von Nestern bis zur Dachfläche. Solange der Bau offen ist, wirkt das Nest am Schnitt;
        // darüber liegende lösen es ab. Bleibend sind die Nester an der Dachfläche und an frei stehenden Seiten (Turm).
        int nx = Math.Max(1, (int)MathF.Round(breite / (AbstandInnen * g))), nz = Math.Max(1, (int)MathF.Round(tiefe / (AbstandInnen * g)));
        float zx = breite / nx, zz = tiefe / nz;
        float Hoch(int i, int k) => i < 0 || k < 0 || i >= nx || k >= nz ? 0
            : feld.Mittel(-breite / 2 + zx * (i + 0.5f), -tiefe / 2 + zz * (k + 0.5f), Math.Max(zx, zz) * 0.3f);
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                float mx = -breite / 2 + zx * (i + 0.5f), mz = -tiefe / 2 + zz * (k + 0.5f);
                float oben = Math.Max(Hoch(i, k), 0.45f), tief = float.PositiveInfinity, rx = 0, rz = 0;
                foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    float nachbar = Hoch(i + a, k + b);
                    if (nachbar < oben - 2) { rx += a; rz += b; }
                    tief = Math.Min(tief, nachbar);
                }
                int stufen = Math.Max(1, (int)MathF.Ceiling((oben - 0.6f) / schrittHoch) + 1);
                float vorher = 0;
                for (int s = 0; s < stufen; s++)
                {
                    bool letzte = s == stufen - 1;
                    float y = letzte ? oben + 0.15f : Math.Min(0.6f + s * schrittHoch + w.Beidseitig() * 0.4f, oben);
                    bool frei = letzte || y > tief - 0.5f;
                    float schub = frei && !letzte ? 0.45f : 0;
                    float x = mx + w.Beidseitig() * zx * 0.18f + rx * zx * schub, z = mz + w.Beidseitig() * zz * 0.18f + rz * zz * schub;
                    float r = (1.8f + 0.3f * w.Wurf()) * g, dauer = 12 + 8 * w.Wurf();
                    liste.Add(new(Art.Innen, x, y, z, r, dauer, frei ? float.PositiveInfinity : y + schrittHoch + 1.4f));
                    vorher = y;
                }
                // Schmale Spitzen (Schornstein, Turmhelm) über der mittleren Höhe des Feldes.
                var spitze = feld.Spitze(mx, mz, Math.Max(zx, zz) * 0.5f);
                for (float y = vorher + 1.3f; y < spitze.Hoehe + 0.5f && feld.Spitze(spitze.X, spitze.Z, 1.6f).Hoehe <= spitze.Hoehe; y += 1.4f * g)
                    liste.Add(new(Art.Innen, spitze.X + w.Beidseitig() * 0.2f, y, spitze.Z + w.Beidseitig() * 0.2f,
                        (1.25f + 0.2f * w.Wurf()) * g, 10 + 6 * w.Wurf(), float.PositiveInfinity));
            }

        // Runde 12: Grundnester zwischen den Säulen, nur für den Anfang des Baus. Mit 25 % Baufortschritt sind sie weg.
        // Eigener Würfel und am Ende der Liste: Alle anderen Quellen bleiben, wie sie sind.
        var u = new Wuerfel(Mischen(unchecked((uint)nummer * 2654435761u + 1212u)));
        float ende = 0.3f + 0.25f / 0.86f * (hoehe - 0.3f) - 1.0f;
        for (int i = 0; i <= nx; i++)
            for (int k = 0; k <= nz; k++)
            {
                if ((i == 0 || i == nx) && (k == 0 || k == nz)) continue; // Ecken deckt der Sockel
                float x = Math.Clamp(-breite / 2 + zx * i, -breite / 2 + 0.7f, breite / 2 - 0.7f), z = Math.Clamp(-tiefe / 2 + zz * k, -tiefe / 2 + 0.7f, tiefe / 2 - 0.7f);
                liste.Add(new(Art.Innen, x + u.Beidseitig() * 0.2f, 0.6f + 0.35f * u.Wurf(), z + u.Beidseitig() * 0.2f, (1.6f + 0.25f * u.Wurf()) * g, 12 + 8 * u.Wurf(), ende));
            }
        return liste.ToArray();
    }

    private static float Weich(float von, float bis, float x)
    {
        float t = Math.Clamp((x - von) / (bis - von), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // Stärke einer Quelle beim aktuellen Schnitt: Sie erwacht kurz bevor die Mauer ihre Höhe erreicht, das Innere gibt an höhere Nester ab.
    // Hängt nur am Baufortschritt: Laden, Rücksprung und Zeitraffer brauchen keine Vorgeschichte.
    public static float Staerke(in Quelle q, float schnitt)
    {
        // Runde 12: Auch die unterste Lage im Inneren staubt von Anfang an voll, sonst bleiben bei 0 bis 10 % Löcher in der Mitte.
        float an = q.Art == Art.Sockel || (q.Art == Art.Innen && q.Y < 1.1f) ? 1 : Weich(q.Y - 1.1f, q.Y - 0.35f, schnitt);
        return float.IsPositiveInfinity(q.Bis) ? an : an * (1 - Weich(q.Bis, q.Bis + 1.0f, schnitt));
    }

    // Runde 12: Am fertigen Dach verfliegt der Staub von oben nach unten (86 bis 90 %) und gibt Haus und Gerüst frei.
    // Rest einer Wolke in der Höhe y (1 dicht, 0 weg); hängt nur am Baufortschritt.
    // oertlich: Höhe des Hauses an dieser Stelle (Oertlich), hoehe: Höhe des ganzen Baus.
    // Der Umkreis reicht vom Staub vor dem Gerüst bis zur Hauswand; so gehören alle Wolken um einen Turm zu seiner Höhe.
    public static float Oertlich(Hoehenfeld feld, float x, float z) => feld.Spitze(x, z, 2.8f).Hoehe;

    // Staubgrenze ab 86 %. Runde 15: Unter 60 % der Bauhöhe sinkt sie überall gleich, damit an einem niedrigen Rand kein Gerüst
    // aus der Wolke schaut, solange das Haus dahinter im Staub steckt. Darüber beginnt sie an jeder Stelle über dem Haus,
    // damit Dach, Schornstein und Turm zugleich frei werden und keine Spitze allein über dem Staub steht.
    public static float Grenze(float anteil, float oertlich, float hoehe)
    {
        float t = Math.Clamp((anteil - 0.86f) / 0.04f, 0, 1);
        float gemeinsam = 0.6f * hoehe, ueber = hoehe - (hoehe + 3f) * t - gemeinsam;
        if (ueber > 0) ueber *= Math.Clamp((oertlich - gemeinsam) / (hoehe - gemeinsam), 0, 1);
        return gemeinsam + ueber + 1.5f;
    }

    public static float Verfliegen(float y, float anteil, float oertlich, float hoehe)
    {
        if (anteil <= 0.86f) return 1;
        float front = Grenze(anteil, oertlich, hoehe);
        return 1 - Weich(front - 1, front + 1.5f, y);
    }

    // Deckung über das Leben: entsteht in etwa 2 s, bleibt dicht, vergeht langsam.
    public static float Leben(float t) => Weich(0, 0.14f, t) * (1 - Weich(0.55f, 1, t));

    // Wolke „glied“ einer Quelle. Die Höhe hängt nie am Baufortschritt.
    public static Flug Bahn(int nummer, int index, in Quelle q, int glied, double sekunden)
    {
        uint fest = Mischen(unchecked((uint)nummer * 2654435761u + (uint)index * 2246822519u));
        double zeit = sekunden / q.Dauer + (fest >> 8) / 16777216.0 + (double)glied / Glieder;
        int runde = (int)Math.Floor(zeit);
        float t = (float)(zeit - runde);
        var w = new Wuerfel(Mischen(unchecked(fest + (uint)runde * 3266489917u + (uint)glied * 668265263u)));
        float winkel = w.Wurf() * MathF.Tau, weg = (0.15f + 0.35f * w.Wurf()) * (1 - (1 - t) * (1 - t));
        float x = q.X + w.Beidseitig() * 0.3f + MathF.Cos(winkel) * weg;
        float z = q.Z + w.Beidseitig() * 0.3f + MathF.Sin(winkel) * weg;
        float y = q.Y + w.Beidseitig() * 0.25f + 0.1f - (0.35f + 0.35f * w.Wurf()) * t * t;
        float radius = q.Radius * (0.9f + 0.14f * w.Wurf() + 0.14f * t);
        // Alter Staub am Sockel erdiger und dunkler; Streuung je Wolke, kein gemeinsames Muster.
        float hell = w.Beidseitig() * 0.13f - (q.Art == Art.Sockel ? 0.07f : 0) - 0.06f * t;
        return new(runde, t, x, y, z, radius, Leben(t), hell, w.Wurf());
    }

    // Neue Stöße an der Arbeitsstelle (0,6 m unter bis 0,8 m über dem Schnitt).
    public static int Stoesse(float breite, float tiefe, int stufe) =>
        Math.Max(4, (int)MathF.Round(((breite + tiefe) / 4 + breite * tiefe / 40) / Groesse(stufe)));

    public static double StossDauer(int nummer, int platz) => 5 + 6 * ((Mischen(unchecked((uint)nummer * 40503u + (uint)platz * 2246822519u + 5u)) >> 8) / 16777216.0);

    // Bahn eines Stoßes: X und Z liegen zwischen −1 und 1 (Anteil der halben Fläche), Y ist der Abstand zur Schnitthöhe bei der Geburt.
    // Deckung, Radius usw. wie bei Bahn. Drift hält die Ansicht über Alter und Drehung klein.
    public static Flug Stoss(int nummer, int platz, double sekunden, int stufe, int versuch = 0)
    {
        double dauer = StossDauer(nummer, platz);
        uint fest = Mischen(unchecked((uint)nummer * 2654435761u + (uint)platz * 3266489917u + 991u));
        double zeit = sekunden / dauer + (fest >> 8) / 16777216.0;
        int runde = (int)Math.Floor(zeit);
        float t = (float)(zeit - runde);
        var w = new Wuerfel(Mischen(unchecked(fest + (uint)runde * 2246822519u)));
        float start = -0.6f + 1.4f * w.Wurf(), hell = 0.02f + 0.12f * w.Wurf(), gross = 1.0f + 0.35f * w.Wurf(), dreh = w.Wurf();
        var ort = new Wuerfel(Mischen(unchecked(fest + (uint)runde * 2246822519u + (uint)versuch * 374761393u + 13u)));
        float y = start + 0.55f * (1 - (1 - t) * (1 - t)) - 0.5f * t * t;
        return new(runde, t, ort.Beidseitig(), y, ort.Beidseitig(), gross * (0.65f + 0.75f * MathF.Sqrt(t)) * Groesse(stufe),
            Weich(0, 0.12f, t) * (1 - Weich(0.35f, 1, t)), hell, dreh);
    }
}
