using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Figuren weichen fahrenden und stehenden Wagen aus (Teamleiter, 24.12.2026): nur Rechnung ohne Godot (<c>KarrenausweichenTests</c>), Anschluss in Stadtansicht.Karrenausweichen.cs.
/// Vorher trat jede Figur 1 m nach rechts, sobald die Mitte eines Wagens näher als 4,5 m war. Wagen fahren aber selbst rechts der Wegmitte: Wer in dieselbe Richtung ging, trat so
/// vor den Wagen. Und seitlich schafft eine Figur ohne Rutschen nur etwa 0,27 m je Meter Weg, sie muss also früh anfangen.
///
/// So geht es:
///   • Jeder Wagen belegt einen Streifen: seine beiden Umrisse und die Bahn voraus, umso länger, je schneller er im Vergleich zur Figur ist (<see cref="Voraus"/>).
///   • Die Figur schaut <see cref="Sicht"/> Meter ihres eigenen Weges voraus und sammelt, welche seitlichen Lagen dort ein Streifen sperrt.
///   • Ist ihre Lage gesperrt, geht sie auf dem kürzesten Weg zur nächsten freien Lage innerhalb der Wegbreite und bleibt bei der gewählten Seite.
///   • Frei, aber die eigene Spur liegt jenseits des Wagens: Sie bleibt auf ihrer Seite, bis er 1 m vorbei ist, statt vor ihm zurückzugehen.
/// Gerechnet wird nur die Längsfahrt (gleiche Richtung und Gegenverkehr); wer den Weg eines Wagens quert, geht wie bisher.
/// </summary>
internal static class Karrenausweichen
{
    /// <summary>So viele Meter ihres eigenen Weges schaut eine Figur voraus.</summary>
    internal const int Sicht = 9;

    /// <summary>So viel Luft (Meter) bleibt seitlich zwischen Wagen und Körper.</summary>
    internal const float Luft = 0.4f;

    /// <summary>So weit (Meter) reicht die seitliche Lage einer Figur samt Körper und Luft höchstens von der Wegmitte weg (Vorauswahl).</summary>
    internal const float Seitlich = 5f;

    /// <summary>Schmalere Lücken (Meter) zwischen zwei Wagen gelten als zu.</summary>
    const float LueckeMindestens = 0.3f;

    /// <summary>Kosinus von 50 Grad: Steht der Wagen schräger zum Weg der Figur, ist es Queren, nicht Ausweichen.</summary>
    const float Laengs = 0.643f;

    /// <summary>Im Notschritt (der Wagen ist früher da, als sie frei wird) höchstens dieser Anteil des Gehtempos zur Seite.</summary>
    internal const float NotAnteil = 0.7f;

    /// <summary>Ein Ort auf dem Weg der Figur und die Richtung nach rechts (Länge 1).</summary>
    internal readonly record struct Probe(float X, float Z, float Rx, float Rz);

    /// <summary>Was ein Wagen belegt: Umrisse und Bahn voraus, dazu ein Kreis darum für die Vorauswahl.</summary>
    internal sealed class Streifen
    {
        internal readonly List<Huelle> Teile = new(18);
        internal float X, Z, Umkreis, Tempo;

        internal void Leeren() => Teile.Clear();

        internal void Umfassen(float x, float z)
        {
            (X, Z, Umkreis) = (x, z, 0f);
            foreach (var r in Teile) Umkreis = Math.Max(Umkreis, Vector2.Distance(new(x, z), new(r.X, r.Z)) + r.HalbU + r.HalbV);
        }
    }

    /// <summary>Wie weit (Meter) die Bahn eines Wagens voraus zählt: so weit, wie er kommt, während die Figur ihre <see cref="Sicht"/> geht; ein stehender 1 m.</summary>
    internal static float Voraus(float wagentempo, float gehtempo) => wagentempo < 0.05f ? 1f : Math.Clamp(Sicht * wagentempo / Math.Max(gehtempo, 0.1f), 1f, 14f);

