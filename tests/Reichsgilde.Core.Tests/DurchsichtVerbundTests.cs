using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>Code-Durchsicht Nr. 1351: Zwei gleichnamige Flüsse am selben See brechen die Verbundliste der Werkstatt nicht.</summary>
static class DurchsichtVerbundTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static Kartenort O(double x, double z) => new(x, z);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Durchsicht 1351: Zwei gleichnamige Flüsse am selben See ergeben zwei Verbünde", () =>
        {
            var e = Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);
            e.SeeAnlegen(new[] { O(-60, -40), O(60, -40), O(60, -8), O(-60, -8) }, "see", "Probesee");
            e.FlussAnlegen(new[] { O(-150, 0), O(-100, 0), O(-30, 0) }, "fluss", 12, "Arm");
            e.FlussAnlegen(new[] { O(150, 0), O(100, 0), O(30, 0) }, "fluss", 12, "Arm");
            var verbuende = e.Gelaendeform.Wasser.Verbuende;
            Pruefe.Gleich(2, verbuende.Count, "Aufbau: beide Arme am See");
            Pruefe.Gleich(2, Verbundliste.Bereiche(verbuende).Count, "zwei Einträge");
        }),
    };
}
