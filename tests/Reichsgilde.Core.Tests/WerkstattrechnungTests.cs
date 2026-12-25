using System.Text.RegularExpressions;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

public static class WerkstattrechnungTests
{
    static string Thema => File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "scenes", "fenster_thema.tres"));

    static int Mass(string thema, string name)
    {
        var treffer = Regex.Match(thema, $@"^{Regex.Escape(name)} = (\d+)", RegexOptions.Multiline);
        Pruefe.Wahr(treffer.Success, $"Maß {name} fehlt im Thema");
        return int.Parse(treffer.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Bildgrößen in Einheiten der Oberfläche (Größe nach Fensterhöhe): 1920×1080, 1366×768 und 1280×800, je 100, 150 und 200 %.</summary>
    static readonly (string Name, float Breite, float Hoehe)[] Bilder =
    {
        ("1920×1080, 100 %", 1920, 1080), ("1920×1080, 150 %", 1280, 720), ("1920×1080, 200 %", 960, 540),
        ("1280×800, 100 %", 1600, 1000), ("1280×800, 150 %", 1066.7f, 666.7f), ("1280×800, 200 %", 800, 500),
        ("1366×768, 100 %", 1707.5f, 960), ("1366×768, 150 %", 1138.3f, 640), ("1366×768, 200 %", 853.75f, 480),
    };

    /// <summary>Die Kästen wie im Fenster: Fenstergröße aus dem Thema, dann Raster und Maße.</summary>
    static IEnumerable<(string Fall, float Breite, float Hoehe, Werkstattrechnung.Bankmasse Masse, int Zutaten)> Faelle()
    {
        var thema = Thema;
        int T(string n) => Mass(thema, "TischFenster/constants/" + n);
        int W(string n) => Mass(thema, "Werkbank/constants/" + n);
        var rand = Mass(thema, "TischRahmen/constants/breite") + Mass(thema, "TischRahmen/constants/abstand");
        var leisten = Mass(Zunftlade, "LadeMasse/constants/kopf_hoehe") + Mass(Zunftlade, "LadeMasse/constants/leisten_hoehe");
        var kopfLade = Mass(Zunftlade, "LadeMasse/constants/kopf_hoehe");
        foreach (var bild in Bilder)
        {
            var f = Marktrechnung.Groesse(bild.Breite, bild.Hoehe, leisten, kopfLade, T("breite"), T("hoehe"), T("hoehe_min"), T("rand"), T("rand_eng"),
                T("eng_hoehe_unter"), T("eng_breite_unter"));
            var hoch = f.Hoehe >= W("eng_hoehe");
            foreach (var (waren, zutaten) in new[] { (3, 2), (5, 3), (7, 4) })
            {
                (float, float, Werkstattrechnung.Bankmasse) Banken(int leiste)
                {
                    // Kopfzeile mit zweizeiliger Warnung ist im Spiel 49 hoch (gemessen), mehr als das Maß kopf_eng
                    var bereich = Werkstattrechnung.Bankbereich(f.Breite, f.Hoehe, rand, hoch ? T("kopf") : 49, leiste, W("luecke"));
                    var (breite, hoehe) = Werkstattrechnung.Bankgroesse(bereich.Breite, bereich.Hoehe, waren, W("luecke"));
                    hoehe = MathF.Min(hoehe, Werkstattrechnung.BankHoechstens);
                    return (breite, hoehe, Werkstattrechnung.Masse(breite, hoehe, zutaten));
                }
                var (b, h, masse) = Banken(W(hoch ? "leiste" : "leiste_eng"));
                if (Werkstattrechnung.Bedarf(masse, zutaten) > h) (b, h, masse) = Banken(W("leiste_flach")); // wie im Fenster: flache Lagerleiste
                yield return ($"{bild.Name}, {waren} Waren: Bank {b}×{h}", b, h, masse, zutaten);
            }
        }
    }

    static string Zunftlade => File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "scenes", "zunftlade_thema.tres"));

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb Haus) Giesserei()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 1_000_000);
        var haus = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
        return (sim, w, k, haus);
    }

    static Werkstattrechnung.Warenstand Stand(string ware, int arbeiter, string? fehlt = null, bool voll = false) => new(ware, arbeiter, fehlt, voll);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Werkstattfenster: Raster für 3, 5 und 7 Waren", () =>
        {
            Pruefe.Gleich((3, 1), (Werkstattrechnung.Spalten(3), Werkstattrechnung.Reihen(3)));
            Pruefe.Gleich((3, 2), (Werkstattrechnung.Spalten(5), Werkstattrechnung.Reihen(5)));
            Pruefe.Gleich((4, 2), (Werkstattrechnung.Spalten(7), Werkstattrechnung.Reihen(7)));
        });

        yield return ("Werkstattfenster: Alles passt ins Fenster bei 100, 150 und 200 %, auch bei 1280×800, bis vier Arbeiter an einer Ware", () =>
        {
            foreach (var (fall, breite, hoehe, m, zutaten) in Faelle())
            {
                Pruefe.Wahr(Werkstattrechnung.Bedarf(m, zutaten) <= hoehe, $"{fall}: braucht {Werkstattrechnung.Bedarf(m, zutaten)} in der Höhe");
                for (var anzahl = 1; anzahl <= 4; anzahl++)
                {
                    var (gesicht, mitName) = Werkstattrechnung.Figuren(m, breite, anzahl);
                    var je = mitName ? Werkstattrechnung.BreiteMitName : gesicht + Werkstattrechnung.FigurRand;
                    var noetig = 2 * m.Rand + anzahl * je + (anzahl - 1) * Werkstattrechnung.FigurAbstand;
                    Pruefe.Wahr(noetig <= breite, $"{fall}: {anzahl} Arbeiter brauchen {noetig}");
                }
            }
        });

        yield return ("Werkstattfenster: Namen unter den Gesichtern, wo Platz ist, sonst nur Gesichter", () =>
        {
            var weit = Werkstattrechnung.Masse(290, 210, 3);
            Pruefe.Wahr(weit.Breit && Werkstattrechnung.Figuren(weit, 290, 2).MitName, "zwei mit Namen");
            Pruefe.Wahr(!Werkstattrechnung.Figuren(weit, 290, 4).MitName, "vier ohne Namen");
            var eng = Werkstattrechnung.Masse(174, 144, 4);
            Pruefe.Wahr(!eng.Breit && !eng.MitName && eng.Figur >= 26, $"eng: {eng}");
        });

        yield return ("Werkstattfenster: Lagerkacheln ohne eigene Waren, Sonstiges nach Namen und nur mit Bestand", () =>
        {
            var (zutaten, sonst) = Werkstattrechnung.Lagerkacheln(new[] { "Beschlag", "Dolch" },
                ware => ware == "Beschlag" ? new[] { "Eisen" } : new[] { "Eisen", "Beschlag" },
                new Dictionary<string, int> { ["Wein"] = 2, ["Holz"] = 1, ["Eisen"] = 3, ["Beschlag"] = 4, ["Salz"] = 0 });
            Pruefe.Gleich("Eisen", string.Join(",", zutaten));
            Pruefe.Gleich("Holz,Wein", string.Join(",", sonst));
        });

        yield return ("Werkstattfenster: Warnung – niemand da, dann Hauptware zuerst, volle vor fehlender Ware", () =>
        {
            var waren = new[] { Stand("Beschlag", 1, "Eisen"), Stand("Dolch", 2, "Silber", voll: true), Stand("Silberring", 0, "Eisen") };
            Pruefe.Gleich(Werkstattrechnung.Warnart.Niemand, Werkstattrechnung.Wichtigste(waren, 0, "Dolch", faehrtSelbst: true)!.Art);
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Dolch"), Werkstattrechnung.Wichtigste(waren, 3, "Dolch", true)!);
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Fehlt, "Beschlag", "Eisen"), Werkstattrechnung.Wichtigste(waren, 3, "Beschlag", true)!);
        });

        yield return ("Werkstattfenster: Warnung mit Verwalter nie „Lager voll“, ohne Arbeiter nur volle Ware", () =>
        {
            var voll = new[] { Stand("Beschlag", 1, voll: true), Stand("Dolch", 0, "Eisen") };
            Pruefe.Wahr(Werkstattrechnung.Wichtigste(voll, 1, "Beschlag", faehrtSelbst: false) is null, "Verwalter holt volle Ware selbst");
            var ohneLeute = new[] { Stand("Beschlag", 1), Stand("Dolch", 0, voll: true) };
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Dolch"), Werkstattrechnung.Wichtigste(ohneLeute, 1, "Beschlag", true)!);
            Pruefe.Wahr(Werkstattrechnung.Wichtigste(new[] { Stand("Dolch", 0, "Eisen") }, 1, "Dolch", true) is null, "niemand wartet darauf");
        });

        yield return ("Werkstattfenster: „Karren schicken“ nimmt den leeren Karren, sonst nennt es den Grund", () =>
        {
            var (sim, w, k, haus) = Giesserei();
            int? Frei(out string grund) => Marktrechnung.FreierKarren(w, k, haus, "Silber", out grund, out _);
            Pruefe.Wahr(Frei(out var grund) is null && grund.Contains("keinen Karren"), grund);
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            haus.Einlagern("Eisen", 3);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 3 })));
            Pruefe.Gleich(1, Frei(out grund)!.Value);
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { 0, 1 }, null))); // auch leer
            Pruefe.Wahr(Frei(out grund) is null, "beide unterwegs");
            while (haus.Karren.Any(x => x.Zustand != KarrenZustand.AmMarkt)) sim.Tick();
            Pruefe.Wahr(Frei(out grund) is null && grund == "Ein Karren steht schon am Markt.", grund);
        });

        yield return ("Werkstattfenster: Fehlt eine Zutat, die auf einem Karren hier liegt, heißt es „liegt auf“ und Abladen holt sie ins Lager", () =>
        {
            var (sim, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            haus.Einlagern("Eisen", 5);
            haus.Einlagern("Silber", 5);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Silber"] = 5 })));
            string? Karren(string ware, int noetig) => Marktrechnung.KarrenMit(w, k, haus, ware, noetig) is { } x ? x.Heimat.Karren[x.Nr].Name : null;
            var rezept = w.Daten.Waren["Silberring"].Zutaten;
            var (zutat, karren) = Werkstattrechnung.Fehlend(rezept, haus.ImLager, _ => false, false, Karren);
            Pruefe.Gleich("Silber", zutat);
            Pruefe.Gleich("Handkarren 1", karren);
            var warnung = Werkstattrechnung.Wichtigste(new[] { new Werkstattrechnung.Warenstand("Silberring", 1, zutat, false, karren) }, 1, "Silberring", true)!;
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.AufKarren, "Silberring", "Silber", "Handkarren 1"), warnung);
            var liste = Marktrechnung.Abladeliste(haus, haus.Karren[0], rezept);
            Pruefe.Gleich("Silber:5", string.Join(",", liste.Select(x => $"{x.Key}:{x.Value}")));
            Ok(w.Ausfuehren(k, new KarrenAbladen(haus.Name, 0, liste)));
            Pruefe.Gleich(5, haus.ImLager("Silber"));
            Pruefe.Wahr(Karren("Silber", 1) is null, "abgeladen");

            // Auch ein Karren eines anderen eigenen Betriebs, der gerade hier hält
            var zweite = w.BetriebEroeffnen("Gießerei am Tor", Betriebsart.Giesserei, k, startkarren: "Handkarren");
            zweite.Einlagern("Silber", 3);
            Ok(w.Ausfuehren(k, new KarrenBeladen(zweite.Name, 0, new Dictionary<string, int> { ["Silber"] = 3 })));
            Ok(w.Ausfuehren(k, new KarrenLosschicken(zweite.Name, new[] { 0 }, haus.Name)));
            Pruefe.Wahr(Marktrechnung.KarrenMit(w, k, haus, "Silber", 8) is null, "noch unterwegs");
            for (var i = 0; i < 1000 && zweite.Karren[0].StandortVon(w) != haus; i++) sim.Tick();
            Pruefe.Wahr(Marktrechnung.KarrenMit(w, k, haus, "Silber", 8) is { Nr: 0 } x && x.Heimat == zweite, "der Karren aus der zweiten Gießerei");
        });

        yield return ("Werkstattfenster: Bei voller Ware fährt ein schon voll beladener Karren, wie er ist", () =>
        {
            var (_, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            haus.Einlagern("Beschlag", haus.LagerKapazitaetJeWare);
            var platz = Marktrechnung.Platz(haus.Karren[0], "Beschlag");
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Beschlag"] = platz })));
            haus.Einlagern("Beschlag", platz);
            Pruefe.Gleich(0, Marktrechnung.Platz(haus.Karren[0], "Beschlag"));
            var fracht = Marktrechnung.Fracht(w, k, haus, "Beschlag", out var grund);
            Pruefe.Wahr(fracht is { Nr: 0, Ware: "Beschlag", Menge: 0 } && grund == "", $"{fracht} {grund}");
        });

        yield return ("Werkstattfenster: Umbau und Reparatur melden sich vor fehlender und voller Ware", () =>
        {
            Pruefe.Gleich(Werkstattrechnung.Warnart.Umbau, Werkstattrechnung.Ruht(5, 0)!.Value);
            Pruefe.Gleich(Werkstattrechnung.Warnart.Umbau, Werkstattrechnung.Ruht(5, 5)!.Value);
            Pruefe.Gleich(Werkstattrechnung.Warnart.Reparatur, Werkstattrechnung.Ruht(0, 5)!.Value);
            Pruefe.Wahr(Werkstattrechnung.Ruht(0, 0) is null, "nichts ruht");
            var waren = new[] { Stand("Beschlag", 1, "Eisen"), Stand("Dolch", 1, voll: true) };
            Pruefe.Gleich(Werkstattrechnung.Warnart.Umbau, Werkstattrechnung.Wichtigste(waren, 2, "Beschlag", true, Werkstattrechnung.Warnart.Umbau)!.Art);
            Pruefe.Gleich(Werkstattrechnung.Warnart.Reparatur, Werkstattrechnung.Wichtigste(waren, 2, "Dolch", true, Werkstattrechnung.Warnart.Reparatur)!.Art);
            Pruefe.Gleich(Werkstattrechnung.Warnart.Niemand, Werkstattrechnung.Wichtigste(waren, 0, "Dolch", true, Werkstattrechnung.Warnart.Umbau)!.Art);
        });

        yield return ("Werkstattfenster: Die vorgeschlagene Ladung übersteht die Wahl im Bild, ein anderes Öffnen verwirft sie", () =>
        {
            var merker = new Frachtmerker();
            merker.Vorbereiten("Gießerei#0", "Beschlag", 15);
            merker.Oeffnen(); // „Karren schicken“
            Pruefe.Wahr(merker.Fracht is { Menge: 15 }, "vorgeschlagen");
            merker.Behalten();
            merker.Oeffnen(); // „Ziel im Bild wählen“: zu und drinnen wieder auf
            Pruefe.Wahr(merker.Fracht is { Ware: "Beschlag", Menge: 15 }, "bleibt");
            merker.Oeffnen(); // z. B. über „Karren fahren“
            Pruefe.Wahr(merker.Fracht is null, "verworfen");
            merker.Vorbereiten("Gießerei#0", "Beschlag", 15);
            merker.Vorbereiten("Gießerei#0", null, 0);
            merker.Oeffnen();
            Pruefe.Wahr(merker.Fracht is null, "leer geschickt");
        });

        yield return ("Werkstattfenster: Was im Haus entsteht, fehlt erst beim echten Stillstand", () =>
        {
            var rezept = new Dictionary<string, int> { ["Eisen"] = 1, ["Beschlag"] = 1 };
            int Lager(string ware) => ware == "Eisen" ? 5 : 0;
            string? Keiner(string ware, int noetig) => null;
            Pruefe.Wahr(Werkstattrechnung.Fehlend(rezept, Lager, z => z == "Beschlag", false, Keiner).Zutat is null, "wird gerade gemacht");
            Pruefe.Gleich("Beschlag", Werkstattrechnung.Fehlend(rezept, Lager, z => z == "Beschlag", true, Keiner).Zutat);
            Pruefe.Gleich("Beschlag", Werkstattrechnung.Fehlend(rezept, Lager, _ => false, false, Keiner).Zutat);
        });

        yield return ("Werkstattfenster: Der Hinweis am Gesicht zeigt Laune, Tempo und Ausfall von jetzt", () =>
        {
            var (_, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new ArbeiterEinstellen(haus.Name, "Lehrling")));
            var zeile = w.Werkstaetten.Arbeiterliste(haus)[0];
            var vorher = Werkstattrechnung.FigurHinweis(zeile);
            var nachher = Werkstattrechnung.FigurHinweis(zeile with { Laune = 29, TempoFaktor = 0.92, FaelltAusBis = 100 });
            Pruefe.Wahr(vorher != nachher && nachher.Contains("Laune 29 · Tempo 92 %") && nachher.EndsWith("Fällt aus", StringComparison.Ordinal), nachher);
        });

        yield return ("Werkstattfenster: Regale auch bei leerem Diebeslager, nicht in Geldleihe und Wache", () =>
        {
            var (_, w, k, _) = Giesserei();
            var diebe = w.BetriebEroeffnen("Diebesgilde", Betriebsart.Diebesgilde, k, startkarren: "");
            Pruefe.Gleich(0, diebe.Lager.Count);
            var regale = Marktrechnung.RegaleZuKaufen(w, diebe);
            Pruefe.Wahr(regale is { Verboten: null }, regale?.Verboten ?? "keine Regale");
            Ok(w.Ausfuehren(k, new EinrichtungKaufen(diebe.Name, "Regale")));
            Pruefe.Wahr(Marktrechnung.RegaleZuKaufen(w, diebe) is null, "gekauft");
            foreach (var art in new[] { Betriebsart.Wechselstube, Betriebsart.Wachhaus })
                Pruefe.Wahr(Marktrechnung.RegaleZuKaufen(w, w.BetriebEroeffnen(art.ToString(), art, k, startkarren: "")) is null, art.ToString());
        });

        yield return ("Werkstattfenster: Mit Verwalter meldet sich „Lager voll“ nur für zurückgehaltene Ware", () =>
        {
            var voll = new[] { Stand("Beschlag", 1, voll: true) };
            Pruefe.Wahr(Werkstattrechnung.Wichtigste(voll, 1, "Beschlag", faehrtSelbst: false) is null, "Verwalter holt sie");
            var gehalten = new[] { new Werkstattrechnung.Warenstand("Beschlag", 1, null, true, Zurueckgehalten: true) };
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Beschlag"), Werkstattrechnung.Wichtigste(gehalten, 1, "Beschlag", false)!);
            var liegt = new[] { Stand("Dolch", 1), new Werkstattrechnung.Warenstand("Beschlag", 0, null, true, Zurueckgehalten: true) };
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Beschlag"), Werkstattrechnung.Wichtigste(liegt, 1, "Dolch", false)!);
        });

        yield return ("Werkstattfenster: Der Balken zeigt das angefangene Stück auch ohne Arbeiter", () =>
        {
            var (sim, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new ArbeiterEinstellen(haus.Name, "Lehrling")));
            Ok(w.Ausfuehren(k, new ProduktWaehlen(haus.Name, "Beschlag")));
            haus.Einlagern("Eisen", 20);
            for (var i = 0; i < 10; i++) sim.Tick();
            Ok(w.Ausfuehren(k, new ProduktWaehlen(haus.Name, "Silberring")));
            Pruefe.Wahr(!w.Werkstaetten.WarenInArbeit(haus).Any(x => x.Ware == "Beschlag"), "niemand mehr am Beschlag");
            var stand = Werkstattrechnung.Balkenstand(haus.FortschrittVon("Beschlag"), haus.MinutenJeStueck("Beschlag"));
            Pruefe.Wahr(stand is > 0 and < 1, $"Balken {stand}");
        });

        yield return ("Werkstattfenster: Eine Zutat, die schon auf einem Karren liegt, geht vor der fehlenden und der vollen Ware vor", () =>
        {
            const string karren = "Handkarren 1";
            Werkstattrechnung.Warnung Aufladen(string ware, string zutat) => new(Werkstattrechnung.Warnart.AufKarren, ware, zutat, karren);
            // a: Die Hauptware braucht Eisen, das Silber für die zweite Ware liegt auf dem Karren
            var a = new[] { Stand("Beschlag", 1, "Eisen"), new Werkstattrechnung.Warenstand("Silberring", 1, "Silber", false, karren) };
            Pruefe.Gleich(Aufladen("Silberring", "Silber"), Werkstattrechnung.Wichtigste(a, 2, "Beschlag", true)!);
            // b: Die volle Hauptware, das Silber der zweiten liegt auf dem einzigen Karren
            var b = new[] { Stand("Beschlag", 1, voll: true), new Werkstattrechnung.Warenstand("Silberring", 1, "Silber", false, karren) };
            Pruefe.Gleich(Aufladen("Silberring", "Silber"), Werkstattrechnung.Wichtigste(b, 2, "Beschlag", true)!);
            // c: Der Hauptware Dolch fehlt inzwischen Beschlag, dessen Eisen auf dem Karren liegt
            var c = new[] { new Werkstattrechnung.Warenstand("Beschlag", 1, "Eisen", false, karren), Stand("Dolch", 1, "Beschlag") };
            Pruefe.Gleich(Aufladen("Beschlag", "Eisen"), Werkstattrechnung.Wichtigste(c, 2, "Dolch", true)!);
            // Ohne Arbeiter wartet niemand auf die Zutat
            var d = new[] { Stand("Beschlag", 1, "Eisen"), new Werkstattrechnung.Warenstand("Silberring", 0, "Silber", false, karren) };
            Pruefe.Gleich(Werkstattrechnung.Warnart.Fehlt, Werkstattrechnung.Wichtigste(d, 1, "Beschlag", true)!.Art);
        });

        yield return ("Werkstattfenster: „Karren schicken“ für eine Zutat nur mit Platz dafür, sonst ein Grund", () =>
        {
            var (_, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            void Laden(int nr, string ware)
            {
                haus.Einlagern(ware, 15);
                Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, nr, new Dictionary<string, int> { [ware] = 15 })));
            }
            Laden(0, "Eisen");
            Pruefe.Gleich(1, Marktrechnung.FreierKarren(w, k, haus, "Silber", out _, out _)!.Value);
            Laden(1, "Beschlag");
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, haus, "Silber", out var grund, out var ohnePlatz) is null && ohnePlatz
                        && grund == "Auf den Karren hier ist kein Platz für Silber.", grund);
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, haus, "Eisen", out _, out _) is null, "voll mit Eisen: auch für Eisen kein Platz");
        });

        yield return ("Werkstattfenster: Abladen nur vom Karren, der hier steht, und vom größten zuerst", () =>
        {
            var (_, w, k, haus) = Giesserei();
            var zweite = w.BetriebEroeffnen("Gießerei am Tor", Betriebsart.Giesserei, k, startkarren: "Handkarren");
            zweite.Einlagern("Silber", 9);
            Ok(w.Ausfuehren(k, new KarrenBeladen(zweite.Name, 0, new Dictionary<string, int> { ["Silber"] = 9 })));
            Pruefe.Wahr(Marktrechnung.KarrenMit(w, k, haus, "Silber", 1) is null, "der Karren steht am anderen Betrieb");
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            foreach (var (nr, menge) in new[] { (0, 3), (1, 8) })
            {
                haus.Einlagern("Silber", menge);
                Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, nr, new Dictionary<string, int> { ["Silber"] = menge })));
            }
            Pruefe.Wahr(Marktrechnung.KarrenMit(w, k, haus, "Silber", 1) is { Nr: 1 } x && x.Heimat == haus, "der größere Karren");
        });

        yield return ("Werkstattfenster: Abladen holt nur, was fehlt, und Selbsthergestelltes nur, wenn die Warnung es nennt", () =>
        {
            var (_, w, k, haus) = Giesserei();
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Pferdekarren")));
            haus.Einlagern("Eisen", 25);
            haus.Einlagern("Silber", 5);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 5, ["Silber"] = 5 })));
            var liste = Marktrechnung.Abladeliste(haus, haus.Karren[0], w.Daten.Waren["Silberring"].Zutaten);
            Pruefe.Gleich("Silber", string.Join(",", liste.Keys));

            var waren = new[] { "Dolch", "Beschlag" };
            string Zutaten(string genannt) => string.Join(",", Marktrechnung.Abladezutaten(waren, x => w.Daten.Waren[x].Zutaten, genannt)
                .Select(z => z.Key).Distinct().OrderBy(z => z, StringComparer.Ordinal));
            Pruefe.Gleich("Eisen", Zutaten("Eisen"));
            Pruefe.Gleich("Beschlag,Eisen", Zutaten("Beschlag"));
        });

        yield return ("Werkstattfenster: Karrennamen nach „auf“ und „von“", () =>
        {
            Pruefe.Gleich("Großem Pferdekarren 1", Werkstattrechnung.KarrenNachAufUndVon("Großer Pferdekarren 1"));
            Pruefe.Gleich("Handkarren 2 (Gießerei am Tor)", Werkstattrechnung.KarrenNachAufUndVon("Handkarren 2 (Gießerei am Tor)"));
        });
    }
}
