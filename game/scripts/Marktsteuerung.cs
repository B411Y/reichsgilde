using System.Numerics;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Was der Kern mit einem Wagen an dieser Zufahrt gerade vorhat: kommt an, verweilt oder handelt dort, steht dort auf Befehl des Spielers, ist auf dem Heimweg oder daheim.</summary>
internal enum Marktkern { Kommt, Steht, Heim }

/// <summary>
/// Wo ein Wagen im Bild an der Zufahrt ist. <paramref name="Phase"/> und <paramref name="Platz"/>: er parkt (sonst null). Auf der Straße zählt <paramref name="VorEnde"/>: so viele
/// Meter ist sein Zugpunkt vor dem Ende des Weges, <paramref name="Hin"/> dem Markt zu oder von ihm fort. <paramref name="Weg"/>: der Weg, auf dem er fährt, vom Hof zum Markt.
/// <paramref name="Typ"/>: die Karrenart, nach deren Maßen Abstand gehalten wird. <paramref name="Ganz"/>: Er braucht vor dem Markt die ganze Straße (<see cref="Marktanfahrt.Ganz"/>).
/// <paramref name="Ecke"/>: Sein Weg führt kurz vor dem Markt um eine scharfe Ecke.
/// </summary>
internal readonly record struct Marktbild(Parkphase? Phase, int Platz, bool Hin, float VorEnde, Vector2[]? Weg, string Typ = "Handkarren", bool Ganz = false, bool Ecke = false);

/// <summary>
/// Die ganze Entscheidung an einer Zufahrt mit Stellplätzen, für alle Häuser gemeinsam und ohne Godot, damit die Tests dieselben Regeln prüfen wie das Spiel
/// (<c>Stadtansicht.Marktparken.cs</c>): Wer steht in der Schlange, wer darf ins Vorfeld, wer rangiert, wer bekommt welchen Platz (<see cref="Marktvergabe{T}"/>).
/// <para>
/// Jedes Bild: <see cref="KernBeginnt"/>, <see cref="KernMelden"/> für jeden Wagen, den der Kern an dieser Zufahrt hat, <see cref="KernFertig"/>. Wer nicht gemeldet wird
/// (verkauft, Betrieb fort, anderes Ziel), verliert seinen Platz von selbst. Danach meldet jeder Wagen nach seiner Bewegung sein Bild (<see cref="Bild"/>); ein vergebenes Recht
/// gilt sofort, nicht erst, wenn er sich bewegt hat.
/// </para>
/// </summary>
internal sealed class Marktsteuerung<T> where T : class
{
    /// <summary>So viele Meter fährt ein Heimkehrer, bevor der Nächste einbiegen darf.</summary>
    internal const float Nachlauf = 5f;
    /// <summary>So weit (Meter) hinter dem Vorfeld muss ein Heimkehrer sein, bevor ein Ankommender hinein darf.</summary>
    const float Vorbei = 6f;
    /// <summary>Ab so vielen Metern vor dem Wartepunkt darf der Erste ins Vorfeld fahren, ohne dort anzuhalten.</summary>
    const float Fragen = 3f;
    const float Rand = 0.02f;

    /// <summary>Abstand (Meter) von Zugpunkt zu Zugpunkt in der Schlange, wie ihn die Folgeregel eines Betriebs hält.</summary>
    internal static readonly float Abstand = -Karrenabstand.KarrenFolgen(0f, true, "Handkarren", "Handkarren", 0f);

    /// <summary>Dasselbe für zwei beliebige Karrenarten, nach den Maßen beider Gespanne.</summary>
    internal static float AbstandVon(string hinten, string vorn) =>
        hinten == "Handkarren" && vorn == "Handkarren" ? Abstand : Karrenblende.Kopf(hinten, Deichsel(hinten)) + Karrenabstand.KarrenLuft + Heck(vorn);

    static float Deichsel(string typ) => (float)Wegbogen.Gespann(typ).Deichsel;
    /// <summary>So viele Meter hinter dem Zugpunkt endet das Gespann.</summary>
    static float Heck(string typ) => Deichsel(typ) + Karrenblende.HofHin(typ);
    /// <summary>So viel länger als ein Handkarren (Meter), für den die Abstände in dieser Datei gelten.</summary>
    static float Mehr(string typ) => typ == "Handkarren" ? 0f : Heck(typ) - Heck("Handkarren");

