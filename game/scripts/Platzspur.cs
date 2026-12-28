using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck; // „Rechteck“ ist im Spielprojekt schon vergeben (TooltipLage.cs)

namespace Reichsgilde;

/// <summary>
/// Wie eine Karrenart auf ihrem Weg über einen Marktplatz fährt (Darstellung, ohne Godot): Streift das Gespann auf der rechten Spur Stände, Bänke oder das Marktkreuz, wechselt es
/// davor weich in die Wegmitte und danach zurück. Berührt es nichts, bleibt es auf seiner Spur. Gerechnet einmal je Weg und Richtung, mit derselben Schleppkurve wie im Spiel.
/// Ist auch die Mitte zu eng (lange Gespanne um die Ecke), fährt es dort bis zu einem halben Meter daneben, wenn es so besser vorbeikommt.
/// </summary>
internal sealed class Platzspur
{
    /// <summary>Auf so vielen Metern wechselt der Zugpunkt zwischen Spur und Wegmitte.</summary>
    internal const float Wechsel = 7f;
    /// <summary>Kleinerer Abstand (Meter) als dieser gilt als gestreift.</summary>
    internal const float Frei = 0.1f;
    /// <summary>So weit (Meter) um die Mitte eines Marktplatzes zählt der Weg als „auf dem Platz“ (<see cref="Platzvorfahrt{T}"/>).</summary>
    const float Umkreis = 15f;

    public string Typ { get; }
    public Vector2[] Weg { get; }
    public float Laenge { get; }
    private readonly float _spur;
    private readonly (float Ab, float Bis) _gilt;
    private readonly List<(Vector2 Mitte, List<(string, Huelle)> Sperren)> _maerkte;
    private sealed record Richtung(List<(float Von, float Bis, float Spur)> Mitte, List<(float Von, float Bis, bool Mitte)> Plaetze);
    private Richtung? _hin, _heim;

    /// <summary>Die Strecken über Marktplätze (Meter des Weges) und ob das Gespann dort in der Wegmitte fährt, in dieser Fahrtrichtung.</summary>
    public IReadOnlyList<(float Von, float Bis, bool Mitte)> Plaetze(bool hin) => Fuer(hin).Plaetze;

    /// <param name="maerkte">Je Marktplatz seine Mitte und was darauf steht.</param>
    /// <param name="ab">Erst ab dieser Stelle und nur bis <paramref name="bis"/> (davor und dahinter gilt die Spur vor den Stellplätzen, <see cref="Marktanfahrt"/>).</param>
    public Platzspur(string typ, Vector2[] weg, float laenge, float spur, IEnumerable<(Vector2 Mitte, IReadOnlyList<Huelle> Sperren)> maerkte, float ab = 0f, float bis = float.MaxValue)
    {
        (Typ, Weg, Laenge, _spur) = (typ, weg, laenge, spur);
        _gilt = (ab, Math.Min(bis, laenge));
        _maerkte = maerkte.Select(m => (m.Mitte, m.Sperren.Select(r => ("", r)).ToList())).ToList();
    }

    /// <summary>Nur für die Vorfahrt: feste Strecken, auf denen in beiden Richtungen in der Wegmitte gefahren wird (<see cref="Torspur"/>).</summary>
    public Platzspur(string typ, Vector2[] weg, float laenge, IEnumerable<(float Von, float Bis)> strecken)
    {
        (Typ, Weg, Laenge, _maerkte) = (typ, weg, laenge, new());
        _hin = _heim = new(new(), strecken.Select(s => (s.Von, s.Bis, true)).OrderBy(s => s.Von).ToList());
    }

    Richtung Fuer(bool hin) => hin ? _hin ??= Rechnen(true) : _heim ??= Rechnen(false);

