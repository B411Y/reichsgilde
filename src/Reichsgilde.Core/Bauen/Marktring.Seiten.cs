using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// Die Straßen eines Marktplatzes mit Ringfahrbahn: Fahrspuren der Pferdewagen, Stellplätze und Bahnen der Handkarren (siehe Marktring).
public sealed partial class Marktring
{
    /// <summary>Ein Zugpunkt, der Geraden und Bögen fährt (ungedrehter Platz, Ursprung in der Mitte).</summary>
    private sealed class Zug
    {
        public List<Ringpunkt> Punkte { get; } = new();
        public double X { get; private set; }
        public double Z { get; private set; }
        public double Blick { get; private set; }
        private double _meter;

        public Zug(double x, double z, double blick)
        {
            (X, Z, Blick) = (x, z, blick);
            Punkte.Add(new Ringpunkt(x, z, blick, 0, false));
        }

        /// <summary>Der Blick auf ganze Grad im Kreis (0, 90, 180, 270 auf dem Ring).</summary>
        public int Kurs => (((int)Math.Round(Blick)) % 360 + 360) % 360;

        public void Gerade(double laenge)
        {
            if (laenge < -1e-6) throw new KartenFehler(new[] { $"Marktplatz: Auf einer Bahn fehlen {Zahlenformat.Knapp(-laenge)} m für den nächsten Bogen." });
            if (laenge <= 1e-9) return;
            var n = Math.Max(1, (int)Math.Ceiling(laenge / Schritt));
            var (s, c) = SinCos(Blick);
            var (x, z, m) = (X, Z, _meter);
            for (var i = 1; i <= n; i++)
            {
                var l = laenge * i / n;
                Punkte.Add(new Ringpunkt(x + s * l, z - c * l, Blick, m + l, false));
            }
            (X, Z, _meter) = (x + s * laenge, z - c * laenge, m + laenge);
        }

        /// <summary>Gerade weiter, bis der Punkt in Fahrtrichtung neben (x, z) ist.</summary>
        public void Bis(double x, double z)
        {
            var (s, c) = SinCos(Blick);
            Gerade((x - X) * s - (z - Z) * c);
        }

        /// <summary>Ein Kreisbogen (+ = rechts herum).</summary>
        public void Bogen(double grad, double radius)
        {
            if (Math.Abs(grad) < 1e-12) return;
            var g = grad > 0 ? 1 : -1;
            var laenge = Math.Abs(grad) * Math.PI / 180 * radius;
            var n = Math.Max(1, (int)Math.Ceiling(laenge / Schritt));
            var (s, c) = SinCos(Blick);
            var (mx, mz) = (X + g * c * radius, Z + g * s * radius); // rechts von (sin, −cos) liegt (cos, sin)
            var (blick, m) = (Blick, _meter);
            for (var i = 1; i <= n; i++)
            {
                var w = blick + grad * i / n;
                var (sw, cw) = SinCos(w);
                (X, Z) = (mx - g * cw * radius, mz - g * sw * radius);
                Punkte.Add(new Ringpunkt(X, Z, w, m + laenge * i / n, false));
            }
            (Blick, _meter) = (blick + grad, m + laenge);
        }

        /// <summary>Um <paramref name="d"/> Meter zur Seite (+ = rechts) mit zwei gegenläufigen Bögen, ab 2R mit einem geraden Stück dazwischen.</summary>
        public void Quer(double d, double radius)
        {
            if (Math.Abs(d) < 1e-9) return;
            var g = d > 0 ? 1 : -1;
            d = Math.Abs(d);
            var a = d <= 2 * radius ? Bogenwinkel(d / 2, radius) : 90;
            Bogen(g * a, radius);
            if (d > 2 * radius) Gerade(d - 2 * radius);
            Bogen(-g * a, radius);
            Blick = Math.Round(Blick * 1e6) / 1e6;
        }
    }

    /// <summary>Winkel eines Bogens, der um <paramref name="d"/> zur Seite führt (arccos(1 − d/R) über Atan2).</summary>
    private static double Bogenwinkel(double d, double radius)
    {
        var c = 1 - d / radius;
        return DetMathe.Atan2(Math.Sqrt(Math.Max(0, 1 - c * c)), c) * 180 / Math.PI;
    }

