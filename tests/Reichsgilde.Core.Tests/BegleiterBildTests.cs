using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Ordnung;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using static Reichsgilde.Begleitschutzbild;

static class BegleiterBildTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Begleiter: nur beladen und nach Kennzeichen der verfügbaren Eskorte", () =>
        {
            Pruefe.Gleich(0, Anzahl("Keine", false, true, true), "keine");
            Pruefe.Gleich(1, Anzahl("Normal", false, true, true), "Knecht");
            Pruefe.Gleich(2, Anzahl("Schwer", false, true, true), "Söldner");
            Pruefe.Gleich(1, Anzahl("Schwer", true, true, true), "Kennzeichen geht vor");
            Pruefe.Gleich(0, Anzahl("Stadtwache", true, false, true), "ohne Geleitstube");
            Pruefe.Gleich(0, Anzahl("Stadtwache", false, true, true), "kein Kennzeichen");
            Pruefe.Gleich(0, Anzahl("Schwer", false, true, false), "leer");
        }),
        ("Begleiter: Halt bei Tag und Nacht, Nachtfahrt und Leistungsstufen", () =>
        {
            Pruefe.Gleich(2, Anzahl("Schwer", false, true, true, 75, false, false), "Tag am Hof");
            Pruefe.Gleich(0, Anzahl("Schwer", false, true, true, 75, true, false), "Nacht am Hof");
            Pruefe.Gleich(2, Anzahl("Schwer", false, true, true, 75, true, true), "Nachtfahrt");
            Pruefe.Gleich(1, Anzahl("Schwer", false, true, true, 50), "Niedrig");
            Pruefe.Gleich(0, Anzahl("Normal", false, true, true, fern: true), "Fern");
        }),
        ("Begleiter: fester Schlüssel, Name und Aussehen je Betrieb, Karren und Seite", () =>
        {
            FigurRezept Bild(string betrieb = "Adler", string wagen = "A", int platz = 0) =>
                Rezept(betrieb, wagen, platz, Volk.Zwerg, Dienst.Soeldner);
            var a = Bild();
            var b = Bild();
            Pruefe.Gleich(46764887, a.Nummer, "FNV");
            Pruefe.Gleich(a.Haar, b.Haar, "Haar");
            Pruefe.Gleich(a.Erbgut.SichtbarerWert("bartform"), b.Erbgut.SichtbarerWert("bartform"), "Bart");
            Pruefe.Gleich("B Y", Name(a.Nummer, new[] { "A", "B" }, new[] { "X", "Y" }), "Name");
            Pruefe.Wahr(new[] { a, Bild("Burg"), Bild(wagen: "B"), Bild(platz: 1) }.Select(r => r.Nummer).Distinct().Count() == 4, "vier Personen");
        }),
        ("Begleiter: Trachten und Hausvolk, keine Ork- oder Oger-Söldner", () =>
        {
            foreach (var volk in new[] { Volk.Mensch, Volk.Elb, Volk.Halbling, Volk.Zwerg })
                Pruefe.Gleich(volk, Rezept("A", "B", 0, volk, Dienst.Knecht).Volk, "Hausvolk");
            foreach (var volk in new[] { Volk.Ork, Volk.Oger })
                Pruefe.Gleich(Volk.Mensch, Rezept("A", "B", 0, volk, Dienst.Soeldner).Volk, "Ersatz");
            var wache = Rezept("A", "B", 0, null, Art("Geleit", true));
            Pruefe.Gleich(FigurenBaukasten.Tracht("Torwächter", false), wache.Tracht, "Stadtrot, Eisenhut, Hellebarde");
            Pruefe.Gleich(Kopfbedeckung.Eisenhut, Rezept("A", "B", 0, null, Dienst.Soeldner).Tracht.Kopf, "Söldner");
            Pruefe.Wahr(!Rezept("A", "B", 0, null, Dienst.Knecht).Tracht.Schuerze, "Gambeson frei");
        }),
        ("Begleiter: nur der eigene Eintrag im Wachplan gibt einen Namen", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard, wirtschaftsdaten: Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Haus");
            Karren Wagen(string name) => w.BetriebEroeffnen(name, Betriebsart.Giesserei, konto, startkarren: "Handkarren").Karren[0];
            var a = Wagen("A");
            var b = Wagen("B");
            var mann = new Arbeiter(1, "Geselle", 0, 50) { Name = "Konrad" };
            var plan = new[] { new Wachstand(mann, Wachort.Geleit, Wachtaetigkeit.Geleit, false, a) };
            Pruefe.Gleich("", Wachname(b, plan), "anderer Wagen");
            Pruefe.Gleich("Konrad", Wachname(a, plan), "eingeteilt");
        }),
    };
}
