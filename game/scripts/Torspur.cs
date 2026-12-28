using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck; // „Rechteck“ ist im Spielprojekt schon vergeben (TooltipLage.cs)

namespace Reichsgilde;

/// <summary>
/// Wie eine Karrenart auf ihrem Weg durch die Stadttore fährt (Darstellung, ohne Godot). Die Durchfahrt ist für zwei Spuren zu schmal, und an vielen Toren knickt der Weg mitten im Bogen.
/// Der Wagen wechselt darum vor der Torburg weich auf die Mitte der Durchfahrt, fährt gerade hindurch und biegt erst dahinter auf seine Spur zurück. Auf diesem Stück
/// (<see cref="Linie"/>) läuft der vordere Drehpunkt auf der Linie und das Zugtier so weit voraus, dass die Deichsel sie berührt: So holt das Gespann in einer Ecke vor dem Tor aus und
/// steht gerade, wenn es in den Bogen kommt. Vor und hinter dem Tor fährt jeder etwas weiter rechts (<see cref="Rand"/>), dort wartet der Gegenverkehr (<see cref="Platzvorfahrt{T}"/>).
/// Gerechnet einmal je Weg; der Weg selbst bleibt, wie er ist.
/// </summary>
internal sealed class Torspur
{
    /// <summary>So weit (Meter) neben der Wegmitte fahren und warten sie vor dem Tor: Zwei Große (2,4 m breit) kommen so aneinander vorbei. Steht dort etwas, gilt <see cref="Schmal"/>.</summary>
    internal const float Rand = 1.35f, Schmal = 0.9f;
    /// <summary>So viele Meter lang gilt das vor und hinter dem Tor (der längste Wagen und Luft), und auf so vielen Metern wechselt der Wagen dorthin.</summary>
    const float Warteraum = 11f, Wechsel = 7f;
    /// <summary>Auf so vielen Metern gleitet der Zugpunkt von der Spur auf die Linie und zurück.</summary>
    const float Uebergang = 5f;
    /// <summary>So viele Meter hinter dem Bogen ist auch das Heck wieder auf der Spur; so weit reicht die Vorfahrt.</summary>
    const float Nachlauf = 5f;
    /// <summary>So nah (Meter) an der Mitte eines Marktplatzes gilt dessen Spur (<see cref="Platzspur"/>) ohne <see cref="Rand"/>, und auf so vielen Metern davor wechselt er dorthin.</summary>
    const float Markt = 15f, Marktwechsel = 5f;
    /// <summary>So viele Meter des Weges vor und hinter dem Tor gehören zur Rechnung.</summary>
    const float Umgebung = 65f;
    /// <summary>Abstand (Meter) der Punkte einer Linie, und Schritt der Probefahrt.</summary>
    const float Raster = 0.1f, Probeschritt = 0.2f;
    /// <summary>So nah (Meter) am Tor fährt jeder auf der Linie.</summary>
    const float AmTor = 20f;
    /// <summary>So viel Luft (Meter) genügt. Das Tier darf dabei so viel Grad neben seiner Laufrichtung blicken, mehr nur, wenn es das bisher auch tat.</summary>
    internal const float Frei = Platzspur.Frei, Blick = 10f;

    /// <summary>
    /// Ein Bogen auf einer Seite des Tors, von ihm weg gelesen. Führt der Weg geradeaus weiter: noch <paramref name="Gerade"/> Meter auf der Mitte der Durchfahrt, dann in
    /// <paramref name="Zurueck"/> Metern auf die Spur. Liegt dicht davor eine Straßenecke: Er holt um sie <paramref name="Weit"/> Meter jenseits der Straßenmitte aus.
    /// <paramref name="Rund"/>: Auf so vielen Metern sind die Ecken gerundet.
    /// </summary>
    internal readonly record struct Bogen(float Weit, float Gerade, float Zurueck, float Rund);

