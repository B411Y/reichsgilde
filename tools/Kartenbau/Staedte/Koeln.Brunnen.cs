using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Staedte;

// Köln: Die Ziehbrunnen in den Gassen (feste Sonderbauten, Nutzer 14.12.2026: Spieler bauen keine Brunnen, sie stehen nur auf der Karte).

public sealed partial class Koeln
{
    /// <summary>
    /// Neun Ziehbrunnen (Baustein <c>ziehbrunnen</c>, 2,4 × 2,1 m) an den Rändern der Gassen, die Front zur Gasse. Die Plätze hat Astra aus dem
    /// Gassennetz berechnet (<c>brunnen/plaetze_2.csv</c>, Standort suchen auf einem 25-cm-Raster, mindestens 29 m zwischen zwei Brunnen): Sie
    /// verkürzen den Weg zum Wasser, der Median von den Häusern zum nächsten Wasser sinkt von etwa 67 auf 41 m. Die drei Marktbrunnen im Modell
    /// des Marktplatzes bleiben, auf ihre Plätze kommt kein weiterer.
    /// </summary>
    private static readonly (string Name, string Weg, double X, double Z, double Drehung)[] Ziehbrunnen =
    {
        ("Brunnen Hohe Straße Süd", "Hohe Straße", -29.5, 10.0, 270.0),
        ("Brunnen Trankgasse", "Trankgasse", -1.5, -57.5, 180.0),
        ("Brunnen Bayenstraße", "Bayenstraße", -3.5, 61.5, 180.0),
        ("Brunnen Wollgasse", "Wollgasse", -66.5, 28.5, 99.5),
        ("Brunnen Hohe Straße Nord", "Hohe Straße", -29.5, -122.25, 270.0),
        ("Brunnen Brückenstraße", "Brückenstraße", 12.25, 12.5, 180.0),
        ("Brunnen Rheingasse", "Rheingasse", 27.5, 41.0, 90.0),
        ("Brunnen Hohe Straße Mitte", "Hohe Straße", -29.5, 41.0, 270.0),
        ("Brunnen Unter Fettenhennen", "Unter Fettenhennen", 32.5, -94.0, 204.8),
    };

    /// <summary>Setzt die Ziehbrunnen; nach den Wegen und Wahrzeichen, vor den Bauzonen (die Zonen sparen sie aus). Ein Brunnen, der nicht frei steht, wird gemeldet.</summary>
    private void ZiehbrunnenSetzen()
    {
        var n = 0;
        foreach (var (name, weg, x, z, drehung) in Ziehbrunnen)
        {
            if (!Frei(Rechteck(P(x, z), 2.4, 2.1, drehung), 0.3, 3, 1))
                Console.WriteLine($"   Ziehbrunnen {name} ({weg}): nicht frei");
            Haus("ziehbrunnen", name, x, z, drehung, "Ziehbrunnen" + ++n);
        }
    }
}
