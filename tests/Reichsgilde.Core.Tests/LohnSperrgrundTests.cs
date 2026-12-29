using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Sperrgründe von Lohnstufe und Prämie: Das Personalbuch (<c>game/scripts/PersonalAnzeige.cs</c>) zeigt sie als Zeile und lässt die
/// zweite weg, wenn schon die Lohnstufen gesperrt sind – das gilt nur, solange die Prämie dann denselben Grund nennt.
/// </summary>
static class LohnSperrgrundTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Ohne Werkstattregeln: Prämie nennt denselben Grund wie die Lohnstufe", () =>
        {
            var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: daten);
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Haus Fuchs", startvermoegen: 1000);
            var b = w.BetriebEroeffnen("Wache am Tor", Betriebsart.Wachhaus, k, startkarren: "");
            var lohn = w.Werkstaetten.LohnstufeVerboten(b);
            Pruefe.Wahr(lohn is not null, "Das Wachhaus hat keine Lohnstufen.");
            Pruefe.Gleich(lohn!.Replace("Lohnstufen", "Prämien"), w.Werkstaetten.PraemieVerboten(b)!);
        });
    }
}