    Richtung Rechnen(bool hin)
    {
        var (weg, laenge, spur) = (Weg, Laenge, _spur);
        var ergebnis = new Richtung(new(), new());
        foreach (var (mitte, liste) in _maerkte)
        {
            float von = float.MaxValue, zu = float.MinValue;
            for (var m = _gilt.Ab; m <= _gilt.Bis; m += 0.5f)
                if (Vector2.Distance(Karrenblende.Verlaengert(weg, m, laenge), mitte) < Umkreis) (von, zu) = (Math.Min(von, m), Math.Max(zu, m));
            if (zu - von < 4f) continue;
            if (spur < 0.5f) { ergebnis.Plaetze.Add((von, zu, true)); continue; } // Umlandkarren fahren immer in der Wegmitte
            if (Streift(liste, von, zu, spur, hin) is not { } r) { ergebnis.Plaetze.Add((von, zu, false)); continue; }
            // Die Wegmitte; nur wenn das Gespann auch dort streift, die beste Spur knapp daneben
            var (beste, wenig) = (spur, r.Meter);
            foreach (var versuch in Daneben)
            {
                var meter = Streift(liste, von, zu, versuch, hin)?.Meter ?? 0f;
                if (meter < wenig - 0.05f) (beste, wenig) = (versuch, meter);
                if (meter <= 0f) break;
            }
            if (beste == spur) { ergebnis.Plaetze.Add((von, zu, false)); continue; }
            ergebnis.Mitte.Add((r.Von, r.Bis, beste));
            (von, zu) = (Math.Min(von, r.Von - Wechsel), Math.Max(zu, r.Bis + Wechsel));
            ergebnis.Plaetze.Add((Math.Max(von, 0f), Math.Min(zu, laenge), true));
        }
        ergebnis.Plaetze.Sort((a, b) => a.Von.CompareTo(b.Von));
        return ergebnis;
    }

    static readonly float[] Daneben = [0f, 0.15f, -0.15f, 0.3f, -0.3f, 0.5f, -0.5f];

    /// <summary>Wo das Gespann auf dieser Spur etwas streift (die Strecke, auf der dabei irgendein Teil von ihm ist) und auf wie vielen Metern (Berühren zählt zehnfach); null, wenn nirgends.</summary>
    (float Von, float Bis, float Meter)? Streift(List<(string, Huelle)> sperren, float von, float zu, float spur, bool hin)
    {
        var (a, b, meter) = (float.MaxValue, float.MinValue, 0f);
        var l = Wegbogen.Gespann(Typ);
        var deichsel = (float)l.Deichsel;
        var lang = deichsel + Karrenblende.HofHin(Typ);
        const float schritt = 0.1f;
        var n = (int)((zu - von + 2 * lang + 6) / schritt);
        for (var i = 0; i <= n; i++)
        {
            var stelle = hin ? von - 3 + i * schritt : zu + 3 - i * schritt; // des Zugpunkts
            var (zug, kurs) = Karrenblende.Zugpunkt(Weg, Laenge, stelle - (hin ? deichsel : -deichsel), hin, deichsel, spur);
            if (!l.Bereit) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); continue; }
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            if (stelle < 0 || stelle > Laenge) continue;
            var abstand = Marktparkraum.Abstand(Marktparkraum.Huellen(l, Typ), sperren, Frei).Abstand;
            if (abstand >= Frei) continue;
            meter += abstand < 0.03f ? 10 * schritt : schritt; // Berühren zählt mehr als knapp vorbei
            (a, b) = (Math.Min(a, hin ? stelle - lang : stelle - 1f), Math.Max(b, hin ? stelle + 1f : stelle + lang));
        }
        return a > b ? null : (a, b, meter);
    }

    /// <summary>Abstand der Spur von der Wegmitte an dieser Stelle des Weges.</summary>
    public float Seite(float stelle, bool hin)
    {
        var seite = _spur;
        foreach (var (von, bis, dort) in Fuer(hin).Mitte)
        {
            var t = Math.Clamp(Math.Max(von - stelle, stelle - bis) / Wechsel, 0f, 1f);
            seite = Math.Min(seite, dort + (_spur - dort) * (t * t * t * (t * (6 * t - 15) + 10)));
        }
        return seite;
    }

    /// <summary>Fährt der Zugpunkt hier nicht auf der gewohnten Spur?</summary>
    public bool Gilt(float meter, bool hin, float deichsel) => Fuer(hin).Mitte.Count > 0 && Seite(meter + (hin ? deichsel : -deichsel), hin) < _spur;

    /// <summary>Zugpunkt und Kurs wie <see cref="Karrenblende.Zugpunkt"/>, auf dem Marktplatz in der Wegmitte.</summary>
    public (Vector2 Zug, Vector2 Kurs) Zugpunkt(float meter, bool hin, float deichsel)
    {
        var vor = hin ? 1f : -1f;
        (Vector2 Zug, Vector2 Kurs) An(float m) => Karrenblende.Zugpunkt(Weg, Laenge, m, hin, deichsel, Seite(m + vor * deichsel, hin));
        var (zug, kurs) = An(meter);
        if (!Gilt(meter, hin, deichsel)) return (zug, kurs);
        // Beim Wechsel zeigt der Kurs dorthin, wohin der Zugpunkt wirklich geht
        var quer = Seite(meter + vor * deichsel + 0.1f, hin) - Seite(meter + vor * deichsel - 0.1f, hin);
        return (zug, Vector2.Normalize(kurs + new Vector2(-kurs.Y, kurs.X) * (quer * vor / 0.2f)));
    }
}

