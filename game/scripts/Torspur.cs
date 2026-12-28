using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck; // „Rechteck“ ist im Spielprojekt schon vergeben (TooltipLage.cs)

namespace Reichsgilde;

/// <summary>
/// Wie eine Karrenart auf ihrem Weg durch die Stadttore fährt (Darstellung, ohne Godot). Die Durchfahrt ist für zwei Spuren zu schmal, und an vielen Toren knickt der Weg mitten im Bogen.
/// Der Wagen wechselt darum vor der Torburg weich auf die Mitte der Durchfahrt, fährt gerade hindurch und biegt erst dahinter auf seine Spur zurück. Auf diesem Stück
/// (<see cref="Linie"/>) läuft der vordere Drehpunkt auf der Linie und das Zugtier so weit voraus, dass die Deichsel sie berührt: So holt das Gespann in einer Ecke vor dem Tor aus und
/// steht gerade, wenn es in den Bogen kommt. Vor und hinter dem Tor fährt jeder etwas weiter rechts (<see cref="Rand"/>), dort wartet der Gegenverkehr (<see cref="Torvorfahrt{T}"/>).
/// Gerechnet einmal je Weg; der Weg selbst bleibt, wie er ist.
/// </summary>
internal sealed class Torspur
{
    /// <summary>So weit (Meter) neben der Wegmitte fahren und warten sie vor dem Tor: Zwei Große (2,4 m breit) kommen so aneinander vorbei. Steht dort etwas, gilt <see cref="Schmal"/>.</summary>
    internal const float Rand = 1.35f, Schmal = 0.9f;
    /// <summary>So weit (Meter Weg) um das Tor gilt das, auch für die Schlange davor; und auf so vielen Metern wechselt der Wagen dorthin.</summary>
    const float Rechts = 110f, Wechsel = 7f;
    /// <summary>So lang (Meter) ist der Platz, auf dem einer wartet: der längste Wagen und Luft.</summary>
    const float Warteraum = 11f;
    /// <summary>So weit (Meter) vom Bogen weg wird höchstens ein Platz zum Warten gesucht, so weit vom Tor weg sind die Plätze bekannt, und so viel Luft hat dort jeder, der vorbeifährt.</summary>
    const float Hoechstens = 75f, Platzweite = 125f, Vorbei = 0.1f;
    /// <summary>Auf so vielen Metern gleitet der Zugpunkt von der Spur auf die Linie und zurück.</summary>
    const float Uebergang = 5f;
    /// <summary>So viele Meter hinter dem Bogen ist auch das Heck wieder auf der Spur; so weit reicht die Vorfahrt.</summary>
    const float Nachlauf = 5f;
    /// <summary>So nah (Meter) an der Mitte eines Marktplatzes gilt dessen Spur (<see cref="Platzspur"/>) ohne <see cref="Rand"/>, und auf so vielen Metern davor wechselt er dorthin.</summary>
    const float Markt = 15f, Marktwechsel = 5f;
    /// <summary>So viele Meter des Weges vor und hinter dem Tor gehören zur Rechnung.</summary>
    const float Umgebung = 125f;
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

    /// <summary>
    /// Was die Wege einer Stadt voneinander wissen. Welche Bögen an einem Tor zuletzt die besten waren, je Karrenart und Richtung: Der nächste Weg probiert sie zuerst. Und auf welchen Bahnen
    /// Wagen das Tor verlassen: Wer davor wartet, steht keinem im Weg, der auf einem anderen Weg herauskommt und dort abbiegt.
    /// </summary>
    internal sealed class Merker
    {
        internal readonly Dictionary<(Vector2 Tor, string Typ, bool Feldwaerts, bool Hin), List<(Bogen Ein, Bogen Aus, float Wert)>> Bekannt = new();
        internal readonly Dictionary<(Vector2 Tor, bool Feldwaerts), List<(Huelle Kasten, Huelle Zug)[]>> Hinaus = new();
        /// <summary>Wächst mit jeder neuen Bahn: Dann gelten die alten Wartelinien nicht mehr.</summary>
        internal int Stand { get; private set; }