    private readonly Marktvergabe<T> _vergabe;
    private readonly Dictionary<T, (Marktkern Stand, long Ankunft)> _kern = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, Marktbild> _bild = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, int> _nummer = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<(Vector2[], Vector2[]), float> _gemeinsam = new();
    private int _naechste;
    private T? _vorfeld;

    public Marktzufahrt Zufahrt { get; }

    public Marktsteuerung(Marktzufahrt zufahrt) => (Zufahrt, _vergabe) = (zufahrt, new(zufahrt.Plaetze.Length));

    // ── Kern ──

    /// <param name="minutenJeSekunde">Spielminuten je Sekunde bei Spieltempo 1 (<see cref="StandardMinutenJeSekunde"/> bei 15 Minuten je Jahr): Rangiert wird nach Sekunden, gebucht nach Minuten.</param>
    public void KernBeginnt(double minutenJeSekunde = StandardMinutenJeSekunde)
    {
        _minutenJeSekunde = minutenJeSekunde;
        _kern.Clear();
        (_gebucht, _gebuchtVorher) = (_gebuchtVorher, _gebucht);
        _gebucht.Clear();
        GebuchterKommt = false;
    }

    /// <summary>Der Kern hat diesen Wagen an dieser Zufahrt. Wer ankommt, bekommt seinen Platz nach <paramref name="ankunft"/>; wer dort steht und keinen hat (Spiel geladen, alle Plätze
    /// besetzt), wird jedes Bild wieder angemeldet. <paramref name="platz"/>: Gibt es für ihn Stellplätze? Pferdekarren stehen nur auf der Straße.</summary>
    public void KernMelden(T wagen, Marktkern stand, long ankunft, string haus, string name, int nummer, double jetzt, bool platz = true)
    {
        _kern[wagen] = (stand, ankunft);
        if (!platz) return;
        var steht = stand == Marktkern.Steht;
        if (stand != Marktkern.Heim && _vergabe.Fehlt(wagen, ankunft, steht)) _vergabe.Anmelden(wagen, ankunft, $"{haus}|{name}|{nummer:000}", steht);
        _vergabe.Halten(wagen, steht, jetzt);
    }

    /// <summary>Vergisst alle, die der Kern nicht mehr hier hat, und vergibt die Plätze.</summary>
    public void KernFertig(double jetzt, long verweilen)
    {
        _vergabe.Aufraeumen(_kern.ContainsKey, jetzt);
        _vergabe.Vergeben(jetzt, verweilen);
    }

    /// <summary>Der Platz, den die Vergabe diesem Wagen gibt; null, solange er keinen hat.</summary>
    public int? Zugeteilt(T wagen) => _vergabe.Platz(wagen);

    // ── Bild ──

    /// <summary>Wo der Wagen im Bild jetzt ist; null: nicht (mehr) an dieser Zufahrt zu sehen.</summary>
    public void Bild(T wagen, Marktbild? bild)
    {
        if (bild is { } b)
        {
            _bild[wagen] = b;
            if (b.Phase != Parkphase.Stand) _gesperrtSeit.Remove(wagen);
            if (!_nummer.ContainsKey(wagen)) _nummer[wagen] = _naechste++;
            if (_vorfeld == wagen && (b.Phase is not null || !b.Hin)) _vorfeld = null;
            return;
        }
        _bild.Remove(wagen);
        _gesperrtSeit.Remove(wagen);
        _nummer.Remove(wagen);
        if (_vorfeld == wagen) _vorfeld = null;
    }

    /// <summary>Vergisst Wagen, die es im Bild nicht mehr gibt (Betrieb verkauft, Haus erloschen).</summary>
    public void BildAufraeumen(Func<T, bool> gibtEs)
    {
        foreach (var w in _bild.Keys.Where(k => !gibtEs(k)).ToList()) Bild(w, null);
    }

    // ── Gebuchte Durchfahrten ──

    /// <summary>
    /// Kommt gerade oder gleich ein Wagen mit gebuchter Fahrt durch diese Zufahrt (<see cref="GebuchtMelden"/>)? Er fährt nach seinem Fahrplan und wartet auf niemanden, also fährt bis
    /// dahin keiner aus der Schlange zurück (<see cref="KehreFrei"/>). Für das Ausparken gilt der längere Vorlauf des Platzes (<see cref="Gesperrt"/>).
    /// </summary>
    public bool GebuchterKommt { get; private set; }