/// <summary>
/// Vorfahrt auf den Marktplätzen (Darstellung, ohne Godot): Wer dort in der Wegmitte fährt, hat neben sich keinen Platz für Gegenverkehr. Wer dem entgegenkommt oder seinen Weg kreuzt, wartet
/// vor dem Platz, bis er vorbei ist; wer länger wartet, kommt zuerst dran. Wer wartet, hält selbst nichts besetzt, darum warten nie zwei aufeinander. Steht der auf dem Platz selbst
/// fest, fährt der Wartende zur Sicherheit nach <see cref="Geduld"/> Sekunden trotzdem los.
/// </summary>
internal sealed class Platzvorfahrt<T> where T : class
{
    /// <summary>So lange (Sekunden) wartet einer höchstens auf Wagen, die sich nicht bewegen.</summary>
    internal const float Geduld = Karrenblende.SonderGeduld;
    /// <summary>So nah (Meter) kommen sich zwei Wege, auf denen sich die Wagen im Weg wären.</summary>
    const float Nah = 3f;
    /// <summary>So viele Meter vorher fragt er, damit er bei freiem Platz nicht anhält; und so viel Luft lässt er davor.</summary>
    const float Fragen = 3f, Luft = 0.5f;

    private readonly Dictionary<T, (Platzspur Spur, int Platz, bool Hin, int Bild, float Stelle, bool Rollt)> _drin = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, (Platzspur Spur, int Platz, bool Hin, int Bild, float Sekunden, int Nummer)> _wartet = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<(Platzspur, int, bool, Platzspur, int, bool), bool> _imWeg = new();
    private int _bild, _naechste;

    /// <summary>Einmal je Bild vor allen Wagen: Wer sich im letzten Bild nicht mehr gemeldet hat (verkauft, geparkt, verborgen), gibt den Platz frei.</summary>
    public void Beginnt()
    {
        _bild++;
        foreach (var k in _drin.Where(d => d.Value.Bild < _bild - 1).Select(d => d.Key).ToList()) _drin.Remove(k);
        foreach (var k in _wartet.Where(d => d.Value.Bild < _bild - 1).Select(d => d.Key).ToList()) _wartet.Remove(k);
    }

