using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Gefahren;

internal sealed partial class Loeschweg
{
    internal Loeschplan? Suchen(Hausflaeche haus, bool garten = false)
    {
        var start = Fassaden(haus, garten).ToArray();
        if (start.Length == 0) return null;
        var quellen = Quellen().Where(q => _karte.Kartengrenzen.Spielfeld.Enthaelt(q.Ort))
            .OrderBy(q => q.Kennung, StringComparer.Ordinal).ThenBy(q => q.Kantenindex).ToArray();
        if (quellen.Length == 0) return null;

        // Jede Teilstrecke ist mindestens so lang wie die Luftlinie. Das begrenzt das Suchgebiet
        // bei nahen Quellen, ohne eine weiter entfernte, aber besser erreichbare auszuschließen.
        var mitte = new Kartenort(haus.X, haus.Z);
        var radius = start.Max(p => mitte.Abstand(p));
        var knoten = _knoten.Distinct().OrderBy(p => p.X).ThenBy(p => p.Z).ToArray();
        var grenze = quellen.Min(q => mitte.Abstand(q.Ort)) + radius + 10;
        while (true)
        {
            var nah = quellen.Where(q => mitte.Abstand(q.Ort) <= grenze + radius).ToArray();
            var ecken = knoten.Where(p => mitte.Abstand(p) <= grenze + radius).ToArray();
            var plan = Kuerzester(start, ecken, nah, grenze);
            if (plan is not null || double.IsPositiveInfinity(grenze)) return plan;
            grenze = nah.Length == quellen.Length && ecken.Length == knoten.Length ? double.PositiveInfinity : grenze * 2;
        }
    }

    private IEnumerable<Kartenort> Fassaden(Hausflaeche haus, bool garten)
    {
        for (var i = 0; i < 4; i++)
        {
            var breite = i % 2 == 0 ? haus.Breite : haus.Tiefe;
            var tiefe = i % 2 == 0 ? haus.Tiefe : haus.Breite;
            // Auch neben der Mitte einer kurzen Hüttenwand kann ein freier Streifen liegen.
            var raster = garten ? (breite - _daten.Mindestbreite) / 2 : 3;
            var n = garten ? (raster > 0 ? 1 : 0) : (int)(breite / 6);
            for (int j = -n; j <= n; j++)
            {
                // Zwischen Stand und Fassade darf weder eine Mauer noch ein zweites Haus liegen.
                Kartenort Vor(double abstand)
                {
                    var d = Kartengeometrie.Dreh(j * raster, tiefe / 2 + abstand, haus.DrehungGrad + 90 * i);
                    return new(haus.X + d.X, haus.Z + d.Z);
                }
                var p = Vor(_daten.Schuettabstand);
                if (Frei(Vor(Koerper), p)) yield return p;
            }
        }
    }

    // A* auf Sichtverbindungen zwischen Fassaden, Gassenpunkten, Hausecken und Entnahmestellen.
    // Die Luftlinie zum nächsten Wasser ist eine untere Schranke. Teure Streckenprüfungen erst
    // beim Entnehmen. Gleiche Längen entscheiden die sortierte Quelle, danach feste Knotennummern.
    private Loeschplan? Kuerzester(Kartenort[] start, Kartenort[] ecken, Wasserquelle[] quellen, double grenze)
    {
        var weg = Sichtweg(start, ecken, quellen.Select(q => q.Ort).ToArray(), grenze, i => EntnahmeMoeglich(quellen[i]));
        return weg is { } w ? Aufstellen(quellen[w.Index], w.Pfad) : null;
    }

