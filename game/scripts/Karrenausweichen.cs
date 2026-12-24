using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Figuren weichen fahrenden und stehenden Wagen aus (Teamleiter, 24.12.2026): nur Rechnung ohne Godot (<c>KarrenausweichenTests</c>), Anschluss in Stadtansicht.Karrenausweichen.cs.
/// Vorher trat jede Figur 1 m nach rechts, sobald die Mitte eines Wagens näher als 4,5 m war. Wagen fahren aber selbst rechts der Wegmitte: Wer in dieselbe Richtung ging, trat so
/// vor den Wagen. Und seitlich schafft eine Figur ohne Rutschen nur etwa 0,27 m je Meter Weg, sie muss also früh anfangen.
///
/// So geht es:
///   • Jeder Wagen belegt einen Streifen: seine beiden Umrisse und die Bahn voraus, 14 m weit (<see cref="Voraus"/>).
///   • Die Figur schaut <see cref="Sicht"/> Meter ihres eigenen Weges voraus und sammelt, welche seitlichen Lagen dort ein Streifen sperrt.
///   • Ist ihre Lage gesperrt, geht sie auf dem kürzesten Weg zur nächsten freien Lage innerhalb der Wegbreite und bleibt bei der gewählten Seite.
///   • Quer durch die Bahn eines fahrenden Wagens geht sie nur, wenn sie drüben ist, ehe er kommt; sonst zur anderen Seite, oder sie bleibt stehen.
///   • Frei, aber die eigene Spur liegt jenseits des Wagens: Sie bleibt auf ihrer Seite, bis er 1 m vorbei ist, statt vor ihm zurückzugehen.
///   • Passt keine Seite, weil es voraus zu eng wird, wartet sie davor an der letzten breiten Stelle; ist es schon hier zu eng, hält sie <see cref="Davor"/> Meter vor dem Streifen.
///   • Quert ihr Weg den eines fahrenden Wagens, hat er Vortritt: Hinüber geht sie nur, wenn sie 1 m weiter ist, ehe er kommt. Um einen stehenden geht sie herum.
///   • Im Streifen selbst hält sie nie an, außer dicht vor einem anderen Wagen. Steht der Wagen länger als <see cref="Geduld"/> Sekunden, geht sie durch.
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

    /// <summary>Zur Seite tritt sie auch gebremst mindestens mit diesem Anteil ihres Gehtempos.</summary>
    const float StehtAnteil = 0.4f;

    /// <summary>Im Notschritt (der Wagen ist früher da, als sie frei wird) höchstens dieser Anteil des Gehtempos zur Seite.</summary>
    internal const float NotAnteil = 0.7f;

    /// <summary>So weit (Meter) vor dem Streifen eines Wagens bleibt sie stehen, wenn sie ihn vorlässt.</summary>
    internal const float Davor = 0.3f;

    /// <summary>So lange (Sekunden bei Spieltempo 1) wartet sie höchstens vor einem stehenden Wagen, dann geht sie durch.</summary>
    internal const float Geduld = 10f;

    /// <summary>In so vielen Sekunden ihres Gehtempos bremst sie vor dem Halt weich ab.</summary>
    const float Bremszeit = 0.8f;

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

    /// <summary>
    /// Wie weit (Meter) die Bahn eines Wagens voraus zählt: fahrend die ganze gerechnete, ein stehender 1 m. Bis 24.12.2026 nur so weit, wie er kam, während die Figur ihre
    /// <see cref="Sicht"/> ging; bei Tempo 4 waren das 4 bis 8 m, und sie sah zu spät, dass er um die Ecke auf ihre Seite kommt.
    /// </summary>
    internal static float Voraus(float wagentempo) => wagentempo < Steht ? 1f : 14f;

    /// <param name="Ziel">Seitliche Lage (Meter, rechts der Wegmitte), zu der sie geht.</param>
    /// <param name="Seite">Gewählte Seite (−1 links, 1 rechts, 0 keine).</param>
    /// <param name="Aktiv">Ein Wagen sperrt etwas auf ihrem Weg.</param>
    /// <param name="Not">Er ist früher da, als sie mit normalem Schritt frei wird.</param>
    /// <param name="Links">Von hier bis <paramref name="Rechts"/> ist ihre Lücke frei (Grenzen für das Ausweichen vor anderen Figuren).</param>
    /// <param name="Halt">So viele Meter darf sie noch gehen, dann muss sie warten (sonst unendlich).</param>
    /// <param name="Steht">Sie wartet nur vor stehenden Wagen.</param>
    internal readonly record struct Ergebnis(float Ziel, int Seite, bool Aktiv, bool Not, float Links, float Rechts, float Halt = float.PositiveInfinity, bool Steht = false)
    {
        /// <summary>Anteil des Gehtempos, mit dem sie weitergeht: vor dem Halt weich weniger.</summary>
        internal float Bremse(float gehtempo) => Halt < 0.04f ? 0f : Math.Min(1f, Halt / (Bremszeit * Math.Max(gehtempo, 0.5f)));
    }

    // Kommt: in so vielen Sekunden ist der Wagen dort
    [ThreadStatic] static List<(float Von, float Bis, int Meter, bool Wagen, float Kommt)>? _sperren;
    // Dasselbe nur an ihrer Stelle für Stücke quer zu ihrem Weg (der Wagen in der Kurve): Sie sperren keine Lage, aber der Schritt zur Seite führte in sie hinein
    [ThreadStatic] static List<(float Von, float Bis, float Kommt)>? _quer;
    [ThreadStatic] static (ulong Quert, bool Faehrt) _gesammelt; // Quert: je Wagen ein Bit, ein Stück von ihm liegt quer zu ihrem Weg

    /// <param name="weg">Orte auf dem Weg der Figur: 1 m zurück, hier, dann jeden Meter voraus.</param>
    /// <param name="wagen">Die Streifen der Wagen in der Nähe.</param>
    /// <param name="spur">Seitliche Lage ohne Ausweichen.</param>
    /// <param name="jetzt">Seitliche Lage jetzt.</param>
    /// <param name="links">Linker Rand, den ihre Mitte erreichen darf (rechts der Wegmitte positiv).</param>
    /// <param name="seite">Die bisher gewählte Seite.</param>
    /// <param name="raum">Die beiden Ränder bis zu jedem Ort (der engste bis dorthin); leer: überall wie <paramref name="links"/> und <paramref name="rechts"/>.</param>
    /// <param name="nochmal">Derselbe Aufruf wie eben, nur mit anderen Rändern und Räumen: Was die Wagen sperren, bleibt und wird nicht neu gesammelt.</param>
    /// <param name="bremse">Anteil ihres Gehtempos, mit dem sie gerade geht (0 = steht): so schnell kommt sie auch zur Seite, mindestens mit <see cref="StehtAnteil"/>.</param>
    internal static Ergebnis Rechnen(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float spur, float jetzt, float links, float rechts, int seite, float gehtempo,
        ReadOnlySpan<(float Links, float Rechts)> raum = default, bool nochmal = false, float bremse = 1f)
    {
        if (!nochmal) Sammeln(weg, wagen, radius);
        var quert = _gesammelt.Quert;
        var e = Laengsfahrt(weg, wagen, radius, spur, jetzt, links, rechts, seite, gehtempo, bremse, raum);
        // Der Schritt zur Seite führte in einen Wagen, der gerade um die Ecke kommt: bleiben, bis er vorbei ist
        if (_quer!.Count > 0 && Math.Abs(e.Ziel - jetzt) > 0.01f && Math.Abs(e.Ziel - jetzt) / Seitwaerts(gehtempo, bremse) >= QuerKommt(jetzt, e.Ziel)) e = e with { Ziel = jetzt, Aktiv = true, Not = false, Links = jetzt, Rechts = jetzt };
        if (quert != 0 && Vortritt(weg, wagen, radius, jetzt, e.Ziel, gehtempo, quert) is var vor && vor < e.Halt) e = e with { Halt = vor, Steht = false };
        // Träfe ein Wagen sie hier, geht sie weiter; nur in einen, der dicht vor ihr ist, läuft sie nicht hinein
        if (!float.IsInfinity(e.Halt) && Trifft(weg[1], wagen, radius, jetzt, 0f)) e = e with { Halt = Koerper(weg, wagen, radius, jetzt) };
        return e;
    }

    // So schnell (Meter je Sekunde) kommt sie höchstens zur Seite
    static float Seitwaerts(float gehtempo, float bremse) => NotAnteil * Math.Max(bremse, StehtAnteil) * Math.Max(gehtempo, 0.1f);

    // In so vielen Sekunden ist auf dem Querweg zwischen a und b ein Wagen, der quer zu ihr fährt
    static float QuerKommt(float a, float b)
    {
        var kommt = float.PositiveInfinity;
        foreach (var t in _quer!) if (t.Von < Math.Max(a, b) && t.Bis > Math.Min(a, b)) kommt = Math.Min(kommt, t.Kommt);
        return kommt;
    }

    // Welche seitlichen Lagen auf ihrem Weg die Wagen sperren (nach _sperren) und welche ihn queren
    static void Sammeln(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius)
    {
        var (sperren, quer) = (_sperren ??= new(), _quer ??= new());
        quer.Clear();
        var (quert, faehrt) = (0UL, false);
        sperren.Clear();
        for (var w = 0; w < wagen.Count; w++)
        {
            var voraus = Voraus(wagen[w].Tempo);
            var teile = wagen[w].Teile;
            for (var t = 0; t < teile.Count; t++)
            {
                if (t >= 2 && (t - 2) * Stueck >= voraus) break; // die Bahn voraus nur so weit, wie er in der Zeit kommt
                var r = teile[t];
                var weit = (float)(r.HalbU + r.HalbV) + Seitlich;
                if (Fern(weg, r, weit)) continue;
                for (var k = 0; k < weg.Length; k++)
                {
                    ref readonly var p = ref weg[k];
                    var (dx, dz) = (p.X - r.X, p.Z - r.Z);
                    if (Math.Abs(dx * r.Ux + dz * r.Uz) > r.HalbU + radius + Seitlich * Math.Abs(p.Rx * r.Ux + p.Rz * r.Uz)) continue; // liegt davor oder dahinter
                    if (dx * dx + dz * dz > weit * weit) continue; // zu weit weg, um eine Lage auf dem Weg zu sperren
                    var kommt = t < 2 ? 0f : (t - 2) * Stueck / Math.Max(wagen[w].Tempo, 0.1f);
                    if (wagen[w].Tempo >= Steht && Math.Abs(p.Rx * r.Uz - p.Rz * r.Ux) < Laengs) // Vortritt; um einen stehenden geht sie herum
                    {
                        quert |= 1UL << (w & 63);
                        if (k == 1 && Quer(p, r, radius, 0f) is { } hier) quer.Add((hier.Von, hier.Bis, kommt));
                        continue;
                    }
                    if (Quer(p, r, radius) is not { } s) continue;
                    sperren.Add((s.Von, s.Bis, k - 1, t < 2, kommt));
                    faehrt |= wagen[w].Tempo >= Steht;
                }
            }
        }
        _gesammelt = (quert, faehrt);
    }

    static Ergebnis Laengsfahrt(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float spur, float jetzt, float links, float rechts, int seite, float gehtempo,
        float bremse, ReadOnlySpan<(float Links, float Rechts)> raum)
    {
        var (sperren, faehrt) = (_sperren!, _gesammelt.Faehrt);
        if (sperren.Count == 0) return new(spur, 0, false, false, float.MinValue, float.MaxValue);
        var steht = !faehrt;
        (links, rechts) = (Math.Min(Math.Min(links, 0f), jetzt), Math.Max(Math.Max(rechts, 0f), jetzt)); // steht sie schon weiter draußen, darf sie dort bleiben

        var bisher = seite;
        // Die Lücke, in der sie steht; ist ihre Lage gesperrt, die nächste links und rechts davon
        var (frei, von, bis) = Luecke(sperren, jetzt, links, rechts);
        if (frei)
        {
            // Ihre Lücke geht voraus zu: davor warten
            var bleibt = float.PositiveInfinity;
            for (var k = 1; k < raum.Length; k++)
                if (Math.Max(von, raum[k].Links) > Math.Min(bis, raum[k].Rechts) + 0.01f) { bleibt = Math.Max(0, k - 2); break; }
            return new(Math.Clamp(spur, von, bis), seite, true, false, von, bis, bleibt, steht);
        }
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
        var halt = float.PositiveInfinity;
        if (faehrt && meter <= 0 && (gehtLinks || gehtRechts))
        {
            // Quer hinüber nur, wenn sie drüben ist, ehe er auf dem Stück ankommt; sonst zur anderen Seite, und reicht auch das nicht, bleibt sie, wo sie ist
            bool Reicht(int s)
            {
                var rand = s < 0 ? von : bis;
                if (Math.Abs(rand - jetzt) <= Luft) return true; // sie steht schon neben ihm und rückt nur nach
                var kommt = QuerKommt(jetzt, rand);
                foreach (var t in sperren) if (t.Meter <= 0 && t.Von < Math.Max(jetzt, rand) && t.Bis > Math.Min(jetzt, rand)) kommt = Math.Min(kommt, t.Kommt);
                return Math.Abs(rand - jetzt) / Seitwaerts(gehtempo, bremse) < kommt;
            }
            if ((seite < 0 ? gehtLinks : gehtRechts) && Reicht(seite)) { }
            else if ((seite < 0 ? gehtRechts : gehtLinks) && Reicht(-seite)) (seite, ziel) = (-seite, seite < 0 ? bis : von);
            else return new(jetzt, bisher, true, false, jetzt, jetzt, 0f, steht);
        }
        if (!gehtLinks && !gehtRechts)
        {
            // Bis wohin ist neben ihm noch Platz? Dort lässt sie ihn vorbei
            for (var k = raum.Length - 1; k >= 1 && float.IsInfinity(halt); k--)
            {
                var (l, r) = (Math.Min(raum[k].Links, jetzt), Math.Max(raum[k].Rechts, jetzt));
                if (von < l && bis > r) continue;
                seite = von < l ? 1 : bis > r ? -1 : seite;
                (ziel, halt) = (seite < 0 ? von : bis, k - 1);
            }
            // Nirgends: vor dem Streifen, oder gleich hier, wenn sie nur im Abstand daneben steht
            if (float.IsInfinity(halt)) halt = meter > 0 ? Math.Max(0f, Rand(weg, wagen, radius, jetzt, meter) - Davor) : 0f;
        }
        var not = Math.Abs(ziel - jetzt) > Math.Max(meter, 0) * MathF.Tan(Passantenspur.AusweichwinkelMax);
        return new(ziel, seite, true, not, ziel, ziel, halt, steht);
    }

    // Kein Ort auf ihrem Weg kommt diesem Stück so nah (der Weg reicht höchstens Sicht Meter von hier)
    static bool Fern(ReadOnlySpan<Probe> weg, in Huelle r, float weit)
    {
        var hier = weg[Math.Min(1, weg.Length - 1)];
        var (dx, dz) = (hier.X - r.X, hier.Z - r.Z);
        return dx * dx + dz * dz > (weit + Sicht) * (weit + Sicht);
    }

    /// <summary>Langsamer (Meter je Sekunde) gilt ein Wagen als stehend.</summary>
    internal const float Steht = 0.05f;

    // Wagen, die ihren Weg queren: Wie weit darf sie gehen?
    static float Vortritt(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float jetzt, float ziel, float gehtempo, ulong quert)
    {
        var halt = float.PositiveInfinity;
        for (var w = 0; w < wagen.Count; w++)
        {
            if (wagen[w].Tempo < Steht || (quert >> (w & 63) & 1) == 0) continue;
            var (voraus, teile) = (Voraus(wagen[w].Tempo), wagen[w].Teile);
            var (hinein, hinaus, kommt) = (int.MaxValue, int.MinValue, float.PositiveInfinity);
            for (var t = 0; t < teile.Count; t++)
            {
                var ab = t < 2 ? 0f : (t - 2) * Stueck;
                if (ab >= voraus && t >= 2) break;
                var r = teile[t];
                var weit = r.HalbU + r.HalbV + Seitlich;
                if (Fern(weg, r, weit)) continue;
                for (var k = 0; k < weg.Length; k++)
                {
                    ref readonly var p = ref weg[k];
                    var (dx, dz) = (p.X - r.X, p.Z - r.Z);
                    if (Math.Abs(dx * r.Ux + dz * r.Uz) > r.HalbU + radius + Seitlich * Math.Abs(p.Rx * r.Ux + p.Rz * r.Uz)) continue; // liegt davor oder dahinter
                    if (dx * dx + dz * dz > weit * weit || Math.Abs(p.Rx * r.Uz - p.Rz * r.Ux) >= Laengs) continue;
                    if (Quer(p, r, radius) is not { } s || s.Von >= Math.Max(jetzt, ziel) || s.Bis <= Math.Min(jetzt, ziel)) continue;
                    (hinein, hinaus, kommt) = (Math.Min(hinein, k - 1), Math.Max(hinaus, k - 1), Math.Min(kommt, ab));
                }
            }
            if (hinein == int.MaxValue) continue;
            if (hinein <= 0 && (hinein < 0 || Trifft(weg[1], wagen, radius, jetzt, 0f, w))) continue; // schon auf seinem Weg: weitergehen
            if ((hinaus + 2) / Math.Max(gehtempo, 0.1f) < kommt / wagen[w].Tempo) continue; // sie ist drüben und 1 m weiter, ehe er kommt
            halt = Math.Min(halt, hinein == 0 ? 0f : Math.Max(0f, Rand(weg, wagen, radius, jetzt, hinein) - Davor));
        }
        return halt;
    }

    // Wo zwischen den Orten meter − 1 (frei) und meter (gesperrt) ein Streifen beginnt
    static float Rand(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float quer, int meter)
    {
        var (a, b) = (weg[meter], weg[meter + 1]);
        var (von, bis) = (0f, 1f);
        for (var i = 0; i < 4; i++)
        {
            var f = (von + bis) / 2;
            var p = new Probe(a.X + (b.X - a.X) * f, a.Z + (b.Z - a.Z) * f, a.Rx + (b.Rx - a.Rx) * f, a.Rz + (b.Rz - a.Rz) * f);
            if (Trifft(p, wagen, radius, quer, Luft)) bis = f; else von = f;
        }
        return meter - 1 + von;
    }

    // Wie weit sie gehen kann, ehe sie an einen anderen Wagen selbst (nicht seine Bahn) stößt als den, der sie hier träfe
    static float Koerper(ReadOnlySpan<Probe> weg, IReadOnlyList<Streifen> wagen, float radius, float quer)
    {
        var halt = float.PositiveInfinity;
        for (var w = 0; w < wagen.Count; w++)
        {
            if (Trifft(weg[1], wagen, radius, quer, 0f, w)) continue;
            for (var k = 1; k < Math.Min(weg.Length, 5) && k - 2 < halt; k++)
                for (var t = 0; t < Math.Min(2, wagen[w].Teile.Count); t++)
                    if (Quer(weg[k], wagen[w].Teile[t], radius) is { } s && s.Von < quer && s.Bis > quer) halt = Math.Min(halt, Math.Max(0f, k - 2));
        }
        return halt;
    }

    // Liegt die seitliche Lage an diesem Ort in einem Streifen (oder in dem des Wagens nur), mit so viel Luft?
    static bool Trifft(in Probe p, IReadOnlyList<Streifen> wagen, float radius, float quer, float luft, int nur = -1)
    {
        for (var w = Math.Max(nur, 0); w < (nur < 0 ? wagen.Count : nur + 1); w++)
        {
            var voraus = Voraus(wagen[w].Tempo);
            for (var t = 0; t < wagen[w].Teile.Count && (t < 2 || (t - 2) * Stueck < voraus); t++)
                if (Quer(p, wagen[w].Teile[t], radius, luft) is { } s && s.Von < quer && s.Bis > quer) return true;
        }
        return false;
    }

    /// <summary>Steckt der Körper an diesem Ort in einem Wagen (Umrisse; mit <paramref name="bahn"/> auch so viele Meter seiner Bahn voraus)?</summary>
    internal static bool ImWagen(IReadOnlyList<Streifen> wagen, float x, float z, float radius, int bahn = 0)
    {
        for (var w = 0; w < wagen.Count; w++)
            for (var t = 0; t < Math.Min(2 + bahn, wagen[w].Teile.Count); t++)
                if (wagen[w].Teile[t].Abstand(x, z) < radius) return true;
        return false;
    }

    /// <summary>Länge der Stücke, aus denen die Bahn voraus besteht (Meter).</summary>
    internal const float Stueck = 1f;

    // Frei: die Lücke um q. Gesperrt: die Ränder der zusammenhängenden Sperre um q (Lücken unter 0,3 m zählen als zu)
    static (bool Frei, float Von, float Bis) Luecke(List<(float Von, float Bis, int Meter, bool Wagen, float Kommt)> sperren, float q, float links, float rechts)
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
    static (float Von, float Bis)? Quer(in Probe p, in Huelle r, float radius, float luft = Luft)
    {
        var (dx, dz) = (p.X - r.X, p.Z - r.Z);
        var (von, bis) = (float.MinValue, float.MaxValue);
        if (!Schneiden(dx * r.Ux + dz * r.Uz, p.Rx * r.Ux + p.Rz * r.Uz, r.HalbU + radius, ref von, ref bis)
            || !Schneiden(-dx * r.Uz + dz * r.Ux, -p.Rx * r.Uz + p.Rz * r.Ux, r.HalbV + radius + luft, ref von, ref bis)) return null;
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
    /// Mit welchem Tempo sie vor einem Wagen zur Seite tritt. Auch wer steht, weil er wartet oder eine andere Figur im Weg ist, macht ihm noch Platz, sonst bliebe er in
    /// der Bahn stehen.
    /// </summary>
    internal static float Seittempo(in Ergebnis e, float wirklich, float gehtempo) => e.Aktiv || !float.IsInfinity(e.Halt) ? Math.Max(wirklich, StehtAnteil * gehtempo) : wirklich;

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
