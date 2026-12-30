using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

static class SchuldenSperreTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));

    static Simulation Stadt(bool selbst = false, Wirtschaftsdaten? daten = null) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = selbst },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), daten ?? Daten.Value);

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);
    static void Nein(Befehlsergebnis e, string grund) => Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains(grund), e.Meldung);
    static Dictionary<string, int> Ware(string name, int n) => new() { [name] = n };
    static readonly Dictionary<string, int> Leer = new();

    static void AusLager(string ware)
    {
        var w = Stadt().Wirtschaft!;
        var k = w.KontoEroeffnen("Haus Rose", startvermoegen: -100);
        var p = w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30).Oberhaupt;
        k.Aktionspunkte.Setzen(12);
        var b = w.BetriebEroeffnen("Siederei", Betriebsart.Siederei, k, startkarren: "");
        if (ware == "Gegengift") Pruefe.Wahr(w.Gesundheit.Erkranken(k, p, "Vergiftung"), "Vergiftung");
        if (ware == "Lehrschrift")
        {
            k.WohnhausStufe = 1;
            k.WohnhausRaumHinzufuegen("Bibliothek");
            p.TalentSetzen(Talent.Rhetorik, 1);
        }
        var ziel = w.KontoEroeffnen("Haus Dorn");
        Befehlsergebnis Nutzen() => ware switch
        {
            "Gegengift" => w.Ausfuehren(k, new GegengiftGeben(p.Nummer)),
            "Moschusduft" => w.Ausfuehren(k, new MoschusRatsherr(w.Rat.Ratsherren[0].Name)),
            "Lehrschrift" => w.Ausfuehren(k, new LehrschriftLesen(Talent.Rhetorik)),
            _ => w.Ausfuehren(k, new HetzschriftVerbreiten(ziel.Inhaber)),
        };
        Nein(Nutzen(), ware.EndsWith("schrift", StringComparison.Ordinal) ? "fehlt das Geld" : "so viel habt ihr nicht");
        b.Einlagern(ware, 1);
        Ok(Nutzen());
        Pruefe.Gleich(0, b.ImLager(ware));
        Pruefe.Gleich(-100.0, k.Vermoegen);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Deckung bei −100 und bei leerer Kasse", () =>
        {
            var k = new Konto("Haus Dorn", -100, 1400);
            Pruefe.Wahr(k.Deckt(-1) && k.Deckt(0, 30) && !k.Deckt(1, 30), "Verkauf bringt 30");
            Pruefe.Wahr(k.Deckt(10, 110) && !k.Deckt(11, 110), "Grenze beim Zukauf");
            var leer = new Konto("Haus Rose", 0, 1400);
            Pruefe.Wahr(leer.Deckt(0) && !leer.Deckt(1) && leer.Deckt(30, 30), "Nullsaldo");
        }),
        ("Karren selbst fahren: erst verkaufen, kein ungedeckter Zukauf", () =>
        {
            var sim = Stadt(selbst: true);
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Dorn", startvermoegen: -100);
            var b = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
            var verkauf = Ware("Eisen", 1);
            b.Einlagern("Eisen", 1);
            Ok(w.Ausfuehren(k, new KarrenBeladen(b.Name, 0, verkauf)));
            Ok(w.Ausfuehren(k, new KarrenLosschicken(b.Name, new[] { 0 }, null)));
            var an = b.Karren[0].Ankunft;
            Pruefe.Wahr(an < sim.Zeit.VergangeneMinuten + 180, "Fahrt zum Markt");
            while (sim.Zeit.VergangeneMinuten <= an) sim.Tick();
            var bar = w.KarrenHandelBarerloes(b.Karren[0], "Eisen", 1);
            Pruefe.Wahr(bar > 0 && bar < 100, "Schuld bleibt");
            Nein(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, verkauf, Ware("Holz", 1))), "so viel habt ihr nicht");
            Ok(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, verkauf, Leer)));
            Pruefe.Ungefaehr(-100 + bar, k.Vermoegen, 1e-8);
        }),
        ("Verwalter: reiner Verkauf geht, kein ungedeckter Kauf", () =>
        {
            var w = Stadt().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Dorn", startvermoegen: -100);
            var b = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
            b.Einlagern("Eisen", 1);
            var verkauf = Ware("Eisen", 1);
            Nein(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, verkauf, Ware("Gold", 1))), "so viel habt ihr nicht");
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, verkauf, Leer)));
        }),
        ("Verwalter: Deckt der Erlös die Schuld, fährt der Karren mit Geleit wie bisher", () =>
        {
            var w = Stadt().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Dorn", startvermoegen: -100);
            var b = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
            b.Einlagern("Silberring", 1);
            Pruefe.Wahr(w.Markt["Silberring"].Preis > 100, "Der Ring ist mehr wert als die Schuld");
            b.Karren[0].Eskorte = "Schwer";
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Ware("Silberring", 1), Leer)));
        }),
        ("SV-1 Karren: Der Erlös der Fahrt muss ihr Geleit decken, die Schuld zählt nicht mit", () =>
        {
            var w = Stadt().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Dorn", startvermoegen: -5000);
            var b = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
            b.Einlagern("Silberring", 1);
            b.Einlagern("Holz", 1);
            var karren = b.Karren[0];
            karren.Eskorte = "Schwer";
            var geleit = w.Daten.Logistik.Eskorten["Schwer"].KostenJeFahrt;
            var steuer = 1 - w.SteuersatzMarkt(k);
            Pruefe.Wahr(w.KarrenErloes(karren, "Holz", 1) * steuer < geleit && w.KarrenErloes(karren, "Silberring", 1) * steuer > geleit, "Holz bringt weniger als das Geleit, der Ring mehr");
            Nein(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Ware("Holz", 1), Leer)), "Das Geleit kostet");
            Pruefe.Gleich(1, b.ImLager("Holz"));
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Ware("Silberring", 1), Leer)));
            Pruefe.Gleich(-5000 - geleit, k.Vermoegen);
        }),
        ("Gegengift aus Lager statt Markt", () => AusLager("Gegengift")),
        ("Moschus aus Lager statt Markt", () => AusLager("Moschusduft")),
        ("Lehrschrift aus Lager statt Markt", () => AusLager("Lehrschrift")),
        ("Hetzschrift aus Lager statt Markt", () => AusLager("Hetzschrift")),
        ("Brettspiel geht, Zechen kostet Geld", () =>
        {
            var w = Stadt().Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Rose", startvermoegen: -100);
            w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30);
            k.Aktionspunkte.Setzen(12);
            var mit = w.Rat.Ratsherren[0].Kennung;
            Nein(w.Ausfuehren(k, new Aktivitaet("Zechen", mit)), "So viel Geld");
            Ok(w.Ausfuehren(k, new Aktivitaet("Brettspiel", mit)));
            Pruefe.Gleich(-100.0, k.Vermoegen);
        }),
        ("Schiff: Lagerfracht deckt Zoll, Marktkauf und teure Rückfracht gesperrt", () =>
        {
            var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten(Datenpfad.MitSchiffshandel()).Replace("\"geleitFaktor\": 3,", "\"geleitFaktor\": 6,")); // teures Geleit: mehr als ein Fass bringt
            var w = Stadt(daten: daten).Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("probestadt")));
            var k = w.KontoEroeffnen("Haus Reeder", startvermoegen: 20000);
            var b = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k, startkarren: "");
            b.Einlagern("Silberring", 2);
            Ok(w.Ausfuehren(k, new SchiffKaufen()));
            var s = w.Schiffahrt.SchiffeVon(k).Single();
            k.Schaden(k.Vermoegen + 100);
            var hin = Ware("Silberring", 2);
            // SV-1: Ein Fass Dünnbier deckt das schwere Geleit nicht, zwei Ringe decken Zoll und Geleit – auch bei großer Schuld.
            b.Einlagern("Dünnbier", 1);
            k.Schaden(4900);
            Ok(w.Ausfuehren(k, new SchiffGeleitWaehlen(s.Name, "Schwer")));
            Nein(w.Ausfuehren(k, new SchiffsauftragErteilen(s.Name, "Eisenfurt", Ware("Dünnbier", 1), Leer, b.Name)), "Zoll und Geleit kosten");
            Pruefe.Gleich(1, b.ImLager("Dünnbier"));
            Pruefe.Wahr(w.Schiffahrt.AuftragVerboten(k, s.Name, new Schiffsauftrag("Weidenmünd", hin, Leer, b.Name, false)) is null, "Zwei Ringe decken Zoll und Geleit");
            k.Umsatz(4900);
            Ok(w.Ausfuehren(k, new SchiffGeleitWaehlen(s.Name, "Keine")));
            Nein(w.Ausfuehren(k, new SchiffsauftragErteilen(s.Name, "Weidenmünd", hin, Leer)), "Hinfracht");
            Nein(w.Ausfuehren(k, new SchiffsauftragErteilen(s.Name, "Weidenmünd", hin, Ware("Gold", 30), b.Name)), "Rückfracht");
            Ok(w.Ausfuehren(k, new SchiffsauftragErteilen(s.Name, "Weidenmünd", hin, Leer, b.Name)));
            Pruefe.Gleich(0, b.ImLager("Silberring"));
            Pruefe.Ungefaehr(-100, k.Vermoegen, 1e-8);
        }),
        ("Wohnhaus gleicher Stufe ohne Abriss, höhere Stufe gesperrt", () =>
        {
            var daten = Wirtschaftsdaten.AusJson(BauenTests.OhneZeilen(Datenpfad.OhneAktionspunkte()));
            var w = Stadt(daten: daten).Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(BauenTests.KarteJson, Gebaeudekatalog.AusJson(BauenTests.KatalogJson), alteStadtplaetze: true));
            var k = w.KontoEroeffnen("Haus Stein", startvermoegen: -100);
            k.Stand = 1;
            k.WohnhausStufe = 1;
            w.Bauen.StartwohnhausSetzen(k, new Grundriss(36, 9, 8, 10, 2));
            w.Wohnen.HauswertAktualisieren(k);
            Nein(w.Ausfuehren(k, new WohnhausBauen(2, -24, 9, 2)), "es fehlen");
            Ok(w.Ausfuehren(k, new WohnhausBauen(1, -24, 9, 2)));
            Pruefe.Gleich(-100.0, k.Vermoegen);
        }),
    };
}