    /// <summary>Die Bögen, die der Reihe nach probiert werden: der kürzeste zuerst. Ausgesucht aus 84 an allen Toren der vier Karten; mit diesen kommt jede Karrenart so gut durch wie mit allen.</summary>
    static readonly Bogen[] Boegen =
        [new(0, 0, 5, 4), new(0, 7, 5, 4), new(1.25f, 0, 9, 7), new(0.6f, 0, 9, 10), new(0, 7, 9, 4), new(0, 4, 12, 7), new(1.25f, 3, 9, 10), new(2, 0, 9, 10), new(0, 7, 14, 7), new(2, 3, 9, 10), new(0, 7, 14, 13), new(0, 0, 20, 10), new(2, 7, 20, 10), new(2, 7, 20, 4), new(0, 12, 20, 13)];

    /// <summary>Welche Bögen an einem Tor zuletzt die besten waren, je Karrenart und Richtung: Der nächste Weg probiert sie zuerst.</summary>
    internal sealed class Merker
    {
        internal readonly Dictionary<(Vector2 Tor, string Typ, bool Feldwaerts, bool Hin), List<(Bogen Ein, Bogen Aus, float Wert)>> Bekannt = new();
    }

    /// <summary>
    /// Die Linie des vorderen Drehpunkts in Fahrtrichtung bis zur Mitte des Tors (<c>vor</c>) und danach (<c>nach</c>), alle <see cref="Raster"/> Meter. Anfang, Tor und Ende stehen in
    /// gefahrenen Metern des Wegs. Die Linie ist etwas länger oder kürzer als der Weg, der Wagen fährt sie in derselben Zeit; dabei läuft das Zugtier gleichmäßig, auch wo es in der Ecke außen
    /// herum muss.
    /// </summary>
    sealed class Linie
    {
        public float Von { get; }
        public float Bis { get; }
        readonly List<Vector2> _punkte;
        readonly float[] _gelaufen;
        readonly float _deichsel, _tor;
        readonly int _mitte;

        public Linie(List<Vector2> vor, List<Vector2> nach, float tor, float von, float bis, float deichsel)
        {
            (Von, Bis, _tor, _deichsel, _mitte, _punkte) = (von, bis, tor, deichsel, vor.Count - 1, [.. vor, .. nach.Skip(1)]);
            _gelaufen = new float[_punkte.Count];
            var alt = Zug(0f);
            for (var i = 1; i < _gelaufen.Length; i++)
            {
                var neu = Zug(i * Raster);
                _gelaufen[i] = _gelaufen[i - 1] + Math.Max(0.2f * Raster, Vector2.Distance(alt, neu));
                alt = neu;
            }
        }

        Vector2 Ort(float s)
        {
            s = Math.Clamp(s / Raster, 0f, _punkte.Count - 1.001f);
            return Vector2.Lerp(_punkte[(int)s], _punkte[(int)s + 1], s - (int)s);
        }

        Vector2 Zug(float s)
        {
            s = Math.Clamp(s, 0.2f, (_punkte.Count - 1) * Raster - 0.2f);
            return Ort(s) + Vector2.Normalize(Ort(s + 0.15f) - Ort(s - 0.15f)) * _deichsel;
        }

        /// <summary>Zugpunkt und die Richtung, in die er geht.</summary>
        public (Vector2 Zug, Vector2 Kurs) Bei(float gefahren)
        {
            var (mitte, ende) = (_gelaufen[_mitte], _gelaufen[^1]);
            var lauf = gefahren <= _tor ? (gefahren - Von) / (_tor - Von) * mitte : mitte + (gefahren - _tor) / (Bis - _tor) * (ende - mitte);
            var i = Array.BinarySearch(_gelaufen, lauf);
            if (i < 0) i = Math.Clamp(~i, 1, _gelaufen.Length - 1);
            var s = i == 0 ? 0f : (i - 1 + (lauf - _gelaufen[i - 1]) / (_gelaufen[i] - _gelaufen[i - 1])) * Raster;
            s = Math.Clamp(s, 0.3f, (_punkte.Count - 1) * Raster - 0.3f);
            return (Zug(s), Vector2.Normalize(Zug(s + 0.1f) - Zug(s - 0.1f)));
        }
    }

