using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Tests zu den Befunden der API-Prüfung an den KI-Häusern (22.12.2026): Lohngrenze über mehrere Betriebe, Lehrgeld nur mit Bauplatz,
/// Feindschaft nur bei Taten gegen das eigene Haus, kein Kauf und Verkauf in der Stunde des Jahreswechsels,
/// keine Einstellung nach Feierabend oder im Umbau (Nutzer 23.12.2026).
/// </summary>
static class KiApiBefundeTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));
    static readonly Lazy<Wirtschaftsdaten> OhneZeilen = new(() => Wirtschaftsdaten.AusJson(BauenTests.OhneZeilen(Datenpfad.OhneAktionspunkte())));

    static Simulation NeueSimulation(Wirtschaftsdaten? daten = null) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten ?? Daten.Value);

    static void Jahr(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    static void Ticks(Simulation sim, int minuten)
    {
        for (var i = 0; i < minuten; i++) sim.Tick();
    }

    /// <summary>Bis 22:30 Uhr dieses Jahres – danach überlegt die KI nur noch zum Jahreswechsel.</summary>
    static void BisZurLetztenStunde(Simulation sim)
    {
        while (sim.Zeit.MinuteImTag != Spielzeit.MinutenProTag - 30) sim.Tick();
    }

    /// <summary>Bis zu dieser Uhrzeit (kommt sie heute noch).</summary>
    static void BisUhr(Simulation sim, int stunde, int minute)
    {
        while (sim.Zeit.UhrzeitInMinuten != stunde * 60 + minute) sim.Tick();
    }

    /// <summary>Eine Straße (z = 0) mit Bauzonen auf beiden Seiten. Als Gasse hat sie keinen Platz für Werkstätten (sie brauchen eine Karrenstraße).</summary>
    static string Karte(bool karrenstrasse) => """
    {
      "format": 2, "kennung": "kibefunde", "stadt": "Frontstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Hauptstraße", "klasse": "KLASSE", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [
        { "kennung": "N", "art": "kern", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-90, 4], [90, 4], [90, 42], [-90, 42]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """.Replace("KLASSE", karrenstrasse ? "haupt" : "gasse");

    /// <summary>
    /// Ein Patrizier mit genau einem Handwerk in einer Stadt ohne freie Liegenschaften, dessen bestes Angebot der Neubau in einem fremden Handwerk ist
    /// (das eigene Handwerk wird so gewählt, dass es passt).
    /// </summary>
    static (Simulation Sim, Stadtwirtschaft W, KiRivale Ki) FremdesHandwerkLockt(Wirtschaftsdaten daten, bool karrenstrasse)
    {
        foreach (var beruf in daten.Berufe.Keys.OrderBy(b => b, StringComparer.Ordinal))
        {
            var sim = NeueSimulation(daten);
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(Karte(karrenstrasse), Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
            var stadt = w.KontoEroeffnen("Haus Stadt");
            foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, stadt, "");
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 25_000);
            k.Stand = 2;
            k.BerufLernen(beruf);
            var ki = w.KiAnmelden(k);
            if (ki.Expansionskandidaten().FirstOrDefault() is { Angebot.Neubau: true, Neu: true }) return (sim, w, ki);
        }
        throw new Exception("Bei keinem Handwerk lockt der Neubau in einem fremden.");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Befund: Die halbe Reserve hält auch, wenn die KI mehrere Betriebe besetzt – schon geschuldete Löhne zählen mit", () =>
        {
            var w = NeueSimulation().Wirtschaft!;
            var kosten = w.Daten.Lohn("Lehrling", Betriebsart.Giesserei) + w.Personal.Handgeld("Lehrling");
            var profil = KiProfil.Standard;
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: profil.Reserve / 2 + 2.05 * kosten); // reicht für zwei Lehrlinge
            w.BetriebEroeffnen("Gießerei Nord", Betriebsart.Giesserei, k);
            w.BetriebEroeffnen("Gießerei Süd", Betriebsart.Giesserei, k);
            var ki = w.KiAnmelden(k, profil);
            for (var stunde = 0; stunde < 3; stunde++)
            {
                Pruefe.Gleich(2, ki.Betriebe.Sum(b => b.Belegt), $"Stunde {stunde}");
                var rest = k.Vermoegen - ki.Betriebe.Sum(b => b.Lohnkosten);
                Pruefe.Wahr(rest >= profil.Reserve / 2, $"Nach den Löhnen bleiben {rest:0} Gulden");
                ki.Stunde();
            }
        }),

        ("KI-Befund: Ohne Bauplatz erlernt die KI kein fremdes Handwerk – das Lehrgeld bleibt in der Kasse", () =>
        {
            foreach (var daten in new[] { Daten.Value, OhneZeilen.Value })
            {
                var (sim, w, ki) = FremdesHandwerkLockt(daten, karrenstrasse: false);
                Pruefe.Gleich(ReferenceEquals(daten, Daten.Value), w.Bauen.ZeilenAktiv);
                Jahr(sim);
                Pruefe.Gleich(1, ki.Konto.Berufe.Count, string.Join(" | ", ki.Entscheidungen));
                Pruefe.Wahr(!w.Bauen.Grundstuecke.Any(g => g.Besitzer == ki.Konto && g.Art == Grundstuecksart.Werkstatt), "keine Baustelle");
            }
        }),

        ("KI-Befund: Die Platzsuche vor dem Erlernen findet dieselben Stellen wie die beim Bauen – auch mit knappem Geld für den Abriss", () =>
        {
            foreach (var daten in new[] { Daten.Value, OhneZeilen.Value })
            {
                var w = NeueSimulation(daten).Wirtschaft!;
                w.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 100_000);
                k.Stand = 2;
                k.BerufLernen("Schmied");
                var ki = w.KiAnmelden(k, new KiProfil(MaxBetriebe: 0));
                var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
                var anzahl = new List<int>();
                foreach (var spielraum in new[] { 0.0, 1_000, 50_000 })
                {
                    var mit = ki.KiBauorte(vorlage, spielraum);
                    Pruefe.Wahr(mit.SequenceEqual(ki.BauplaetzeOhneHandwerk(vorlage, spielraum)), $"Spielraum {spielraum:0}: dieselben Stellen");
                    anzahl.Add(mit.Count);
                }
                Pruefe.Wahr(anzahl[2] > 0, "es gibt Stellen");
                if (w.Bauen.ZeilenAktiv) Pruefe.Wahr(anzahl[0] < anzahl[2], "das Abriss-Geld zählt");
                // Ein fremdes Handwerk: KiBauorte bleibt leer, die Suche davor nicht.
                var fremd = new WerkstattBauen(Betriebsart.Tischlerei, 0, 0, 0);
                Pruefe.Gleich(0, ki.KiBauorte(fremd, 50_000).Count);
                Pruefe.Wahr(ki.BauplaetzeOhneHandwerk(fremd, 50_000).Any(), "Platz für die Tischlerei");
            }
        }),

        ("KI-Befund: Mit Bauplatz erlernt die KI das fremde Handwerk und baut noch in derselben Stunde", () =>
        {
            foreach (var daten in new[] { Daten.Value, OhneZeilen.Value })
            {
                var (sim, w, ki) = FremdesHandwerkLockt(daten, karrenstrasse: true);
                for (var i = 0; i < Spielzeit.MinutenProTag - 60 && ki.Konto.Berufe.Count == 1; i++) sim.Tick();
                Pruefe.Gleich(2, ki.Konto.Berufe.Count, string.Join(" | ", ki.Entscheidungen));
                Pruefe.Gleich(1, w.Bauen.Grundstuecke.Count(g => g.Besitzer == ki.Konto && g.Art == Grundstuecksart.Werkstatt), "Baustelle");
            }
        }),

        ("KI-Befund: Eine Tat gegen einen Betrieb oder ein Haus mit ähnlichem Namen macht niemanden zum Feind", () =>
        {
            // Der Vorsichtige bleibt beim Amtsinhaber, außer der hat dem Haus geschadet.
            string? Stimme(Vergehen art, string betroffener)
            {
                var w = NeueSimulation().Wirtschaft!;
                var k = w.KontoEroeffnen("Haus Eisen", startvermoegen: 20_000);
                w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k);
                var arm = w.KontoEroeffnen("Haus Arm", startvermoegen: 2_000);
                var taeter = w.KontoEroeffnen("Haus Feind", startvermoegen: 5_000);
                var opfer = w.KontoEroeffnen("Haus Eisenbart", startvermoegen: 5_000);
                w.BetriebEroeffnen("Gießerei an der Ostgasse II", Betriebsart.Giesserei, opfer);
                var ki = w.KiAnmelden(k, Partieaufbau.ProfilFuer(KiCharakter.Vorsichtig));
                w.Justiz.BeweisGeben(k, w.Justiz.TatMelden(taeter, art, betroffener, 300)!);
                return ki.Wahlstimme(taeter, new Konto?[] { arm, taeter })?.Inhaber;
            }
            foreach (var (art, fremd) in new[]
                     {
                         (Vergehen.Sabotage, "Gießerei an der Ostgasse II"), (Vergehen.Erpressung, "Haus Eisenbart"),
                         (Vergehen.Diebstahl, "Wohnhaus von Haus Eisenbart"), (Vergehen.Intrige, "Ratsherr Kunz gegen Haus Eisenbart"),
                     })
                Pruefe.Gleich("Haus Feind", Stimme(art, fremd), $"{fremd}: nicht das eigene Haus");
            foreach (var (art, eigen) in new[]
                     {
                         (Vergehen.Sabotage, "Gießerei an der Ostgasse"), (Vergehen.Erpressung, "Haus Eisen"),
                         (Vergehen.Diebstahl, "Wohnhaus von Haus Eisen"), (Vergehen.Intrige, "Ratsherr Kunz gegen Haus Eisen"),
                     })
                Pruefe.Gleich("Haus Arm", Stimme(art, eigen), $"{eigen}: das eigene Haus");
        }),

        ("KI-Befund: Zum Jahreswechsel verkauft die KI keinen Betrieb – seine Löhne und der Unterhalt des Jahres werden erst abgerechnet", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 50_000);
            var nord = w.BetriebEroeffnen("Gießerei Nord", Betriebsart.Giesserei, k, "");
            w.Einstellen(nord, "Geselle", 1);
            var ki = w.KiAnmelden(k, new KiProfil(Reserve: 1e9)); // stellt niemanden ein, kauft und baut nichts
            Jahr(sim);
            Jahr(sim);
            Pruefe.Gleich(2, ki.Verlustjahre(nord)); // als letzter Betrieb bleibt er – bis ein zweiter dazukommt
            BisZurLetztenStunde(sim);
            w.BetriebEroeffnen("Gießerei Süd", Betriebsart.Giesserei, k, "");
            var kosten = w.OffeneKosten(nord);
            var laufend = nord.Laufend;
            Jahr(sim);
            Pruefe.Wahr(w.Betriebe.Contains(nord), "zum Jahreswechsel noch nicht verkauft");
            Pruefe.Wahr(kosten > 0 && -laufend.Gewinn >= kosten - 1e-6, $"abgerechnet {-laufend.Gewinn:0} von {kosten:0} Gulden");
            Ticks(sim, 61);
            Pruefe.Wahr(!w.Betriebe.Contains(nord), "eine Stunde später verkauft");
        }),

        ("KI-Befund: Zum Jahreswechsel pachtet und kauft die KI nichts – sonst zahlte sie sofort ein ganzes Jahr und zählte es als ganzes Jahr", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 1_000);
            k.Stand = 1;
            w.BetriebEroeffnen("Gießerei Nord", Betriebsart.Giesserei, k);
            var ki = w.KiAnmelden(k);
            BisZurLetztenStunde(sim);
            Pruefe.Gleich(1, ki.Betriebe.Count());
            k.Verkauf(20_000); // jetzt ist Geld da
            Jahr(sim);
            Pruefe.Gleich(1, ki.Betriebe.Count(), "zum Jahreswechsel nichts erworben");
            Ticks(sim, 61);
            Pruefe.Gleich(2, ki.Betriebe.Count(), "eine Stunde später erworben");
        }),

        ("KI-Befund: Nach Feierabend stellt die KI niemanden ein – am nächsten Morgen holt sie es nach", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 5_000);
            w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
            BisUhr(sim, 18, 30);
            var abends = w.BetriebEroeffnen("Gießerei Süd", Betriebsart.Giesserei, k, "");
            Ticks(sim, 31);
            Pruefe.Wahr(abends.Belegt > 0, "um 19 Uhr arbeitet der Betrieb noch eine Stunde");
            BisUhr(sim, 19, 30);
            var spaet = w.BetriebEroeffnen("Gießerei Nord", Betriebsart.Giesserei, k, "");
            var jahr = sim.Zeit.Jahr;
            while (sim.Zeit.Jahr == jahr)
            {
                sim.Tick();
                Pruefe.Gleich(0, spaet.Belegt, $"um {sim.Zeit.UhrzeitInMinuten / 60} Uhr, auch nicht in der Stunde des Jahreswechsels");
            }
            Ticks(sim, 61);
            Pruefe.Gleich(spaet.Plaetze, spaet.Belegt, "um 5 Uhr nachgeholt");
        }),

        ("KI-Befund: Das Wirtshaus hat bis 22 Uhr offen – die KI stellt dort auch um 21 Uhr noch ein, danach nicht mehr", () =>
        {
            foreach (var (stunde, stelltEin) in new[] { (20, true), (21, false) })
            {
                var sim = NeueSimulation();
                var w = sim.Wirtschaft!;
                var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 5_000);
                w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
                BisUhr(sim, stunde, 30);
                var b = w.BetriebEroeffnen("Schänke Nord", Betriebsart.Schaenke, k, "");
                Pruefe.Gleich(22 * 60, b.Arbeitsende);
                Ticks(sim, 31);
                Pruefe.Gleich(stelltEin, b.Belegt > 0, $"um {stunde + 1} Uhr");
            }
        }),

        ("KI-Befund: Während eines Umbaus stellt die KI niemanden ein – danach besetzt sie die Plätze, die Leute von vorher bleiben", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 5_000);
            w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
            BisUhr(sim, 9, 30);
            var um = w.BetriebEroeffnen("Gießerei Süd", Betriebsart.Giesserei, k, "");
            w.Einstellen(um, "Geselle", 1);
            um.Ausbauen(Betriebsart.Giesserei, 120); // bis 11:30 Uhr
            while (um.UmbauMinuten > 0)
            {
                Pruefe.Gleich(1, um.Belegt, $"im Umbau (noch {um.UmbauMinuten} Minuten)");
                sim.Tick();
            }
            Ticks(sim, 61);
            Pruefe.Gleich(um.Plaetze, um.Belegt, "nach dem Umbau nachgeholt");
        }),

        ("KI-Befund: Dauert die Reparatur nach einem Anschlag bis zum Feierabend, stellt die KI erst am nächsten Morgen ein", () =>
        {
            foreach (var (minuten, stelltEin) in new[] { (300, true), (1_000, false) })
            {
                var sim = NeueSimulation();
                var w = sim.Wirtschaft!;
                var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 5_000);
                w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
                BisUhr(sim, 9, 30);
                var b = w.BetriebEroeffnen("Gießerei Nord", Betriebsart.Giesserei, k, "");
                b.Sabotieren(minuten);
                Ticks(sim, 31);
                Pruefe.Gleich(stelltEin, b.Belegt > 0, $"Reparatur {minuten} Minuten, um 10 Uhr");
                Jahr(sim);
                Ticks(sim, 61);
                Pruefe.Gleich(b.Plaetze, b.Belegt, "am nächsten Morgen besetzt");
            }
        }),
    };
}
