using Reichsgilde;

/// <summary>Wann beim Beenden nicht mehr gewartet wird (Beendenregel.cs).</summary>
static class BeendenregelTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Beenden: ohne laufende Arbeit sofort", () => Pruefe(Beendenregel.Jetzt(0, false, false, false), true)),
        ("Beenden: während des Ladens wird gewartet, höchstens 15 s", () =>
        {
            Pruefe(Beendenregel.Jetzt(14.9, true, false, true), false);
            Pruefe(Beendenregel.Jetzt(15, true, true, true), true);
        }),
        ("Beenden: Nachbacken hält im laufenden Spiel nur kurz auf (unter 0,5 s)", () =>
        {
            Pruefe(Beendenregel.Jetzt(0.3, false, true, false), false);
            Pruefe(Beendenregel.Jetzt(0.4, false, true, false), true);
            Pruefe(Beendenregel.Jetzt(10, false, true, true), false); // Wunsch beim Laden: das Nachbacken wird abgewartet
            Pruefe(Beendenregel.Nachbacken < 0.5, true);
        }),
        ("Beenden: Die Schlange der Arbeitsfäden wird geleert, nach dem Vorladen und vor Quit (Hänger in Godot, #126038)", () =>
        {
            var skripte = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "scripts");
            var beenden = File.ReadAllText(Path.Combine(skripte, "Fenster.Beenden.cs"));
            Pruefe(beenden.Contains("highPriority: false"), true); // mit hoher Dringlichkeit überholt der Auftrag die Schlange
            Reihenfolge(beenden, "RenderLoopEnabled = false", "= LetzterAuftrag()", "WaitForTaskCompletion(letzter)", "baum.Quit(");
            var fenster = File.ReadAllText(Path.Combine(skripte, "Fenster.cs"));
            Reihenfolge(fenster, "void _ExitTree()", "Vorladen.AllesAbholen()", "SchlangeLeeren()", "GC.Collect()");
        }),
    };

    private static void Reihenfolge(string code, params string[] stellen)
    {
        var ab = 0;
        foreach (var stelle in stellen)
        {
            ab = code.IndexOf(stelle, ab, StringComparison.Ordinal);
            if (ab < 0) throw new Exception($"„{stelle}“ fehlt oder steht an der falschen Stelle");
        }
    }

    private static void Pruefe(bool ist, bool soll)
    {
        if (ist != soll) throw new Exception($"erwartet {soll}, ist {ist}");
    }
}
