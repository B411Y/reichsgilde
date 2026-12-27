using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Kleine Fehler vom 27.12.2026: Hinweis am gesperrten „Verkaufen“ (K108) und die Rechnung der Abriss-Tafel (O55).</summary>
static class KleineFehler2712Tests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karren verkaufen: Steht der Karren am Markt, nennt der Grund den Standort statt „unterwegs“", AmMarkt),
        ("Karren verkaufen: In der Ladepause am Markt nennen Verkauf und Handelsauftrag „lädt am Markt“", Ladepause),
        ("Zeilen: Die Vorschau nennt das nötige Bargeld samt Unterhalt der Werkstatt – dieselbe Rechnung wie die Ablehnung", BarNoetig),
    };

    const string KarteJson = """
    {
      "format": 2, "kennung": "zeilentest", "stadt": "Zeilenstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [
        { "name": "Hauptstraße", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] },
        { "name": "Schräge Gasse", "klasse": "gasse", "linie": [[-100, 80], [-40, 140]] }
      ],
      "bauzonen": [
        { "kennung": "N", "art": "kern", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-90, 4], [90, 4], [90, 42], [-90, 42]] },
        { "kennung": "D", "art": "vorstadt", "flaeche": [[-97.17, 77.17], [-37.17, 137.17], [-11.72, 111.72], [-71.72, 51.72]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Simulation Neu() => new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Daten.Value);

    static void AmMarkt()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true },
            new Reichsgilde.Core.Zeit.Spielzeit(10 * 60 - Reichsgilde.Core.Zeit.Spielzeit.TagesbeginnMinute), Daten.Value);
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 4000);
        var b = w.BetriebEroeffnen("Goldschmiede", Betriebsart.Goldschmiede, k);
        if (b.Karren.Count == 0) Pruefe.Wahr(w.Ausfuehren(k, new KarrenKaufen(b.Name, w.Daten.Logistik.Karren.Keys.First())).Erfolg, "Karren gekauft");
        Pruefe.Wahr(w.Ausfuehren(k, new KarrenLosschicken(b.Name, new[] { 0 }, null)).Erfolg, "losgeschickt");
        var karren = b.Karren[0];
        Pruefe.Wahr(w.KarrenVerkaufVerboten(k, b, 0)!.Contains("ist unterwegs"), "auf der Fahrt: unterwegs");
        for (var i = 0; i < 2000 && karren.Zustand != KarrenZustand.AmMarkt; i++) sim.Tick();
        Pruefe.Gleich(KarrenZustand.AmMarkt, karren.Zustand, "am Markt angekommen");
        Pruefe.Gleich($"{karren.Name} steht am {karren.Handelsort} – verkaufen geht erst, wenn er wieder am Betrieb steht.",
            w.KarrenVerkaufVerboten(k, b, 0), "Grund am Markt");
    }

    static void Ladepause()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos },
            new Reichsgilde.Core.Zeit.Spielzeit(10 * 60 - Reichsgilde.Core.Zeit.Spielzeit.TagesbeginnMinute),
            Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler");
        var b = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
        b.Einlagern("Eisen", 40);
        var karren = b.Karren[0];
        for (var i = 0; i < 2000 && !karren.Verweilt(w.Uhr); i++) sim.Tick();
        Pruefe.Wahr(karren.Verweilt(w.Uhr), "in der Ladepause");
        Pruefe.Gleich($"{karren.Name} lädt am Markt – verkaufen geht erst, wenn er wieder am Betrieb steht.",
            w.KarrenVerkaufVerboten(k, b, 0), "Verkaufen");
        var auftrag = w.HandelsauftragVerboten(b, 0, new Dictionary<string, int> { ["Eisen"] = 1 }, new Dictionary<string, int>());
        Pruefe.Gleich($"{karren.Name} lädt am Markt – erst wenn er wieder am Betrieb steht.", auftrag, "Handelsauftrag");
    }

    static void BarNoetig()
    {
        var sim = Neu();
        var w = sim.Wirtschaft!;
        w.KarteSetzen(Stadtkarte.AusJson(KarteJson, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
        var k = w.KontoEroeffnen("Haus Ziegel", startvermoegen: 100_000);
        k.Stand = 1;
        k.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(k);
        var befehl = w.Bauen.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Kulisse)
            .SelectMany(p => Enum.GetValues<Betriebsart>().Where(w.Daten.KenntArt)
                .Select(art => new WerkstattBauen(art, 0, 0, 0) { Front = new Frontstelle(p.Parzelle.Kennung, 0) }))
            .First(x => w.Bauen.Vorschau(k, x) is { Verboten: null, Abriss: > 0 });
        var v = w.Bauen.Vorschau(k, befehl);
        Pruefe.Wahr(v.Unterhalt > 1, "die Werkstatt hat Fixkosten");
        Pruefe.Gleich(v.Kosten + v.Unterhalt, v.BarNoetig, "bar nötig");

        // Genug für Bau und Abriss, aber nicht für die Fixkosten: Der Kern lehnt ab, und die Vorschau sagt, dass Geld fehlt
        var arm = w.KontoEroeffnen("Haus Knapp", startvermoegen: v.Kosten + 1);
        arm.Stand = 1;
        arm.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(arm);
        var knapp = w.Bauen.Vorschau(arm, befehl);
        Pruefe.Wahr(knapp.Verboten is not null, "der Kern lehnt ab");
        Pruefe.Wahr(arm.Vermoegen >= knapp.Kosten, "Kosten allein wären gedeckt");
        Pruefe.Wahr(knapp.BarNoetig > arm.Vermoegen, "bar nötig über dem Vermögen");

        var haus = new WohnhausBauen(1, 0, 0, 0) { Front = befehl.Front };
        var hv = w.Bauen.Vorschau(k, haus);
        Pruefe.Gleich(hv.Kosten, hv.BarNoetig, "Wohnhaus: ohne Unterhalt");
    }
}