    // Ein Tor auf diesem Weg: das Wegstück darum, wo es im ganzen Weg beginnt, wo darauf das Tor steht, und die Spur davor und dahinter (Meter)
    sealed class Durchfahrt
    {
        public required Stadttor Tor { get; init; }
        public required Vector2[] Weg { get; init; }
        public required float Laenge { get; init; }
        public required float Ab { get; init; }
        public required float Bei { get; init; }
        public Wegbogen.Umgebung Sperren = null!;
        public Linie Hin = null!, Heim = null!;
        public float Seite, Von, Bis;
        public readonly Dictionary<(bool Hin, float Seite), (Vector2 Zug, Vector2 Kurs)[]> Spuren = new();
    }

    public string Typ { get; }
    /// <summary>Wo auf dem Weg nur einer fahren kann, für die Vorfahrt; für alle Karrenarten dasselbe Stück. Null, wenn der Weg durch kein Tor führt.</summary>
    public Platzspur? Vorfahrt { get; private set; }
    /// <summary>So viele Probefahrten hat die Rechnung gebraucht (für die Messung).</summary>
    internal int Proben { get; private set; }

    readonly Vector2[] _weg;
    readonly float _laenge, _spur, _deichsel;
    readonly List<Vector2> _maerkte;
    readonly List<Durchfahrt> _tore = new();

    /// <param name="sperren">Was sonst um die Tore steht (Häuser, Mauer, Bäume), ohne die Torburgen; was der Wagen schon auf seiner gewohnten Spur streift, zählt nicht.</param>
    /// <returns>Die Torspur jeder Karrenart: Sie brauchen verschieden viel Platz, warten müssen sie voreinander an derselben Stelle.</returns>
    public static Dictionary<string, Torspur> Fuer(Vector2[] weg, float laenge, float spur, IReadOnlyList<Stadttor> tore, IReadOnlyList<Huelle> sperren, IReadOnlyList<Vector2> maerkte, Merker? merker = null) =>
        Wegbogen.Zuletzt(FuerSchritte(weg, laenge, spur, tore, sperren, maerkte, merker));

    /// <summary>Wie <see cref="Fuer"/>, in Schritten (null) von wenigen Millisekunden.</summary>
    public static IEnumerable<Dictionary<string, Torspur>?> FuerSchritte(Vector2[] weg, float laenge, float spur, IReadOnlyList<Stadttor> tore, IReadOnlyList<Huelle> sperren, IReadOnlyList<Vector2> maerkte, Merker? merker = null)
    {
        var stuecke = new Dictionary<Stadttor, Vector2[]>();
        var alle = Karrenblende.Typen.ToDictionary(t => t, t => new Torspur(t, weg, laenge, spur, tore, sperren, maerkte, stuecke));
        foreach (var t in alle.Values)
            foreach (var d in t._tore)
                foreach (var _ in t.Rechnen(d, merker)) yield return null;
        var strecken = new List<(float Von, float Bis)>();
        for (var i = 0; i < alle[Karrenblende.Typen[0]]._tore.Count; i++)
        {
            var ab = alle[Karrenblende.Typen[0]]._tore[i].Ab;
            var von = Wartelinie(weg, laenge, maerkte, ab + alle.Values.Min(t => t._tore[i].Von), -1f);
            var bis = Wartelinie(weg, laenge, maerkte, ab + alle.Values.Max(t => t._tore[i].Bis), 1f);
            foreach (var t in alle.Values) (t._tore[i].Von, t._tore[i].Bis) = (von - ab, bis - ab);
            strecken.Add((von, bis));
        }
        strecken.Sort();
        // Zwei Tore dicht hintereinander: Dazwischen ist kein Platz zum Warten
        for (var i = strecken.Count - 1; i > 0; i--)
            if (strecken[i].Von - strecken[i - 1].Bis < 2 * Warteraum) { strecken[i - 1] = (strecken[i - 1].Von, Math.Max(strecken[i - 1].Bis, strecken[i].Bis)); strecken.RemoveAt(i); }
        if (strecken.Count > 0) foreach (var t in alle.Values) t.Vorfahrt = new(t.Typ, weg, laenge, strecken);
        yield return alle;
    }

