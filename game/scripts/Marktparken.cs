namespace Reichsgilde;

/// <summary>
/// Wer bekommt welchen Stellplatz? Entschieden wird allein nach der Ankunft im Kern (Spielminute, bei Gleichstand der feste Name des Wagens), für alle Häuser gleich:
/// der niedrigste Platz, der dann frei ist, sonst der, der zuerst frei wird. Kamera, Bildrate und Tempo ändern daran nichts, denn gerechnet wird mit Spielminuten
/// und in der Reihenfolge der Ankunft, nicht in der des Bildes. Reine Darstellung, der Kern merkt davon nichts.
/// </summary>
internal sealed class Marktvergabe<T> where T : class
{
    /// <summary>So lange (Spielminuten) bleibt ein Platz nach der Abfahrt im Kern noch reserviert: Das Bild fährt ein und aus und läuft dem Kern nach.</summary>
    internal const long Raeumen = 60;

    private readonly long[] _freiAb;
    private readonly T?[] _haelt;
    private readonly Dictionary<T, (long Ankunft, string Rang, bool Bleibt)> _erwartet = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<T, (int Platz, long Ankunft)> _platz = new(ReferenceEqualityComparer.Instance);
    private readonly List<(long Ankunft, string Rang, T Wagen)> _faellig = new();

    public Marktvergabe(int plaetze)
    {
        _freiAb = new long[plaetze];
        _haelt = new T?[plaetze];
        Array.Fill(_freiAb, long.MinValue);
    }

    /// <summary>Ist diese Ankunft noch nicht (so) angemeldet und hat sie noch keinen Platz?</summary>
    public bool Fehlt(T wagen, long ankunft, bool bleibt) =>
        !(_platz.TryGetValue(wagen, out var p) && p.Ankunft == ankunft) && !(_erwartet.TryGetValue(wagen, out var e) && e.Ankunft == ankunft && e.Bleibt == bleibt);

    /// <summary>Ist der Wagen angemeldet, im Kern aber noch nicht da?</summary>
    public bool Erwartet(T wagen) => _erwartet.ContainsKey(wagen);

    /// <summary>Der Wagen ist im Kern zum Markt unterwegs oder steht dort (eine verschobene Ankunft gilt). <paramref name="bleibt"/>: Er steht dort schon auf Befehl des Spielers;
    /// sein Platz ist gleich gehalten.</summary>
    public void Anmelden(T wagen, long ankunft, string rang, bool bleibt = false)
    {
        if (_platz.TryGetValue(wagen, out var p) && p.Ankunft == ankunft) return;
        _erwartet[wagen] = (ankunft, rang, bleibt);
    }

    /// <summary>Der Spieler lässt den Wagen am Markt stehen: Der Platz bleibt seiner, bis er ihn wegschickt.</summary>
    public void Halten(T wagen, bool haelt, double jetzt)
    {
        if (!_platz.TryGetValue(wagen, out var p)) return;
        if (haelt) _haelt[p.Platz] = wagen;
        else if (_haelt[p.Platz] == wagen) (_haelt[p.Platz], _freiAb[p.Platz]) = (null, Math.Max(_freiAb[p.Platz], (long)jetzt + Raeumen));
    }

    /// <summary>Vergibt die Plätze aller, die bis <paramref name="jetzt"/> angekommen sind, der Reihe nach.</summary>
    public void Vergeben(double jetzt, long verweilen)
    {
        _faellig.Clear();
        foreach (var (wagen, e) in _erwartet) if (e.Ankunft <= jetzt) _faellig.Add((e.Ankunft, e.Rang, wagen));
        if (_faellig.Count == 0) return;
        _faellig.Sort(static (a, b) => a.Ankunft != b.Ankunft ? a.Ankunft.CompareTo(b.Ankunft) : string.CompareOrdinal(a.Rang, b.Rang));
        foreach (var (ankunft, _, wagen) in _faellig)
        {
            _erwartet.Remove(wagen, out var angemeldet);
            if (_platz.TryGetValue(wagen, out var alt) && _haelt[alt.Platz] == wagen) _haelt[alt.Platz] = null; // der Platz seiner vorigen Fahrt
            var platz = -1;
            for (var i = 0; i < _freiAb.Length && platz < 0; i++) if (_haelt[i] is null && _freiAb[i] <= ankunft) platz = i;
            if (platz < 0) // alle besetzt: hinter dem, der zuerst fertig ist
                for (var i = 0; i < _freiAb.Length; i++) if (_haelt[i] is null && (platz < 0 || _freiAb[i] < _freiAb[platz])) platz = i;
            if (platz < 0) { _platz.Remove(wagen); continue; } // überall lässt der Spieler einen stehen
            _freiAb[platz] = Math.Max(ankunft, _freiAb[platz]) + verweilen + Raeumen;
            _platz[wagen] = (platz, ankunft);
            if (angemeldet.Bleibt) _haelt[platz] = wagen;
        }
    }

