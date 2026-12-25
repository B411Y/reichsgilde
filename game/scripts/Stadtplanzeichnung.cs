using System.Numerics;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde;

/// <summary>Welches Stück der Karte auf dem Plan liegt (Meter der Karte, Norden oben).</summary>
public readonly record struct Planausschnitt(double X0, double Z0, double Breite, double Tiefe)
{
    public bool Enthaelt(double x, double z, double rand = 0) => x > X0 - rand && x < X0 + Breite + rand && z > Z0 - rand && z < Z0 + Tiefe + rand;
}

/// <summary>
/// Zeichnet den alten Plan der Stadt, der unter dem Würfelbrett liegt (Nutzer, WU-25): Tusche und wenig Handfarbe wie eine Karte um 1500. Alles kommt aus der Karte der
/// laufenden Partie, also aus denselben Abfragen wie die Stadt selbst: Mauern und Tore (<see cref="Mauerplan"/>), Straßen, Wasser und Brücken (<see cref="Wasserplan"/>),
/// Märkte, Kirchen, die Häuserzeilen des Anfangs (<see cref="Stadtfronten"/>), Wald und Felder. Darum gilt er für jede Stadt und für eigene Karten.
///
/// Die Straßen liegen flach auf dem Blatt, was steht, ist nach oben gezeichnet (Höhe wird zu Norden), wie auf den Vogelschaubildern der Zeit. Gemalt wird von Norden nach
/// Süden: Das Vordere verdeckt das Hintere. Ohne Godot; der Konstruktor liest die Karte (im Hauptfaden), <see cref="Zeichnen"/> darf danach im Hintergrund laufen.
/// </summary>
public sealed class Stadtplanzeichnung
{
    private static readonly Planfarbe Ziegel = new(0.80f, 0.46f, 0.35f), Schiefer = new(0.62f, 0.67f, 0.71f), Wasserblau = new(0.57f, 0.72f, 0.72f), Laub = new(0.66f, 0.74f, 0.52f),
        Ocker = new(0.93f, 0.84f, 0.63f), Stein = new(0.88f, 0.84f, 0.78f), Grund = new(0.93f, 0.89f, 0.80f), Alter = new(0.78f, 0.69f, 0.53f);

    /// <summary>Das Blatt war lange zusammengelegt: Hier laufen die Falten (Anteil der Breite und der Höhe); der Shader knickt es an denselben Stellen.</summary>
    public static readonly float[] FaltenSenkrecht = { 0.25f, 0.5f, 0.75f }, FaltenWaagerecht = { 0.5f };

    private const float Feder = 2.3f; // Strichbreite der Umrisse in Bildpunkten

    private readonly record struct Weg(Wegklasse Klasse, IReadOnlyList<Vector2> Linie, float Breite);
    private readonly record struct Wasserzug(IReadOnlyList<Vector2> Links, IReadOnlyList<Vector2> Rechts, bool Bach);

    public Planausschnitt Ausschnitt { get; }

    private readonly Planblatt _blatt;
    private readonly float _rand, _s; // Rand des Rahmens und Bildpunkte je Meter
    private readonly double _gross;   // Zeichen auf einer weiten Karte größer als in Wahrheit, damit man sie erkennt
    private readonly List<Weg> _wege = new();
    private readonly List<Wasserzug> _fluesse = new();
    private readonly List<IReadOnlyList<Vector2>> _seen = new(), _stadt = new();
    private readonly List<(IReadOnlyList<Vector2> Umriss, double Richtung, double Streifen, int Saat)> _felder = new();
    private readonly List<(Vector2 A, Vector2 B, float Breite, bool Stein)> _bruecken = new();
    private readonly List<(double Tiefe, Action Malen)> _stehend = new();
    private readonly List<(IReadOnlyList<Vector2> Umriss, int Saat)> _maerkte = new();

    public Stadtplanzeichnung(Stadtkarte karte, int breite, int hoehe)
    {
        _blatt = new Planblatt(breite, hoehe);
        _rand = breite * 0.03f;
        Ausschnitt = AusschnittVon(karte, (hoehe - 2 * _rand) / (breite - 2 * _rand));
        _s = (float)((breite - 2 * _rand) / Ausschnitt.Breite);
        _gross = Math.Clamp(5.2 / _s, 1, 3.5);
        KarteLesen(karte);
    }

    /// <summary>Wo ein Ort der Karte auf dem Blatt liegt, 0 bis 1 (dorthin fährt die Kamera).</summary>
    public Vector2 Stelle(double x, double z) => P(x, z) / new Vector2(_blatt.Breite, _blatt.Hoehe);

    /// <summary>Ein Ort der Karte auf dem Blatt; die Höhe <paramref name="h"/> (Meter) wird nach oben gezeichnet.</summary>
    private Vector2 P(double x, double z, double h = 0) => new((float)((x - Ausschnitt.X0) * _s) + _rand, (float)((z - Ausschnitt.Z0) * _s - h * _s * 0.85) + _rand);

    // ── Ausschnitt ───────────────────────────────────────────────────────────

    private static bool IstKirche(string katalog) => katalog is "dom" or "dom_katholisch" or "dom_evangelisch" or "koelner_dom" or "kirche" || katalog.StartsWith("kirche_");
    private static bool AmWasser(string katalog) => katalog is "hafen" or "hafenplatz" or "hafenkran" or "rheinkran" or "stapelhaus" or "zollstelle" or "lagerschuppen";

    /// <summary>
    /// Das Stück der Karte auf dem Blatt: die Mauern mit allem, was die Stadt ausmacht (ohne Mauern die Bauzonen, sonst das ganze Spielfeld), samt Hafen und Fluss vor der
    /// Stadt; ringsum etwas Land, bis die Form des Blattes stimmt.
    /// </summary>
    private static Planausschnitt AusschnittVon(Stadtkarte karte, double hoeheZuBreite)
    {
        var orte = karte.Mauern.SelectMany(m => m.Linie).Select(p => new Kartenort(p[0], p[1])).ToList();
        if (orte.Count < 3) orte.AddRange(karte.Bauzonen.Where(z => z.Art is Lage.Kern or Lage.Mauerring).SelectMany(z => z.Flaeche).Select(p => new Kartenort(p[0], p[1])));
        foreach (var g in karte.Gebaeude.Where(g => g.Katalog == Stadtkarte.MarktKatalog || IstKirche(g.Katalog) || AmWasser(g.Katalog) || g.Katalog.Contains("rathaus")))
        {
            var halb = (g.Grundriss is { } f ? Math.Max(f.Breite, f.Tiefe) : 10) / 2;
            orte.Add(new(g.Punkt[0] - halb, g.Punkt[1] - halb));
            orte.Add(new(g.Punkt[0] + halb, g.Punkt[1] + halb));
        }
        if (orte.Count < 2)
        {
            var feld = karte.Kartengrenzen.Spielfeld;
            orte.AddRange(new Kartenort[] { new(feld.X0, feld.Z0), new(feld.X1, feld.Z1) });
        }
        var (x0, x1, z0, z1) = (orte.Min(o => o.X), orte.Max(o => o.X), orte.Min(o => o.Z), orte.Max(o => o.Z));
        var luft = 0.06 * Math.Max(x1 - x0, z1 - z0) + 6;
        (x0, x1, z0, z1) = (x0 - luft, x1 + luft, z0 - luft - 8, z1 + luft); // im Norden mehr: Dort ragen Türme nach oben
        // Der Fluss vor der Stadt ganz, von Ufer zu Ufer, soweit er nicht zu weit ausgreift
        foreach (var lauf in karte.Gelaendeform.Wasser.Laeufe.Where(l => l.Art == "fluss"))
        {
            var (weit, tief) = ((x1 - x0) * 0.2, (z1 - z0) * 0.2);
            var nah = lauf.Punkte.Where(p => p.Ort.X > x0 && p.Ort.X < x1 && p.Ort.Z > z0 - p.Breite / 2 && p.Ort.Z < z1 + p.Breite / 2 || p.Ort.Z > z0 && p.Ort.Z < z1 && p.Ort.X > x0 - p.Breite / 2 && p.Ort.X < x1 + p.Breite / 2).ToList();
            if (nah.Count == 0) continue;
            var laengs = nah.Average(p => Math.Abs(p.RichtungX)) > 0.7; // fließt von West nach Ost: Dann zählt die Nord-Süd-Breite
            if (laengs) (z0, z1) = (Math.Max(z0 - tief, Math.Min(z0, nah.Min(p => p.Ort.Z - p.Breite / 2) - 6)), Math.Min(z1 + tief, Math.Max(z1, nah.Max(p => p.Ort.Z + p.Breite / 2) + 6)));
            else if (nah.Average(p => Math.Abs(p.RichtungZ)) > 0.7) (x0, x1) = (Math.Max(x0 - weit, Math.Min(x0, nah.Min(p => p.Ort.X - p.Breite / 2) - 6)), Math.Min(x1 + weit, Math.Max(x1, nah.Max(p => p.Ort.X + p.Breite / 2) + 6)));
        }
        var (b, t) = (x1 - x0, z1 - z0);
        var breite = Math.Max(b, t / hoeheZuBreite);
        var tiefe = breite * hoeheZuBreite;
        return new Planausschnitt((x0 + x1 - breite) / 2, (z0 + z1 - tiefe) / 2, breite, tiefe);
    }

