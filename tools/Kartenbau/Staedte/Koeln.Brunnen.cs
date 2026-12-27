using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Staedte;

// Köln: Die Ziehbrunnen in den Gassen (feste Sonderbauten, Nutzer 14.12.2026: Spieler bauen keine Brunnen, sie stehen nur auf der Karte).

public sealed partial class Koeln
{
    // Die drei Märkte tragen ihren Brunnen im Modellaufbau. An der Gasse nur Standorte ab 50 m
    // Abstand zu jeder anderen Entnahmestelle am Brunnen, außerhalb der Domansicht.
    private static readonly (string Name, string Weg, double X, double Z, double Drehung)[] Ziehbrunnen =
    {
        ("Brunnen Trankgasse", "Trankgasse", -1.5, -57.5, 180.0),
        ("Brunnen Bayenstraße", "Bayenstraße", -20.0, 61.5, 180.0), // bis 27.12.2026 bei x = -3,5: zu nah am Brunnen des Heumarkts westlich der Rheingasse
        ("Brunnen Wollgasse", "Wollgasse", -66.5, 28.5, 99.5),
        ("Brunnen Hohe Straße Nord", "Hohe Straße", -29.5, -122.25, 270.0),
    };

    /// <summary>Setzt die Ziehbrunnen; nach den Wegen und Wahrzeichen, vor den Bauzonen (die Zonen sparen sie aus). Ein Brunnen, der nicht frei steht, wird gemeldet.</summary>
    private void ZiehbrunnenSetzen()
    {
        var n = 0;
        foreach (var (name, weg, x, z, drehung) in Ziehbrunnen)
        {
            if (!Frei(Rechteck(P(x, z), 2.4, 2.1, drehung), 0.3, 3, 1))
                throw new InvalidOperationException($"Ziehbrunnen {name} ({weg}): nicht frei");
            Haus("ziehbrunnen", name, x, z, drehung, "Ziehbrunnen" + ++n);
        }
    }
}
