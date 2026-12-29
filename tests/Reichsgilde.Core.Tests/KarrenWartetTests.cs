using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>Was die Karrenliste über gebuchte, noch nicht begonnene Fahrten zeigt (<see cref="Karren.WartetAufAbfahrt"/> und der Satz dazu).</summary>
static class KarrenWartetTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karren wartet auf Abfahrt: drei Karren zugleich zum Heumarkt und zurück – solange einer mit gebuchter Abfahrt steht, nennt sein Satz die Uhrzeit, sonst nie", () =>
        {
            var daheim = 0;
            foreach (var (ort, weitere) in new[] { (Westen, new[] { "Pferdekarren", "Großer Pferdekarren" }), (Sueden, new[] { "Handkarren", "Pferdekarren" }), (Norden, new[] { "Handkarren", "Großer Pferdekarren" }) })
            {
                var (sim, w, k) = Stadt(8);
                var haus = Haus(w, k, ort);
                foreach (var typ in weitere) Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, typ)));
                Pruefe.Wahr(haus.Karren.All(x => !x.WartetAufAbfahrt), "ohne Buchung wartet keiner auf eine Abfahrt");
                Ok(Los(w, haus, null, false, 0, 1, 2));
                Pruefe.Wahr(!haus.Karren[0].WartetAufAbfahrt && haus.Karren[0].Unterwegs, "der erste fährt sofort");
                var zurueck = false;
                for (var i = 0; i < 1500; i++)
                {
                    foreach (var x in haus.Karren)
                    {
                        var text = x.ZustandText(sim.Zeit);
                        Pruefe.Gleich(!x.Unterwegs && text.Contains(", fährt "), x.WartetAufAbfahrt, $"{x.Name} {sim.Zeit.UhrzeitText}: „{text}“");
                        if (!x.WartetAufAbfahrt) continue;
                        var b = w.BuchungVon(x)!;
                        Pruefe.Wahr(text.Contains(Uhr(x.StehtAmHandelsort && b.Losgefahren ? b.HaltBis : b.Abfahrt)), $"{x.Name}: Abfahrt fehlt in „{text}“");
                        if (x.StehtAmHandelsort) continue;
                        daheim++;
                        Pruefe.Wahr(text.StartsWith("wartet, fährt um ", StringComparison.Ordinal), text);
                    }
                    if (!zurueck && haus.Karren.All(x => x.StehtAmHandelsort))
                    {
                        Ok(Los(w, haus, haus.Name, false, 0, 1, 2));
                        zurueck = true;
                    }
                    if (zurueck && haus.Karren.All(x => !x.Unterwegs && !x.StehtAmHandelsort)) break;
                    sim.Tick();
                }
                Pruefe.Wahr(zurueck && haus.Karren.All(x => !x.WartetAufAbfahrt && !x.Unterwegs && !x.StehtAmHandelsort), "alle waren am Platz und sind wieder daheim");
            }
            Pruefe.Wahr(daheim > 0, "am Hof musste einer warten");
        }),

        ("Karren wartet auf Abfahrt: am Halt erst mit gebuchter Heimfahrt, bis er losfährt", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            Ok(Los(w, b));
            Ticken(sim, w.BuchungVon(karren)!.Ankunft + 5);
            Pruefe.Wahr(karren.StehtAmHandelsort && !karren.WartetAufAbfahrt, "am Halt ohne Befehl wartet er auf keine Abfahrt");
            // ein Pferdekarren kommt von Norden: Die Ausfahrt des Handkarrens muss warten (wie in MarktbuchungTests)
            var jetzt = sim.Zeit.VergangeneMinuten;
            var p = Haus(w, k, Norden, "Pferdekarren").Karren[0];
            w.KarrennummerGeben(p);
            var teil = new Strassenteil(0, true, 38.5, 0, true, 0, 0, 38.5, 10.5, 0, false) { AmRing = true };
            w.Marktbuchungen.Eintragen(p, new Marktbuchung
            {
                Karrennummer = p.Karrennummer, Klasse = Karrenklasse.Pferdekarren, Art = Buchungsart.DurchfahrtHin, Start = Fahrziel.Betrieb(p.Heimat), Ziel = Fahrziel.Hafen, Ankunft = jetzt + 200,
                Abfahrt = jetzt + 1, Fenster = new[] { Marktbuchungen.Fenster(teil, 1 / p.Daten.MeterJeMinute, jetzt + 10, Karrenmasse.Von(Karrenklasse.Pferdekarren), 10.5) },
            });
            Ok(w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 })), "wartet und fährt um");
            var ab = w.BuchungVon(karren)!.HaltBis!.Value;
            Pruefe.Wahr(karren.WartetAufAbfahrt && karren.ZustandText(sim.Zeit).EndsWith($", fährt um {Uhr(ab)} heim", StringComparison.Ordinal), karren.ZustandText(sim.Zeit));
            Durch(sim, ab);
            Pruefe.Wahr(karren.Unterwegs && !karren.WartetAufAbfahrt, "losgefahren");
            Durch(sim, w.BuchungVon(karren)?.Daheim ?? ab + 200);
            Pruefe.Wahr(!karren.Unterwegs && !karren.WartetAufAbfahrt, "daheim");
        }),
    };
}