    // ── Karte lesen ──────────────────────────────────────────────────────────

    private void KarteLesen(Stadtkarte karte)
    {
        List<Vector2> Punkte(IEnumerable<double[]> linie) => linie.Select(p => P(p[0], p[1])).ToList();

        foreach (var mauer in karte.Mauern.Where(m => m.Linie.Count > 2)) _stadt.Add(Punkte(mauer.Linie)); // eine offene Mauer endet am Ufer: Dort schließt sich die Stadt
        foreach (var w in karte.Wege) _wege.Add(new Weg(w.Klasse, Ausduennen(Punkte(w.Verlauf), 5), (float)(w.BreiteWirksam * _s * Math.Sqrt(_gross))));
        foreach (var lauf in karte.Gelaendeform.Wasser.Laeufe)
        {
            var nah = lauf.Punkte.Where(p => Ausschnitt.Enthaelt(p.Ort.X, p.Ort.Z, p.Breite + 30)).ToList();
            if (nah.Count < 2) continue;
            // Ein Bach beginnt an seiner Quelle schmal
            double Halb(Wasserpunkt p) => p.Breite / 2 * (lauf.Art == "bach" ? Math.Clamp(p.Stelle / 40, 0.12, 1) : 1);
            List<Vector2> Ufer(int seite) => Ausduennen(nah.Select(p => P(p.Ort.X - p.RichtungZ * seite * Halb(p), p.Ort.Z + p.RichtungX * seite * Halb(p))).ToList(), 9);
            _fluesse.Add(new Wasserzug(Ufer(1), Ufer(-1), lauf.Art == "bach"));
        }
        _seen.AddRange(karte.Gelaendeform.Wasser.Seen.Select(s => s.Umriss).Concat(karte.Gelaendeform.Wasser.Becken.Select(b => b.Umriss)).Where(u => u.Count > 2).Select(u => u.Select(o => P(o.X, o.Z)).ToList()));
        foreach (var q in karte.Wasserplan.Bruecken.Where(q => Ausschnitt.Enthaelt(q.Mitte.X, q.Mitte.Z, 40)))
            _bruecken.Add((P(q.UferA.X, q.UferA.Z), P(q.UferB.X, q.UferB.Z), (float)(q.Breite * _s * Math.Sqrt(_gross)), q.Art == Uebergangsart.Steinbruecke));
        var nummer = 0;
        foreach (var f in karte.Natur.Felder.Where(f => f.Flaeche.Any(p => Ausschnitt.Enthaelt(p[0], p[1])))) _felder.Add((Punkte(f.Flaeche), f.Richtung, f.Streifen, nummer++));

        foreach (var mauer in karte.Mauern)
        {
            var plan = Mauerplan.Von(mauer);
            var zuege = Mauerzuege(plan).ToList();
            foreach (var (m, umgeklappt) in zuege) Stehend(m.X, m.Z, m.Z, () => Mauerstueck(m, umgeklappt));
            // Ein Tor steht immer von vorn da: In einer umgeklappten Mauer bliebe darüber und darunter eine Lücke
            foreach (var t in plan.Tore.Select(t => t.Lage))
                foreach (var seite in new[] { -1, 1 })
                {
                    var stueck = t with { X = t.X + seite * t.EntlangX * Mauerplan.TorAbstand / 2, Z = t.Z + seite * t.EntlangZ * Mauerplan.TorAbstand / 2, Laenge = Mauerplan.TorAbstand };
                    if (zuege.Count > 0 && zuege.MinBy(z => Math.Abs(z.Stueck.X - stueck.X) + Math.Abs(z.Stueck.Z - stueck.Z)).Umgeklappt) Stehend(stueck.X, stueck.Z, t.Z, () => Mauerstueck(stueck, true)); // vor dem Tor gemalt, das Tor deckt den Ansatz zu
                }
            foreach (var t in plan.Ecktuerme.Concat(plan.Tuerme)) Stehend(t.X, t.Z, t.Z + 2, () => Rundturm(t.X, t.Z, 3.1 * _gross, 10 * _gross, 6.5 * _gross, Ziegel));
            foreach (var t in plan.Tore) Stehend(t.Lage.X, t.Lage.Z, t.Lage.Z + 3.5, () => Tor(t.Lage.X, t.Lage.Z));
        }
        foreach (var g in karte.Gebaeude) Gebaeude(g);
        var gesetzt = new List<(double X, double Z)>();
        var mauern = karte.Mauern.Select(m => Orte(m.Geschlossen ? m.Linie.Append(m.Linie[0]) : m.Linie)).ToList();
        foreach (var h in karte.Fronten.Parzellen.Where(h => !h.StartFrei))
        {
            if (_gross > 1.25 && gesetzt.Any(o => Math.Abs(o.X - h.X) + Math.Abs(o.Z - h.Z) < 7 * _gross)) continue; // auf einer weiten Karte nur jedes zweite oder dritte Haus, dafür größer
            gesetzt.Add((h.X, h.Z));
            var saat = (int)(h.X * 31 + h.Z * 57);
            var (traufe, first) = ((2.9 + 0.8 * h.Stufe) * _gross, (4 + 0.8 * h.Stufe + h.Breite * 0.55) * _gross);
            // Steht das Haus südlich seiner Straße, verdeckte sein Dach sie: Es rückt so weit ab, dass sie frei bleibt, aber nie an oder über die Mauer
            var ab = Math.Max(0, h.Tz) * (first * 0.85 - 0.6);
            while (ab > 0 && mauern.Any(m => Nah(new(h.X + h.Tx * (h.Tiefe / 2 + ab), h.Z + h.Tz * (h.Tiefe / 2 + ab)), m, h.Breite / 2 + 2))) ab = ab < 0.5 ? 0 : ab - 0.5;
            var (hx, hz) = (h.X + h.Tx * ab, h.Z + h.Tz * ab);
            Stehend(hx, hz, hz, () => Satteldach(hx, hz, h.Breite / 2 * _gross * 0.96, h.Tiefe / 2 * _gross * 0.96, h.Tx, h.Tz, traufe, first, Planblatt.Streu(saat, 5) < 0.14f ? Schiefer : Ziegel, saat));
        }
        Baeume(karte, mauern, gesetzt);
    }

    private static List<Kartenort> Orte(IEnumerable<double[]> linie) => linie.Select(Kartenort.Aus).ToList();

    private void Stehend(double x, double z, double tiefe, Action malen)
    {
        if (Ausschnitt.Enthaelt(x, z, 30 * _gross)) _stehend.Add((tiefe, malen));
    }

    private static List<Vector2> Ausduennen(List<Vector2> linie, float abstand)
    {
        var aus = new List<Vector2> { linie[0] };
        for (var i = 1; i < linie.Count; i++)
            if (i == linie.Count - 1 || (linie[i] - aus[^1]).Length() >= abstand) aus.Add(linie[i]);
        return aus;
    }

