using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Wer am Markt oder in der Gasse steht und dem ein Wagen nach seiner Vorausrechnung zu nahe käme, tritt mit Schritten beiseite und danach an seinen Platz zurück
/// (Darstellung, 25.12.2026, ohne Godot, <c>KarrenbeiseiteTests</c>). Quer zur Fahrt zur näheren Seite, bis ringsum <see cref="Luft"/> frei sind; schräg oder längs nur,
/// wenn quer nichts frei ist oder es <see cref="Umweg"/> spart. Eine Gesprächsgruppe macht denselben Schritt, reicht der bis <see cref="Gemeinsam"/>, sonst teilt sie sich.
/// </summary>
internal static class Karrenbeiseite
{
    /// <summary>Betroffen ist, wem ein Wagen näher als so viel (Meter) käme; am Ziel ist ringsum so viel Luft; so viel Abstand bleibt zwischen zwei Körpern.</summary>
    internal const float Nah = 0.05f, Luft = 0.15f, Abstand = 0.02f;

    /// <summary>Weitester Schritt; so viel muss schräg oder längs gegenüber quer sparen; bis zu so weit macht eine Gruppe denselben Schritt (Meter).</summary>
    internal const float Weitest = 3f, Umweg = 0.3f, Gemeinsam = 1.5f;

    /// <summary>Drehen (Sekunden), Gehtempo beim Beiseitetreten (Meter je Sekunde bei Spieltempo 1) und Reserve (Sekunden bei Spieltempo 1).</summary>
    internal const float Drehen = 0.3f, Gehtempo = 0.91f, Reserve = 1.5f;

    /// <summary>Ein Stück eines Wagens (Kasten oder Zug) und in wie vielen Sekunden er dort ist.</summary>
    internal readonly record struct Stueck(Huelle Form, float Zeit);

    /// <summary>Was eine Stehende sich merkt: wie weit (Meter, x/z) sie neben ihrem Platz steht und wohin sie tritt, ob sie dabei Schritte macht, ob sie nirgends Platz fand.</summary>
    internal sealed class Steher
    {
        internal Vector2 Versatz, Ziel;
        internal bool Tritt, OhnePlatz;
        internal bool Verschoben => Versatz != default || Ziel != default;
        internal void Zuruecksetzen() => (Versatz, Ziel, Tritt, OhnePlatz) = (default, default, false, false);
    }

    static readonly float[] Richtungen = [0f, 45f, -45f, 90f];

    [ThreadStatic] static List<(float Von, float Bis, int Meter, bool Wagen)>? _sperren;

    /// <summary>
    /// Ein Wagen für die Stehenden: Kasten und Zug, wo er jetzt ist, und, wenn vorausgerechnet, an jeder Lage mit ihrer Zeit. Wartet er noch verborgen am Start, erscheint er
    /// dort in <paramref name="jetzt"/> Sekunden.
    /// </summary>
    internal static void Sammeln(List<Stueck> aus, in Huelle kasten, in Huelle zug, Karrenvorlauf? vorlauf, float jetzt = 0f)
    {
        aus.Add(new(kasten, jetzt));
        aus.Add(new(zug, jetzt));
        for (var i = 0; i < (vorlauf?.Zahl ?? 0); i++)
        {
            aus.Add(new(vorlauf!.Kasten(i), vorlauf.Zeit(i)));
            aus.Add(new(vorlauf.Zug(i), vorlauf.Zeit(i)));
        }
    }

    /// <summary>
    /// Führe ein verborgener Wagen jetzt los, träfe er sie in den nächsten <paramref name="sekunden"/>? Am Anfang mit <paramref name="kasten"/> und <paramref name="zug"/> am Start, danach
    /// dort, wo er nach seiner Vorausrechnung ist; <paramref name="wo"/> sagt, wo sie nach so vielen Sekunden ist.
    /// </summary>
    internal static bool Trifft(in Huelle kasten, in Huelle zug, Karrenvorlauf? fahrt, Func<float, Vector2> wo, float radius, float sekunden)
    {
        var i = 0;
        for (var t = 0f; t <= sekunden; t += 0.25f)
        {
            var (k, z) = (kasten, zug);
            if (t > 0f && fahrt is { Zahl: > 1 })
            {
                while (i < fahrt.Zahl - 1 && fahrt.Zeit(i) < t) i++;
                (k, z) = (fahrt.Kasten(i), fahrt.Zug(i));
            }
            var o = wo(t);
            if (k.Abstand(o.X, o.Y) < radius || z.Abstand(o.X, o.Y) < radius) return true;
        }
        return false;
    }

