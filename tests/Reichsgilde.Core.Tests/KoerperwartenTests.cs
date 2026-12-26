namespace Reichsgilde.Core.Tests;

/// <summary>Die Körper der Völker werden hinter dem Ladebildschirm gebacken (am Quelltext, die Abläufe selbst brauchen Godot).</summary>
public static class KoerperwartenTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Körper warten: nur solange etwas offen und die Grenze nicht erreicht ist", () =>
        {
            const ulong grenze = Koerperwarteregel.Hoechstens;
            Pruefe.Wahr(Koerperwarteregel.Weiter(true, 0) && Koerperwarteregel.Weiter(true, grenze - 1), "unter der Grenze wird gewartet");
            Pruefe.Wahr(!Koerperwarteregel.Weiter(true, grenze) && !Koerperwarteregel.Weiter(true, grenze + 500), "an der Grenze geht das Laden weiter");
            Pruefe.Wahr(!Koerperwarteregel.Weiter(false, 0), "nichts offen: kein Warten");
        });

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