    private void Gebaeude(Kartengebaeude g)
    {
        var (x, z) = (g.Punkt[0], g.Punkt[1]);
        var gross = g.Baustein?.Groesse is { Length: 2 } m ? (B: m[0] * g.Massstab, T: m[1] * g.Massstab) : (B: 10, T: 8);
        var vorn = Kartengeometrie.Dreh(0, 1, g.Drehung); // dorthin zeigt die Vorderseite
        if (g.Katalog == Stadtkarte.MarktKatalog)
        {
            var (hx, hz) = (gross.B / 2, gross.T / 2);
            if (Ausschnitt.Enthaelt(x, z, 20))
                _maerkte.Add((new[] { (-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz) }.Select(e => Kartengeometrie.Dreh(e.Item1, e.Item2, g.Drehung)).Select(o => P(x + o.X, z + o.Z)).ToList(), (int)(x * 3 + z)));
            // Ein paar Buden an den Rändern, das Marktkreuz in der Mitte
            foreach (var (bx, bz) in new[] { (-0.62, -0.5), (0.05, -0.62), (0.64, -0.42), (-0.6, 0.34), (0.58, 0.4) }) Stehend(x, z, z + bz * hz, () => Bude(x + bx * hx, z + bz * hz));
            Stehend(x, z, z, () => Marktkreuz(x, z));
        }
        else if (IstKirche(g.Katalog)) Stehend(x, z, z, () => Kirche(x, z, gross.B, gross.T, vorn.X, vorn.Z, g.Katalog.Contains("dom")));
        else if (g.Katalog.Contains("rathaus")) Stehend(x, z, z + 1, () => Rathaus(x, z, gross.B, gross.T, vorn.X, vorn.Z));
        else if (g.Katalog is "hafenkran" or "rheinkran") Stehend(x, z, z, () => Kran(x, z));
        else if (g.Katalog == "wachturm") Stehend(x, z, z, () => Rundturm(x, z, 2.6 * _gross, 11 * _gross, 5 * _gross, Ziegel));
        else if (g.Katalog is "stapelhaus" or "zollstelle" or "lagerschuppen" or "bauernhof" or "klosterhof" or "holzschlag" or "hafenplatz" or "hafen")
        {
            var (b, t) = g.Katalog is "stapelhaus" or "zollstelle" or "lagerschuppen" ? (gross.B, gross.T) : (9.0, 7.0); // Höfe und Hafen: ein Haus steht für die ganze Anlage
            var quer = b >= t ? Kartengeometrie.Dreh(1, 0, g.Drehung) : vorn;
            Stehend(x, z, z, () => Satteldach(x, z, Math.Min(b, t) / 2 * _gross, Math.Max(b, t) / 2 * _gross, quer.X, quer.Z, 5 * _gross, (5 + Math.Min(b, t) * 0.5) * _gross, Ziegel, (int)(x * 5 + z)));
        }
    }

    // ── Zeichnen ─────────────────────────────────────────────────────────────

    /// <summary>Zeichnet das ganze Blatt. <paramref name="name"/>: die Umrisse der Buchstaben des Stadtnamens (Nullpunkt links auf der Grundlinie), sonst bleibt die Schriftrolle weg.</summary>
    public byte[] Zeichnen(IReadOnlyList<IReadOnlyList<Vector2>>? name = null)
    {
        foreach (var stadt in _stadt) _blatt.Flaeche(stadt, Grund, 0.9f, Vector2.Zero);
        foreach (var (umriss, richtung, streifen, saat) in _felder) Feld(umriss, richtung, streifen, saat);
        Wasser();
        Strassen();
        foreach (var (umriss, saat) in _maerkte) Markt(umriss, saat);
        foreach (var b in _bruecken) Bruecke(b.A, b.B, b.Breite, b.Stein);
        foreach (var (_, malen) in _stehend.OrderBy(s => s.Tiefe)) malen();
        if (name is { Count: > 0 }) Schriftrolle(name);
        Rahmen();
        _blatt.Altern(Alter, FaltenSenkrecht, FaltenWaagerecht);
        return _blatt.Rgb();
    }

    /// <summary>Gibt den Arbeitsspeicher der fertigen Zeichnung frei; <see cref="Stelle"/> gilt weiter.</summary>
    public void Freigeben() => _blatt.Freigeben();

    /// <summary>Wie viel des Blattes Tinte trägt (Tests).</summary>
    public double Tintenanteil => _blatt.Tintenanteil;

    /// <summary>Die Kanten einer Linie in gegebener Breite.</summary>
    private static (List<Vector2> Links, List<Vector2> Rechts) Seiten(IReadOnlyList<Vector2> linie, float breite)
    {
        var (links, rechts) = (new List<Vector2>(), new List<Vector2>());
        for (var i = 0; i < linie.Count; i++)
        {
            var d = linie[Math.Min(i + 1, linie.Count - 1)] - linie[Math.Max(i - 1, 0)];
            if (d.LengthSquared() < 1e-6f) continue;
            var n = Vector2.Normalize(new Vector2(-d.Y, d.X)) * breite / 2;
            links.Add(linie[i] - n);
            rechts.Add(linie[i] + n);
        }
        return (links, rechts);
    }

    private static List<Vector2> Band(List<Vector2> links, List<Vector2> rechts) => links.Concat(Enumerable.Reverse(rechts)).ToList();

    private void Wasser()
    {
        var flaechen = _fluesse.Select(f => (IReadOnlyList<Vector2>)f.Links.Concat(f.Rechts.Reverse()).ToList()).Concat(_seen).ToList();
        foreach (var f in flaechen) _blatt.Frei(f);
        _blatt.Flaechen(flaechen, Wasserblau, 0.7f);
        foreach (var f in _fluesse)
            foreach (var ufer in new[] { f.Links, f.Rechts })
            {
                if (!f.Bach) _blatt.Pinsel(ufer, 34, Wasserblau, 0.55f); // am Ufer läuft die Farbe zusammen
                _blatt.Strich(ufer, f.Bach ? 1.7f : Feder);
            }
        foreach (var see in _seen) _blatt.Strich(see, Feder, 1, true);
        // Mündungen: Wo ein Lauf in einen anderen oder in einen See fließt, liegt kein Ufer quer im Wasser. Etwas schmaler, sonst nähme es die eigenen Ufer mit
        foreach (var f in _fluesse)
        {
            var mitte = f.Links.Zip(f.Rechts, (l, r) => (L: l, R: r, D: (r - l) * Math.Min(0.4f, 3 / Math.Max((r - l).Length(), 1)))).ToList();
            _blatt.TinteFrei(Band(mitte.Select(m => m.L + m.D).ToList(), mitte.Select(m => m.R - m.D).ToList()));
        }
        foreach (var see in _seen)
        {
            var schwerpunkt = see.Aggregate((a, b) => a + b) / see.Count;
            _blatt.TinteFrei(see.Select(p => p + (schwerpunkt - p) * Math.Min(0.4f, 3 / Math.Max((schwerpunkt - p).Length(), 1))).ToList());
        }
        foreach (var f in _fluesse.Where(f => !f.Bach)) Wellen(f);
    }

    /// <summary>Kurze Wellenzüge in Fließrichtung, versetzt wie von Hand gestreut.</summary>
    private void Wellen(Wasserzug f)
    {
        var n = Math.Min(f.Links.Count, f.Rechts.Count);
        for (var i = 2; i + 8 < n; i += 3)
            for (var spur = 0; spur < 7; spur++)
            {
                if (Planblatt.Streu(i, spur, 61) > 0.24f) continue;
                var quer = (spur + 0.5f + 0.7f * (Planblatt.Streu(i, spur, 62) - 0.5f)) / 7;
                var breite = (f.Links[i] - f.Rechts[i]).Length();
                if (Math.Min(quer, 1 - quer) * breite < 14 || breite < 60) continue;
                var welle = new List<Vector2>();
                var schritte = 4 + (int)(4 * Planblatt.Streu(i, spur, 63));
                for (var k = 0; k <= schritte * 4; k++)
                {
                    var stelle = Math.Min(i + k * 0.25f, n - 1.001f);
                    var j = (int)stelle;
                    var p = Vector2.Lerp(Vector2.Lerp(f.Links[j], f.Links[j + 1], stelle - j), Vector2.Lerp(f.Rechts[j], f.Rechts[j + 1], stelle - j), quer);
                    var d = Vector2.Normalize(f.Links[j + 1] - f.Links[j]);
                    welle.Add(p + new Vector2(-d.Y, d.X) * 2.1f * MathF.Sin(k * 0.25f * MathF.PI));
                }
                _blatt.Strich(welle, 1.4f, 0.55f, false, 16);
            }
    }

