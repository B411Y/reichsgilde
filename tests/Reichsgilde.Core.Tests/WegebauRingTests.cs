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
        ("Wegbelag Köln: hin im alten und zurück im neuen Jahr – jedes Jahr zählt nur die Fahrt, die es gab, am gebuchten Halt", () =>
        {
            var (sim, w, k) = MarktbuchungLadenTests.MitWegebau();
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

        ("Wegbelag Köln: Ersparnis und Austritt zählen jede Fahrt auf ihrem eigenen Weg", () =>
        {
            var (_, w, k) = MarktbuchungLadenTests.MitWegebau();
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

        ("Wegbelag Köln: KI-Haus mit Hand- und Pferdekarren – für Ausbau und Antrag zählen die Wege beider Karren, hin und zurück", () =>
        {
            var (_, w, _) = MarktbuchungLadenTests.MitWegebau();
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
