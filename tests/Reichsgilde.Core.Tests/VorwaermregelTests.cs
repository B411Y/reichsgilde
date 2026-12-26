using Reichsgilde;

/// <summary>Das Vorwärmen hinter dem Ladebild (game/scripts/Vorwaermregel.cs, Hauptszene.ErsteBilderAbwarten).</summary>
public static class VorwaermregelTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Vorwärmen: nie Schluss vor dem dritten Bild, danach immer nach fünf Sekunden", () =>
        {
            // Dauer je Bild → so viele Bilder; keines davon gilt als kurz
            foreach (var (dauer, erwartet) in new[] { (60_000UL, 3), (5001UL, 3), (2600UL, 3), (1700UL, 3), (1000UL, 6), (50UL, 101) })
                if (Bilder(dauer) is var bilder && bilder != erwartet)
                    throw new Exception($"Bei {dauer} ms je Bild endet das Vorwärmen nach {bilder} statt {erwartet} Bildern.");
        });

        yield return ("Vorwärmen: drei kurze Bilder in Folge genügen", () =>
        {
            if (!Vorwaermregel.Fertig(9, 3, 400)) throw new Exception("Drei kurze Bilder beenden das Vorwärmen nicht.");
            if (Vorwaermregel.Fertig(9, 2, 400)) throw new Exception("Zwei kurze Bilder beenden das Vorwärmen schon.");
        });
    }

    /// <summary>Die Schleife der Hauptszene mit gleich langen Bildern, von denen keines kurz ist.</summary>
    static int Bilder(ulong dauer)
    {
        for (var bild = 0; bild < 300; bild++)
            if (Vorwaermregel.Fertig(bild, 0, (ulong)(bild + 1) * dauer)) return bild + 1;
        throw new Exception($"Bei {dauer} ms je Bild endet das Vorwärmen nicht.");
    }
}