    /// <summary>Länge eines Wechsels um <paramref name="d"/> Meter in Fahrtrichtung.</summary>
    private static double Schlange(double d, double radius)
    {
        d = Math.Abs(d);
        return d <= 2 * radius ? Math.Sqrt(4 * radius * d - d * d) : 2 * radius;
    }

    private static (double Sin, double Cos) SinCos(double grad)
    {
        if (grad % 90 == 0)
        {
            var (s, c) = Viertel(grad);
            return (s, c);
        }
        var w = grad * Math.PI / 180;
        return (DetMathe.Sin(w), DetMathe.Cos(w));
    }

    /// <summary>Ein Anschluss in seinen eigenen Maßen: Tiefe vor der Platzkante, Meter rechts der Platzmitte (Fahrtrichtung zum Platz).</summary>
    private sealed partial class Seite
    {
        private readonly Marktring _r;
        public Marktanschluss Daten { get; }

        /// <summary>Blick zum Platz im ungedrehten Platz: 180 Norden, 0 Süden, 90 Westen, 270 Osten.</summary>
        public int BlickHinein { get; }

        private readonly double _halb;
        public double Tiefe { get; }
        public double Grundachse { get; }
        private readonly double _achseHinein, _achseHinaus;

        // Schwenks: Tiefe des Beginns (in Fahrtrichtung), Achse (rechts der Mitte), Radius
        private readonly List<(double? Ab, double? Fertig, double Auf, double Radius)> _hinein, _hinaus;
        private readonly (double X, double Z) _einfahrt, _ausfahrt;

        public Seite(Marktring r, Stadtkarte karte, Marktanschluss a)
        {
            (_r, Daten) = (r, a);
            BlickHinein = a.Seite switch
            {
                "nord" => 180,
                "sued" => 0,
                "west" => 90,
                "ost" => 270,
                _ => throw new KartenFehler(new[] { $"Marktplatz {r.Platz.Kennung}: Die Seite „{a.Seite}“ gibt es nicht (nord, ost, sued, west)." }),
            };
            _halb = BlickHinein is 0 or 180 ? r.HalbLaengs : r.HalbQuer;
            (_achseHinein, _achseHinaus) = (Quer(a.Achse[0]), Quer(a.Achse[1]));
            Tiefe = a.EngeStrasseBis is { } bis ? Laengs(bis) : StandardTiefe;
            Grundachse = AchseDerStrasse(karte) ?? _achseHinein;
            _hinein = Schwenks(a.Schwenk?.Hinein);
            _hinaus = Schwenks(a.Schwenk?.Hinaus);
            var (s, c) = Viertel(r.Platz.Drehung);
            _einfahrt = (a.Einfahrt[0] * c - a.Einfahrt[1] * s, a.Einfahrt[0] * s + a.Einfahrt[1] * c);
            _ausfahrt = (a.Ausfahrt[0] * c - a.Ausfahrt[1] * s, a.Ausfahrt[0] * s + a.Ausfahrt[1] * c);
        }

        private List<(double?, double?, double, double)> Schwenks(List<Marktschwenk>? liste) =>
            (liste ?? new()).Select(s => (s.Ab is { } ab ? Laengs(ab) : (double?)null, s.Fertig is { } f ? Laengs(f) : (double?)null, Quer(s.Auf), s.Radius)).ToList();

        /// <summary>Läuft die Straße in der Karte längs z?</summary>
        public bool LaengsZ => (BlickHinein is 0 or 180) == (Viertel(_r.Platz.Drehung).Sin == 0);

        /// <summary>Koordinate quer zur Straße → Meter rechts der Platzmitte.</summary>
        private double Quer(double wert) => LaengsZ ? Hinein(wert, _r.Platz.Punkt[1]).Rechts : Hinein(_r.Platz.Punkt[0], wert).Rechts;

        /// <summary>Koordinate längs der Straße → Meter vor der Platzkante.</summary>
        public double Laengs(double wert) => LaengsZ ? Hinein(_r.Platz.Punkt[0], wert).Tiefe : Hinein(wert, _r.Platz.Punkt[1]).Tiefe;

