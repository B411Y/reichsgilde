namespace Reichsgilde.Core.Tests;

/// <summary>Die Körper der Völker werden hinter dem Ladebildschirm gebacken (am Quelltext, die Abläufe selbst brauchen Godot).</summary>
public static class KoerperwartenTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Körper warten: neue Partie und Spielstand warten vor dem Ende des Ladebildschirms", () =>
        {
            var einzug = UmzugKameraTests.Skript("Hauptszene.Einzug.cs");
            var abwarten = UmzugKameraTests.Methode(einzug, "private async Task EinzugAbwarten(");
            var warten = abwarten.IndexOf("await KoerperAbwarten();", StringComparison.Ordinal);
            Pruefe.Wahr(warten >= 0 && warten < abwarten.IndexOf("Fortschritt(1f", StringComparison.Ordinal), "Einzug wartet auf die Körper, ehe der Balken voll ist");

            var aufbau = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.cs"), "private async Task PartieSchritteAufbauen(");
            warten = aufbau.IndexOf("await KoerperAbwarten();", StringComparison.Ordinal);
            Pruefe.Wahr(warten >= 0 && warten < aufbau.IndexOf("SetProcess(true);", StringComparison.Ordinal), "Spielstand: gewartet wird, ehe die Zeit laufen kann");
        });
    }
}