    /// <summary>So lange (Spielminuten) vorher erscheint kein Umkehrer mehr auf der Gegenspur.</summary>
    internal const double GebuchtVorher = 40;

    /// <summary>Länger (Spielminuten) wartet keiner auf gebuchte Wagen, wenn sie lückenlos aufeinander folgen (<see cref="GibtAuf"/>). Eine Durchfahrt allein sperrt nur bei sehr kurzen Jahren so lange.</summary>
    internal const double GebuchtHoechstens = 240;

    internal const double StandardMinutenJeSekunde = 1 / Taktgeber.SekundenJeSpielminute;
    /// <summary>Zugabe zur Dauer der Ausfahrt: Er fährt bildweise.</summary>
    const double Zugabe = 1.1;
    private double _minutenJeSekunde = StandardMinutenJeSekunde, _jetzt;
    private double[]? _ausfahrt;

    /// <summary>So lange (Spielminuten) vor einem gebuchten Wagen fährt aus diesem Platz keiner mehr los: die Dauer seiner Ausfahrt bei der eingestellten Jahresdauer. Null: der längste.</summary>
    internal double Vorlauf(int? platz)
    {
        _ausfahrt ??= Array.ConvertAll(Zufahrt.Plaetze, p => Parkfahrt.Ausfahrtdauer(Zufahrt, p));
        return (platz is { } nummer ? _ausfahrt[nummer] : _ausfahrt.Max()) * _minutenJeSekunde * Zugabe;
    }

    /// <summary>Hält ein gebuchter Wagen diesen Parkenden auf?</summary>
    bool Gesperrt(T ich)
    {
        if (_gebucht.Count == 0) return false;
        var vorlauf = Vorlauf(_bild.TryGetValue(ich, out var b) && b.Phase is not null ? b.Platz : null);
        foreach (var g in _gebucht.Values) if (Braucht(g.Zeiten, _jetzt, vorlauf)) return true;
        return false;
    }

    private Dictionary<T, (IReadOnlyList<Bahnpunkt> Bahn, List<(double Von, double Bis)> Zeiten, bool Sichtbar)> _gebucht = new(ReferenceEqualityComparer.Instance), _gebuchtVorher = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, double> _gesperrtSeit = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Dieser Wagen hat eine Fahrt gebucht, auf dieser Bahn: jedes Bild nach <see cref="KernBeginnt"/> und vor den Bewegungen, auch wenn er noch nicht losgefahren oder nicht zu sehen
    /// ist. Seine Durchfahrten werden je Bahn nur einmal gerechnet.
    /// </summary>
    /// <param name="sichtbar">Er ist im Bild schon auf dieser Fahrt zu sehen.</param>
    public void GebuchtMelden(T wagen, IReadOnlyList<Bahnpunkt> bahn, double jetzt, bool sichtbar = false)
    {
        _jetzt = jetzt;
        var zeiten = _gebuchtVorher.TryGetValue(wagen, out var alt) && ReferenceEquals(alt.Bahn, bahn) ? alt.Zeiten : Durchfahrten(bahn, Zufahrt.Ende);
        _gebucht[wagen] = (bahn, zeiten, sichtbar);
        GebuchterKommt |= Braucht(zeiten, jetzt, GebuchtVorher);
    }

    static bool Braucht(List<(double Von, double Bis)> zeiten, double jetzt, double vorlauf)
    {
        foreach (var (von, bis) in zeiten) if (jetzt >= von - vorlauf && jetzt <= bis) return true;
        return false;
    }