        /// <summary>Die Mitte der angeschlossenen Straße an dem Ende, das dem Platz am nächsten liegt.</summary>
        private double? AchseDerStrasse(Stadtkarte karte)
        {
            double? achse = null;
            var best = double.MaxValue;
            foreach (var w in karte.Wege)
            {
                if (w.Name != Daten.Weg || w.Linie.Count < 2) continue;
                foreach (var p in new[] { w.Linie[0], w.Linie[^1] })
                {
                    var (tiefe, rechts) = Hinein(p[0], p[1]);
                    if (Math.Abs(tiefe) >= best) continue;
                    (best, achse) = (Math.Abs(tiefe), rechts);
                }
            }
            return achse;
        }

        public (double Tiefe, double Rechts) Hinein(double x, double z)
        {
            var (lx, lz) = _r.Lokal(x, z);
            return BlickHinein switch
            {
                180 => (-lz - _halb, -lx),
                0 => (lz - _halb, lx),
                90 => (-lx - _halb, lz),
                _ => (lx - _halb, -lz),
            };
        }

        /// <summary>Tiefe und Meter rechts → ungedrehter Platz.</summary>
        public (double X, double Z) Lokal(double tiefe, double rechts) => BlickHinein switch
        {
            180 => (-rechts, -tiefe - _halb),
            0 => (rechts, tiefe + _halb),
            90 => (-tiefe - _halb, rechts),
            _ => (tiefe + _halb, -rechts),
        };

        public Kartenort Welt(double tiefe, double rechts)
        {
            var (x, z) = Lokal(tiefe, rechts);
            return _r.Welt(x, z);
        }

        private Zug Beginn(double tiefe, double rechts, double blick)
        {
            var (x, z) = Lokal(tiefe, rechts);
            return new Zug(x, z, blick);
        }

        private void Bis(Zug zug, double tiefe)
        {
            var (x, z) = Lokal(tiefe, 0);
            if (BlickHinein is 0 or 180) zug.Bis(zug.X, z);
            else zug.Bis(x, zug.Z);
        }

        private (double Tiefe, double Rechts) Ort(Zug zug)
        {
            var w = _r.Welt(zug.X, zug.Z);
            return Hinein(w.X, w.Z);
        }

        /// <summary>Hinein auf der rechten Spur bis auf den Ring.</summary>
        public Zug HineinFahren(double spur, Kartenort? hof)
        {
            Zug zug;
            var ring = RingRechts(_einfahrt);
            var quer = ring - (_achseHinein + spur);
            var ringTiefe = TiefeVon(_einfahrt);
            var frei = ringTiefe + Schlange(quer, Kurve); // spätestens hier beginnt die Kurve auf den Ring
            if (hof is { } h)
            {
                var (tiefe, rechts) = Hinein(h.X, h.Z);
                var d = _achseHinein + spur - rechts;
                var g = d > 0 ? 1 : -1;
                var a = Bogenwinkel(Math.Abs(d), Kurve);
                var start = Math.Max(tiefe, frei + Kurve * SinCos(a).Sin);
                zug = Beginn(start, rechts, BlickHinein + g * a);
                zug.Bogen(-g * a, Kurve);
            }
            else
            {
                zug = Beginn(Tiefe, Grundachse + spur, BlickHinein);
                Wechseln(zug, _hinein, Grundachse, spur, 1);
            }
            Bis(zug, frei);
            zug.Quer(quer, Kurve);
            return zug;
        }

        /// <summary>Kann er von hier (auf dem Ring) hinaus, ohne noch eine Runde zu fahren?</summary>
        public bool Passt(Zug zug)
        {
            if (zug.Kurs != (BlickHinein + 180) % 360) return false;
            var (x, z) = _ausfahrt;
            return BlickHinein switch
            {
                180 => zug.Z >= z - 1e-6,
                0 => zug.Z <= z + 1e-6,
                90 => zug.X >= x - 1e-6,
                _ => zug.X <= x + 1e-6,
            };
        }