    /// <summary>Der Wagen nimmt diesen Platz (er steht im Bild vorn in der Schlange, der Platz ist frei). Wer ihn hielt oder zuletzt bekam, erhält dafür den bisherigen Platz dieses
    /// Wagens; hatte der keinen, ist der andere ohne Platz und wird neu angemeldet.</summary>
    public void Tauschen(T wagen, int platz, long ankunft)
    {
        var (hatte, haelt) = (_platz.TryGetValue(wagen, out var alt), false);
        if (hatte && alt.Platz == platz) return;
        if (hatte && _haelt[alt.Platz] == wagen) (_haelt[alt.Platz], haelt) = (null, true);
        var anderer = _haelt[platz];
        if (anderer is null)
            foreach (var (w, p) in _platz)
                if (w != wagen && p.Platz == platz && (anderer is null || p.Ankunft > _platz[anderer].Ankunft)) anderer = w;
        if (anderer is not null)
        {
            var bleibt = _haelt[platz] == anderer;
            _haelt[platz] = null;
            if (!hatte) _platz.Remove(anderer);
            else
            {
                _platz[anderer] = (alt.Platz, _platz[anderer].Ankunft);
                if (bleibt && _haelt[alt.Platz] is null) _haelt[alt.Platz] = anderer;
            }
        }
        _platz[wagen] = (platz, ankunft);
        _erwartet.Remove(wagen);
        if (haelt) _haelt[platz] = wagen;
    }

    public int? Platz(T wagen) => _platz.TryGetValue(wagen, out var p) ? p.Platz : null;

    /// <summary>Vergisst Wagen, die es nicht mehr gibt.</summary>
    public void Aufraeumen(Func<T, bool> gibtEs, double jetzt)
    {
        foreach (var w in _erwartet.Keys.Where(k => !gibtEs(k)).ToList()) _erwartet.Remove(w);
        foreach (var w in _platz.Keys.Where(k => !gibtEs(k)).ToList()) { Halten(w, false, jetzt); _platz.Remove(w); }
    }
}

internal enum Parkphase { Einfahrt, Stand, Ausfahrt }

/// <summary>
/// Ein Wagen beim Parken: Er verlässt am Wartepunkt die Spur, fährt vorwärts in seinen Platz, steht dort sichtbar und fährt vorwärts wieder auf die Straße.
/// Gerechnet wird nach Zugweg in festen Schritten, nie nach Bildern; gleiches Bild bei jeder Bildrate und jedem Tempo.
/// </summary>
internal sealed class Parkfahrt
{
    /// <summary>Tempo beim Rangieren bei Spieltempo 1 (Meter je Sekunde): zügiges Gehen; an den Enden langsamer. Obergrenze des Auftrags: 4 m/s.</summary>
    internal const double Rangiertempo = 2.0;
    const double Spurtempo = 1.0, Beschleunigung = 0.5, Anrollen = 0.35;

    public Marktzufahrt Zufahrt { get; }
    public Marktparkplatz Platz { get; }
    public Parkphase Phase { get; private set; }
    public double Meter { get; private set; }
    /// <summary>Spielminute, seit der er steht.</summary>
    public double StehtSeit { get; private set; }
    /// <summary>Wie schnell er im letzten Bild rollte (Meter je Sekunde bei Spieltempo 1).</summary>
    public double Tempo { get; private set; }
    public bool Rangiert => Phase != Parkphase.Stand;
    private Parkbahn _bahn;
    /// <summary>Wo der Zugpunkt in <paramref name="weiter"/> Metern ist, höchstens am Ende der Bahn.</summary>
    internal (double X, double Z, double KursX, double KursZ) Voraus(double weiter) => _bahn.Bei(Math.Min(Meter + weiter, _bahn.Laenge));