    private void Strassen()
    {
        bool InDerStadt(Wegklasse k) => k is Wegklasse.Haupt or Wegklasse.Ring or Wegklasse.Wall or Wegklasse.Gasse;
        var baender = _wege.Where(w => InDerStadt(w.Klasse) || w.Klasse == Wegklasse.Land).Select(w => (w, Seiten: Seiten(w.Linie, w.Breite))).ToList();
        // Erst alle Ränder, dann alle Bahnen leeren: So laufen Straßen offen ineinander
        foreach (var (w, seiten) in baender)
            foreach (var seite in new[] { seiten.Links, seiten.Rechts }) _blatt.Strich(seite, w.Klasse == Wegklasse.Land ? 1.8f : 1.5f, w.Klasse == Wegklasse.Land ? 0.85f : 0.6f);
        foreach (var (w, _) in baender)
        {
            var (links, rechts) = Seiten(w.Linie, Math.Max(2, w.Breite - 3)); // etwas schmaler, damit die eigenen Ränder stehen bleiben
            _blatt.Frei(Band(links, rechts));
        }
        foreach (var w in _wege.Where(w => !InDerStadt(w.Klasse) && w.Klasse != Wegklasse.Land)) _blatt.Gestrichelt(w.Linie, 1.7f, 13, 9, 0.8f);
        // Fahrspuren auf den Landstraßen
        foreach (var (w, _) in baender.Where(b => b.w.Klasse == Wegklasse.Land)) _blatt.Gestrichelt(w.Linie, 1.1f, 26, 34, 0.35f);
    }

    private void Bruecke(Vector2 a, Vector2 b, float breite, bool stein)
    {
        var laengs = Vector2.Normalize(b - a);
        var quer = new Vector2(-laengs.Y, laengs.X);
        (a, b) = (a - laengs * 5, b + laengs * 5);
        var bahn = new[] { a - quer * breite / 2, b - quer * breite / 2, b + quer * breite / 2, a + quer * breite / 2 };
        _blatt.Frei(bahn);
        var laenge = (b - a).Length();
        var suedlich = quer.Y >= 0 ? 1 : -1; // die Seite zum Betrachter: Dort sieht man Pfeiler und Bögen
        var kante = a + quer * suedlich * breite / 2;
        var felder = Math.Max(1, (int)MathF.Round(laenge / (stein ? 62 : 34)));
        if (Math.Abs(laengs.X) > 0.35f)
            for (var i = 0; i < felder; i++)
            {
                var (von, bis) = (kante + laengs * laenge * i / felder, kante + laengs * laenge * (i + 1) / felder);
                var tief = new Vector2(0, stein ? 16 : 10);
                var bogen = new List<Vector2> { von, von + tief };
                if (stein) for (var k = 0; k <= 10; k++) bogen.Add(Vector2.Lerp(von + laengs * 5, bis - laengs * 5, k / 10f) + tief - new Vector2(0, 13 * MathF.Sin(k / 10f * MathF.PI)));
                bogen.Add(bis + tief);
                bogen.Add(bis);
                _blatt.Frei(bogen);
                if (stein) _blatt.Flaeche(bogen, Stein, 0.8f);
                _blatt.Strich(bogen, 1.8f);
            }
        if (stein) _blatt.Flaeche(bahn, Stein, 0.35f);
        for (var s = 9f; s < laenge - 4; s += stein ? 21 : 9) _blatt.Strich(a + laengs * s - quer * breite * 0.42f, a + laengs * s + quer * breite * 0.42f, 1.1f, stein ? 0.3f : 0.55f, 3); // Platten oder Bohlen
        foreach (var seite in new[] { -1, 1 }) _blatt.Strich(a + quer * seite * breite / 2, b + quer * seite * breite / 2, Feder + 0.4f, 1, 3);
    }

    private void Markt(IReadOnlyList<Vector2> umriss, int saat)
    {
        _blatt.Frei(umriss);
        _blatt.Flaeche(umriss, Ocker, 0.55f);
        _blatt.Strich(umriss, 1.6f, 0.75f, true);
        // Pflaster: lose Tupfen
        var (x0, x1, y0, y1) = (umriss.Min(p => p.X), umriss.Max(p => p.X), umriss.Min(p => p.Y), umriss.Max(p => p.Y));
        for (var i = 0; i < 46; i++)
        {
            var p = new Vector2(x0 + (x1 - x0) * (0.06f + 0.88f * Planblatt.Streu(i, saat, 71)), y0 + (y1 - y0) * (0.06f + 0.88f * Planblatt.Streu(i, saat, 72)));
            _blatt.Strich(p, p + new Vector2(4 + 3 * Planblatt.Streu(i, saat, 73), 0.6f), 1.2f, 0.4f, 2);
        }
    }

    private void Feld(IReadOnlyList<Vector2> umriss, double richtung, double streifen, int saat)
    {
        _blatt.Flaeche(umriss, saat % 3 == 1 ? Laub : Ocker, saat % 3 == 1 ? 0.3f : 0.42f);
        var w = richtung * Math.PI / 180;
        var laengs = new Vector2((float)Math.Sin(w), (float)Math.Cos(w));
        _blatt.Schraffur(umriss, laengs, Math.Max(13, (float)streifen * _s * 0.5f), 1.2f, 0.42f);
        _blatt.Gestrichelt(umriss.Append(umriss[0]).ToList(), 1.5f, 16, 6, 0.65f);
    }

    // ── Was steht ────────────────────────────────────────────────────────────

    /// <summary>
    /// Die Mauerstücke, und ob sie umgeklappt gezeichnet werden: Läuft ein Mauerzug quer im Bild, steht er aufrecht; läuft er von Nord nach Süd, sähe man ihn nur von oben. Dort
    /// ist er nach außen umgeklappt, wie die Zeichner es damals machten. Entschieden wird je Zug zwischen zwei Toren oder Ecktürmen, dort fällt der Wechsel nicht auf.
    /// </summary>
    private static IEnumerable<(Mauerlage Stueck, bool Umgeklappt)> Mauerzuege(Mauerplan plan)
    {
        static Vector2[] Enden(Mauerlage m) => new[] { -1, 1 }.Select(s => new Vector2((float)(m.X + s * m.EntlangX * m.Laenge / 2), (float)(m.Z + s * m.EntlangZ * m.Laenge / 2))).ToArray();
        var zuege = new List<List<Mauerlage>>();
        foreach (var m in plan.Stuecke)
        {
            var neu = zuege.Count == 0;
            if (!neu)
            {
                var (a, b) = Enden(zuege[^1][^1]).SelectMany(p => Enden(m).Select(q => (p, q))).MinBy(x => (x.p - x.q).Length());
                neu = (a - b).Length() > 4 || plan.Ecktuerme.Any(t => (new Vector2((float)t.X, (float)t.Z) - (a + b) / 2).Length() < 4);
            }
            if (neu) zuege.Add(new());
            zuege[^1].Add(m);
        }
        foreach (var zug in zuege)
        {
            var (von, bis) = (zug[0], zug[^1]);
            var (dx, dz) = zug.Count == 1 ? (von.EntlangX, von.EntlangZ) : (bis.X - von.X, bis.Z - von.Z);
            foreach (var m in zug) yield return (m, Math.Abs(dx) < 0.8 * Math.Abs(dz));
        }
    }