    // Wo der Gegenverkehr wartet, vom Tor aus frühestens bei dieser Stelle: auf einem geraden Stück, denn in einer Kurve kommt keiner an ihm vorbei, und nicht auf einem Marktplatz oder
    // zwischen Tor und Markt, dort versperrte er den Platz. Reicht der Weg nicht so weit, ist er bis zu seinem Ende versperrt: Wer dort losfahren will, wartet noch verborgen
    static float Wartelinie(Vector2[] weg, float laenge, IReadOnlyList<Vector2> maerkte, float stelle, float vor)
    {
        const float Heck = 7f, Hoechstens = 60f, Gerade = 0.94f; // Kosinus von 20 Grad
        var gesucht = stelle;
        for (; Math.Abs(gesucht - stelle) <= Hoechstens; gesucht += vor)
        {
            var (kurs, frei) = (Kurs(gesucht), true);
            for (var m = -Heck; m <= Warteraum + Heck && frei; m += 1f)
            {
                var hier = gesucht + vor * m;
                if (m >= 0f && (hier <= 0f || hier >= laenge)) return Math.Clamp(hier, 0f, laenge);
                frei = Vector2.Dot(kurs, Kurs(hier)) > Gerade && (m < 0f || m > Warteraum || maerkte.All(p => Vector2.Distance(p, Ort(hier)) >= Markt));
            }
            if (frei) return gesucht;
        }
        return stelle;
        Vector2 Ort(float m) => Karrenblende.Verlaengert(weg, m, laenge);
        Vector2 Kurs(float m) => Vector2.Normalize(Ort(m + 0.5f) - Ort(m - 0.5f) + new Vector2(1e-6f, 0f));
    }

    Torspur(string typ, Vector2[] weg, float laenge, float spur, IEnumerable<Stadttor> tore, IReadOnlyList<Huelle> sperren, IEnumerable<Vector2> maerkte, Dictionary<Stadttor, Vector2[]> stuecke)
    {
        (Typ, _weg, _laenge, _spur, _deichsel, _maerkte) = (typ, weg, laenge, spur, (float)Wegbogen.Gespann(typ).Deichsel, maerkte.ToList());
        foreach (var t in tore)
        {
            if (Stelle(weg, t.Mitte) is not { } bei || Feldseite(bei - 6f) == Feldseite(bei + 6f)) continue; // er führt nur vorbei
            var (ab, bis) = (Math.Max(0f, bei - Umgebung), Math.Min(laenge, bei + Umgebung));
            if (!stuecke.TryGetValue(t, out var stueck)) stuecke[t] = stueck = Stueck(weg, ab, bis, laenge); // für alle Karrenarten dasselbe Feld: Seine Knicke rechnet Wegknicke nur einmal
            var d = new Durchfahrt { Tor = t, Weg = stueck, Laenge = bis - ab, Ab = ab, Bei = bei - ab };
            d.Sperren = new(sperren.Where(r => Vector2.Distance(new(r.X, r.Z), t.Mitte) < Umgebung + r.HalbU + r.HalbV).ToList());
            _tore.Add(d);
            bool Feldseite(float m) => Vector2.Dot(Karrenblende.Verlaengert(weg, m, laenge) - t.Mitte, t.Feld) > 0;
        }
    }

    // Wo der Weg am Tor vorbeikommt (höchstens 1,5 m neben seiner Mitte)
    static float? Stelle(Vector2[] weg, Vector2 mitte)
    {
        var (bei, nah, laenge) = ((float?)null, 1.5f, 0f);
        for (var i = 1; i < weg.Length; i++)
        {
            var d = weg[i] - weg[i - 1];
            var l = d.Length();
            var t = l < 1e-4f ? 0f : Math.Clamp(Vector2.Dot(mitte - weg[i - 1], d) / (l * l), 0f, 1f);
            if (Vector2.Distance(mitte, weg[i - 1] + d * t) is var a && a < nah) (bei, nah) = (laenge + t * l, a);
            laenge += l;
        }
        return bei;
    }

    static Vector2[] Stueck(Vector2[] weg, float ab, float bis, float laenge)
    {
        var (liste, m) = (new List<Vector2> { Karrenblende.Verlaengert(weg, ab, laenge) }, 0f);
        for (var i = 0; i < weg.Length; i++)
        {
            if (i > 0) m += Vector2.Distance(weg[i - 1], weg[i]);
            if (m > ab + 0.01f && m < bis - 0.01f) liste.Add(weg[i]);
        }
        liste.Add(Karrenblende.Verlaengert(weg, bis, laenge));
        return liste.ToArray();
    }

