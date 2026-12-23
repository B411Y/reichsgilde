using System.Numerics;

namespace Reichsgilde;

/// <summary>Was der Kern mit einem Wagen an dieser Zufahrt gerade vorhat: kommt an, verweilt oder handelt dort, steht dort auf Befehl des Spielers, ist auf dem Heimweg oder daheim.</summary>
internal enum Marktkern { Kommt, Steht, Heim }

/// <summary>
/// Wo ein Wagen im Bild an der Zufahrt ist. <paramref name="Phase"/> und <paramref name="Platz"/>: er parkt (sonst null). Auf der Straße zählt <paramref name="VorEnde"/>: so viele
/// Meter ist sein Zugpunkt vor dem Ende des Weges, <paramref name="Hin"/> dem Markt zu oder von ihm fort. <paramref name="Weg"/>: der Weg, auf dem er fährt, vom Hof zum Markt.
/// <paramref name="Typ"/>: die Karrenart, nach deren Maßen Abstand gehalten wird. <paramref name="Ganz"/>: Er braucht vor dem Markt die ganze Straße (<see cref="Marktanfahrt.Ausholen"/>).
/// </summary>
internal readonly record struct Marktbild(Parkphase? Phase, int Platz, bool Hin, float VorEnde, Vector2[]? Weg, string Typ = "Handkarren", bool Ganz = false);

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

    public void KernBeginnt() => _kern.Clear();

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
            if (!_nummer.ContainsKey(wagen)) _nummer[wagen] = _naechste++;
            if (_vorfeld == wagen && (b.Phase is not null || !b.Hin)) _vorfeld = null;
            return;
        }
        _bild.Remove(wagen);
        _nummer.Remove(wagen);
        if (_vorfeld == wagen) _vorfeld = null;
    }

    /// <summary>Vergisst Wagen, die es im Bild nicht mehr gibt (Betrieb verkauft, Haus erloschen).</summary>
    public void BildAufraeumen(Func<T, bool> gibtEs)
    {
        foreach (var w in _bild.Keys.Where(k => !gibtEs(k)).ToList()) Bild(w, null);
    }

    /// <summary>Wer gerade ein- oder ausparkt (höchstens einer).</summary>
    bool AndererRangiert(T ich) => _bild.Any(b => b.Key != ich && b.Value.Phase is Parkphase.Einfahrt or Parkphase.Ausfahrt);

    bool Heimkehrer(T ich, float naeherAls) => _bild.Any(b => b.Key != ich && b.Value is { Phase: null, Hin: false } n && n.VorEnde - Mehr(n.Typ) < naeherAls);

    /// <summary>
    /// Bis auf wie viele Meter vor dem Ende des Weges darf dieser Ankommende jetzt fahren? Der Erste darf ins Vorfeld bis zum Abzweig, wenn dort kein anderer ist und keiner herausfährt;
    /// das Vorfeld gehört dann ihm, bis er einparkt. Alle anderen stehen hintereinander davor, gleich aus welchem Haus. Wer schon weiter ist, bleibt, wo er ist.
    /// Pferdekarren (<paramref name="typ"/>) stehen in derselben Schlange, mit ihren eigenen Maßen und ihrem eigenen Wartepunkt.
    /// </summary>
    public float Grenze(T ich, float vorEnde, Vector2[] weg, string typ = "Handkarren")
    {
        var (warten, vorfeld) = (Marktparkplaetze.WartenVon(typ), Marktparkplaetze.VorfeldVon(typ));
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
    public bool KehrtUm(T ich)
    {
        if (Stand(ich) != Marktkern.Heim) return false;
        for (var i = 0; i < Zufahrt.Plaetze.Length; i++)
            if (Auf(i, ich) is not { } dort || _bild[dort].Phase != Parkphase.Stand || Stand(dort) != Marktkern.Steht) return false;
        return true;
    }

    /// <summary>Kann ein Umkehrer (er ist in der Schlange ausgeblendet) hier auf der Gegenspur erscheinen? Nicht, solange dort einer fährt oder jemand rangiert.</summary>
    public bool KehreFrei(T ich, float vorEnde, string typ = "Handkarren") => !AndererRangiert(ich) && !_bild.Any(b => b.Key != ich && b.Value is { Phase: null, Hin: false } n
        && Math.Abs(n.VorEnde - vorEnde) < Abstand + Math.Max(AbstandVon(typ, n.Typ), AbstandVon(n.Typ, typ)));

    /// <summary>
    /// Ein Wagen ohne Stellplatz (Pferdekarren) hält vorn auf der Straße, sichtbar, seit Minute <paramref name="seit"/>. Macht er sie jetzt frei? Frühestens nach der Dauer des
    /// Halts im Kern: wenn der Kern ihn heimschickt, oder wenn ein anderer durch will (der Spieler darf ihn dort beliebig lange stehen lassen): einer in der Schlange, oder einer, der
    /// ausparken will und an ihm nicht vorbeikommt (<see cref="Marktbild.Ganz"/>).
    /// </summary>
    public bool MachtFrei(T ich, string typ, double seit, double jetzt, double verweilen) =>
        _vorfeld == ich && _bild.TryGetValue(ich, out var b) && b.VorEnde <= Marktparkplaetze.WartenVon(typ) + 0.1f && jetzt - seit >= verweilen
        && (Stand(ich) == Marktkern.Heim || Stand(ich) == Marktkern.Steht
            && _bild.Any(a => a.Key != ich && (a.Value is { Phase: null, Hin: true } n && n.VorEnde < Marktanfahrt.WechselAb || b.Ganz && a.Value.Phase == Parkphase.Stand && Stand(a.Key) == Marktkern.Heim)));

    /// <summary>
    /// Wo (Meter Zugpunkt vor dem Ende) ein Wagen ohne Stellplatz auf der Gegenspur erscheint, um heimzufahren. Passt er an der Schlange nicht vorbei (<paramref name="ganz"/>), dann erst
    /// hinter ihrem letzten Wagen.
    /// </summary>
    public float HeimPlatz(T ich, string typ, bool ganz, float mindestens = 0f)
    {
        var platz = Math.Max(mindestens, Marktparkplaetze.HeimVon(Zufahrt, typ));
        if (ganz)
            foreach (var (wer, b) in _bild)
                if (wer != ich && b is { Phase: null, Hin: true } && b.VorEnde < Marktanfahrt.WechselAb) platz = Math.Max(platz, b.VorEnde + Heck(b.Typ) + Heck(typ) + 1f);
        return platz;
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
    public bool DarfAusfahren(T ich) => !AndererRangiert(ich) && (_vorfeld is null || _bild.TryGetValue(_vorfeld, out var v) && !v.Ganz && v.VorEnde <= Marktparkplaetze.WartenVon(v.Typ) + Rand);
}