    /// <summary>
    /// Wo jemand in <paramref name="t"/> Sekunden ist, der mit <paramref name="tempo"/> Metern je Sekunde seinen Weg weitergeht: so weit neben der Mittellinie wie jetzt, auf den letzten
    /// 1,5 m genau auf sein Ende zu (<see cref="Passantenspur.Platz"/>), dort bleibt er stehen. Geradeaus gerechnet fehlte der Bogen kurz vor dem Ziel.
    /// </summary>
    internal static Vector2 Voraus(Passantenspur.IMittellinie weg, float laenge, float strecke, Vector2 ort, float tempo, float t)
    {
        var s = Math.Min(strecke + tempo * t, laenge);
        var (von, nach) = (weg.Bei(strecke), weg.Bei(s));
        var rest = Math.Min(1.5f, laenge - strecke);
        var neben = rest > 0.01f ? Math.Min(1f, (laenge - s) / rest) : 1f;
        return new(nach.X + (ort.X - von.X) * neben, nach.Z + (ort.Y - von.Z) * neben);
    }

    /// <summary>In so vielen Sekunden kommt ein Wagen ihr an <paramref name="ort"/> näher als <paramref name="luft"/>; unendlich: gar nicht.</summary>
    internal static float Kommt(IReadOnlyList<Stueck> wagen, Vector2 ort, float radius, float luft = Nah)
    {
        var zeit = float.PositiveInfinity;
        for (var i = 0; i < wagen.Count; i++)
            if (wagen[i].Zeit < zeit && wagen[i].Form.Abstand(ort.X, ort.Y) < radius + luft) zeit = wagen[i].Zeit;
        return zeit;
    }

    /// <summary>So spät wie möglich: Muss sie jetzt los? Drehen, der Weg und die Reserve, beides so viel schneller wie das Spiel läuft.</summary>
    internal static bool Faellig(float zeit, float weg, float spiel) => zeit <= Drehen + (weg / Gehtempo + Reserve) / Math.Max(spiel, 0.1f);

    /// <summary>
    /// Der Versatz, mit dem alle <paramref name="leute"/> (eine allein oder eine Gruppe mit gemeinsamem Schritt) frei stehen: null, wenn nirgends; (0, 0), wenn keine von ihnen
    /// weichen muss. <paramref name="andere"/>: Leute, zu denen Abstand bleibt; <paramref name="frei"/>: führt der Schritt von – nach an keinem Stand und keiner Wand vorbei hinein?
    /// </summary>
    internal static Vector2? Ausweg(IReadOnlyList<(Vector2 Ort, float Radius)> leute, IReadOnlyList<Stueck> wagen, IReadOnlyList<(Vector2 Ort, float Radius)> andere,
        Func<Vector2, Vector2, float, bool> frei)
    {
        if (leute.Count == 0) return Vector2.Zero;
        var quer = Quer(wagen, leute[0].Ort);
        Vector2? beste = null;
        foreach (var grad in Richtungen)
        {
            var (s, c) = MathF.SinCos(grad * MathF.PI / 180f);
            var r = new Vector2(quer.X * c - quer.Y * s, quer.X * s + quer.Y * c);
            var sperren = _sperren ??= new();
            sperren.Clear();
            foreach (var (o, radius) in leute)
            {
                var p = new Karrenausweichen.Probe(o.X, o.Y, r.X, r.Y);
                for (var i = 0; i < wagen.Count; i++)
                    if (Karrenausweichen.Quer(p, wagen[i].Form, radius + Luft, 0f) is { } q) sperren.Add((q.Von, q.Bis, 0, false));
                for (var i = 0; i < andere.Count; i++)
                {
                    var (ort, anderer) = andere[i];
                    var d = ort - o;
                    var (laengs, seit, noetig) = (Vector2.Dot(d, r), Math.Abs(d.X * r.Y - d.Y * r.X), radius + anderer + Abstand);
                    if (seit >= noetig) continue;
                    var halb = MathF.Sqrt(noetig * noetig - seit * seit);
                    sperren.Add((laengs - halb, laengs + halb, 0, false));
                }
            }
            var (offen, von, bis) = Karrenausweichen.Luecke(sperren, 0f, -Weitest, Weitest);
            if (offen) return Vector2.Zero; // niemand steht in einer Sperre
            var (nah, fern) = Math.Abs(von) <= Math.Abs(bis) ? (von, bis) : (bis, von);
            if (Geht(nah)) beste = r * nah;
            else if (Geht(fern)) beste = r * fern;

            // Kürzer als der bisher beste Schritt (schräg und längs nur, wenn sie so viel sparen), und jede kommt hin
            bool Geht(float d)
            {
                if (Math.Abs(d) > Weitest || beste is { } b && Math.Abs(d) >= b.Length() - Umweg) return false;
                foreach (var (o, radius) in leute)
                    if (!frei(o, o + r * d, radius)) return false;
                return true;
            }
        }
        return beste;
    }

