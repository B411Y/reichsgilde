using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Gefahren;

internal sealed partial class Loeschweg
{
    private const double Brunnenrand = 0.03;

    // Der Ziehbrunnen steht im lokalen Ursprung des Markts und übernimmt dessen Drehung und Maßstab.
    private void BrunnenSetzen(Kartengebaeude g)
    {
        var markt = g.Katalog == Stadtkarte.MarktKatalog;
        var baustein = markt ? _karte.Katalog?.Finde(Ziehbrunnen) : g.Baustein;
        // Ältere Karten können einen Markt ohne eigenen Ziehbrunnen-Eintrag im Katalog haben.
        var (breite, tiefe) = baustein?.Groesse is { Length: 2 } m ? (m[0], m[1]) : (2.4, 2.1);
        var brunnen = new Hausflaeche(g.Punkt[0], g.Punkt[1], breite * g.Massstab, tiefe * g.Massstab, g.Drehung);
        Sperren(brunnen);

        var abstand = brunnen.Tiefe / 2 + Koerper + Brunnenrand;
        var (x, z) = brunnen.Vorne;
        var ort = new Kartenort(brunnen.X + x * abstand, brunnen.Z + z * abstand);
        _brunnen.Add(new(markt ? Wasserquellenart.Marktbrunnen : Wasserquellenart.Ziehbrunnen, g.Kennung, 0, ort));
    }

    internal IEnumerable<Wasserquelle> Quellen()
    {
        foreach (var quelle in _brunnen) yield return quelle;

        var wasser = _karte.Gelaendeform.Wasser;
        foreach (var lauf in wasser.Laeufe)
        {
            for (var k = 0; k + 1 < lauf.Punkte.Count; k++)
            {
                var n = Math.Max(1, (int)Math.Ceiling(lauf.Punkte[k + 1].Stelle - lauf.Punkte[k].Stelle));
                for (var i = 0; i < n; i++)
                {
                    var p = lauf.Bei(k, (i + 0.5) / n);
                    for (var seite = 0; seite < 2; seite++)
                    {
                        var s = seite == 0 ? 1 : -1;
                        var ort = new Kartenort(p.Ort.X - s * p.RichtungZ * (p.Breite / 2 + 0.65),
                            p.Ort.Z + s * p.RichtungX * (p.Breite / 2 + 0.65));
                        yield return new(Wasserquellenart.Ufer, Kennung(lauf.Name, lauf.Nummer), 2 * k + seite, ort);
                    }
                }
            }
        }
        foreach (var see in wasser.Seen)
        {
            var k = 0;
            foreach (var (a, b) in Kartengeometrie.Strecken(see.Umriss))
            {
                var laenge = a.Abstand(b);
                var n = (int)Math.Ceiling(laenge);
                for (var i = 0; i < n; i++)
                {
                    var p = Zwischen(a, b, (i + 0.5) / n);
                    Kartenort Seite(double s) => new(p.X - s * (b.Z - a.Z) / laenge, p.Z + s * (b.X - a.X) / laenge);
                    var ort = see.Enthaelt(Seite(0.01)) ? Seite(-0.65) : Seite(0.65);
                    yield return new(Wasserquellenart.Ufer, Kennung(see.Name, see.Nummer), k, ort);
                }
                k++;
            }
        }

    }

    private static string Kennung(string name, int nr) => name.Length > 0 ? name : "wasser:" + Zahlenformat.Ganz(nr);

    private bool EntnahmeMoeglich(Wasserquelle q)
    {
        var p = q.Ort;
        var form = _karte.Gelaendeform;
        if (AufBruecke(p, 0, entnahme: true) || form.Wasser.IstWasser(p.X, p.Z)) return false;
        if (q.Art != Wasserquellenart.Ufer) return true;
        // Auch die kurze Strecke vom trockenen Stand bis zum Wasser muss frei sein.
        for (var i = 0; i < 8; i++)
        {
            var d = Kartengeometrie.Dreh(0, 0.85, 45 * i);
            var rand = new Kartenort(p.X + d.X, p.Z + d.Z);
            if (form.Wasser.An(rand.X, rand.Z) is not { } w || Kennung(w.Name, w.Nummer) != q.Kennung ||
                Math.Abs(form.Hoehe(p.X, p.Z) - w.Spiegel) > 1.2) continue;
            if (!_sperren.Any(s => s.Schneidet(p, rand, 0))) return true;
        }
        return false;
    }
}
