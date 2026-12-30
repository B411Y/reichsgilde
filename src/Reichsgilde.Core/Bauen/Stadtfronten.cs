namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Straßenfronten und Parzellen auf den Bauzonen (Häuserzeilen, Nutzer 21.11.2026)
//
//  Die Karte nennt keine Häuserzeilen. Sie entstehen aus den Bauzonen und Wegen: An jeder Straßenseite läuft eine Vorderlinie parallel zur
//  Wegachse (halbe Breite + Abstand); wo der Streifen dahinter (Haustiefe 8 m) in einer Bauzone liegt, stehen Parzellen von 4, 6 oder 8 m
//  Breite, Giebel zur Straße. Innerhalb einer Stadtmauer stehen sie Fassade an Fassade (Zeile), an einer rechtwinkligen Blockecke ein
//  Eckhaus (8 × 8 m); außerhalb der Mauern einzeln mit Abstand. In der Belegung der Karte sind etwa 70 % der Frontbreite bebaut (Kulissen- und
//  Einwohnerhäuser), 30 % bleiben frei – in Lücken von mindestens 8 m, nie am Eckhaus (in der Partie neu gelost).
//
//  Alles fest aus der Karte: Wege in der Reihenfolge der Datei, je Weg erst die linke, dann die rechte Seite; die Breiten und die Lücken
//  wählt ein Streuwert aus Wegname und Lage (FNV), kein Zufall. Gerechnet wird nur mit + − × ÷ und Math.Sqrt, die Drehung mit DetMathe.Atan2:
//  auf jedem Rechner bitgleich. Was Spieler und KI später bauen, steht nicht hier (Bauwesen); dies ist nur der Stand der Karte.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Wie eine Parzelle steht: in einer Zeile, als Eckhaus einer Zeile oder als Einzelhaus (außerhalb der Mauern).</summary>
public enum Parzellenart
{
    Zeilenhaus,
    Eckhaus,
    Einzelhaus,
}

/// <summary>
/// Eine Parzelle an einer Straßenfront. <see cref="Ax"/>/<see cref="Az"/>: die linke vordere Ecke (von der Straße aus gesehen bei Häusern links
/// der Laufrichtung die erste), <see cref="Rx"/>/<see cref="Rz"/>: Einheitsvektor entlang der Front, <see cref="Tx"/>/<see cref="Tz"/>: Einheitsvektor
/// von der Straße weg in die Tiefe. <see cref="DrehungGrad"/> wie Godot <c>Rotation.Y</c> (Vorderseite zur Straße, wie <see cref="Hausflaeche"/>).
/// <see cref="StartFrei"/>: am Partiebeginn unbebaut (Bauland). <see cref="Stufe"/>: Stufe des Kulissenhauses nach der Lage (1 bis 3).
/// </summary>
public sealed record Parzelle(
    string Kennung, string Front, int Index, Parzellenart Art,
    double Ax, double Az, double Rx, double Rz, double Tx, double Tz,
    double Breite, double Tiefe, Lage Lage, bool Karrenstrasse, int Stufe, bool StartFrei)
{
    /// <summary>Mitte der Grundfläche.</summary>
    public double X => Ax + Rx * Breite / 2 + Tx * Tiefe / 2;

    /// <summary>Mitte der Grundfläche.</summary>
    public double Z => Az + Rz * Breite / 2 + Tz * Tiefe / 2;

    /// <summary>Drehung in Grad (0 bis unter 360) wie Godot <c>Rotation.Y</c>: die Vorderseite zeigt zur Straße (−T).</summary>
    public double DrehungGrad
    {
        get
        {
            var g = DetMathe.Atan2(-Tx, -Tz) * 180 / Math.PI;
            return g < 0 ? g + 360 : g;
        }
    }

    /// <summary>Die Fläche, wie das Bauwesen sie kennt (Mitte, Breite an der Straße, Tiefe, Drehung).</summary>
    public Hausflaeche Flaeche => new(X, Z, Breite, Tiefe, DrehungGrad);

    /// <summary>Die vier Ecken (vorn links, vorn rechts, hinten rechts, hinten links).</summary>
    public IReadOnlyList<(double X, double Z)> Ecken() => new[]
    {
        (Ax, Az), (Ax + Rx * Breite, Az + Rz * Breite),
        (Ax + Rx * Breite + Tx * Tiefe, Az + Rz * Breite + Tz * Tiefe), (Ax + Tx * Tiefe, Az + Tz * Tiefe),
    };
}

