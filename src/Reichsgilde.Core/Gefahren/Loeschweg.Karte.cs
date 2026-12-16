using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gefahren;

/// <summary>Begehbare Verbindungen am Tag des Einschlags. Der Kern kennt die Kartenmaße, keine Modellknoten.</summary>
internal sealed partial class Loeschweg
{
    internal const string Ziehbrunnen = "ziehbrunnen";
    private const double Koerper = 0.22;
    private readonly Stadtkarte _karte;
    private readonly EimerketteDaten _daten;
    private readonly List<Sperre> _sperren = new();
    private readonly List<Kartenort> _knoten = new();
    private readonly List<Wasserquelle> _brunnen = new();
    private readonly Wasserquerung[] _bruecken;
    private readonly bool _klappeOffen;

    // Die ganze Strecke im lokalen Rechteck prüfen, auch bei schrägen Bauten und schmalen Mauern.
    private readonly struct Sperre(Hausflaeche haus)
    {
        private readonly (double X, double Z) _vorne = haus.Vorne;
        private readonly double _radius = (haus.Breite + haus.Tiefe) / 2;

        public bool Schneidet(Kartenort a, Kartenort b, double luft)
        {
            var r = _radius + luft;
            if (haus.X < Math.Min(a.X, b.X) - r || haus.X > Math.Max(a.X, b.X) + r ||
                haus.Z < Math.Min(a.Z, b.Z) - r || haus.Z > Math.Max(a.Z, b.Z) + r) return false;
            var (ax, az) = (a.X - haus.X, a.Z - haus.Z);
            double von = 0, bis = 1;
            bool Achse(double x, double z, double halb)
            {
                var p = ax * x + az * z;
                var d = (b.X - a.X) * x + (b.Z - a.Z) * z;
                var grenze = halb + luft - 1e-7;
                if (Math.Abs(d) < 1e-10) return Math.Abs(p) < grenze;
                var links = (-grenze - p) / d;
                var rechts = (grenze - p) / d;
                von = Math.Max(von, Math.Min(links, rechts));
                bis = Math.Min(bis, Math.Max(links, rechts));
                return von <= bis;
            }
            return Achse(_vorne.X, _vorne.Z, haus.Tiefe / 2) && Achse(_vorne.Z, -_vorne.X, haus.Breite / 2);
        }
    }

    private void Sperren(Hausflaeche haus, bool ecken = true)
    {
        _sperren.Add(new Sperre(haus));
        if (ecken)
            _knoten.AddRange((haus with { Breite = haus.Breite + 0.64, Tiefe = haus.Tiefe + 0.64 }).Ecken());
    }

    internal Loeschweg(Stadtkarte karte, EimerketteDaten daten, Bauwesen? bau = null, bool toreZu = false,
        bool klappeOffen = false, IEnumerable<Betrieb>? betriebe = null)
    {
        _karte = karte;
        _daten = daten;
        _klappeOffen = klappeOffen;
        _bruecken = karte.Wasserplan.Bruecken.Where(b => b.Quert).ToArray();
        foreach (var g in karte.Gebaeude)
        {
            if (g.Katalog is Stadtkarte.MarktKatalog or Ziehbrunnen)
            {
                BrunnenSetzen(g);
                continue; // Das Pflaster ist frei.
            }
            if (g.Art is Bausteinart.Umlandstelle or Bausteinart.Wohnhausplatz or Bausteinart.Werkstattplatz) continue;
            if (g.Gartenhuette is { } huette)
            {
                Sperren(huette);
                GartenSperren(g, betriebe?.Any(b => b.Name == g.Betrieb) ?? true);
                continue;
            }
            if (Flaeche(g) is { } haus) Sperren(haus);
        }
        if (bau is not null)
        {
            foreach (var g in bau.Grundstuecke.OrderBy(g => g.Nummer))
                if (g.Art != Grundstuecksart.Bauplatz) Sperren(Haus(bau, g));
            foreach (var p in bau.Zeilenplaetze)
                if (p.Zustand != Zeilenzustand.Frei) Sperren(p.Rechteck.Flaeche);
        }
        foreach (var m in karte.Mauern)
        {
            var plan = Mauerplan.Von(m);
            foreach (var s in plan.Stuecke) Sperren(new(s.X, s.Z, s.Laenge, 2, s.Drehung), false);
            foreach (var t in plan.AlleTuerme) Sperren(new(t.X, t.Z, 5, 5, t.Drehung));
            foreach (var tor in plan.Tore)
            {
                var t = tor.Lage;
                if (toreZu && m.Tore.Any(k => k.Name == tor.Name && k.SchliesstNachts))
                    Sperren(new(t.X, t.Z, 2 * Mauerplan.TorAbstand, 2, t.Drehung), false);
                else
                {
                    _knoten.Add(new(t.X, t.Z));
                    foreach (var seite in new[] { -1, 1 })
                        Sperren(new(t.X + seite * 5 * t.EntlangX, t.Z + seite * 5 * t.EntlangZ, 6, 5, t.Drehung));
                }
            }
        }
        foreach (var w in karte.Wege)
            _knoten.AddRange(w.Verlauf.Select(Kartenort.Aus));
        foreach (var b in _bruecken)
        {
            _knoten.Add(b.Anfang);
            _knoten.Add(b.Ende);
        }
    }