    /// <summary>Ein Mauerstück mit Zinnen, aufrecht oder nach außen umgeklappt (<see cref="Mauerzuege"/>), dann etwas niedriger.</summary>
    private void Mauerstueck(Mauerlage m, bool umgeklappt)
    {
        var hoch = (umgeklappt ? new Vector2((float)m.FeldX, (float)m.FeldZ) * 0.6f : new Vector2(0, -1)) * (float)(6.4 * _gross * _s * 0.85);
        var halb = m.Laenge / 2 + 0.3;
        var (a, e) = (P(m.X - m.EntlangX * halb, m.Z - m.EntlangZ * halb), P(m.X + m.EntlangX * halb, m.Z + m.EntlangZ * halb));
        var wand = new[] { a, e, e + hoch, a + hoch };
        _blatt.Frei(wand);
        _blatt.Flaeche(wand, Stein, 0.95f, Vector2.Zero);
        _blatt.Strich(a, e, Feder, 1, 0);
        _blatt.Strich(a + hoch, e + hoch, 1.8f, 0.95f, 0);
        _blatt.Strich(a + hoch * 0.78f, e + hoch * 0.78f, 1.2f, 0.6f, 0); // Wehrgang
        var saat = (int)(m.X * 17 + m.Z * 29);
        var laengs = Vector2.Normalize(e - a);
        for (var i = 0; i < 3; i++) // einige Fugen, ungleich verteilt
        {
            var fuge = Vector2.Lerp(a, e, 0.1f + 0.75f * Planblatt.Streu(i, saat, 81)) + hoch * (0.14f + 0.5f * Planblatt.Streu(i, saat, 82));
            _blatt.Strich(fuge, fuge + laengs * 7, 1.1f, 0.5f, 2);
        }
        var zahl = Math.Max(1, (int)Math.Round(m.Laenge / (2.1 * _gross)));
        var (breit, hebt) = (laengs * (float)(0.55 * _gross) * _s, Vector2.Normalize(hoch) * (float)(1.25 * _gross) * _s);
        for (var i = 0; i < zahl; i++)
        {
            var fuss = Vector2.Lerp(P(m.X - m.EntlangX * m.Laenge / 2, m.Z - m.EntlangZ * m.Laenge / 2), P(m.X + m.EntlangX * m.Laenge / 2, m.Z + m.EntlangZ * m.Laenge / 2), (i + 0.5f) / zahl) + hoch;
            var zinne = new[] { fuss - breit, fuss - breit + hebt, fuss + breit + hebt, fuss + breit };
            _blatt.Frei(zinne);
            _blatt.Flaeche(zinne, Stein, 0.95f, Vector2.Zero);
            _blatt.Strich(zinne, 1.6f, 0.95f, false, 0);
        }
    }

    private static List<Vector2> Bogen(Vector2 mitte, float rx, float ry, float von, float bis, int teile = 14) =>
        Enumerable.Range(0, teile + 1).Select(k => mitte + new Vector2(rx * MathF.Cos(von + (bis - von) * k / teile), ry * MathF.Sin(von + (bis - von) * k / teile))).ToList();

    /// <summary>Ein runder Turm mit Kegeldach.</summary>
    private void Rundturm(double x, double z, double radius, double hoch, double dach, Planfarbe farbe)
    {
        var fuss = P(x, z);
        var r = (float)radius * _s;
        var (h, d) = ((float)(hoch * _s * 0.85), (float)(dach * _s * 0.85));
        var oben = fuss - new Vector2(0, h);
        var leib = Bogen(fuss, r, r * 0.42f, 0, MathF.PI).Append(oben - new Vector2(r, 0)).Append(oben + new Vector2(r, 0)).ToList();
        var traufe = r * 1.22f;
        var kegel = Bogen(oben, traufe, r * 0.4f, 0, MathF.PI).Append(oben - new Vector2(0, d)).ToList();
        _blatt.Frei(leib);
        _blatt.Frei(kegel);
        _blatt.Flaeche(leib, Stein, 0.8f);
        _blatt.Flaeche(kegel, farbe, 0.85f);
        _blatt.Strich(leib, Feder, 1, true);
        for (var i = 0; i < 4; i++) // Schatten rechts, dem Rund folgend
        {
            var u = 0.35f + 0.17f * i;
            _blatt.Strich(fuss + new Vector2(r * u, r * 0.42f * MathF.Sqrt(1 - u * u)), oben + new Vector2(r * u, r * 0.38f), 1.2f, 0.75f, 5);
        }
        _blatt.Strich(kegel, Feder, 1, true);
        for (var i = 0; i < 3; i++) _blatt.Strich(oben + new Vector2(traufe * (0.3f + 0.24f * i), r * 0.32f), oben + new Vector2(traufe * 0.06f * (i + 1), -d * 0.86f), 1.1f, 0.7f, 5);
        _blatt.Strich(oben + new Vector2(-r * 0.3f, h * 0.36f), oben + new Vector2(-r * 0.3f, h * 0.56f), 2.6f, 1, 2); // Scharte
        _blatt.Strich(oben - new Vector2(0, d - 1), oben - new Vector2(0, d + 9), 1.6f, 1, 2);
    }

    /// <summary>Ein Stadttor: Torhaus mit Bogen und Walmdach zwischen zwei runden Türmen, immer von vorn.</summary>
    private void Tor(double x, double z)
    {
        var g = _gross;
        Rundturm(x - 5.0 * g, z - 0.4, 2.3 * g, 9.5 * g, 5 * g, Ziegel);
        Rundturm(x + 5.0 * g, z - 0.4, 2.3 * g, 9.5 * g, 5 * g, Ziegel);
        var haus = new[] { P(x - 3.6 * g, z + 1), P(x + 3.6 * g, z + 1), P(x + 3.6 * g, z + 1, 9 * g), P(x - 3.6 * g, z + 1, 9 * g) };
        var dach = new[] { P(x - 4.3 * g, z + 1, 8.8 * g), P(x + 4.3 * g, z + 1, 8.8 * g), P(x + 2.2 * g, z + 1, 14.2 * g), P(x - 2.2 * g, z + 1, 14.2 * g) };
        _blatt.Frei(haus);
        _blatt.Frei(dach);
        _blatt.Flaeche(haus, Stein, 0.75f);
        _blatt.Flaeche(dach, Schiefer, 0.9f);
        _blatt.Strich(haus, Feder, 1, true);
        _blatt.Strich(dach, Feder, 1, true);
        _blatt.Schraffur(new[] { P(x + 1.1 * g, z + 1, 9.2 * g), P(x + 4.1 * g, z + 1, 9.2 * g), P(x + 2.1 * g, z + 1, 14 * g), P(x + 0.9 * g, z + 1, 14 * g) }, new Vector2(-0.32f, -1), 5.5f, 1.1f, 0.65f);
        var (mitte, b) = (P(x, z + 1, 2.7 * g), (float)(1.75 * g) * _s);
        var bogen = Bogen(mitte, b, b * 1.15f, MathF.PI, MathF.Tau).Append(P(x + 1.75 * g, z + 1)).Append(P(x - 1.75 * g, z + 1)).ToList();
        _blatt.Schwarz(new[] { bogen }, 0.9f);
        _blatt.Strich(Bogen(mitte, b * 1.3f, b * 1.42f, MathF.PI, MathF.Tau), 1.3f, 0.8f);
        foreach (var fx in new[] { -1.9, 0, 1.9 }) _blatt.Strich(P(x + fx * g, z + 1, 6.6 * g), P(x + fx * g, z + 1, 7.8 * g), 2.2f, 1, 2);
    }

