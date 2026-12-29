using System.Numerics;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Was am Anfang bzw. Ende einer gebuchten Fahrt ist: davon hängt ab, ob der Wagen dort ein- und ausblendet.</summary>
internal enum Fahrtende
{
    /// <summary>Ein Betrieb: Er erscheint bzw. verschwindet am Haus.</summary>
    Hof,
    /// <summary>Ein alter Marktplatz oder der Hafen: Er blendet dort ein und aus.</summary>
    Handelsort,
    /// <summary>Ein Halt am Platz mit Ringfahrbahn: Er bleibt zu sehen.</summary>
    Halt,
}

/// <summary>
/// Eine gebuchte Fahrt im Bild (Darstellung, ohne Godot, damit die Tests dieselbe Rechnung prüfen wie das Spiel): Der Zugpunkt steht zu jeder Minute dort, wo
/// <see cref="Stadtwirtschaft.Karrenbahn"/> ihn hat. Feste Punkte (enge Straße, Ring, Halte) bleiben, wie sie sind; dazwischen liegen Eckpunkte auf der Straßenmitte,
/// die wie auf jeder Straße nach rechts versetzt und an Ecken ausgerundet werden (<see cref="Karrenblende.Zugpunkt"/>).
/// <para>
/// Ort und Haltung des Gespanns hängen nur an der Minute, nicht an den Bildern davor: Die Schleppkurve ist einmal über die ganze Fahrt gerechnet
/// (<see cref="Stellen"/>). Darum steht der Wagen nach dem Laden, Vorspulen oder Tempowechsel genau so da wie ohne.
/// </para>
/// </summary>
internal sealed class Buchungsfahrt
{
    /// <summary>Abstand (Meter) der Punkte außerhalb der festen Stücke; so dicht liegen auch die festen.</summary>
    const float Abtastung = 0.25f;
    /// <summary>Auf so vielen Metern gleitet der Versatz auf den des festen Stücks.</summary>
    internal const float Gleiten = 8f;
    /// <summary>So viel (Meter) ändert sich der Versatz auf <see cref="Gleiten"/> Metern höchstens.</summary>
    const float SpurGleiten = 0.7f;
    /// <summary>So weit (Meter) vom Hof (und von einem Handelsort) gilt der schmale Versatz.</summary>
    const float HofSchmal = 16f;
    /// <summary>So weit (Meter) vor und hinter einer scharfen Rechtskurve gilt der schmale Versatz.</summary>
    const float EckeSchmal = 2f;
    /// <summary>Weiter als so viele Meter neben der Straßenmitte beginnt kein festes Stück.</summary>
    const float VersatzHoechstens = 3f;
    /// <summary>Beim Zurücksetzen verliert sich der Rest zwischen gezogener und fester Haltung auf so vielen Metern.</summary>
    const float RestMeter = 1f;
    /// <summary>So wenig (Meter) bewegt er sich, während er am Halt steht (Rundung).</summary>
    const float HaltMeter = 0.002f;
    /// <summary>Alle so vielen Punkte ist die Haltung des Gespanns gemerkt.</summary>
    const int Merkabstand = 4;

    private readonly record struct Punkt(Vector2 Ort, Vector2 Kurs, double Minute, float Meter, bool Zurueck, bool Fest, float Mitte = float.NaN); // Mitte: bei wie vielen Metern der Straßenmitte seines freien Stücks

    private readonly List<Punkt> _punkte = new();
    private readonly Gespannlauf[] _haltungen;
    private readonly float[] _rest;
    private readonly float _von, _bis;
    private readonly (double Von, double Bis)? _verborgen;
    private readonly bool _amHalt;
    private readonly List<(float Von, float Bis)> _abschnitte = new();
    private readonly string _typ;
    private readonly Dictionary<int, (Torspur Spur, float Versatz, float Laenge)> _durchTore = new(); // je freiem Stück
    private int _stuecke;
    private readonly List<(Torspur Spur, float Versatz, int Von, int Bis)> _tore = new();

    /// <param name="bahn">Die Bahn des Kerns (<see cref="Stadtwirtschaft.Karrenbahn"/>).</param>
    /// <param name="typ">Karrenart.</param>
    /// <param name="bauart">Ein Gespann dieser Bauart (Maße der Schleppkurve).</param>
    /// <param name="spur">Versatz nach rechts außerhalb der festen Stücke.</param>
    /// <param name="start">Was am Anfang ist.</param>
    /// <param name="ende">Was am Ende ist.</param>
    /// <param name="tor">So lange (Minuten) wartet er verborgen vor dem Stadttor.</param>
    /// <param name="torspur">Die Spur durch die Stadttore zu einer Straßenmitte in Fahrtrichtung (<see cref="Buchungstore.Fuer"/>). Null: Er fährt dort wie überall.</param>
    /// <param name="ausholen">Rundet die Ecken einer Linie auf der Straßenmitte (Hof, enge Ecken); Anfang und Ende müssen bleiben. Null: Die Linie bleibt.</param>
    internal Buchungsfahrt(IReadOnlyList<Bahnpunkt> bahn, string typ, Gespannlauf bauart, float spur, Fahrtende start, Fahrtende ende, (double Von, double Bis)? tor = null,
        Func<Vector2[], Vector2[]>? ausholen = null, Func<Vector2, float>? spurBei = null,
        Func<Vector2[], (Torspur? Spur, float Versatz)>? torspur = null)
    {
        _verborgen = tor;
        _typ = typ;
        _amHalt = ende == Fahrtende.Halt;
        var frei = new List<(int Von, int Bis)>();
        var mitten = new List<Vector2[]>();
        bahn = OhneKehre(bahn, start == Fahrtende.Hof, ende == Fahrtende.Hof);
        for (var i = 0; i < bahn.Count;)
        {
            var j = i;
            while (j + 1 < bahn.Count && bahn[j + 1].Fest == bahn[i].Fest) j++;
            if (bahn[i].Fest) FestesStueck(bahn, i, j);
            else
            {
                var ab0 = _punkte.Count;
                mitten.Add(FreiesStueck(bahn, i, j, spur, start == Fahrtende.Hof, ende == Fahrtende.Hof, ausholen, spurBei, torspur));
                frei.Add((ab0, _punkte.Count));
            }
            i = j + 1;
        }
        if (ausholen is not null && typ != "Handkarren") AusFestemAusholen(frei, mitten);
        for (var n = 0; n < frei.Count; n++)
        {
            var (von, bis) = frei[n];
            EckenRunden(von, bis);
            if (_durchTore.TryGetValue(n, out var durch)) DurchsTor(von, bis, durch.Spur, durch.Versatz, durch.Laenge);
            ZeitVerteilen(von, bis);
            KursBeruhigen(von, bis);
        }
        var deichsel = (float)bauart.Deichsel;
        (_von, _bis) = Zeigen(typ, deichsel, start, ende);
        (_haltungen, _rest) = Schleppen(bauart);
        // Abschnitte zwischen den Standzeiten: Hinfahrt und Heimfahrt
        var ab = 0f;
        for (var i = 1; i < _punkte.Count; i++)
            if (_punkte[i].Fest && _punkte[i - 1].Fest && _punkte[i].Minute - _punkte[i - 1].Minute > 0.5 && _punkte[i].Meter - _punkte[i - 1].Meter < HaltMeter)
            {
                _abschnitte.Add((ab, _punkte[i].Meter));
                ab = _punkte[i].Meter;
            }
        _abschnitte.Add((ab, Laenge));
    }

    /// <summary>Kein Weg: Es gibt nichts zu zeigen.</summary>
    internal bool Leer => _punkte.Count < 2;