    /// <summary>
    /// Von wann bis wann (Minuten) die gebuchte Bahn eine Zufahrt mit diesem Ende braucht, je Durchfahrt (hin und heim): auf den letzten 45 m davor und bis 20 m dahinter. Leer: Sie
    /// führt nicht auf 6 m heran.
    /// </summary>
    internal static List<(double Von, double Bis)> Durchfahrten(IReadOnlyList<Bahnpunkt> bahn, Vector2 ort)
    {
        const double Nah = 6, Vorher = 45, Danach = 20, Schritt = 0.5;
        var ab = new double[bahn.Count];
        for (var i = 1; i < bahn.Count; i++) ab[i] = ab[i - 1] + Weit(bahn[i - 1].X - bahn[i].X, bahn[i - 1].Z - bahn[i].Z);
        var meter = new List<(double Erster, double Letzter)>();
        for (var i = 1; i < bahn.Count; i++)
        {
            var n = Math.Max(1, (int)Math.Ceiling((ab[i] - ab[i - 1]) / Schritt));
            for (var j = 0; j <= n; j++)
            {
                var t = (double)j / n;
                if (Weit(bahn[i - 1].X + (bahn[i].X - bahn[i - 1].X) * t - ort.X, bahn[i - 1].Z + (bahn[i].Z - bahn[i - 1].Z) * t - ort.Y) > Nah) continue;
                var hier = ab[i - 1] + (ab[i] - ab[i - 1]) * t;
                if (meter.Count > 0 && hier - meter[^1].Letzter <= Vorher + Danach) meter[^1] = (meter[^1].Erster, hier);
                else meter.Add((hier, hier));
            }
        }
        return meter.ConvertAll(m => (Minute(m.Erster - Vorher, false), Minute(m.Letzter + Danach, true)));

        static double Weit(double x, double z) => Math.Sqrt(x * x + z * z);
        // Steht er genau dort (Tor, Brücke, Halt), zählt für den Anfang die Ankunft, für das Ende die Abfahrt
        double Minute(double m, bool spaet)
        {
            if (m <= 0) return bahn[0].Minute;
            if (m >= ab[^1]) return bahn[^1].Minute;
            var i = spaet ? Array.FindLastIndex(ab, a => a <= m) : Array.FindIndex(ab, a => a >= m) - 1;
            return ab[i + 1] - ab[i] < 1e-9 ? bahn[i].Minute : bahn[i].Minute + (bahn[i + 1].Minute - bahn[i].Minute) * (m - ab[i]) / (ab[i + 1] - ab[i]);
        }
    }

    /// <summary>
    /// Darf dieser gebuchte Wagen im Bild erscheinen? Nicht, solange er die Zufahrt braucht und dort noch einer ausparkt: Der fuhr los, bevor die Fahrt gebucht war. Ein gebuchter Wagen
    /// kann nicht warten; er bleibt so lange verborgen und blendet dann auf seiner Bahn ein.
    /// </summary>
    public bool GebuchterErscheint(T wagen, double jetzt)
    {
        if (!_gebucht.TryGetValue(wagen, out var g)) return true;
        foreach (var b in _bild.Values) if (b.Phase == Parkphase.Ausfahrt && Braucht(g.Zeiten, jetzt, Vorlauf(b.Platz))) return false;
        return true;
    }

    /// <summary>
    /// Er parkt schon aus, und ein sichtbarer gebuchter Wagen wäre da, bevor er fertig ist: Dessen Fahrt wurde erst nach seinem Losfahren gebucht (nur bei sehr kurzen Jahren dauert
    /// das Ausparken so lange). Keiner der beiden kann warten; der Ausparkende blendet aus und folgt dem Kern.
    /// </summary>
    public bool Eingeholt(Parkfahrt fahrt, double jetzt)
    {
        if (fahrt.Phase != Parkphase.Ausfahrt) return false;
        double? rest = null;
        foreach (var g in _gebucht.Values)
            if (g.Sichtbar && Braucht(g.Zeiten, jetzt, rest ??= fahrt.Rest * _minutenJeSekunde)) return true;
        return false;
    }

    /// <summary>
    /// Der Parkende will heim (<paramref name="heim"/>): Sperren ihn gebuchte Wagen seit <see cref="GebuchtHoechstens"/> Minuten ohne Lücke? Dann fährt er nicht mehr aus, sondern blendet auf
    /// seinem Platz aus und erscheint dort, wo der Kern ihn hat. Durch den gebuchten Wagen führe er sonst hindurch.
    /// </summary>
    public bool GibtAuf(T ich, bool heim, double jetzt)
    {
        if (!heim || !Gesperrt(ich)) { _gesperrtSeit.Remove(ich); return false; }
        if (!_gesperrtSeit.TryGetValue(ich, out var seit)) _gesperrtSeit[ich] = seit = jetzt;
        return jetzt - seit >= GebuchtHoechstens;
    }