/// <summary>
/// Ein Abschnitt einer Straßenfront: zusammenhängende Parzellen an einer Seite eines Weges (in einer Zeile ohne Lücke). <see cref="Parzellen"/>
/// in der Reihenfolge entlang des Weges.
/// </summary>
public sealed record Frontabschnitt(string Kennung, string Weg, bool Links, bool Zeile, IReadOnlyList<Parzelle> Parzellen)
{
    /// <summary>Summe der Breiten (m).</summary>
    public double Breite => Parzellen.Sum(p => p.Breite);
}

/// <summary>Die Stellschrauben der Rechnung (Vorgaben nach Plan 3 vom 21.11.2026; die Werte kommen mit PR 2 in die Daten).</summary>
public sealed record Frontvorgaben
{
    /// <summary>Abstand der Vorderlinie vom Wegrand (m) – wie der Wegrand der Bauzonen (<see cref="Kartenwerkstatt.Rasterbauzonen.Wegrand"/>).</summary>
    public double Abstand { get; init; } = 0.5;

    /// <summary>
    /// Ab so viel Metern hinter der Vorderlinie muss die Parzelle in einer Bauzone liegen; davor liegt der Rand, den die Zone vom Weg hält
    /// (das Raster rundet ihn um bis zu 2 m, an schrägen Wegen als Treppe). Dieser Streifen darf keinen anderen Weg berühren.
    /// </summary>
    public double ZonenVorlauf { get; init; } = 3.5;

    /// <summary>Haustiefe (m), auch Größe des Eckhauses.</summary>
    public double Tiefe { get; init; } = 8;

    /// <summary>Schritt entlang der Front (m), wenn an einer Stelle nichts passt.</summary>
    public double Schritt { get; init; } = 2;

    /// <summary>Breiten der Parzellen mit Gewicht (Schmalhaus mindestens 4 m).</summary>
    public IReadOnlyList<(double Breite, int Gewicht)> Breiten { get; init; } = new[] { (4.0, 1), (6.0, 2), (8.0, 2) };

    /// <summary>Anteil der Frontbreite, der in der Belegung der Karte frei bleibt (30 %). Die leeren Plätze einer Partie werden neu gelost (<see cref="Zeilenlos"/>).</summary>
    public double AnteilFrei { get; init; } = 0.3;

    /// <summary>Eine Lücke ist mindestens so breit (m) – sonst ist sie kein Bauland (ein Wohnhaus braucht 8 m).</summary>
    public double MindestLuecke { get; init; } = 8;

    /// <summary>Abstand (m) zwischen zwei Einzelhäusern außerhalb der Mauern.</summary>
    public double EinzelAbstand { get; init; } = 4;

    /// <summary>Knickt die Front zwischen zwei Parzellen stärker als so (Kosinus des Winkels), endet die Zeile dort (30°).</summary>
    public double KnickKosinus { get; init; } = 0.866;

    /// <summary>
    /// Ein Eckhaus braucht einen Weg quer zur Front: der Kosinus zwischen Front und Querweg höchstens so groß (25° Abweichung vom rechten Winkel).
    /// </summary>
    public double EckeKosinus { get; init; } = 0.423;

    /// <summary>Diese Wege bekommen keine Front (Leinpfad, Feldweg, Fußweg).</summary>
    public static bool HatFront(Wegklasse k) => k is not (Wegklasse.Leinpfad or Wegklasse.Feldweg or Wegklasse.Fussweg);

    public static Frontvorgaben Standard { get; } = new();
}

/// <summary>Die Straßenfronten einer Karte mit ihren Parzellen (<see cref="Stadtkarte.Fronten"/>).</summary>
public sealed class Stadtfronten
{
    public IReadOnlyList<Frontabschnitt> Abschnitte { get; }

    /// <summary>Alle Parzellen in fester Reihenfolge (Abschnitt für Abschnitt).</summary>
    public IReadOnlyList<Parzelle> Parzellen { get; }