    // Der Katalog umschließt den ganzen Garten. Zwischen Hütte und Beeten bleibt ein Durchgang.
    private void GartenSperren(Kartengebaeude g, bool inBetrieb)
    {
        if (g.Baustein?.Modell == "umland/kraeutergarten")
        {
            Sperren(g.Teilflaeche(3.2, -1.5, 12.8, 11.8)); // Beete und Teich
            Sperren(g.Teilflaeche(-7.6, -5, 0.48, 0.48)); // Stamm
            if (inBetrieb) Sperren(g.Teilflaeche(-3.6, -5, 3.2, 0.8)); // Trockengestell
            Sperren(g.Teilflaeche(-7, 7.4, 5.2, 0.16)); // Flechtzaun mit Tor
            Sperren(g.Teilflaeche(3.5, 7.4, 12.2, 0.16));
            Sperren(g.Teilflaeche(9.6, 0, 0.16, 14.8));
        }
        else
        {
            Sperren(g.Teilflaeche(3.25, -0.85, 12.9, 13.1)); // Beete und Laube
            if (inBetrieb) Sperren(g.Teilflaeche(-6, -2.6, 3, 0.8)); // Trockengestell
            Sperren(g.Teilflaeche(0, -7.7, 19.4, 0.3)); // Trockenmauer
            Sperren(g.Teilflaeche(9.7, 0, 0.3, 15.4));
        }
    }

    private static Hausflaeche? Flaeche(Kartengebaeude g) => g.Baustein?.Groesse is { Length: 2 } m
        ? new(g.Punkt[0], g.Punkt[1], m[0] * g.Massstab, m[1] * g.Massstab, g.Drehung) : null;

    // Bei Frontgrundstücken gehört das erste Rasterfeld schon zur Gasse.
    private static Hausflaeche Haus(Bauwesen bau, Grundstueck g) =>
        g.Kennung is null ? bau.OhneVorplatz(Bauwesen.RechteckVon(g)).Flaeche : bau.Flaeche(g);

    internal static Loeschplan? Planen(Stadtwirtschaft w, Blitzziel ziel, long minute, EimerketteDaten daten,
        IEnumerable<Blitzeinschlag>? bisher = null)
    {
        var karte = w.Karte!;
        var gebaeude = karte.GebaeudeMit(ziel.Kennung);
        var huette = gebaeude?.Gartenhuette;
        var haus = huette ?? (gebaeude is { } g ? Flaeche(g) : null);
        if (ziel.Kennung.StartsWith("zeile:", StringComparison.Ordinal))
            haus = w.Bauen.Zeilenplaetze.FirstOrDefault(p => "zeile:" + Zahlenformat.Ganz(p.Nummer) == ziel.Kennung)?.Rechteck.Flaeche;
        if (ziel.Kennung.StartsWith("grundstueck:", StringComparison.Ordinal) &&
            w.Bauen.Grundstuecke.FirstOrDefault(p => "grundstueck:" + p.Nummer.ToString(Zahlenformat.Deutsch) == ziel.Kennung) is { } gs)
            haus = Haus(w.Bauen, gs);
        var alarm = daten.Alarm;
        if (alarm != null && alarm.Nacht(minute))
            daten = daten with { PlaetzeJeReihe = Math.Min(daten.PlaetzeJeReihe, alarm.NachtPlaetze) };
        var weg = new Loeschweg(karte, daten, w.Bauen, w.Daten.Logistik.Tore?.IstZu(new Spielzeit(minute)) == true,
            w.Klappbruecke.IstOffen(minute), w.Betriebe);
        var plan = weg.Suchen(haus ?? new(ziel.X, ziel.Z, 2 * ziel.HalbX, 2 * ziel.HalbZ, 0), huette != null);
        if (plan == null || alarm == null) return plan;
        return plan with { Hilfe = weg.HelferRufen(w, minute, plan, alarm, bisher ?? []) };
    }

    private bool AufBruecke(Kartenort p, double luft, bool entnahme = false)
    {
        foreach (var b in _bruecken)
            if ((entnahme || !_klappeOffen || b.Durchfahrt == 0) &&
                Kartengeometrie.AbstandStrecke(p, b.Anfang, b.Ende) <= b.Breite / 2 - luft)
                return true;
        return false;
    }

    internal bool Frei(Kartenort a, Kartenort b, double luft = Koerper)
    {
        var feld = _karte.Kartengrenzen.Spielfeld;
        if (!feld.Enthaelt(a) || !feld.Enthaelt(b)) return false;
        foreach (var sperre in _sperren)
            if (sperre.Schneidet(a, b, luft)) return false;

        var form = _karte.Gelaendeform;
        if (form.IstFlach) return true;
        var laenge = a.Abstand(b);
        var n = Math.Max(1, (int)Math.Ceiling(laenge / 0.4));
        double? letzte = null;
        for (var i = 0; i <= n; i++)
        {
            var p = Zwischen(a, b, (double)i / n);
            if (AufBruecke(p, luft)) { letzte = null; continue; }
            if (form.Wasser.IstWasser(p.X, p.Z)) return false;
            if (!form.HatHoehen) continue;
            var hoehe = form.Hoehe(p.X, p.Z);
            if (letzte is { } h && Math.Abs(hoehe - h) > 0.6 * laenge / n + 1e-6) return false;
            letzte = hoehe;
        }
        return true;
    }

    private static Kartenort Zwischen(Kartenort a, Kartenort b, double t) => new(a.X + t * (b.X - a.X), a.Z + t * (b.Z - a.Z));
}
