using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Zeit;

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
        ("Beenden: Nach dem Wunsch steht die Zeit auch über den Jahreswechsel, der automatische Spielstand bleibt", () =>
        {
            Pruefe(JahreswechselGespeichert(wunschVor: int.MaxValue, einzug: false), true); // ohne Wunsch: gespeichert
            Pruefe(JahreswechselGespeichert(wunschVor: 3, einzug: false), false);
            Pruefe(JahreswechselGespeichert(wunschVor: 0, einzug: true), false); // der Einzug rechnet weiter, gespeichert wird trotzdem nicht
            Pruefe(Beendenregel.BildRechnen(true, false, false), false);
            Pruefe(Beendenregel.BildRechnen(true, false, true), true); // das Nachbacken wird abgewartet, also muss es auch weitergehen
            Pruefe(Beendenregel.ZeitLaeuft(true, true), true); // sonst bliebe das Laden auf dem ersten Takt stehen
        }),
        ("Beenden: Ab dem Wunsch bleibt der Taktstand stehen, nur der Einzug rechnet weiter", () =>
        {
            Pruefe(Taktstand(wunschVor: 3, einzug: false) == 3, true);
            Pruefe(Taktstand(wunschVor: 3, einzug: true) == 40, true);
        }),
        ("Beenden: Einbindung in Fenster, Hauptszene, Werkstatt und Menü (niedrige Dringlichkeit, Reihenfolge)", () =>
        {
            var skripte = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "scripts");
            string Lies(string datei) => File.ReadAllText(Path.Combine(skripte, datei));
            var beenden = Lies("Fenster.Beenden.cs");
            Pruefe(beenden.Contains("highPriority: false"), true); // mit hoher Dringlichkeit überholen die Marker die Schlange
            Reihenfolge(beenden, "Beendenregel.Jetzt(", "Schliesst = true", "baum.Paused = true", "RenderLoopEnabled = false", "Schlange.Pruefen()", "baum.Quit(");
            Reihenfolge(beenden, "void SchlangeLeeren()", "Schlange.VonVorn()", "Schlange.Pruefen()", "SchlangeMelden(");
            Reihenfolge(Lies("Fenster.cs"), "void _ExitTree()", "Vorladen.AllesAbholen()", "Callable.From(SchlangeLeeren).CallDeferred()", "GC.Collect()");
            Reihenfolge(Lies("Hauptszene.Stoerung.cs"), "void KernRechnen(", "Beendenregel.ZeitLaeuft(Fenster.WirdBeendet", "rechnen()");
            var werkstatt = Lies("Kartenwerkstatt.cs");
            Reihenfolge(werkstatt, "void _Ready()", "EntwurfZeigenSchritte(_entwurf), 0.106f, 0.532f, Geht)", "if (!Fenster.WirdBeendet) StartoptionenAusfuehren(");
            Reihenfolge(werkstatt, "bool SpeichernNach(", "if (Fenster.WirdBeendet) return false", "Dateiersetzen.Schreiben(");
            Reihenfolge(Lies("Hauptmenue.cs"), "Task SzeneHinterLadebild(", "Fenster.WirdBeendet", "ChangeSceneToFile(szene)");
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

    /// <summary>So viele Takte hat die Partie nach 40 Durchgängen gerechnet, wenn der Wunsch vor Durchgang <paramref name="wunschVor"/> kommt.</summary>
    private static long Taktstand(int wunschVor, bool einzug)
    {
        const long start = Spielzeit.MinutenProTag - 10;
        var sim = new Simulation(zeit: new Spielzeit(start));
        for (var i = 0; i < 40; i++)
            if (Beendenregel.ZeitLaeuft(i >= wunschVor, einzug)) sim.Tick();
        return sim.Zeit.VergangeneMinuten - start;
    }

    /// <summary>Echte Partie, 10 Takte vor dem Jahresende gestartet und wie in Hauptszene mit den Regeln gefragt: Wurde beim Jahreswechsel gespeichert?</summary>
    private static bool JahreswechselGespeichert(int wunschVor, bool einzug)
    {
        var sim = new Simulation(zeit: new Spielzeit(Spielzeit.MinutenProTag - 10));
        var (takt, gespeichert) = (0, false);
        sim.JahrBeendet += _ => gespeichert |= Beendenregel.AutomatischSpeichern(false, false, takt >= wunschVor);
        for (; takt < 40; takt++)
            if (Beendenregel.ZeitLaeuft(takt >= wunschVor, einzug)) sim.Tick();
        return gespeichert;
    }

    private static void Pruefe(bool ist, bool soll)
    {
        if (ist != soll) throw new Exception($"erwartet {soll}, ist {ist}");
    }
}