    private Stadtfronten(IReadOnlyList<Frontabschnitt> abschnitte)
    {
        Abschnitte = abschnitte;
        Parzellen = abschnitte.SelectMany(a => a.Parzellen).ToList();
    }

    /// <summary>Am Partiebeginn bebaute Parzellen (Kulissen- und Einwohnerhäuser).</summary>
    public int Bebaut => Parzellen.Count(p => !p.StartFrei);

    /// <summary>Anteil der freien Breite an der ganzen Frontbreite (0 ohne Parzellen).</summary>
    public double AnteilFrei
    {
        get
        {
            var alle = Parzellen.Sum(p => p.Breite);
            return alle <= 0 ? 0 : Parzellen.Where(p => p.StartFrei).Sum(p => p.Breite) / alle;
        }
    }

    /// <summary>Die Parzelle mit dieser Kennung oder null.</summary>
    public Parzelle? Finde(string kennung) => Parzellen.FirstOrDefault(p => p.Kennung == kennung);

    public static Stadtfronten Rechnen(Stadtkarte karte) => Rechnen(karte, Frontvorgaben.Standard);

    public static Stadtfronten Rechnen(Stadtkarte karte, Frontvorgaben v)
    {
        var r = new Rechnung(karte, v);
        var abschnitte = new List<Frontabschnitt>();
        foreach (var weg in karte.Wege)
        {
            if (!Frontvorgaben.HatFront(weg.Klasse) || weg.Verlauf.Count < 2) continue;
            abschnitte.AddRange(r.Seite(weg, links: true));
            abschnitte.AddRange(r.Seite(weg, links: false));
        }
        return new Stadtfronten(Belegen(abschnitte, v));
    }

    /// <summary>Streuwert (FNV-1a) über einen Text und ganze Zahlen – fest auf jedem Rechner.</summary>
    internal static uint Streuwert(string text, params int[] zahlen)
    {
        var h = 2166136261u;
        foreach (var c in text) h = (h ^ c) * 16777619u;
        foreach (var z in zahlen)
            for (var i = 0; i < 4; i++) h = (h ^ (uint)((z >> (8 * i)) & 0xFF)) * 16777619u;
        return h;
    }

    // ── Belegung der Karte: 70 % bebaut, 30 % frei in Lücken ab 8 m ──────────────────────────────────────────

    private static IReadOnlyList<Frontabschnitt> Belegen(List<Frontabschnitt> abschnitte, Frontvorgaben v) =>
        MitFreien(abschnitte, FreieWaehlen(abschnitte, v, p => Streuwert(p.Kennung), p => p.Breite, v.AnteilFrei * abschnitte.SelectMany(a => a.Parzellen).Sum(p => p.Breite)));

    /// <summary>
    /// Dieselben Fronten mit einer für diese Partie gelosten Belegung (Bausystem „nur Bauplätze“, Nutzer 29.12.2026): rund <paramref name="freie"/>
    /// Parzellen sind leer, in Lücken ab der Mindestbreite wie in der Belegung der Karte (eine Lücke wird nicht zerteilt, also höchstens eine mehr).
    /// </summary>
    internal Stadtfronten Ausgelost(Frontvorgaben v, Zeilenlos los, int freie) =>
        new(MitFreien(Abschnitte, FreieWaehlen(Abschnitte, v, p => los.Frei(p.Kennung), _ => 1, freie)));

    /// <summary>Dieselben Fronten, leer sind genau die Parzellen mit diesen Kennungen (aus dem Spielstand).</summary>
    internal Stadtfronten MitFreien(IReadOnlySet<string> frei) => new(MitFreien(Abschnitte, frei));

    private static IReadOnlyList<Frontabschnitt> MitFreien(IReadOnlyList<Frontabschnitt> abschnitte, IReadOnlySet<string> frei) =>
        abschnitte.Select(a => a with { Parzellen = a.Parzellen.Select(p => p.StartFrei == frei.Contains(p.Kennung) ? p : p with { StartFrei = !p.StartFrei }).ToList() }).ToList();