        internal void Dazu(Vector2 tor, bool feldwaerts, (Huelle Kasten, Huelle Zug)[] bahn)
        {
            if (!Hinaus.TryGetValue((tor, feldwaerts), out var liste)) Hinaus[(tor, feldwaerts)] = liste = new();
            foreach (var b in liste) // fast dieselbe Bahn kennt er schon
                if (b.Length >= bahn.Length && Enumerable.Range(0, bahn.Length).All(i => Math.Abs(b[i].Kasten.X - bahn[i].Kasten.X) + Math.Abs(b[i].Kasten.Z - bahn[i].Kasten.Z) < 0.1f)) return;
            liste.Add(bahn);
            Stand++;
        }
    }

    /// <summary>Die drei Karrenarten auf einem Weg: Sie brauchen verschieden viel Platz, warten müssen sie voreinander an derselben Stelle.</summary>
    sealed class Gruppe(Vector2[] weg, float laenge, IReadOnlyList<Vector2> maerkte, Merker merker)
    {
        public Dictionary<string, Torspur> Alle = null!;
        int _stand = -1;
        readonly Dictionary<string, Platzspur?> _vorfahrt = new();

        public Platzspur? Vorfahrt(string typ)
        {
            if (_stand != merker.Stand) Rechnen();
            return _vorfahrt[typ];
        }

        void Rechnen()
        {
            _stand = merker.Stand;
            var strecken = new List<(float Von, float Bis)>();
            for (var i = 0; i < Breiteste._tore.Count; i++)
            {
                var d = Breiteste._tore[i];
                strecken.Add((Wartelinie(d, d.Ab + Alle.Values.Min(t => t._tore[i].Von), -1f), Wartelinie(d, d.Ab + Alle.Values.Max(t => t._tore[i].Bis), 1f)));
            }
            strecken.Sort();
            // Zwei Tore dicht hintereinander: Dazwischen ist kein Platz zum Warten
            for (var i = strecken.Count - 1; i > 0; i--)
                if (strecken[i].Von - strecken[i - 1].Bis < 2 * Warteraum) { strecken[i - 1] = (strecken[i - 1].Von, Math.Max(strecken[i - 1].Bis, strecken[i].Bis)); strecken.RemoveAt(i); }
            if (_vorfahrt.Count > 0 && strecken.SequenceEqual(_strecken)) return;
            _strecken = strecken;
            foreach (var t in Alle.Keys) _vorfahrt[t] = strecken.Count > 0 ? new(t, weg, laenge, strecken) : null;
        }

        List<(float Von, float Bis)> _strecken = new();
        Torspur Breiteste => Alle[Karrenblende.Typen[^1]];

        // Wo der Gegenverkehr wartet, vom Tor aus frühestens bei dieser Stelle: wo jeder an ihm vorbeikommt, der das Tor verlässt, auch wer dort auf einem anderen Weg abbiegt; und nicht auf
        // einem Marktplatz oder zwischen Tor und Markt, dort versperrte er den Platz. Reicht der Weg nicht so weit, ist er bis zu seinem Ende versperrt: Wer dort losfahren will, wartet noch
        // verborgen; ebenso, wenn sich nirgends ein Platz findet. Liegt der einzige zwischen Tor und Markt, nimmt er den
        float Wartelinie(Durchfahrt d, float stelle, float vor)
        {
            float? notfalls = null;
            for (var hier = stelle; Math.Abs(hier - stelle) <= Hoechstens; hier += vor)
            {
                var ende = hier + vor * Warteraum;
                if (ende <= 0f || ende >= laenge) return Math.Clamp(ende, 0f, laenge);
                if (!Frei(d, hier, vor)) continue;
                if (maerkte.All(p => Vector2.Distance(p, Ort(hier)) >= Markt && Vector2.Distance(p, Ort((hier + ende) / 2)) >= Markt && Vector2.Distance(p, Ort(ende)) >= Markt)) return hier;
                notfalls ??= hier;
            }
            return notfalls ?? (vor > 0f ? laenge : 0f);
            Vector2 Ort(float m) => Karrenblende.Verlaengert(weg, m, laenge);
        }

        // Die Plätze vor einem Tor: Bei wie vielen Metern steht die Deichselspitze, und trifft dort einer den Wagen, der das Tor verlässt?
        sealed class Reihe { public (Huelle Kasten, Huelle Zug)[] Wagen = [], Gesetzt = []; public bool[] Getroffen = []; public int Geprueft; }
        readonly Dictionary<(Durchfahrt, bool), Reihe> _reihen = new();