    /// <summary>Wer gerade ein- oder ausparkt (höchstens einer).</summary>
    bool AndererRangiert(T ich) => _bild.Any(b => b.Key != ich && b.Value.Phase is Parkphase.Einfahrt or Parkphase.Ausfahrt);

    bool Heimkehrer(T ich, float naeherAls) => _bild.Any(b => b.Key != ich && b.Value is { Phase: null, Hin: false } n && n.VorEnde - Mehr(n.Typ) < naeherAls);

    /// <summary>
    /// Bis auf wie viele Meter vor dem Ende des Weges darf dieser Ankommende jetzt fahren? Der Erste darf ins Vorfeld bis zum Abzweig, wenn dort kein anderer ist und keiner herausfährt;
    /// das Vorfeld gehört dann ihm, bis er einparkt. Alle anderen stehen hintereinander davor, gleich aus welchem Haus. Wer schon weiter ist, bleibt, wo er ist.
    /// Pferdekarren (<paramref name="typ"/>) stehen in derselben Schlange, mit ihren eigenen Maßen und ihrem eigenen Wartepunkt (<paramref name="ecke"/>: Der Weg führt kurz vor dem Markt um eine scharfe Ecke).
    /// </summary>
    public float Grenze(T ich, float vorEnde, Vector2[] weg, string typ = "Handkarren", bool ecke = false)
    {
        var (warten, vorfeld) = (Marktparkplaetze.WartenVon(typ, ecke), Marktparkplaetze.VorfeldVon(typ));
        var grenze = warten;
        if (_vorfeld != ich)
        {
            grenze = vorfeld;
            var erster = true;
            foreach (var (wer, b) in _bild)
            {
                // Ein breiter Heimkehrer braucht bis hinter die Häuser die ganze Straße: Wer noch weiter draußen ist, lässt ihn erst heraus
                if (wer != ich && b is { Phase: null, Hin: false, Ganz: true } && b.VorEnde - Heck(b.Typ) < Marktparkplaetze.VorfeldVon(b.Typ) + Nachlauf)
                    grenze = Math.Max(grenze, Marktparkplaetze.VorfeldVon(b.Typ) + Nachlauf);
                if (wer == ich || b.Phase is not null || !b.Hin || !Davor(wer, b.VorEnde, ich, vorEnde)) continue;
                var abstand = AbstandVon(typ, b.Typ);
                if (b.VorEnde > Gemeinsam(weg, b.Weg) + abstand) continue;
                erster = false;
                grenze = Math.Max(grenze, b.VorEnde + abstand);
            }
            if (erster && _vorfeld is null && vorEnde <= vorfeld + Fragen && !_bild.Any(b => b.Key != ich && b.Value.Phase == Parkphase.Ausfahrt)
                && !Heimkehrer(ich, vorfeld + Vorbei))
                (_vorfeld, grenze) = (ich, warten);
        }
        return Math.Min(grenze, Math.Max(vorEnde, warten));
    }

    /// <summary>
    /// Kommt an diesem Wagen, der vorn am Abzweig hält, keiner vorbei, der ausparkt und heimfährt? Wer um die Ecke fährt, braucht die ganze Straße; und wer um die Ecke heim muss,
    /// schneidet sie so weit innen, dass ein breites Gespann im Weg ist, das auf einer geraden Straße an ihrem Rand steht.
    /// </summary>
    static bool Sperrt(in Marktbild vorn, in Marktbild parkt) => vorn.Ganz || vorn.Typ != "Handkarren" && !vorn.Ecke && parkt.Ecke;

    bool Davor(T wer, float seins, T ich, float meins) =>
        Math.Abs(seins - meins) > 0.001f ? seins < meins : _nummer.GetValueOrDefault(wer) < _nummer.GetValueOrDefault(ich, int.MaxValue);

