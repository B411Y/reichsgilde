using Reichsgilde;
using KA = Reichsgilde.Karrenausweichen;

/// <summary>
/// Eine Figur geht ihren Weg und weicht Wagen aus, Bild für Bild wie im Spiel (Stadtansicht.Passanten.cs: Laufen; Stadtansicht.Karrenausweichen.cs: WagenAusweichen, KarrenBremsen):
/// Sie entscheidet, tritt zur Seite, bremst und kommt voran. Hilfsklasse für KarrenvorschauTests und KarrenausweichenTests.
/// </summary>
/// <param name="kehrtUm">Sie ist schon zu sehen und bekommt hier einen neuen Weg; so weit steht sie dabei neben ihm.</param>
/// <param name="draussen">Am Ende ihres Weges bleibt sie im Freien stehen (Karrenvorschau.Geher.ZielDraussen).</param>
/// <param name="enge">So weit nur kann sie im Bild zur Seite (Meter rechts der Wegmitte), auch wenn die Vorschau mehr Platz kennt.</param>
sealed class Strassengaenger(Passantenspur.Polylinie weg, Begehbarkeit stadt, int nummer, float start, float geht, float spiel, bool vorschau, float radius = 0.24f, float neben = 0f,
    Karrenvorschau.Marktraum? markt = null, (float X, float Z)? kehrtUm = null, bool draussen = false,
    (float Links, float Rechts)? enge = null)
{
    readonly (float X, float Z) _versatz = kehrtUm ?? (0f, 0f);
    readonly Karrenvorschau.Merkzettel _merk = new();
    readonly KA.Probe[] _proben = new KA.Probe[KA.Sicht + 2];
    readonly (float Links, float Rechts)[] _raum = new (float, float)[KA.Sicht + 2];
    readonly List<KA.Streifen> _nah = new();
    readonly float _tempo = geht * spiel;
    float _strecke = start, _quer = neben, _winkel, _bremse = 1f, _karrenBremse = 1f, _warten, _dt, _zeit, _zug;
    readonly List<float> _wechsel = new(); // wann (Sekunden bei Tempo 1) sie zwischen Gehen und Stehen gewechselt hat
    int _seite = Math.Sign(neben);
    bool _durch, _tritt;
    (float Links, float Rechts, bool Auf)? _grenze;

    internal float Radius => radius;
    /// <summary>Meter auf ihrem Weg.</summary>
    internal float Strecke => _strecke;
    internal bool Steht => _bremse < 0.05f;
    /// <summary>Wie im Spiel: Unter 0,2 zeigt die Figur „Stehen“.</summary>
    internal bool Geht => _bremse >= 0.2f;
    /// <summary>Mehr als zwei Wechsel zwischen Gehen und Stehen in 5 Sekunden (bei Tempo 1).</summary>
    internal bool Unruhig => _wechsel.Skip(2).Select((t, i) => t - _wechsel[i]).Any(d => d <= 5f);
    /// <summary>So oft hat sie zwischen Gehen und Stehen gewechselt.</summary>
    internal int Wechsel => _wechsel.Count;
    /// <summary>So oft ist sie im Stehen nur ein paar Zentimeter zur Seite gerückt (unter 8 cm am Stück).</summary>
    internal int Zuckeln { get; private set; }
    /// <summary>Andere Figuren halten sie auf.</summary>
    internal bool Gehalten { get; set; }
    internal bool AmEnde => _strecke >= weg.Laenge - 0.5f;
    internal (float X, float Z) Ort { get; private set; } = weg.Bei(start);
    /// <summary>Ist sie schon zu sehen? Dicht vor einem Wagen erscheint sie nicht, und solange tritt sie auch nicht zur Seite, sondern steht gleich dort.</summary>
    internal bool Sichtbar { get; private set; } = neben != 0f || kehrtUm is not null;
    public override string ToString() => $"Figur {nummer} ab {start:0.0} m mit {geht} m/s";

    /// <summary>So tief (Meter) steckt ihr Körper in einem Wagen; unter 0: So viel Luft bleibt.</summary>
    internal float Tiefe(Gespannlauf wagen, string typ)
    {
        var (kasten, zug) = Marktparkraum.Huellen(wagen, typ);
        return radius - Math.Min(kasten.Abstand(Ort.X, Ort.Z), zug.Abstand(Ort.X, Ort.Z));
    }

    internal void Weiter(IReadOnlyList<KA.Streifen> wagen, float dt)
    {
        var gang = Passantenspur.Gehen(weg, nummer, weg.Laenge, _strecke, _versatz, false);
        var (x, z, rx, rz) = (gang.Ort.X - gang.Versatz.X, gang.Ort.Z - gang.Versatz.Z, gang.Rechts.X, gang.Rechts.Z);
        var spur = gang.Versatz.X * rx + gang.Versatz.Z * rz;
        var rand = Math.Max(gang.Halb - Passantenspur.Wandabstand, 0f);
        var (links, rechts) = Passantenspur.Platz(_strecke, weg.Laenge, spur, -rand, rand, unterwegs: _versatz != (0f, 0f));
        // Vor den Ständen wie im Bild: der engste Raum hier, 1 m und 2 m voraus
        var stand = markt?.Invoke(x, z, rx, rz, radius);
        for (var v = 1; markt is not null && v <= 2 && _strecke + v <= weg.Laenge; v++)
            if (weg.Bei(_strecke + v) is var o && markt(o.X, o.Z, rx, rz, radius) is { } s && stand is { } h) stand = (Math.Max(h.Links, s.Links), Math.Min(h.Rechts, s.Rechts), h.Auf);
        // und er ändert sich höchstens 1,5 m je Sekunde
        if (stand is { } r) _grenze = _grenze is { } alt ? (Math.Clamp(r.Links, alt.Links - 1.5f * dt, alt.Links + 1.5f * dt), Math.Clamp(r.Rechts, alt.Rechts - 1.5f * dt, alt.Rechts + 1.5f * dt), r.Auf) : r;
        if (_grenze is { Auf: true } f) (links, rechts) = Passantenspur.Platz(_strecke, weg.Laenge, spur, f.Links, f.Rechts, pflaster: true, unterwegs: _versatz != (0f, 0f));
        if (enge is { } n) (links, rechts) = (Math.Min(0f, Math.Max(links, n.Links - spur)), Math.Max(0f, Math.Min(rechts, n.Rechts - spur)));
        _dt = dt;
        var e = Entscheiden(wagen, x, z, rx, rz, spur, spur + links, spur + rechts);
        _seite = e.Seite;

        // Zur Seite und mit den Schultern in diese Richtung, höchstens bis an die Hauswand
        var (wirklich, vorher) = (_tempo * _bremse, _quer);
        // Wer wartet, tritt erst ab 10 cm Restweg zur Seite, dann in einem Zug (wie Stadtansicht.Passanten.cs)
        var wartet = _bremse < 0.2f && e.Aktiv;
        _tritt = wartet && KA.TrittWeiter(_tritt, KA.TrittRest(e.Ziel - spur, _quer, 0f, links, rechts));
        _quer = !Sichtbar && e.Aktiv ? e.Ziel - spur : wartet && !_tritt ? _quer : KA.Schritt(_quer, e.Ziel - spur, e, KA.Seittempo(e, wirklich, _tempo), _winkel, dt);
        var rate = (_quer - vorher) / dt;
        _winkel = Passantenspur.Drehen(_winkel, wirklich > 0.05f && Math.Abs(rate) > 0.01f ? Passantenspur.Ausweichwinkel(wirklich, rate) : 0f,
            dt * (e.Aktiv || !float.IsInfinity(e.Halt) ? Math.Max(1f, wirklich / 1.3f) : 1f));
        var quer = spur + Math.Clamp(_quer, links, rechts);
        var anteil = stadt.Anteil(x, z, x + rx * quer, z + rz * quer);
        Ort = (x + rx * quer * anteil, z + rz * quer * anteil);
        Sichtbar |= !_merk.Verborgen && !KA.ImWagen(_nah, Ort.X, Ort.Z, radius, 5);

        // Vor dem Halt bremsen; nach langem Warten vor einem stehenden Wagen geht sie durch
        var bremse = 1f;
        if (float.IsInfinity(e.Halt)) { if (_bremse > 0.8f) (_warten, _durch) = (0f, false); }
        else if (!_durch)
        {
            bremse = e.Bremse(_tempo);
            if (!e.Steht) _warten = 0f; else if (bremse < 0.3f) _warten += dt * spiel;
            if (_warten >= KA.Geduld) (_durch, bremse) = (true, 1f);
        }
        _karrenBremse = bremse;
        if (Gehalten) bremse = 0f;
        var ging = Geht;
        _bremse = bremse <= _bremse ? bremse : Math.Min(bremse, _bremse + Passantenausweichen.Anfahren * dt);
        _strecke += _tempo * _bremse * dt;
        if (draussen) _strecke = Math.Min(_strecke, weg.Laenge);
        _zeit += dt * spiel;
        if (Geht != ging) _wechsel.Add(_zeit);
        if (Geht || ging) _zug = 0f;
        else if (Math.Abs(_quer - vorher) > 0.001f) _zug += Math.Abs(_quer - vorher);
        else if (_zug > 0f) { if (_zug < 0.08f) Zuckeln++; _zug = 0f; }
    }

    KA.Ergebnis Entscheiden(IReadOnlyList<KA.Streifen> alle, float x, float z, float rx, float rz, float spur, float links, float rechts)
    {
        // Nur Wagen in der Nähe zählen
        _nah.Clear();
        foreach (var w in alle)
            if (MathF.Sqrt((w.X - x) * (w.X - x) + (w.Z - z) * (w.Z - z)) < w.Umkreis + KA.Sicht) _nah.Add(w);
        if (_nah.Count == 0) { _merk.Vergessen(); return new(spur, 0, false, false, float.MinValue, float.MaxValue); }

        var (linksHier, rechtsHier) = (links, rechts);
        var anzahl = 0;
        for (var k = -1; k <= KA.Sicht && _strecke + k <= weg.Laenge; k++)
        {
            var m = _strecke + k;
            var p = new KA.Probe(x + rz * k, z - rx * k, rx, rz); // vor dem Anfang gerade zurück
            if (k != 0 && m >= 0f)
            {
                var (o, vor, nach) = (weg.Bei(m), weg.Bei(Math.Max(m - 1f, 0f)), weg.Bei(Math.Min(m + 1f, weg.Laenge)));
                var (fx, fz) = (nach.X - vor.X, nach.Z - vor.Z);
                var l = MathF.Sqrt(fx * fx + fz * fz);
                p = new(o.X, o.Z, l > 0.01f ? -fz / l : rx, l > 0.01f ? fx / l : rz);
                var halb = Math.Max(weg.Halbbreite(m) - Passantenspur.Wandabstand, 0f);
                if (k > 0) (links, rechts) = (Math.Max(links, -halb), Math.Min(rechts, halb));
            }
            (_proben[anzahl], _raum[anzahl++]) = (p, (links, rechts));
        }
        var proben = _proben.AsSpan(0, anzahl);
        var raum = _raum.AsSpan(0, anzahl);
        var jetzt = spur + _quer;
        var e = KA.Rechnen(proben, _nah, radius, spur, jetzt, links, rechts, _seite, raum);
        var anteil = e.Aktiv ? stadt.Anteil(x, z, x + rx * e.Ziel, z + rz * e.Ziel) : 1f;
        if (anteil < 1f)
        {
            // Dort steht eine Wand: Es gilt der Rand davor
            var wand = e.Ziel * anteil;
            if (wand < 0) links = Math.Max(links, wand); else rechts = Math.Min(rechts, wand);
            for (var k = 0; k < anzahl; k++) raum[k] = wand < 0 ? (Math.Max(raum[k].Links, wand), raum[k].Rechts) : (raum[k].Links, Math.Min(raum[k].Rechts, wand));
            e = KA.Rechnen(proben, _nah, radius, spur, jetzt, links, rechts, _seite, raum, nochmal: true);
        }
        if (!vorschau) return e;
        if (e.Aktiv && _bremse < 0.2f && !_tritt && Math.Abs(e.Ziel - jetzt) < KA.TrittAb) e = e with { Ziel = jetzt };
        var stehHalt = Karrenvorschau.HaltVorStehenden(e, proben, _nah, radius, spur, jetzt, links, rechts, _seite, raum);
        return Karrenvorschau.Pruefen(_merk, new(weg, weg.Laenge, _strecke, nummer, _versatz, radius, jetzt, _tempo, _bremse, _winkel, !Sichtbar, _dt * spiel, _bremse < 0.2f && _karrenBremse > 0.9f, draussen, spiel, linksHier, rechtsHier), e, _nah, proben, stadt, markt, stehHalt);
    }
}