        bool Frei(Durchfahrt d, float hier, float vor)
        {
            if (!_reihen.TryGetValue((d, vor > 0), out var reihe))
            {
                var spitze = d.Ab + d.Bei + vor * Karrenblende.HofHeim(Breiteste.Typ); // dort steht der vordere Drehpunkt, wenn die Deichselspitze im Tor ist
                var wagen = Breiteste.Fahrt(spitze + vor * MathF.Floor(Math.Clamp(vor > 0f ? laenge - spitze : spitze, 0f, Platzweite)), spitze, vor < 0, 0); // vom Anfang des Weges, wenn er so nah ist
                Array.Reverse(wagen);
                // Wer dort ins Bild kommt, steht gerade auf seiner Bahn, auch in einer Kurve
                var gesetzt = Enumerable.Range(0, wagen.Length).Select(i => Breiteste.Fahrt(spitze + vor * i, spitze + vor * i, vor < 0, 0)[0]).ToArray();
                _reihen[(d, vor > 0)] = reihe = new() { Wagen = wagen, Gesetzt = gesetzt, Getroffen = new bool[wagen.Length] };
            }
            if (merker.Hinaus.TryGetValue((d.Tor.Mitte, Feldwaerts(d, vor > 0)), out var bahnen))
                for (; reihe.Geprueft < bahnen.Count; reihe.Geprueft++)
                    for (var i = 0; i < reihe.Wagen.Length; i++)
                        reihe.Getroffen[i] = reihe.Getroffen[i] || Trifft(reihe.Wagen[i], bahnen[reihe.Geprueft]) || Trifft(reihe.Gesetzt[i], bahnen[reihe.Geprueft]);
            var m = Math.Clamp((hier - d.Ab - d.Bei) * vor, 0f, reihe.Wagen.Length - 1);
            return !reihe.Getroffen[(int)m] && !reihe.Getroffen[(int)MathF.Ceiling(m)];
        }

        static bool Trifft(in (Huelle Kasten, Huelle Zug) wagen, (Huelle Kasten, Huelle Zug)[] bahn)
        {
            foreach (var b in bahn)
                if (Math.Abs(b.Kasten.X - wagen.Kasten.X) < 13f && Math.Abs(b.Kasten.Z - wagen.Kasten.Z) < 13f && Abstand(wagen, [b.Kasten, b.Zug], Vorbei) < Vorbei) return true;
            return false;
        }

        /// <summary>Wer in der Schlange vor dem Tor steht: der nächste Platz (gefahrene Meter) nicht weiter als <paramref name="grenze"/>, an dem ihn keiner trifft.</summary>
        public float Halt(string typ, bool hin, float bei, float grenze)
        {
            var vorn = Karrenblende.HofHeim(typ);
            foreach (var d in Breiteste._tore)
            {
                var tor = hin ? d.Ab + d.Bei : laenge - d.Ab - d.Bei;
                if (Math.Abs(tor - bei) > 0.01f) continue;
                for (var g = grenze; g > grenze - Hoechstens && tor - g - vorn < Platzweite; g -= 1f)
                    if (g <= 0f || Frei(d, hin ? g + vorn : laenge - g - vorn, hin ? -1f : 1f)) return g;
            }
            return grenze;
        }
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
    /// <summary>Wo auf dem Weg nur einer fahren kann, für die Vorfahrt; für alle Karrenarten dasselbe Stück. Null, wenn der Weg durch kein Tor führt. Kommt in der Stadt ein Weg dazu, kann es wachsen.</summary>
    public Platzspur? Vorfahrt => _gruppe.Vorfahrt(Typ);
    /// <summary>Führt der Weg durch ein Tor?</summary>
    public bool DurchTor => _tore.Count > 0;
    Gruppe _gruppe = null!;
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

