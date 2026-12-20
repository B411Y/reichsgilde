using V = System.Numerics.Vector2;
using R = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>Freiraum für das ganze Marktgespann. Alle Angaben in der X/Z-Ebene in Metern.</summary>
internal sealed class Karrenfreiraum
{
    internal readonly record struct Pose(V Mitte, float Winkel, float Knick)
    {
        public V Vor => new(MathF.Cos(Winkel), MathF.Sin(Winkel));
        public V Wagen => new(MathF.Cos(Winkel + Knick), MathF.Sin(Winkel + Knick));
    }

    private readonly float _hinten, _vorn, _breite, _zugbreite, _radstand, _kopf;
    private Pose? _bild;
    private V? _ausfahrt;
    private V _heim;
    private bool _inReihe, _setztZurueck, _anfahrt;
    internal Pose? Bild => _bild;
    internal float Laenge => _kopf + _radstand + _hinten;

    internal Karrenfreiraum(Gespannlauf lauf)
    {
        bool gross = lauf.Radstand > 0, hand = lauf.Deichsel < 3;
        _radstand = (float)lauf.Radstand;
        _hinten = hand ? 0.88f : gross ? 1.22f : 1.75f;
        _vorn = hand ? 0.88f : gross ? 2.9f : 1.75f;
        _breite = hand ? 1.6f : gross ? 2.4f : 2.2f;
        _zugbreite = hand ? 0.8f : gross ? 2.4f : 1.2f;
        _kopf = (float)lauf.Deichsel + (hand ? 0.3f : 0.81f);
    }

    private V MitteAbAchse(Pose p) => (p.Vor * _kopf - p.Wagen * (_hinten + _radstand)) / 2;
    internal V Achse(Pose p) => p.Mitte - MitteAbAchse(p);
    internal Pose Soll(Gespannlauf lauf)
    {
        var (qx, qz) = lauf.Wendeversatz();
        var p = new Pose(default, (float)Math.Atan2(lauf.DeichselZ, lauf.DeichselX), (float)lauf.WagenKnick);
        return p with { Mitte = new V((float)(lauf.VorneX + qx), (float)(lauf.VorneZ + qz)) + MitteAbAchse(p) };
    }

    internal (R Wagen, R Zug) Umrisse(Pose p)
    {
        var achse = Achse(p);
        var w = achse + p.Wagen * ((_vorn - _hinten) / 2 - _radstand);
        var z = achse + p.Vor * (_kopf / 2);
        return (new(w.X, w.Y, p.Wagen.X, p.Wagen.Y, (_vorn + _hinten) / 2, _breite / 2),
                new(z.X, z.Y, p.Vor.X, p.Vor.Y, _kopf / 2, _zugbreite / 2));
    }

    // Auf jeder Trennachse ist die verbotene Verschiebung ein Intervall. Nur wo sich
    // alle vier Intervalle überdecken, stoßen die beiden gedrehten Rechtecke zusammen.
    private readonly record struct Sperre(V Mitte, V A, V B, float Au, float Av, float Bu, float Bv)
    {
        public static Sperre Aus(R a, R b)
        {
            var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
            var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);
            const float luft = 0.08f;
            return new(new(b.X - a.X, b.Z - a.Z), new(a.Ux, a.Uz), new(b.Ux, b.Uz),
                a.HalbU + c * b.HalbU + s * b.HalbV + luft, a.HalbV + s * b.HalbU + c * b.HalbV + luft,
                b.HalbU + c * a.HalbU + s * a.HalbV + luft, b.HalbV + s * a.HalbU + c * a.HalbV + luft);
        }

        public bool Trifft(V ort)
        {
            var d = Mitte - ort;
            return Math.Abs(V.Dot(d, A)) < Au && Math.Abs(V.Dot(d, Quer(A))) < Av &&
                   Math.Abs(V.Dot(d, B)) < Bu && Math.Abs(V.Dot(d, Quer(B))) < Bv;
        }

