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

    // Die Maße wie im Fenster-Thema (WuerfelMasse)
    static readonly WuerfelMasse Masse = new(720, 420, 176, 146, 76, 32, 8, 640, 1100);
    const float Leisten = 310;

    static void FassungPasstImmerInsBild()
    {
        foreach (var (b, h) in new[] { (1600f, 900f), (1600f, 1000f), (1920f, 1080f), (1280f, 720f), (1066f, 600f), (960f, 540f), (800f, 450f), (640f, 400f) })
            foreach (var liste in new[] { 0f, 480, 580 })
            {
                var f = Wuerfeltafel.Fassung(b, h, Leisten, liste, Masse);
                var drum = f.Eng ? Masse.DrumherumEng : Masse.Drumherum;
                Pruefe.Wahr(f.TischHoehe + drum <= h, $"{b}×{h}: Brett samt Rahmen zu hoch");
                Pruefe.Wahr(f.TischBreite + Masse.Seitlich + (f.ListeDaneben ? liste : 0) <= b, $"{b}×{h}, Liste {liste}: zu breit");
                Pruefe.Wahr(f.TischHoehe >= 200, $"{b}×{h}: Brett zu klein ({f.TischHoehe})");
            }
    }

    static void FassungGrossUndKnapp()
    {
        var gross = Wuerfeltafel.Fassung(1920, 1080, Leisten, 580, Masse);
        Pruefe.Wahr(!gross.Eng && gross.ListeDaneben, "groß: volle Fassung, Liste daneben");
        Pruefe.Gleich(720, gross.TischBreite);
        var knapp = Wuerfeltafel.Fassung(640, 400, Leisten, 580, Masse);
        Pruefe.Wahr(knapp.Eng && !knapp.ListeDaneben, "640×400: knapp, beim Werfen ohne Liste");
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