    /// <summary>Wie <see cref="Fuer"/>, in Schritten (null): je Karrenart, Tor und Richtung einer, meist wenige Millisekunden, bei langer Suche auch über 100.</summary>
    public static IEnumerable<Dictionary<string, Torspur>?> FuerSchritte(Vector2[] weg, float laenge, float spur, IReadOnlyList<Stadttor> tore, IReadOnlyList<Huelle> sperren, IReadOnlyList<Vector2> maerkte, Merker? merker = null)
    {
        var stuecke = new Dictionary<Stadttor, Vector2[]>();
        var alle = Karrenblende.Typen.ToDictionary(t => t, t => new Torspur(t, weg, laenge, spur, tore, sperren, maerkte, stuecke));
        foreach (var t in alle.Values)
            foreach (var d in t._tore)
                foreach (var _ in t.Rechnen(d, merker)) yield return null;
        merker ??= new();
        var gruppe = new Gruppe(weg, laenge, maerkte, merker) { Alle = alle };
        foreach (var t in alle.Values) t._gruppe = gruppe;
        foreach (var d in alle[Karrenblende.Typen[^1]]._tore)
            foreach (var vor in new[] { 1f, -1f })
                merker.Dazu(d.Tor.Mitte, Feldwaerts(d, vor > 0), alle[Karrenblende.Typen[^1]].Hinausbahn(d, vor));
        yield return null;
        _ = gruppe.Vorfahrt(Karrenblende.Typen[0]); // die Wartelinien auch schon jetzt, nicht erst beim ersten Fahren
        yield return alle;
    }

    // Wo ein Wagen ist, der das Tor verlässt, alle Meter
    (Huelle Kasten, Huelle Zug)[] Hinausbahn(Durchfahrt d, float vor)
    {
        var tor = d.Ab + d.Bei;
        return Fahrt(tor, vor > 0 ? Math.Min(_laenge, tor + Rechts + Warteraum) : Math.Max(0f, tor - Rechts - Warteraum), vor > 0);
    }

    // Eine Fahrt mit derselben Schleppkurve wie im Spiel, alle Meter
    (Huelle Kasten, Huelle Zug)[] Fahrt(float von, float bis, bool hin, int anlauf = 8)
    {
        var (g, vor, n) = (Wegbogen.Gespann(Typ), hin ? 1f : -1f, (int)Math.Abs(bis - von) + 1);
        var liste = new (Huelle, Huelle)[n];
        for (var i = -anlauf; i < n; i++)
        {
            var m = von + vor * i;
            if (i > -anlauf) Karrenblende.Ziehen(g, Bahn, m - vor, m, 2.5f);
            else { var (zug, kurs) = Bahn(m); g.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); }
            if (i >= 0) liste[i] = Marktparkraum.Huellen(g, Typ);
        }
        return liste;
        (Vector2, Vector2) Bahn(float m) => Zugpunkt(m, hin, x => Karrenblende.Zugpunkt(_weg, _laenge, x, hin, _deichsel, _spur));
    }

    internal float Halt(bool hin, float bei, float grenze) => _gruppe.Halt(Typ, hin, bei, grenze);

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

    /// <summary>Die Tore dieser Fahrt: wo der Torplatz liegt, in welche Richtung sie hindurchführt, bei welchen gefahrenen Metern und wie weit der Bogen davor und dahinter reicht.</summary>
    internal IEnumerable<(Vector2 Tor, bool Feldwaerts, float Bei, float Davor, float Dahinter)> Durchfahrten(bool hin) =>
        _tore.Select(d => (d.Tor.Mitte, Feldwaerts(d, hin), hin ? d.Ab + d.Bei : _laenge - d.Ab - d.Bei, hin ? d.Bei - d.Von : d.Bis - d.Bei, hin ? d.Bis - d.Bei : d.Bei - d.Von));

    /// <summary>Wegmitte nach so vielen gefahrenen Metern.</summary>
    internal Vector2 Ort(float gefahren, bool hin) => Karrenblende.Verlaengert(_weg, hin ? gefahren : _laenge - gefahren, _laenge);

    internal object Weg => _weg;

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
            var weg = Math.Abs(stelle - d.Ab - d.Bei) - Rechts;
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
        var (von, bis) = l is null ? (bei - Rechts, bei + Rechts) : (l.Von - 10f, l.Bis + 7f);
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

/// <summary>
/// Gegenverkehr und Schlange an den Stadttoren (Darstellung, ohne Godot). Im Tor gilt die Regel der Marktplätze (<see cref="Platzvorfahrt{T}"/>). Dazu halten alle, die durch dasselbe Tor wollen, davor
/// und darin Abstand zum Vordermann, gleich woher er kommt und wohin er danach fährt (<see cref="Karrenkolonne"/> gilt auf der Hinfahrt zum Markt nicht und kennt nur Wege mit gleichem Anfang oder
/// Ende). Auch wen keiner sieht, meldet sich an und wartet: Sonst stünde er mitten im Tor, wenn er ins Bild kommt.
/// </summary>
internal sealed class Torvorfahrt<T> where T : class
{
    /// <summary>So nah (Meter) liegen zwei Wege auf derselben Straße; so weit vor dem Tor beginnt die Schlange, und so weit reicht sie höchstens.</summary>
    const float Nah = 2f, Weit = 150f, Schlangenweite = 240f;
    /// <summary>So viele Meter hinter dem Bogen hält der Nachfolger noch Abstand: Dann ist auch er heraus. Wer selbst halb so weit ist, wartet auf keinen mehr.</summary>
    const float Danach = 22f;