    /// <summary>Welche Parzellen am Partiebeginn leer sind: nach <paramref name="rang"/> werden Lücken angefangen, bis ihre Summe von <paramref name="mass"/> das <paramref name="ziel"/> erreicht.</summary>
    private static HashSet<string> FreieWaehlen(IReadOnlyList<Frontabschnitt> abschnitte, Frontvorgaben v, Func<Parzelle, long> rang, Func<Parzelle, double> mass, double ziel)
    {
        var frei = new HashSet<string>(StringComparer.Ordinal);
        var summe = 0.0;
        // Je Parzelle ein Rang (Streuwert oder Los); in dieser Reihenfolge werden Lücken angefangen. Eckhäuser und ihre Nachbarn bleiben bebaut.
        var nachbarEck = new HashSet<string>(StringComparer.Ordinal);
        foreach (var a in abschnitte)
            for (var i = 0; i < a.Parzellen.Count; i++)
                if (a.Parzellen[i].Art == Parzellenart.Eckhaus)
                {
                    nachbarEck.Add(a.Parzellen[i].Kennung);
                    if (i > 0) nachbarEck.Add(a.Parzellen[i - 1].Kennung);
                    if (i + 1 < a.Parzellen.Count) nachbarEck.Add(a.Parzellen[i + 1].Kennung);
                }
        var reihe = abschnitte.SelectMany(a => a.Parzellen.Select((p, i) => (A: a, I: i, P: p)))
            .OrderBy(x => rang(x.P)).ThenBy(x => x.P.Kennung, StringComparer.Ordinal).ToList();
        foreach (var (a, i, p) in reihe)
        {
            if (summe >= ziel) break;
            if (frei.Contains(p.Kennung) || nachbarEck.Contains(p.Kennung)) continue;
            // Lücke ab dieser Parzelle nach rechts (dann nach links) erweitern, bis sie mindestens MindestLuecke breit ist
            var luecke = new List<Parzelle> { p };
            var breite = p.Breite;
            for (var j = i + 1; breite < v.MindestLuecke - 1e-9 && j < a.Parzellen.Count && Frei(a.Parzellen[j]); j++) { luecke.Add(a.Parzellen[j]); breite += a.Parzellen[j].Breite; }
            for (var j = i - 1; breite < v.MindestLuecke - 1e-9 && j >= 0 && Frei(a.Parzellen[j]); j--) { luecke.Add(a.Parzellen[j]); breite += a.Parzellen[j].Breite; }
            // Einzelhäuser stehen ohnehin mit Abstand: eines allein ist schon eine Lücke
            if (breite < v.MindestLuecke - 1e-9 && p.Art != Parzellenart.Einzelhaus) continue;
            foreach (var q in luecke) frei.Add(q.Kennung);
            summe += luecke.Sum(mass);
        }
        return frei;

        bool Frei(Parzelle q) => !frei.Contains(q.Kennung) && !nachbarEck.Contains(q.Kennung);
    }

    // ── Die Rechnung je Wegseite ─────────────────────────────────────────────────────────────────────────────────

    private sealed class Rechnung
    {
        private readonly Frontvorgaben _v;
        private readonly List<(Bauzone Zone, double X0, double Z0, double X1, double Z1)> _zonen;
        private readonly List<IReadOnlyList<double[]>> _mauern;
        private readonly List<(Kartenweg Weg, double Halb)> _wege;
        private readonly List<(Kartenweg Weg, double Halb, double X0, double Z0, double X1, double Z1)> _wegRahmen;
        private readonly List<Kartenweg> _frontwege;
        private readonly int _gewichtSumme;

