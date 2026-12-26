using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Abladen nur bis zur Lagergrenze (KF-10, Nutzer 26.12.2026), der Rest bleibt auf dem Karren – von Hand und bei automatischer Ankunft, ohne Schleife,
/// Blockade oder Verlust. Dazu die feste Kennung der Karren in den Befehlen, der bestätigte Preis und die Frage, ob ein Karrenkauf jetzt geht.
/// </summary>
static class KarrenAbladenTests
{
    static readonly string Json = Datenpfad.OhneJahreszeiten();
    /// <summary>Der Verwalter füllt jede Zutat bis zur Lagergrenze auf (wie die KI vor dem Winter).</summary>
    static readonly string VollesLager = System.Text.RegularExpressions.Regex.Replace(Json, "\"nachkaufUnterStueck\": [0-9.]+", "\"nachkaufUnterStueck\": 100");
    static readonly DateTime Datum = new(2026, 1, 1);
    static readonly Dictionary<string, int> Leer = new();

    static Dictionary<string, int> D(params (string Ware, int Stueck)[] x) => x.ToDictionary(y => y.Ware, y => y.Stueck);

    /// <summary>Ein Haus mit einer Gießerei „G“ ohne Arbeiter (Lager: 40 je Ware) um diese Uhrzeit; der erste Karren ist ein Handkarren (1 × 15).</summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb G) Aufbau(bool automatisch, int stunde = 10, params string[] dazu) => AufbauMit(Json, automatisch, stunde, dazu);

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb G) AufbauMit(string json, bool automatisch, int stunde, params string[] dazu)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = !automatisch },
            new Spielzeit(stunde * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(json));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 20_000);
        var g = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
        if (automatisch) foreach (var z in g.Zutaten.Keys) g.Einlagern(z, 25); // genug da: Der Verwalter fährt nicht wegen fehlender Zutaten
        foreach (var typ in dazu) Ok(w.Ausfuehren(k, new KarrenKaufen("G", typ)));
        return (sim, w, k, g);
    }

    static void Ok(Befehlsergebnis e, string teil = "")
    {
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        Pruefe.Wahr(e.Meldung.Contains(teil, StringComparison.Ordinal), $"„{teil}“ erwartet: {e.Meldung}");
    }

    static void Nein(Befehlsergebnis e, string teil)
    {
        Pruefe.Wahr(!e.Erfolg, $"abgelehnt erwartet: {e.Meldung}");
        Pruefe.Wahr(e.Meldung.Contains(teil, StringComparison.Ordinal), $"„{teil}“ erwartet: {e.Meldung}");
    }

    static void Bis(Simulation sim, Func<bool> fertig, int hoechstens = 3 * 1140)
    {
        for (var i = 0; i < hoechstens; i++)
        {
            if (fertig()) return;
            sim.Tick();
        }
        Pruefe.Wahr(fertig(), $"nach {hoechstens} Minuten nicht so weit");
    }

    /// <summary>Auf den Karren und genau so viel ins Lager, ohne Befehle.</summary>
    static void Stellen(Betrieb g, Karren karren, string ware, int ladung, int lager)
    {
        g.Auslagern(ware, int.MaxValue);
        g.Einlagern(ware, ladung);
        karren.Laden(g, D((ware, ladung)));
        g.Einlagern(ware, lager);
        Pruefe.Gleich((ladung, lager), (karren.Ladung.GetValueOrDefault(ware), g.ImLager(ware)));
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karren abladen von Hand: je Ware nur, was ins Lager passt, der Rest bleibt auf dem Karren und die Meldung nennt ihn; ist alles voll, wird abgelehnt", () =>
        {
            var (_, w, k, g) = Aufbau(false, 10, "Pferdekarren");
            var karren = g.Karren[1];
            Stellen(g, karren, "Eisen", 15, 36);
            Stellen(g, karren, "Holz", 5, 0);
            Ok(w.Ausfuehren(k, new KarrenAbladen("G", 1)), "bleiben 11 Eisen");
            Pruefe.Gleich((40, 5, 11, 0), (g.ImLager("Eisen"), g.ImLager("Holz"), karren.Ladung["Eisen"], karren.Ladung.GetValueOrDefault("Holz")));
            Nein(w.Ausfuehren(k, new KarrenAbladen("G", 1)), "ist voll");
            Nein(w.Ausfuehren(k, new KarrenAbladen("G", 1, D(("Eisen", 3)))), "ist voll");
            Pruefe.Wahr(w.KarrenAbladenVerboten(k, g, 1) is not null, "Vorabfrage wie der Befehl");
            g.Auslagern("Eisen", 2);
            Ok(w.Ausfuehren(k, new KarrenAbladen("G", 1, D(("Eisen", 5)))), "bleiben 3 Eisen"); // von den fünf gewählten
            Pruefe.Gleich((40, 9), (g.ImLager("Eisen"), karren.Ladung["Eisen"]));
            // Lager schon über der Grenze (Entwicklerbefehl): nichts dazu, nichts verloren
            g.Einlagern("Eisen", 5);
            Nein(w.Ausfuehren(k, new KarrenAbladen("G", 1)), "ist voll");
            Pruefe.Gleich((45, 9), (g.ImLager("Eisen"), karren.Ladung["Eisen"]));
        }),

        ("Karren abladen automatisch: Bei der Ankunft bleibt der Rest auf dem Karren und kommt ins Lager, sobald Platz ist", () =>
        {
            var (sim, w, k, g) = Aufbau(true);
            var karren = g.Karren[0];
            Pruefe.Gleich(25, g.ImLager("Eisen"));
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Eisen", 15)))));
            g.Einlagern("Eisen", 10); // inzwischen kam anderes dazu
            Bis(sim, () => karren.Zustand == KarrenZustand.AmBetrieb);
            Pruefe.Gleich((40, 10), (g.ImLager("Eisen"), karren.Ladung.GetValueOrDefault("Eisen")));
            g.Auslagern("Eisen", 7);
            sim.Tick();
            Pruefe.Gleich((40, 3), (g.ImLager("Eisen"), karren.Ladung.GetValueOrDefault("Eisen")));
            g.Auslagern("Eisen", 7);
            sim.Tick();
            Pruefe.Gleich((36, 0), (g.ImLager("Eisen"), karren.Ladung.Count));
        }),

        ("Karren abladen automatisch: Bleibt das Lager voll, fährt der Rest bei der nächsten Fahrt mit zum Markt und wird verkauft; der Karren fährt danach normal weiter", () =>
        {
            var (sim, w, k, g) = Aufbau(true);
            var karren = g.Karren[0];
            Stellen(g, karren, "Eisen", 10, 40);
            for (var i = 0; i < 60; i++) sim.Tick();
            Pruefe.Gleich((KarrenZustand.AmBetrieb, 0, 10), (karren.Zustand, karren.FahrtenImJahr, karren.Ladung["Eisen"])); // ohne Anlass keine Fahrt
            var ware = g.Artdaten.Produkte[0];
            g.Einlagern(ware, 30);
            Bis(sim, () => karren.Unterwegs);
            Pruefe.Gleich((10, 30), (karren.Ladung["Eisen"], g.ImLager(ware))); // die eine Ladefläche ist belegt
            var umsatz = k.Laufend.Umsatz;
            Bis(sim, () => karren.Ladung.Count == 0);
            Pruefe.Wahr(k.Laufend.Umsatz > umsatz, "der Rest ist verkauft, nicht verloren");
            Bis(sim, () => g.ImLager(ware) == 0);
            Pruefe.Wahr(karren.FahrtenImJahr + (karren.FahrtenVorjahr ?? 0) >= 3, $"{karren.FahrtenImJahr} Fahrten");
        }),

        ("Karren abladen automatisch: Ein Rest derselben Ware füllt seine Ladefläche zuerst auf, kein Stück geht verloren", () =>
        {
            var (sim, _, _, g) = Aufbau(true, 10, "Pferdekarren");
            var ware = g.Artdaten.Produkte[0];
            var karren = g.Karren[1];
            g.Karren[0].Laden(g, Leer);
            Stellen(g, karren, ware, 5, 45); // Pferdekarren 2 × 20, das Lager ist schon über der Grenze
            Bis(sim, () => karren.Unterwegs);
            Pruefe.Wahr(karren.Ladung[ware] <= karren.Daten.Gesamtkapazitaet && karren.BelegteFlaechen <= 2, $"{karren.Ladung[ware]} geladen");
            Pruefe.Gleich(50, karren.Ladung[ware] + g.Karren[0].Ladung.GetValueOrDefault(ware) + g.ImLager(ware));
            Pruefe.Wahr(karren.Ladung[ware] > 5, "aufgefüllt");
        }),

        ("Karren abladen automatisch: Zurückgehaltene Ware verkauft er auch als Rest nicht – ein voller Karren wartet, statt leer hin und her zu fahren, und fährt wieder, sobald sie frei ist", () =>
        {
            var (sim, w, k, g) = Aufbau(true, 10, "Pferdekarren");
            var (hand, pferd) = (g.Karren[0], g.Karren[1]);
            Ok(w.Ausfuehren(k, new WareZurueckhalten("G", "Holz", true)));
            Stellen(g, hand, "Holz", 15, 0);
            Stellen(g, pferd, "Holz", 8, 40);
            var ware = g.Artdaten.Produkte[0];
            for (var i = 0; i < 3; i++)
            {
                g.Einlagern(ware, 20);
                Bis(sim, () => pferd.Unterwegs);
                Pruefe.Wahr(pferd.Ladung.GetValueOrDefault(ware) > 0, "die zweite Ladefläche ist frei");
                Bis(sim, () => pferd.Zustand == KarrenZustand.AmBetrieb && g.ImLager(ware) == 0);
            }
            Pruefe.Gleich((15, 8, 40), (hand.Ladung["Holz"], pferd.Ladung["Holz"], g.ImLager("Holz")));
            Pruefe.Gleich((0, KarrenZustand.AmBetrieb), (hand.FahrtenImJahr + (hand.FahrtenVorjahr ?? 0), hand.Zustand));
            Ok(w.Ausfuehren(k, new WareZurueckhalten("G", "Holz", false)));
            Bis(sim, () => hand.Ladung.Count == 0 && g.ImLager("Holz") == 0);
        }),

        ("Karren abladen: Handelsauftrag mit Rest auf dem Karren – abgelehnt, wenn die Ladeflächen nicht reichen, sonst fährt der Rest mit", () =>
        {
            var (_, w, k, g) = Aufbau(true, 10, "Pferdekarren");
            var ware = g.Artdaten.Produkte[0];
            g.Einlagern(ware, 20);
            Stellen(g, g.Karren[0], "Eisen", 10, 40);
            Stellen(g, g.Karren[1], "Eisen", 10, 40);
            Nein(w.Ausfuehren(k, new Handelsauftrag("G", 0, D((ware, 10)), Leer)), "hat noch 10 Eisen geladen");
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 1, D((ware, 10)), Leer)));
            Pruefe.Gleich((10, 10, 10), (g.Karren[1].Ladung["Eisen"], g.Karren[1].Ladung[ware], g.ImLager(ware)));
        }),

        ("Karren abladen: Ein Einkaufsauftrag verkauft nur, was bestellt ist – zurückgehaltener Rest bleibt auf dem Karren und zählt bei den Ladeflächen", () =>
        {
            // zwei Karren kaufen je 15 Holz bei 25 im Lager: Der erste füllt auf 40, der zweite behält 15
            var (sim, w, k, g) = Aufbau(true, 10, "Pferdekarren");
            var (hand, pferd) = (g.Karren[0], g.Karren[1]);
            g.Auslagern("Eisen", 5);
            g.Auslagern("Holz", int.MaxValue);
            g.Einlagern("Holz", 25);
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Holz", 15)))));
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 1, Leer, D(("Holz", 15)))));
            Pruefe.Wahr(g.HaeltZurueck("Holz"), "Holz wird zurückgehalten");
            Bis(sim, () => !hand.Unterwegs && !pferd.Unterwegs);
            Pruefe.Gleich((40, 15), (g.ImLager("Holz"), hand.Ladung.GetValueOrDefault("Holz") + pferd.Ladung.GetValueOrDefault("Holz")));
            var ware = g.Artdaten.Produkte[0];
            g.Einlagern(ware, 5);
            Stellen(g, hand.Ladung.Count == 0 ? hand : pferd, "Holz", 15, 40); // jetzt haben beide einen Rest
            // der volle Handkarren kann nichts mehr mitbringen: Ablehnung vor dem Start
            Nein(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Eisen", 1)))), "hat noch 15 Holz geladen");
            Pruefe.Gleich((KarrenZustand.AmBetrieb, 15), (hand.Zustand, hand.Ladung["Holz"]));
            // der Pferdekarren hat eine Ladefläche frei: bis nach dem Handel und nach dem Laden bleibt das Holz
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 1, D((ware, 5)), D(("Eisen", 1)))));
            var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, Datum));
            foreach (var s in new[] { sim, kopie })
            {
                var b = s.Wirtschaft!.BetriebMitName("G")!;
                var karren = b.Karren[1];
                var eisen = b.ImLager("Eisen");
                Bis(s, () => karren.LetzterHandel is { } h && h.Contains("1 Eisen"));
                Pruefe.Gleich((15, 1, 0), (karren.Ladung.GetValueOrDefault("Holz"), karren.Ladung.GetValueOrDefault("Eisen"), karren.Ladung.GetValueOrDefault(ware)));
                Bis(s, () => !karren.Unterwegs);
                Pruefe.Gleich((15, 40, eisen + 1), (karren.Ladung.GetValueOrDefault("Holz"), b.ImLager("Holz"), b.ImLager("Eisen")));
            }
        }),

        ("Karren abladen: Ein Auftrag über ein Stück der zurückgehaltenen Ware verkauft nur dieses Stück", () =>
        {
            var (sim, w, k, g) = Aufbau(true, 10, "Pferdekarren");
            var karren = g.Karren[1];
            Ok(w.Ausfuehren(k, new WareZurueckhalten("G", "Holz", true)));
            Stellen(g, karren, "Holz", 15, 40);
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 1, D(("Holz", 1)), Leer)));
            Bis(sim, () => karren.LetzterHandel is not null);
            Pruefe.Gleich((15, 39), (karren.Ladung.GetValueOrDefault("Holz"), g.ImLager("Holz")));
            Bis(sim, () => !karren.Unterwegs);
            Pruefe.Gleich((14, 40), (karren.Ladung.GetValueOrDefault("Holz"), g.ImLager("Holz")));
        }),

        ("Karren abladen: Ein vorgemerkter Einkauf verfällt mit Grund, wenn der Karren mit zurückgehaltenem Rest heimkommt; der Einkauf zählt die Ladung des Karrens beim Lagerplatz mit", () =>
        {
            var (sim, w, k, g) = Aufbau(true);
            var karren = g.Karren[0];
            g.Auslagern("Holz", int.MaxValue);
            g.Einlagern("Holz", 25);
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Holz", 15)))));
            Ok(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Eisen", 1)))), "vorgemerkt");
            g.Einlagern("Holz", 15);
            Bis(sim, () => karren.Vormerkung is null);
            for (var i = 0; i < 90; i++) sim.Tick();
            Pruefe.Gleich((KarrenZustand.AmBetrieb, 15, 40), (karren.Zustand, karren.Ladung.GetValueOrDefault("Holz"), g.ImLager("Holz")));
            Pruefe.Wahr(w.Meldungsverlauf.Any(m => m.Text.Contains("verfällt") && m.Text.Contains("15 Holz")), "der Grund ist gemeldet");
            g.Auslagern("Holz", 5);
            Nein(w.Ausfuehren(k, new Handelsauftrag("G", 0, Leer, D(("Holz", 5)))), "Das Lager fasst nur");
        }),

        ("Einkaufen am Markt: Reicht das Geld genau für die ganze Menge, wird auch die ganze Menge gekauft", () =>
        {
            var (sim, w, k, g) = Aufbau(false);
            var karren = g.Karren[0];
            Ok(w.Ausfuehren(k, new KarrenLosschicken("G", new[] { 0 }, null)));
            Bis(sim, () => karren.Zustand == KarrenZustand.AmMarkt);
            var geprueft = 0;
            for (var n = 2; n <= 15; n++)
                foreach (var ware in new[] { "Eisen", "Holz", "Kohle", "Roggen", "Gerste" }.Where(x => w.Markt.Staende.Any(s => s.Ware == x)))
                    for (var i = 0; i < 40; i++)
                    {
                        w.Markt[ware].HandKaufen(1, 1); // der Preis ändert sich, damit viele Beträge geprüft sind
                        var kosten = w.KarrenKaufpreis(ware, n);
                        if (Math.Floor(kosten / w.KarrenKaufpreis(ware, 1)) >= n) continue;
                        k.Zutaten(k.Vermoegen);
                        k.Umsatz(kosten); // genau dieser Betrag in der Kasse
                        Ok(w.Ausfuehren(k, new KarrenHandeln("G", 0, Leer, D((ware, n)))));
                        Pruefe.Gleich(n, karren.Ladung.GetValueOrDefault(ware), $"{ware} für {kosten:R}");
                        karren.Laden(g, Leer);
                        k.Umsatz(1_000);
                        Ok(w.Ausfuehren(k, new KarrenHandeln("G", 0, D((ware, n)), Leer)));
                        geprueft++;
                    }
            Pruefe.Wahr(geprueft > 0, "mindestens ein Randfall geprüft");
        }),

        ("Zutaten einkaufen: Kommen mehrere Karren heim, kaufen sie zusammen nie mehr, als noch ins Lager passt", () =>
        {
            var (sim, _, k, g) = AufbauMit(VollesLager, true, 10, "Pferdekarren", "Handkarren");
            k.Umsatz(1_000_000); // am Geld liegt es nicht
            foreach (var z in g.Zutaten.Keys) g.Auslagern(z, int.MaxValue); // die Werkstatt steht still: Alle drei Karren fahren einkaufen
            var meiste = 0;
            for (var i = 0; i < 1140; i++)
            {
                sim.Tick();
                foreach (var z in g.Zutaten.Keys)
                {
                    // Heimfracht: verweilt nach dem Handel am Markt oder ist auf dem Rückweg
                    var heim = g.Karren.Where(x => x.Zustand == KarrenZustand.ZumBetrieb || x.VerweiltBis is not null).Sum(x => x.Ladung.GetValueOrDefault(z));
                    meiste = Math.Max(meiste, g.ImLager(z) + heim);
                    Pruefe.Wahr(g.ImLager(z) + heim <= g.LagerKapazitaetJeWare, $"{z}: {g.ImLager(z)} im Lager, {heim} unterwegs");
                }
            }
            Pruefe.Gleich(g.LagerKapazitaetJeWare, meiste, "das Lager wird voll");
            Pruefe.Wahr(g.Karren.All(x => x.Ladung.Count == 0), "kein Rest auf den Karren");
        }),

        ("Karren abladen: Ein beladener Karren wird nur verkauft, wenn seine Ladung ins Lager passt", () =>
        {
            var (_, w, k, g) = Aufbau(false, 10, "Pferdekarren");
            Stellen(g, g.Karren[1], "Eisen", 10, 36);
            Nein(w.Ausfuehren(k, new KarrenVerkaufen("G", 1)), "6 Eisen");
            Pruefe.Gleich((2, 36, 10), (g.Karren.Count, g.ImLager("Eisen"), g.Karren[1].Ladung["Eisen"]));
            g.Auslagern("Eisen", 6);
            Ok(w.Ausfuehren(k, new KarrenVerkaufen("G", 1)), "10 Eisen");
            Pruefe.Gleich((1, 40), (g.Karren.Count, g.ImLager("Eisen")));
        }),

        ("Karren abladen: Speichern und Laden mit Rest auf dem Karren – Kopie und Original laufen gleich weiter", () =>
        {
            var (sim, _, k, g) = Aufbau(true, 10, "Pferdekarren");
            Stellen(g, g.Karren[0], "Eisen", 10, 38);
            g.Einlagern(g.Artdaten.Produkte[0], 35);
            sim.Tick();
            Pruefe.Gleich(8, g.Karren[0].Ladung["Eisen"]);
            var (kopie, k2) = Speicherung.Laden(Speicherung.Speichern(sim, k, Datum));
            for (var i = 0; i < 1140; i++) { sim.Tick(); kopie.Tick(); }
            Pruefe.Gleich(Speicherung.Speichern(sim, k, Datum), Speicherung.Speichern(kopie, k2, Datum));
        }),

        ("Karrenkennung: Zwei Befehle zur selben Zeit – nach dem Verkauf trifft der zweite seinen Karren, nicht den nachgerückten; ist er weg, wird abgelehnt", () =>
        {
            var (sim, w, k, g) = Aufbau(false, 10, "Pferdekarren", "Handkarren");
            var (a, b, c) = (g.Karren[0], g.Karren[1], g.Karren[2]);
            Pruefe.Gleich(3, new[] { a.Kennung, b.Kennung, c.Kennung }.Where(x => x > 0).Distinct().Count());
            var geleit = w.Daten.Logistik.Eskorten.Keys.First(x => x != "Keine" && w.Wache.EskorteVerfuegbar(x));
            var antworten = new List<Befehlsergebnis>();
            sim.Bote.Einreihen(k, new KarrenVerkaufen("G", 0, a.Kennung), antworten.Add);
            sim.Bote.Einreihen(k, new KarrenVerkaufen("G", 0, a.Kennung), antworten.Add); // Doppelklick
            sim.Bote.Einreihen(k, new EskorteWaehlen("G", 1, geleit, b.Kennung), antworten.Add);
            sim.Bote.Einreihen(k, new KarrenLosschicken("G", new[] { 1, 2 }, null, Kennungen: new[] { b.Kennung, c.Kennung }), antworten.Add);
            Bis(sim, () => antworten.Count == 4);
            Pruefe.Gleich("True,False,True,True", string.Join(",", antworten.Select(x => x.Erfolg)), string.Join(" | ", antworten.Select(x => x.Meldung)));
            Pruefe.Wahr(antworten[1].Meldung.Contains("nicht mehr"), antworten[1].Meldung);
            Pruefe.Wahr(g.Karren.SequenceEqual(new[] { b, c }) && b.Eskorte == geleit && c.Eskorte != geleit, "der gemeinte Karren");
            Pruefe.Wahr(b.Unterwegs && c.Unterwegs, "beide unterwegs");
            Nein(w.Ausfuehren(k, new KarrenZurueck("G", new[] { 0, 1 }, Kennungen: new[] { b.Kennung, a.Kennung })), "nicht mehr");
        }),

        ("Karrenkennung: Jeder Befehl mit einem Karren kennt sie; ohne Kennung gilt weiter die Nummer", () =>
        {
            var (_, w, k, g) = Aufbau(false, 10, "Pferdekarren");
            var fort = g.Karren[0].Kennung;
            Ok(w.Ausfuehren(k, new KarrenVerkaufen("G", 0)));
            var eins = D(("Eisen", 1));
            foreach (var befehl in new Befehl[]
                     {
                         new KarrenVerkaufen("G", 0, fort), new KarrenBeladen("G", 0, eins, fort), new KarrenAbladen("G", 0, null, fort), new KarrenHandeln("G", 0, eins, Leer, fort),
                         new EskorteWaehlen("G", 0, "Keine", fort), new NachtfahrtErlauben("G", 0, true, fort), new Handelsauftrag("G", 0, eins, Leer, fort),
                         new HandelsauftragVerwerfen("G", 0, fort), new KarrenLosschicken("G", new[] { 0 }, null, Kennungen: new[] { fort }),
                         new KarrenZurueck("G", new[] { 0 }, Kennungen: new[] { fort }),
                     })
                Nein(w.Ausfuehren(k, befehl), "nicht mehr");
            // jede Befehlsart mit einer Karrennummer steht oben
            var arten = typeof(Befehl).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Befehl)) && !t.IsAbstract && t.GetProperty("Karren") is { } p
                                                                      && (p.PropertyType == typeof(int) || p.PropertyType == typeof(IReadOnlyList<int>))).ToList();
            Pruefe.Gleich(10, arten.Count, string.Join(", ", arten.Select(t => t.Name)));
            Ok(w.Ausfuehren(k, new NachtfahrtErlauben("G", 0, true)));
        }),

        ("Karrenkennung: nie zweimal vergeben, auch nicht nach Verkauf, Speichern und Laden; ältere Spielstände bekommen sie beim Laden", () =>
        {
            var (sim, w, k, g) = Aufbau(false, 10, "Pferdekarren");
            var alt = g.Karren[1];
            Ok(w.Ausfuehren(k, new KarrenVerkaufen("G", 1)));
            var text = Speicherung.Speichern(sim, k, Datum);
            var (kopie, k2) = Speicherung.Laden(text);
            Pruefe.Gleich(text, Speicherung.Speichern(kopie, k2, Datum), "gleich gespeichert");
            foreach (var (x, konto) in new[] { (w, k), (kopie.Wirtschaft!, k2) })
            {
                Ok(x.Ausfuehren(konto, new KarrenKaufen("G", "Pferdekarren")));
                var neu = x.BetriebMitName("G")!.Karren[1];
                Pruefe.Gleich(alt.Name, neu.Name); // derselbe Name, ein anderer Karren
                Pruefe.Gleich(alt.Kennung + 1, neu.Kennung);
                Nein(x.Ausfuehren(konto, new KarrenVerkaufen("G", 1, alt.Kennung)), "nicht mehr");
            }
            var knoten = JsonNode.Parse(Speicherung.Speichern(sim, k, Datum))!;
            void Entfernen(JsonNode? n)
            {
                if (n is JsonObject o)
                {
                    if (o.ContainsKey("NachtsFahren")) o.Remove("Kennung");
                    o.Remove("LetzteKarrenkennung");
                    foreach (var kind in o.ToList()) Entfernen(kind.Value);
                }
                else if (n is JsonArray a) foreach (var kind in a) Entfernen(kind);
            }
            Entfernen(knoten);
            var (alteSim, _) = Speicherung.Laden(knoten.ToJsonString());
            Pruefe.Gleich("1,2", string.Join(",", alteSim.Wirtschaft!.Betriebe.SelectMany(b => b.Karren).Select(x => x.Kennung)));
        }),

        ("Bestätigter Preis: Karren und Ware werden nicht unter dem angezeigten Erlös verkauft und nicht über den angezeigten Kosten gekauft; sonst geschieht nichts", () =>
        {
            var (sim, w, k, g) = Aufbau(false, 10, "Pferdekarren", "Pferdekarren");
            var (a, b) = (g.Karren[1], g.Karren[2]);
            Nein(w.Ausfuehren(k, new KarrenVerkaufen("G", 2, b.Kennung, w.KarrenErloes(b) + 1)), "Preis hat sich geändert");
            Stellen(g, a, "Eisen", 20, 0);
            Stellen(g, b, "Eisen", 20, 0);
            Ok(w.Ausfuehren(k, new KarrenLosschicken("G", new[] { 1, 2 }, null)));
            Bis(sim, () => a.Zustand == KarrenZustand.AmMarkt && b.Zustand == KarrenZustand.AmMarkt);
            var (erloes, kosten) = (w.KarrenHandelBarerloes(b, "Eisen", 10), w.KarrenKaufpreis("Holz", 5));
            Ok(w.Ausfuehren(k, new KarrenHandeln("G", 1, D(("Eisen", 20)), Leer))); // derselbe Augenblick: ein anderer handelt zuerst
            w.Markt["Holz"].HandKaufen(20, 1);
            var vorher = (k.Vermoegen, b.Ladung["Eisen"], w.Markt["Eisen"].Preis);
            Nein(w.Ausfuehren(k, new KarrenHandeln("G", 2, D(("Eisen", 10)), Leer, b.Kennung, Mindesterloes: erloes)), "bringt nur noch");
            Nein(w.Ausfuehren(k, new KarrenHandeln("G", 2, Leer, D(("Holz", 5)), b.Kennung, Hoechstkosten: kosten)), "kostet jetzt");
            Nein(w.Ausfuehren(k, new KarrenHandeln("G", 2, D(("Eisen", 10)), Leer, Mindesterloes: double.NaN)), "keine Zahl");
            Nein(w.Ausfuehren(k, new KarrenHandeln("G", 2, D(("Eisen", 10)), Leer, Hoechstkosten: double.PositiveInfinity)), "keine Zahl");
            Pruefe.Gleich(vorher, (k.Vermoegen, b.Ladung["Eisen"], w.Markt["Eisen"].Preis));
            Ok(w.Ausfuehren(k, new KarrenHandeln("G", 2, D(("Eisen", 10)), Leer, b.Kennung, Mindesterloes: w.KarrenHandelBarerloes(b, "Eisen", 10))));
            Ok(w.Ausfuehren(k, new KarrenHandeln("G", 2, Leer, D(("Holz", 5)), b.Kennung, Hoechstkosten: w.KarrenKaufpreis("Holz", 5))));
            Ok(w.Ausfuehren(k, new KarrenZurueck("G", new[] { 2 }, Kennungen: new[] { b.Kennung })));
            Bis(sim, () => b.Zustand == KarrenZustand.AmBetrieb);
            Ok(w.Ausfuehren(k, new KarrenVerkaufen("G", 2, b.Kennung, w.KarrenErloes(b))));
        }),

        ("Karren kaufen: Die Abfrage sagt dasselbe wie der Befehl – Geld, Höchstzahl, Art, Besitzer", () =>
        {
            var (_, w, k, g) = Aufbau(false);
            var arm = w.KontoEroeffnen("Arm", startvermoegen: 399.5);
            var werk = w.BetriebEroeffnen("A", Betriebsart.Giesserei, arm);
            void Gleich(Konto konto, Betrieb b, string typ, string? teil)
            {
                var grund = w.KarrenKaufVerboten(konto, b, typ);
                Pruefe.Gleich(teil is null, grund is null, grund);
                if (teil is not null) Pruefe.Wahr(grund!.Contains(teil, StringComparison.Ordinal), $"„{teil}“ erwartet: {grund}");
                var e = w.Ausfuehren(konto, new KarrenKaufen(b.Name, typ));
                Pruefe.Gleich(grund is null, e.Erfolg, e.Meldung);
            }
            Gleich(arm, werk, "Pferdekarren", "fehlen 1 "); // ein halber Gulden fehlt: aufgerundet
            Gleich(arm, werk, "Schubkarre", "gibt es nicht");
            Gleich(arm, g, "Handkarren", "gehört nicht Arm");
            Gleich(arm, werk, "Handkarren", null);
            Gleich(k, g, "Pferdekarren", null);
            Gleich(k, g, "Handkarren", null);
            Gleich(k, g, "Handkarren", "nicht erlaubt");
        }),
    };
}