    /// <summary>Wie weit der Wagen vor und hinter einem Tor weiter rechts fährt als gewohnt.</summary>
    float Mehr(float stelle)
    {
        var mehr = 0f;
        foreach (var d in _tore)
        {
            var weg = Math.Max(d.Ab + d.Von - Warteraum - stelle, stelle - d.Ab - d.Bis - Warteraum);
            if (weg < Wechsel) mehr = Math.Max(mehr, (d.Seite - _spur) * (1f - Weich(weg / Wechsel)));
        }
        if (mehr <= 0f) return 0f;
        foreach (var m in _maerkte) mehr *= Weich((Vector2.Distance(Karrenblende.Verlaengert(_weg, stelle, _laenge), m) - Markt) / Marktwechsel);
        return mehr * Math.Clamp(stelle / Karrenblende.Einschwenken, 0f, 1f);
    }

    static float Weich(float t) => t <= 0f ? 0f : t >= 1f ? 1f : t * t * t * (t * (6 * t - 15) + 10);

    /// <summary>
    /// Zugpunkt und Kurs, wenn der vordere Drehpunkt bei <paramref name="meter"/> steht (wie <see cref="Karrenblende.Zugpunkt"/>). <paramref name="sonst"/>: wie er ohne Tor führe.
    /// </summary>
    public (Vector2 Zug, Vector2 Kurs) Zugpunkt(float meter, bool hin, Func<float, (Vector2 Zug, Vector2 Kurs)> sonst)
    {
        foreach (var d in _tore)
            if (Anteil(d, meter, hin) >= 1f) return Auf(d, meter, hin);
        var (zug, kurs) = sonst(meter);
        var stelle = meter + (hin ? _deichsel : -_deichsel);
        if (Mehr(stelle) is var mehr && mehr > 0f)
        {
            var rechts = new Vector2(-kurs.Y, kurs.X);
            zug += rechts * mehr;
            kurs = Vector2.Normalize(kurs + rechts * ((Mehr(stelle + 0.1f) - Mehr(stelle - 0.1f)) * (hin ? 5f : -5f))); // beim Wechsel dorthin, wohin er wirklich geht
        }
        foreach (var d in _tore)
            if (Anteil(d, meter, hin) is var t && t > 0f)
            {
                var (z, k) = Auf(d, meter, hin);
                (zug, kurs) = (Vector2.Lerp(zug, z, t), Vector2.Normalize(Vector2.Lerp(kurs, k, t)));
            }
        return (zug, kurs);
    }

    static (Vector2 Zug, Vector2 Kurs) Auf(Durchfahrt d, float meter, bool hin) => hin ? d.Hin.Bei(meter - d.Ab) : d.Heim.Bei(d.Laenge - meter + d.Ab);
    static float Anteil(Durchfahrt d, float meter, bool hin) => hin ? Anteil(d.Hin, meter - d.Ab) : Anteil(d.Heim, d.Laenge - meter + d.Ab);
    static float Anteil(Linie l, float gefahren) => Weich((Math.Min(gefahren - l.Von, l.Bis - gefahren) - 0.5f) / Uebergang);

    // Zugpunkt auf der Spur; der Drehpunkt ist so viele Meter auf dem Wegstück gefahren
    static (Vector2 Zug, Vector2 Kurs) Spur(Durchfahrt d, float gefahren, bool hin, float seite, float deichsel) =>
        Karrenblende.Zugpunkt(d.Weg, d.Laenge, hin ? gefahren : d.Laenge - gefahren, hin, deichsel, seite);

    static bool Feldwaerts(Durchfahrt d, bool hin) => Vector2.Dot(Karrenblende.Verlaengert(d.Weg, d.Bei + 6f, d.Laenge) - d.Tor.Mitte, d.Tor.Feld) > 0 == hin;

