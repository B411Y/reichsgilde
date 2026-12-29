using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>Der Verkehr auf den Wegen einer Karte mit Ringfahrbahn (Köln): Jede Fahrt zählt auf dem Weg, den der Karren wirklich nahm – Art, Halt und Richtung.</summary>
static class WegebauRingTests
{
    static string Wege(IEnumerable<IReadOnlyList<Fahrtstueck>> wege) => string.Join(" | ", wege.Select(w => string.Join(",", w.Select(s => $"{s.Weg}:{s.Stelle:0.0}:{s.Laenge:0.0}"))));
    static string Liste(List<FahrtartStand>? s, Betrieb b) => string.Join(" ", (s ?? new()).Where(f => f.Betrieb == b.Name).Select(f => $"{f.Art}/{f.Markt ?? "Hafen"}/{f.Halt}/{(f.Zurueck ? "zurück" : "hin")}×{f.Anzahl}"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Wegbelag am Ringplatz: hin im alten und zurück im neuen Jahr – jedes Jahr zählt nur die Fahrt, die es gab, am gebuchten Halt", () =>
        {
            var (sim, w, k) = MarktbuchungLadenTests.MitWegebau(Ringpruefkarte.Neu());
            var b = Haus(w, k, Sueden);
            Besetzen(w, Haus(w, k, Westen).Karren[0], w.MarktwegVon(b, "Handkarren")!.Halt); // sein gewöhnlicher Stellplatz ist besetzt: er hält an einem anderen
            Ok(Los(w, b));
            var halt = w.BuchungVon(b.Karren[0])!.Halt!.Value;
            Pruefe.Wahr(halt >= 4 && halt != w.MarktwegVon(b, "Handkarren")!.Halt, $"Halt {halt}");
            Ticken(sim, Um(sim, 6, tage: 1));
            var stand = w.Wegebau.Sichern(_ => 0)!;
            Pruefe.Gleich($"Handkarren/{Heumarkt}/{halt}/hin×1", Liste(stand.FahrtenArtVorjahr, b));
            Pruefe.Gleich("", Liste(stand.FahrtenArt, b));
            var hin = w.HalteVon(b, "Handkarren").Single(h => h.Halt == halt).Hin.Stuecke;
            Pruefe.Gleich(Wege(new[] { hin }), Wege(w.Wegebau.GefahreneWegeVorjahr(b)));

            Ok(w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 })));
            sim.Tick();
            stand = w.Wegebau.Sichern(_ => 0)!;
            Pruefe.Gleich($"Handkarren/{Heumarkt}/{halt}/zurück×1", Liste(stand.FahrtenArt, b));
        }),

        ("Wegbelag am Ringplatz: Ist der Heumarkt voll, zählt die Fahrt zum Alten Markt und zurück – im Vorjahr, im Verkehr, in der Ersparnis, für die KI und nach dem Laden", () =>
        {
            var (sim, w, k) = MarktbuchungLadenTests.MitWegebau(Ringpruefkarte.Neu());
            var b = Haus(w, k, Schaenke);
            foreach (var halt in new[] { 4, 5, 6 }) Besetzen(w, Haus(w, k, halt == 6 ? Westen : Sueden).Karren[0], halt);
            var (gewohnt, anderer) = (w.MarktwegVon(b, "Handkarren")!, w.AndererMarktVon(b, "Handkarren")!);
            Pruefe.Gleich((Heumarkt, AlterMarkt), (gewohnt.Ziel.Kennung, anderer.Ziel.Kennung));

            w.KarrenAutomatisch = true;
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, new Dictionary<string, int>(), new Dictionary<string, int> { ["Eisen"] = 5 })));
            Pruefe.Gleich((AlterMarkt, KarrenZustand.ZumMarkt), (b.Karren[0].MarktKennung!, b.Karren[0].Zustand));
            while (b.Karren[0].Zustand != KarrenZustand.AmBetrieb) sim.Tick();
            w.KarrenAutomatisch = false; // nur diese eine Fahrt
            var erwartet = $"Handkarren/{AlterMarkt}/-1/hin×1 Handkarren/{AlterMarkt}/-1/zurück×1";
            Pruefe.Gleich(erwartet, Liste(w.Wegebau.Sichern(_ => 0)!.FahrtenArt, b));
            Ticken(sim, Um(sim, 6, tage: 1));

            // Straßenstücke, die nur der Weg zum Alten Markt bzw. nur der gewohnte zum Heumarkt nimmt
            List<(int Weg, int Stueck)> Stuecke(Handelsweg h) => h.Hin.Stuecke.Concat(h.Zurueck.Stuecke).Where(x => x.Weg >= 0 && x.Art == Fahrbahn.Strasse)
                .Select(x => (x.Weg, w.Wegebau.StueckBei(x.Weg, x.Stelle))).Distinct().OrderBy(x => x).ToList();
            var (eigen, fremd) = (Stuecke(anderer).Except(Stuecke(gewohnt)).ToList(), Stuecke(gewohnt).Except(Stuecke(anderer)).ToList());
            Pruefe.Wahr(eigen.Count > 0 && fremd.Count > 0, $"eigene Stücke {eigen.Count}, andere {fremd.Count}");
            // zusammenhängende Läufe: Ein einzelnes Stück spart weniger als eine ganze Minute
            static List<(int Weg, int Von, int Bis)> Laeufe(List<(int Weg, int Stueck)> s)
            {
                var l = new List<(int Weg, int Von, int Bis)>();
                foreach (var (weg, i) in s)
                    if (l.Count > 0 && l[^1].Weg == weg && l[^1].Bis == i - 1) l[^1] = l[^1] with { Bis = i };
                    else l.Add((weg, i, i));
                return l;
            }
            void Stimmt(Stadtwirtschaft x, Konto konto, Betrieb haus, string wann)
            {
                Pruefe.Gleich(erwartet, Liste(x.Wegebau.Sichern(_ => 0)!.FahrtenArtVorjahr, haus), wann);
                Pruefe.Gleich(2, x.Wegebau.FahrtenVorjahr(haus.Name), wann);
                Pruefe.Gleich(Wege(new[] { anderer.Hin.Stuecke, anderer.Zurueck.Stuecke }), Wege(x.Wegebau.GefahreneWegeVorjahr(haus)), wann);
                // nur die Karren: Grundverkehr und Fußgänger zählen überall
                var karren = x.Wegebau.Sichern(_ => 0)!.Wege.Select(z => z.SelectMany(l => Enumerable.Repeat(l.Karren, l.Anzahl)).ToList()).ToList();
                double Verkehr(IEnumerable<(int Weg, int Stueck)> s) => s.Sum(i => karren[i.Weg][i.Stueck]);
                double Sparen(List<(int Weg, int Stueck)> s) => Laeufe(s).Sum(l => x.Wegebau.ErsparteMinutenJeJahr(konto, l.Weg, l.Von, l.Bis, Belagstufe.Pflaster));
                Pruefe.Wahr(Verkehr(eigen) > 0 && Verkehr(fremd) == 0, $"{wann}: Verkehr zum Alten Markt {Verkehr(eigen):0.00}, zum Heumarkt {Verkehr(fremd):0.00}");
                Pruefe.Wahr(Sparen(eigen) > 0 && Sparen(fremd) == 0, $"{wann}: Ersparnis zum Alten Markt {Sparen(eigen):0.00}, zum Heumarkt {Sparen(fremd):0.00}");
            }
            Stimmt(w, k, b, "im neuen Jahr");
            var datum = new DateTime(2026, 1, 1);
            var (kopie, k2) = Speicherung.Laden(Speicherung.Speichern(sim, k, datum));
            var w2 = kopie.Wirtschaft!;
            var b2 = w2.BetriebMitName(b.Name)!;
            w2.WegeFuerTestSetzen(b2, Schaenke);
            Stimmt(w2, k2, b2, "nach dem Laden");
            foreach (var (x, konto, haus) in new[] { (w, k, b), (w2, k2, b2) })
                Pruefe.Gleich(Wege(new[] { anderer.Hin.Stuecke, anderer.Zurueck.Stuecke }), Wege(x.KiAnmelden(konto).EigeneStrecken(haus)), "KI: Ausbau und Antrag");
        }),

        ("Wegbelag am Ringplatz: Ersparnis und Austritt zählen jede Fahrt auf ihrem eigenen Weg", () =>
        {
            var (_, w, k) = MarktbuchungLadenTests.MitWegebau(Ringpruefkarte.Neu());
            var b = Haus(w, k, Westen);
            var nur = w.HalteVon(b, "Handkarren").First(h => h.Halt == 4); // Rheingasse Nord, nicht sein gewöhnlicher Halt
            var gewohnt = w.MarktwegVon(b, "Handkarren")!;
            Pruefe.Wahr(gewohnt.Halt != 4, $"gewöhnlich Halt {gewohnt.Halt}");
            // Straßen, die nur die eine bzw. nur die andere Fahrt nimmt; jede ganz gepflastert
            HashSet<int> Strassen(IEnumerable<Fahrtstueck> s) => s.Where(x => x.Weg >= 0).Select(x => x.Weg).ToHashSet();
            var (eigen, fremd) = (Strassen(nur.Hin.Stuecke), Strassen(gewohnt.Hin.Stuecke.Concat(gewohnt.Zurueck.Stuecke)));
            var gemeinsam = eigen.Intersect(fremd).ToList();
            eigen.ExceptWith(gemeinsam);
            fremd.ExceptWith(gemeinsam);
            Pruefe.Wahr(eigen.Count > 0 && fremd.Count > 0, $"eigene Straßen {eigen.Count}, andere {fremd.Count}");
            for (var i = 0; i < 500; i++) w.Wegebau.FahrtZaehlen(b, fahrt: new Fahrtart(Karrenklasse.Handkarren, Heumarkt, 4, false));
            w.Wegebau.Jahresende();
            double Sparen(IEnumerable<int> wege) => wege.OrderBy(x => x).Sum(x => w.Wegebau.ErsparteMinutenJeJahr(k, x, 0, w.Wegebau.StueckBei(x, 1e6), Belagstufe.Pflaster));
            Pruefe.Wahr(Sparen(eigen) > 0 && Sparen(fremd) == 0, $"gefahrener Weg {Sparen(eigen):0.0}, gewöhnlicher {Sparen(fremd):0.0}");
        }),

        ("Wegbelag am Ringplatz: KI-Haus mit Hand- und Pferdekarren – für Ausbau und Antrag zählen die Wege beider Karren, hin und zurück", () =>
        {
            var (_, w, _) = MarktbuchungLadenTests.MitWegebau(Ringpruefkarte.Neu());
            var konto = w.KontoEroeffnen("Haus Rivale", startvermoegen: 100_000);
            var ki = w.KiAnmelden(konto);
            var b = Haus(w, konto, Norden);
            Ok(w.Ausfuehren(konto, new KarrenKaufen(b.Name, "Pferdekarren")));
            var beide = new[] { "Handkarren", "Pferdekarren" }.SelectMany(t => new[] { w.Fahrten(b, t)!.Value.Hin, w.Fahrten(b, t)!.Value.Zurueck }).ToList();
            Pruefe.Gleich(Wege(beide), Wege(ki.EigeneStrecken(b)));
            // nach einem Jahr zählen die gefahrenen Wege
            w.Wegebau.FahrtZaehlen(b, fahrt: new Fahrtart(Karrenklasse.Pferdekarren, Heumarkt, 2, true));
            w.Wegebau.Jahresende();
            Pruefe.Gleich(Wege(new[] { w.HalteVon(b, "Pferdekarren").Single(h => h.Halt == 2).Zurueck.Stuecke }), Wege(ki.EigeneStrecken(b)));
        }),
    };
}
