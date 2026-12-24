using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Die Logik hinter der Anzeige des Würfelns (game/scripts/Wuerfeltafel.cs): Tafel, Leiste, Benennung, Tempo der Rivalen.</summary>
static class WuerfeltafelTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly Lazy<Stadtkarte> Karte = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static (Stadtwirtschaft W, Konto Spieler) Partie(int startwert)
    {
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            Daten.Value, new NeuePartie(Rivalen: 3, Wuerfeln: true), karte: Karte.Value);
        return (sim.Wirtschaft!, spieler);
    }

    static void Benennung()
    {
        Pruefe.Gleich("Meier", Wuerfeltafel.Benennung(new Augen(1, 2)));
        Pruefe.Gleich("Pasch", Wuerfeltafel.Benennung(new Augen(4, 4)));
        Pruefe.Gleich("6 und 3", Wuerfeltafel.Benennung(new Augen(3, 6)));
    }

    static void ZeilenZeigenErstNachDerRundeDieAugen()
    {
        for (var startwert = 1; startwert <= 40; startwert++)
        {
            var (w, spieler) = Partie(startwert);
            var s = w.Startreihenfolge!;
            Pruefe.Wahr(Wuerfeltafel.Zeilen(s).All(z => z.Wuerfe.Count == 0 && z.Platz == 0), "vor dem Wurf ist nichts zu sehen");
            Pruefe.Gleich(0, Wuerfeltafel.Leiste(s).Count);
            while (s.Phase == Startphase.Wuerfeln)
            {
                Pruefe.Wahr(w.Ausfuehren(spieler, new StartWerfen()).Erfolg, "Wurf");
                var zeilen = Wuerfeltafel.Zeilen(s);
                Pruefe.Wahr(zeilen.All(z => z.Wuerfe.Count == s.FertigeRunden && z.Gleichstand.Count == s.FertigeRunden), "eine Spalte je fertiger Runde");
                foreach (var z in zeilen)
                    for (var r = 1; r < s.FertigeRunden; r++)
                        Pruefe.Gleich(z.Wuerfe[r] is not null, z.Gleichstand[r - 1]);
            }
            var fertig = Wuerfeltafel.Zeilen(s);
            Pruefe.Wahr(fertig.Select(z => z.Haus).SequenceEqual(s.Reihenfolge), "Zeilen in der Reihenfolge des Kerns");
            Pruefe.Wahr(fertig.Select((z, i) => z.Platz == i + 1).All(x => x), "Plätze ab 1");
            Pruefe.Wahr(fertig.All(z => !z.Gleichstand[^1]), "nach der letzten Runde kein Gleichstand");
        }
    }

    static void LeisteFolgtDemSetzen()
    {
        var (w, spieler) = Partie(7);
        var s = w.Startreihenfolge!;
        while (s.Phase == Startphase.Wuerfeln) w.Ausfuehren(spieler, new StartWerfen());
        for (var schritt = 0; s.AmZug is { } dran; schritt++)
        {
            Pruefe.Wahr(schritt < 8, "Das Setzen endet nicht.");
            var leiste = Wuerfeltafel.Leiste(s);
            Pruefe.Gleich(4, leiste.Count);
            Pruefe.Wahr(leiste.Single(e => e.Dran).Haus == dran, "dran ist das Haus am Zug");
            Pruefe.Wahr(leiste.TakeWhile(e => !e.Dran).All(e => e.Steht), "davor steht alles");
            var befehl = s.WirdGesetzt ? (Befehl)new RivalSetzen() : w.Bauen.Startorte(dran)[0];
            Pruefe.Wahr(w.Ausfuehren(spieler, befehl).Erfolg, "Setzen");
        }
        Pruefe.Wahr(Wuerfeltafel.Leiste(s).All(e => e.Steht && !e.Dran), "am Ende stehen alle");
    }

    static void TaktSetztNachDerPause()
    {
        var takt = new Setztakt(1.0);
        Pruefe.Wahr(!takt.Faellig(0.6, true), "noch nicht");
        Pruefe.Wahr(takt.Faellig(0.6, true), "jetzt");
        Pruefe.Wahr(!takt.Faellig(0.6, true), "Uhr beginnt von vorn");
        Pruefe.Wahr(!takt.Faellig(0.6, false), "gesperrt (Menü, Tafel, Spieler am Zug)");
        Pruefe.Wahr(!takt.Faellig(0.6, true), "nach der Sperre zählt die Pause neu");
    }

    static readonly Lazy<string[]> Thema = new(() => File.ReadAllLines(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "scenes", "fenster_thema.tres")));

    /// <summary>Ein Maß des Würfelfensters aus dem Fenster-Thema: dieselbe Zahl, die das Spiel nimmt.</summary>
    static int Mass(string name)
    {
        var anfang = $"WuerfelMasse/constants/{name} = ";
        return int.Parse(Thema.Value.Single(z => z.StartsWith(anfang, StringComparison.Ordinal))[anfang.Length..]);
    }

    static readonly Lazy<WuerfelMasse> Masse = new(() => new(Mass("tisch_breite"), Mass("tisch_hoehe"), Mass("rand"), Mass("rand_eng"), Mass("eng_hoehe"), Mass("eng_breite")));
    const float Leisten = 310; // Zeitleiste und Lade

    /// <summary>
    /// Am gebauten Fenster gemessen (Godot, 24.12.2026, vier und acht Häuser, „Haus Hammerschmid (ihr)“, Pasch in jeder Spalte): der Rahmen links und rechts, was
    /// über und unter dem Brett steht, und die Breite der Liste samt Abstand – ohne Liste, im ersten und im zweiten Stechen.
    /// </summary>
    static (float Seitlich, float Drumherum, float[] Listen) Gemessen(bool eng) => eng ? (60, 130, new[] { 0f, 405, 478 }) : (76, 162, new[] { 0f, 544, 627 });

    static readonly (float B, float H)[] Bilder =
    {
        (1920, 1080), (1600, 1000), (1600, 900), (1536, 864), (1280, 720), (1067, 667), (1067, 600), (960, 540), (853, 533), (800, 500), (800, 450), (683, 384), (640, 400), (640, 360),
    };

    static void FassungPasstImmerInsBild()
    {
        foreach (var (b, h) in Bilder)
        {
            var (seitlich, drumherum, listen) = Gemessen(Wuerfeltafel.Eng(b, h, Masse.Value));
            foreach (var liste in listen)
            {
                var f = Wuerfeltafel.Fassung(b, h, Leisten, seitlich, drumherum, liste, Masse.Value);
                // Der Rollbereich lässt am Bildrand zusammen „rand_eng“ frei; was breiter oder höher ist, bekommt einen Rollbalken
                var (breit, hoch) = (f.TischBreite + seitlich + (f.ListeDaneben ? liste : 0), f.TischHoehe + drumherum);
                Pruefe.Wahr(breit <= b - Masse.Value.RandEng, $"{b}×{h}, Liste {liste}: {breit} breit, das Fenster rollt waagrecht");
                Pruefe.Wahr(hoch <= h - Masse.Value.RandEng, $"{b}×{h}, Liste {liste}: {hoch} hoch, das Fenster rollt senkrecht");
                Pruefe.Wahr(f.TischHoehe >= 200, $"{b}×{h}: Brett zu klein ({f.TischHoehe})");
            }
        }
    }

    static void FassungGrossUndKnapp()
    {
        WuerfelFassung Stechen(float b, float h) => Gemessen(Wuerfeltafel.Eng(b, h, Masse.Value)) is var (seitlich, drumherum, listen)
            ? Wuerfeltafel.Fassung(b, h, Leisten, seitlich, drumherum, listen[1], Masse.Value) : null!;
        Pruefe.Wahr(Stechen(1920, 1080) is { ListeDaneben: true, TischBreite: 720 }, "groß: Liste neben dem vollen Brett");
        Pruefe.Wahr(!Wuerfeltafel.Eng(1280, 720, Masse.Value) && Stechen(1280, 720) is { ListeDaneben: true, TischBreite: < 720 }, "150 %: Liste neben einem kleineren Brett");
        Pruefe.Wahr(Wuerfeltafel.Eng(640, 400, Masse.Value) && !Stechen(640, 400).ListeDaneben, "200 % auf 1280×800: knapp, beim Werfen ohne Liste");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Würfeltafel: Fassung passt bei jeder Bildgröße", FassungPasstImmerInsBild);
        yield return ("Würfeltafel: groß mit Liste daneben, knapp ohne", FassungGrossUndKnapp);
        yield return ("Würfeltafel: Meier, Pasch, Augen", Benennung);
        yield return ("Würfeltafel: Augen erst nach der Runde, Plätze wie der Kern", ZeilenZeigenErstNachDerRundeDieAugen);
        yield return ("Würfeltafel: Leiste folgt dem Setzen", LeisteFolgtDemSetzen);
        yield return ("Würfeltafel: Rivalen setzen nach kurzer Pause", TaktSetztNachDerPause);
    }
}