        public Rechnung(Stadtkarte karte, Frontvorgaben v)
        {
            _v = v;
            _zonen = karte.Bauzonen.Where(z => z.Art != Lage.Umland && z.Flaeche.Count >= 3)
                .Select(z => (z, z.Flaeche.Min(p => p[0]), z.Flaeche.Min(p => p[1]), z.Flaeche.Max(p => p[0]), z.Flaeche.Max(p => p[1]))).ToList();
            // Eine Stadtmauer umschließt mit der gedachten Linie von ihrem Ende zum Anfang die Stadt (Köln: offen zum Rhein)
            _mauern = karte.Mauern.Where(m => m.Linie.Count >= 3).Select(m => (IReadOnlyList<double[]>)m.Linie).ToList();
            _wege = karte.Wege.Where(w => w.Verlauf.Count >= 2).Select(w => (w, w.BreiteWirksam / 2)).ToList();
            _frontwege = karte.Wege.Where(w => Frontvorgaben.HatFront(w.Klasse) && w.Verlauf.Count >= 2).ToList(); // wie in Rechnen
            _wegRahmen =_wege.Select(x => (x.Weg, x.Halb, x.Weg.Verlauf.Min(p => p[0]) - x.Halb - 1, x.Weg.Verlauf.Min(p => p[1]) - x.Halb - 1,
                x.Weg.Verlauf.Max(p => p[0]) + x.Halb + 1, x.Weg.Verlauf.Max(p => p[1]) + x.Halb + 1)).ToList();
            _gewichtSumme = v.Breiten.Sum(b => b.Gewicht);
        }

        /// <summary>Die Abschnitte einer Wegseite.</summary>
        public List<Frontabschnitt> Seite(Kartenweg weg, bool links)
        {
            var aus = new List<Frontabschnitt>();
            var linie = Vorderlinie(weg, links);
            var laenge = linie.Laenge;
            var laufend = new List<Parzelle>();
            bool? zeile = null;
            var nummer = 0;
            var s = 0.0;
            while (s + 4 <= laenge + 1e-9)
            {
                var (p, zeileHier, breite) = Setzen(weg, links, linie, s, laufend.Count > 0 ? laufend[^1] : null);
                if (p is null || (zeile is { } z && z != zeileHier))
                {
                    Abschliessen();
                    if (p is null) { s += _v.Schritt; continue; }
                }
                zeile ??= zeileHier;
                var front = AbschnittKennung(weg, links, nummer);
                var kennung = front + "/" + Zahlenformat.Ganz(laufend.Count);
                p = p with { Kennung = kennung, Front = front, Index = laufend.Count, Stufe = Stufe(p.Lage, kennung, zeileHier) };
                laufend.Add(p);
                Merken(p);
                s += breite + (zeileHier ? 0 : _v.EinzelAbstand);
            }
            Abschliessen();
            return aus;

            void Abschliessen()
            {
                if (laufend.Count == 0) return;
                aus.Add(new Frontabschnitt(AbschnittKennung(weg, links, nummer), weg.Name, links, zeile == true, laufend.ToList()));
                nummer++;
                laufend.Clear();
                zeile = null;
            }
        }

        /// <summary>
        /// Wegname, Seite, Nummer. Tragen mehrere Wege denselben Namen, bekommen alle bis auf den letzten eine Nummer dazu („Krumme Gasse#1“): Eine
        /// Kennung gehört zu genau einer Parzelle. Der letzte behält den Namen allein, denn auf ihn zeigte die Kennung bisher (Spielstände).
        /// </summary>
        private string AbschnittKennung(Kartenweg weg, bool links, int nummer)
        {
            var gleiche = _frontwege.Where(w => w.Name == weg.Name).ToList();
            var i = gleiche.FindIndex(w => ReferenceEquals(w, weg));
            return weg.Name + (i == gleiche.Count - 1 ? "" : "#" + Zahlenformat.Ganz(i + 1)) +(links ? "|L|" : "|R|") + Zahlenformat.Ganz(nummer);
        }

        // Gesetzte Parzellen in Kacheln zu 16 m (nur zum Nachschlagen, nie durchlaufen)
        private const double Kachel = 16;
        private readonly Dictionary<(int, int), List<Parzelle>> _kacheln = new();

        private void Merken(Parzelle p)
        {
            var (i, j) = ((int)Math.Floor(p.X / Kachel), (int)Math.Floor(p.Z / Kachel));
            if (!_kacheln.TryGetValue((i, j), out var liste)) _kacheln[(i, j)] = liste = new List<Parzelle>();
            liste.Add(p);
        }

        private bool UeberdecktGesetzte(Parzelle p)
        {
            var (i, j) = ((int)Math.Floor(p.X / Kachel), (int)Math.Floor(p.Z / Kachel));
            for (var di = -1; di <= 1; di++)
                for (var dj = -1; dj <= 1; dj++)
                    if (_kacheln.TryGetValue((i + di, j + dj), out var liste))
                        foreach (var q in liste)
                            if (Ueberlappen(p, q)) return true;
            return false;
        }

