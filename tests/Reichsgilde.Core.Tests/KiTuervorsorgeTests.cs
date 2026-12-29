using System.Globalization;
using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Tests: Vorsorge gegen Diebe (Nutzer 25.12.2026, <c>ki.tuervorsorge</c>, KiRivale.Tuervorsorge.cs) – je KI-Haus und Jahr ein Wurf nach der Stärke der
/// KI-Gegner, eine Schwelle um 1.000 Gulden, nur mit genug Geld; gleicher Zufall, gleiches Ergebnis; Speichern und Laden; Wächter wie bisher.
/// </summary>
static class KiTuervorsorgeTests
{
    const string Tuer = "Eisentuer";

    static readonly Lazy<Wirtschaftsdaten> Echt = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    /// <summary>Die Daten ohne Abschnitt ki.tuervorsorge (für Tests, die bitgleich mit dem Kern davor rechnen).</summary>
    public static string OhneVorsorge(string json)
    {
        json = TestJson.MitLf(json);
        var a = json.IndexOf(",\n    \"tuervorsorge\": {", StringComparison.Ordinal);
        Pruefe.Wahr(a >= 0, "ki.tuervorsorge steht nicht wie erwartet in wirtschaft.json");
        return json[..a] + json[(json.IndexOf('}', a) + 1)..];
    }

    /// <summary>Die Daten mit diesen Chancen; <paramref name="nurTuer"/>: Sonst macht sich keine Einrichtung schnell genug bezahlt (Grenze 0,6 Jahre).</summary>
    static Wirtschaftsdaten Daten(double leicht = 1, double normal = 1, double schwer = 1, bool nurTuer = true)
    {
        static string Z(double x) => x.ToString(CultureInfo.InvariantCulture);
        var json = Regex.Replace(Testdaten.WirtschaftJson, "\"chanceLeicht\": [0-9.]+, \"chanceNormal\": [0-9.]+, \"chanceSchwer\": [0-9.]+",
            $"\"chanceLeicht\": {Z(leicht)}, \"chanceNormal\": {Z(normal)}, \"chanceSchwer\": {Z(schwer)}");
        if (nurTuer) json = json.Replace("\"einrichtung\": { \"hoechstensJahre\": 4,", "\"einrichtung\": { \"hoechstensJahre\": 0.6,");
        return Wirtschaftsdaten.AusJson(json);
    }

    static readonly Lazy<Wirtschaftsdaten> Immer = new(() => Daten());