    private Parkfahrt(Marktzufahrt z, Marktparkplatz p, Parkphase phase, double seit) =>
        (Zufahrt, Platz, Phase, StehtSeit, _bahn) = (z, p, phase, seit, Marktparkplaetze.Einfahrt(z, p));

    /// <summary>Beginnt die Einfahrt; der Zugpunkt steht am Wartepunkt.</summary>
    public static Parkfahrt Einfahren(Marktzufahrt z, Marktparkplatz p) => new(z, p, Parkphase.Einfahrt, 0);

    /// <summary>Steht schon (keiner sah zu); stellt das Gespann in den Platz.</summary>
    public static Parkfahrt Stehend(Marktzufahrt z, Marktparkplatz p, Gespannlauf l, double seit)
    {
        Marktparkplaetze.Hinstellen(l, z, p);
        return new(z, p, Parkphase.Stand, seit);
    }

    /// <summary>
    /// Ein Bild. <paramref name="sekunden"/>: Bildzeit mal Spieltempo (0 in der Pause). Losfahren darf er, wenn der Kern ihn heimschickt (<paramref name="heim"/>), er so lange
    /// zu sehen war wie im Kern (<paramref name="verweilen"/> Spielminuten) und kein anderer rangiert (<paramref name="frei"/>). Wahr, sobald er zurück auf der Straße ist.
    /// </summary>
    public bool Weiter(Gespannlauf l, double sekunden, double jetzt, bool heim, bool frei, double verweilen)
    {
        Tempo = 0;
        if (Phase == Parkphase.Stand)
        {
            if (!heim || !frei || sekunden <= 0 || jetzt - StehtSeit < verweilen) return false;
            (Phase, Meter, _bahn) = (Parkphase.Ausfahrt, 0, Marktparkplaetze.Ausfahrt(Zufahrt, Platz));
        }
        var (vorher, rest) = (Meter, sekunden);
        while (rest > 1e-9 && Meter < _bahn.Laenge - 1e-9)
        {
            var bis = Math.Min(_bahn.Laenge, (Math.Floor(Meter / Marktparkraum.Schritt + 1e-6) + 1) * Marktparkraum.Schritt);
            var v = TempoBei(Phase, Meter, _bahn.Laenge);
            if ((bis - Meter) / v > rest) bis = Meter + v * rest;
            rest -= (bis - Meter) / v;
            Meter = bis;
            Marktparkraum.Ziehen(l, _bahn, Meter);
        }
        if (sekunden > 0) Tempo = (Meter - vorher) / sekunden;
        if (Meter < _bahn.Laenge - 1e-9) return false;
        if (Phase == Parkphase.Ausfahrt) return true;
        (Phase, StehtSeit) = (Parkphase.Stand, jetzt);
        return false;
    }

    /// <summary>So viele Sekunden (bei Spieltempo 1) braucht er für die Ausfahrt aus diesem Platz.</summary>
    internal static double Ausfahrtdauer(Marktzufahrt z, Marktparkplatz p) => Dauer(0, Marktparkplaetze.Ausfahrt(z, p).Laenge);

    /// <summary>So viele Sekunden (bei Spieltempo 1) braucht er noch, bis er zurück auf der Straße ist; nur beim Ausfahren.</summary>
    internal double Rest => Dauer(Meter, _bahn.Laenge);

    // dieselben Schritte wie in Weiter
    private static double Dauer(double meter, double laenge)
    {
        var sekunden = 0.0;
        while (meter < laenge - 1e-9)
        {
            var bis = Math.Min(laenge, (Math.Floor(meter / Marktparkraum.Schritt + 1e-6) + 1) * Marktparkraum.Schritt);
            sekunden += (bis - meter) / TempoBei(Parkphase.Ausfahrt, meter, laenge);
            meter = bis;
        }
        return sekunden;
    }

    /// <summary>Wie schnell (Meter je Sekunde bei Spieltempo 1) er auf einer <paramref name="laenge"/> Meter langen Ein- oder Ausfahrt bei <paramref name="meter"/> rollt.</summary>
    internal static double TempoBei(Parkphase phase, double meter, double laenge)
    {
        var (an, aus) = phase == Parkphase.Einfahrt ? (Spurtempo, Anrollen) : (Anrollen, Spurtempo);
        return Math.Min(Rangiertempo, Math.Min(Math.Sqrt(an * an + 2 * Beschleunigung * meter), Math.Sqrt(aus * aus + 2 * Beschleunigung * Math.Max(0, laenge - meter))));
    }
}