        /// <summary>
        /// Die Parzelle, die an der Stelle <paramref name="s"/> (Meter entlang der Vorderlinie) beginnt: erst ein Eckhaus, wenn die Front dort an
        /// einem Querweg endet oder beginnt, sonst die Breite aus dem Streuwert, passt sie nicht, die nächst kleinere. Null: hier passt nichts.
        /// Kennung, Abschnitt, Nummer und Stufe setzt <see cref="Seite"/>.
        /// </summary>
        private (Parzelle? P, bool Zeile, double Breite) Setzen(Kartenweg weg, bool links, Vorderlinie linie, double s, Parzelle? vorige)
        {
            var wahl = Streuwert(weg.Name, links ? 1 : 2, (int)Math.Round(s / _v.Schritt));
            var ziel = (int)(wahl % (uint)_gewichtSumme);
            var erste = 0;
            for (var acc = 0; erste < _v.Breiten.Count; erste++)
            {
                acc += _v.Breiten[erste].Gewicht;
                if (ziel < acc) break;
            }
            var reihe = new List<double>();
            for (var i = erste; i >= 0; i--) reihe.Add(_v.Breiten[i].Breite);

            // Eckhaus: 8 m, die Front endet an einem Querweg (am Ende dieser Parzelle oder vor ihrem Anfang)
            var eck = _v.Tiefe;
            if (Kandidat(linie, s, eck, weg, links, Parzellenart.Eckhaus, vorige) is { } e && e.Zeile
                && (Querweg(e.P, weg, amEnde: true) || vorige is null && Querweg(e.P, weg, amEnde: false)))
                return (e.P, true, eck);
            foreach (var b in reihe)
                if (Kandidat(linie, s, b, weg, links, Parzellenart.Zeilenhaus, vorige) is { } k)
                    return (k.Zeile ? k.P : k.P with { Art = Parzellenart.Einzelhaus }, k.Zeile, b);
            return (null, false, 0);
        }

        /// <summary>Eine Parzelle der Breite <paramref name="b"/> ab <paramref name="s"/>, wenn sie ganz in Bauzonen liegt, nichts Gesetztes überdeckt und
        /// nicht stärker als erlaubt gegen die vorige knickt.</summary>
        private (Parzelle P, bool Zeile)? Kandidat(Vorderlinie linie, double s, double b, Kartenweg weg, bool links, Parzellenart art, Parzelle? vorige)
        {
            if (s + b > linie.Laenge + 1e-9) return null;
            var (ax, az) = linie.Punkt(s);
            var (ex, ez) = linie.Punkt(s + b);
            var (dx, dz) = (ex - ax, ez - az);
            var l = Math.Sqrt(dx * dx + dz * dz);
            if (l < 1e-6) return null;
            var (rx, rz) = (dx / l, dz / l);
            if (vorige is not null && rx * vorige.Rx + rz * vorige.Rz < _v.KnickKosinus) return null;
            // In die Tiefe: links der Laufrichtung (rz, −rx), rechts (−rz, rx) – wie Zeilenplan in der Darstellung
            var (tx, tz) = links ? (rz, -rx) : (-rz, rx);
            var t = _v.Tiefe;
            // Liegt die Fläche in Bauzonen? Geprüft ab ZonenVorlauf hinter der Vorderlinie (die Zonen beginnen erst auf dem nächsten ganzen
            // Rasterfeld, an schrägen Wegen in Treppen)
            var v = _v.ZonenVorlauf;
            Lage? lage = null;
            foreach (var (u, w) in new[] { (0.5, v), (b / 2, v), (b - 0.5, v), (0.5, t - 0.5), (b / 2, t - 0.5), (b - 0.5, t - 0.5), (b / 2, t / 2) })
            {
                var z = ZoneBei(ax + rx * u + tx * w, az + rz * u + tz * w);
                if (z is null) return null;
                if (u == b / 2 && w == t / 2) lage = z.Art;
            }
            // Der Streifen vor der Zone (bis ZonenVorlauf hinter der Vorderlinie) darf keinen anderen Weg berühren (Brücke, einmündende Gasse)
            foreach (var u in new[] { 0.25, b / 2, b - 0.25 })
                foreach (var w in new[] { 0.25, v / 2, v - 0.25 })
                    if (AufWeg(ax + rx * u + tx * w, az + rz * u + tz * w, weg)) return null;
            var p = new Parzelle("", "", 0, art, ax, az, rx, rz, tx, tz, b, t, lage!.Value, weg.IstKarrenstrasse, 1, false);
            if (UeberdecktGesetzte(p)) return null;
            return (p, InDerMauer(p.X, p.Z));
        }

