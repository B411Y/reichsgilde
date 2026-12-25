using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Das Vorwärmen der KI während des Würfelns (game/scripts/Startprobe.cs): Eine Kopie spielt durch, die echte Partie merkt nichts davon.</summary>
static class StartprobeTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly Lazy<Stadtkarte> Karte = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static Simulation Partie(int startwert) => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
        Daten.Value, new NeuePartie(Rivalen: 3, Wuerfeln: true), karte: Karte.Value).Simulation;

    /// <summary>Spielt die echte Partie bis zum Ende des Setzens und zwanzig Minuten weiter.</summary>
    static string? Ablauf(Simulation sim, bool mitProbe)
    {
        var w = sim.Wirtschaft!;
        var s = w.Startreihenfolge!;
        var spieler = w.Konten[0];
        for (var schritt = 0; w.StartreihenfolgeOffen; schritt++)
        {
            Pruefe.Wahr(schritt < 20, "Das Setzen endet nicht.");
            if (mitProbe && schritt is 0 or 4) // vor dem Würfeln und mitten im Setzen (dort wie nach dem Laden)
            {
                var vorher = Zustandspruefsumme.Berechnen(sim);
                Pruefe.Wahr(Startprobe.Durchspielen(Speicherung.Speichern(sim, spieler)), $"Schritt {schritt}: Die Kopie kam nicht bis zum Ende.");
                Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(sim), $"Schritt {schritt}");
            }
            Befehl befehl = s.Phase == Startphase.Wuerfeln ? new StartWerfen() : s.WirdGesetzt ? new RivalSetzen() : w.Bauen.Startorte(spieler)[7];
            var e = sim.Bote.SofortAusfuehren(spieler, befehl);
            Pruefe.Wahr(e.Erfolg, e.Meldung);
        }
        for (var i = 0; i < 20; i++) sim.Tick();
        return Zustandspruefsumme.Berechnen(sim);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Startprobe: Eine Kopie spielt Würfeln, Setzen und den Beginn der KI durch; die echte Partie läuft danach Zahl für Zahl wie ohne", () =>
        {
            var startwert = Enumerable.Range(18, 200).First(x => { var s = Partie(x).Wirtschaft!; s.Ausfuehren(s.Konten[0], new StartWerfen()); return s.Startreihenfolge!.MussWerfen(s.Konten[0]); });
            Pruefe.Gleich(Ablauf(Partie(startwert), mitProbe: false), Ablauf(Partie(startwert), mitProbe: true), $"Startwert {startwert} (mit Stechen)");
        }),
    };
}