    /// <summary>Der ganze Weg des Zugpunkts (Meter), rückwärts gefahrene mitgezählt.</summary>
    internal float Laenge => _punkte.Count == 0 ? 0f : _punkte[^1].Meter;

    /// <summary>Hin- und Heimfahrt (Meter), getrennt an der Standzeit.</summary>
    internal IReadOnlyList<(float Von, float Bis)> Abschnitte => _abschnitte;

    /// <summary>Von wo bis wo (Meter) er zu sehen ist.</summary>
    internal (float Von, float Bis) Bereich => (_von, _bis);

    /// <summary>So weit rechts der Straßenmitte kommen zwei Große Pferdekarren (je 2,4 m breit) aneinander vorbei.</summary>
    internal const float BreiteSpur = 1.25f;

    /// <summary>
    /// Der Versatz auf den Straßen einer Karte: Auf einer 5 m breiten Straße fährt jeder Wagen so weit rechts, dass zwei sich dort begegnen können, ohne sich zu streifen
    /// (<see cref="BreiteSpur"/>); auf schmaleren bleibt es bei <paramref name="sonst"/>.
    /// </summary>
    internal static Func<Vector2, float> SpurAuf(IEnumerable<Kartenweg> strassen, float sonst)
    {
        var breite = strassen.Where(w => w.BreiteWirksam >= 4 * BreiteSpur && w.Linie.Count > 1).Select(w => w.Verlauf.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray()).ToArray();
        return p =>
        {
            foreach (var linie in breite)
                for (var i = 1; i < linie.Length; i++)
                    if (Abstand(p, linie[i - 1], linie[i]) < 0.5f) return Math.Max(sonst, BreiteSpur);
            return sonst;
        };

        static float Abstand(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return Vector2.Distance(p, a + d * (d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f)));
        }
    }

    // ── Aufbau ───────────────────────────────────────────────────────────────

    private static Vector2 Richtung(double blick) => new((float)Math.Sin(blick * Math.PI / 180), (float)-Math.Cos(blick * Math.PI / 180));
    private static Vector2 Rechts(Vector2 kurs) => new(-kurs.Y, kurs.X);
    private static Vector2 Ort(Bahnpunkt p) => new((float)p.X, (float)p.Z);
    private static float Glatt(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3 - 2 * t); }

    /// <summary>
    /// Die festen Bahnen der Höfe an den engen Straßen beginnen und enden schon am Hof. Liegt der Hofanker des Betriebs in der anderen Richtung, liefe der Zugpunkt erst dorthin und kehrte
    /// auf der Stelle um: Dieses kurze Stück (höchstens 8 m) fällt im Bild weg, der Karren kommt gleich auf der festen Bahn heraus.
    /// </summary>
    private static IReadOnlyList<Bahnpunkt> OhneKehre(IReadOnlyList<Bahnpunkt> bahn, bool vorn, bool hinten)
    {
        var (von, bis) = (0, bahn.Count - 1);
        var (erster, letzter) = (0, bahn.Count - 1);
        while (erster < bahn.Count && !bahn[erster].Fest) erster++;
        while (letzter >= 0 && !bahn[letzter].Fest) letzter--;
        if (erster >= letzter) return bahn;
        bool Kehrt(int hof, int fest, float hinaus)
        {
            var weg = (Ort(bahn[fest]) - Ort(bahn[hof])) * hinaus;
            return weg.Length() is > 0.05f and < 8f && Vector2.Dot(weg, Richtung(bahn[fest].Blick)) < 0;
        }
        if (vorn && Kehrt(0, erster, 1f)) von = erster;
        if (hinten && Kehrt(bis, letzter, -1f)) bis = letzter;
        return von == 0 && bis == bahn.Count - 1 ? bahn : bahn.Skip(von).Take(bis - von + 1).ToList();
    }

    private void Dazu(Vector2 ort, Vector2 kurs, double minute, bool zurueck, bool fest, float mitte = float.NaN)
    {
        var meter = _punkte.Count == 0 ? 0f : _punkte[^1].Meter + Vector2.Distance(_punkte[^1].Ort, ort);
        if (_punkte.Count > 0) minute = Math.Max(minute, _punkte[^1].Minute);
        _punkte.Add(new(ort, kurs, minute, meter, zurueck, fest, mitte));
    }

    private void FestesStueck(IReadOnlyList<Bahnpunkt> bahn, int von, int bis)
    {
        for (var i = von; i <= bis; i++) Dazu(Ort(bahn[i]), Richtung(bahn[i].Blick), bahn[i].Minute, bahn[i].Rueckwaerts, true);
    }

    private Vector2[] FreiesStueck(IReadOnlyList<Bahnpunkt> bahn, int von, int bis, float spurFest, bool amHofLos, bool zumHof, Func<Vector2[], Vector2[]>? ausholen, Func<Vector2, float>? spurBei,
        Func<Vector2[], (Torspur? Spur, float Versatz)>? torspur)
    {
        var stueck = _stuecke++;
        // Die Eckpunkte auf der Straßenmitte, jeder mit Ankunft und Weiterfahrt (vor Tor und Brücke wartet er)
        var ecken = new List<(Vector2 Ort, double An, double Weiter)>();
        void Ecke(Vector2 ort, double minute)
        {
            if (ecken.Count > 0 && Vector2.Distance(ecken[^1].Ort, ort) < 0.02f) ecken[^1] = ecken[^1] with { Weiter = minute };
            else ecken.Add((ort, minute, minute));
        }
        Bahnpunkt? davor = von > 0 ? bahn[von - 1] : null, danach = bis + 1 < bahn.Count ? bahn[bis + 1] : null;
        if (davor is { } d) Ecke(Mitte(d, Ort(bahn[von]), spurFest), d.Minute);
        for (var i = von; i <= bis; i++) Ecke(Ort(bahn[i]), bahn[i].Minute);
        if (danach is { } n) Ecke(Mitte(n, Ort(bahn[bis]), spurFest), n.Minute);
        if (ecken.Count < 2) { foreach (var e in ecken) if (davor is null && danach is null) Dazu(e.Ort, Richtung(bahn[von].Blick), e.An, false, false); return []; }

        var roh = ecken.Select(e => e.Ort).ToArray();
        var linie = ausholen?.Invoke(roh) is { Length: >= 2 } geholt ? AmFestenGerade(roh, geholt, davor is not null, danach is not null) : roh;
        // Wo die Ecken auf der (ausgerundeten) Linie liegen: Dort gelten ihre Minuten, dazwischen fährt er gleichmäßig
        var laenge = 0f;
        var knoten = new List<(float Stelle, double An, double Weiter)>();
        bool Knoten()
        {
            laenge = 0f;
            for (var i = 1; i < linie.Length; i++) laenge += Vector2.Distance(linie[i - 1], linie[i]);
            knoten.Clear();
            for (var i = 0; i < ecken.Count; i++)
            {
                var stelle = i == 0 ? 0f : i == ecken.Count - 1 ? laenge : Math.Max(Naechste(linie, ecken[i].Ort, knoten[^1].Stelle), knoten[^1].Stelle);
                knoten.Add((stelle, ecken[i].An, ecken[i].Weiter));
            }
            return Gleichmaessig(knoten, roh);
        }
        // Ein Bogen mit einer Spitze (er holte über den Hof hinaus aus und kehrte dort um) oder einer, für den die gebuchte Zeit nicht reicht, gilt nicht
        if ((!Knoten() || Spitz(linie, roh)) && linie != roh) { linie = roh; Knoten(); }

        Func<float, float>? rechtsaussen = null;
        if (torspur?.Invoke(linie) is ({ } durch, var versetzt))
        {
            _durchTore[stueck] = (durch, versetzt, laenge);
            if (spurFest > 0) (rechtsaussen, spurBei) = (s => durch.Rechtsaussen(s + versetzt), spurBei ?? (_ => spurFest));
        }
        var breiter = spurBei is null ? null : Spuren(linie, laenge, spurBei, spurFest, davor is null, danach is null, rechtsaussen);
        (Vector2 Ort, Vector2 Kurs) Roh(float s)
        {
            var spur = breiter is null ? spurFest : breiter[Math.Clamp((int)MathF.Round(s / Abtastung), 0, breiter.Length - 1)];
            var (mitte, kurs) = Karrenblende.Zugpunkt(linie, laenge, s, true, 0f, 0f);
            kurs = Karrenblende.Zugpunkt(linie, laenge, s, true, 0f, spur).Kurs;
            var versatz = spur;
            if (davor is null && amHofLos && von == 0) versatz *= Math.Clamp(s / Karrenblende.Einschwenken, 0f, 1f);
            if (danach is null && zumHof && bis == bahn.Count - 1) versatz *= Math.Clamp((laenge - s) / Karrenblende.Einschwenken, 0f, 1f);
            return (mitte + Rechts(kurs) * versatz, kurs);
        }
        var gleiten = Math.Min(Gleiten, laenge / (davor is not null && danach is not null ? 2 : 1));
        var anfang = davor is { } a0 ? Ort(a0) - Roh(0f).Ort : Vector2.Zero;
        var ende = danach is { } e0 ? Ort(e0) - Roh(laenge).Ort : Vector2.Zero;

        var k = 0;
        void Setzen(float s, double minute)
        {
            var (ort, kurs) = Roh(s);
            ort += anfang * (1 - Glatt(s / gleiten)) + ende * (1 - Glatt((laenge - s) / gleiten));
            Dazu(ort, kurs, minute, false, false, s);
        }
        // Das feste Stück setzt seinen eigenen Punkt: Der Anfang bzw. das Ende dort entfällt hier
        if (davor is null) { Setzen(0f, knoten[0].An); if (knoten[0].Weiter > knoten[0].An) Setzen(0f, knoten[0].Weiter); }
        var schritte = Math.Max(1, (int)MathF.Ceiling(laenge / Abtastung));
        for (var i = 1; i <= schritte; i++)
        {
            var s = laenge * i / schritte;
            while (k + 1 < knoten.Count - 1 && knoten[k + 1].Stelle <= s)
            {
                k++;
                if (knoten[k].Weiter > knoten[k].An) { Setzen(knoten[k].Stelle, knoten[k].An); Setzen(knoten[k].Stelle, knoten[k].Weiter); }
            }
            if (i == schritte && danach is not null) break;
            var (u, v) = (knoten[k], knoten[k + 1]);
            Setzen(s, v.Stelle > u.Stelle ? u.Weiter + (v.An - u.Weiter) * Math.Clamp((s - u.Stelle) / (v.Stelle - u.Stelle), 0f, 1f) : v.An);
        }
        if (danach is null && knoten[^1].Weiter > knoten[^1].An) Setzen(laenge, knoten[^1].Weiter);
        return roh;
    }

    /// <summary>Halbmesser (Meter), mit dem Pferdewagen sonst um enge Straßenecken ausholen (Stadtansicht.KarrenAusholRadius).</summary>
    const float Ausholradius = 9f;

    /// <summary>So nah (Meter) am Stadttor holt ein Karren nicht mehr aus einem festen Stück aus: Halt oder Hof liegen gleich am Tor.</summary>
    const float Tornah = 20f;

    /// <summary>
    /// Wo eine Straßenecke so nah an einem festen Stück liegt, dass der gewohnte Bogen nicht passt, holt der Wagen schon auf dessen letzten geraden Metern aus (<see cref="Eckbogen"/>).
    /// Diese Meter gehören danach zum freien Stück. Die Minuten an beiden Enden des Bogens bleiben, dazwischen fährt er gleichmäßig.
    /// </summary>
    private void AusFestemAusholen(List<(int Von, int Bis)> frei, List<Vector2[]> mitten)
    {
        var geaendert = false;
        for (var n = frei.Count - 1; n >= 0; n--)
            foreach (var zumFesten in new[] { true, false })
            {
                var (von, bis) = frei[n];
                if (zumFesten ? bis >= _punkte.Count : von == 0) continue;
                // auf der Fahrt zum festen Stück hin alles von dort aus rückwärts
                var (z, mitte) = (_punkte.Count - 1, mitten[n]);
                int I(int i) => zumFesten ? z - i : i;
                var orte = Enumerable.Range(0, z + 1).Select(i => _punkte[I(i)].Ort).ToArray();
                var fest = Enumerable.Range(0, z + 1).Select(i => _punkte[I(i)] is { Fest: true, Zurueck: false }).ToArray();
                if (Eckbogen.Rechnen(orte, fest, I(zumFesten ? bis : von - 1), I(zumFesten ? von : bis - 1), zumFesten ? mitte.Reverse().ToArray() : mitte, Ausholradius) is not { } b) continue;
                var (erster, letzter) = zumFesten ? (I(b.Bis), I(b.Von)) : (b.Von, b.Bis);
                if (Wartet(erster, letzter)) continue;
                // Gleich am Stadttor holt schon die Linie durch das Tor aus; der Bogen von hier aus schnitte ihr die Kurve davor ab
                if (_durchTore.TryGetValue(n, out var tor) && Enumerable.Range(von, bis - von).Any(i => i > erster && i < letzter && tor.Spur.Durchfahrten(true).Any(d => Math.Abs(_punkte[i].Mitte + tor.Versatz - d.Bei) < Tornah))) continue;
                if (zumFesten) b.Orte.Reverse();
                var (a, e) = (_punkte[erster], _punkte[letzter]);
                var meter = new float[b.Orte.Count];
                for (var i = 1; i < meter.Length; i++) meter[i] = meter[i - 1] + Vector2.Distance(b.Orte[i - 1], b.Orte[i]);
                var neu = new List<Punkt>();
                for (var i = 1; i + 1 < meter.Length; i++)
                    neu.Add(new(b.Orte[i], Vector2.Normalize(b.Orte[i + 1] - b.Orte[i - 1]), a.Minute + (e.Minute - a.Minute) * meter[i] / meter[^1], 0f, false, false));
                _punkte.RemoveRange(erster + 1, letzter - erster - 1);
                _punkte.InsertRange(erster + 1, neu);
                var mehr = neu.Count - (letzter - erster - 1);
                frei[n] = (Math.Min(von, erster + 1), zumFesten ? erster + 1 + neu.Count : bis + mehr);
                for (var k = n + 1; k < frei.Count; k++) frei[k] = (frei[k].Von + mehr, frei[k].Bis + mehr);
                geaendert = true;
            }
        if (!geaendert) return;
        for (var i = 1; i < _punkte.Count; i++) _punkte[i] = _punkte[i] with { Meter = _punkte[i - 1].Meter + Vector2.Distance(_punkte[i - 1].Ort, _punkte[i].Ort) };

        bool Wartet(int ab, int bis)
        {
            for (var i = ab + 1; i <= bis; i++)
                if (Vector2.Distance(_punkte[i - 1].Ort, _punkte[i].Ort) < 1e-4f && _punkte[i].Minute - _punkte[i - 1].Minute > 0.01) return true;
            return false;
        }
    }

    /// <summary>
    /// Der Versatz je Stelle der Linie (alle <see cref="Abtastung"/> Meter): Vor einer Straße mit kleinerem Versatz ist er rechtzeitig wieder schmal, auf <see cref="Gleiten"/> Metern
    /// ändert er sich höchstens um <see cref="SpurGleiten"/>.
    /// </summary>
    private static float[] Spuren(Vector2[] linie, float laenge, Func<Vector2, float> spurBei, float sonst, bool amAnfang, bool amEnde, Func<float, float>? wenigstens = null)
    {
        var n = Math.Max(1, (int)MathF.Ceiling(laenge / Abtastung));
        var (spuren, weit) = (new float[n + 1], new float[linie.Length]);
        for (var i = 1; i < linie.Length; i++) weit[i] = weit[i - 1] + Vector2.Distance(linie[i - 1], linie[i]);
        for (int i = 0, k = 1; i <= n; i++)
        {
            var s = i * Abtastung;
            for (; k < linie.Length - 1 && s > weit[k]; k++) { }
            var l = Vector2.Distance(linie[k - 1], linie[k]);
            spuren[i] = spurBei(l > 0 ? Vector2.Lerp(linie[k - 1], linie[k], Math.Clamp((s - weit[k - 1]) / l, 0f, 1f)) : linie[k]);
            if (wenigstens is not null) spuren[i] = Math.Max(spuren[i], wenigstens(s));
        }
        // Rechts um eine scharfe Ecke wäre der Bogen auf dem breiten Versatz zu eng: dort fährt er schmal
        for (var k = 1; k < linie.Length - 1; k++)
        {
            var (vor, nach) = (linie[k] - linie[k - 1], linie[k + 1] - linie[k]);
            if (vor.LengthSquared() < 1e-6f || nach.LengthSquared() < 1e-6f) continue;
            (vor, nach) = (Vector2.Normalize(vor), Vector2.Normalize(nach));
            if (Vector2.Dot(vor, nach) < MathF.Cos(KnickGrad * MathF.PI / 180) && Vector2.Dot(Rechts(vor), nach) > 0)
                for (var i = Math.Max(0, (int)((weit[k] - EckeSchmal) / Abtastung)); i <= Math.Min(n, (int)((weit[k] + EckeSchmal) / Abtastung) + 1); i++) spuren[i] = Math.Min(spuren[i], sonst);
        }
        // An den Höfen schwenkt er erst auf den Versatz ein
        for (var i = 0; i <= n; i++)
            if (amAnfang && i * Abtastung < HofSchmal || amEnde && laenge - i * Abtastung < HofSchmal) spuren[i] = Math.Min(spuren[i], sonst);
        const float Stufe = SpurGleiten * Abtastung / Gleiten;
        for (var i = 1; i <= n; i++) spuren[i] = Math.Min(spuren[i], spuren[i - 1] + Stufe);
        for (var i = n - 1; i >= 0; i--) spuren[i] = Math.Min(spuren[i], spuren[i + 1] + Stufe);
        return spuren;
    }

    /// <summary>
    /// Ein Bogen an der Straßenecke gleich vor einem festen Stück liefe schräg in dieses hinein, und das Tier wendete dort auf der Stelle. An den festen Enden geht die Linie darum gerade wie
    /// die Straße: Ein Bogen, der dort nicht fertig wird, entfällt, und die Ecke wird erst vom Zugpunkt ausgerundet.
    /// </summary>
    private static Vector2[] AmFestenGerade(Vector2[] roh, Vector2[] geholt, bool vorn, bool hinten)
    {
        if (hinten) geholt = Hinten(roh, geholt);
        return vorn ? Hinten(roh.Reverse().ToArray(), geholt.Reverse().ToArray()).Reverse().ToArray() : geholt;

        static Vector2[] Hinten(Vector2[] roh, Vector2[] geholt)
        {
            static Vector2 Kurs(Vector2 a, Vector2 b) => (b - a).LengthSquared() > 1e-8f ? Vector2.Normalize(b - a) : Vector2.Zero;
            bool Gerade(int i) => Vector2.Dot(Kurs(geholt[i - 1], geholt[i]), Kurs(roh[^2], roh[^1])) > 0.995f && AufStrecke(geholt[i - 1], roh[^2], roh[^1]);
            if (Gerade(geholt.Length - 1)) return geholt;
            // zurück bis dorthin, wo beide wieder dieselbe Straße fahren, und von da über die Eckpunkte
            for (var i = geholt.Length - 2; i >= 1; i--)
                for (var k = roh.Length - 2; k >= 1; k--)
                    if (AufStrecke(geholt[i], roh[k - 1], roh[k]) && AufStrecke(geholt[i - 1], roh[k - 1], roh[k]) && Vector2.Dot(Kurs(geholt[i - 1], geholt[i]), Kurs(roh[k - 1], roh[k])) > 0.995f)
                        return geholt.Take(i + 1).Concat(roh.Skip(k)).ToArray();
            return roh;
        }
    }

    // Eine Straßenecke von etwas über 90 Grad (Kartäuserwall in den Filzengraben: 93) hat schon der Weg des Kerns, sie ist keine Spitze eines Bogens
    private static bool Spitz(Vector2[] linie, Vector2[] roh)
    {
        for (var i = 2; i < linie.Length; i++)
            if (Kehrt(linie, i) && !Enumerable.Range(2, Math.Max(0, roh.Length - 2)).Any(k => Vector2.Distance(roh[k - 1], linie[i - 1]) < 0.05f && Kehrt(roh, k))) return true;
        return false;

        static bool Kehrt(Vector2[] l, int i) => Vector2.Dot(l[i - 1] - l[i - 2], l[i] - l[i - 1]) < 0;
    }

    /// <summary>So viel schneller als auf der Straßenmitte darf er auf einem Bogen höchstens sein, sonst teilt er sich die Zeit mit dem Nachbarstück.</summary>
    const float Eile = 1.3f;

    // Ein Bogen am Hof ist oft viel länger als das kurze Stück der Straßenmitte, dessen Minuten er hat: Der Wagen schösse hindurch. Eckpunkte ohne Wartezeit geben ihre Minute dann auf.
    // Falsch: Auch so bleibt er zu schnell
    private static bool Gleichmaessig(List<(float Stelle, double An, double Weiter)> knoten, Vector2[] roh)
    {
        var (gut, mitte) = (true, new List<float> { 0f });
        for (var i = 1; i < roh.Length; i++) mitte.Add(mitte[^1] + Vector2.Distance(roh[i - 1], roh[i]));
        for (var i = 1; i < knoten.Count; i++)
        {
            if (knoten[i].Stelle - knoten[i - 1].Stelle <= Math.Max((mitte[i] - mitte[i - 1]) * Eile, 0.05f)) continue;
            // mit dem längeren Nachbarn zusammen, über Wartestellen hinweg nicht
            bool Los(int k) => k > 0 && k < knoten.Count - 1 && knoten[k].Weiter <= knoten[k].An;
            var weg = (Los(i - 1), Los(i)) switch
            {
                (true, true) => mitte[i - 1] - mitte[i - 2] > mitte[i + 1] - mitte[i] ? i - 1 : i,
                (true, false) => i - 1,
                (false, true) => i,
                _ => -1,
            };
            if (weg < 0) { gut = false; continue; }
            knoten.RemoveAt(weg);
            mitte.RemoveAt(weg);
            (gut, i) = (true, 0);
        }
        return gut;
    }

    /// <summary>So weit (Grad) dreht der Kurs auf <see cref="DrehWeg"/> Metern höchstens: Bei Tempo 4 und 15 Bildern je Sekunde fährt der schnellste Wagen 0,57 m in einem Bild, außen im Bogen etwas mehr.</summary>
    const float DrehGrad = 8.5f, DrehWeg = 0.75f;
    /// <summary>So weit (Meter) um eine zu enge Stelle herum verteilt sich die Drehung in einem Durchgang.</summary>
    const float DrehRaum = 2f;

    /// <summary>Schärfer (Grad auf <see cref="DrehWeg"/> Metern, gut 1 m Halbmesser) knickt der Weg des Zugpunkts außerhalb der festen Bahn nirgends.</summary>
    const float KnickGrad = 30f;

    // An einer Straßenecke knickt die versetzte Linie auf der Stelle, und die Deichsel risse das Tier mit herum: Diese Ecken werden rund, höchstens 0,5 m neben der alten Linie
    private void EckenRunden(int erster, int ende)
    {
        var orte = new Vector2[ende - erster];
        for (var i = 0; i < orte.Length; i++) orte[i] = _punkte[erster + i].Ort;
        var (n, grenze, anders) = ((int)MathF.Round(DrehWeg / Abtastung), MathF.Cos(KnickGrad * MathF.PI / 180), false);
        for (var durchgang = 0; durchgang < 20; durchgang++)
        {
            var dran = new bool[orte.Length];
            var eng = false;
            for (var i = 1; i + n < orte.Length; i++)
            {
                var (a, b) = (orte[i] - orte[i - 1], orte[i + n] - orte[i + n - 1]);
                if (a.LengthSquared() < 1e-6f || b.LengthSquared() < 1e-6f || Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)) >= grenze) continue;
                eng = true;
                for (var k = Math.Max(1, i - n); k <= Math.Min(orte.Length - 2, i + 2 * n - 1); k++) dran[k] = true;
            }
            if (!eng) break;
            var neu = (Vector2[])orte.Clone();
            for (var i = 1; i < orte.Length - 1; i++)
                if (dran[i] && _punkte[erster + i].Meter - _punkte[erster + i - 1].Meter > 1e-4f && _punkte[erster + i + 1].Meter - _punkte[erster + i].Meter > 1e-4f) // nicht, wo er wartet
                    neu[i] = (orte[i - 1] + 2 * orte[i] + orte[i + 1]) / 4;
            (orte, anders) = (neu, true);
        }
        if (!anders) return;
        for (var i = 0; i < orte.Length; i++) _punkte[erster + i] = _punkte[erster + i] with { Ort = orte[i] };
        MeterNeu(erster);
    }

    // Ab hier liegen Punkte anders: Die gefahrenen Meter stimmen nicht mehr
    private void MeterNeu(int erster)
    {
        var meter = _punkte[erster].Meter;
        for (var (i, vorher) = (erster + 1, _punkte[erster]); i < _punkte.Count; i++)
        {
            var p = _punkte[i];
            meter += Vector2.Distance(vorher.Ort, p.Ort);
            _punkte[i] = vorher = p with { Meter = meter };
        }
    }

    /// <summary>
    /// Außen um eine Ecke ist der versetzte Weg länger als die Straßenmitte, nach deren Metern die Minuten verteilt sind: Der Wagen machte dort einen Satz. Darum bekommt jedes Stück
    /// mindestens so viel Zeit, wie sein gezeichneter Weg im Mittel braucht; innen um die Ecke bleibt er langsam. Anfang, Ende und Wartezeiten (Tor, Brücke) behalten ihre Minuten.
    /// </summary>
    private void ZeitVerteilen(int erster, int ende)
    {
        var (von, bis) = (Math.Max(erster - 1, 0), Math.Min(ende, _punkte.Count - 1));
        for (var a = von; a < bis;)
        {
            var b = a + 1;
            if (_punkte[b].Meter - _punkte[a].Meter < 1e-4f) { a = b; continue; } // hier wartet er
            while (b < bis && _punkte[b + 1].Meter - _punkte[b].Meter >= 1e-4f) b++;
            var (anfang, minuten, meter) = (_punkte[a].Minute, _punkte[b].Minute - _punkte[a].Minute, _punkte[b].Meter - _punkte[a].Meter);
            var bisher = new double[b - a + 1];
            for (var i = 1; i < bisher.Length; i++)
                bisher[i] = bisher[i - 1] + Math.Max(_punkte[a + i].Minute - _punkte[a + i - 1].Minute, (_punkte[a + i].Meter - _punkte[a + i - 1].Meter) * minuten / meter);
            for (var i = 1; i < b - a && bisher[^1] > 0; i++) _punkte[a + i] = _punkte[a + i] with { Minute = anfang + minuten * bisher[i] / bisher[^1] };
            a = b;
        }
    }

    // Der Kurs wird über einen Meter gemittelt; wo er danach noch zu schnell dreht (Straßenecke gleich an der festen Bahn), immer wieder, bis die Drehung auf genug Weg verteilt ist.
    // Der Ort bleibt, wie er ist: Das Tier wendet sich nur früher in die Ecke und richtet sich später auf.
    private void KursBeruhigen(int erster, int ende)
    {
        const int weit = 2; // Punkte vor und zurück, je Abtastung
        if (ende <= erster) return;
        // Die ersten Meter der festen Stücke daneben gehören dazu, bleiben aber, wie sie sind
        var (von, bis) = (erster, ende);
        while (von > 0 && _punkte[erster].Meter - _punkte[von - 1].Meter < DrehRaum && !_punkte[von - 1].Zurueck) von--;
        while (bis < _punkte.Count && _punkte[bis].Meter - _punkte[ende - 1].Meter < DrehRaum && !_punkte[bis].Zurueck) bis++;
        var kurse = _punkte.Skip(von).Take(bis - von).Select(p => p.Kurs).ToArray();
        float Meter(int i) => _punkte[von + i].Meter;
        var dran = Enumerable.Repeat(true, kurse.Length).ToArray();
        var grenze = MathF.Cos(DrehGrad * MathF.PI / 180);
        for (var durchgang = 0; durchgang < 200; durchgang++)
        {
            var neu = (Vector2[])kurse.Clone();
            for (var i = Math.Max(weit, erster - von); i < Math.Min(kurse.Length - weit, ende - von); i++)
            {
                if (!dran[i]) continue;
                var summe = Vector2.Zero;
                for (var j = i - weit; j <= i + weit; j++) summe += kurse[j];
                if (summe.LengthSquared() > 1e-4f) neu[i] = Vector2.Normalize(summe);
            }
            kurse = neu;
            Array.Fill(dran, false);
            var eng = false;
            for (int i = 0, j = 0; i < kurse.Length; i++)
            {
                while (j + 1 < kurse.Length && Meter(j) - Meter(i) < DrehWeg) j++;
                if (Vector2.Dot(kurse[i], kurse[j]) >= grenze) continue;
                eng = true;
                for (var k = i; k >= 0 && Meter(i) - Meter(k) <= DrehRaum; k--) dran[k] = true;
                for (var k = i; k < kurse.Length && Meter(k) - Meter(j) <= DrehRaum; k++) dran[k] = true;
            }
            if (!eng) break;
        }
        for (var i = erster; i < ende; i++) _punkte[i] = _punkte[i] with { Kurs = kurse[i - von] };
    }

    // Der Punkt auf der Straßenmitte neben dem Anfang bzw. Ende eines festen Stücks: Die Straße geht dort gerade auf den nächsten Eckpunkt zu
    private static Vector2 Mitte(Bahnpunkt fest, Vector2 ecke, float spur)
    {
        var rechts = Rechts(Richtung(fest.Blick));
        var versatz = Vector2.Dot(Ort(fest) - ecke, rechts);
        return Ort(fest) - rechts * (Math.Abs(versatz) <= VersatzHoechstens ? versatz : spur);
    }

    private static float Naechste(Vector2[] linie, Vector2 p, float ab)
    {
        var (beste, stelle, laufend) = (float.MaxValue, ab, 0f);
        for (var i = 1; i < linie.Length; i++)
        {
            var l = Vector2.Distance(linie[i - 1], linie[i]);
            if (laufend + l >= ab && l > 0)
            {
                var t = Math.Clamp(Vector2.Dot(p - linie[i - 1], linie[i] - linie[i - 1]) / l, Math.Clamp(ab - laufend, 0f, l), l);
                var weit = Vector2.Distance(p, linie[i - 1] + (linie[i] - linie[i - 1]) * (t / l));
                if (weit < beste - 1e-4f) (beste, stelle) = (weit, laufend + t);
            }
            laufend += l;
        }
        return stelle;
    }

    /// <summary>
    /// Von wo bis wo er zu sehen ist: am Hof wie auf jeder Fahrt (<see cref="Karrenblende.Bereich"/>: das Heck am Anker, heim der Kopf). An der engen Straße steht der Handkarren längs vor
    /// dem Haus und blendet gleich dort ein und aus; ein Pferdewagen erscheint, sobald er eine ganze Länge gefahren ist, sonst steckte das Heck noch im Haus.
    /// </summary>
    private (float Von, float Bis) Zeigen(string typ, float deichsel, Fahrtende start, Fahrtende ende)
    {
        if (_punkte.Count < 2) return (0f, 0f);
        var hand = typ == "Handkarren";
        var kopf = Karrenblende.Kopf(typ, deichsel);
        var (vorn, hinten) = Karrenabstand.KarrenGespann(typ);
        var von = start switch
        {
            Fahrtende.Halt => 0f,
            Fahrtende.Handelsort => Karrenblende.HofHeim(typ) + deichsel,
            _ => _punkte[0].Fest ? hand ? 0f : vorn + hinten : AmHof(false),
        };
        var bis = ende switch
        {
            Fahrtende.Halt => Laenge,
            Fahrtende.Handelsort => Laenge - kopf,
            _ => _punkte[^1].Fest ? hand ? Laenge : Laenge - kopf : Laenge - AmHof(true),
        };
        // Sehr kurze Wege: wenigstens 2 m zu sehen
        return bis - von >= 2f ? (von, bis) : (Math.Max(0f, bis - 2f), bis);

        float AmHof(bool heim)
        {
            // die ersten bzw. letzten 60 m vom Hof aus gesehen
            var weg = new List<Vector2>();
            for (var i = 0; i < _punkte.Count; i++)
            {
                var p = _punkte[heim ? _punkte.Count - 1 - i : i];
                if ((heim ? Laenge - p.Meter : p.Meter) > 60f) break;
                if (weg.Count == 0 || Vector2.Distance(weg[^1], p.Ort) > 0.05f) weg.Add(p.Ort);
            }
            if (weg.Count < 2) return kopf;
            var laenge = 0f;
            for (var i = 1; i < weg.Count; i++) laenge += Vector2.Distance(weg[i - 1], weg[i]);
            var m = Karrenblende.Bereich(weg.ToArray(), laenge, typ, !heim, Karrenblende.Halt(typ, laenge), deichsel).Von;
            return Math.Max(0f, heim ? m - deichsel : m + deichsel);
        }
    }

    // ── Haltung des Gespanns ─────────────────────────────────────────────────

    private (Gespannlauf[] Haltungen, float[] Reste) Schleppen(Gespannlauf bauart)
    {
        if (_punkte.Count == 0) return (Array.Empty<Gespannlauf>(), Array.Empty<float>());
        Gespannlauf Neu() => new(bauart.Deichsel, bauart.Radstand, bauart.KnickMax * 180 / Math.PI, bauart.KleinsterBogen, bauart.WagenKnickMax * 180 / Math.PI);
        var haltungen = new Gespannlauf[(_punkte.Count - 1) / Merkabstand + 1];
        var rest = new float[_punkte.Count];
        var l = Neu();
        l.Setzen(_punkte[0].Ort.X, _punkte[0].Ort.Y, _punkte[0].Kurs.X, _punkte[0].Kurs.Y);
        var (abweichung, ab) = (0f, 0f);
        for (var i = 0; i < _punkte.Count; i++)
        {
            if (_punkte[i].Zurueck && (i == 0 || !_punkte[i - 1].Zurueck))
            {
                // Hier beginnt er zurückzusetzen: Was die Schleppkurve noch neben der festen Haltung steht, verliert sich auf dem ersten Meter
                var fest = _punkte[Math.Max(i - 1, 0)].Kurs;
                if (Vector2.Dot(fest, _punkte[i].Kurs) < 0.9f) fest = _punkte[i].Kurs;
                abweichung = (float)Math.Atan2(fest.X * l.DeichselZ - fest.Y * l.DeichselX, fest.X * l.DeichselX + fest.Y * l.DeichselZ);
                ab = _punkte[Math.Max(i - 1, 0)].Meter;
                if (i > 0) rest[i - 1] = abweichung;
            }
            if (_punkte[i].Zurueck) rest[i] = abweichung * (1 - Math.Clamp((_punkte[i].Meter - ab) / RestMeter, 0f, 1f));
            if (i > 0) Weiter(l, i, _punkte[i].Meter, rest);
            if (i % Merkabstand != 0) continue;
            haltungen[i / Merkabstand] = Neu();
            haltungen[i / Merkabstand].Uebernehmen(l);
        }
        return (haltungen, rest);
    }

    // Vom Stand auf dem Stück vor Punkt i bis zum Meter auf diesem Stück
    private void Weiter(Gespannlauf l, int i, float meter, float[] rest)
    {
        var (a, b) = (_punkte[i - 1], _punkte[i]);
        var weit = b.Meter - a.Meter;
        if (weit <= 1e-5f) return;
        var t1 = Math.Clamp((meter - a.Meter) / weit, 0f, 1f);
        if (b.Zurueck)
        {
            var kurs = Drehen(Zwischen(a.Kurs, b.Kurs, t1), rest[i - 1] + (rest[i] - rest[i - 1]) * t1);
            var ort = Vector2.Lerp(a.Ort, b.Ort, t1);
            l.Setzen(ort.X, ort.Y, kurs.X, kurs.Y);
            return;
        }
        var n = Math.Max(1, (int)MathF.Ceiling(weit * t1 / 0.2f)); // kürzer als Gespannlauf.Schnapp: Das Gespann folgt der Bahn genau
        for (var k = 1; k <= n; k++)
        {
            var t = t1 * k / n;
            var (ort, kurs) = (Vector2.Lerp(a.Ort, b.Ort, t), Zwischen(a.Kurs, b.Kurs, t));
            var (x, z) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(ort.X, ort.Y, x, z, Gespannlauf.Schnapp);
        }
    }

    private static Vector2 Zwischen(Vector2 a, Vector2 b, float t)
    {
        var r = Vector2.Lerp(a, b, t);
        return r.LengthSquared() < 1e-8f ? b : Vector2.Normalize(r);
    }

    private static Vector2 Drehen(Vector2 v, float w)
    {
        var (c, s) = (MathF.Cos(w), MathF.Sin(w));
        return new(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    // ── Stadttore ────────────────────────────────────────────────────────────

    // Am Tor gilt statt der Spur rechts die Linie auf der Mitte der Durchfahrt. Jeder Punkt behält seine Stelle auf dem Weg und damit fast genau seine Minute
    private void DurchsTor(int von, int bis, Torspur spur, float versatz, float laenge)
    {
        while (von < bis && float.IsNaN(_punkte[von].Mitte)) von++;
        while (bis > von && float.IsNaN(_punkte[bis - 1].Mitte)) bis--;
        if (bis - von < 2) return;
        for (var i = von; i < bis; i++)
        {
            var p = _punkte[i];
            var (t, zug, kurs) = spur.LinieAmTor(p.Mitte + versatz);
            t *= Glatt(Math.Min(p.Mitte - _punkte[von].Mitte, _punkte[bis - 1].Mitte - p.Mitte) / Gleiten); // an den Enden schließt ein festes Stück an
            if (t > 0f) _punkte[i] = p with { Ort = Vector2.Lerp(p.Ort, zug, t), Kurs = Zwischen(p.Kurs, kurs, t) };
        }
        MeterNeu(von);
        _tore.Add((spur, versatz, von, bis - 1));
    }

    /// <summary>
    /// Meldet, wo er hinter jedem Tor wirklich fährt (mit dem Bogen in seinen Hof): Dort wartet kein Gegenverkehr (<see cref="Torspur.Merker"/>).
    /// </summary>
    internal void Merken(Torspur.Merker merker, Gespannlauf bauart)
    {
        foreach (var t in _tore)
            foreach (var (tor, feldwaerts, bei, _, _) in t.Spur.Durchfahrten(true))
            {
                var i = t.Von;
                while (i < t.Bis && _punkte[i].Mitte + t.Versatz - t.Spur.Deichsel < bei) i++;
                var bahn = new List<(Marktflaeche.Rechteck, Marktflaeche.Rechteck)>();
                for (var meter = _punkte[i].Meter; meter <= Math.Min(_punkte[i].Meter + Torspur.Hinausweite, _bis); meter += 1f)
                {
                    Stellen(bauart, meter);
                    bahn.Add(Marktparkraum.Huellen(bauart, _typ));
                }
                merker.Dazu(tor, feldwaerts, bahn.ToArray());
            }
    }

    /// <summary>
    /// Für die Vorfahrt am Stadttor (<see cref="Torvorfahrt{T}.Gebucht"/>): welches Tor er zu dieser Minute vor sich hat oder durchfährt, bei welchen gefahrenen Metern dort sein vorderer Drehpunkt
    /// steht (<c>Nah</c>: auf dem Stück um das Tor), welches versperrte Stück ihm gehört und in wie vielen Minuten er hineinfährt (-1: keines mehr). Null, wenn kein Tor mehr kommt.
    /// </summary>
    internal (Torspur Spur, float Gefahren, bool Nah, int Platz, double Ein)? AmTor(double minute)
    {
        foreach (var t in _tore)
        {
            if (t.Spur.Vorfahrt is not { } vorfahrt) continue;
            var plaetze = vorfahrt.Plaetze(true);
            if (minute > (plaetze.Count > 0 ? Math.Max(_punkte[t.Bis].Minute, Minute(plaetze[^1].Bis + Karrenblende.HofHin(_typ))) : _punkte[t.Bis].Minute)) continue;
            var (platz, wann) = (-1, 0.0);
            for (var n = 0; n < plaetze.Count && platz < 0; n++)
            {
                if (minute > Minute(plaetze[n].Bis + Karrenblende.HofHin(_typ))) continue;
                var ein = Minute(plaetze[n].Von - Karrenblende.HofHeim(_typ));
                if (_verborgen is { } v && minute < v.Bis && ein < v.Bis && (minute >= v.Von || ein >= v.Von - 1)) ein = v.Bis; // nachts wartet er unsichtbar vor dem Tor, da versperrt er nichts
                (platz, wann) = (n, Math.Max(0, ein - minute));
            }
            return (t.Spur, Stelle(), minute >= _punkte[t.Von].Minute, platz, wann);

            double Minute(float gefahren)
            {
                var mitte = gefahren + t.Spur.Deichsel - t.Versatz;
                // Reicht das versperrte Stück über seine Straße hinaus (Hof oder Halt gleich am Tor), zählen die Meter davor und danach, höchstens bis dorthin, wo er steht
                if (mitte < _punkte[t.Von].Mitte) return _punkte[Weiter(t.Von, -1, _punkte[t.Von].Mitte - mitte)].Minute;
                if (mitte > _punkte[t.Bis].Mitte) return _punkte[Weiter(t.Bis, 1, mitte - _punkte[t.Bis].Mitte)].Minute;
                var (klein, gross) = (t.Von, t.Bis);
                while (klein < gross)
                {
                    var m = (klein + gross) / 2;
                    if (_punkte[m].Mitte < mitte) klein = m + 1; else gross = m;
                }
                return _punkte[klein].Minute;
            }
            int Weiter(int i, int schritt, float meter)
            {
                var ab = _punkte[i].Meter;
                while (i + schritt >= 0 && i + schritt < _punkte.Count && Math.Abs(_punkte[i].Meter - ab) < meter && !Steht(Math.Min(i, i + schritt))) i += schritt;
                return i;
            }
            bool Steht(int i) => _punkte[i + 1].Meter - _punkte[i].Meter < 1e-4f && _punkte[i + 1].Minute - _punkte[i].Minute > 0.5
                && !(_verborgen is { } v && _punkte[i].Minute >= v.Von - 1 && _punkte[i + 1].Minute <= v.Bis + 1);
            float Stelle()
            {
                var i = Math.Clamp(this.Stelle(minute, true), t.Von, t.Bis - 1);
                var (a, b) = (_punkte[i], _punkte[i + 1]);
                var s = b.Minute - a.Minute < 1e-9 ? 1f : (float)Math.Clamp((minute - a.Minute) / (b.Minute - a.Minute), 0, 1);
                return a.Mitte + (b.Mitte - a.Mitte) * s + t.Versatz - t.Spur.Deichsel;
            }
        }
        return null;
    }

    /// <summary>Steht der Zugpunkt zu dieser Minute auf beiden Fahrten am selben Ort (auf 10 cm)? Dann wechselt der Wagen ohne Sprung von einer auf die andere.</summary>
    internal bool OhneSprung(Buchungsfahrt andere, double minute)
    {
        if (Leer || andere.Leer) return true;
        var (a, b) = (Bahn(MeterBei(minute)), andere.Bahn(andere.MeterBei(minute)));
        return Vector2.Distance(a.Zug, b.Zug) < 0.1f && Vector2.Dot(a.Kurs, b.Kurs) > 0.9995f;
    }

    // ── Abfragen ─────────────────────────────────────────────────────────────

    /// <summary>
    /// So viele Sekunden der Blende vergehen in diesem Bild, wenn eine alte Fahrt der gebuchten Platz macht. Die gebuchte läuft nach der Spielzeit weiter, also auch die Blende: Bei
    /// 32-fachem Tempo dauerte eine echte Sekunde 40 Spielminuten, und der Anfang der Fahrt fehlte. In der Pause steht beides.
    /// </summary>
    internal static float Uebergabe(double delta, double tempo) => (float)(delta * tempo);

    // Der letzte Punkt, dessen Wert höchstens so groß ist
    private int Stelle(double wert, bool minute)
    {
        var (klein, gross) = (0, _punkte.Count - 1);
        while (klein < gross)
        {
            var mitte = (klein + gross + 1) / 2;
            if ((minute ? _punkte[mitte].Minute : _punkte[mitte].Meter) <= wert) klein = mitte; else gross = mitte - 1;
        }
        return klein;
    }

    /// <summary>Wie weit (Meter) der Zugpunkt zu dieser Minute ist.</summary>
    internal float MeterBei(double minute)
    {
        if (_punkte.Count == 0) return 0f;
        var i = Stelle(minute, true);
        if (i + 1 >= _punkte.Count || minute <= _punkte[i].Minute) return _punkte[i].Meter;
        var (a, b) = (_punkte[i], _punkte[i + 1]);
        return a.Meter + (b.Meter - a.Meter) * (float)((minute - a.Minute) / (b.Minute - a.Minute));
    }

    /// <summary>Zugpunkt und Blick des Ziehers an dieser Stelle; rückwärts blickt er weiter nach vorn.</summary>
    internal (Vector2 Zug, Vector2 Kurs) Bahn(float meter)
    {
        if (_punkte.Count == 0) return (Vector2.Zero, Vector2.UnitY);
        var i = Stelle(meter, false);
        if (i + 1 >= _punkte.Count) return (_punkte[i].Ort, _punkte[i].Kurs);
        var (a, b) = (_punkte[i], _punkte[i + 1]);
        var t = Math.Clamp((meter - a.Meter) / (b.Meter - a.Meter), 0f, 1f);
        return (Vector2.Lerp(a.Ort, b.Ort, t), Zwischen(a.Kurs, b.Kurs, t));
    }

    /// <summary>Fährt er an dieser Stelle rückwärts?</summary>
    internal bool Zurueck(float meter) => Stelle(meter, false) is var i && i + 1 < _punkte.Count && _punkte[i + 1].Zurueck && meter > _punkte[i].Meter;

    /// <summary>
    /// Ist er in diesem Bild rückwärts gefahren? Es zählt die Strecke, die er wirklich gefahren ist: Genau am Wendepunkt gehört die Stelle zu beiden Richtungen, und der Zieher
    /// machte dort einen Schritt in die falsche. Steht er, gilt die Stelle.
    /// </summary>
    internal bool Zurueck(float von, float bis)
    {
        if (Math.Abs(bis - von) < 1e-4f) return Zurueck(bis);
        var (a, b) = (Math.Min(von, bis), Math.Max(von, bis));
        var zurueck = 0f;
        for (var i = Stelle(a, false); i + 1 < _punkte.Count && _punkte[i].Meter < b; i++)
            if (_punkte[i + 1].Zurueck) zurueck += Math.Min(b, _punkte[i + 1].Meter) - Math.Max(a, _punkte[i].Meter);
        return zurueck > (b - a) / 2;
    }

    /// <summary>Auf welchem Abschnitt (<see cref="Abschnitte"/>) er an dieser Stelle ist, und ob er dort am Halt steht: zwischen Hin- und Heimfahrt oder am Ende einer Fahrt ohne Ende.</summary>
    internal (int Teil, bool AmHalt) Abschnitt(float meter)
    {
        var teil = 0;
        while (teil + 1 < _abschnitte.Count && meter > _abschnitte[teil].Bis + HaltMeter) teil++;
        return (teil, (teil + 1 < _abschnitte.Count || _amHalt) && meter >= _abschnitte[teil].Bis - HaltMeter);
    }

    internal double MinuteBei(float meter)
    {
        var i = Stelle(meter, false);
        if (i + 1 >= _punkte.Count) return _punkte[i].Minute;
        var (a, b) = (_punkte[i], _punkte[i + 1]);
        return b.Meter - a.Meter < 1e-5f ? b.Minute : a.Minute + (b.Minute - a.Minute) * Math.Clamp((meter - a.Meter) / (b.Meter - a.Meter), 0f, 1f);
    }

    /// <summary>Ist er zu dieser Minute zu sehen?</summary>
    internal bool Sichtbar(double minute)
    {
        if (Leer || minute < _punkte[0].Minute || _verborgen is { } v && minute >= v.Von && minute < v.Bis) return false;
        var meter = MeterBei(minute);
        return meter >= _von && (_amHalt || meter < _bis - 0.01f);
    }

    /// <summary>Die Stelle, die das Bild zu dieser Minute zeigt: Am Ziel bleibt er stehen, während er ausblendet.</summary>
    internal float Gezeigt(double minute) => Math.Min(MeterBei(minute), _bis);

    /// <summary>Wann das Bild am Ende der Hinfahrt am Halt ankommt (Spielminute); null, wenn die Fahrt keinen Halt hat.</summary>
    internal double? AnkunftAmHalt()
    {
        foreach (var p in _punkte)
            if (Abschnitt(Math.Min(p.Meter, _bis)) is (0, true)) return p.Minute;
        return null;
    }

    /// <summary>Stellt das Gespann so hin, wie es an dieser Stelle steht – immer gleich, egal woher das Bild kommt.</summary>
    internal void Stellen(Gespannlauf lauf, float meter)
    {
        if (_punkte.Count == 0) return;
        var i = Stelle(meter, false);
        var ab = i / Merkabstand;
        lauf.Uebernehmen(_haltungen[ab]);
        for (var k = ab * Merkabstand + 1; k <= i; k++) Weiter(lauf, k, _punkte[k].Meter, _rest);
        if (i + 1 < _punkte.Count) Weiter(lauf, i + 1, meter, _rest);
    }

    /// <summary>Der Weg des Zugpunkts auf einem Abschnitt, ein Punkt je Meter (für Wagen ohne Buchung, die dahinter fahren).</summary>
    internal Vector2[] Linie((float Von, float Bis) abschnitt)
    {
        var n = Math.Max(1, (int)MathF.Ceiling(abschnitt.Bis - abschnitt.Von));
        var linie = new Vector2[n + 1];
        for (var i = 0; i <= n; i++) linie[i] = Bahn(abschnitt.Von + (abschnitt.Bis - abschnitt.Von) * i / n).Zug;
        return linie;
    }

    /// <summary>Setzt an beiden Enden einer Linie den ersten passenden der schon ausgeholten Hofwege ein (<see cref="Einsetzen"/>); jeder Weg beginnt am Hof.</summary>
    internal static Func<Vector2[], Vector2[]> Hofwege(IReadOnlyList<(Vector2[] Roh, Vector2[] Geholt)> wege)
    {
        Vector2[] VomHof(Vector2[] weg)
        {
            foreach (var (roh, geholt) in wege)
                if (Einsetzen(weg, roh, geholt) is var neu && !ReferenceEquals(neu, weg)) return neu;
            return weg;
        }
        return linie => VomHof(VomHof(linie).Reverse().ToArray()).Reverse().ToArray();
    }

    /// <summary>
    /// Setzt einen schon ausgeholten Weg (<paramref name="geholt"/>, Bögen an Hof und engen Ecken) in eine Linie mit demselben Anfang ein: so weit, wie beide dieselbe Straße fahren und der
    /// Weg wieder durch einen Eckpunkt oder das Ende der Linie geht. Reicht ein Bogen darüber hinaus, bleibt dort die Ecke.
    /// </summary>
    internal static Vector2[] Einsetzen(Vector2[] linie, Vector2[] roh, Vector2[] geholt)
    {
        if (linie.Length < 2 || roh.Length < 2 || geholt.Length < 2 || Vector2.Distance(linie[0], roh[0]) > 0.05f) return linie;
        // so viele Eckpunkte haben Linie und Weg gemeinsam
        var gleich = 1;
        while (gleich < linie.Length && gleich < roh.Length && Vector2.Distance(linie[gleich], roh[gleich]) < 0.05f) gleich++;
        // das letzte Stück der Linie darf auf dem nächsten Stück des Wegs enden (Beginn der engen Straße)
        if (gleich == linie.Length - 1 && gleich < roh.Length && AufStrecke(linie[gleich], roh[gleich - 1], roh[gleich])) gleich++;
        for (var k = gleich - 1; k >= 1; k--)
        {
            var laufend = new List<Vector2> { geholt[0] };
            for (var i = 1; i < geholt.Length; i++)
            {
                if (AufStrecke(linie[k], geholt[i - 1], geholt[i]))
                {
                    laufend.Add(linie[k]);
                    laufend.AddRange(linie.Skip(k + 1));
                    return laufend.ToArray();
                }
                laufend.Add(geholt[i]);
            }
        }
        return linie;
    }

    private static bool AufStrecke(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        var t = d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, a + d * t) < 0.05f;
    }
}