        /// <summary>Stufe des Kulissenhauses nach der Lage: Kern 3 oder 2, Mauerring 2 oder 1, sonst 1 (fest aus der Kennung).</summary>
        private static int Stufe(Lage lage, string kennung, bool zeile)
        {
            var halb = Streuwert(kennung, 7) % 2 == 0;
            if (!zeile) return 1;
            return lage switch { Lage.Kern => halb ? 3 : 2, Lage.Mauerring => halb ? 2 : 1, _ => 1 };
        }

        /// <summary>
        /// Endet (bzw. beginnt) die Front der Parzelle an einem Querweg? 2 m hinter dem Ende (vor dem Anfang), in halber Tiefe, liegt das Band eines
        /// anderen Weges (Achse höchstens halbe Breite + Abstand + 2 m entfernt), der ungefähr quer zur Front läuft.
        /// </summary>
        private bool Querweg(Parzelle p, Kartenweg eigener, bool amEnde)
        {
            var u = amEnde ? p.Breite + 2 : -2;
            var (x, z) = (p.Ax + p.Rx * u + p.Tx * p.Tiefe / 2, p.Az + p.Rz * u + p.Tz * p.Tiefe / 2);
            foreach (var (w, halb) in _wege)
            {
                if (ReferenceEquals(w, eigener) || !Frontvorgaben.HatFront(w.Klasse)) continue;
                var verlauf = w.Verlauf;
                for (var i = 0; i + 1 < verlauf.Count; i++)
                {
                    var (a, c) = (verlauf[i], verlauf[i + 1]);
                    if (Geometrie.AbstandZurStrecke(x, z, a[0], a[1], c[0], c[1]) > halb + _v.Abstand + 2) continue;
                    var (dx, dz) = (c[0] - a[0], c[1] - a[1]);
                    var l = Math.Sqrt(dx * dx + dz * dz);
                    if (l < 1e-6) continue;
                    if (Math.Abs((dx * p.Rx + dz * p.Rz) / l) <= _v.EckeKosinus) return true;
                }
            }
            return false;
        }

        /// <summary>Liegt der Punkt auf einem anderen Weg als <paramref name="eigener"/> (Abstand zur Achse unter der halben Breite + 0,25 m)?</summary>
        private bool AufWeg(double x, double z, Kartenweg eigener)
        {
            foreach (var (w, halb, x0, z0, x1, z1) in _wegRahmen)
            {
                if (ReferenceEquals(w, eigener) || x < x0 || x > x1 || z < z0 || z > z1) continue;
                var verlauf = w.Verlauf;
                for (var i = 0; i + 1 < verlauf.Count; i++)
                    if (Geometrie.AbstandZurStrecke(x, z, verlauf[i][0], verlauf[i][1], verlauf[i + 1][0], verlauf[i + 1][1]) < halb + 0.25) return true;
            }
            return false;
        }

        private Bauzone? ZoneBei(double x, double z)
        {
            foreach (var (zone, x0, z0, x1, z1) in _zonen)
                if (x >= x0 && x <= x1 && z >= z0 && z <= z1 && zone.Enthaelt(x, z)) return zone;
            return null;
        }

        private bool InDerMauer(double x, double z)
        {
            foreach (var m in _mauern)
                if (Geometrie.ImVieleck(x, z, m)) return true;
            return false;
        }

        private Vorderlinie Vorderlinie(Kartenweg weg, bool links) => new(weg.Verlauf, weg.BreiteWirksam / 2 + _v.Abstand, links);
    }

