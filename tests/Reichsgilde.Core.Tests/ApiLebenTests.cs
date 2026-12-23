using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entscheidungen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Gauner;
using Reichsgilde.Core.Geheimnisse;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Befunde der Code-Prüfung zu Familie, Geheimnissen, Rat, Gericht und Unterwelt (22.12.2026). Jeder Test scheitert ohne die zugehörige Behebung.
/// </summary>
static class ApiLebenTests
{
    static readonly Lazy<string> Json = new(() => Datenpfad.OhneAktionspunkte(File.ReadAllText(Datenpfad.Wirtschaft())));
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Json.Value));
    static readonly Lazy<Wirtschaftsdaten> EinVersuch = new(() => Wirtschaftsdaten.AusJson(Datenpfad.EinVersuchJeNacht(Json.Value)));

    static Simulation Neu(Wirtschaftsdaten? daten = null, int startwert = 1400) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert }, wirtschaftsdaten: daten ?? Daten.Value);

    /// <summary>Tickt, bis die Uhr diese Zeit zeigt (die Minute davor ist gerechnet).</summary>
    static void Bis(Simulation sim, int stunde, int minute = 0)
    {
        while (sim.Zeit.UhrzeitInMinuten != stunde * 60 + minute) sim.Tick();
    }

    static void JahrBeenden(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    static (Konto Konto, Familie Familie) Haus(Stadtwirtschaft w, string name, int alter = 30, double vermoegen = 20_000)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: vermoegen);
        return (k, w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: alter));
    }

    static Betrieb Bande(Stadtwirtschaft w, Konto k, Betriebsart art = Betriebsart.Schmugglerloch)
    {
        var b = w.BetriebEroeffnen($"Versteck {k.Inhaber}", art, k, startkarren: "");
        w.Einstellen(b, "Geselle", b.Plaetze);
        return b;
    }

    /// <summary>Jedes Jahr fällt sicher ein Schuldner aus der Stadt aus (20 % der Kasse).</summary>
    static readonly Lazy<Wirtschaftsdaten> Pleitejahr = new(() =>
    {
        var n = JsonNode.Parse(Json.Value)!;
        n["geldleiher"]!["ausfall"]!["chance"] = 1.0;
        return Wirtschaftsdaten.AusJson(n.ToJsonString());
    });

    static (Konto Konto, Betrieb Bank) Wechselstube(Stadtwirtschaft w, string name, double kasse)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 20_000);
        var b = w.BetriebEroeffnen($"Wechselstube {name}", Betriebsart.Wechselstube, k, startkarren: "");
        Ok(w, k, new KasseEinlegen(b.Name, kasse));
        return (k, b);
    }

    static void AlleEntlassen(Stadtwirtschaft w, Betrieb b)
    {
        foreach (var kraft in b.Belegung.Keys.ToList()) w.Einstellen(b, kraft, 0);
    }

    static void Ok(Stadtwirtschaft w, Konto k, Befehl befehl)
    {
        var e = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(e.Erfolg, $"{befehl.GetType().Name}: {e.Meldung}");
    }

    /// <summary>Beweise für Taten des Täters – ohne <paramref name="spuren"/> neue Taten; so viele, dass kein Richter freispricht.</summary>
    static List<Spur> Beweise(Stadtwirtschaft w, Konto klaeger, Konto taeter, Vergehen art, List<Spur>? spuren = null, int anzahl = 10)
    {
        spuren ??= Enumerable.Range(0, anzahl).Select(_ => w.Justiz.TatMelden(taeter, art, klaeger.Inhaber, 100)!).ToList();
        foreach (var s in spuren) w.Justiz.BeweisGeben(klaeger, s);
        return spuren;
    }

    static void InDenKerker(Simulation sim, Konto klaeger, Konto taeter)
    {
        var w = sim.Wirtschaft!;
        Beweise(w, klaeger, taeter, Vergehen.Entfuehrung);
        Ok(w, klaeger, new Anklagen(taeter.Inhaber));
        JahrBeenden(sim);
        Pruefe.Wahr(w.Justiz.ImKerker(taeter), "nach dem Urteil im Kerker");
    }

    static Geheimnis GeheimnisGeben(Stadtwirtschaft w, ICharakter inhaber, Geheimnisart art, params Konto[] wisser)
    {
        foreach (var k in wisser)
            Pruefe.Wahr(w.Geheimnisse.Entwickler(k, inhaber.Kennung, art, wissen: true).Erfolg, "Geheimnis über die Entwicklerhilfe");
        return w.Geheimnisse.Von(inhaber).First(g => g.Art == art);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Taschendiebe: Wer mitten in der Stunde alle Leute entlässt, bekommt die Beute – gefasst wird niemand mehr (vorher Absturz)", () =>
        {
            var sim = Neu(Testdaten.Mit(("\"fangJeStunde\": 0.03", "\"fangJeStunde\": 1")));
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Elster", startvermoegen: 10_000); // ohne Familie: kein Talent senkt die Fangchance unter 1
            var b = Bande(w, k);
            Bis(sim, 8, 59);
            AlleEntlassen(w, b);
            Bis(sim, 9, 1);
            Pruefe.Wahr(w.Diebe.DiesesJahr(k).Beute > 0, "Beute der angefangenen Stunde");
            Pruefe.Gleich(0, w.Diebe.DiesesJahr(k).Faenge);
            Pruefe.Gleich(0, w.Justiz.SpurenVon(k).Count());
        }),

        ("Strafmaß: Der kleinste ganzzahlige Wert wird abgelehnt wie jeder andere außerhalb der Spanne (vorher Ausnahme)", () =>
        {
            var w = Neu().Wirtschaft!;
            var (klaeger, _) = Haus(w, "Klage");
            var (taeter, _) = Haus(w, "Tat");
            var (richter, _) = Haus(w, "Richter");
            StadtkasseTests.Sitz(w, "Stadtrichter", richter);
            Beweise(w, klaeger, taeter, Vergehen.Diebstahl);
            Ok(w, klaeger, new Anklagen(taeter.Inhaber));
            foreach (var prozent in new[] { int.MinValue, int.MaxValue, -26, 26 })
                StadtkasseTests.Abgelehnt(w, richter, new StrafmassSetzen(klaeger.Inhaber, taeter.Inhaber, prozent), "höchstens ±25 %");
            Ok(w, richter, new StrafmassSetzen(klaeger.Inhaber, taeter.Inhaber, -25));
            Pruefe.Gleich(-25, w.Befugnisse.Strafmass(klaeger, taeter));
        }),

        ("Kerker: Er gilt der Person – der Erbe ist frei, und ein erloschenes Haus hat keinen Gefangenen mehr", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (klaeger, _) = Haus(w, "Klage");
            var (taeter, f) = Haus(w, "Tat");
            w.Familien.KindAufnehmen(taeter, 20);
            InDenKerker(sim, klaeger, taeter);
            var tot = f.Oberhaupt;
            w.Familien.AnKrankheitSterben(tot, "an Fieber");
            Pruefe.Wahr(taeter.IstAktiv && f.Oberhaupt != tot, "ein Erbe führt das Haus");
            Pruefe.Wahr(!w.Justiz.ImKerker(taeter), "der Erbe sitzt nicht für den Toten");
            Pruefe.Wahr(w.Justiz.PrangerBis(taeter) is not null, "der Pranger gilt dem Haus und bleibt");

            var sim2 = Neu();
            var w2 = sim2.Wirtschaft!;
            var (klaeger2, _) = Haus(w2, "Klage");
            var (taeter2, f2) = Haus(w2, "Tat");
            InDenKerker(sim2, klaeger2, taeter2);
            w2.Familien.AnKrankheitSterben(f2.Oberhaupt, "an Fieber");
            Pruefe.Wahr(taeter2.IstErloschen, "ohne Erben erloschen");
            Pruefe.Wahr(!w2.Justiz.ImKerker(taeter2), "kein Gefangener aus einem erloschenen Haus");
        }),

        ("Gericht: Klagen zwei Häuser wegen derselben Tat, wird das zweite Verfahren eingestellt – ohne Entschädigung; andere Beweise bleiben", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (erster, _) = Haus(w, "Erster");
            var (zweiter, _) = Haus(w, "Zweiter");
            var (taeter, _) = Haus(w, "Tat");
            var spuren = Beweise(w, erster, taeter, Vergehen.Diebstahl);
            Beweise(w, zweiter, taeter, Vergehen.Diebstahl, spuren);
            Ok(w, erster, new Anklagen(taeter.Inhaber));
            Ok(w, zweiter, new Anklagen(taeter.Inhaber));
            JahrBeenden(sim);
            var urteil = w.Justiz.LetzteUrteile.Single();
            Pruefe.Wahr(urteil.Schuldig && urteil.Anklaeger == erster, urteil.Text);
            Pruefe.Wahr(w.Justiz.LetzterGerichtstag.Any(t => t.Contains("Zweiter gegen Tat") && t.Contains("eingestellt")), string.Join(" | ", w.Justiz.LetzterGerichtstag));
            Pruefe.Ungefaehr(w.Justiz.Gerichtsgebuehr(zweiter), zweiter.Vorjahr!.Gericht, 1e-9); // nur die Gebühr der Anklage

            // Gegenprobe: Fehlten die Beweise schon vor dem Gerichtstag (Ablass), bleibt es beim Freispruch mit Entschädigung.
            var sim2 = Neu();
            var w2 = sim2.Wirtschaft!;
            var (klaeger, _) = Haus(w2, "Klage");
            var (frei, _) = Haus(w2, "Frei");
            Beweise(w2, klaeger, frei, Vergehen.Diebstahl);
            Ok(w2, klaeger, new Anklagen(frei.Inhaber));
            w2.Justiz.BeweiseVerbrennen(klaeger, frei);
            JahrBeenden(sim2);
            Pruefe.Wahr(!w2.Justiz.LetzteUrteile.Single().Schuldig, "Freispruch");
            Pruefe.Wahr(frei.Vorjahr!.Gericht < 0, "Entschädigung bekommen");
        }),

        ("Lösegeld: Stirbt die Geisel oder scheidet ein Haus aus, ist die Forderung hinfällig – niemand zahlt für Tote", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (dieb, fd) = Haus(w, "Elster");
            var (opfer, _) = Haus(w, "Opfer");
            var tochter = w.Familien.KindAufnehmen(opfer, 20);
            var sohn = w.Familien.KindAufnehmen(opfer, 18, Geschlecht.Mann);
            w.Diebe.EntwicklerBrief(Diebesbriefart.Loesegeld, dieb, opfer, 800, tochter.Nummer);
            w.Diebe.EntwicklerBrief(Diebesbriefart.Loesegeld, dieb, opfer, 500, sohn.Nummer);
            sim.Tick();
            w.Familien.AnKrankheitSterben(tochter, "an der Pest");
            Pruefe.Gleich(sohn.Nummer, w.Diebe.Briefe.Single().Geisel, "nur der Brief der Toten fällt weg");
            sim.Tick();
            Pruefe.Gleich(sohn.Nummer, w.Entscheidungen.OffenFuer(opfer).Single(e => e.Art == Entscheidungsart.Loesegeld).Person);

            // Alte Spielstände: Der Brief einer toten Geisel ist noch da – gezahlt wird nicht.
            w.Diebe.EntwicklerBrief(Diebesbriefart.Loesegeld, opfer, dieb, 300, tochter.Nummer);
            var vermoegen = dieb.Vermoegen;
            Pruefe.Wahr(!w.Ausfuehren(dieb, new DiebesforderungBeantworten(opfer.Inhaber, Diebesbriefart.Loesegeld, true)).Erfolg, "für eine Tote zahlt niemand");
            Pruefe.Gleich(vermoegen, dieb.Vermoegen);

            // Das Haus der Diebe erlischt: keine Briefe mehr, weder von ihm noch an es.
            w.Gauner.EntwicklerForderung(dieb, opfer, 400);
            w.Gauner.EntwicklerForderung(opfer, dieb, 400);
            w.Diebe.EntwicklerBrief(Diebesbriefart.Schutzgeld, dieb, opfer, 100, null);
            w.Familien.AnKrankheitSterben(fd.Oberhaupt, "an der Pest");
            Pruefe.Wahr(dieb.IstErloschen, "erloschen");
            Pruefe.Gleich(0, w.Diebe.Briefe.Count);
            Pruefe.Gleich(0, w.Gauner.Forderungen.Count);
            Pruefe.Wahr(sohn.Lebt, "die Geisel ist frei");
        }),

        ("Diebe: Ohne Leute wird nachts kein Auftrag ausgeführt – kein Beweis, keine Spur, kein Brand", () =>
        {
            var sim = Neu(EinVersuch.Value);
            var w = sim.Wirtschaft!;
            var (dieb, _) = Haus(w, "Elster");
            var b = Bande(w, dieb, Betriebsart.Diebesgilde);
            var (opfer, _) = Haus(w, "Opfer");
            var (dritter, _) = Haus(w, "Dritter");
            w.BetriebEroeffnen("Gießerei Opfer", Betriebsart.Giesserei, opfer, startkarren: "").Einlagern("Dolch", 20);
            Beweise(w, dritter, opfer, Vergehen.Diebstahl, anzahl: 40);
            Ok(w, dieb, new Einbrechen(opfer.Inhaber, "Gießerei Opfer"));
            Ok(w, dieb, new Auskundschaften(opfer.Inhaber));
            w.Diebe.EntwicklerBrief(Diebesbriefart.Schutzgeld, dieb, opfer, 100, null);
            Ok(w, opfer, new DiebesforderungBeantworten(dieb.Inhaber, Diebesbriefart.Schutzgeld, false)); // nächste Nacht soll es brennen
            Bis(sim, 19, 59);
            Pruefe.Gleich(3, w.Diebe.Auftraege.Count);
            var spuren = w.Justiz.SpurenVon(dieb).Count();
            AlleEntlassen(w, b);
            Bis(sim, 20, 1);
            Pruefe.Gleich(0, w.Diebe.Auftraege.Count);
            Pruefe.Gleich(spuren, w.Justiz.SpurenVon(dieb).Count());
            Pruefe.Gleich(0, w.Justiz.Beweise(dieb, opfer).Count());
            Pruefe.Gleich(0, w.Gauner.LetzterAngriff("Gießerei Opfer") ?? 0);
        }),

        ("Diebe: Ein um 20 Uhr erledigter Auftrag zählt für die ganze Nacht (auch nach dem Laden); am nächsten Tag ist wieder einer frei", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (dieb, _) = Haus(w, "Elster");
            var (opfer, _) = Haus(w, "Opfer");
            Bande(w, dieb);
            Pruefe.Gleich(1, w.Diebe.FreieAuftraege(dieb));
            Ok(w, dieb, new Auskundschaften(opfer.Inhaber));
            Bis(sim, 20, 5);
            Pruefe.Gleich(0, w.Diebe.Auftraege.Count);
            Pruefe.Gleich(0, w.Diebe.FreieAuftraege(dieb));
            StadtkasseTests.Abgelehnt(w, dieb, new Auskundschaften(opfer.Inhaber), "1 je Nacht");
            var (geladen, konto) = Speicherung.Laden(Speicherung.Speichern(sim, dieb));
            Pruefe.Gleich(0, geladen.Wirtschaft!.Diebe.FreieAuftraege(konto!));
            JahrBeenden(sim);
            Pruefe.Gleich(1, w.Diebe.FreieAuftraege(dieb));
        }),

        ("Unterwelt: Brennt die Werkstatt schon, nimmt in derselben Nacht keine Bande eine zweite Sabotage an – am nächsten Tag wieder", () =>
        {
            for (var startwert = 1; startwert <= 30; startwert++)
            {
                var sim = Neu(startwert: startwert);
                var w = sim.Wirtschaft!;
                var (auftraggeber, _) = Haus(w, "Auftrag");
                var (opfer, _) = Haus(w, "Opfer");
                var b = w.BetriebEroeffnen("Gießerei Opfer", Betriebsart.Giesserei, opfer, startkarren: "");
                Pruefe.Wahr(w.Gauner.Beauftragen(auftraggeber, opfer, Gaunerstueck.Sabotage, b.Name).Erfolg, "bei Tag");
                Bis(sim, 20, 5);
                if (b.SabotageMinuten == 0) continue; // um 20 Uhr misslungen – ein anderer Startwert
                var vorher = auftraggeber.Vermoegen;
                Pruefe.Wahr(!w.Gauner.Beauftragen(auftraggeber, opfer, Gaunerstueck.Sabotage, b.Name).Erfolg, "die Werkstatt brennt schon");
                Pruefe.Gleich(vorher, auftraggeber.Vermoegen);
                Pruefe.Wahr(w.Gauner.Beauftragen(auftraggeber, opfer, Gaunerstueck.Diebstahl, b.Name).Erfolg, "ein Einbruch geht noch");
                JahrBeenden(sim);
                Pruefe.Wahr(w.Gauner.Beauftragen(auftraggeber, opfer, Gaunerstueck.Sabotage, b.Name).Erfolg, "für die nächste Nacht");
                return;
            }
            Pruefe.Wahr(false, "keine Sabotage gelang um 20 Uhr");
        }),

        ("Geheimnisse: Ist es öffentlich (bloßgestellt oder angezeigt), ist jeder Erpresserbrief damit hinfällig", () =>
        {
            foreach (var nutzung in new[] { Geheimnisnutzung.Blossstellen, Geheimnisnutzung.Anzeige })
            {
                var w = Neu(GeheimnisTests.DatenMit()).Wirtschaft!;
                var (a, _) = Haus(w, "Zunge");
                var (b, fb) = Haus(w, "Schande");
                var (c, fc) = Haus(w, "Erpresser");
                foreach (var k in new[] { a, b, c }) k.Aktionspunkte.Setzen(12);
                w.Geheimnisse.Mord(fb.Oberhaupt.Nummer, fc.Oberhaupt); // ein Mord ist erpressbar und strafbar
                var g = GeheimnisGeben(w, fb.Oberhaupt, Geheimnisart.Mord, a, c);
                Ok(w, c, new GeheimnisNutzen(g.Nummer, Geheimnisnutzung.Gulden, 500));
                w.Gauner.EntwicklerForderung(a, b, 100); // Gegenprobe: ein Brief mit Beweisen bleibt
                Ok(w, a, new GeheimnisNutzen(g.Nummer, nutzung));
                Pruefe.Wahr(g.Oeffentlich, "öffentlich");
                Pruefe.Wahr(w.Gauner.ForderungAn(b, c) is null, $"{nutzung}: Schweigegeld für etwas, das jeder weiß");
                Pruefe.Wahr(w.Gauner.ForderungAn(b, a) is not null, "der andere Brief bleibt");
            }
        }),

        ("Geheimnisse: Die Schande zählt in den Ratssitzungen beider Jahre, danach ist sie vorbei", () =>
        {
            var sim = Neu(GeheimnisTests.DatenMit());
            var w = sim.Wirtschaft!;
            var (a, _) = Haus(w, "Zunge");
            var (b, fb) = Haus(w, "Schande");
            a.Aktionspunkte.Setzen(12);
            var g = GeheimnisGeben(w, fb.Oberhaupt, Geheimnisart.Ehebruch, a);
            Ok(w, a, new GeheimnisNutzen(g.Nummer, Geheimnisnutzung.Blossstellen));
            StadtkasseTests.Sitz(w, "Zöllner", a);
            double? inDerSitzung = null;
            w.Gemeldet += _ => { if (w.Rat.LaufendeSitzung is not null) inDerSitzung = w.Geheimnisse.AnsehenAbzug(b); };
            foreach (var erwartet in new[] { 5.0, 5.0, 0.0 })
            {
                inDerSitzung = null;
                Ok(w, a, new SteuersatzBeantragen(w.Kasse.SteuersatzProzent == 4 ? 5 : 4)); // damit die Sitzung ein Protokoll hat
                JahrBeenden(sim);
                Pruefe.Gleich<double?>(erwartet, inDerSitzung, $"Sitzung am Ende von {sim.Zeit.Jahr - 1}");
            }
        }),

        ("Geheimnisse: Ein verurteilter Ratsherr bleibt drei volle Jahre ohne Amt – die Sitzung nach dem dritten Jahr darf ihn wieder nachrücken lassen", () =>
        {
            var n = JsonNode.Parse(Json.Value)!;
            foreach (var art in n["geheimnisse"]!["arten"]!.AsObject()) if (art.Key == "Ehebruch") art.Value!["beweiskraft"] = 40;
            var sim = Neu(Wirtschaftsdaten.AusJson(n.ToJsonString()));
            var w = sim.Wirtschaft!;
            var (a, _) = Haus(w, "Klaeger");
            StadtkasseTests.Sitz(w, "Zöllner", a);
            a.Aktionspunkte.Setzen(12);
            var r = w.Rat.AmtNamens("Kämmerer")!.Ratsherr!;
            var g = GeheimnisGeben(w, r, Geheimnisart.Ehebruch, a);
            Ok(w, a, new GeheimnisNutzen(g.Nummer, Geheimnisnutzung.Anzeige));
            bool? inDerSitzung = null;
            w.Gemeldet += _ => { if (w.Rat.LaufendeSitzung is not null) inDerSitzung = w.Geheimnisse.IstGesperrt(r); };
            var urteil = sim.Zeit.Jahr;
            for (var jahr = urteil; jahr <= urteil + 3; jahr++)
            {
                inDerSitzung = null;
                Ok(w, a, new SteuersatzBeantragen(w.Kasse.SteuersatzProzent == 4 ? 5 : 4)); // damit die Sitzung ein Protokoll hat
                if (jahr > urteil) Pruefe.Wahr(w.Geheimnisse.IstGesperrt(r) && w.Rat.Aemter.All(x => x.Ratsherr != r), $"{jahr} ohne Amt");
                JahrBeenden(sim);
                // Die Sitzung am Ende des dritten Jahres besetzt die Ämter für das vierte
                Pruefe.Gleich<bool?>(jahr < urteil + 3, inDerSitzung, $"Sitzung am Ende von {jahr}");
            }
        }),

        ("Geheimnisse: Wer etwas nur aus der Beichte weiß, kann es durch Gerede nutzbar erfahren wie jedes andere Haus", () =>
        {
            var sim = Neu(GeheimnisTests.DatenMit(("\"gerede\": 0,", "\"gerede\": 1,")));
            var w = sim.Wirtschaft!;
            var (prediger, _) = Haus(w, "Prediger");
            var (_, f) = Haus(w, "Schande");
            var g = GeheimnisGeben(w, f.Oberhaupt, Geheimnisart.Ehebruch, prediger);
            w.Geheimnisse.Wissen(prediger, g)!.AusBeichte = true;
            Pruefe.Wahr(!w.Geheimnisse.KenntNutzbar(prediger, g), "nur aus der Beichte");
            JahrBeenden(sim);
            Pruefe.Wahr(w.Geheimnisse.KenntNutzbar(prediger, g), "nun redet die ganze Stadt");
        }),

        ("Entscheidungen: Krankheit kurz vor Jahresende – die Voreinstellung (Medicus) gilt noch vor der Jahresrechnung", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            sim.EntwicklerErlaubt = true;
            var (k, _) = Haus(w, "Krank");
            var kind = w.Familien.KindAufnehmen(k, 20);
            Bis(sim, 22, 30);
            Ok(w, k, new EntwicklerKrankheit(kind.Nummer, "Husten"));
            sim.Tick();
            var e = w.Entscheidungen.OffenFuer(k).Single(x => x.Art == Entscheidungsart.Krankheit && x.Person == kind.Nummer);
            Pruefe.Gleich((long)Spielzeit.MinutenProTag - 1, e.Frist);
            var geschlossen = new List<(int Nummer, Entscheidungsabschluss Grund, bool Gesund)>();
            w.Entscheidungen.Geschlossen += (x, grund) => geschlossen.Add((x.Nummer, grund, kind.Krankheit is null));
            JahrBeenden(sim);
            Pruefe.Wahr(geschlossen.Contains((e.Nummer, Entscheidungsabschluss.Frist, true)), string.Join(" | ", geschlossen));
        }),

        ("Entscheidungen: Ein neuer Brief desselben Erpressers in der Minute, in der der alte ablief, ist eine neue Frage mit neuer Frist", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (opfer, _) = Haus(w, "Opfer");
            var (erpresser, _) = Haus(w, "Erpresser");
            w.Gauner.EntwicklerForderung(erpresser, opfer, 100);
            sim.Tick();
            var alt = w.Entscheidungen.OffenFuer(opfer).Single(e => e.Art == Entscheidungsart.Erpresserbrief);
            JahrBeenden(sim);
            JahrBeenden(sim);
            Pruefe.Gleich(0, w.Gauner.Forderungen.Count);
            w.Gauner.EntwicklerForderung(erpresser, opfer, 777);
            sim.Tick();
            var neu = w.Entscheidungen.OffenFuer(opfer).Single(e => e.Art == Entscheidungsart.Erpresserbrief);
            Pruefe.Wahr(neu.Nummer != alt.Nummer, "eine neue Frage");
            Pruefe.Gleich(777.0, neu.Betrag);
            Pruefe.Gleich(alt.Frist + 2 * Spielzeit.MinutenProTag, neu.Frist);
        }),

        ("Rat: Wer am Gerichtstag in den Kerker kommt, steht in derselben Nacht nicht mehr zur Wahl", () =>
        {
            foreach (var verurteilt in new[] { false, true })
            {
                var sim = Neu();
                var w = sim.Wirtschaft!;
                var (klaeger, _) = Haus(w, "Klage");
                var (k, _) = Haus(w, "Bewerber", vermoegen: 1_000_000);
                Ok(w, Wohnhaushilfe.MitWohnhaus(w, k), new StandErwerben());
                Ok(w, k, new AmtBewerben("Zöllner"));
                foreach (var r in w.Rat.Ratsherren) w.Rat.GunstAendern(r, k, "geschenk", "Geschenke", 100);
                if (verurteilt) InDenKerker(sim, klaeger, k);
                else JahrBeenden(sim);
                Pruefe.Gleich(!verurteilt, w.Rat.AmtVon(k) is not null, $"verurteilt: {verurteilt}");
            }
        }),

        ("Stadtkasse: Der Haushalt des Vorjahres rechnet mit dem Steuersatz des Vorjahres, auch wenn der Rat ihn geändert hat (und nach dem Laden)", () =>
        {
            var sim = StadtkasseTests.NeueSimulation();
            var w = sim.Wirtschaft!;
            var k = StadtkasseTests.Haus(w, "Steuerzahler");
            k.Steuer(1000);
            JahrBeenden(sim);
            var v = w.Kasse.Vorjahr!;
            Pruefe.Ungefaehr(v.Saldo, w.Kasse.HaushaltMit(5)!.Value, 1e-9);
            w.Kasse.SteuersatzSetzen(4);
            Pruefe.Ungefaehr(v.Saldo, w.Kasse.HaushaltMit(5)!.Value, 1e-9);
            Pruefe.Ungefaehr(v.Saldo - 200, w.Kasse.HaushaltMit(4)!.Value, 1e-9);
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, k));
            Pruefe.Ungefaehr(v.Saldo - 200, geladen.Wirtschaft!.Kasse.HaushaltMit(4)!.Value, 1e-9);
        }),

        ("Zielvermögen: Nur Häuser im Spiel zählen – das Geld eines erloschenen Hauses beendet die Partie nicht", () =>
        {
            var w = Neu().Wirtschaft!;
            var (reich, f) = Haus(w, "Reich", vermoegen: 900_000);
            var (arm, _) = Haus(w, "Arm", vermoegen: 1_000);
            Pruefe.Gleich(reich.Reinvermoegen, w.HoechstesVermoegen);
            w.Familien.AnKrankheitSterben(f.Oberhaupt, "an der Pest");
            Pruefe.Wahr(reich.IstErloschen && reich.Reinvermoegen > arm.Reinvermoegen, "erloschen, aber reich");
            Pruefe.Gleich(arm.Reinvermoegen, w.HoechstesVermoegen);
            arm.IstBankrott = true;
            Pruefe.Gleich(0.0, w.HoechstesVermoegen);
        }),

        ("Hauschronik: Der Gründer behält sein Alter bei der Gründung, auch wenn er tot ist", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (k, f) = Haus(w, "Alt", alter: 30);
            w.Familien.KindAufnehmen(k, 20);
            string Gruendung() => w.Familien.Chronik(f, k).Single(e => e.Art == Chronikart.Gruendung).Text;
            var vorher = Gruendung();
            Pruefe.Wahr(vorher.Contains("30 Jahre"), vorher);
            JahrBeenden(sim);
            JahrBeenden(sim);
            w.Familien.AnKrankheitSterben(f.Oberhaupt, "an der Pest");
            Pruefe.Gleich(vorher, Gruendung());
        }),

        ("Hauschronik: Ein Urteil steht im Jahr des Gerichtstags, nicht im nächsten; am Tag danach zählt wieder die Uhr", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (klaeger, _) = Haus(w, "Klage");
            var (taeter, f) = Haus(w, "Tat");
            InDenKerker(sim, klaeger, taeter);
            var e = f.Hauschronik.Single(x => x.Art == Chronikart.Urteil);
            Pruefe.Gleich(Spielzeit.StartJahr, e.Jahr);
            w.Familien.ChronikEintragen(taeter, Chronikart.Brand, "Feuer.");
            Pruefe.Gleich(sim.Zeit.VergangeneMinuten, f.Hauschronik[^1].Minute);
        }),

        ("Hauschronik: Aus einem alten Spielstand ergänzt, bricht der Satz zur Heirat nicht bei „geb.“ ab", () =>
        {
            var sim = Neu();
            var w = sim.Wirtschaft!;
            var (k, f) = Haus(w, "Braut");
            w.Familien.Vermaehlen(k, w.Familien.Kandidaten.First(x => x.Person.Geschlecht == Geschlecht.Frau && x.Person.Volk == Volk.Mensch), 0);
            var geburtsname = f.Ehepartner!.Geburtsname;
            var n = JsonNode.Parse(Speicherung.Speichern(sim, k))!;
            var fb = n["Wirtschaft"]!["Familien"]!.AsObject();
            fb.Remove("Hauschronik");
            foreach (var x in fb["Familien"]!.AsArray()) x!.AsObject().Remove("Chronik");
            var (geladen, konto) = Speicherung.Laden(n.ToJsonString());
            var satz = geladen.Wirtschaft!.Familien.Von(konto!)!.Hauschronik.Single(e => e.Art == Chronikart.Heirat).Text;
            Pruefe.Wahr(satz.Contains($"geb. {geburtsname}") && satz.EndsWith("Jahre).", StringComparison.Ordinal), satz);
        }),

        ("Entwicklerfenster: Auch das Kind eines Oberhaupts ohne Ehepartner hat Talente", () =>
        {
            var w = Neu().Wirtschaft!;
            var (_, f) = Haus(w, "Allein");
            Pruefe.Wahr(f.Ehepartner is null, "ohne Ehepartner");
            var kind = w.Familien.EntwicklerGeburt(f, Geschlecht.Frau);
            Pruefe.Wahr(TalentTexte.Alle.Sum(t => kind.Anlage(t)) > 0, "Talente geerbt");
        }),

        ("Krötenschleim: Die Krankheit dauert mindestens ein ganzes Spieljahr ab der Vergiftung, der Medicus heilt sie vorher", () =>
        {
            // Lachanfälle dauern sonst bis zum Jahresende, Haarausfall bis Ende des nächsten Jahres – beide sind nicht tödlich
            foreach (var krankheit in new[] { "Lachanfälle", "Haarausfall" })
                foreach (var medicus in new[] { false, true })
                {
                    var n = JsonNode.Parse(Json.Value)!;
                    n["gesundheit"]!["kroetenschleim"] = new JsonArray(krankheit);
                    n["gauner"]!["kroetenschleim"]!["chance"] = 1.0;
                    n["gauner"]!["nachtVersuche"] = 1; // gelingt um 20 Uhr sicher
                    n["gauner"]!["versuchFaktor"] = 1.0;
                    var daten = Wirtschaftsdaten.AusJson(n.ToJsonString());
                    var sim = Neu(daten);
                    var w = sim.Wirtschaft!;
                    var (auftraggeber, _) = Haus(w, "Auftrag");
                    var (opfer, f) = Haus(w, "Opfer", vermoegen: medicus ? 20_000 : 100); // 100 Gulden: zu wenig für den Medicus der Voreinstellung
                    var o = f.Oberhaupt;
                    Pruefe.Wahr(w.Gauner.Beauftragen(auftraggeber, opfer, Gaunerstueck.Kroetenschleim, "").Erfolg, "bestellen");
                    Bis(sim, 20, 1);
                    var jahr = sim.Zeit.Jahr;
                    Pruefe.Gleich(krankheit, o.Krankheit!.Name);
                    Pruefe.Gleich(jahr + 1, o.Krankheit.Bis, krankheit);
                    if (medicus)
                    {
                        Ok(w, opfer, new MedicusRufen(o.Nummer));
                        Pruefe.Wahr(o.Krankheit is null, "der Medicus heilt sofort");
                        continue;
                    }
                    JahrBeenden(sim);
                    Pruefe.Gleich(krankheit, o.Krankheit?.Name, "nach der ersten Jahresrechnung");
                    Bis(sim, 20, 1);
                    Pruefe.Gleich(krankheit, o.Krankheit?.Name, "ein ganzes Spieljahr nach der Vergiftung");
                    JahrBeenden(sim);
                    Pruefe.Wahr(o.Krankheit?.Name != krankheit, "danach überstanden");
                }
        }),

        ("Geldleiher: Der Kreditausfall rechnet nach dem höchsten Kassenstand des Jahres – was die Kasse nicht hergibt, zahlt das Bargeld", () =>
        {
            // abgehoben wird: nichts, fast alles, alles, alles und wieder etwas eingelegt
            foreach (var (ab, zurueck) in new[] { (0.0, 0.0), (2_900, 0), (3_000, 0), (3_000, 1_000) })
            {
                var sim = Neu(Pleitejahr.Value);
                var w = sim.Wirtschaft!;
                var (k, b) = Wechselstube(w, "Fugger", 3_000);
                if (ab > 0) Ok(w, k, new KasseAbheben(b.Name, ab));
                if (zurueck > 0) Ok(w, k, new KasseEinlegen(b.Name, zurueck));
                var kasse = 3_000 - ab + zurueck;
                Pruefe.Ungefaehr(3_000, w.Bank.KassenHoechststand(b), 1e-6);
                JahrBeenden(sim);
                Pruefe.Ungefaehr(600, w.Bank.Vorjahr(k)!.Ausfall, 1e-6);
                Pruefe.Ungefaehr(Math.Max(0, kasse - 600), w.Bank.Kasse(b), 1e-6);
                Pruefe.Ungefaehr(w.Bank.Kasse(b), k.Forderungen, 1e-6);
                Pruefe.Ungefaehr(600, k.Vorjahr!.Schaden, 1e-6);
                // Das neue Jahr beginnt mit dem Kassenstand nach dem Ausfall
                Pruefe.Ungefaehr(w.Bank.Kasse(b), w.Bank.KassenHoechststand(b), 1e-6);
                var erwartet = 0.2 * w.Bank.Kasse(b);
                JahrBeenden(sim);
                Pruefe.Ungefaehr(erwartet, w.Bank.Vorjahr(k)?.Ausfall ?? 0, 1e-6);
            }
        }),

        ("Geldleiher: Was die Kasse beim Ausfall nicht hergibt, geht vom Bargeld ab (Vergleich mit einem Jahr ohne Ausfall)", () =>
        {
            double Bargeld(Wirtschaftsdaten daten)
            {
                var sim = Neu(daten);
                var w = sim.Wirtschaft!;
                var (k, b) = Wechselstube(w, "Fugger", 3_000);
                Ok(w, k, new KasseAbheben(b.Name, 2_900));
                JahrBeenden(sim);
                return k.Vermoegen;
            }
            var n = JsonNode.Parse(Json.Value)!;
            n["geldleiher"]!["ausfall"]!["chance"] = 0.0;
            Pruefe.Ungefaehr(500, Bargeld(Wirtschaftsdaten.AusJson(n.ToJsonString())) - Bargeld(Pleitejahr.Value), 1e-6);
        }),

        ("Geldleiher: Der höchste Kassenstand steht im Spielstand; ein alter Stand ohne das Feld beginnt mit der Kasse von jetzt", () =>
        {
            foreach (var alt in new[] { false, true })
            {
                var sim = Neu(Pleitejahr.Value);
                var w = sim.Wirtschaft!;
                var (k, b) = Wechselstube(w, "Fugger", 3_000);
                Ok(w, k, new KasseAbheben(b.Name, 2_000));
                var n = JsonNode.Parse(Speicherung.Speichern(sim, k))!;
                Pruefe.Wahr(n["Wirtschaft"]!["Bank"]!["KassenHoechststand"] is not null, "Feld im Spielstand");
                if (alt) n["Wirtschaft"]!["Bank"]!.AsObject().Remove("KassenHoechststand");
                var (geladen, konto) = Speicherung.Laden(n.ToJsonString());
                var bank = geladen.Wirtschaft!.Bank;
                var g = geladen.Wirtschaft.Betriebe.Single(x => x.Name == b.Name);
                Pruefe.Ungefaehr(alt ? 1_000 : 3_000, bank.KassenHoechststand(g), 1e-6);
                JahrBeenden(geladen);
                Pruefe.Ungefaehr(alt ? 200 : 600, bank.Vorjahr(konto!)!.Ausfall, 1e-6);
            }
        }),

        ("Geldleiher: Wird die Wechselstube verkauft, übernimmt niemand ihren alten Kassenstand", () =>
        {
            var sim = Neu(Pleitejahr.Value);
            var w = sim.Wirtschaft!;
            var (k, b) = Wechselstube(w, "Fugger", 3_000);
            Ok(w, k, new KasseAbheben(b.Name, 1_000));
            Pruefe.Ungefaehr(3_000, w.Bank.KassenHoechststand(b), 1e-6);
            w.BetriebEroeffnen("Gießerei Fugger", Betriebsart.Giesserei, k, startkarren: ""); // einer muss bleiben
            Ok(w, k, new BetriebVerkaufen(b.Name));
            Pruefe.Ungefaehr(0, w.Bank.KassenHoechststand(b), 1e-6);
        }),
    };
}
