using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Kartenbau;
using Reichsgilde.Kartenbau.Umbauten;

namespace Reichsgilde.Core.Tests;

/// <summary>
/// Paket 3 der Dome (12.12.2026): Die Greybox trägt den katholischen Neubau-Dom als Gebäude der Karte (Katalog <c>dom_katholisch</c>, 20 × 38 m)
/// statt des alten Doms (12,5 × 30,2 m mit Versatz) – Nutzer 23.11.2026: „Flächen vergrößern statt stauchen, außen fest je Karte“. Dazu die
/// Blitz-Daten der beiden Neubau-Dome (seit Datenversion 107). Den Baustein tauscht <see cref="Kartenentwurf.BausteinSetzen"/> (<c>BausteinTauschTests</c>).
/// </summary>
static class GreyboxDomTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Kartenentwurf Oeffnen(string kennung)
    {
        var e = Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte(kennung)), Katalog.Value);
        e.Daten = Daten.Value;
        return e;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Greybox-Dom: die Karte trägt den katholischen Neubau-Dom (20 × 38 m, Portal nach Süden) mit Luft zu Markt, Rathaus, Westgasse und Ringgasse; die Domgasse führt vom Portal zur Westgasse; keine Karte trägt mehr den alten Dom", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("greybox"));
            var dom = karte.GebaeudeMit("Dom")!;
            Pruefe.Gleich("dom_katholisch", dom.Katalog);
            Pruefe.Gleich("Dom", dom.Name);
            Pruefe.Wahr(dom.Art == Bausteinart.Sonderbau && dom.Grundriss is { Breite: 20, Tiefe: 38, Drehung: 0 }, $"Grundriss {dom.Grundriss}");
            var g = dom.Grundriss!.Value;
            Pruefe.Gleich((GreyboxDom.X, GreyboxDom.Z), (g.X, g.Z)); // ohne Versatz: der Punkt der Karte ist die Mitte der Fläche
            // Stelle in der Liste wie vorher (Markt, Rathaus, Dom): die Reihenfolge der Gebäude zählt für feste Abläufe des Kerns
            Pruefe.Gleich("Markt,Rathaus,Dom", string.Join(",", karte.Gebaeude.Take(3).Select(x => x.Kennung)));
            // Luft: 1 m zum Marktplatz (bis x = −12), zur Westgasse (Kante bei z = 3,5) und zur Ringgasse (Kanten bei z = −36,5 und x = −36,5)
            Pruefe.Wahr(g.X + g.HalbX <= -13 + 1e-9 && g.X - g.HalbX >= -36.5 + 1, $"x {g.X - g.HalbX} … {g.X + g.HalbX}");
            Pruefe.Wahr(g.Z + g.HalbZ <= 3.5 - 1 + 1e-9 && g.Z - g.HalbZ >= -36.5 + 1 - 1e-9, $"z {g.Z - g.HalbZ} … {g.Z + g.HalbZ}");
            foreach (var anderes in karte.Gebaeude.Where(x => x.Kennung != "Dom" && x.Grundriss is not null))
                Pruefe.Wahr(!g.Ueberlappt(anderes.Grundriss!.Value), $"der Dom überdeckt {anderes.Kennung}");
            // keine Bauzone unter dem Dom
            Pruefe.Wahr(g.Felder(2).All(f => karte.Bauzonen.All(z => !z.Enthaelt(f.X, f.Z))), "keine Bauzone unter dem Dom");
            // die Domgasse: vom Portal (Vorderkante) auf die Westgasse
            var gasse = karte.Wege.Single(w => w.Name == "Domgasse");
            Pruefe.Gleich($"{GreyboxDom.X}|2.5 {GreyboxDom.X}|6", string.Join(" ", gasse.Linie.Select(p => FormattableString.Invariant($"{p[0]}|{p[1]}"))));
            // Der alte Dom (dom.glb) steht in keiner Karte mehr; Köln hat den eigenen, Probestadt und Messstadt die Kirche (Platzhalter)
            foreach (var kennung in new[] { "greybox", "koeln", "probestadt", "messstadt" })
                Pruefe.Wahr(Stadtkarte.AusDatei(Datenpfad.Karte(kennung)).Gebaeude.All(x => x.Katalog != "dom"), kennung + ": kein alter Dom");
            // Die Kartenprüfung bleibt ohne Fehler
            var e = Oeffnen("greybox");
            Pruefe.Gleich(0, e.Befunde.Count(b => b.Schwere == Schwere.Fehler), string.Join("\n", e.Befunde.Where(b => b.Schwere == Schwere.Fehler)));
        });

        yield return ("Greybox-Dom: Blitz-Daten – beide Neubau-Dome so hoch wie der alte Dom und Stadtbau der Art Dom (Datenversion 107); der Dom der Greybox ist für das Blitzwesen der Dom", () =>
        {
            var b = Daten.Value.Blitz!;
            Pruefe.Gleich(114, Daten.Value.Version);
            foreach (var kennung in new[] { "dom_katholisch", "dom_evangelisch" })
            {
                Pruefe.Wahr(Katalog.Value.Finde(kennung) is { Art: Bausteinart.Sonderbau, Groesse: [20, 38] }, kennung + " im Katalog");
                Pruefe.Gleich(b.Hoehen["dom"], b.Hoehen[kennung], kennung + ": Höhe");
                Pruefe.Gleich(Stadtbauart.Dom, b.Stadtbau[kennung].Art);
                Pruefe.Gleich(string.Join("/", b.Stadtbau["dom"].Reparatur), string.Join("/", b.Stadtbau[kennung].Reparatur), kennung + ": Reparatur");
            }
        });

        yield return ("Umbau greybox-dom: steht in der Liste des Kartenwerkzeugs und ändert die fertige Greybox nicht mehr (zweimal anwenden = einmal)", () =>
        {
            var umbau = Umbau.Finde("greybox-dom");
            Pruefe.Wahr(umbau is GreyboxDom { Karte: "greybox" }, "Umbau greybox-dom");
            var e = Oeffnen("greybox");
            var vorher = e.ZuJson();
            umbau!.Anwenden(e, TextWriter.Null);
            Pruefe.Gleich(vorher, e.ZuJson());
        });
    }
}