    /// <summary>
    /// Ein Haus mit Satteldach. (<paramref name="fx"/>, <paramref name="fz"/>): Richtung des Firsts; <paramref name="b"/> halbe Breite quer dazu, <paramref name="l"/> halbe Länge;
    /// Höhe der Traufe und des Firsts in Metern. Gezeichnet werden nur die Seiten, die man von Süden und oben sieht.
    /// </summary>
    private void Satteldach(double x, double z, double b, double l, double fx, double fz, double traufe, double first, Planfarbe farbe, int saat, bool fenster = true)
    {
        var (qx, qz) = (-fz, fx);
        Vector2 E(double laengs, double quer, double hoch) => P(x + fx * laengs + qx * quer, z + fz * laengs + qz * quer, hoch);
        var walm = 1.04 - 0.3 * Math.Clamp(1 - Math.Abs(fz) * 3, 0, 1); // liegt der First quer im Bild, ist er kürzer als die Traufe: Sonst sähe das Dach wie eine Kiste aus
        var flaechen = new List<(Vector2[] Umriss, int Art, double NachOsten)>(); // Art 0 Giebel, 1 Wand, 2 Dach
        foreach (var s in new[] { -1, 1 })
        {
            if (fz * s > 0.02) flaechen.Add((new[] { E(l * s, -b, 0), E(l * s, b, 0), E(l * s, b, traufe), E(l * s, 0, first), E(l * s, -b, traufe) }, 0, fx * s));
            if (qz * s > 0.02) flaechen.Add((new[] { E(-l, b * s, 0), E(l, b * s, 0), E(l, b * s, traufe), E(-l, b * s, traufe) }, 1, qx * s));
            if (b + (first - traufe) * qz * s * 0.85 > 0.05) flaechen.Add((new[] { E(-l * 1.04, b * s * 1.08, traufe * 0.97), E(l * 1.04, b * s * 1.08, traufe * 0.97), E(l * walm, 0, first), E(-l * walm, 0, first) }, 2, qx * s));
        }
        foreach (var f in flaechen) _blatt.Frei(f.Umriss);
        foreach (var f in flaechen.Where(f => f.Art == 2)) _blatt.Flaeche(f.Umriss, farbe, 0.72f + 0.25f * Planblatt.Streu(saat, 3));
        foreach (var f in flaechen.OrderBy(f => f.Art))
        {
            if (f.Art == 2)
            {
                // Ziegelreihen: Striche vom First zur Traufe, auf der Schattenseite dicht und durchgezogen, im Licht nur angesetzt
                var schatten = f.NachOsten > 0.25;
                var (a, e, eo, ao) = (f.Umriss[0], f.Umriss[1], f.Umriss[2], f.Umriss[3]);
                var zahl = Math.Max(2, (int)((e - a).Length() / (schatten ? 6.5f : 9.5f)));
                for (var i = 1; i < zahl; i++)
                {
                    var t = (i + 0.3f * (Planblatt.Streu(i, saat, 91) - 0.5f)) / zahl;
                    var (unten, oben) = (Vector2.Lerp(a, e, t), Vector2.Lerp(ao, eo, t));
                    var von = schatten ? 0.04f : 0.5f * Planblatt.Streu(i, saat, 92);
                    _blatt.Strich(Vector2.Lerp(unten, oben, von), Vector2.Lerp(unten, oben, schatten ? 0.96f : von + 0.25f + 0.2f * Planblatt.Streu(i, saat, 93)), 1.1f, schatten ? 0.72f : 0.5f, 4);
                }
            }
            else if (f.NachOsten > 0.25) _blatt.Schraffur(f.Umriss, new Vector2(0.45f, -1), 5.5f, 1.05f, 0.6f);
            _blatt.Strich(f.Umriss, f.Art == 2 ? Feder : Feder - 0.3f, 1, true);
            if (!fenster || f.Art == 2) continue;
            // Fenster in jede Wand, die Tür nur in die, die am meisten zum Betrachter zeigt
            var (l0, r0) = (f.Umriss[0], f.Umriss[1]);
            var breite = (r0 - l0).Length();
            if (breite < 15) continue;
            var hoch = new Vector2(0, -(float)(traufe * _s * 0.85));
            if (f.Art == 0 == Math.Abs(fz) >= Math.Abs(qz))
            {
                var halb = (r0 - l0) * Math.Min(3.4f / breite, 0.09f);
                var schwelle = Vector2.Lerp(l0, r0, 0.32f + 0.36f * Planblatt.Streu(saat, 7));
                _blatt.Schwarz(new[] { new[] { schwelle - halb, schwelle + halb, schwelle + halb + hoch * 0.42f, schwelle - halb + hoch * 0.42f } }, 0.85f);
            }
            for (var i = 0; i < 3; i++)
            {
                var t = 0.2f + 0.3f * i;
                var p = Vector2.Lerp(l0, r0, t) + hoch * 0.72f;
                _blatt.Strich(p, p + new Vector2(0, -4.5f), 2.4f, 0.8f, 1);
            }
        }
    }

    private void Rathaus(double x, double z, double b, double t, double vx, double vz)
    {
        var (halbB, halbT) = (b / 2 * _gross, t / 2 * _gross);
        Satteldach(x, z, halbT, halbB, -vz, vx, 8 * _gross, 14.5 * _gross, Schiefer, (int)(x + z * 3));
        Turm(x, z + halbT * 0.1, 1.3 * _gross, 13.5 * _gross, 3.4 * _gross, 6 * _gross, Schiefer); // Dachreiter
    }

    /// <summary>Ein viereckiger Turm mit spitzem Helm, dessen Fuß in der Höhe <paramref name="von"/> steht (Dachreiter) oder auf dem Boden.</summary>
    private void Turm(double x, double z, double halb, double von, double hoch, double helm, Planfarbe farbe, bool kreuz = false)
    {
        var leib = new[] { P(x - halb, z, von), P(x + halb, z, von), P(x + halb, z, von + hoch), P(x - halb, z, von + hoch) };
        var ueber = halb * 1.16;
        var (l, r, spitze) = (P(x - ueber, z, von + hoch), P(x + ueber, z, von + hoch), P(x, z, von + hoch + helm));
        var kante = P(x + halb * 0.32, z, von + hoch - halb * 0.25); // die vordere Kante des Helms
        _blatt.Frei(leib);
        _blatt.Frei(new[] { l, kante, r, spitze });
        _blatt.Flaeche(leib, Stein, 0.7f);
        _blatt.Flaeche(new[] { l, kante, r, spitze }, farbe, 0.9f);
        _blatt.Strich(leib, Feder, 1, true);
        _blatt.Schraffur(new[] { P(x + halb * 0.35, z, von), leib[1], leib[2], P(x + halb * 0.35, z, von + hoch) }, new Vector2(0.4f, -1), 5.5f, 1.1f, 0.65f);
        _blatt.Strich(new[] { l, kante, r, spitze }, Feder, 1, true);
        _blatt.Strich(kante, spitze, 1.4f, 0.8f);
        _blatt.Schraffur(new[] { kante, r, spitze }, spitze - r, 5, 1.1f, 0.7f);
        var breite = (float)(2 * halb) * _s;
        if (breite > 12)
            for (var stock = 0; stock < 3; stock++)
            {
                var y = von + hoch * (0.3 + 0.24 * stock);
                if (stock > 0) _blatt.Strich(P(x - halb, z, y - hoch * 0.07), P(x + halb, z, y - hoch * 0.07), 1.2f, 0.7f, 2);
                foreach (var fx in new[] { -0.42, 0.12 }) _blatt.Strich(P(x + fx * halb, z, y), P(x + fx * halb, z, y + hoch * 0.12), Math.Min(3.2f, breite * 0.09f), 0.95f, 1);
            }
        if (!kreuz) return;
        var knauf = spitze - new Vector2(0, 11);
        _blatt.Strich(spitze, knauf, 1.7f, 1, 1);
        _blatt.Strich(knauf + new Vector2(-4, 4), knauf + new Vector2(4, 4), 1.7f, 1, 1);
    }

    /// <summary>
    /// Eine Kirche: Langhaus mit hohem Dach, runder Chor am hinteren Ende, vorn ein Turm, beim Dom zwei. Größer als in Wahrheit, wie auf den Karten der Zeit.
    /// </summary>
    private void Kirche(double x, double z, double breite, double laenge, double vx, double vz, bool dom)
    {
        var g = _gross * (dom ? 1.12 : 1.2);
        if (laenge < breite) laenge = breite * 1.4;
        var (l, b) = (laenge / 2 * g, breite * 0.33 * g);
        var teile = new List<(double Z, Action Malen)>();
        var (chorX, chorZ) = (x - vx * l * 0.72, z - vz * l * 0.72);
        teile.Add((chorZ - 0.01 - (vz < -0.5 ? 0 : 0.4), () => Rundturm(chorX, chorZ, b * 0.86, 8.5 * g, 5 * g, Schiefer)));
        teile.Add((z, () => Satteldach(x - vx * l * 0.04, z - vz * l * 0.04, b, l * 0.72, vx, vz, 9.5 * g, 17.5 * g, Schiefer, (int)(x * 7 + z), false)));
        teile.Add((z + 0.01, () => Kirchenfenster(x, z, l, b, vx, vz, g)));
        teile.Add((z + 0.02, () => Turm(x - vx * l * 0.3, z - vz * l * 0.3, 0.75 * g, 16.5 * g, 1.6 * g, 6.5 * g, Schiefer, true)));
        var turm = breite * 0.17 * g;
        foreach (var seite in dom ? new[] { -1.0, 1.0 } : new[] { 0.0 })
        {
            var (tx, tz) = (x + vx * l * 0.74 - vz * seite * b * 0.78, z + vz * l * 0.74 + vx * seite * b * 0.78);
            // Stehen beide Türme hintereinander (Front nach Westen oder Osten), rückt der hintere zur Seite, sonst sähe man nur einen
            var hinten = dom && Math.Abs(vx) > 0.5 && vx * seite < 0;
            if (hinten) tx += Math.Sign(vx) * turm * 1.9;
            teile.Add((tz + (seite == 0 ? 0.5 : 0), () => Turm(tx, tz + turm * 0.6, dom ? turm : turm * 1.15, 0, (dom ? 22 : 17) * g, (dom ? 15 : 11) * g, Schiefer, true)));
        }
        foreach (var (_, malen) in teile.OrderBy(t => t.Z)) malen();
    }

