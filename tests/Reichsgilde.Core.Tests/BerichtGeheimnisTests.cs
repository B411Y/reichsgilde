using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

static class BerichtGeheimnisTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Gerichtstag: Drei Häuser sehen das Urteil, jeden Spitzelbericht nur sein Auftraggeber – vor und nach dem Laden", SichtJeHaus);
    }

    static void SichtJeHaus()
    {
        var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte());
        var berufe = Startaufstellung.Berufe(daten);
        var menschen = new[]
        {
            new Spielerhaus("Kranich", Beruf: berufe[0], Kennung: "eins"),
            new Spielerhaus("Falkner", Beruf: berufe[1], Kennung: "zwei"),
            new Spielerhaus("Otter", Beruf: berufe[2], Kennung: "drei"),
        };
        var sim = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 7, Siegbedingung = Siegbedingung.Endlos },
            daten, new NeuePartie(Startvermoegen: 50000, Rivalen: 0, Menschen: menschen)).Simulation;
        var w = sim.Wirtschaft!;
        var a = sim.Menschen[0].Konto;
        var b = sim.Menschen[1].Konto;
        var spur = w.Justiz.TatMelden(b, Vergehen.Bestechung, "Ratsherr", 200)!;
        w.Justiz.BeweisGeben(a, spur);
        Pruefe.Wahr(w.Ausfuehren(a, new Anklagen(b.Inhaber)).Erfolg, "Anklage");
        Pruefe.Wahr(w.Ausfuehren(a, new SpitzelAnsetzen(b.Inhaber)).Erfolg, "Erster Spitzel");
        Pruefe.Wahr(w.Ausfuehren(b, new SpitzelAnsetzen(a.Inhaber)).Erfolg, "Zweiter Spitzel");
        var ratsherr = w.Rat.Ratsherren[0];
        Pruefe.Wahr(w.Ausfuehren(a, new SpitzelAnsetzen(ratsherr.Kennung)).Erfolg, "Spitzel auf den Ratsherrn");
        w.Justiz.Gerichtstag();

        var urteil = w.Justiz.LetzteUrteile.Single().Text;
        void Pruefen(Simulation partie)
        {
            var gericht = partie.Wirtschaft!.Justiz;
            Pruefe.Gleich(3, partie.Menschen.Count);
            var spitzel = new[] { 2, 1, 0 }; // Kranich: Haus und Ratsherr, Falkner: Haus, Otter: keiner
            for (var i = 0; i < 3; i++)
            {
                var haus = partie.Menschen[i].Konto;
                var zeilen = gericht.LetzterGerichtstagFuer(haus);
                Pruefe.Gleich(1 + spitzel[i], zeilen.Count);
                Pruefe.Gleich(urteil, zeilen[0]);
                Pruefe.Wahr(zeilen.Skip(1).All(z => z.StartsWith($"Der Spitzel von {haus.Inhaber} berichtet", StringComparison.Ordinal)),
                    "Nur der eigene Spitzel darf zu lesen sein");
            }
            Pruefe.Wahr(gericht.LetzterGerichtstagFuer(partie.Menschen[0].Konto)[2].Contains(ratsherr.Name), "Bericht über den Ratsherrn");
        }

        Pruefen(sim);
        var json = Speicherung.Speichern(sim, a);
        var (geladen, _) = Speicherung.Laden(json);
        Pruefen(geladen);

        // Das Feld selbst (die Sollwerttests vergleichen ohne es): öffentlich = null, sonst die Kontonummer; noch einmal gespeichert dasselbe.
        var nummern = w.Konten.ToList();
        var soll = $"[null,{nummern.IndexOf(a)},{nummern.IndexOf(b)},{nummern.IndexOf(a)}]";
        static JsonObject Justiz(string stand) => JsonNode.Parse(stand)!["Wirtschaft"]!["Justiz"]!.AsObject();
        Pruefe.Gleich(soll, Justiz(json)["GerichtstagEmpfaenger"]!.ToJsonString());
        Pruefe.Gleich(soll, Justiz(Speicherung.Speichern(geladen, geladen.Menschen[0].Konto))["GerichtstagEmpfaenger"]!.ToJsonString());

        // Eine Liste, die nicht zu den Zeilen passt, verrät nichts.
        var kurz = JsonNode.Parse(json)!;
        kurz["Wirtschaft"]!["Justiz"]!["GerichtstagEmpfaenger"]!.AsArray().RemoveAt(0);
        var (falsch, _) = Speicherung.Laden(kurz.ToJsonString());
        Pruefe.Gleich(0, falsch.Wirtschaft!.Justiz.LetzterGerichtstagFuer(falsch.Menschen[0].Konto).Count);

        var alt = JsonNode.Parse(json)!;
        var justiz = alt["Wirtschaft"]!["Justiz"]!.AsObject();
        Pruefe.Wahr(justiz.Remove("GerichtstagEmpfaenger"), "Empfängerliste fehlt");
        var (ohneZuordnung, _) = Speicherung.Laden(alt.ToJsonString());
        foreach (var mensch in ohneZuordnung.Menschen)
            Pruefe.Gleich(0, ohneZuordnung.Wirtschaft!.Justiz.LetzterGerichtstagFuer(mensch.Konto).Count);
    }
}
