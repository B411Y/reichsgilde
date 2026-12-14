using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

static class TalentbaumTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static Simulation Neu() => new(Partieeinstellungen.Standard with
    {
        Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1312,
    }, wirtschaftsdaten: Daten.Value);

    static void Kaufen(Stadtwirtschaft w, Konto k, Befehl befehl, double preis)
    {
        var vorher = k.Vermoegen;
        var ergebnis = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(ergebnis.Erfolg, ergebnis.Meldung);
        Pruefe.Ungefaehr(preis, vorher - k.Vermoegen, 1e-8);
        Pruefe.Wahr(!w.Ausfuehren(k, befehl).Erfolg, $"Doppelkauf von {befehl}");
        Pruefe.Ungefaehr(preis, vorher - k.Vermoegen, 1e-8);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Talentbaum aller zehn Stadtberufe ist in Reihenfolge der Stufen vollständig kaufbar", () =>
        {
            var w = Neu().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Test", startvermoegen: 100_000);
            var arten = Daten.Value.Betriebsarten.Where(x => x.Value.InDerStadt && x.Value.Stufe == 3)
                .OrderBy(x => x.Key).ToList();
            Pruefe.Gleich(10, arten.Count);
            foreach (var (art, daten) in arten)
            {
                var b = w.BetriebEroeffnen(daten.Name, art, k, startkarren: "");
                var baum = w.Werkstaetten.Baum(b);
                Pruefe.Gleich(3, baum.Spalten.Distinct().Count());
                Pruefe.Gleich(3, baum.Reihen);
                Pruefe.Wahr(baum.Stuecke.Any(e => e.Reihe == 3), daten.Name);
                foreach (var e in baum.Stuecke.OrderBy(e => e.Reihe))
                {
                    Pruefe.Wahr(baum.Spalten.Contains(e.Spalte) && e.Reihe is >= 1 and <= 3, e.Name);
                    if (e.Voraussetzung is { } v)
                        Pruefe.Wahr(baum.Stuecke.Single(x => x.Kennung == v).Reihe < e.Reihe, e.Name);
                    Kaufen(w, k, new EinrichtungKaufen(b.Name, e.Kennung), e.Preis);
                }
                Pruefe.Wahr(w.Werkstaetten.Baum(b).Stuecke.All(e => e.Zustand == Baumzustand.Gekauft), b.Name);
            }
        }),

        ("Talentbaum mit Baumeister zeigt den abgebuchten Preis und die persönliche Amortisation, der Wächter behält seinen Lohn", () =>
        {
            var w = Neu().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Test", startvermoegen: 10_000);
            var p = w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann).Oberhaupt;
            var b = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(b, "Geselle", 2);
            k.WohnhausStufe = 1;
            var d = w.Familien.LebensweiseDaten!;
            foreach (var id in new[] { "Ordnung", "Baumeister" })
            {
                p.Lebensweg.ErfahrungSetzen(d.Knoten(id)!.Value.Pfad, d.ErfahrungFuer(9));
                Pruefe.Wahr(w.Ausfuehren(k, new KnotenWaehlen(p.Nummer, id)).Erfolg, id);
            }
            var werkzeug = w.Werkstaetten.Baum(b).Stuecke.Single(e => e.Kennung == "Werkzeug1");
            var haus = w.Wohnen.Baum(k);
            var kammer = haus.Stuecke.Single(e => e.Kennung == "Vorratskammer");
            Pruefe.Ungefaehr(270, werkzeug.Preis, 1e-9);
            Pruefe.Ungefaehr(360, kammer.Preis, 1e-9);
            foreach (var e in new[] { werkzeug, kammer })
                Pruefe.Ungefaehr(e.Preis, e.Amortisationsjahre!.Value * e.MehrgewinnJeJahr, 1e-9);
            Pruefe.Gleich(w.Daten.Gauner!.WaechterKosten, haus.Stuecke.Single(e => e.Jaehrlich).Preis);
            Kaufen(w, k, new EinrichtungKaufen(b.Name, werkzeug.Kennung), werkzeug.Preis);
            Kaufen(w, k, new WohnhausEinrichtungKaufen(kammer.Kennung), kammer.Preis);
        }),

        ("Talentbaum übernimmt alten Besitz aus eingebetteten Daten ohne Spalten und mit Wasserhammer", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Test", startvermoegen: 20_000);
            var b = w.BetriebEroeffnen("Goldschmiede", Betriebsart.Goldschmiede, k, startkarren: "");
            foreach (var id in new[] { "Werkzeug1", "Werkzeug2", "Schleifstein", "Regale", "Loeschfass" })
                Pruefe.Wahr(w.Ausfuehren(k, new EinrichtungKaufen(b.Name, id)).Erfolg, id);
            Kaufen(w, k, new WohnhausEinrichtungKaufen("Hauswappen"), 250);
            var alt = JsonNode.Parse(Speicherung.Speichern(sim, k).Replace("\"Schleifstein\"", "\"Wasserhammer\""))!;
            var werkstatt = alt["Daten"]!["Werkstatt"]!;
            var wohnen = alt["Daten"]!["Wohnen"]!;
            werkstatt.AsObject().Remove("Spalten");
            wohnen.AsObject().Remove("Spalten");
            foreach (var e in werkstatt["Einrichtung"]!["Schmied"]!.AsArray().Concat(wohnen["Einrichtung"]!.AsArray()))
                e!.AsObject().Remove("Spalte");
            var (geladen, konto) = Speicherung.Laden(alt.ToJsonString());
            var neu = geladen.Wirtschaft!;
            var betrieb = neu.Betriebe.Single();
            Pruefe.Gleich(k.Vermoegen, konto!.Vermoegen);
            Pruefe.Ungefaehr(b.ZeitFaktor("Goldkette"), betrieb.ZeitFaktor("Goldkette"), 1e-12);
            var baum = neu.Werkstaetten.Baum(betrieb);
            Pruefe.Gleich(3, baum.Spalten.Count);
            Pruefe.Gleich(5, baum.Stuecke.Count(e => e.Zustand == Baumzustand.Gekauft));
            Pruefe.Gleich("Lager & Handel", baum.Stuecke.Single(e => e.Kennung == "Regale").Spalte);
            Pruefe.Gleich("Schutz & Personal", baum.Stuecke.Single(e => e.Kennung == "Loeschfass").Spalte);
            var wappen = neu.Wohnen.Baum(konto).Stuecke.Single(e => e.Kennung == "Hauswappen");
            Pruefe.Gleich("Ansehen", wappen.Spalte);
            Pruefe.Gleich(Baumzustand.Gekauft, wappen.Zustand);
            Pruefe.Gleich(Baumzustand.Kaufbar, baum.Stuecke.Single(e => e.Kennung == "Ladentheke").Zustand);
        }),

        ("Talentbaum über den Boten mit Speichern vor dem Ziel-Tick, gleiche Prüfsumme und getrennte Betriebe", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Test", startvermoegen: 10_000);
            var b = w.BetriebEroeffnen("Erste", Betriebsart.Giesserei, k, startkarren: "");
            var zweite = w.BetriebEroeffnen("Zweite", Betriebsart.Giesserei, k, startkarren: "");
            sim.Bote.Verzoegerung = 2;
            sim.Bote.Einreihen(k, new EinrichtungKaufen(b.Name, "Regale"));
            sim.Bote.Einreihen(k, new WohnhausEinrichtungKaufen("Hauswappen"));
            Pruefe.Gleich(2, sim.Bote.Warteschlange.Count);
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, k));
            for (var i = 0; i < 3; i++) { sim.Tick(); geladen.Tick(); }
            Pruefe.Wahr(b.HatEinrichtung("Regale") && !zweite.HatEinrichtung("Regale"), "Regale nur im ersten Betrieb");
            Pruefe.Wahr(k.WohnhausEinrichtung.Contains("Hauswappen"), "Wappen im Wohnhaus");
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen));
        }),
    };
}