    /// <summary>So viele Meter vor dem Ende verlaufen zwei Wege gemeinsam (höchstens 150).</summary>
    float Gemeinsam(Vector2[] a, Vector2[]? b)
    {
        if (b is null || ReferenceEquals(a, b)) return float.MaxValue;
        if (_gemeinsam.TryGetValue((a, b), out var g)) return g;
        if (_gemeinsam.Count > 1024) _gemeinsam.Clear();
        var (la, lb) = (Lang(a), Lang(b));
        for (g = 0; g < 150 && g < la && g < lb && Vector2.Distance(Karrenblende.Verlaengert(a, la - g, la), Karrenblende.Verlaengert(b, lb - g, lb)) < 2.5f;) g += 0.5f;
        return _gemeinsam[(a, b)] = g;
        static float Lang(Vector2[] w) { var l = 0f; for (var i = 1; i < w.Length; i++) l += Vector2.Distance(w[i - 1], w[i]); return l; }
    }

    /// <summary>Stellt einen Ankommenden, dem keiner zusieht (oder der gerade geladen wurde), auf die Straße: nie ins Vorfeld und hinter die, die schon dort stehen.</summary>
    public float Einreihen(T ich, float vorEnde, Vector2[] weg, string typ = "Handkarren")
    {
        if (_vorfeld == ich) _vorfeld = null;
        vorEnde = Math.Max(vorEnde, Marktparkplaetze.VorfeldVon(typ));
        for (var weiter = true; weiter;)
        {
            weiter = false;
            foreach (var (wer, b) in _bild)
                if (wer != ich && b is { Phase: null, Hin: true } && vorEnde - b.VorEnde < AbstandVon(typ, b.Typ) - 0.01f && b.VorEnde - vorEnde < AbstandVon(b.Typ, typ) - 0.01f
                    && b.VorEnde < Gemeinsam(weg, b.Weg) + AbstandVon(typ, b.Typ))
                    (vorEnde, weiter) = (b.VorEnde + AbstandVon(typ, b.Typ), true);
        }
        return vorEnde;
    }

    /// <summary>
    /// Der Platz, auf den dieser Wagen jetzt fahren kann; null: Er wartet noch. Zuerst der zugeteilte. Ist der im Bild noch besetzt, wartet er, bis der dort heimfährt. Hat er keinen
    /// oder bleibt der andere dort stehen, nimmt er den ersten im Bild freien und tauscht mit dem, der dafür vorgesehen war (der steht hinter ihm). Wer nur noch dem Kern
    /// nachfährt (<paramref name="nachzuegler"/>: Der hat ihn schon weitergeschickt), nimmt einfach den ersten freien.
    /// </summary>
    public int? FreierPlatz(T ich, bool nachzuegler)
    {
        nachzuegler |= Stand(ich) == Marktkern.Heim;
        if (!nachzuegler && _vergabe.Erwartet(ich)) return null; // das Bild ist ihm eine Spur voraus
        if (_vergabe.Platz(ich) is { } mein)
        {
            if (Auf(mein, ich) is not { } dort) return mein;
            if (!nachzuegler && Stand(dort) == Marktkern.Heim) return null;
        }
        for (var i = 0; i < Zufahrt.Plaetze.Length; i++)
        {
            if (Auf(i, ich) is not null) continue;
            if (!nachzuegler) _vergabe.Tauschen(ich, i, _kern[ich].Ankunft);
            return i;
        }
        return null;
    }

    /// <summary>Bleibt ein Wagen, den keiner sieht, auf dem Platz, auf dem er schon steht? Ja, solange er keinen anderen, freien zugeteilt hat.</summary>
    public bool BleibtAuf(T ich, int platz) => _vergabe.Platz(ich) is not { } mein || mein == platz || Auf(mein, ich) is not null;

    /// <summary>
    /// Der Wagen steht in der Schlange, und der Kern hat ihn schon fortgeschickt: Kehrt er dort um, ohne geparkt zu haben? Ja, wenn auf allen Plätzen Wagen stehen, die der Kern
    /// dort stehen lässt (der Spieler hat sie nicht heimgeschickt); sonst wird bald einer frei.
    /// </summary>
    /// <param name="fort">Der Kern hat ihn schon zu einem anderen Ziel geschickt (<see cref="Marktschlange.Sonder{T}"/>), gleich, was er hier noch meldet.</param>
    public bool KehrtUm(T ich, bool fort = false)
    {
        if (!fort && Stand(ich) != Marktkern.Heim) return false;
        for (var i = 0; i < Zufahrt.Plaetze.Length; i++)
            if (Auf(i, ich) is not { } dort || _bild[dort].Phase != Parkphase.Stand || Stand(dort) != Marktkern.Steht) return false;
        return true;
    }

