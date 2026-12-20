using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

static class BrandhilfeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Brandhilfe: Entdeckung an Tagesgrenzen, kein eigener Alarm bei Sprung, ungültige Daten", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            var blitz = sim.Wirtschaft!.Blitz;
            EimerketteTests.Blitz(sim, spieler, "haus");
            var e = blitz.Einschlaege.Single() with { Kette = null }; // Läuten auch ohne Wasserweg
            foreach (var (uhr, verzug) in new[] { (359, 12), (360, 7), (1199, 7), (1200, 12), (1379, 12) })
            {
                var m = Spielzeit.MinutenProTag + uhr - Spielzeit.TagesbeginnMinute;
                Pruefe.Gleich((long)m + verzug, blitz.Alarmminute(e with { Minute = m })!.Value);
            }
            Pruefe.Wahr(blitz.Alarmminute(e with { Ursache = Brandursache.Uebersprung }) == null, "kein zweites Läuten");
            var fehler = new List<string>();
            (blitz.Daten!.Eimerkette!.Alarm! with { NachtMinuten = 1 }).Pruefen(fehler);
            Pruefe.Gleich(1, fehler.Count);
        });

        yield return ("Brandhilfe: Tagdienst, Arbeiter, geprüfte Zugänge, volle Besetzung vor dem ersten Schwall", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            while (sim.Zeit.UhrzeitInMinuten < Stadtwirtschaft.Arbeitsbeginn + 5) sim.Tick();
            var w = sim.Wirtschaft!;
            EimerketteTests.Blitz(sim, spieler, "werkstatt");
            var k = w.Blitz.Eimerketten.Single();
            var h = k.Hilfe!;
            var daten = w.Blitz.Daten!.Eimerkette!;
            var bild = new Loeschablauf(k, daten);
            var karte = new Loeschweg(w.Karte!, daten, w.Bauen);
            Pruefe.Gleich(k.Start + 7, h.Alarmminute);
            Pruefe.Gleich(bild.Anzahl, h.Helfer.Count);
            Pruefe.Wahr(h.Helfer.Any(p => p.Art == Helferart.Arbeiter && w.Betriebe.Any(b =>
                b.Name == p.Herkunft && b.ArbeiterNr(p.Nummer) != null)), "Arbeiter aus dem Betrieb");
            Pruefe.Wahr(h.Helfer.Select(p => p.Ankunft).Distinct().Count() > 1, "gestaffelt");
            foreach (var i in bild.Besetzung())
            {
                var p = h.Helfer[i];
                Pruefe.Gleich(bild.Platz(i), p.Weg[^1]);
                Pruefe.Wahr(karte.Frei(p.Weg[0], p.Weg[^1]), "freier Zugang");
                Pruefe.Wahr(p.Abmarsch >= 7 * Taktgeber.SekundenJeSpielminute && p.Ankunft >= p.Abmarsch &&
                    p.Ankunft < bild.Aufbau && !bild.AmPlatz(i, p.Ankunft - bild.Aufbau).MitEimer, "Ankunft nach dem Alarm und vor dem Löschen");
            }
            var plan = w.Blitz.Einschlaege.Single().Kette!;
            Pruefe.Gleich(0, plan.Eimer(h.AufbauMinuten - 1));
            Pruefe.Gleich(1, plan.Eimer(h.AufbauMinuten));
            Pruefe.Gleich(0.0, bild.Sekunden(k.Start + h.AufbauMinuten));
            Pruefe.Wahr(plan.Loeschdauer(160, 60) >= (plan with { Hilfe = null }).Loeschdauer(160, 60), "kein zweiter Bonus");
        });

        yield return ("Brandhilfe: nachts Nachbarn und Torposten, niemand bei zwei Bränden doppelt", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            sim.Tick();
            var w = sim.Wirtschaft!;
            EimerketteTests.Blitz(sim, spieler, "haus");
            EimerketteTests.Blitz(sim, spieler, "Rathaus");
            var ketten = w.Blitz.Eimerketten.ToArray();
            Pruefe.Gleich(2, ketten.Length);
            var nummern = new HashSet<int>();
            var wachen = 0;
            var nachbarn = 0;
            foreach (var k in ketten)
            {
                var h = k.Hilfe!;
                Pruefe.Wahr(k.Plaetze.Count + k.Traeger == h.Helfer.Count && k.Plaetze[0].Voll == k.Quelle.Ort && h.Helfer.All(x => x.Art != Helferart.Arbeiter), "Nachtbesetzung");
                foreach (var n in h.Helfer.Where(p => p.Art == Helferart.Nachbar))
                {
                    Pruefe.Wahr(nummern.Add(n.Nummer) && w.Einwohnerschaft.Nummer(n.Nummer)?.Wo(k.Start)?.Ort == Stadtort.Heim, "anwesender Nachbar");
                    nachbarn++;
                }
                if (h.Wache is not { } ordner) continue;
                var tw = w.Einwohnerschaft.Torwache;
                var t = tw.Nummer(ordner.Nummer)!;
                var zeit = new Spielzeit(h.Alarmminute);
                Pruefe.Gleich(Wachdienst.Posten, tw.Dienst(t, zeit.UhrzeitInMinuten, zeit.Jahr).Dienst);
                Pruefe.Gleich(t.Tor, ordner.Herkunft);
                Pruefe.Wahr(nummern.Add(ordner.Nummer) && ordner.Ankunft > ordner.Abmarsch, "ein Torposten, ein Einsatz");
                var weg = new Loeschweg(w.Karte!, w.Blitz.Daten!.Eimerkette!, w.Bauen,
                    w.Daten.Logistik.Tore?.IstZu(sim.Zeit) == true, w.Klappbruecke.IstOffen(k.Start));
                for (int i = 1; i < ordner.Weg.Count; i++)
                    Pruefe.Wahr(weg.Frei(ordner.Weg[i - 1], ordner.Weg[i]), "freier Weg der Wache");
                Pruefe.Wahr(ordner.Weg[^1].Abstand(k.Plaetze[^1].Voll) < 2, "ordnet am Brand");
                wachen++;
            }
            Pruefe.Wahr(wachen > 0, "Wache gerufen");
            Pruefe.Wahr(nachbarn > 0, "Nachbarn gerufen");
        });

        yield return ("Brandhilfe: Laden vor Alarm und während des Zulaufs, identischer Verlauf", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            sim.Tick();
            EimerketteTests.Blitz(sim, spieler, "haus");
            var k = sim.Wirtschaft!.Blitz.Eimerketten.Single();
            foreach (long minute in new[] { k.Hilfe!.Alarmminute - 1, k.Hilfe.Alarmminute + 2 })
            {
                while (sim.Zeit.VergangeneMinuten < minute) sim.Tick();
                var (neu, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
                var plan = neu.Wirtschaft!.Blitz.Eimerketten.Single();
                Pruefe.Gleich(0, plan.Geliefert);
                Pruefe.Gleich(k.Hilfe.Alarmminute, plan.Hilfe!.Alarmminute);
                Pruefe.Gleich(k.Hilfe.AufbauMinuten, plan.Hilfe.AufbauMinuten);
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(neu));
                var bis = minute < k.Hilfe.Alarmminute ? k.Hilfe.Alarmminute : k.Ende + 1;
                while (neu.Zeit.VergangeneMinuten < bis) { sim.Tick(); neu.Tick(); }
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(neu));
            }
        });

        yield return ("Brandhilfe: Wirtschaftsdaten aus Teil 1 behalten Aufbau und Löschwirkung nach Laden", () =>
        {
            var daten = Wirtschaftsdaten.AusJson(Eimerkettenmessung.TeilEins(File.ReadAllText(Datenpfad.Wirtschaft())));
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, new NeuePartie(),
                karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            sim.EntwicklerErlaubt = true;
            EimerketteTests.Blitz(sim, spieler, "haus");
            var (neu, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
            var k = neu.Wirtschaft!.Blitz.Einschlaege.Single().Kette!;
            Pruefe.Wahr(k.Hilfe == null && k.Daten.Alarm == null, "kein neuer Anmarsch im Altstand");
            Pruefe.Gleich(1, k.Eimer(19));
            Pruefe.Gleich(sim.Wirtschaft!.Blitz.Einschlaege.Single().BrandEnde, neu.Wirtschaft.Blitz.Einschlaege.Single().BrandEnde);
        });
    }
}
