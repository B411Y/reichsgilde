using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Köln: Der Duffesbach mündet auf der Höhe des Rheins (Nutzer 09.12.2026, Wasser W1–W5 nach Empfehlung). Vorher lag sein Spiegel bis zur Mündung auf
/// −0,45 m, der Rhein auf −1,00 m, und die Darstellung ließ die Fläche des Baches 0,55 m hinabfallen; jetzt senkt das Stadtskript das Gelände unter den
/// letzten rund 30 m (<c>Koeln.DuffesbachBett</c>), und der Spiegel sinkt von selbst.
/// </summary>
static class DuffesbachBettTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Duffesbach: Spiegel an der Mündung höchstens 0,1 m über dem Rhein, nichts fällt bergauf, Spiegel fällt nie", () =>
        {
            var datenordner = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(datenordner, "katalog.json"));
            var e = Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte("koeln")), katalog);
            var bach = e.Wasserform.Laeufe.Single(l => l.Name == "Duffesbach");
            var rhein = e.Wasserform.Laeufe.Single(l => l.Name == "Rhein");
            var ende = bach.Punkte[^1];
            var rheinSpiegel = rhein.Punkte.OrderBy(p => Math.Abs(p.Ort.Z - ende.Ort.Z)).First().Spiegel;
            Pruefe.Wahr(ende.Spiegel - rheinSpiegel <= 0.1, $"Bach {ende.Spiegel:0.00} m, Rhein {rheinSpiegel:0.00} m");
            Pruefe.Wahr(bach.Punkte.Zip(bach.Punkte.Skip(1)).All(z => z.Second.Spiegel <= z.First.Spiegel + 1e-9), "der Spiegel steigt nie");
            Pruefe.Wahr(bach.GroessterEinschnitt < Wasserform.Schluchtgrenze, $"Einschnitt {bach.GroessterEinschnitt:0.00} m unter der Hinweisgrenze");
            Pruefe.Wahr(!e.HatFehler, "keine Fehler der Kartenprüfung");
        }),
    };
}