    /// <summary>Kann ein Umkehrer (er ist in der Schlange ausgeblendet) hier auf der Gegenspur erscheinen? Nicht, solange dort einer fährt oder jemand rangiert.</summary>
    /// Und nicht, solange ein breites Gespann durchs Vorfeld zum Abzweig rollt: Es braucht die Straße für sich.
    public bool KehreFrei(T ich, float vorEnde, string typ = "Handkarren") => float.IsFinite(vorEnde) && !GebuchterKommt && !AndererRangiert(ich)
        && !(_vorfeld is not null && _vorfeld != ich && _bild.TryGetValue(_vorfeld, out var v) && v.Ganz && v.VorEnde > Marktparkplaetze.WartenVon(v.Typ, v.Ecke) + Rand
             && vorEnde < Marktparkplaetze.VorfeldVon(v.Typ) + Vorbei)
        && !_bild.Any(b => b.Key != ich && b.Value is { Phase: null, Hin: false } n
        && Math.Abs(n.VorEnde - vorEnde) < Abstand + Math.Max(AbstandVon(typ, n.Typ), AbstandVon(n.Typ, typ)));

    /// <summary>
    /// Ein Wagen ohne Stellplatz (Pferdekarren) hält vorn auf der Straße, sichtbar, seit Minute <paramref name="seit"/>. Macht er sie jetzt frei? Frühestens nach der Dauer des
    /// Halts im Kern: wenn der Kern ihn heimschickt, oder wenn ein anderer durch will (der Spieler darf ihn dort beliebig lange stehen lassen): einer in der Schlange, oder einer, der
    /// ausparken will und an ihm nicht vorbeikommt (<see cref="Marktbild.Ganz"/>).
    /// </summary>
    public bool MachtFrei(T ich, string typ, double seit, double jetzt, double verweilen) =>
        _vorfeld == ich && _bild.TryGetValue(ich, out var b) && b.VorEnde <= Marktparkplaetze.WartenVon(typ, b.Ecke) + 0.1f && jetzt - seit >= verweilen
        && (Stand(ich) == Marktkern.Heim || Stand(ich) == Marktkern.Steht
            && _bild.Any(a => a.Key != ich && (a.Value is { Phase: null, Hin: true } n && n.VorEnde < Marktanfahrt.WechselAb || a.Value.Phase == Parkphase.Stand && Stand(a.Key) == Marktkern.Heim && Sperrt(b, a.Value))));

    /// <summary>
    /// Ein Wagen ohne Stellplatz hat vorn Platz gemacht (<see cref="MachtFrei"/>) und wartet verborgen, der Kern hat ihn weiter am Markt. Will keiner mehr durch (die Zufahrt ist leer, keiner
    /// rangiert, und keiner will an ihm vorbei, der es nicht kann), darf er an seine Stelle zurück; das Vorfeld gehört ihm dann wieder.
    /// </summary>
    /// <param name="dort">Sein Bild, wenn er dort steht.</param>
    public bool Zurueck(T ich, in Marktbild dort)
    {
        if (_vorfeld is not null && _vorfeld != ich || AndererRangiert(ich)) return false;
        foreach (var (wer, b) in _bild)
            if (wer != ich && (b.Phase is null ? b.VorEnde < Frei : Stand(wer) == Marktkern.Heim && Sperrt(dort, b))) return false;
        _vorfeld = ich;
        return true;
    }

    /// <summary>So viele Meter der Straße müssen dafür leer sein (Meter vor dem Ende): Sonst müsste er gleich wieder weichen.</summary>
    const float Frei = 100f;

    /// <summary>
    /// Bis zu welcher Stelle (Meter vor dem Ende) ein Wartender stehen darf, damit dieser Heimkehrer hinter der Ecke neben ihm Platz hat: Weiter draußen wechselt die Schlange noch auf
    /// ihre Spur. 0: gar nicht (<c>MarktschlangeTests</c> misst alle Paare).
    /// </summary>
    internal static float NebenBis(string heim, string wartend) => (heim, wartend) switch
    {
        ("Pferdekarren", "Handkarren") => 46f,
        ("Pferdekarren", "Pferdekarren") => 45f,
        ("Großer Pferdekarren", "Handkarren") => 41f,
        ("Großer Pferdekarren", "Pferdekarren") => 37f,
        _ => 0f,
    };