    // Die Ecken der Linie von der Mitte des Tors weg und wie viele Meter Weg sie reicht; seite: wo dort die Spur liegt (rechts, vom Tor weg gesehen)
    static (float Weit, List<Vector2> Ecken) Hinaus(Durchfahrt d, bool feldwaerts, float seite, in Bogen b)
    {
        var aus = feldwaerts ? d.Tor.Feld : -d.Tor.Feld;
        var kante = feldwaerts ? d.Tor.Feldseite : d.Tor.Stadtseite;
        var vor = Feldwaerts(d, true) == feldwaerts ? 1f : -1f;
        Vector2 Weg(float m) => Karrenblende.Verlaengert(d.Weg, d.Bei + vor * m, d.Laenge);
        Vector2 Richtung(float m) => Weg(m + 0.5f) - Weg(m - 0.5f) is var r && r.LengthSquared() > 1e-8f ? Vector2.Normalize(r) : aus;
        Vector2 Neben(float m, float s) { var r = Richtung(m); return Weg(m) + new Vector2(-r.Y, r.X) * s; }
        var liste = new List<Vector2> { d.Tor.Mitte };
        // Eine Straßenecke: Bis dorthin führt der Weg gerade aus dem Tor, dann biegt er scharf ab
        const float Nah = 14f;
        var ecke = kante + 1f;
        while (ecke < kante + Nah && Vector2.Dot(Richtung(ecke), aus) > 0.8f) ecke += 0.25f;
        float weit;
        if (ecke > kante + 2f && ecke < kante + Nah && Math.Abs(Vector2.Dot(Weg(ecke - 0.5f) - d.Tor.Mitte, new(-aus.Y, aus.X))) < 1f)
        {
            var r = Richtung(ecke + 2f);
            var jenseits = Vector2.Dot(new Vector2(-r.Y, r.X), aus) > 0 ? b.Weit : -b.Weit;
            liste.Add(d.Tor.Mitte + aus * (Vector2.Dot(Weg(ecke) - d.Tor.Mitte, aus) + b.Weit));
            var ab = ecke + b.Gerade;
            weit = ab + Math.Abs(seite - jenseits) * 3f + 1f;
            for (var m = ecke + b.Gerade / 2; m <= weit; m += 0.5f)
            {
                var t = Math.Clamp((m - ab) / (weit - ab), 0f, 1f);
                liste.Add(Neben(m, jenseits + (seite - jenseits) * t * t * (3 - 2 * t)));
            }
        }
        else
        {
            liste.Add(d.Tor.Mitte + aus * (kante + b.Gerade));
            weit = kante + b.Gerade + b.Zurueck;
        }
        var ende = weit + b.Rund / 2 + Uebergang + 1f;
        for (var m = weit; m <= ende; m += 0.25f) liste.Add(Neben(m, seite));
        return (ende, liste);
    }

    // Beide Hälften je für sich gerundet: In der Mitte der Durchfahrt treffen sie sich gerade
    Linie Bauen(Durchfahrt d, bool hin, float seite, in Bogen ein, in Bogen aus)
    {
        var feldwaerts = Feldwaerts(d, hin);
        var (davor, vor) = Hinaus(d, !feldwaerts, -seite, ein);
        var (dahinter, nach) = Hinaus(d, feldwaerts, seite, aus);
        vor.Reverse();
        var bei = hin ? d.Bei : d.Laenge - d.Bei;
        return new(Runden(Runden(Gleichmaessig(vor), ein.Rund), 2f), Runden(Runden(Gleichmaessig(nach), aus.Rund), 2f), bei, bei - davor, bei + dahinter, _deichsel);
    }

    static List<Vector2> Gleichmaessig(List<Vector2> ecken)
    {
        var (liste, rest) = (new List<Vector2> { ecken[0] }, Raster);
        for (var i = 1; i < ecken.Count; i++)
        {
            var (l, pos) = (Vector2.Distance(ecken[i - 1], ecken[i]), 0f);
            for (; l - pos >= rest; rest = Raster) liste.Add(Vector2.Lerp(ecken[i - 1], ecken[i], (pos += rest) / l));
            rest -= l - pos;
        }
        return liste;
    }

    // Jeder Punkt wird zum Mittel seiner Nachbarn auf so vielen Metern: Aus einer Ecke wird ein Bogen, eine Gerade bleibt gerade
    static List<Vector2> Runden(List<Vector2> p, float weite)
    {
        var summe = new Vector2[p.Count + 1];
        for (var i = 0; i < p.Count; i++) summe[i + 1] = summe[i] + (p[i] - p[0]);
        var rund = new List<Vector2>(p.Count);
        for (var i = 0; i < p.Count; i++)
        {
            var n = Math.Min((int)(weite / 2 / Raster), Math.Min(i, p.Count - 1 - i));
            rund.Add(p[0] + (summe[i + n + 1] - summe[i - n]) / (2 * n + 1));
        }
        return rund;
    }