        /// <summary>Vom Ring hinaus auf die rechte Spur und bis ans äußere Ende der engen Straße (oder zum Hof).</summary>
        public void HinausFahren(Zug zug, double spur, Kartenort? hof)
        {
            zug.Bis(_ausfahrt.X, _ausfahrt.Z);
            var spurHier = _achseHinaus - spur; // rechts vom Platz weg gesehen
            zug.Quer(-(spurHier - RingRechts(_ausfahrt)), Kurve);
            if (hof is { } h)
            {
                var (tiefe, rechts) = Hinein(h.X, h.Z);
                var d = -(rechts - spurHier); // nach rechts in Fahrtrichtung hinaus
                var g = d > 0 ? 1 : -1;
                var a = Bogenwinkel(Math.Abs(d), Kurve);
                var laengs = Kurve * SinCos(a).Sin;
                var ende = Math.Max(tiefe, Ort(zug).Tiefe + laengs);
                Bis(zug, ende - laengs);
                zug.Bogen(g * a, Kurve);
                return;
            }
            Wechseln(zug, _hinaus, _achseHinaus, spur, -1);
            Bis(zug, Tiefe);
        }

        /// <summary>Alle Wechsel der Achse in Fahrtrichtung (<paramref name="richtung"/> 1 hinein, −1 hinaus).</summary>
        private void Wechseln(Zug zug, List<(double? Ab, double? Fertig, double Auf, double Radius)> liste, double achse, double spur, int richtung)
        {
            foreach (var s in liste)
            {
                var d = (s.Auf - achse) * richtung;
                var laenge = Schlange(d, s.Radius);
                Bis(zug, s.Ab ?? s.Fertig!.Value + richtung * laenge);
                zug.Quer(d, s.Radius);
                achse = s.Auf;
            }
        }

        private double RingRechts((double X, double Z) p)
        {
            var w = _r.Welt(p.X, p.Z);
            return Hinein(w.X, w.Z).Rechts;
        }

        private double TiefeVon((double X, double Z) p)
        {
            var w = _r.Welt(p.X, p.Z);
            return Hinein(w.X, w.Z).Tiefe;
        }

        /// <summary>Blick zum Platz in der Karte.</summary>
        public double WeltBlick => BlickHinein - _r.Platz.Drehung;

        /// <summary>Ein Zug auf der Spur der Handkarren am äußeren Ende bis zur Radachse bei <paramref name="ab"/> (samt Schwenk, wenn der Punkt nicht auf der Spur liegt).</summary>
        public Zug HandHinein((double Tiefe, double Rechts) ab)
        {
            var spur = Karrenmasse.Von(Karrenklasse.Handkarren).Spur;
            var zug = Beginn(Math.Max(Tiefe, ab.Tiefe - Deichsel), Grundachse + spur, BlickHinein);
            if (Math.Abs(ab.Rechts - (Grundachse + spur)) > 0.01) Wechseln(zug, _hinein, Grundachse, spur, 1);
            Bis(zug, ab.Tiefe - Deichsel);
            return zug;
        }

        /// <summary>Vom Ende der Stücke (Radachse bei <paramref name="bis"/>) auf der Spur ans äußere Ende.</summary>
        public Zug HandHinaus((double Tiefe, double Rechts) bis)
        {
            var spur = Karrenmasse.Von(Karrenklasse.Handkarren).Spur;
            var zug = Beginn(bis.Tiefe + Deichsel, bis.Rechts, BlickHinein + 180);
            if (Math.Abs(bis.Rechts - (Grundachse - spur)) > 0.01)
            {
                var achse = bis.Rechts + spur;
                var offen = _hinaus.Where(s => (s.Ab ?? s.Fertig!.Value - Schlange(s.Auf - achse, s.Radius)) > bis.Tiefe).ToList();
                Wechseln(zug, offen, achse, spur, -1);
            }
            Bis(zug, Math.Max(Tiefe, bis.Tiefe + Deichsel));
            return zug;
        }
    }

    // ── Handkarren ───────────────────────────────────────────────────────────