    /// <param name="Ziel">Seitliche Lage (Meter, rechts der Wegmitte), zu der sie geht.</param>
    /// <param name="Seite">Gewählte Seite (−1 links, 1 rechts, 0 keine).</param>
    /// <param name="Aktiv">Ein Wagen sperrt etwas auf ihrem Weg.</param>
    /// <param name="Not">Er ist früher da, als sie mit normalem Schritt frei wird.</param>
    /// <param name="Links">Von hier bis <paramref name="Rechts"/> ist ihre Lücke frei (Grenzen für das Ausweichen vor anderen Figuren).</param>
    internal readonly record struct Ergebnis(float Ziel, int Seite, bool Aktiv, bool Not, float Links, float Rechts);

    [ThreadStatic] static List<(float Von, float Bis, int Meter, bool Wagen)>? _sperren;

    /// <param name="weg">Orte auf dem Weg der Figur: 1 m zurück, hier, dann jeden Meter voraus.</param>
    /// <param name="wagen">Die Streifen der Wagen in der Nähe.</param>
    /// <param name="spur">Seitliche Lage ohne Ausweichen.</param>
    /// <param name="jetzt">Seitliche Lage jetzt.</param>
    /// <param name="links">Linker Rand, den ihre Mitte erreichen darf (rechts der Wegmitte positiv).</param>
    /// <param name="seite">Die bisher gewählte Seite.</param>
    internal static Ergebnis Rechnen(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float spur, float jetzt, float links, float rechts, int seite, float gehtempo)
    {
        var sperren = _sperren ??= new();
        sperren.Clear();
        for (var w = 0; w < wagen.Count; w++)
        {
            var voraus = Voraus(wagen[w].Tempo, gehtempo);
            var teile = wagen[w].Teile;
            for (var t = 0; t < teile.Count; t++)
            {
                if (t >= 2 && (t - 2) * Stueck >= voraus) break; // die Bahn voraus nur so weit, wie er in der Zeit kommt
                var r = teile[t];
                var weit = (float)(r.HalbU + r.HalbV) + Seitlich;
                for (var k = 0; k < weg.Length; k++)
                {
                    ref readonly var p = ref weg[k];
                    var (dx, dz) = (p.X - r.X, p.Z - r.Z);
                    if (dx * dx + dz * dz > weit * weit) continue; // zu weit weg, um eine Lage auf dem Weg zu sperren
                    if (Math.Abs(p.Rx * r.Uz - p.Rz * r.Ux) < Laengs) continue; // quer
                    if (Quer(p, r, radius) is { } s) sperren.Add((s.Von, s.Bis, k - 1, t < 2));
                }
            }
        }
        if (sperren.Count == 0) return new(spur, 0, false, false, float.MinValue, float.MaxValue);
        (links, rechts) = (Math.Min(Math.Min(links, 0f), jetzt), Math.Max(Math.Max(rechts, 0f), jetzt)); // steht sie schon weiter draußen, darf sie dort bleiben

        // Die Lücke, in der sie steht; ist ihre Lage gesperrt, die nächste links und rechts davon
        var (frei, von, bis) = Luecke(sperren, jetzt, links, rechts);
        if (frei) return new(Math.Clamp(spur, von, bis), seite, true, false, von, bis);
        // von und bis sind hier die Ränder der Sperre
        var (gehtLinks, gehtRechts) = (von >= links, bis <= rechts);
        var neben = false;
        foreach (var s in sperren) neben |= s.Wagen && s.Meter <= 0 && s.Von < jetzt && s.Bis > jetzt;
        var (wegLinks, wegRechts) = (jetzt - von, bis - jetzt);
        // Ein Seitenwechsel nur, wenn die gewählte Seite zugeht, die andere frei ist und der Wagen noch nicht neben ihr ist
        if (gehtLinks != gehtRechts) { if (seite == 0 || !neben) seite = gehtLinks ? -1 : 1; }
        else if (seite == 0) seite = gehtLinks || rechts - bis == von - links ? wegLinks <= wegRechts ? -1 : 1 : rechts - bis > von - links ? 1 : -1; // passt keine: die mit mehr Platz
        var ziel = Math.Clamp(seite < 0 ? von : bis, links, rechts);
        var meter = int.MaxValue;
        foreach (var s in sperren) if (s.Von < jetzt && s.Bis > jetzt) meter = Math.Min(meter, s.Meter);
        var not = Math.Abs(ziel - jetzt) > Math.Max(meter, 0) * MathF.Tan(Passantenspur.AusweichwinkelMax);
        return new(ziel, seite, true, not, ziel, ziel);
    }

