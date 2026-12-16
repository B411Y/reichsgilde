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

    // Die geprüfte Sichtlinie trägt die ganze Reihe. An jeder Ecke steht ein Geber,
    // damit weder ein Eimer noch der Rücklauf eine gesperrte Ecke abschneidet.
    internal Loeschplan Aufstellen(Wasserquelle quelle, List<Kartenort> weg) =>
        Aufstellen(quelle, weg, _daten, (a, b) => Frei(a, b));

    internal static Loeschplan Aufstellen(Wasserquelle quelle, List<Kartenort> weg, EimerketteDaten daten,
        Func<Kartenort, Kartenort, bool>? frei)
    {
        var plaetze = new List<Kettenplatz>();
        var meter = 0.0;
        for (int i = 1; i < weg.Count; i++)
        {
            var a = weg[i - 1];
            var b = weg[i];
            var d = a.Abstand(b);
            if (d < 1e-8) continue;
            var n = Math.Max(1, Math.Max((int)Math.Ceiling(d / daten.AbstandMax - 1e-8),
                Math.Min((int)Math.Floor(d / daten.AbstandMin + 1e-8), (int)Math.Round(d / daten.Abstand))));
            for (int j = plaetze.Count == 0 ? 0 : 1; j <= n; j++)
            {
                var p = j == n ? b : Zwischen(a, b, (double)j / n);
                // Bei einem Reststück zwischen einem und zwei Griffabständen
                // ist die Mitte zu eng. Ein kleiner freier Bogen schafft Platz.
                if (n == 2 && j == 1 && d / 2 < daten.AbstandMin && frei != null)
                {
                    var r = Math.Sqrt(daten.AbstandMin * daten.AbstandMin - d * d / 4) + 0.01;
                    foreach (var seite in new[] { r, -r })
                    {
                        var ecke = new Kartenort(p.X + (b.Z - a.Z) * seite / d, p.Z - (b.X - a.X) * seite / d);
                        if (frei(a, ecke) && frei(ecke, b)) { p = ecke; break; }
                    }
                }
                // Der Läufer passiert die Rücken der Geber. An Hindernissen auf den
                // sicheren Weg einziehen. Auch die nächste Verbindung muss frei bleiben.
                var leer = p;
                var vor = plaetze.Count == 0 ? p : plaetze[^1].Leer;
                var nach = j < n ? Zwischen(a, b, (j + 1.0) / n) : i + 1 < weg.Count ? weg[i + 1] : p;
                for (var quer = daten.Reihenabstand * 0.75; frei != null && quer >= 0.45; quer -= 0.15)
                {
                    var q = new Kartenort(p.X + (b.Z - a.Z) * quer / d, p.Z - (b.X - a.X) * quer / d);
                    if (frei(p, q) && frei(vor, q) && frei(q, nach)) { leer = q; break; }
                }
                if (plaetze.Count > 0) meter += vor.Abstand(leer);
                plaetze.Add(new(p, leer));
            }
        }
        if (plaetze.Count == 0) plaetze.Add(new(quelle.Ort, quelle.Ort));
        return new(quelle, weg.AsReadOnly(), plaetze.AsReadOnly(), meter, daten);
    }
}
