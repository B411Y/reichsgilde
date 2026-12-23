using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Befunde der Prüfung der Wirtschaft (22.12.2026): Startkarren ohne Erlös, Lohn beim Entlassen, Abfragen ändern keine Marktpreise, Ladung beim
/// Umschalten auf „automatisch“, dazu die kleineren Befunde (Lohnstufe im Mittel, Gewinn je Stück, Standesgebühr, Rücklage, Unfall, Barde, Erfahrung).
/// </summary>
static class WirtschaftsBefundeTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static long Um(int stunde, int minute = 0) => stunde * 60 + minute - Spielzeit.TagesbeginnMinute;

    static (Simulation Sim, Stadtwirtschaft W, Konto K) Stadt(double geld = 20_000, long ab = 0, Wirtschaftsdaten? daten = null)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, new Spielzeit(ab), daten ?? Daten.Value);
        var w = sim.Wirtschaft!;
        return (sim, w, w.KontoEroeffnen("Haus Lind", startvermoegen: geld));
    }

    static void Bis(Simulation sim, int stunde, int minute = 0)
    {
        while (sim.Zeit.UhrzeitInMinuten != stunde * 60 + minute) sim.Tick();
    }

    static void Jahr(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    static Befehlsergebnis Ok(Stadtwirtschaft w, Konto k, Befehl befehl)
    {
        var e = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(e.Erfolg, $"{befehl.GetType().Name}: {e.Meldung}");
        return e;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        // ── Startkarren ─────────────────────────────────────────────────────
        ("Befunde Wirtschaft: Pachten, Startkarren verkaufen, kündigen – zehn Runden bringen kein Geld", () =>
        {
            var (_, w, k) = Stadt(5_000);
            k.Stand = w.Daten.Staende.Count - 1;
            w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k);
            var pacht = w.FreieLiegenschaften.First(l => l.IstPacht && w.LiegenschaftErwerbVerboten(k, l.Name) is null).Name;
            var vorher = k.Vermoegen;
            for (var i = 0; i < 10; i++)
            {
                Ok(w, k, new LiegenschaftErwerben(pacht));
                Ok(w, k, new KarrenVerkaufen(pacht, 0));
                Ok(w, k, new BetriebVerkaufen(pacht));
            }
            Pruefe.Wahr(k.Vermoegen <= vorher + 1e-9, $"vorher {vorher}, nachher {k.Vermoegen}");
        }),

        ("Befunde Wirtschaft: Der Startkarren bringt keinen Erlös, ein gekaufter den halben Preis – auch nach dem Laden; ohne Merkmal (alter Spielstand) wie bisher", () =>
        {
            var (sim, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
            Ok(w, k, new KarrenKaufen(b.Name, "Pferdekarren"));
            var json = Speicherung.Speichern(sim, k);
            var kopie = Speicherung.Laden(json).Simulation.Wirtschaft!;
            foreach (var x in new[] { w, kopie })
            {
                var karren = x.Betriebe.Single().Karren;
                Pruefe.Ungefaehr(0, x.KarrenErloes(karren[0]), 1e-12);
                Pruefe.Ungefaehr(200, x.KarrenErloes(karren[1]), 1e-12);
            }
            var knoten = JsonNode.Parse(json)!;
            foreach (var karren in knoten["Wirtschaft"]!["Betriebe"]![0]!["Karren"]!.AsArray()) karren!.AsObject().Remove("Startkarren");
            var alt = Speicherung.Laden(knoten.ToJsonString()).Simulation.Wirtschaft!;
            Pruefe.Ungefaehr(200, alt.KarrenErloes(alt.Betriebe.Single().Karren[0]), 1e-12);

            var vorher = k.Vermoegen;
            Ok(w, k, new KarrenVerkaufen(b.Name, 0));
            Pruefe.Ungefaehr(vorher, k.Vermoegen, 1e-12);
            Pruefe.Ungefaehr(0, k.Laufend.Verkaeufe, 1e-12);
        }),

        ("Befunde Wirtschaft: Eine KI in Not gibt den Startkarren nicht umsonst her, wenn der gekaufte gerade unterwegs ist", () =>
        {
            var (sim, w, k) = Stadt(-3_000);
            var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
            grube.KarrenHinzufuegen("Großer Pferdekarren");
            Jahr(sim);
            Pruefe.Wahr(k.Schuldenjahre > 0, "gemahnt");
            var gross = grube.Karren[1];
            gross.Wiederherstellen(gross.Sichern() with { Zustand = KarrenZustand.ZumMarkt, Ankunft = sim.Zeit.VergangeneMinuten + 100_000 });
            w.KiAnmelden(k, new KiProfil(Reserve: 1e9));
            for (var i = 0; i < 3 * 60; i++) sim.Tick();
            Pruefe.Gleich(2, grube.Karren.Count);
        }),

        // ── Lohn beim Entlassen ─────────────────────────────────────────────
        ("Befunde Wirtschaft: Entlassen kostet den Lohn anteilig bis jetzt, über beide Befehle und so viel wie beim Betriebsverkauf", () =>
        {
            var (sim, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
            w.BetriebEroeffnen("Zweite", Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(b, "Geselle", 2);
            Ok(w, k, new LohnstufeSetzen(b.Name, Lohnstufe.Gut));
            Bis(sim, 14);
            var einer = w.Daten.Lohn("Geselle", b.Art) * 1.25 * sim.Zeit.TagesFortschritt;
            Pruefe.Ungefaehr(2 * einer + b.Unterhalt * sim.Zeit.TagesFortschritt, w.VerkaufVorschau(b).Abrechnung, 1e-6);
            var bar = k.Vermoegen;
            var e = Ok(w, k, new ArbeiterEntlassen(b.Name, b.Arbeiter[0].Nummer));
            Pruefe.Wahr(e.Meldung.Contains("Lohn bis heute"), e.Meldung);
            Pruefe.Ungefaehr(einer, b.Laufend.Personal, 1e-6);
            Ok(w, k, new PersonalSetzen(b.Name, "Geselle", 0));
            Pruefe.Ungefaehr(2 * einer, b.Laufend.Personal, 1e-6);
            Pruefe.Ungefaehr(bar - 2 * einer, k.Vermoegen, 1e-6);
            Jahr(sim);
            Pruefe.Ungefaehr(2 * einer, b.Vorjahr!.Personal, 1e-6); // am Jahresende nicht noch einmal
        }),

        ("Befunde Wirtschaft: Wächter und Hauswächter kosten beim Entlassen ihren Lohn anteilig; zum Jahresbeginn nichts, abgelehnte Befehle nichts", () =>
        {
            var (sim, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
            var kosten = w.Daten.Gauner!.WaechterKosten;
            Ok(w, k, new WaechterSetzen(b.Name, true));
            Ok(w, k, new WaechterSetzen(b.Name, false));
            Pruefe.Ungefaehr(0, b.Laufend.Personal, 1e-12); // 04:00 am ersten Tag des Jahres
            Ok(w, k, new WaechterSetzen(b.Name, true));
            Ok(w, k, new HauswaechterSetzen(true));
            Bis(sim, 22, 30);
            var anteil = sim.Zeit.TagesFortschritt;
            var haus = k.Laufend.Personal;
            Ok(w, k, new WaechterSetzen(b.Name, false));
            Pruefe.Ungefaehr(kosten * anteil, b.Laufend.Personal, 1e-9);
            Ok(w, k, new HauswaechterSetzen(false));
            Pruefe.Ungefaehr(haus + 2 * kosten * anteil, k.Laufend.Personal, 1e-9);
            Ok(w, k, new WaechterSetzen(b.Name, false)); // schon entlassen: keine zweite Zahlung
            Pruefe.Wahr(!w.Ausfuehren(k, new ArbeiterEntlassen(b.Name, 99)).Erfolg, "unbekannter Arbeiter");
            Pruefe.Ungefaehr(haus + 2 * kosten * anteil, k.Laufend.Personal, 1e-9);
        }),

        ("Befunde Wirtschaft: Beim Betriebsverkauf zählt die Lohnstufe im Mittel der Arbeitszeit, nicht die des Augenblicks", () =>
        {
            var (sim, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(b, "Geselle", 2);
            Ok(w, k, new LohnstufeSetzen(b.Name, Lohnstufe.Gut));
            Bis(sim, 21);
            var vorher = w.VerkaufVorschau(b).Abrechnung;
            Ok(w, k, new LohnstufeSetzen(b.Name, Lohnstufe.Knapp));
            Pruefe.Ungefaehr(vorher, w.VerkaufVorschau(b).Abrechnung, 1e-6);
        }),

        // ── Lagen ───────────────────────────────────────────────────────────
        ("Befunde Wirtschaft: Die Abfrage des Ertragsfaktors ändert keinen Marktpreis, auch nicht mitten im Jahreswechsel", () =>
        {
            var (sim, w, _) = Stadt();
            var gewechselt = 0;
            sim.JahrBeendet += _ =>
            {
                var vorher = w.Markt.Staende.Select(s => s.Preis).ToList();
                gewechselt += w.Markt.Staende.Count(s => Math.Abs(s.Lagefaktor - w.Lagen.Faktor(s.Ware)) > 1e-9);
                w.Lagen.Ertragsfaktor(Betriebsart.Mine);
                Pruefe.Wahr(vorher.SequenceEqual(w.Markt.Staende.Select(s => s.Preis)), $"Jahr {sim.Zeit.Jahr}: Die Abfrage hat Preise geändert");
            };
            for (var i = 0; i < 12; i++)
            {
                Jahr(sim);
                Pruefe.Wahr(w.Markt.Staende.All(s => s.Lagefaktor == w.Lagen.Faktor(s.Ware)), "nach dem Jahreswechsel gelten die neuen Lagen");
                foreach (var q in w.Lagen.Quellen.Where(q => q.Betrieb is not null))
                    Pruefe.Ungefaehr(q.Ertragsfaktor, w.Lagen.Ertragsfaktor(q.Betrieb!.Value), 1e-12);
            }
            Pruefe.Wahr(gewechselt > 0, "in zwölf Jahren hat eine Lage gewechselt");
        }),

        // ── Karren ──────────────────────────────────────────────────────────
        ("Befunde Wirtschaft: Beladener Karren daheim – beim Umschalten auf „automatisch“ geht keine Ware verloren", () =>
        {
            var (sim, w, k) = Stadt(ab: Um(10));
            w.KarrenAutomatisch = false;
            var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
            grube.Einlagern("Eisen", 40);
            Ok(w, k, new KarrenBeladen(grube.Name, 0, new Dictionary<string, int> { ["Eisen"] = 10 }));
            grube.Einlagern("Eisen", 10);
            w.KarrenAutomatisch = true;
            sim.Tick();
            var karren = grube.Karren[0];
            Pruefe.Wahr(karren.Unterwegs, "losgefahren");
            Pruefe.Gleich(50, grube.ImLager("Eisen") + karren.Ladung.GetValueOrDefault("Eisen"));
            Pruefe.Wahr(karren.Ladung.Values.Sum() <= karren.Daten.Gesamtkapazitaet, "nicht überladen");
        }),

        // ── Übrige ──────────────────────────────────────────────────────────
        ("Befunde Wirtschaft: Gewinn je Stück rechnet Ladentheke und „Sparsam“ ein wie die Abrechnung", () =>
        {
            var (_, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Goldschmiede", Betriebsart.Goldschmiede, k, startkarren: "");
            w.Einstellen(b, "Vorarbeiter", 1);
            var ohne = Kalkulation.GewinnJeStueck(w, b, b.Produkt);
            b.EigenschaftSetzen(b.Arbeiter[0], "Sparsam");
            Ok(w, k, new EinrichtungKaufen(b.Name, "Regale"));
            Ok(w, k, new EinrichtungKaufen(b.Name, "Ladentheke"));
            Pruefe.Wahr(b.PreisFaktor > 1 && b.RohstoffFaktor < 1, "beide wirken");
            var mit = Kalkulation.GewinnJeStueck(w, b, b.Produkt);
            Pruefe.Ungefaehr(ohne.Preis * b.PreisFaktor, mit.Preis, 1e-9);
            Pruefe.Ungefaehr(ohne.Zutaten * b.RohstoffFaktor, mit.Zutaten, 1e-9);
            Pruefe.Ungefaehr(ohne.Steuer * b.PreisFaktor, mit.Steuer, 1e-9);
        }),

        ("Befunde Wirtschaft: Der nächste Stand braucht die Gebühr in bar – sonst abgelehnt statt Bargeld im Minus", () =>
        {
            var (_, w, k) = Stadt(12_000);
            var b = w.BetriebEroeffnen("Wechselstube", Betriebsart.Wechselstube, k, startkarren: "");
            k.WohnhausStufe = 3;
            Ok(w, k, new KasseEinlegen(b.Name, 11_500));
            Pruefe.Wahr(k.Reinvermoegen >= w.NaechsterStand(k)!.Schwelle && k.Vermoegen < w.NaechsterStand(k)!.Gebuehr, "Vermögen reicht, Bargeld nicht");
            var e = w.Ausfuehren(k, new StandErwerben());
            Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains("Gebühr"), e.Meldung);
            Pruefe.Ungefaehr(500, k.Vermoegen, 1e-9);
            Pruefe.Gleich(0, k.Stand);
            Ok(w, k, new KasseAbheben(b.Name, 500)); // genau die Gebühr in bar genügt
            Ok(w, k, new StandErwerben());
            Pruefe.Ungefaehr(0, k.Vermoegen, 1e-9);
        }),

        ("Befunde Wirtschaft: Die Rücklage für den Haushalt rechnet die Vorratskammer ein wie die Zahlung", () =>
        {
            var (_, w, k) = Stadt();
            w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann);
            k.WohnhausStufe = 1;
            Ok(w, k, new WohnhausEinrichtungKaufen("Vorratskammer"));
            var offen = w.OffeneJahreskosten(k);
            var vorher = k.Vermoegen;
            w.Familien.UnterhaltZahlen();
            w.Wohnen.UnterhaltZahlen();
            Pruefe.Ungefaehr(vorher - k.Vermoegen, offen, 1e-9);
        }),

        ("Befunde Wirtschaft: Ein Unfall in der letzten Stunde des Jahres kostet nicht das ganze nächste Jahr", () =>
        {
            var j = JsonNode.Parse(Datenpfad.OhneAktionspunkte())!;
            j["werkstatt"]!["unfall"]!["gefahr"]!["Wirt"] = 1.0;
            var (sim, w, k) = Stadt(1_000_000, daten: Wirtschaftsdaten.AusJson(j.ToJsonString()));
            var b = w.BetriebEroeffnen("Wirtshaus", Betriebsart.Wirtshaus, k, startkarren: "");
            var unfaelle = 0;
            for (var jahr = 0; jahr < 60 && unfaelle == 0; jahr++)
            {
                w.Einstellen(b, "Geselle", b.Plaetze - 1);
                w.Einstellen(b, "Vorarbeiter", 1);
                b.EigenschaftSetzen(b.Arbeiter.First(a => a.Arbeitskraft == "Vorarbeiter"), "Fruehaufsteher");
                Pruefe.Wahr(b.IstArbeitszeit(22 * 60), "arbeitet bis 23 Uhr");
                Bis(sim, 22, 59);
                foreach (var a in b.Arbeiter) a.AusfallBis = null;
                b.UnfallLauneBis = null;
                sim.Tick();
                if (b.UnfallLauneBis is null) continue;
                unfaelle++;
                Pruefe.Wahr(b.Arbeiter.All(a => !a.FaelltAus(sim.Zeit.VergangeneMinuten)), "im neuen Jahr arbeiten alle wieder");
            }
            Pruefe.Wahr(unfaelle > 0, "ein Unfall in der letzten Stunde");
        }),

        ("Befunde Wirtschaft: Nach Schankschluss kommt kein Barde mehr in die Schänke; das Gasthaus bucht ihn noch für den Stammtisch", () =>
        {
            var (sim, w, k) = Stadt();
            var s = w.BetriebEroeffnen("Schänke", Betriebsart.Schaenke, k, startkarren: "");
            var andere = w.BetriebEroeffnen("Schänke zwei", Betriebsart.Schaenke, k, startkarren: "");
            var g = w.BetriebEroeffnen("Gasthaus", Betriebsart.Gasthaus, k, startkarren: "");
            Bis(sim, 21, 59);
            Ok(w, k, new BardeEinladen(andere.Name));
            sim.Tick();
            var vorher = k.Vermoegen;
            var e = w.Ausfuehren(k, new BardeEinladen(s.Name));
            Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains("22 Uhr"), e.Meldung);
            Pruefe.Ungefaehr(vorher, k.Vermoegen, 1e-9);
            Pruefe.Wahr(!w.Gastwirtschaft.BardeGebucht(s), "nicht gebucht");
            Ok(w, k, new BardeEinladen(g.Name));
        }),

        ("Befunde Wirtschaft: Umland mit zwei Rohstoffen – keine Erfahrung, wenn beide Lager voll sind; mit einem freien Lager schon", () =>
        {
            foreach (var (anteil, silberVoll, lernt) in new[] { (0.5, true, false), (0.5, false, true), (0.0, false, false) })
            {
                var (sim, w, k) = Stadt();
                var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k, startkarren: "");
                w.Einstellen(grube, "Knecht", 1);
                grube.Silberanteil = anteil;
                grube.Einlagern("Eisen", grube.LagerKapazitaetJeWare);
                if (silberVoll) grube.Einlagern("Silber", grube.LagerKapazitaetJeWare);
                Bis(sim, 16);
                var vorher = grube.Arbeiter[0].Erfahrung;
                Bis(sim, 18);
                Pruefe.Gleich(lernt, grube.Arbeiter[0].Erfahrung > vorher, $"Anteil {anteil}, Silber voll {silberVoll}");
            }
        }),
    };
}