    private readonly Platzvorfahrt<T> _regel = new();
    private readonly Dictionary<T, (Torspur Spur, bool Hin, float Gefahren, int Bild, int Nummer, bool Unbeobachtet, bool Haelt, bool Verborgen, bool Rollt)> _da = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<(object, bool, object, bool, Vector2), (float Davor, float Dahinter)> _gemeinsam = new();
    private int _bild, _naechste;

    /// <summary>Einmal je Bild vor allen Wagen.</summary>
    public void Beginnt()
    {
        _bild++;
        _regel.Beginnt();
        foreach (var k in _da.Where(d => d.Value.Bild < _bild - 1).Select(d => d.Key).ToList()) _da.Remove(k);
    }

    /// <summary>Bis zu welcher Stelle (gefahrene Meter) darf dieser Wagen? <c>float.MaxValue</c>: Kein Tor hält ihn auf.</summary>
    /// <param name="gefahren">Wo er ist.</param>
    /// <param name="wunsch">Wohin er in diesem Bild will.</param>
    /// <param name="sichtbar">Steht er auf der Straße (oder wartet er noch verborgen am Start)?</param>
    /// <param name="unbeobachtet">Keiner sieht hin: Er springt gleich nach <paramref name="wunsch"/>, wenn ihn dort nichts hindert.</param>
    public float Grenze(T ich, Torspur spur, bool hin, float gefahren, float wunsch, bool sichtbar, bool unbeobachtet, float sekunden)
    {
        if (spur.Vorfahrt is not { } tor) return float.MaxValue;
        if (unbeobachtet) gefahren = wunsch;
        var nummer = _da.TryGetValue(ich, out var alt) ? alt.Nummer : _naechste++;
        var grenze = _regel.Grenze(ich, tor, hin, gefahren, wunsch, sichtbar && !unbeobachtet, sekunden);
        if (!unbeobachtet) grenze = Math.Min(grenze, Heraus(ich, sichtbar, spur, tor, hin, gefahren));
        var schlange = Schlange(ich, sichtbar, nummer, spur, hin, unbeobachtet ? Math.Min(gefahren, grenze) : gefahren, unbeobachtet);
        grenze = Math.Min(grenze, schlange);
        // Wer noch verborgen ist, aber gleich losfährt, gilt nur für die anderen Verborgenen: Zwei fahren nicht im selben Bild am selben Hof los
        if (sichtbar || grenze >= wunsch) _da[ich] = (spur, hin, unbeobachtet ? Math.Min(gefahren, grenze) : gefahren, _bild, nummer, unbeobachtet, schlange <= gefahren + 1f, !sichtbar, alt.Spur is null || Math.Abs(alt.Gefahren - gefahren) > 1e-4f);
        else _da.Remove(ich);
        return grenze;
    }

    // Er dürfte ins Tor, aber es kommt ihm noch einer entgegen, der gerade heraus ist: Der hatte auf seinem eigenen Weg schon Platz, auf diesem noch nicht. Auf einen, der steht, wartet er nicht
    float Heraus(T ich, bool sichtbar, Torspur spur, Platzspur tor, bool hin, float gefahren)
    {
        var grenze = float.MaxValue;
        foreach (var (von, bis, _) in tor.Plaetze(hin))
        {
            var halt = (hin ? von : tor.Laenge - bis) - Karrenblende.HofHeim(spur.Typ) - 0.5f;
            if (sichtbar && gefahren > halt + 0.01f || gefahren < halt - 5f) continue; // schon darin, noch weit davor
            foreach (var a in spur.Durchfahrten(hin))
            {
                var weit = a.Bei - (hin ? von : tor.Laenge - bis);
                if (weit < 0f || gefahren > a.Bei || a.Bei > (hin ? bis : tor.Laenge - von)) continue;
                foreach (var (wer, er) in _da)
                    if (wer != ich && er.Rollt && !er.Verborgen)
                        foreach (var b in er.Spur.Durchfahrten(er.Hin))
                            if (a.Tor == b.Tor && a.Feldwaerts != b.Feldwaerts && er.Gefahren > b.Bei && er.Gefahren - b.Bei - Karrenblende.HofHin(er.Spur.Typ) < weit) grenze = Math.Min(grenze, halt);
            }
        }
        return grenze;
    }