    /// <summary>Länge der Stücke, aus denen die Bahn voraus besteht (Meter).</summary>
    internal const float Stueck = 1f;

    // Frei: die Lücke um q. Gesperrt: die Ränder der zusammenhängenden Sperre um q (Lücken unter 0,3 m zählen als zu)
    static (bool Frei, float Von, float Bis) Luecke(List<(float Von, float Bis, int Meter, bool Wagen)> sperren, float q, float links, float rechts)
    {
        var (von, bis) = (q, q);
        for (var geaendert = true; geaendert;)
        {
            geaendert = false;
            foreach (var s in sperren)
                if (s.Von < bis + (bis > von ? LueckeMindestens : 0f) && s.Bis > von - (bis > von ? LueckeMindestens : 0f) && (s.Von < von || s.Bis > bis))
                    (von, bis, geaendert) = (Math.Min(von, s.Von), Math.Max(bis, s.Bis), true);
        }
        if (bis > von) return (false, von, bis);
        (von, bis) = (links, rechts);
        foreach (var s in sperren)
            if (s.Bis <= q) von = Math.Max(von, s.Bis);
            else if (s.Von >= q) bis = Math.Min(bis, s.Von);
        return (true, von, bis);
    }

    // Welche seitlichen Lagen an diesem Ort das Huelle samt Körper und Luft sperrt
    static (float Von, float Bis)? Quer(in Probe p, in Huelle r, float radius)
    {
        var (dx, dz) = (p.X - r.X, p.Z - r.Z);
        var (von, bis) = (float.MinValue, float.MaxValue);
        if (!Schneiden(dx * r.Ux + dz * r.Uz, p.Rx * r.Ux + p.Rz * r.Uz, r.HalbU + radius, ref von, ref bis)
            || !Schneiden(-dx * r.Uz + dz * r.Ux, -p.Rx * r.Uz + p.Rz * r.Ux, r.HalbV + radius + Luft, ref von, ref bis)) return null;
        return bis > von ? (von, bis) : null;
    }

    static bool Schneiden(float ab, float je, float halb, ref float von, ref float bis)
    {
        if (Math.Abs(je) < 1e-4f) return Math.Abs(ab) < halb;
        var (a, b) = ((-halb - ab) / je, (halb - ab) / je);
        if (a > b) (a, b) = (b, a);
        (von, bis) = (Math.Max(von, a), Math.Min(bis, b));
        return bis > von;
    }

    /// <summary>
    /// Der seitliche Schritt eines Bildes: zum Ausweichen so schnell, wie sie schräg gehen kann (<see cref="Passantenspur.SeitSchritt"/>), im Notschritt bis <see cref="NotAnteil"/>
    /// ihres Gehtempos, zurück zur Spur langsam.
    /// </summary>
    internal static float Schritt(float seitlich, float ziel, in Ergebnis e, float gehtempo, float drehwinkel, float sekunden)
    {
        if (!e.Aktiv)
        {
            var zurueck = Passantenausweichen.Zurueck * Math.Max(1f, gehtempo / 1.3f) * sekunden;
            return seitlich + Math.Clamp(ziel - seitlich, -zurueck, zurueck);
        }
        return Passantenspur.SeitSchritt(seitlich, ziel, gehtempo, drehwinkel, sekunden, e.Not ? NotAnteil * gehtempo : Passantenspur.SeitKriechen);
    }
}