    private void Kirchenfenster(double x, double z, double l, double b, double vx, double vz, double g)
    {
        // Nur an der Langseite, die nach Süden zeigt
        var (qx, qz) = (-vz, vx);
        if (Math.Abs(qz) < 0.3) return;
        var s = qz > 0 ? 1 : -1;
        for (var i = 0; i < 5; i++)
        {
            var t = l * (-0.6 + 0.26 * i);
            var (px, pz) = (x - vx * t + qx * b * s, z - vz * t + qz * b * s);
            _blatt.Strich(P(px, pz, 2.4 * g), P(px, pz, 6.6 * g), 3.4f, 0.9f, 2);
            var (sx, sz) = (px + vx * l * 0.13, pz + vz * l * 0.13);
            _blatt.Strich(P(sx, sz, 0), P(sx, sz, 8.4 * g), 1.3f, 0.75f, 2);
        }
    }

    private void Bude(double x, double z)
    {
        var g = _gross;
        var tuch = new[] { P(x - 1.7 * g, z, 2.1 * g), P(x + 1.7 * g, z, 2.1 * g), P(x + 1.2 * g, z, 3.7 * g), P(x - 1.2 * g, z, 3.7 * g) };
        var tisch = new[] { P(x - 1.5 * g, z), P(x + 1.5 * g, z), P(x + 1.5 * g, z, 2.1 * g), P(x - 1.5 * g, z, 2.1 * g) };
        _blatt.Frei(tisch);
        _blatt.Frei(tuch);
        _blatt.Flaeche(tuch, Ziegel, 0.8f);
        _blatt.Strich(tisch, 1.4f, 0.9f, true);
        _blatt.Strich(tuch, 1.7f, 1, true);
        for (var i = 1; i < 4; i++) _blatt.Strich(Vector2.Lerp(tuch[0], tuch[1], i / 4f), Vector2.Lerp(tuch[3], tuch[2], i / 4f), 1.1f, 0.7f, 2);
    }

    private void Marktkreuz(double x, double z)
    {
        var g = _gross;
        var stufe = new[] { P(x - 1.3 * g, z), P(x + 1.3 * g, z), P(x + 0.7 * g, z, 1.2 * g), P(x - 0.7 * g, z, 1.2 * g) };
        _blatt.Frei(stufe);
        _blatt.Strich(stufe, 1.6f, 1, true);
        _blatt.Strich(P(x, z, 1.2 * g), P(x, z, 6 * g), 2.2f, 1, 2);
        _blatt.Strich(P(x - 0.9 * g, z, 4.8 * g), P(x + 0.9 * g, z, 4.8 * g), 2f, 1, 2);
    }

    private void Kran(double x, double z)
    {
        var g = _gross;
        Rundturm(x, z, 2 * g, 5.5 * g, 4 * g, Ziegel);
        var (fuss, spitze) = (P(x, z, 7.5 * g), P(x + 6.5 * g, z, 12 * g));
        _blatt.Strich(fuss, spitze, 2.6f, 1, 3);
        _blatt.Strich(P(x - 2.4 * g, z, 6 * g), fuss, 2.2f, 1, 3);
        _blatt.Strich(spitze, spitze + new Vector2(0, (float)(5 * g) * _s * 0.85f), 1.2f, 0.9f, 2);
    }

    /// <summary>Wald als einzelne Bäume, wie auf den alten Karten; auf Wegen, Wasser und Häusern steht keiner.</summary>
    private void Baeume(Stadtkarte karte, List<List<Kartenort>> mauern, List<(double X, double Z)> haeuser)
    {
        var wasser = karte.Gelaendeform.Wasser;
        var raster = 50.0 / _s;
        var strassen = karte.Wege.Select(w => (Linie: Orte(w.Verlauf), Halb: w.BreiteWirksam / 2)).ToList();
        var gebaeude = karte.Gebaeude.Where(g => Ausschnitt.Enthaelt(g.Punkt[0], g.Punkt[1], 20)).Select(g => (X: g.Punkt[0], Z: g.Punkt[1], R: (g.Grundriss is { } f ? Math.Max(f.Breite, f.Tiefe) : 8) / 2 + 3)).ToList();
        foreach (var f in karte.Natur.Flaechen.Where(f => f.Art == "wald"))
        {
            var (saat, wald, luecken) = (f.Startwert, Orte(f.Flaeche), f.Aussparungen.Select(Orte).ToList());
            for (var x = Math.Floor(Math.Max(Ausschnitt.X0, wald.Min(p => p.X)) / raster) * raster; x < Math.Min(Ausschnitt.X0 + Ausschnitt.Breite, wald.Max(p => p.X)); x += raster)
                for (var z = Math.Floor(Math.Max(Ausschnitt.Z0, wald.Min(p => p.Z)) / raster) * raster; z < Math.Min(Ausschnitt.Z0 + Ausschnitt.Tiefe, wald.Max(p => p.Z)); z += raster * 0.8)
                {
                    var (i, j) = ((int)Math.Round(x / raster), (int)Math.Round(z / raster * 10));
                    if (Planblatt.Streu(i, j, saat + 1) < 0.2f) continue;
                    var ort = new Kartenort(x + raster * (Planblatt.Streu(i, j, saat + 2) - 0.5), z + raster * 0.8 * (Planblatt.Streu(i, j, saat + 3) - 0.5));
                    if (!Kartengeometrie.ImVieleck(ort, wald) || luecken.Any(a => Kartengeometrie.ImVieleck(ort, a)) || wasser.IstWasser(ort.X, ort.Z) || wasser.Uferabstand(ort.X, ort.Z, 6) < 4) continue;
                    if (gebaeude.Any(g => Math.Abs(g.X - ort.X) < g.R && Math.Abs(g.Z - ort.Z) < g.R) || haeuser.Any(h => Math.Abs(h.X - ort.X) < 7 && Math.Abs(h.Z - ort.Z) < 8)) continue;
                    if (mauern.Any(m => Nah(ort, m, 9) || Kartengeometrie.ImVieleck(ort, m)) || strassen.Any(w => Nah(ort, w.Linie, w.Halb + 2.5))) continue;
                    var (tanne, gross) = (Planblatt.Streu(i, j, saat + 4) < 0.3f, 0.85f + 0.35f * Planblatt.Streu(i, j, saat + 5));
                    _stehend.Add((ort.Z, () => Baum(P(ort.X, ort.Z), gross, tanne, i * 91 + j)));
                }
        }
        // Gärten in der Stadt (freie Stücke, die kein Bauland sind): kleine Obstbäume
        foreach (var r in karte.RestflaechenOderLeer().Where(r => r.Flaeche.Count > 2))
        {
            var garten = Orte(r.Flaeche);
            if (!mauern.Any(m => Kartengeometrie.ImVieleck(Kartengeometrie.Mitte(garten), m))) continue; // draußen ist freies Land
            for (var x = garten.Min(p => p.X) + 2; x < garten.Max(p => p.X); x += 5 * _gross)
                for (var z = garten.Min(p => p.Z) + 2; z < garten.Max(p => p.Z); z += 5 * _gross)
                {
                    var ort = new Kartenort(x + 2.5 * (Planblatt.Streu((int)x, (int)z, 111) - 0.5), z + 2.5 * (Planblatt.Streu((int)x, (int)z, 112) - 0.5));
                    if (Kartengeometrie.ImVieleck(ort, garten) && Ausschnitt.Enthaelt(ort.X, ort.Z) && !haeuser.Any(h => Math.Abs(h.X - ort.X) < 6 && Math.Abs(h.Z - ort.Z) < 7) && !strassen.Any(w => Nah(ort, w.Linie, w.Halb + 3)))
                        _stehend.Add((ort.Z, () => Baum(P(ort.X, ort.Z), 0.62f, false, (int)(ort.X * 3 + ort.Z))));
                }
        }
    }

