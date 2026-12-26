using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

static class GeleitvorschauTests
{
    static (Stadtwirtschaft W, Betrieb Grube) Aufbau(int stunde = 10)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { StartStatut = Fronstatut.FreieStadt, KarrenSelbstFahren = true, Siegbedingung = Siegbedingung.Endlos },
            new Spielzeit(stunde * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft())));
        var w = sim.Wirtschaft!;
        var haus = w.KontoEroeffnen("Berg", startvermoegen: 10000);
        var b = w.BetriebEroeffnen("Grube", Betriebsart.Mine, haus);
        b.Einlagern("Eisen", 20);
        var e = w.Ausfuehren(haus, new KarrenBeladen(b.Name, 0, new Dictionary<string, int> { ["Eisen"] = 7 }));
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        return (w, b);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Geleitvorschau: Tagesphase, Wachturm und tatsächliche Teilladung wie beim Wurf", () =>
        {
            foreach (var stunde in new[] { 10, 21 })
            {
                var (w, b) = Aufbau(stunde);
                var turm = w.BetriebEroeffnen("Turm", Betriebsart.Wachturm, b.Konto, startkarren: "");
                w.Einstellen(turm, "Altknecht", 2);
                var l = w.Daten.Logistik;
                var ladung = Geleitladung.Betriebsfahrt(w, b.Karren[0]);
                var v = Geleitvorschau.Lesen(w, b.Konto, ladung);
                Pruefe.Wahr(v.Landstrasse < 1, "Wachturm besetzt");
                Pruefe.Gleich(stunde == 21, v.Nacht);
                foreach (var (name, e) in l.Eskorten.Where(x => w.Wache.EskorteVerfuegbar(x.Key)))
                {
                    var (kosten, risiko, verlust) = v.Rechnen(l, e);
                    var schutz = Geleitrechnung.Schutz(e.Schutz, w.Familien.KarrenSchutz(b.Konto));
                    var erfolg = l.Banden.Sum(x => x.Gewicht * Geleitrechnung.Erfolgschance(x.Staerke, schutz,
                        w.Wache.UeberfallFaktor(e), w.Familien.Lebenswirkung(b.Konto).UeberfallFaktor, true)) / l.Banden.Sum(x => x.Gewicht);
                    Pruefe.Gleich(Geleitrechnung.Angriffschance(l.Ueberfall, w.Wache.Landstrassenfaktor, stunde == 21) * erfolg, risiko);
                    Pruefe.Gleich(risiko * (7 * w.Markt["Eisen"].Preis), verlust);
                    Pruefe.Gleich(e.KostenJeFahrt, kosten);
                    Pruefe.Wahr(v.Zeile(l, name, "Gulden").Text.Contains("Verlust"), name);
                }
            }
        });

        yield return ("Geleitvorschau: Stadtfahrt bezahlt nur Lohn, Leerfahrt nichts, gemischte Auswahl", () =>
        {
            var (w, b) = Aufbau();
            var k = b.Karren[0];
            var l = w.Daten.Logistik;
            var e = l.Eskorten["Normal"];
            var leer = w.BetriebEroeffnen("Werk", Betriebsart.Giesserei, b.Konto).Karren[0];
            var ladung = Geleitladung.Betriebsfahrt(w, leer);
            var v = Geleitvorschau.Lesen(w, b.Konto, ladung);
            Pruefe.Gleich((0d, 0d, 0d), v.Rechnen(l, e));
            var stadt = v with { Ladung = ladung.Dazu(w, k, false) };
            Pruefe.Gleich((e.KostenJeFahrt, 0d, 0d), stadt.Rechnen(l, e));
            Pruefe.Wahr(stadt.Hinweis().Contains("In der Stadt gibt es keine Überfälle.") && !stadt.Hinweis().Contains("Nachts"), "Stadthinweis");
            Pruefe.Gleich("", stadt.Gegenmittel(e));
            var beide = v with { Ladung = stadt.Ladung.Dazu(w, k, true) };
            var (kosten, risiko, verlust) = beide.Rechnen(l, e);
            Pruefe.Gleich(2 * e.KostenJeFahrt, kosten);
            Pruefe.Gleich(risiko * (7 * w.Markt["Eisen"].Preis), verlust);
        });

        yield return ("Geleitvorschau: Geleitstube sperrt und öffnet die Stadtwache, Hinweise wechseln", () =>
        {
            var (w, b) = Aufbau();
            var ladung = Geleitladung.Betriebsfahrt(w, b.Karren[0]);
            var vorher = Geleitvorschau.Lesen(w, b.Konto, ladung);
            Pruefe.Wahr(!vorher.Stadtwache && vorher.Hinweis().Contains("Kein Haus stellt eine Geleitstube."), "gesperrt");
            var stube = w.BetriebEroeffnen("Wache", Betriebsart.Wachhaus, b.Konto, startkarren: "");
            w.Einstellen(stube, "Geselle", 4);
            var nachher = Geleitvorschau.Lesen(w, b.Konto, ladung);
            Pruefe.Wahr(nachher.Stadtwache && !nachher.Hinweis().Contains("Geleitstube"), "offen");
            Pruefe.Wahr(nachher.Hinweis().Contains("Nachts doppeltes Risiko.") && nachher.Hinweis().Contains("Risiko durch Wegelagerer"), "Umland");
        });

        yield return ("Geleitvorschau: Geleitmann und Kettenhemden nur mit Stadtwache, Schutzdeckel und Lebensweise", () =>
        {
            var (w, _) = Aufbau();
            var l = w.Daten.Logistik;
            var v = new Geleitvorschau(new(1, 1, 100, true), true, 0.8, 0.12, 0.05, 0.7, true, 0.68, true, true);
            var wache = l.Eskorten["Stadtwache"];
            var mittel = v.Gegenmittel(wache);
            Pruefe.Wahr(mittel.StartsWith("Geleit, "), mittel);
            foreach (var wort in new[] { "Wachturm", "Talent Kampf", "Geleitmann", "Kettenhemden", "Bewaffnete Knechte", "Wegekundig" })
                Pruefe.Wahr(mittel.Contains(wort), wort);
            var schwer = v.Gegenmittel(l.Eskorten["Schwer"]);
            Pruefe.Wahr(!schwer.Contains("Geleitmann") && !schwer.Contains("Kettenhemden") && !schwer.Contains("Knechte"), schwer);
            var erfolg = l.Banden.Sum(x => x.Gewicht * Math.Min(1, x.Staerke * (1 - 0.95) * 0.68 * 0.7)) / l.Banden.Sum(x => x.Gewicht);
            Pruefe.Gleich(l.Ueberfall.ChanceTag * 0.8 * l.Ueberfall.FaktorNacht * erfolg, v.Rechnen(l, wache).Risiko);
        });
    }
}
