using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Der Betriebsname wächst beim Ausbau mit (Nutzer, 23.12.2026): Art getauscht, Rest bleibt, kein Verweis bricht.</summary>
static class BetriebsnamenTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static (Simulation Sim, Stadtwirtschaft W, Konto K) Stadt()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Daten.Value);
        return (sim, sim.Wirtschaft!, sim.Wirtschaft!.KontoEroeffnen("Familie Fuchs", startvermoegen: 200_000));
    }

    static void Ausbauen(Stadtwirtschaft w, Betrieb b, string? unterNamen = null)
    {
        b.Konto.GradSetzen(b.Artdaten.Beruf, 5);
        var e = w.Ausfuehren(b.Konto, new BetriebAusbauen(unterNamen ?? b.Name));
        Pruefe.Wahr(e.Erfolg, e.Meldung);
    }

    /// <summary>Umbau sofort fertig (Speichern und Laden mit genullten Umbauminuten wäre umständlich): einen Tag spielen.</summary>
    static void UmbauAbwarten(Simulation sim, Betrieb b)
    {
        for (var i = 0; i < 3000 && b.UmbauMinuten > 0; i++) sim.Tick();
        Pruefe.Gleich(0, b.UmbauMinuten);
    }

    /// <summary>Alle Stellen im Spielstand (Pfad ohne Nummern), an denen der Text als ganzer Wert, als Schlüssel oder in einem Text vorkommt.</summary>
    static IEnumerable<string> Fundstellen(JsonNode? n, string name, string pfad = "")
    {
        switch (n)
        {
            case JsonObject o:
                foreach (var (k, v) in o)
                {
                    if (k == name || k.EndsWith(":" + name, StringComparison.Ordinal)) yield return pfad + "/<Schlüssel>";
                    foreach (var f in Fundstellen(v, name, $"{pfad}/{k}")) yield return f;
                }
                break;
            case JsonArray a:
                foreach (var v in a)
                    foreach (var f in Fundstellen(v, name, pfad)) yield return f;
                break;
            case JsonValue w when w.TryGetValue<string>(out var s) && s == name:
                yield return pfad;
                break;
        }
    }

    static string Ohne(string json) => System.Text.RegularExpressions.Regex.Replace(json, "\"Gespeichert\": *\"[^\"]*\"", "");

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Betriebsname: Jede Berufslinie heißt auf Stufe 2 und 3 nach ihrer Art, der Rest bleibt", () =>
        {
            var linien = Daten.Value.Betriebsarten.Where(x => x.Value is { InDerStadt: true, Stufe: 1, Ausbau: not null }).ToList();
            Pruefe.Gleich(10, linien.Count);
            foreach (var (art, daten) in linien)
            {
                var (sim, w, k) = Stadt();
                var b = w.BetriebEroeffnen($"{daten.Name} an der Ostgasse", art, k, startkarren: "");
                for (var stufe = 2; stufe <= 3; stufe++)
                {
                    var alt = b.Name;
                    Ausbauen(w, b);
                    Pruefe.Gleich($"{Daten.Value.Art(b.Art).Name} an der Ostgasse", b.Name);
                    Pruefe.Gleich(stufe, b.Stufe);
                    Pruefe.Wahr(w.BetriebMitName(alt) == b && w.BetriebMitName($"{daten.Name} an der Ostgasse") == b, "früherer Name findet den Betrieb");
                    UmbauAbwarten(sim, b);
                }
                Pruefe.Gleich($"{daten.Name} an der Ostgasse", w.UrsprungsName(b.Name));
                Pruefe.Gleich(3, w.NamenVon(b).Count());
            }
        }),

        ("Betriebsname: Zusatz, Hausname, „am …“, bloße Art und eigener Name", () =>
        {
            foreach (var (vorher, nachher) in new[]
                     {
                         ("Gießerei an der Ostgasse II", "Schmiede an der Ostgasse II"), ("Gießerei am Weinmarkt", "Schmiede am Weinmarkt"),
                         ("Gießerei Eisenbart", "Schmiede Eisenbart"), ("Gießerei", "Schmiede"), ("Gießerei am Weg zur Grube Eisenbart", "Schmiede am Weg zur Grube Eisenbart"),
                         ("Fuchsens Glut", "Fuchsens Glut"), ("Gießereihof Fuchs", "Gießereihof Fuchs"), ("Alte Gießerei", "Alte Gießerei"),
                     })
            {
                var (_, w, k) = Stadt();
                var b = w.BetriebEroeffnen(vorher, Betriebsart.Giesserei, k);
                Ausbauen(w, b);
                Pruefe.Gleich(nachher, b.Name);
                Pruefe.Gleich(vorher == nachher ? 0 : 1, w.FruehereNamen.Count);
            }
        }),

        ("Betriebsname: Ein vergebener Name bekommt die nächste römische Zahl, nie zwei", () =>
        {
            var (_, w, k) = Stadt();
            w.BetriebEroeffnen("Schmiede an der Ostgasse", Betriebsart.Schmiede, k);
            var a = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k);
            var b = w.BetriebEroeffnen("Gießerei an der Ostgasse II", Betriebsart.Giesserei, k);
            Ausbauen(w, a);
            Pruefe.Gleich("Schmiede an der Ostgasse II", a.Name);
            Ausbauen(w, b);
            Pruefe.Gleich("Schmiede an der Ostgasse III", b.Name);
            Pruefe.Gleich(w.Betriebe.Count, w.Betriebe.Select(x => x.Name).Distinct().Count());
            // der frühere Name bleibt vergeben
            Pruefe.Wahr(w.Bauen.NameVergeben("Gießerei an der Ostgasse"), "früherer Name vergeben");
            Pruefe.Wirft(() => w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k));
            Pruefe.Gleich("Hof 5", Bauwesen.OhneZusatz("Hof 5"));
            Pruefe.Gleich("Hof", Bauwesen.OhneZusatz("Hof 11"));
            Pruefe.Gleich("Hof", Bauwesen.OhneZusatz("Hof X"));
        }),

        ("Betriebsname: Ein alter Spielstand behält beim Laden den Namen, der nächste Ausbau holt ihn nach", () =>
        {
            var (sim, w, k) = Stadt();
            var alt = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Schmiede, k); // so hieß sie nach dem Ausbau bis 23.12.2026
            var knoten = JsonNode.Parse(Speicherung.Speichern(sim, k))!;
            Pruefe.Wahr(!knoten.ToJsonString().Contains("FruehereNamen"), "ohne Umbenennung steht nichts im Spielstand");
            var (geladen, _) = Speicherung.Laden(knoten.ToJsonString());
            var b = geladen.Wirtschaft!.Betriebe.First(x => x.Name == alt.Name);
            Ausbauen(geladen.Wirtschaft, b);
            Pruefe.Gleich("Goldschmiede an der Ostgasse", b.Name);
        }),

        ("Betriebsname: Befehle, Beweise und Verkauf finden den Betrieb nach dem Ausbau", () =>
        {
            var (sim, w, k) = Stadt();
            var feind = w.KontoEroeffnen("Familie Dachs", startvermoegen: 200_000);
            w.BetriebEroeffnen("Gießerei Dachs", Betriebsart.Giesserei, feind);
            var b = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k);
            w.BetriebEroeffnen("Gießerei Fuchs", Betriebsart.Giesserei, k);
            var fuhrmann = b.Karren[0].FuhrmannIn(w).ToString();
            string? gemeldet = null;
            w.BetriebUmbenannt += (x, vorher) => gemeldet = $"{vorher} > {x.Name}";
            Ausbauen(w, b);
            Pruefe.Gleich("Gießerei an der Ostgasse > Schmiede an der Ostgasse", gemeldet);
            Pruefe.Gleich(fuhrmann, b.Karren[0].FuhrmannIn(w).ToString()); // derselbe Mann auf dem Bock
            // ein Befehl von vor dem Ausbau
            var e = w.Ausfuehren(k, new KarrenKaufen("Gießerei an der Ostgasse", "Handkarren"));
            Pruefe.Wahr(e.Erfolg, e.Meldung);
            Pruefe.Gleich(2, b.Karren.Count);
            Pruefe.Wahr(w.NamenVon(b).SequenceEqual(new[] { "Schmiede an der Ostgasse", "Gießerei an der Ostgasse" }), "Namen");
            UmbauAbwarten(sim, b);
            var verkauf = w.Ausfuehren(k, new BetriebVerkaufen("Gießerei an der Ostgasse"));
            Pruefe.Wahr(verkauf.Erfolg, verkauf.Meldung);
            Pruefe.Wahr(w.FreieLiegenschaften.Any(l => l.Name == "Schmiede an der Ostgasse") && w.FreieLiegenschaften.All(l => l.Name != "Gießerei an der Ostgasse"), "frei");
            feind.GradSetzen("Schmied", 5);
            feind.Stand = Daten.Value.StandStufe("Bürger");
            var kauf = w.Ausfuehren(feind, new LiegenschaftErwerben("Gießerei an der Ostgasse"));
            Pruefe.Wahr(kauf.Erfolg, kauf.Meldung);
            Pruefe.Wahr(w.BetriebMitName("Gießerei an der Ostgasse")?.Konto == feind, "neuer Besitzer");
        }),

        ("Betriebsname: In einer gespielten Partie zieht jedes Verzeichnis im Spielstand mit, Laden ändert nichts", () =>
        {
            var gesehen = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var beruf in new[] { "Wirt", "Geldleiher", "Prediger", "Dieb" }) Durchspielen(beruf, gesehen);
            Eingetragen(gesehen);
            foreach (var feld in Verzeichnisse)
                Pruefe.Wahr(gesehen.Any(p => p.Contains(feld)), $"{feld} kam nicht vor – gesehen: {string.Join(", ", gesehen)}");
        }),

        ("Betriebsname: Alle Befehle mit dem alten Namen gelten nach dem Ausbau dem Betrieb von heute", () =>
        {
            const string Alt = "Gießerei an der Ostgasse", Neu = "Schmiede an der Ostgasse";
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true },
                wirtschaftsdaten: Wirtschaftsdaten.AusJson(Datenpfad.MitSchiffshandel()));
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("probestadt"))); // mit Hafen
            var k = w.KontoEroeffnen("Familie Fuchs", startvermoegen: 200_000);
            var b = w.BetriebEroeffnen(Alt, Betriebsart.Giesserei, k);
            var zweiter = w.BetriebEroeffnen("Gießerei Fuchs", Betriebsart.Giesserei, k);
            Ausbauen(w, b);
            Pruefe.Gleich(Neu, b.Name);
            void Ok(Konto wer, Befehl befehl) { var e = w.Ausfuehren(wer, befehl); Pruefe.Wahr(e.Erfolg, $"{befehl.GetType().Name}: {e.Meldung}"); }

            Ok(k, new KarrenLosschicken(zweiter.Name, new[] { 0 }, Alt));
            Pruefe.Gleich(Neu, zweiter.Karren[0].ZielBetrieb);

            var dieb = w.KontoEroeffnen("Familie Elster", startvermoegen: 200_000);
            w.Familien.Gruenden(dieb, Volk.Mensch, Reichsgilde.Core.Dynastie.Geschlecht.Mann);
            var versteck = w.BetriebEroeffnen("Diebesgilde Elster", Betriebsart.Diebesgilde, dieb, startkarren: "");
            w.Einstellen(versteck, "Geselle", 2);
            Ok(dieb, new Beauftragen(k.Inhaber, Reichsgilde.Core.Gauner.Gaunerstueck.Diebstahl, Alt));
            Pruefe.Gleich(Neu, w.Gauner.Auftraege.Single().Betrieb);
            Ok(dieb, new Einbrechen(k.Inhaber, Alt));
            Pruefe.Gleich(Neu, w.Diebe.Auftraege.Single().Betrieb);

            Ok(k, new SchiffKaufen());
            var schiff = w.Schiffahrt.SchiffeVon(k).Single();
            var stadt = w.Schiffahrt.Staedte.First(s => s.Name == "Eisenfurt");
            var ware = w.Daten.Waren.Keys.Order(StringComparer.Ordinal).First(stadt.Kauft);
            b.Einlagern(ware, 3);
            Ok(k, new SchiffsauftragErteilen(schiff.Name, stadt.Name, new Dictionary<string, int> { [ware] = 2 }, new Dictionary<string, int>(), Alt));
            Pruefe.Gleich(Neu, schiff.Auftrag!.Betrieb);

            // Ablass: die Kapelle heißt nach dem Ausbau Kirche
            var prediger = w.KontoEroeffnen("Familie Psalm", startvermoegen: 200_000);
            var kirche = w.BetriebEroeffnen("Kapelle am Heumarkt", Betriebsart.Kirche, prediger, startkarren: "");
            w.Einstellen(kirche, "Geselle", 1);
            Ausbauen(w, kirche);
            Pruefe.Gleich("Kirche am Heumarkt", kirche.Name);
            UmbauAbwarten(sim, kirche);
            Ok(dieb, new Schenken(w.Rat.Ratsherren[0].Name, 100)); // eine Tat, für die es Ablass braucht
            Ok(dieb, new AblassKaufen("Kapelle am Heumarkt"));
        }),

        ("Betriebsname: Der Entwicklerblitz findet den Betrieb unter dem alten Namen", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 4711, Siegbedingung = Siegbedingung.Endlos },
                Daten.Value, new NeuePartie(Startvermoegen: 60_000, Rivalen: 1, Beruf: "Schmied"), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            var w = sim.Wirtschaft!;
            var b = w.Betriebe.First(x => x.Konto == spieler && x.InDerStadt);
            sim.EntwicklerErlaubt = true;
            var alt = b.Name;
            Ausbauen(w, b);
            Pruefe.Wahr(alt != b.Name, "umbenannt");
            var e = w.Ausfuehren(spieler, new Reichsgilde.Core.Entwickler.EntwicklerBlitz(alt));
            Pruefe.Wahr(e.Erfolg, e.Meldung);
            Pruefe.Wahr(w.Blitz.Einschlaege.Last().Ziel.Betrieb == b, "getroffen");
        }),

        ("Betriebsname: Der Wert richtet sich nach dem Ausbau weiter nach der gleichnamigen Liegenschaft der Daten", () =>
        {
            var knoten = JsonNode.Parse(File.ReadAllText(Datenpfad.Wirtschaft()), documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
            knoten["liegenschaften"]!.AsArray().Add(new JsonObject { ["name"] = "Gießerei am Hafen", ["art"] = "Giesserei", ["kaufpreis"] = 9_000, ["mindestStand"] = "Bürger" });
            var w = new Simulation(Partieeinstellungen.Standard, wirtschaftsdaten: Wirtschaftsdaten.AusJson(knoten.ToJsonString())).Wirtschaft!;
            var k = w.KontoEroeffnen("Familie Fuchs", startvermoegen: 200_000);
            var b = w.BetriebEroeffnen("Gießerei am Hafen", Betriebsart.Giesserei, k);
            var ausbau = b.Artdaten.AusbauKosten;
            Pruefe.Ungefaehr(9_000, w.Betriebswert(b), 1e-9);
            Ausbauen(w, b);
            Pruefe.Gleich("Schmiede am Hafen", b.Name);
            Pruefe.Ungefaehr(9_000 + ausbau, w.Betriebswert(b), 1e-9);
        }),

        ("Betriebsname: Die KI weiß nach dem Ausbau noch, wer ihrem Betrieb geschadet hat", () =>
        {
            var (_, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k);
            var taeter = w.KontoEroeffnen("Familie Dachs", startvermoegen: 5_000);
            var anderer = w.KontoEroeffnen("Familie Wolf", startvermoegen: 50_000);
            var ki = w.KiAnmelden(k, new Reichsgilde.Core.Ki.KiProfil(Gaunerei: 0)); // bleibt beim Inhaber, außer der hat dem Haus geschadet
            Pruefe.Wahr(ki.Wahlstimme(taeter, new[] { taeter, anderer }) == taeter, "ohne Beweis bleibt der Inhaber");
            w.Justiz.BeweisGeben(k, w.Justiz.TatMelden(taeter, Reichsgilde.Core.Justiz.Vergehen.Diebstahl, b.Name, 300)!);
            Pruefe.Wahr(ki.Wahlstimme(taeter, new[] { taeter, anderer }) == anderer, "mit Beweis nicht");
            if (b.Stufe == 1) Ausbauen(w, b);
            Pruefe.Gleich("Schmiede an der Ostgasse", b.Name);
            Pruefe.Wahr(ki.Wahlstimme(taeter, new[] { taeter, anderer }) == anderer, "auch nach dem Ausbau nicht");
        }),

        ("Betriebsname: Beweise von vor dem Ausbau treffen das Opfer weiter", () =>
        {
            var (_, w, k) = Stadt();
            var b = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k);
            Ausbauen(w, b);
            // Tat vor dem Ausbau, Beweis danach: Das Opfer erkennt seinen Betrieb wieder (Meinungswesen.Ertappt, ebenso KiRivale.HatGeschadet)
            var dieb = w.KontoEroeffnen("Familie Dachs", startvermoegen: 5_000);
            var (fk, fd) = (w.Familien.Gruenden(k, Volk.Mensch, Reichsgilde.Core.Dynastie.Geschlecht.Mann), w.Familien.Gruenden(dieb, Volk.Mensch, Reichsgilde.Core.Dynastie.Geschlecht.Mann));
            w.Justiz.BeweisGeben(k, w.Justiz.TatMelden(dieb, Reichsgilde.Core.Justiz.Vergehen.Diebstahl, "Gießerei an der Ostgasse", 300)!);
            Pruefe.Wahr(w.Meinungen.Gruende(fk.Oberhaupt, fd.Oberhaupt).Any(g => g.Text == "Ertappt: Diebstahl"), "ertappt");
        }),
    };

    /// <summary>Pfadenden im Spielstand, an denen der damalige Name stehen bleibt: Aufzeichnungen und die Liste der früheren Namen selbst.</summary>
    static readonly string[] Aufzeichnung = { "/FruehereNamen/Alt", "/Betroffener", "/Meldungen/Ortsname" };

    /// <summary>Verzeichnisse nach Betriebsnamen, die der Test wirklich gefüllt haben muss – sonst prüfte er sie nicht.</summary>
    static readonly string[] Verzeichnisse = 
    {
        "/Bank/Kassen/", "/Bank/KassenHoechststand/", "/Bank/KundschaftSeit/", "/Grundstuecke/Betrieb", "/Betriebe/Name", "/Diebe/Auftraege/Betrieb", "/Einwohner/Betrieb",
        "/Stammkirche", "/Stammschaenke", "/Weg/Nach/Betrieb", "/Weg/Von/Betrieb", "/Gastwirtschaft/Barde", "/Gastwirtschaft/Wuerfeltisch", "/Gastwirtschaft/DiesesJahr/",
        "/Gastwirtschaft/Vorjahr/", "/Gastwirtschaft/Offen/", "/Gauner/Auftraege/Betrieb", "/Gauner/LetzterAngriff/", "/Kirche/DiesesJahr/", "/Kirche/Vorjahr/", "/Rivalen/Lagerwert/",
        "/Rivalen/Verlustjahre/", "/Rivalen/StundenOhnePersonal/", "/Rivalen/StundenSeitWechsel/", "/Rivalen/Vorrat/", "/Rivalen/VorratOffen/", "/Wegebau/Fahrten/", "/Wegebau/FahrtenVorjahr/",
        "/Wegebau/FahrtenHafen/", "/Wegebau/FahrtenHafenVorjahr/", "/Blitz/Instand/", "/Karren/StandortBetrieb", "/Karren/ZielBetrieb", "/Karren/VonBetrieb", "/Schiffe/Betrieb",
    };

    /// <summary>
    /// Trägt den Betrieb in die Verzeichnisse ein, die in zwei Jahren Spiel leer bleiben (über den Spielstand, wie sie gespeichert würden).
    /// </summary>
    static (Simulation, Konto) MitEintraegen(Simulation sim, Konto spieler, string name)
    {
        var n = JsonNode.Parse(Speicherung.Speichern(sim, spieler))!;
        var w = n["Wirtschaft"]!;
        JsonObject Feld(JsonNode eltern, string feld)
        {
            if (eltern[feld] is not JsonObject o) eltern[feld] = o = new JsonObject();
            return o;
        }
        w["Gastwirtschaft"]!["Barde"] = new JsonArray(name);
        w["Gastwirtschaft"]!["Wuerfeltisch"] = new JsonArray(name);
        Feld(w["Bank"]!, "KassenHoechststand")[name] = 500.0;
        Feld(w["Gauner"]!, "LetzterAngriff")[name] = 1;
        foreach (var feld in new[] { "FahrtenHafen", "FahrtenHafenVorjahr" }) Feld(w["Wegebau"]!, feld)[name] = 1;
        var rivale = w["Rivalen"]![0]!;
        Feld(rivale, "Verlustjahre")[name] = 1;
        Feld(rivale, "StundenOhnePersonal")[name] = 2;
        foreach (var feld in new[] { "Vorrat", "VorratOffen" }) Feld(rivale, feld)[name] = new JsonObject { ["Holz"] = 3 };
        Feld(Feld(w, "Blitz"), "Instand")["kirche:" + name] = sim.Zeit.VergangeneMinuten + 5000;
        var karren = w["Betriebe"]!.AsArray().First(b => b!["Name"]!.GetValue<string>() != name && b["Karren"]!.AsArray().Count > 0)!["Karren"]![0]!;
        foreach (var feld in new[] { "StandortBetrieb", "ZielBetrieb", "VonBetrieb" }) karren[feld] = name;
        w["Schiffahrt"]!["Schiffe"]!.AsArray().Add(new JsonObject { ["Name"] = "Probe", ["Konto"] = 0, ["Typ"] = "Flussschiff", ["Ziel"] = "Eisenfurt", ["Betrieb"] = name });
        return Speicherung.Laden(n.ToJsonString());
    }

    /// <summary>Eine Partie auf der Greybox, dann baut jedes Haus aus: Danach steht der alte Name nur noch in Aufzeichnungen, der neue überall sonst.</summary>
    static void Durchspielen(string beruf, SortedSet<string> gesehen)
    {
        var (sim, spieler) = Partieaufbau.Erstellen(
            Partieeinstellungen.Standard with { Zufallsstartwert = 4711, Siegbedingung = Siegbedingung.Endlos, Schwierigkeit = Schwierigkeit.Schwer },
            Daten.Value, new NeuePartie(Startvermoegen: 60_000, Rivalen: 3, Beruf: beruf), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
        var w = sim.Wirtschaft!;
        var eigen = w.Betriebe.First(b => b.Konto == spieler && b.InDerStadt);
        // Was ein kurzes Spiel sonst nicht füllt
        w.Ausfuehren(spieler, new BardeEinladen(eigen.Name));
        w.Ausfuehren(spieler, new WuerfeltischAufstellen(eigen.Name, true));
        w.Ausfuehren(spieler, new KasseEinlegen(eigen.Name, 1_000));
        for (var i = 0; i < Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag * 2 + 700; i++) sim.Tick();
        var opfer = w.Betriebe.First(b => b.Konto != spieler && b.InDerStadt);
        w.Ausfuehren(spieler, new Beauftragen(opfer.Konto.Inhaber, Reichsgilde.Core.Gauner.Gaunerstueck.Diebstahl, opfer.Name));
        w.Ausfuehren(spieler, new Einbrechen(opfer.Konto.Inhaber, opfer.Name));

        var werkstaetten = w.Betriebe.Where(b => b.InDerStadt && b.Artdaten.Ausbau is not null && b.UmbauMinuten == 0).ToList();
        Pruefe.Wahr(werkstaetten.Count >= 3, $"nur {werkstaetten.Count} Werkstätten");
        foreach (var b in werkstaetten)
        {
            AusbauPruefen(sim, spieler, b, gesehen);
        }
        var text = Speicherung.Speichern(sim, spieler);
        var (kopie, kk) = Speicherung.Laden(text);
        Pruefe.Gleich(Ohne(text), Ohne(Speicherung.Speichern(kopie, kk)));
        for (var i = 0; i < Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag + 300; i++) { sim.Tick(); kopie.Tick(); }
        Pruefe.Gleich(Ohne(Speicherung.Speichern(sim, spieler)), Ohne(Speicherung.Speichern(kopie, kk)));
    }

    static void Eingetragen(SortedSet<string> gesehen)
    {
        var (anfang, k) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 4711, Siegbedingung = Siegbedingung.Endlos },
            Wirtschaftsdaten.AusJson(Datenpfad.MitSchiffshandel()), new NeuePartie(Startvermoegen: 60_000, Rivalen: 3, Beruf: "Wirt"), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
        var (sim, spieler) = MitEintraegen(anfang, k, anfang.Wirtschaft!.Betriebe.First(b => b.Konto == k && b.InDerStadt).Name);
        AusbauPruefen(sim, spieler, sim.Wirtschaft!.Betriebe.First(b => b.Konto == spieler && b.InDerStadt), gesehen);
    }

    static void AusbauPruefen(Simulation sim, Konto spieler, Betrieb b, SortedSet<string> gesehen)
    {
        var w = sim.Wirtschaft!;
        b.Konto.Investition(-20_000);
        var alterStand = JsonNode.Parse(Speicherung.Speichern(sim, spieler));
        var (alt, platz) = (b.Name, w.Bauen.PlatzVon(b.Name));
        Pruefe.Wahr(platz is not null, $"{alt} ohne Platz");
        var vorher = Fundstellen(alterStand, alt).Where(p => !IstAufzeichnung(p)).ToHashSet();
        gesehen.UnionWith(vorher);
        Ausbauen(w, b);
        Pruefe.Wahr(b.Name != alt, $"{alt} heißt noch so");
        Pruefe.Wahr(w.Bauen.PlatzVon(b.Name)?.Grundstueck == platz!.Grundstueck, $"{b.Name}: Platz");
        var stand = JsonNode.Parse(Speicherung.Speichern(sim, spieler));
        // Aufzeichnungen behalten den damaligen Namen, alles andere nicht
        var rest = Fundstellen(stand, alt).Distinct().Where(p => !IstAufzeichnung(p)).ToList();
        Pruefe.Wahr(rest.Count == 0, $"{alt} steht noch in {string.Join(", ", rest)}");
        var fehlt = vorher.Except(Fundstellen(stand, b.Name)).ToList();
        Pruefe.Wahr(fehlt.Count == 0, $"{b.Name} fehlt in {string.Join(", ", fehlt)}");
    }

    static bool IstAufzeichnung(string pfad) => Aufzeichnung.Any(pfad.EndsWith);
}
