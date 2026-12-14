using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Gefahren;

internal sealed partial class Loeschweg
{
    private const double Brunnenrand = 0.03;

    internal IEnumerable<Wasserquelle> Quellen()
    {
        foreach (var g in _karte.Gebaeude)
        {
            Kartenort Anker(double x, double z)
            {
                var d = Kartengeometrie.Dreh(x, z, g.Drehung);
                return new(g.Punkt[0] + d.X, g.Punkt[1] + d.Z);
            }
            if (g.Katalog == Ziehbrunnen && g.Baustein?.Groesse is { Length: 2 } mass)
                yield return new(Wasserquellenart.Ziehbrunnen, g.Kennung, 0, Anker(0, mass[1] / 2 * g.Massstab + Koerper + Brunnenrand));
            if (g.Katalog != Stadtkarte.MarktKatalog) continue;
            // Die Vorderseite bleibt für den Trog frei. An den anderen Seiten am Beckenrand stehen.
            for (var i = 1; i < 16; i++)
            {
                var p = Kartengeometrie.Dreh(0, MarktRadius + 0.55, i * 360.0 / 16);
                yield return new(Wasserquellenart.Marktbrunnen, g.Kennung, i, Anker(p.X * g.Massstab, p.Z * g.Massstab));
            }
        }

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