    // Hinter den nächsten, der vor ihm durch dasselbe Tor will oder gerade hindurch ist. Wen keiner sieht, der stellt sich auch hinter einen, den er sonst überholt hätte
    float Schlange(T ich, bool sichtbar, int nummer, Torspur spur, bool hin, float gefahren, bool unbeobachtet)
    {
        var grenze = float.MaxValue;
        for (var nochmal = true; nochmal;)
        {
            nochmal = false;
            foreach (var (wer, er) in _da)
            {
                if (wer == ich || er.Verborgen && sichtbar) continue;
                foreach (var a in spur.Durchfahrten(hin))
                    foreach (var b in er.Spur.Durchfahrten(er.Hin))
                    {
                        if (a.Tor != b.Tor || a.Feldwaerts != b.Feldwaerts) continue;
                        var (meine, seine) = (gefahren - a.Bei, er.Gefahren - b.Bei); // vom Tor aus, davor negativ; wer weit davor schon in der Schlange hält, gehört dazu
                        if (seine > b.Dahinter + Danach || meine > a.Dahinter + Danach / 2 || seine < -Weit && !er.Haelt) continue;
                        var zuerst = er.Nummer < nummer;
                        var hinterIhm = Math.Abs(seine - meine) > 0.001f ? seine > meine : zuerst && !sichtbar; // zwei genau ineinander: keiner wartet, sonst stünden sie womöglich für immer
                        if (!hinterIhm && !(unbeobachtet && (zuerst || !er.Unbeobachtet) && seine + Karrenkolonne.Luecke(er.Spur.Typ, spur.Typ) - 0.1f > meine)) continue;
                        var (davor, dahinter) = Gemeinsam(spur, hin, a.Bei, er.Spur, er.Hin, b.Bei, a.Tor);
                        if (seine < -davor || seine > dahinter) continue; // er kommt auf einer anderen Straße
                        var luecke = Karrenkolonne.Luecke(spur.Typ, er.Spur.Typ);
                        var (u, v) = (Kurs(gefahren > a.Bei + seine - luecke ? gefahren : a.Bei + seine - luecke), Kurs(a.Bei + seine));
                        var platz = a.Bei + seine - luecke - 1.5f * MathF.Acos(Math.Clamp(Vector2.Dot(u, v), -1f, 1f)); // um die Ecke ist die Spur innen kürzer
                        if (seine < -b.Davor) platz = spur.Halt(hin, a.Bei, platz); // er wartet vielleicht gleich: nur dorthin, wo keiner den Nachfolger trifft
                        if (platz >= grenze) continue;
                        grenze = platz;
                        if (unbeobachtet && platz < gefahren) (gefahren, nochmal) = (platz, true); // von dort aus noch einmal: Steht da schon einer?
                    }
            }
        }
        return grenze;
        Vector2 Kurs(float m) => Vector2.Normalize(spur.Ort(m + 0.5f, hin) - spur.Ort(m - 0.5f, hin) + new Vector2(1e-6f, 0f));
    }

    // So viele Meter vor und hinter dem Tor fahren beide auf derselben Straße
    (float Davor, float Dahinter) Gemeinsam(Torspur a, bool hinA, float beiA, Torspur b, bool hinB, float beiB, Vector2 tor)
    {
        if (ReferenceEquals(a.Weg, b.Weg) && hinA == hinB) return (Schlangenweite, Schlangenweite);
        var schluessel = (a.Weg, hinA, b.Weg, hinB, tor);
        if (_gemeinsam.TryGetValue(schluessel, out var g)) return g;
        if (_gemeinsam.Count > 1024) _gemeinsam.Clear();
        float Bis(float vor)
        {
            var m = 0f;
            while (m < Schlangenweite && Vector2.Distance(a.Ort(beiA + vor * m, hinA), b.Ort(beiB + vor * m, hinB)) < Nah) m += 1f;
            return m;
        }
        return _gemeinsam[schluessel] = (Bis(-1f), Bis(1f));
    }
}