        public float Ende(V richtung)
        {
            float ende = float.PositiveInfinity;
            void Achse(V achse, float halb, V mitte)
            {
                var tempo = V.Dot(richtung, achse);
                if (Math.Abs(tempo) > 1e-6f)
                    ende = Math.Min(ende, (V.Dot(mitte, achse) + MathF.CopySign(halb, tempo)) / tempo);
            }
            Achse(A, Au, Mitte);
            Achse(Quer(A), Av, Mitte);
            Achse(B, Bu, Mitte);
            Achse(Quer(B), Bv, Mitte);
            return ende;
        }
    }

    private static V Quer(V v) => new(-v.Y, v.X);

    // Beide Teile immer zusammen verschieben. Auch die nächste Hauskante und die Stände
    // prüfen, bevor die kürzeste freie Verschiebung übernommen wird.
    private readonly List<Sperre> _sperren = new();
    private bool Frei(ref Pose pose, IReadOnlyList<R> umfeld, float grenze)
    {
        var (wagen, zug) = Umrisse(pose);
        _sperren.Clear();
        bool frei = true;
        for (int i = 0; i < umfeld.Count; i++)
        {
            var b = umfeld[i];
            if (Math.Abs(b.X - pose.Mitte.X) > b.HalbU + b.HalbV + 5.5f + grenze ||
                Math.Abs(b.Z - pose.Mitte.Y) > b.HalbU + b.HalbV + 5.5f + grenze) continue;
            if (b.Abstand(pose.Mitte.X, pose.Mitte.Y) > 5.5f + grenze) continue;
            var w = Sperre.Aus(wagen, b);
            var z = Sperre.Aus(zug, b);
            if (w.Trifft(default) || z.Trifft(default)) frei = false;
            _sperren.Add(w);
            _sperren.Add(z);
        }
        if (frei) return true;
        var best = grenze;
        var versatz = V.Zero;
        foreach (var richtung in Richtungen)
        {
            float d = 0;
            while (d < best)
            {
                var ort = richtung * d;
                float weiter = d;
                foreach (var s in _sperren)
                    if (s.Trifft(ort)) weiter = Math.Max(weiter, s.Ende(richtung) + 0.001f);
                if (weiter <= d) { best = d; versatz = ort; break; }
                d = weiter;
            }
        }
        pose = pose with { Mitte = pose.Mitte + versatz };
        return best < grenze;
    }

    private static readonly V[] Richtungen = Enumerable.Range(0, 32)
        .Select(i => new V(MathF.Cos(i * MathF.Tau / 32), MathF.Sin(i * MathF.Tau / 32))).ToArray();

    private readonly Queue<Pose> _bogen = new();
    private static readonly float[] Seiten = { 0, -1.5f, 1.5f, -3, 3 };
    private static readonly float[] Lenkungen = { 0.68f, 0, -0.68f };
    private static readonly float[] Starr = { 0 };
    private static readonly int[] Drehsinn = { -1, 1 };

    // Vorn zuerst an der Platzmündung suchen. Dahinter gegebenenfalls bis zur
    // nächsten Öffnung zurücksetzen. Die Querstellung ist meist die engste Stelle.
    private IEnumerable<float> Wendestellen(bool hinten)
    {
        if (!hinten)
        {
            float vor = _kopf > 3 ? 5 : 1;
            yield return vor;
            for (int i = 1; i <= 5; i++)
            {
                yield return vor + i;
                yield return vor - i;
            }
        }
        for (int i = 0; i <= 30; i++) yield return -i;
        if (hinten)
            for (int i = 1; i <= 16; i++) yield return i;
    }

    internal void Wenden(IReadOnlyList<R> umfeld, bool hinten)
    {
        _bogen.Clear();
        _inReihe = _setztZurueck = false;
        _anfahrt = true;
        if (_bild is not { } start) return;
        const int n = 36;
        var posen = new List<Pose>();
        foreach (var meter in Wendestellen(hinten))
        foreach (var seitlich in Seiten)
        {
            var mitte = start.Mitte + start.Vor * meter + Quer(start.Vor) * seitlich;
            foreach (int seite in Drehsinn)
            foreach (float lenkung in _radstand > 0 ? Lenkungen : Starr)
            {
                var quer = new Pose(mitte, start.Winkel + seite * (MathF.PI + lenkung) / 2, -seite * lenkung);
                if (!Frei(ref quer, umfeld, 2)) continue;
                posen.Clear();
                var alt = start;
                bool passend = true;
                var anfahrt = (int)MathF.Ceiling(V.Distance(start.Mitte, quer.Mitte) / 0.4f);
                for (int i = -anfahrt + 1; i <= n; i++)
                {
                    float winkel = MathF.PI * Math.Max(i, 0) / n;
                    float knick = -seite * lenkung * MathF.Sin(winkel);
                    var ort = i < 0 ? V.Lerp(start.Mitte, quer.Mitte, 1 + (float)i / anfahrt) : quer.Mitte;
                    if (meter > 0 && i > n * 0.65f) ort = V.Lerp(ort, start.Mitte, (i / (float)n - 0.65f) / 0.35f);
                    var delta = ort - alt.Mitte;
                    if (delta.Length() > 0.45f) ort = alt.Mitte + V.Normalize(delta) * 0.45f;
                    var p = new Pose(ort, start.Winkel + seite * winkel - knick / 2, knick);
                    if (!Frei(ref p, umfeld, 1) || V.Distance(alt.Mitte, p.Mitte) > 0.85f) { passend = false; break; }
                    posen.Add(p);
                    alt = p;
                }
                if (!passend) continue;
                _heim = -start.Vor;
                _setztZurueck = meter < 0;
                _ausfahrt = alt.Mitte;
                foreach (var p in posen) _bogen.Enqueue(p);
                return;
            }
        }
    }

    // Wenn zwei Wagen dieselbe Ausweichstelle brauchen, wartet der folgende,
    // bis der erste sie geräumt hat. Die Kernmeter allein sehen den Bogen nicht.
    internal Pose Weiter(Pose ziel, IReadOnlyList<R> umfeld, float schritt, bool setzen, Karrenfreiraum? voraus = null)
    {
        if (!setzen && _bild is { } hier && voraus?.Bild is { } dort)
        {
            var abstand = (Laenge + voraus.Laenge) / 2 + 0.38f;
            // Kurze Hofzufahrten reichen teils nicht für die ganze Reihe. Erst
            // nach dem Auseinanderfahren kann der Folgende den Abstand halten.
            var platz = V.Distance(hier.Mitte, dort.Mitte) >= abstand + 1.5f * schritt;
            if (_anfahrt && (!platz || V.Dot(hier.Vor, dort.Vor) < 0.9f)) _setztZurueck = false;
            _anfahrt = false;
            if (platz) _inReihe = true;
            if (_inReihe && _setztZurueck && _bogen.Count > 0 && V.Dot(dort.Vor, _heim) < 0.8f) return hier;
            if (_inReihe && !platz)
            {
                // Beim Rückwärtsfahren den vollen Schwenkraum des drehenden Vordermanns freihalten.
                if (_setztZurueck || _bogen.Count == 0) return hier;
                var (a, b) = Umrisse(_bogen.TryPeek(out var naechste) ? naechste : hier);
                var (c, d) = voraus.Umrisse(dort);
                if (Sperre.Aus(a, c).Trifft(default) || Sperre.Aus(a, d).Trifft(default) ||
                    Sperre.Aus(b, c).Trifft(default) || Sperre.Aus(b, d).Trifft(default)) return hier;
            }
        }
        if (setzen || _bild is not { } alt)
        {
            _bogen.Clear();
            _ausfahrt = null;
            if (!Frei(ref ziel, umfeld, 16)) Frei(ref ziel, umfeld, 32);
            _bild = ziel;
            return ziel;
        }
        if (schritt <= 0) return alt;
        // Zwischen den geprüften Stellungen in Wegschritten fahren. Ein Zwischenbild
        // darf keine Ecke schneiden, selbst wenn beide Endstellungen frei sind.
        if (_bogen.TryPeek(out var punkt))
        {
            float t = Math.Min(1, schritt / Math.Max(0.001f, Math.Max(V.Distance(alt.Mitte, punkt.Mitte) / 1.5f, Math.Abs(alt.Winkel - punkt.Winkel) * 3)));
            var p = new Pose(V.Lerp(alt.Mitte, punkt.Mitte, t), alt.Winkel + (punkt.Winkel - alt.Winkel) * t, alt.Knick + (punkt.Knick - alt.Knick) * t);
            if (t == 1 || !Frei(ref p, umfeld, 0.12f) || (V.DistanceSquared(alt.Mitte, p.Mitte) < 1e-8f && Math.Abs(alt.Winkel - p.Winkel) < 0.0001f))
            {
                p = _bogen.Dequeue();
            }
            _bild = p;
            return p;
        }
        // Nach dem Zurücksetzen den Zug aufholen lassen, statt erneut Richtung Markt zu fahren.
        if (_ausfahrt is { } ausfahrt && V.Dot(ziel.Mitte - ausfahrt, _heim) < 0) return alt;
        _ausfahrt = null;
        var weg = ziel.Mitte - alt.Mitte;
        var ds = schritt * 2;
        if (weg.Length() > ds) weg = V.Normalize(weg) * ds;
        var dreh = Math.Clamp(MathF.IEEERemainder(ziel.Winkel - alt.Winkel, MathF.Tau), -schritt / 2, schritt / 2);
        var knick = Math.Clamp(ziel.Knick - alt.Knick, -schritt / 2, schritt / 2);
        var best = float.PositiveInfinity;
        var ergebnis = alt;
        for (int i = 0; i < 5; i++)
        {
            var p = new Pose(alt.Mitte + weg, alt.Winkel + (i switch { 0 => dreh, 1 => 0, 2 => -dreh, 3 => schritt / 3, _ => -schritt / 3 }),
                alt.Knick + (i == 0 ? knick : Math.Clamp(-alt.Knick, -schritt / 2, schritt / 2)));
            if (!Frei(ref p, umfeld, ds * 1.5f)) continue;
            var fehler = V.Distance(p.Mitte, ziel.Mitte) + 1.5f * Math.Abs(MathF.IEEERemainder(ziel.Winkel - p.Winkel, MathF.Tau)) + Math.Abs(ziel.Knick - p.Knick);
            if (fehler < best) { best = fehler; ergebnis = p; }
            if (i == 0 && V.DistanceSquared(p.Mitte, alt.Mitte + weg) < 1e-8f) break;
        }
        _bild = ergebnis;
        return ergebnis;
    }
}