    /// <summary>Hier (Meter Zugpunkt vor dem Ende) ist ein Heimkehrer mit dem ganzen Gespann um die Ecke und auf seiner Spur.</summary>
    internal static float NebenAb(string typ) => typ == "Großer Pferdekarren" ? 48f : 44f;

    /// <summary>Zwischen diesen Stellen (Meter Zugpunkt vor dem Ende) fährt ein Heimkehrer gerade in der Wegmitte.</summary>
    const float NachEcke = 28f, SpurBis = 38f;
    /// <summary>Weiter draußen (Meter) erscheint keiner: Dort biegt die Straße wieder ab. Er wartet verborgen, bis die Schlange aufgerückt ist.</summary>
    const float Weitestens = 55f;

    /// <summary>
    /// Wo (Meter Zugpunkt vor dem Ende) ein Wagen ohne Stellplatz auf der Gegenspur erscheint, um heimzufahren. Kommt er um die Ecke an der Schlange nicht vorbei
    /// (<paramref name="ganz"/>), dann gleich hinter der Ecke neben ihr; ist es auch dort zu eng (<see cref="NebenBis"/>), erst hinter ihrem letzten Wagen. Unendlich: Dort ist zurzeit nirgends Platz (<see cref="KehreFrei"/> sagt dann nein).
    /// </summary>
    public float HeimPlatz(T ich, string typ, bool ganz, float mindestens = 0f)
    {
        var platz = Math.Max(mindestens, Marktparkplaetze.HeimVon(Zufahrt, typ));
        if (!ganz) return platz;
        var (neben, dahinter) = (platz, platz);
        var eng = false;
        foreach (var (wer, b) in _bild)
        {
            if (wer == ich || b is not { Phase: null, Hin: true } || b.VorEnde >= Marktanfahrt.WechselAb) continue;
            eng |= b.VorEnde > NebenBis(typ, b.Typ);
            (neben, dahinter) = (Math.Max(neben, NebenAb(typ)), Math.Max(dahinter, b.VorEnde + Heck(b.Typ) + Heck(typ) + 2.5f));
        }
        var ort = eng ? dahinter : Math.Min(neben, dahinter);
        // Nicht mitten in der Ecke und nicht beim Spurwechsel dahinter: Gestreckt aufgestellt stünde das Gespann dort in einem Haus
        return ort <= platz ? platz : ort < NachEcke ? NachEcke : ort > SpurBis && ort < NebenAb(typ) ? NebenAb(typ) : ort <= Weitestens ? ort : float.PositiveInfinity;
    }

    Marktkern Stand(T wagen) => _kern.TryGetValue(wagen, out var k) ? k.Stand : Marktkern.Heim;

    T? Auf(int platz, T ausser)
    {
        foreach (var (wer, b) in _bild) if (wer != ausser && b.Phase is not null && b.Platz == platz) return wer;
        return null;
    }

    /// <summary>Der Wagen steht am Abzweig: Darf er einbiegen, und auf welchen Platz? Das Recht zu rangieren gehört ihm dann sofort.</summary>
    public int? Einfahren(T ich, bool nachzuegler)
    {
        if (_vorfeld != ich || AndererRangiert(ich) || Heimkehrer(ich, Zufahrt.HeimVor + Nachlauf) || FreierPlatz(ich, nachzuegler) is not { } platz) return null;
        Bild(ich, new(Parkphase.Einfahrt, platz, true, 0, null));
        return platz;
    }

    /// <summary>Darf der Parkende losfahren? Nicht, solange ein anderer rangiert oder ein Ankommender durchs Vorfeld rollt; steht der schon am Abzweig, ist neben ihm Platz.</summary>
    public bool DarfAusfahren(T ich) => !Gesperrt(ich) && !AndererRangiert(ich) && (_vorfeld is null || _bild.TryGetValue(_vorfeld, out var v) && !(_bild.TryGetValue(ich, out var b) && Sperrt(v, b)) && !v.Ganz && v.VorEnde <= Marktparkplaetze.WartenVon(v.Typ, v.Ecke) + Rand);
}