    private static bool Nah(Kartenort ort, List<Kartenort> linie, double abstand)
    {
        for (var i = 1; i < linie.Count; i++)
        {
            var (a, b) = (linie[i - 1], linie[i]);
            if (Math.Min(a.X, b.X) - abstand > ort.X || Math.Max(a.X, b.X) + abstand < ort.X || Math.Min(a.Z, b.Z) - abstand > ort.Z || Math.Max(a.Z, b.Z) + abstand < ort.Z) continue;
            if (Kartengeometrie.AbstandStrecke(ort, a, b) < abstand) return true;
        }
        return false;
    }

    private void Baum(Vector2 fuss, float gross, bool tanne, int saat)
    {
        var r = 14.5f * gross;
        _blatt.Strich(fuss, fuss - new Vector2(0, r * 0.7f), 2.4f, 0.95f, 2);
        var krone = new List<Vector2>();
        if (tanne)
        {
            foreach (var (u, v) in new[] { (0f, -3.1f), (0.35f, -2.2f), (0.18f, -2.2f), (0.62f, -1.35f), (0.34f, -1.35f), (0.85f, -0.45f), (-0.85f, -0.45f), (-0.34f, -1.35f), (-0.62f, -1.35f), (-0.18f, -2.2f), (-0.35f, -2.2f) }) krone.Add(fuss + new Vector2(u, v) * r);
        }
        else
        {
            var mitte = fuss - new Vector2(0, r * 1.45f);
            const int teile = 40;
            for (var k = 0; k < teile; k++)
            {
                var a = MathF.Tau * k / teile;
                var beule = 1 + 0.11f * MathF.Abs(MathF.Sin(a * 3.5f + saat % 7)) + 0.05f * MathF.Sin(a * 2 + saat % 5);
                krone.Add(mitte + new Vector2(MathF.Cos(a) * r * 0.98f, MathF.Sin(a) * r * 0.86f) * beule);
            }
        }
        _blatt.Frei(krone);
        _blatt.Flaeche(krone, Laub, 0.95f);
        _blatt.Strich(krone, 1.8f, 0.95f, true);
        for (var i = 0; i < 3; i++) // Schatten rechts unten
        {
            var p = tanne ? fuss + new Vector2(0.1f + 0.16f * i, -0.6f - 0.5f * i) * r : fuss - new Vector2(0, r * 1.45f) + new Vector2(0.2f + 0.2f * i, 0.5f - 0.18f * i) * r;
            _blatt.Strich(p, p + new Vector2(0.24f, -0.42f) * r, 1.2f, 0.75f, 4);
        }
    }

    // ── Schriftrolle, Rahmen ─────────────────────────────────────────────────

    /// <summary>
    /// Das Band mit dem Namen der Stadt: am linken Rand der unteren Hälfte, denn dort schaut das Blatt unter dem Brett hervor, und zwar da, wo am wenigsten gezeichnet ist. Steht
    /// überall etwas im Weg, in einer anderen Ecke.
    /// </summary>
    private void Schriftrolle(IReadOnlyList<IReadOnlyList<Vector2>> name)
    {
        // Ein langer Name wird kleiner geschrieben, damit das Band neben dem Brett Platz hat
        const float mehr = 2 * (44 + 34) + 44 * 1.24f; // was zum Text dazukommt: Luft und die beiden Enden
        var (lang, hoehe) = (name.Max(u => u.Max(p => p.X)) - name.Min(u => u.Min(p => p.X)), name.Max(u => u.Max(p => p.Y)) - name.Min(u => u.Min(p => p.Y)));
        var mal = Math.Clamp((_blatt.Breite * 0.155f - mehr) / (lang + hoehe * 1.3f), 0.3f, 1);
        name = name.Select(u => (IReadOnlyList<Vector2>)u.Select(p => p * mal).ToList()).ToList();
        var (x0, x1) = (name.Min(u => u.Min(p => p.X)), name.Max(u => u.Max(p => p.X)));
        var (y0, y1) = (name.Min(u => u.Min(p => p.Y)), name.Max(u => u.Max(p => p.Y)));
        var hoch = (y1 - y0) * 1.05f + 44;
        var (halbB, halbH) = ((x1 - x0) / 2 + 44, hoch / 2);
        var ende = hoch * 0.62f;
        var (weit, tief) = (halbB + ende + 34, halbH + hoch * 0.42f + 26);
        var (b, h) = ((float)_blatt.Breite, (float)_blatt.Hoehe);
        var stellen = Enumerable.Range(0, 12).Select(i => (Ort: new Vector2(_rand + weit, h - _rand - tief - (h * 0.42f - tief) * i / 11), Preis: 0f)).ToList();
        foreach (var (x, y) in new[] { (_rand + weit, _rand + tief), (b - _rand - weit, _rand + tief), (b - _rand - weit, h - _rand - tief) }) stellen.Add((new Vector2(x, y), 0.03f));
        var m = stellen.MinBy(e => _blatt.TinteIn(e.Ort - new Vector2(weit, tief), e.Ort + new Vector2(weit, tief)) + e.Preis).Ort;

        float Schwung(float x) => -9 * MathF.Cos(x / halbB * 1.35f); // leicht gewölbt
        Vector2 S(float x, float y) => m + new Vector2(x, y + Schwung(x));
        // Die Enden, hinter dem Band nach außen geschlagen
        foreach (var s in new[] { -1, 1 })
        {
            var (innen, aussen) = (halbB - ende * 0.45f, halbB + ende);
            var zipfel = new[] { S(s * innen, -halbH + hoch * 0.24f), S(s * aussen, -halbH + hoch * 0.36f), S(s * (aussen - ende * 0.38f), hoch * 0.36f), S(s * aussen, halbH + hoch * 0.36f), S(s * innen, halbH + hoch * 0.24f) };
            _blatt.Frei(zipfel);
            _blatt.Flaeche(zipfel, Ocker, 0.95f);
            _blatt.Schraffur(new[] { zipfel[0], S(s * (halbB + ende * 0.2f), -halbH + hoch * 0.29f), S(s * (halbB + ende * 0.2f), halbH + hoch * 0.29f), zipfel[4] }, new Vector2(0.25f, -1), 6, 1.2f, 0.7f);
            _blatt.Strich(zipfel, Feder + 0.3f, 1, true);
        }
        var oben = Enumerable.Range(0, 25).Select(i => S(-halbB + 2 * halbB * i / 24, -halbH)).ToList();
        var unten = Enumerable.Range(0, 25).Select(i => S(-halbB + 2 * halbB * i / 24, halbH)).ToList();
        var band = oben.Concat(Enumerable.Reverse(unten)).ToList();
        _blatt.Frei(band);
        _blatt.Flaeche(band, Ocker, 0.42f);
        foreach (var s in new[] { -1, 1 }) // die Kehle, in der das Band umschlägt
        {
            var kehle = new[] { S(s * halbB, halbH), S(s * (halbB - ende * 0.45f), halbH), S(s * (halbB - ende * 0.45f), halbH + hoch * 0.24f) };
            _blatt.Schwarz(new[] { kehle }, 0.88f);
        }
        _blatt.Strich(band, Feder + 0.8f, 1, true);
        _blatt.Strich(oben.Select(p => p + new Vector2(0, 8)).ToList(), 1.2f, 0.6f);
        _blatt.Strich(unten.Select(p => p - new Vector2(0, 8)).ToList(), 1.2f, 0.6f);
        var mitteText = new Vector2((x0 + x1) / 2, (y0 + y1) / 2);
        _blatt.Schwarz(name.Select(u => (IReadOnlyList<Vector2>)u.Select(p => { var q = p - mitteText; return S(q.X, q.Y); }).ToList()).ToList(), 1, false);
    }

    /// <summary>Was über den Rahmen hinausragt, kommt weg; dann zwei Linien ringsum.</summary>
    private void Rahmen()
    {
        var (b, h, r) = ((float)_blatt.Breite, (float)_blatt.Hoehe, _rand);
        foreach (var (x0, y0, x1, y1) in new[] { (-20f, -20f, b + 20, r), (-20f, h - r, b + 20, h + 20), (-20f, -20f, r, h + 20), (b - r, -20f, b + 20, h + 20) })
            _blatt.Frei(new Vector2[] { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) });
        foreach (var (ab, breite) in new[] { (0f, Feder + 0.5f), (-11f, 1.5f) })
            _blatt.Strich(new Vector2[] { new(r + ab, r + ab), new(b - r - ab, r + ab), new(b - r - ab, h - r - ab), new(r + ab, h - r - ab) }, breite, 0.95f, true);
    }
}