    /// <summary>
    /// Eine Probefahrt auf der Linie (ohne sie: auf der Spur) mit derselben Schleppkurve wie im Spiel: kleinster Abstand zur Torburg (negativ: so tief ragt er hinein), wie weit das Tier neben
    /// seine Laufrichtung blickt (Grad) und wie tief er etwas anderes streift. Ist der Abstand kleiner als <paramref name="grenze"/>, bricht sie ab.
    /// </summary>
    (float Eng, float Quer, float Fremd, float Drift) Probe(Durchfahrt d, Linie? l, bool hin, float seite, float grenze = float.MinValue)
    {
        Proben++;
        var g = Wegbogen.Gespann(Typ);
        var (eng, quer, fremd, messung) = (1f, 0f, 0f, new Parkmessung());
        var bei = hin ? d.Bei : d.Laenge - d.Bei;
        var (von, bis) = l is null ? (bei - 45f, bei + 45f) : (l.Von - 10f, l.Bis + 7f);
        if (!d.Spuren.TryGetValue((hin, seite), out var spur)) d.Spuren[(hin, seite)] = spur = new (Vector2, Vector2)[(int)(d.Laenge / Probeschritt) + 1]; // für jede Probe dieselbe
        for (var i = (int)MathF.Ceiling(Math.Max(0f, von) / Probeschritt); i < spur.Length && i * Probeschritt <= bis; i++)
        {
            var m = i * Probeschritt;
            var t = l is null ? 0f : Anteil(l, m);
            var (zug, kurs) = t >= 1f ? l!.Bei(m) : spur[i] is { Kurs: var k0 } bekannt && k0 != default ? bekannt : spur[i] = Spur(d, m, hin, seite, _deichsel);
            if (t is > 0f and < 1f && l!.Bei(m) is var (z, k)) (zug, kurs) = (Vector2.Lerp(zug, z, t), Vector2.Normalize(Vector2.Lerp(kurs, k, t)));
            if (!g.Bereit) g.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, g);
                quer = Math.Max(quer, MathF.Acos(Math.Clamp((float)(kx * kurs.X + kz * kurs.Y), -1f, 1f)) * 180 / MathF.PI);
                var lage = Marktparkraum.Von(g);
                g.Weiter(zug.X, zug.Y, kx, kz, 1);
                Marktparkraum.Messen(messung, lage, g);
            }
            var h = Marktparkraum.Huellen(g, Typ);
            if (Vector2.Distance(zug, d.Tor.Mitte) < AmTor + 5f) eng = Math.Min(eng, Abstand(h, d.Tor.Laibung, eng));
            if (l is not null || Math.Abs(m - bei) > AmTor) fremd = Math.Max(fremd, -Abstand(h, d.Sperren.Um(h.Kasten.X, h.Kasten.Z, 14f), -fremd)); // auf der Spur nur davor und dahinter: Am Tor fährt er die Linie
            if (eng < grenze) break;
        }
        return (eng, quer, fremd, (float)messung.QuerdriftMm);
    }

    // Kleinster Abstand; negativ: so tief ragt der Wagen hinein. Weiter als höchstens sucht er nicht
    internal static float Abstand(in (Huelle Kasten, Huelle Zug) h, IReadOnlyList<Huelle> sperren, float hoechstens)
    {
        for (var i = 0; i < sperren.Count; i++) hoechstens = Eins(h.Zug, sperren[i], Eins(h.Kasten, sperren[i], hoechstens));
        return hoechstens;
        static float Eins(in Huelle a, in Huelle b, float best)
        {
            var weit = a.HalbU + a.HalbV + b.HalbU + b.HalbV + best;
            if (Math.Abs(a.X - b.X) > weit || Math.Abs(a.Z - b.Z) > weit) return best;
            return Math.Min(best, Marktparkraum.Abstand(a, b) is var d && d > 0 ? d : -Wegbogen.Tiefe(a, b));
        }
    }

    IEnumerable<int> Rechnen(Durchfahrt d, Merker? merker)
    {
        var alt = (Hin: Probe(d, null, true, _spur), Heim: Probe(d, null, false, _spur));
        // Am Rand nur, wo dort nichts steht, was der Wagen auf seiner gewohnten Spur nicht auch streift
        d.Seite = _spur;
        foreach (var seite in new[] { Rand, Schmal })
            if (seite > _spur && Probe(d, null, true, seite).Fremd <= alt.Hin.Fremd + 0.02f && Probe(d, null, false, seite).Fremd <= alt.Heim.Fremd + 0.02f) { d.Seite = seite; break; }
        yield return 0;
        d.Hin = Suchen(d, true, alt.Hin, merker);
        yield return 1;
        d.Heim = Suchen(d, false, alt.Heim, merker);
        // Wo einer von der Spur abweicht, kommt keiner an ihm vorbei: für beide Richtungen dasselbe Stück
        d.Von = Math.Min(d.Hin.Von, d.Laenge - d.Heim.Bis) + Uebergang - Nachlauf;
        d.Bis = Math.Max(d.Hin.Bis, d.Laenge - d.Heim.Von) - Uebergang + Nachlauf;
        yield return 2;
    }

    Linie Suchen(Durchfahrt d, bool hin, (float Eng, float Quer, float Fremd, float Drift) alt, Merker? merker)
    {
        const float Gut = Frei - 0.01f;
        var best = (Wert: float.MinValue, Rang: float.MinValue, Linie: (Linie?)null, Ein: Boegen[0], Aus: Boegen[0]);
        List<(Bogen Ein, Bogen Aus, float Rang)>? bekannt = null;
        if (merker is not null)
        {
            var schluessel = (d.Tor.Mitte, Typ, Feldwaerts(d, hin), hin);
            if (!merker.Bekannt.TryGetValue(schluessel, out bekannt)) merker.Bekannt[schluessel] = bekannt = new();
            foreach (var (ein, aus, rang) in bekannt)
            {
                Probieren(ein, aus);
                if (best.Wert >= Gut || best.Rang >= rang - 0.01f) return best.Linie!;
            }
        }
        foreach (var b in Boegen) if (best.Wert < Gut) Probieren(b, b);
        for (var runde = 0; runde < 2; runde++)
        {
            var vorher = best.Rang;
            foreach (var b in Boegen) if (best.Wert < Gut) Probieren(b, best.Aus);
            foreach (var b in Boegen) if (best.Wert < Gut) Probieren(best.Ein, b);
            if (best.Rang <= vorher) break;
        }
        // Reicht auf einer Seite auch ein kürzerer Bogen? So bleibt das Tor kürzer versperrt
        for (var seite = 0; seite < 2 && best.Wert >= Gut; seite++)
            foreach (var b in Boegen)
            {
                if (b == (seite == 0 ? best.Ein : best.Aus)) break;
                var vorher = best;
                best.Rang = float.MinValue;
                Probieren(seite == 0 ? b : best.Ein, seite == 0 ? best.Aus : b);
                if (best.Wert >= Gut) break;
                best = vorher;
            }
        bekannt?.Add((best.Ein, best.Aus, best.Rang));
        return best.Linie!;

        void Probieren(Bogen ein, Bogen aus)
        {
            var l = Bauen(d, hin, d.Seite, ein, aus);
            var kuerze = (l.Bis - l.Von) * JeMeter;
            var (eng, quer, fremd, drift) = Probe(d, l, hin, d.Seite, best.Rang + kuerze);
            var wert = Math.Min(eng, Frei) - Math.Max(0f, fremd - alt.Fremd) - Math.Max(0f, quer - Math.Max(Blick, alt.Quer)) * 0.01f - Math.Max(0f, drift - Math.Max(3f, alt.Drift)) * 0.01f;
            if (best.Linie is null || wert - kuerze > best.Rang + 0.001f) best = (wert, wert - kuerze, l, ein, aus);
        }
    }

    /// <summary>So viel (Meter Abstand) ist ein Meter kürzerer Bogen wert, wenn keiner ganz frei ist: Je länger er ist, desto länger wartet der Gegenverkehr.</summary>
    const float JeMeter = 0.0015f;
}