    /// <summary>
    /// Wohin die <paramref name="leute"/> einer Gesprächsgruppe treten (je ein Versatz; null: bleibt, weil nirgends Platz ist): Reicht ein gemeinsamer Schritt bis
    /// <see cref="Gemeinsam"/>, macht ihn jede; sonst jede für sich zur näheren Seite, wer am wenigsten weit muss zuerst, mit Abstand zu den schon gewählten Plätzen.
    /// </summary>
    internal static Vector2?[] Gruppe(IReadOnlyList<(Vector2 Ort, float Radius)> leute, IReadOnlyList<Stueck> wagen, IReadOnlyList<(Vector2 Ort, float Radius)> andere,
        Func<Vector2, Vector2, float, bool> frei)
    {
        var aus = new Vector2?[leute.Count];
        if (Ausweg(leute, wagen, andere, frei) is { } v && v.Length() <= Gemeinsam)
        {
            Array.Fill(aus, v);
            return aus;
        }
        var besetzt = new List<(Vector2 Ort, float Radius)>(andere);
        var reihe = Enumerable.Range(0, leute.Count).OrderByDescending(i => Frei(leute[i]));
        foreach (var i in reihe)
        {
            var (ort, radius) = leute[i];
            aus[i] = Kommt(wagen, ort, radius) == float.PositiveInfinity ? Vector2.Zero : Ausweg([leute[i]], wagen, besetzt, frei);
            besetzt.Add((ort + (aus[i] ?? Vector2.Zero), radius));
        }
        return aus;

        float Frei((Vector2 Ort, float Radius) wer)
        {
            var naechstes = float.MaxValue;
            for (var i = 0; i < wagen.Count; i++) naechstes = Math.Min(naechstes, wagen[i].Form.Abstand(wer.Ort.X, wer.Ort.Y));
            return naechstes - wer.Radius;
        }
    }

