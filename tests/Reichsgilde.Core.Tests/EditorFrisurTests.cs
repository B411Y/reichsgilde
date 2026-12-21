using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

static class EditorFrisurTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Editor: Die gewählte Frisur erreicht das Oberhaupt, ohne Wahl bleibt das Gen frei", () =>
        {
            var neu = new NeuePartie(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Frau);
            var wahl = new EditorWahl(neu.Volk, neu.Geschlecht);
            Pruefe.Wahr(wahl.Gene.All(g => g.Gen != "frisur"), "Ohne Wahl");
            var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            for (var index = 0; index < 10; index++)
            {
                wahl.Frisur = (index * 256 + 128) / 10;
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, wahl.Uebernehmen(neu));
                var person = sim.Wirtschaft!.Familien.Von(spieler)!.Oberhaupt;
                Pruefe.Gleich(index, person.Erbgut.SichtbarerWert("frisur") * 10 / 256);
            }
            wahl.Frisur = 256;
            Pruefe.Wahr(wahl.Fehler(neu.Volk, neu.Geschlecht) != null, "Frisurbereich");
        });
    }
}