    /// <summary>Überdecken sich zwei Parzellen (Trennachsen der beiden Rechtecke; Berühren zählt nicht)?</summary>
    internal static bool Ueberlappen(Parzelle a, Parzelle b)
    {
        var ea = a.Ecken();
        var eb = b.Ecken();
        foreach (var (nx, nz) in new[] { (a.Rx, a.Rz), (a.Tx, a.Tz), (b.Rx, b.Rz), (b.Tx, b.Tz) })
        {
            var (amin, amax) = Spanne(ea, nx, nz);
            var (bmin, bmax) = Spanne(eb, nx, nz);
            if (amax <= bmin + 1e-6 || bmax <= amin + 1e-6) return false;
        }
        return true;

        static (double, double) Spanne(IReadOnlyList<(double X, double Z)> e, double nx, double nz)
        {
            var min = double.MaxValue;
            var max = double.MinValue;
            foreach (var (x, z) in e)
            {
                var d = x * nx + z * nz;
                min = Math.Min(min, d);
                max = Math.Max(max, d);
            }
            return (min, max);
        }
    }
}

/// <summary>
/// Die Vorderlinie einer Wegseite: jeder Punkt des Verlaufs um <c>abstand</c> zur Seite versetzt (senkrecht zum Mittel der beiden anliegenden
/// Strecken), dazu die Bogenlänge. Ein Punkt zu einer Bogenlänge liegt auf der Strecke dazwischen.
/// </summary>
internal sealed class Vorderlinie
{
    private readonly List<(double X, double Z)> _punkte = new();
    private readonly List<double> _bogen = new();

    public double Laenge => _bogen.Count == 0 ? 0 : _bogen[^1];

    public Vorderlinie(IReadOnlyList<double[]> verlauf, double abstand, bool links)
    {
        var n = verlauf.Count;
        for (var i = 0; i < n; i++)
        {
            var (nx, nz) = (0.0, 0.0);
            if (i > 0) { var (x, z) = Normale(verlauf[i - 1], verlauf[i], links); nx += x; nz += z; }
            if (i + 1 < n) { var (x, z) = Normale(verlauf[i], verlauf[i + 1], links); nx += x; nz += z; }
            var l = Math.Sqrt(nx * nx + nz * nz);
            if (l < 1e-9) continue;
            var p = (verlauf[i][0] + nx / l * abstand, verlauf[i][1] + nz / l * abstand);
            if (_punkte.Count > 0)
            {
                var (dx, dz) = (p.Item1 - _punkte[^1].X, p.Item2 - _punkte[^1].Z);
                var d = Math.Sqrt(dx * dx + dz * dz);
                if (d < 1e-9) continue;
                _bogen.Add(_bogen[^1] + d);
            }
            else _bogen.Add(0);
            _punkte.Add(p);
        }
    }

    /// <summary>Normale zur Seite der Häuser (Einheitsvektor), links der Laufrichtung (dz, −dx), rechts (−dz, dx).</summary>
    private static (double, double) Normale(double[] a, double[] b, bool links)
    {
        var (dx, dz) = (b[0] - a[0], b[1] - a[1]);
        var l = Math.Sqrt(dx * dx + dz * dz);
        if (l < 1e-9) return (0, 0);
        return links ? (dz / l, -dx / l) : (-dz / l, dx / l);
    }

    /// <summary>Der Punkt bei Bogenlänge <paramref name="s"/> (auf die Linie beschränkt).</summary>
    public (double X, double Z) Punkt(double s)
    {
        if (_punkte.Count == 0) return (0, 0);
        if (s <= 0) return _punkte[0];
        if (s >= Laenge) return _punkte[^1];
        int lo = 0, hi = _bogen.Count - 1;
        while (hi - lo > 1)
        {
            var m = (lo + hi) / 2;
            if (_bogen[m] <= s) lo = m; else hi = m;
        }
        var t = (s - _bogen[lo]) / (_bogen[hi] - _bogen[lo]);
        return (_punkte[lo].X + (_punkte[hi].X - _punkte[lo].X) * t, _punkte[lo].Z + (_punkte[hi].Z - _punkte[lo].Z) * t);
    }
}
