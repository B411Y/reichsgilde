using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Das Vorwärmen hinter dem Ladebild speichert einmal ins Leere: Das darf die Partie nicht verändern.</summary>
static class SpeichernVorwaermenTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Speichern liest nur: Uhr, Zufall und Verlauf laufen danach wie ohne", () =>
        {
            var (mit, mitSpieler) = Partie();
            var (ohne, ohneSpieler) = Partie();
            var minute = mit.Zeit.VergangeneMinuten;
            Speicherung.Speichern(mit, mitSpieler);
            Pruefe.Gleich(minute, mit.Zeit.VergangeneMinuten);
            for (var i = 0; i < 2000; i++) { mit.Tick(); ohne.Tick(); }
            var zeitpunkt = new DateTime(2026, 1, 1);
            Pruefe.Gleich(Speicherung.Speichern(ohne, ohneSpieler, zeitpunkt), Speicherung.Speichern(mit, mitSpieler, zeitpunkt));
        }),
    };

    private static (Simulation, Konto) Partie() => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Zufallsstartwert = 4711, Siegbedingung = Siegbedingung.Endlos },
        Wirtschaftsdaten.AusJson(Datenpfad.MitSchiffshandel()), new NeuePartie(Startvermoegen: 60_000, Rivalen: 3, Beruf: "Schmied"),
        karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
}