    private Stellplatz StellplatzRechnen(Seite s, int nummer)
    {
        var d = s.Daten.Stellplatz ?? AusVorlage(s);
        var punkt = new Kartenort(d.Punkt[0], d.Punkt[1]);
        var bereich = Math.Min(d.Rangierbereich, s.Tiefe);
        (double, double) Ort(double[] p) => s.Hinein(p[0], p[1]);

        Stellplatzbahn Bahn(Marktbahn b, bool hinein, double tiefe, Func<List<Ringpunkt>, List<Ringpunkt>> ergaenzen)
        {
            var stuecke = hinein ? Nachfahren(b.Ab!, b.Blick, b.Stuecke) : Nachfahren(d.Punkt, d.Blick, b.Stuecke);
            var bahn = new Ringbahn(Messen(ergaenzen(stuecke)));
            var bis = MeterBei(bahn, s, bereich, hinein);
            return new Stellplatzbahn(bahn, tiefe, tiefe <= bereich + 1e-6 ? bahn.Laenge : hinein ? bahn.Laenge - bis : bis);
        }

        var hin = Bahn(d.Hinein, true, s.Tiefe, p => InWelt(s.HandHinein(Ort(d.Hinein.Ab!))).Punkte.Concat(p.Skip(1)).ToList());
        var raus = Bahn(d.Hinaus, false, s.Tiefe, p => p.Concat(InWelt(s.HandHinaus(Ort(d.Hinaus.Bis!))).Punkte.Skip(1)).ToList());

        var hoefe = new List<Hofbahnen>();
        foreach (var h in d.Hoefe ?? new())
        {
            var tiefe = s.Hinein(h.Hof[0], h.Hof[1]).Tiefe;
            hoefe.Add(new Hofbahnen(new Kartenort(h.Hof[0], h.Hof[1]), Bahn(h.Hinein, true, tiefe, p => p), Bahn(h.Hinaus, false, tiefe, p => p)));
        }

        Seitenbahnen? seite = null;
        if (d.Einmuendung is { } e)
        {
            // Die Mitte der Seitenstraße liegt 0,90 links neben der Spur, auf der er hineinfährt
            var spur = Karrenmasse.Von(Karrenklasse.Handkarren).Spur;
            var (sin, cos) = SinCos(e.Hinein.Blick);
            var (ax, az) = (e.Hinein.Ab![0] - cos * spur, e.Hinein.Ab[1] - sin * spur);
            var achse = e.KanteX is { } kx ? new Kartenort(kx, az) : new Kartenort(ax, e.KanteZ ?? az);
            var tiefe = s.Hinein(achse.X, achse.Z).Tiefe;
            seite = new Seitenbahnen(e.Weg, achse,
                Bahn(e.Hinein, true, tiefe, p => AbKante(p, e, vorn: true)),
                Bahn(e.Hinaus, false, tiefe, p => AbKante(p, e, vorn: false)));
        }
        return new Stellplatz(nummer, punkt, d.Blick, bereich, (d.Bucht ?? new()).Select(p => new Kartenort(p[0], p[1])).ToList(), hin, raus, hoefe, seite);
    }

    /// <summary>Schneidet oder verlängert die Bahn einer Seitenstraße genau auf den Rand der engen Straße.</summary>
    private static List<Ringpunkt> AbKante(List<Ringpunkt> p, Markteinmuendung e, bool vorn)
    {
        double Wert(Ringpunkt q) => e.KanteX is { } x ? q.X - x : q.Z - (e.KanteZ ?? 0);
        if (!vorn) p.Reverse();
        var liste = new List<Ringpunkt>();
        var a = Wert(p[0]);
        var innen = Wert(p[^1]) > 0 ? 1 : -1;
        if (a * innen > 0)
        {
            // Die Stücke beginnen erst hinter der Kante: gerade verlängern (die Seitenstraße steht senkrecht zur engen Straße)
            var q = e.KanteX is { } x ? p[0] with { X = x } : p[0] with { Z = e.KanteZ ?? 0 };
            liste.Add(q);
            liste.AddRange(p);
        }
        else
        {
            for (var i = 0; i + 1 < p.Count; i++)
            {
                var (u, v) = (Wert(p[i]), Wert(p[i + 1]));
                if (liste.Count == 0)
                {
                    if (v * innen < 0) continue;
                    var t = u == v ? 0 : u / (u - v);
                    liste.Add(p[i] with { X = p[i].X + (p[i + 1].X - p[i].X) * t, Z = p[i].Z + (p[i + 1].Z - p[i].Z) * t });
                }
                liste.Add(p[i + 1]);
            }
        }
        if (!vorn) liste.Reverse();
        return liste;
    }

