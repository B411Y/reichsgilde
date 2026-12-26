namespace Reichsgilde;

/// <summary>
/// Malt einen Knopf aus gebläutem Eisen in genau der gebrauchten Größe: nichts wird gedehnt oder wiederholt. Der äußere Umriss ist schnurgerade
/// mit sauberen Ecken. Von Hand gehämmert ist nur die Fase des blauen Eisens: Die Linie zwischen Fase und Fläche läuft unregelmäßig, mit kleinen
/// Facetten und Dellen, unten im Schatten dezenter. Licht von oben links. Der Hauptknopf hat außen einen glatten Rand aus Messing.
/// Ohne Godot, damit die Tests sie nutzen (SchmiedekanteTests.cs).
/// </summary>
public static class Schmiedekante
{
    public enum Zustand { Normal, Darueber, Gedrueckt, Gesperrt }

    private const int Oben = 0, Links = 1, Unten = 2, Rechts = 3;

    /// <summary>Ein Hammerschlag auf der Kante: eine flache ovale Mulde mit eigener Helligkeit.</summary>
    private readonly record struct Schlag(float X, float Y, float Lang, float Quer, bool Waagrecht, float Ton, float Tiefe);

    private struct Zufall
    {
        private uint _s;
        public Zufall(int saat) => _s = (uint)saat * 2654435761u | 1u;
        public float Naechste()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            return (_s & 0xFFFFFF) / (float)0x1000000;
        }
        public float Zwischen(float a, float b) => a + (b - a) * Naechste();
    }

    /// <param name="breite">Breite in Bildpunkten.</param>
    /// <param name="massstab">Bildpunkte je Einheit der Oberfläche.</param>
    /// <param name="flaeche">Kachelbare Eisenfläche, RGB je Punkt, Kantenlänge <paramref name="flaecheSeite"/>; zwei Punkte davon sind eine Einheit.</param>
    /// <param name="saat">Wählt die Variante: andere Saat, andere Hammerschläge.</param>
    /// <returns>RGBA, Zeile für Zeile.</returns>
    public static byte[] Malen(int breite, int hoehe, float massstab, Zustand zustand, bool haupt, int saat, byte[] flaeche, int flaecheSeite)
    {
        float w = breite / massstab, h = hoehe / massstab; // in Einheiten
        var z = new Zufall(saat * 31 + (haupt ? 7 : 3));
        const float messing = 4.6f, fuge = 1f;
        var anfang = haupt ? messing + fuge : 0f; // hier beginnt die Fase des blauen Eisens
        var band = haupt ? 3.8f : 5.6f;
        // Die innere Linie der Fase läuft weich und ungleich die Kante entlang; darauf liegen die Hammerschläge
        var breiten = new (float T, float Wert)[4][];
        var schlaege = new List<Schlag>();
        for (var seite = 0; seite < 4; seite++)
        {
            var waagrecht = seite is Oben or Unten;
            var lang = waagrecht ? w : h;
            breiten[seite] = Stuetzen(ref z, lang, 4f, 10f, band * 0.7f, band * 1.3f);
            for (var t = z.Zwischen(0f, 3f); t < lang + 2; t += z.Zwischen(3.6f, 6.4f))
            {
                var tief = anfang + z.Zwischen(band * 0.4f, band * 0.95f);
                var (x, y) = seite switch { Oben => (t, tief), Unten => (t, h - tief), Links => (tief, t), _ => (w - tief, t) };
                var staerke = z.Zwischen(0.14f, 0.34f) * (seite == Unten ? 0.55f : 1f);
                schlaege.Add(new Schlag(x, y, z.Zwischen(3.2f, 5.2f), z.Zwischen(2.6f, 4.4f), waagrecht, z.Zwischen(0.84f, 1.17f), staerke));
            }
        }
        var versatzX = (int)(z.Naechste() * flaecheSeite);
        var versatzY = (int)(z.Naechste() * flaecheSeite);

        var bild = new byte[breite * hoehe * 4];
        var gedrueckt = zustand == Zustand.Gedrueckt;
        for (var py = 0; py < hoehe; py++)
        for (var px = 0; px < breite; px++)
        {
            float x = (px + 0.5f) / massstab, y = (py + 0.5f) / massstab;
            // Welche Kante zählt: die nächste (Gehrung in den Ecken)
            var d = y;
            var s = Oben;
            if (x < d) (d, s) = (x, Links);
            if (h - y < d) (d, s) = (h - y, Unten);
            if (w - x < d) (d, s) = (w - x, Rechts);
            var tiefe = d - anfang; // Abstand in die blaue Fläche hinein
            var bandHier = Wert(breiten[s], s is Oben or Unten ? x : y);

            var tx = ((int)(x * 2) + versatzX) % flaecheSeite;
            var ty = ((int)(y * 2) + versatzY) % flaecheSeite;
            var t = (ty * flaecheSeite + tx) * 3;
            var faktor = haupt ? 1.12f : 1.05f;
            float r = flaeche[t] * faktor, g = flaeche[t + 1] * faktor, b = flaeche[t + 2] * faktor;

            if (zustand == Zustand.Darueber)
            {
                var naehe = Math.Clamp(1 - (tiefe - bandHier) / 7f, 0, 1);
                var leuchten = 0.04f + 0.46f * naehe * naehe;
                var (gr, gg, gb) = haupt ? (255f, 205f, 110f) : (110f, 160f, 235f);
                r = r * 1.12f + gr * leuchten; g = g * 1.12f + gg * leuchten; b = b * 1.12f + gb * leuchten;
            }
            else if (gedrueckt)
            {
                var schatten = Math.Clamp(1 - (y - anfang - bandHier) / 7f, 0, 1) + Math.Clamp(1 - (x - anfang - bandHier) / 7f, 0, 1);
                var dunkel = 0.72f * (1 - 0.42f * Math.Min(1, schatten));
                r *= dunkel; g *= dunkel; b *= dunkel;
            }

            var licht = (s <= Links) != gedrueckt;
            // Die Fase des blauen Eisens, mit weichem Übergang zur Fläche über einen Bildpunkt
            var anteil = Math.Clamp((bandHier - tiefe) * massstab + 0.5f, 0, 1);
            if (anteil > 0 && tiefe >= 0)
            {
                var (fr, fg, fb) = Fase(r, g, b, licht, s, 0.46f, 0.55f);
                (r, g, b) = (r + (fr - r) * anteil, g + (fg - g) * anteil, b + (fb - b) * anteil);
            }

            // Hammerschläge: Je Punkt zählt der nächste Schlag; oben links in der Mulde Schatten, unten rechts Licht
            if (tiefe >= 0 && tiefe < bandHier + 1.2f)
            {
                var beste = 1f;
                var wirkung = 1f;
                foreach (var schlag in schlaege)
                {
                    float dx = x - schlag.X, dy = y - schlag.Y;
                    if (Math.Abs(dx) > 5.5f || Math.Abs(dy) > 5.5f) continue;
                    float ax = dx / (schlag.Waagrecht ? schlag.Lang : schlag.Quer), ay = dy / (schlag.Waagrecht ? schlag.Quer : schlag.Lang);
                    var q = ax * ax + ay * ay;
                    if (q >= beste) continue;
                    beste = q;
                    var richtung = (ax + ay) * 0.707f * (gedrueckt ? -1 : 1);
                    var ton = s == Unten ? 1 + (schlag.Ton - 1) * 0.55f : schlag.Ton;
                    wirkung = ton * (1 + schlag.Tiefe * richtung * 1.7f);
                    if (q > 0.72f) wirkung *= 1 - (q - 0.72f) * 0.55f; // der Grat zum Nachbarschlag
                }
                var voll = Math.Clamp((bandHier + 1.2f - tiefe) / 1.6f, 0, 1);
                wirkung = 1 + (wirkung - 1) * voll;
                (r, g, b) = (r * wirkung, g * wirkung, b * wirkung);
            }

            if (haupt && d < messing) // glatter Messingrand
            {
                var staerke = s switch { Oben => 1f, Links => 0.74f, Unten => 1f, _ => 0.78f };
                var seitenlicht = licht ? 1f + 0.36f * staerke : 1f - 0.44f * staerke;
                var korn = 0.94f + 0.0009f * flaeche[t + 2];
                (r, g, b) = (198f * seitenlicht * korn, 150f * seitenlicht * korn, 70f * seitenlicht * korn);
                if (zustand == Zustand.Darueber) (r, g, b) = (r * 1.16f + 12, g * 1.16f + 10, b * 1.16f + 4);
            }
            else if (haupt && d < anfang) (r, g, b) = (16, 11, 8);

            if (d < 0.85f) (r, g, b) = (12, 8, 6);
            if (zustand == Zustand.Gesperrt)
            {
                var grau = 0.21f * r + 0.72f * g + 0.07f * b;
                r = (r * 0.2f + grau * 0.8f - 80) * 0.55f + 66;
                g = (g * 0.2f + grau * 0.8f - 80) * 0.55f + 66;
                b = (b * 0.2f + grau * 0.8f - 80) * 0.55f + 66;
            }
            var i4 = (py * breite + px) * 4;
            bild[i4] = (byte)Math.Clamp(r, 0, 255);
            bild[i4 + 1] = (byte)Math.Clamp(g, 0, 255);
            bild[i4 + 2] = (byte)Math.Clamp(b, 0, 255);
            bild[i4 + 3] = 255;
        }
        return bild;
    }

    private static (float T, float Wert)[] Stuetzen(ref Zufall z, float lang, float schrittVon, float schrittBis, float von, float bis)
    {
        var liste = new List<(float, float)> { (0f, z.Zwischen(von, bis)) };
        for (var t = 0f; t < lang;)
        {
            t += z.Zwischen(schrittVon, schrittBis);
            liste.Add((t, z.Zwischen(von, bis)));
        }
        return liste.ToArray();
    }

    /// <summary>Weich zwischen den Stützwerten.</summary>
    private static float Wert((float T, float Wert)[] stuetzen, float t)
    {
        var i = 1;
        while (i < stuetzen.Length - 1 && stuetzen[i].T < t) i++;
        var a = stuetzen[i - 1];
        var b = stuetzen[i];
        var u = Math.Clamp((t - a.T) / Math.Max(0.01f, b.T - a.T), 0, 1);
        u = u * u * (3 - 2 * u);
        return a.Wert + (b.Wert - a.Wert) * u;
    }

    private static (float, float, float) Fase(float r, float g, float b, bool licht, int seite, float auf, float ab)
    {
        var staerke = seite switch { Oben => 1f, Links => 0.74f, Unten => 1f, _ => 0.8f };
        if (!licht) return (r * (1 - ab * staerke), g * (1 - ab * staerke), b * (1 - ab * staerke));
        var a = auf * staerke;
        return (r + (222 - r) * a, g + (236 - g) * a, b + (255 - b) * a);
    }
}
