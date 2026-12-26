using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Beschädigte Spielstände (Spielstandpruefung.cs), die Ursache beim Speichern und die eine Meldung beim Ausbau eines Rivalen.</summary>
static class StabilNachleseTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Spielstand: ein echter Stand ist vollständig, {} und fehlende Teile sind beschädigt", () =>
        {
            var (sim, spieler) = Partie();
            var json = Speicherung.Speichern(sim, spieler);
            Pruefe.Wahr(Spielstandpruefung.Vollstaendig(json), "echter Stand gilt als beschädigt");
            foreach (var kaputt in new[] { "{}", "", "[]", json[..(json.Length / 2)], Speicherung.Speichern(sim), Ohne(json, "Wirtschaft"), Ohne(json, "Gespeichert"), Ohne(json, "Format") })
                Pruefe.Wahr(!Spielstandpruefung.Vollstaendig(kaputt), "gilt als vollständig: " + kaputt[..Math.Min(60, kaputt.Length)]);
        }),
        ("Speichern: Ursache nur nennen, wenn sie feststeht", () =>
        {
            Pruefe.Wahr(Dateiersetzen.Grund(new UnauthorizedAccessException()).Contains("schreibgeschützt"), "Schreibschutz");
            Pruefe.Gleich("", Dateiersetzen.Grund(new IOException("irgendwas")));
            var ordner = Directory.CreateTempSubdirectory("rg-voll-").FullName;
            try
            {
                var fehler = Dateiersetzen.Schreiben(Path.Combine(ordner, "s.json"), () => "lang", (neu, _) => File.WriteAllText(neu, "l"));
                Pruefe.Wahr(Dateiersetzen.Grund(fehler!).Contains("voll"), "volle Platte");
            }
            finally { Directory.Delete(ordner, true); }
        }),
        ("Rivale: sein Ausbau steht nur einmal im Verlauf", () =>
        {
            var (sim, _) = Partie();
            var w = sim.Wirtschaft!;
            var rivale = w.Rivalen.Single();
            var betrieb = w.Betriebe.First(b => b.Konto == rivale.Konto && b.InDerStadt && b.Artdaten.Ausbau is not null);
            rivale.Konto.GradSetzen(betrieb.Artdaten.Beruf, 5);
            rivale.Konto.Investition(-50_000);
            var (vorher, name) = (w.Meldungsverlauf.Count, betrieb.Name);
            var befehlen = rivale.GetType().GetMethod("Befehlen", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            Pruefe.Wahr((bool)befehlen.Invoke(rivale, new object[] { new BetriebAusbauen(name), $"baut {name} aus" })!, rivale.Entscheidungen[0]);
            var neu = w.Meldungsverlauf.Skip(vorher).Where(m => m.Text.Contains(name)).ToList();
            Pruefe.Gleich(1, neu.Count, string.Join(" | ", neu.Select(m => m.Text)));
            Pruefe.Wahr(rivale.Entscheidungen[0].Contains($"baut {name} aus"), "die KI merkt sich den Zug nicht mehr");
        }),
    };

    private static (Simulation, Konto) Partie() => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Zufallsstartwert = 4711, Siegbedingung = Siegbedingung.Endlos },
        Wirtschaftsdaten.AusJson(Datenpfad.MitSchiffshandel()), new NeuePartie(Startvermoegen: 60_000, Rivalen: 1, Beruf: "Schmied"),
        karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    private static string Ohne(string json, string feld)
    {
        var o = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        Pruefe.Wahr(o.Remove(feld), "Feld fehlt: " + feld);
        return o.ToJsonString();
    }
}