    /// <summary>Fährt die Stücke einer Radachse nach und gibt den Zugpunkt zurück (Schritte höchstens 0,05 m).</summary>
    internal static List<Ringpunkt> Nachfahren(double[] ab, double blick, List<Bahnstueck> stuecke)
    {
        var (x, z, w) = (ab[0], ab[1], blick * Math.PI / 180);
        var liste = new List<Ringpunkt>();
        void Dazu(bool rueckwaerts) => liste.Add(new Ringpunkt(x + Deichsel * DetMathe.Sin(w), z - Deichsel * DetMathe.Cos(w), w * 180 / Math.PI, 0, rueckwaerts));
        Dazu(stuecke.Count > 0 && stuecke[0].Rueckwaerts);
        foreach (var s in stuecke)
        {
            var g = s.Rueckwaerts ? -1 : 1;
            var n = Math.Max(1, (int)Math.Ceiling(s.Laenge / Schritt));
            var h = s.Laenge / n;
            for (var i = 0; i < n; i++)
            {
                var k = s.KruemmungVon + (s.KruemmungBis - s.KruemmungVon) * (i + 0.5) / n;
                var m = w + g * k * h / 2;
                x += g * h * DetMathe.Sin(m);
                z -= g * h * DetMathe.Cos(m);
                w += g * k * h;
                Dazu(s.Rueckwaerts);
            }
        }
        return liste;
    }

    /// <summary>Setzt die Meter seit dem Anfang.</summary>
    private static List<Ringpunkt> Messen(List<Ringpunkt> p)
    {
        var meter = 0.0;
        var liste = new List<Ringpunkt>(p.Count);
        for (var i = 0; i < p.Count; i++)
        {
            if (i > 0) meter += Abstand(p[i - 1].X - p[i].X, p[i - 1].Z - p[i].Z);
            liste.Add(p[i] with { Meter = meter });
        }
        return liste;
    }

    private static double Abstand(double x, double z) => Math.Sqrt(x * x + z * z);

    /// <summary>Der Stellplatz der Vorlage an diesem Anschluss in Kartenkoordinaten.</summary>
    private Marktstellplatz AusVorlage(Seite s)
    {
        if (Platz.Baustein?.Stellplatz is not { } v)
            throw new KartenFehler(new[] { $"Marktplatz {Platz.Kennung}: Der Anschluss {s.Daten.Weg} hat keinen Stellplatz, und die Vorlage hat auch keinen." });
        if (!Zwei(v.Hinein?.Ab) || !Zwei(v.Hinaus?.Bis) || v.Hinein!.Stuecke is not { Count: > 0 } || v.Hinaus!.Stuecke is not { Count: > 0 })
            throw new KartenFehler(new[] { $"Marktplatz {Platz.Kennung}: Der Stellplatz der Vorlage ist unvollständig (hinein mit ab, hinaus mit bis, beide mit stuecke)." });
        double[] Ort(double tiefe, double rechts)
        {
            var w = s.Welt(tiefe, s.Grundachse + rechts);
            return new[] { w.X, w.Z };
        }
        return new Marktstellplatz
        {
            Punkt = Ort(v.VorDerKante, v.RechtsDerAchse), Blick = s.WeltBlick + v.Blick, Rangierbereich = v.Rangierbereich,
            Hinein = new Marktbahn { Ab = Ort(v.Hinein.Ab![0], v.Hinein.Ab[1]), Blick = s.WeltBlick + v.Hinein.Blick, Stuecke = v.Hinein.Stuecke },
            Hinaus = new Marktbahn { Bis = Ort(v.Hinaus.Bis![0], v.Hinaus.Bis[1]), Blick = s.WeltBlick + v.Hinaus.Blick, Stuecke = v.Hinaus.Stuecke },
        };
    }
}