    /// <summary>
    /// Bis zu welcher Stelle (gefahrene Meter) darf dieser Wagen? <c>float.MaxValue</c>: Kein Marktplatz hält ihn auf.
    /// </summary>
    /// <param name="gefahren">Wo er ist (vorderer Drehpunkt, Meter ab dem Anfang seiner Fahrt).</param>
    /// <param name="wunsch">Wohin er in diesem Bild will.</param>
    /// <param name="sichtbar">Ist er schon zu sehen? Dann gehört ihm der Platz, auf dem er steht.</param>
    public float Grenze(T ich, Platzspur spur, bool hin, float gefahren, float wunsch, bool sichtbar, float sekunden)
    {
        var (vorn, hinten) = (Karrenblende.HofHeim(spur.Typ), Karrenblende.HofHin(spur.Typ));
        var plaetze = spur.Plaetze(hin);
        for (var i = 0; i < plaetze.Count; i++)
        {
            var nummer = hin ? i : plaetze.Count - 1 - i;
            var platz = plaetze[nummer];
            var (ein, aus) = hin ? (platz.Von, platz.Bis) : (spur.Laenge - platz.Bis, spur.Laenge - platz.Von);
            var stelle = sichtbar ? gefahren : Math.Max(gefahren, wunsch);
            if (stelle - hinten > aus) continue; // schon vorbei
            if (sichtbar && gefahren + vorn > ein) { Hinein(nummer); return float.MaxValue; }
            if (Math.Max(stelle, wunsch) + vorn + Fragen <= ein) break; // noch weit davor
            if (_drin.TryGetValue(ich, out var mein) && mein.Platz == nummer && ReferenceEquals(mein.Spur, spur)) { Hinein(nummer); return float.MaxValue; } // er darf schon
            var schon = _wartet.TryGetValue(ich, out var w) && w.Platz == nummer && ReferenceEquals(w.Spur, spur);
            var (versperrt, rollt) = (false, false);
            foreach (var (wer, d) in _drin)
                if (wer != ich && ImWeg(spur, nummer, hin, d.Spur, d.Platz, d.Hin)) (versperrt, rollt) = (true, rollt | d.Rollt);
            foreach (var (wer, d) in _wartet)
                if (wer != ich && (!schon || d.Nummer < w.Nummer) && ImWeg(spur, nummer, hin, d.Spur, d.Platz, d.Hin)) versperrt = true;
            var gewartet = schon ? w.Sekunden + (rollt ? 0f : sekunden) : 0f;
            if (!versperrt || gewartet > Geduld) { Hinein(nummer); return float.MaxValue; }
            _drin.Remove(ich);
            _wartet[ich] = (spur, nummer, hin, _bild, gewartet, schon ? w.Nummer : _naechste++);
            return ein - vorn - Luft;
        }
        _drin.Remove(ich);
        _wartet.Remove(ich);
        return float.MaxValue;

        void Hinein(int nummer)
        {
            var rollt = !_drin.TryGetValue(ich, out var alt) || Math.Abs(alt.Stelle - gefahren) > 1e-4f;
            _drin[ich] = (spur, nummer, hin, _bild, gefahren, rollt);
            _wartet.Remove(ich);
        }
    }

    /// <summary>Sind sich zwei Fahrten über einen Platz im Weg? Nur, wenn mindestens eine in der Wegmitte fährt und die andere nicht in dieselbe Richtung geht.</summary>
    bool ImWeg(Platzspur a, int i, bool hinA, Platzspur b, int j, bool hinB)
    {
        var (pa, pb) = (a.Plaetze(hinA)[i], b.Plaetze(hinB)[j]);
        if (!pa.Mitte && !pb.Mitte) return false;
        var schluessel = (a, i, hinA, b, j, hinB);
        if (_imWeg.TryGetValue(schluessel, out var bekannt)) return bekannt;
        if (_imWeg.Count > 2048) _imWeg.Clear();
        var imWeg = false;
        for (var m = pa.Von; m <= pa.Bis && !imWeg; m += 1f)
            for (var n = pb.Von; n <= pb.Bis && !imWeg; n += 1f)
            {
                var (p, q) = (Karrenblende.Verlaengert(a.Weg, m, a.Laenge), Karrenblende.Verlaengert(b.Weg, n, b.Laenge));
                if (Vector2.DistanceSquared(p, q) > Nah * Nah) continue;
                var (u, v) = (Kurs(a, m, hinA), Kurs(b, n, hinB));
                imWeg = Vector2.Dot(u, v) < 0.3f;
            }
        return _imWeg[schluessel] = imWeg;
        static Vector2 Kurs(Platzspur s, float m, bool hin)
        {
            var d = Karrenblende.Verlaengert(s.Weg, m + 0.5f, s.Laenge) - Karrenblende.Verlaengert(s.Weg, m - 0.5f, s.Laenge);
            return d.LengthSquared() < 1e-6f ? Vector2.Zero : Vector2.Normalize(d) * (hin ? 1f : -1f);
        }
    }
}