    // Vom gewählten Ziel zurück zum Start. Auch der Torposten nutzt die geprüften Sichtverbindungen.
    private (int Index, List<Kartenort> Pfad)? Sichtweg(Kartenort[] start, Kartenort[] ecken,
        Kartenort[] ziele, double grenze, Func<int, bool> erreichbar)
    {
        var orte = ziele.Concat(ecken).Concat(start).ToArray();
        var ersteFassade = ziele.Length + ecken.Length;
        var rest = new double[orte.Length];
        for (int i = ziele.Length; i < ersteFassade; i++)
            rest[i] = ziele.Min(q => orte[i].Abstand(q));
        var fertig = new bool[orte.Length];
        var vorher = new int[orte.Length];
        var offen = new PriorityQueue<(int Von, int Nach, double Weg), (double Schaetzung, int Ziel, int Von)>();
        for (int i = ersteFassade; i < orte.Length; i++)
            offen.Enqueue((-1, i, 0), (0, i, -1));

        int beste = -1;
        const double gleich = 1e-7;
        while (offen.TryDequeue(out var schritt, out var rang))
        {
            if (rang.Schaetzung > grenze + gleich) break;
            var (von, nach, weg) = schritt;
            if (fertig[nach]) continue;
            if (von >= 0 && !Frei(orte[von], orte[nach])) continue;
            fertig[nach] = true;
            vorher[nach] = von;
            if (nach < ziele.Length)
            {
                if (!erreichbar(nach)) continue;
                if (beste < 0 || nach < beste) beste = nach;
                grenze = Math.Min(grenze, weg);
                continue;
            }
            for (var j = 0; j < ersteFassade; j++)
            {
                if (fertig[j]) continue;
                var laenge = weg + orte[nach].Abstand(orte[j]);
                if (laenge + rest[j] <= grenze + gleich)
                    offen.Enqueue((nach, j, laenge), (laenge + rest[j], j, nach));
            }
        }
        if (beste < 0) return null;
        var pfad = new List<Kartenort>();
        for (var i = beste; i >= 0; i = vorher[i])
            if (pfad.Count == 0 || pfad[^1].Abstand(orte[i]) > gleich) pfad.Add(orte[i]);
        return (beste, pfad);
    }

    // Vom Haus rückwärts. Vor einer Engstelle oder einem für die Hände zu scharfen Knick
    // endet die Doppelreihe. Dann übernehmen Träger bis zum letzten sicheren Platzpaar.
    internal Loeschplan Aufstellen(Wasserquelle quelle, List<Kartenort> weg)
    {
        var abstand = _daten.Abstand;
        var halb = _daten.Mindestbreite / 2;
        var achse = _daten.Reihenabstand / 2;
        var abschnitte = _daten.PlaetzeJeReihe - 1;
        var laenge = 0.0;
        for (var i = 1; i < weg.Count; i++) laenge += weg[i - 1].Abstand(weg[i]);
        var paare = new List<Kettenplatz>();
        var anzahl = Math.Min(abschnitte, (int)Math.Round(laenge / abstand));
        var schritt = anzahl == 0 ? 0 : Math.Min(abschnitte * abstand, laenge) / anzahl;
        var ende = weg.Count - 1;
        var schon = 0.0;
        for (var i = 0; i <= anzahl && ende > 0; i++)
        {
            var stelle = i * schritt;
            while (ende > 1 && schon + weg[ende].Abstand(weg[ende - 1]) < stelle)
            {
                schon += weg[ende].Abstand(weg[ende - 1]);
                ende--;
            }
            var (a, b) = (weg[ende], weg[ende - 1]);
            var d = a.Abstand(b);
            var p = Zwischen(a, b, (stelle - schon) / d);
            Kartenort Seitlich(double s) => new(p.X - s * (b.Z - a.Z) / d, p.Z + s * (b.X - a.X) / d);
            var paar = new Kettenplatz(Seitlich(achse), Seitlich(-achse));
            if (!Frei(Seitlich(halb), Seitlich(-halb), 0) || !Breit(p)) break;
            if (paare.Count > 0)
            {
                var alt = paare[^1];
                // Die Mindestbreite gilt quer zur Reihe. Längs darf der Schöpfer direkt am Brunnen stehen.
                Kartenort Rand(Kartenort innen, Kartenort aussen) => Zwischen(innen, aussen, (halb + achse) / (2 * achse));
                bool Passt(Kartenort x, Kartenort y)
                {
                    var meter = x.Abstand(y);
                    return meter >= _daten.AbstandMin && meter <= _daten.AbstandMax && Frei(x, y);
                }
                if (!Passt(alt.Voll, paar.Voll) || !Passt(alt.Leer, paar.Leer) ||
                    !Frei(Rand(alt.Leer, alt.Voll), Seitlich(halb), 0) ||
                    !Frei(Rand(alt.Voll, alt.Leer), Seitlich(-halb), 0)) break;
            }
            paare.Add(paar);
        }
        if (paare.Count < 2)
        {
            // Nur ein Schütter, keine zweite Reihe. Die beiden Übergabepunkte fallen zusammen.
            paare.Clear();
            paare.Add(new(weg[^1], weg[^1]));
        }
        paare.Reverse();
        var rest = laenge - (paare.Count - 1) * schritt;
        return new(quelle, weg.AsReadOnly(), paare.AsReadOnly(), rest < 1e-6 ? 0 : rest, _daten);
    }

    private bool Breit(Kartenort p)
    {
        foreach (var weg in _karte.Wege)
            if (weg.BreiteWirksam < _daten.Mindestbreite && weg.Abstand(p.X, p.Z) <= weg.BreiteWirksam / 2)
                return false;
        return true;
    }
}