    /// <summary>
    /// Wohin sie jetzt tritt (setzt <see cref="Steher.Ziel"/>, bei einer Gesprächsgruppe das aller): Bedroht ein Wagen ihr Ziel und wird es Zeit, ein freier Platz neben ihrem;
    /// zurück, sobald ihr Platz in der ganzen Vorausrechnung wieder <see cref="Luft"/> hat und der Weg dorthin frei ist (mit gemeinsamem Schritt erst, wenn das für alle gilt).
    /// </summary>
    /// <param name="gruppe">Sie selbst (an Stelle <paramref name="ich"/>) und, im Gespräch, die anderen: Merker, Platz und Körper.</param>
    /// <param name="andere">Die übrigen Stehenden mit ihren Plätzen (erst bei Bedarf gesammelt).</param>
    /// <param name="sofort">Sie erscheint erst (Rand des Bildes, Kamerasprung): Das Ziel gilt gleich.</param>
    /// <param name="vollstaendig">Die Vorausrechnungen der Wagen sind fertig: Nur dann ist „frei“ wahr.</param>
    internal static void Entscheiden(IReadOnlyList<(Steher Wer, Vector2 Platz, float Radius)> gruppe, int ich, IReadOnlyList<Stueck> wagen,
        Func<IReadOnlyList<(Vector2 Ort, float Radius)>> andere, Func<Vector2, Vector2, float, bool> frei, float spiel, bool sofort, bool vollstaendig)
    {
        var (wer, platz, radius) = gruppe[ich];
        var kommt = Kommt(wagen, platz + wer.Ziel, radius);
        if (!Faellig(kommt, Weitest, spiel))
        {
            if (wer.Ziel == default || !vollstaendig) return;
            var ziel = wer.Ziel;
            foreach (var (g, p, r) in gruppe)
                if (g.Ziel == ziel && (!float.IsPositiveInfinity(Kommt(wagen, p, r, Luft)) || !Rueckweg(wagen, p + g.Versatz, p, r, spiel))) return;
            wer.Ziel = default;
            return;
        }
        var ziele = gruppe.Count > 1 ? Gruppe([.. gruppe.Select(g => (g.Platz, g.Radius))], wagen, andere(), frei) : [Ausweg([(platz, radius)], wagen, andere(), frei)];
        if (ziele[ich] is not { } neu) { wer.OhnePlatz = true; return; }
        wer.OhnePlatz = false;
        if (!sofort && !Faellig(kommt, (neu - wer.Versatz).Length(), spiel)) return;
        for (var i = 0; i < gruppe.Count; i++)
            if (ziele[i] is { } z) gruppe[i].Wer.Ziel = z;
    }

    /// <summary>
    /// Ein Bild ihres Schritts zum Ziel: erst drehen, dann gehen (Schritt mal Kosinus des Restwinkels), <see cref="Gehtempo"/> mal Spieltempo. Gibt ihre Blickrichtung zurück
    /// (wie Godot: atan2(x, z)); <see cref="Steher.Tritt"/> sagt, ob sie Schritte macht. <paramref name="sofort"/>: Sie steht gleich am Ziel.
    /// </summary>
    internal static float Gehen(Steher s, float blick, float sekunden, float spiel, bool sofort)
    {
        var weg = s.Ziel - s.Versatz;
        var lang = weg.Length();
        if (sofort || lang < 0.005f) { (s.Versatz, s.Tritt) = (s.Ziel, false); return blick; }
        var zu = MathF.Atan2(weg.X, weg.Y);
        var rest = MathF.IEEERemainder(zu - blick, MathF.Tau);
        var neu = blick + rest * Math.Min(1f, 8f * sekunden);
        var schritt = Gehtempo * spiel * sekunden * Math.Max(0f, MathF.Cos(zu - neu));
        (s.Versatz, s.Tritt) = (s.Versatz + weg * (Math.Min(schritt, lang) / lang), true);
        return neu;
    }

    // Kommt sie auf geradem Weg an ihren Platz zurück, ohne dass dort, solange sie unterwegs ist, ein Wagen ist? Der Platz kann frei sein, während der Kasten noch zwischen ihr und ihm ausschwenkt
    static bool Rueckweg(IReadOnlyList<Stueck> wagen, Vector2 von, Vector2 platz, float radius, float spiel)
    {
        var weg = platz - von;
        var laenge = weg.Length();
        var schritte = Math.Max(1, (int)MathF.Ceiling(laenge / 0.2f));
        for (var i = 1; i <= schritte; i++)
            if (Faellig(Kommt(wagen, von + weg * ((float)i / schritte), radius), laenge, spiel)) return false;
        return true;
    }

    // Quer zur Fahrt des Wagenstücks, das ihr am nächsten kommt (nach rechts, Länge 1)
    static Vector2 Quer(IReadOnlyList<Stueck> wagen, Vector2 ort)
    {
        var (best, quer) = (float.MaxValue, new Vector2(1f, 0f));
        for (var i = 0; i < wagen.Count; i++)
            if (wagen[i].Form.Abstand(ort.X, ort.Y) is var d && d < best) (best, quer) = (d, new(-wagen[i].Form.Uz, wagen[i].Form.Ux));
        return quer;
    }
}