    /// <summary>Ein KI-Haus mit einer Gießerei ohne Karren: Das Lager bleibt, wie der Test es füllt (niemand holt Ware ab, und die Uhr steht, bis der Test tickt).</summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb B, KiRivale Ki) Giesserei(Wirtschaftsdaten daten, double vermoegen = 20_000, KiProfil? profil = null,
        int startwert = 1400, int jahr = Spielzeit.StartJahr)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            new Spielzeit((jahr - Spielzeit.StartJahr) * (long)Spielzeit.MinutenProTag), daten);
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Haus Vorsorge", startvermoegen: vermoegen);
        var b = w.BetriebEroeffnen("Gießerei Vorsorge", Betriebsart.Giesserei, k, startkarren: "");
        return (sim, w, k, b, w.KiAnmelden(k, (profil ?? KiProfil.Standard) with { MaxBetriebe = 0 }));
    }

    static double Beute(Stadtwirtschaft w, Betrieb b) => w.Gauner.MoeglicheBeute(b).Sum(x => x.Wert);

    /// <summary>Legt so viele Stück dieser Ware ein, dass Diebe auf einmal mindestens (sonst knapp unter) <paramref name="wert"/> Gulden forttragen könnten.</summary>
    static void Fuellen(Stadtwirtschaft w, Betrieb b, double wert, bool darueber)
    {
        var preis = w.Markt["Dolch"].Preis;
        var stueck = darueber ? (int)Math.Ceiling(wert / preis) : (int)Math.Floor((wert - 0.01) / preis);
        Pruefe.Wahr(stueck > 0 && stueck <= w.Gauner.Daten.Diebstahl.HoechstensStueck, $"{stueck} Dolche zu {preis:0.0} trägt eine Bande auf einmal");
        b.Einlagern("Dolch", stueck);
        Pruefe.Wahr(darueber ? Beute(w, b) >= wert : Beute(w, b) < wert, $"Beute {Beute(w, b):0} gegen {wert:0}");
    }

    static string Vorsorglich(KiRivale ki) => ki.Entscheidungen.FirstOrDefault(e => e.Contains("vorsorglich")) ?? "";

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Türvorsorge: Der Wurf trifft je Stärke so oft wie in den Daten – Leicht selten, Normal manchmal, Schwer meistens; die Schwelle streut um 1.000 Gulden", () =>
        {
            var d = Echt.Value.Ki!.Tuervorsorge!;
            Pruefe.Wahr(d.ChanceLeicht > 0 && d.ChanceLeicht < 0.2 && d.ChanceNormal > d.ChanceLeicht && d.ChanceNormal < 0.5 && d.ChanceSchwer > 0.5 && d.ChanceSchwer < 1,
                $"selten < manchmal < meistens: {d.ChanceLeicht}, {d.ChanceNormal}, {d.ChanceSchwer}");
            Pruefe.Gleich(1000.0, d.AbLagerwert);
            const int jahre = 2000;
            var treffer = new Dictionary<KiStaerke, HashSet<int>>();
            foreach (var staerke in Enum.GetValues<KiStaerke>())
            {
                var (_, _, _, _, ki) = Giesserei(Echt.Value, profil: Partiebesetzung.Profil(KiProfil.Standard, Echt.Value, staerke));
                Pruefe.Gleich(d.Chance(staerke), ki.TuervorsorgeChance, $"{staerke}: Chance im Profil");
                var wuerfe = Enumerable.Range(0, jahre).Select(j => ki.Tuerwurf(d, 1400 + j)).ToList();
                var anteil = wuerfe.Count(x => x.Treffer) / (double)jahre;
                Pruefe.Wahr(Math.Abs(anteil - d.Chance(staerke)) < 0.03, $"{staerke}: trifft in {anteil:P1} der Jahre");
                Pruefe.Wahr(wuerfe.Min(x => x.AbLagerwert) is >= 700 and < 710 && wuerfe.Max(x => x.AbLagerwert) is <= 1300 and > 1290, "Schwelle 700 bis 1.300");
                Pruefe.Ungefaehr(1000, wuerfe.Average(x => x.AbLagerwert), 0.015);
                treffer[staerke] = Enumerable.Range(0, jahre).Where(j => wuerfe[j].Treffer).ToHashSet();
            }
            Pruefe.Wahr(treffer[KiStaerke.Leicht].IsSubsetOf(treffer[KiStaerke.Normal]) && treffer[KiStaerke.Normal].IsSubsetOf(treffer[KiStaerke.Schwer]),
                "derselbe Wurf, andere Chance: Wer auf Leicht vorsorgt, sorgt auch auf Schwer vor");
        }),

        ("KI-Türvorsorge: Nicht alle Rivalen zugleich und nicht beim selben Lagerwert – sieben Häuser würfeln je Jahr verschieden", () =>
        {
            var (_, w, _, _, _) = Giesserei(Echt.Value);
            for (var i = 2; i <= 7; i++) w.KiAnmelden(w.KontoEroeffnen($"Haus {i}", startvermoegen: 1_000));
            var d = Echt.Value.Ki!.Tuervorsorge!;
            int alle = 0, keiner = 0;
            for (var jahr = 1400; jahr < 1600; jahr++)
            {
                var wuerfe = w.Rivalen.Select(r => r.Tuerwurf(d, jahr)).ToList();
                Pruefe.Gleich(7, wuerfe.Select(x => x.AbLagerwert).Distinct().Count(), $"{jahr}: sieben verschiedene Schwellen");
                if (wuerfe.All(x => x.Treffer)) alle++;
                if (!wuerfe.Any(x => x.Treffer)) keiner++;
            }
            Pruefe.Wahr(alle <= 2 && keiner is > 0 and < 60, $"in 200 Jahren sorgten {alle}-mal alle sieben und {keiner}-mal keiner vor");
        }),

        ("KI-Türvorsorge: Ab der Schwelle kauft jede Stärke die Eichentür, knapp darunter keine – ohne je bestohlen worden zu sein; kein Wächter", () =>
        {
            foreach (var staerke in Enum.GetValues<KiStaerke>())
            {
                var profil = Partiebesetzung.Profil(KiProfil.Standard, Immer.Value, staerke);
                foreach (var darueber in new[] { true, false })
                {
                    var (_, w, k, b, ki) = Giesserei(Immer.Value, profil: profil);
                    var (treffer, ab) = ki.Tuerwurf(Immer.Value.Ki!.Tuervorsorge!, w.Uhr.Jahr);
                    Pruefe.Wahr(treffer, "Chance 1");
                    Fuellen(w, b, ab, darueber);
                    var vorher = k.Vermoegen;
                    ki.Jahresende();
                    Pruefe.Gleich(darueber, b.HatEinrichtung(Tuer), $"{staerke}, {(darueber ? "ab" : "unter")} {ab:0} Gulden");
                    Pruefe.Ungefaehr(vorher - (darueber ? 150 : 0), k.Vermoegen, 1e-6);
                    Pruefe.Gleich(darueber, Vorsorglich(ki).Contains("kauft Einrichtung für Gießerei Vorsorge: Verstärkte Eichentür (150 Gulden) – vorsorglich"), Vorsorglich(ki));
                    Pruefe.Wahr(!b.Waechter && !k.Hauswaechter, "Wächter erst nach einem Angriff");
                    ki.Jahresende(); // im selben Jahr noch einmal: die Tür gibt es nur einmal
                    Pruefe.Gleich(darueber ? 1 : 0, b.Einrichtungsstuecke.Count());
                    Pruefe.Wahr(ki.Entscheidungen.All(e => !e.Contains("wollte, durfte aber nicht")), "kein abgelehnter Befehl");
                }
            }
        }),

        ("KI-Türvorsorge: Es zählt, was Diebe auf einmal forttragen – ein volles Lager billiger Ware reicht nicht", () =>
        {
            var (_, w, _, b, ki) = Giesserei(Immer.Value);
            b.Einlagern("Beschlag", b.LagerKapazitaetJeWare);
            var gesamt = b.Lager.Sum(l => l.Value * w.Markt[l.Key].Preis);
            Pruefe.Wahr(gesamt > 1300 && Beute(w, b) < 700, $"Lager {gesamt:0} Gulden, davon auf einmal {Beute(w, b):0}");
            ki.Jahresende();
            Pruefe.Wahr(!b.HatEinrichtung(Tuer), "keine Tür für billige Ware");
        }),

        ("KI-Türvorsorge: Ohne genug Geld kein Kauf – danach bleibt die Reserve der Einrichtung, je Stärke eine andere", () =>
        {
            foreach (var staerke in Enum.GetValues<KiStaerke>())
            {
                var profil = Partiebesetzung.Profil(KiProfil.Standard, Immer.Value, staerke);
                var reserve = Immer.Value.Ki!.Einrichtung!.ReserveFaktor * profil.Reserve;
                foreach (var fehlt in new[] { 1, 0 })
                {
                    var (_, w, k, b, ki) = Giesserei(Immer.Value, profil: profil);
                    Fuellen(w, b, 1300, darueber: true);
                    k.Entwicklerhilfe(reserve + 150 - fehlt - k.Vermoegen); // genau so viel Geld (die KI hat schon Leute eingestellt)
                    ki.Jahresende();
                    Pruefe.Gleich(fehlt == 0, b.HatEinrichtung(Tuer), $"{staerke}: {k.Vermoegen:0} Gulden, Reserve {reserve:0}");
                    Pruefe.Wahr(k.Vermoegen >= reserve - 1e-6, "Reserve gehalten");
                }
            }
        }),

        ("KI-Türvorsorge: Was sich bezahlt macht, geht vor – reicht das Geld nur für eines, kauft sie das Werkzeug", () =>
        {
            foreach (var (geld, tuer) in new[] { (3_300.0 + 149, false), (3_300.0 + 150, true) })
            {
                var (_, w, k, b, ki) = Giesserei(Daten(nurTuer: false));
                Pruefe.Wahr(b.Belegt > 0, "die KI hat Leute eingestellt – das Werkzeug spart Zeit");
                Fuellen(w, b, 1300, darueber: true);
                k.Entwicklerhilfe(geld - k.Vermoegen);
                ki.Jahresende();
                Pruefe.Wahr(b.HatEinrichtung("Werkzeug1"), "zuerst das Werkzeug (300 Gulden)");
                Pruefe.Gleich(tuer, b.HatEinrichtung(Tuer), $"die Tür nur, wenn danach noch die Reserve bleibt ({geld:0} Gulden)");
            }
        }),

        ("KI-Türvorsorge: Mehrere Betriebe – die wertvollsten Lager zuerst, bis das Geld nicht mehr reicht; ein Umlandbetrieb mit teurer Ware hält nichts auf", () =>
        {
            var (_, w, k, a, ki) = Giesserei(Immer.Value);
            // Eröffnet und benannt in anderer Reihenfolge als nach Wert: zehn, zwölf und elf Dolche, dazu die Grube mit der teuersten Ware (dort gibt es keine Tür)
            var b = w.BetriebEroeffnen("Gießerei Zwei", Betriebsart.Giesserei, k, startkarren: "");
            var c = w.BetriebEroeffnen("Gießerei Drei", Betriebsart.Giesserei, k, startkarren: "");
            var grube = w.BetriebEroeffnen("Grube Vorsorge", Betriebsart.Mine, k, startkarren: "");
            foreach (var (betrieb, stueck) in new[] { (a, 10), (b, 12), (c, 11) }) betrieb.Einlagern("Dolch", stueck);
            grube.Einlagern("Giftdolch", 12);
            var werte = new[] { grube, b, c, a }.Select(x => Beute(w, x)).ToList();
            Pruefe.Wahr(werte[0] > werte[1] && werte[1] > werte[2] && werte[2] > werte[3] && werte[3] >= 1300, $"Grube, Zwei, Drei, Vorsorge: {string.Join(" > ", werte.Select(x => x.ToString("0")))}");
            var reserve = Immer.Value.Ki!.Einrichtung!.ReserveFaktor * ki.Profil.Reserve;
            k.Entwicklerhilfe(reserve + 2 * 150 + 149 - k.Vermoegen); // zwei Türen, für die dritte fehlt ein Gulden
            ki.Jahresende();
            Pruefe.Gleich("Gießerei Drei, Gießerei Zwei", string.Join(", ", w.Betriebe.Where(x => x.HatEinrichtung(Tuer)).Select(x => x.Name).Order(StringComparer.Ordinal)));
            Pruefe.Ungefaehr(reserve + 149, k.Vermoegen, 1e-9);
            Pruefe.Wahr(ki.Entscheidungen[1].Contains("für Gießerei Zwei:") && ki.Entscheidungen[0].Contains("für Gießerei Drei:"), "erst das wertvollere Lager: " + string.Join(" | ", ki.Entscheidungen.Take(2)));
        }),

        ("KI-Türvorsorge: Vom Kämmerer gemahnt nicht, und die Vorsichtige nicht, solange sie auf den Stand spart – wie bei jeder Einrichtung", () =>
        {
            foreach (var gemahnt in new[] { true, false })
            {
                var (_, w, k, b, ki) = Giesserei(Immer.Value);
                Fuellen(w, b, 1300, darueber: true);
                k.KreditErhalten(20_000); // genug Bargeld, aber geliehen
                k.Entwicklerhilfe((gemahnt ? -500 : 500) - k.Reinvermoegen);
                k.JahrAbschliessen(1401);
                Pruefe.Gleich(gemahnt ? 1 : 0, k.Schuldenjahre);
                ki.Jahresende();
                Pruefe.Gleich(!gemahnt, b.HatEinrichtung(Tuer), $"Reinvermögen {k.Reinvermoegen:0}, Bargeld {k.Vermoegen:0}");
            }
            foreach (var charakter in new[] { KiCharakter.Vorsichtig, KiCharakter.Ausgewogen })
            {
                var (_, w, k, b, ki) = Giesserei(Immer.Value, profil: Partieaufbau.ProfilFuer(charakter));
                Fuellen(w, b, 1300, darueber: true);
                k.Entwicklerhilfe(9_000 - k.Reinvermoegen); // Bürger ab 10.000: ab 8.000 in Sichtweite
                Pruefe.Wahr(ki.Spart, "spart auf den Stand");
                ki.Jahresende();
                Pruefe.Gleich(charakter == KiCharakter.Ausgewogen, b.HatEinrichtung(Tuer), charakter.ToString());
            }
        }),

        ("KI-Türvorsorge: Mit Chance 0 nicht, ohne den Abschnitt nicht – und der Wurf verschiebt keinen anderen", () =>
        {
            var aus = Giesserei(Daten(0, 0, 0));
            Fuellen(aus.W, aus.B, 1300, darueber: true);
            for (var i = 0; i < 20; i++) aus.Ki.Jahresende();
            Pruefe.Wahr(!aus.B.HatEinrichtung(Tuer), "Chance 0");

            var ohneDaten = Wirtschaftsdaten.AusJson(OhneVorsorge(Testdaten.WirtschaftJson));
            Pruefe.Wahr(ohneDaten.Ki!.Tuervorsorge is null && ohneDaten.Ki.Vorrat is not null, "nur dieser Teil fehlt");
            var ohne = Giesserei(ohneDaten, profil: Partiebesetzung.Profil(KiProfil.Standard, ohneDaten, KiStaerke.Schwer));
            Pruefe.Gleich(0.0, ohne.Ki.TuervorsorgeChance);
            Fuellen(ohne.W, ohne.B, 1300, darueber: true);
            for (var i = 0; i < 20; i++) ohne.Ki.Jahresende();
            Pruefe.Wahr(!ohne.B.HatEinrichtung(Tuer), "ohne Abschnitt wie der Kern davor");

            var not = Giesserei(Immer.Value);
            Fuellen(not.W, not.B, 1300, darueber: true);
            var wuerfe = not.W.Zufall.Wuerfe;
            not.Ki.Jahresende();
            Pruefe.Wahr(not.B.HatEinrichtung(Tuer), "Gegenprobe: Chance 1");
            Pruefe.Gleich(wuerfe, not.W.Zufall.Wuerfe, "kein Wurf aus dem Zufall der Partie");
        }),

        ("KI-Türvorsorge: Gleicher Startwert, gleiche Türen; ein anderer Startwert würfelt anders", () =>
        {
            string Tueren(int startwert) => string.Join(",", Kauf(startwert));
            IEnumerable<int> Kauf(int startwert)
            {
                var (_, w, _, _, ki) = Giesserei(Echt.Value, startwert: startwert);
                return Enumerable.Range(1400, 60).Where(j => ki.Tuerwurf(w.Daten.Ki!.Tuervorsorge!, j).Treffer);
            }
            Pruefe.Gleich(Tueren(1400), Tueren(1400));
            Pruefe.Gleich(5, new[] { 1, 2, 3, 1400, 4711 }.Select(Tueren).Distinct().Count(), "fünf Startwerte, fünf Verläufe");
        }),

        ("KI-Türvorsorge: Speichern und Laden – Original und geladene Partie kaufen die Tür im selben Jahr, das der Wurf vorgibt; der Endstand ist gleich", () =>
        {
            static void Bis(Simulation s, int jahr) { while (s.Zeit.Jahr < jahr) s.Tick(); }
            foreach (var staerke in new[] { KiStaerke.Normal, KiStaerke.Schwer }) // Schwer steht mit seiner Chance im Spielstand, Normal ohne (Leicht wie Schwer)
            {
                var profil = Partiebesetzung.Profil(KiProfil.Standard, Echt.Value, staerke);
                // Ein Jahr, in dem die Partie beginnt, damit der erste Treffer am Ende des zweiten Jahres fällt (dann steht die Uhr schon auf dem nächsten)
                var probe = Giesserei(Echt.Value, profil: profil).Ki;
                bool Treffer(int j) => probe.Tuerwurf(Echt.Value.Ki!.Tuervorsorge!, j).Treffer;
                var beginn = Enumerable.Range(1400, 400).First(j => !Treffer(j + 1) && Treffer(j + 2));
                var (sim, w, k, b, ki) = Giesserei(Echt.Value, profil: profil, jahr: beginn);
                Fuellen(w, b, 1300, darueber: true);
                Pruefe.Wahr(w.Ausfuehren(k, new WareZurueckhalten(b.Name, "Dolch", true)).Erfolg, "Die Dolche bleiben im Lager");
                for (var i = 0; i < 500; i++) sim.Tick();
                var text = Speicherung.Speichern(sim, zeitpunkt: new DateTime(2026, 12, 25));
                Pruefe.Gleich(staerke != KiStaerke.Normal, Regex.IsMatch(text, "\"Tuervorsorge\": [0-9]"), $"{staerke}: Normal schreibt kein neues Feld ins Profil");
                var geladen = Speicherung.Laden(text).Simulation;
                Pruefe.Gleich(ki.TuervorsorgeChance, geladen.Wirtschaft!.Rivalen.Single().TuervorsorgeChance, $"{staerke}: Chance nach dem Laden");
                foreach (var (s, name) in new[] { (sim, "Original"), (geladen, "geladen") })
                {
                    Bis(s, beginn + 1);
                    Pruefe.Wahr(!s.Wirtschaft!.Betriebe.First().HatEinrichtung(Tuer), $"{staerke}, {name}: erstes Jahr ohne Treffer, keine Tür");
                    Bis(s, beginn + 2);
                    Pruefe.Wahr(s.Wirtschaft.Betriebe.First().HatEinrichtung(Tuer), $"{staerke}, {name}: am Ende des zweiten Jahres die Tür");
                }
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen), $"{staerke}: Endstand");
            }
        }),

        ("KI-Türvorsorge: In der Partie trägt jeder Rivale die Chance seiner Stärke, auch nach dem Laden", () =>
        {
            foreach (var staerke in Enum.GetValues<KiStaerke>())
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Echt.Value,
                    new NeuePartie(KiStaerke: staerke, Rivalen: 3));
                Pruefe.Gleich(3, sim.Wirtschaft!.Rivalen.Count);
                foreach (var w in new[] { sim.Wirtschaft!, Speicherung.Laden(Speicherung.Speichern(sim, spieler)).Simulation.Wirtschaft! })
                    foreach (var r in w.Rivalen)
                        Pruefe.Gleich(Echt.Value.Ki!.Tuervorsorge!.Chance(staerke), r.TuervorsorgeChance, $"{staerke}: {r.Konto.Inhaber}");
            }
        }),

        ("KI-Türvorsorge: Datenprüfung – Schwelle über 0, Streuung unter 1, Chancen von 0 bis 1 und mit der Stärke steigend", () =>
        {
            static int Fehler(KiTuervorsorgeDaten d) { var f = new List<string>(); d.Pruefen(f); return f.Count; }
            Pruefe.Gleich(0, Fehler(new KiTuervorsorgeDaten { ChanceLeicht = 0.1, ChanceNormal = 0.3, ChanceSchwer = 0.7 }));
            Pruefe.Gleich(1, Fehler(new KiTuervorsorgeDaten { AbLagerwert = 0 }));
            Pruefe.Gleich(1, Fehler(new KiTuervorsorgeDaten { Streuung = 1 }));
            Pruefe.Gleich(1, Fehler(new KiTuervorsorgeDaten { ChanceLeicht = 0.5, ChanceNormal = 0.3, ChanceSchwer = 0.7 }));
            Pruefe.Gleich(1, Fehler(new KiTuervorsorgeDaten { ChanceSchwer = 1.2 }));
        }),
    };
}
