using System.Globalization;
using System.Reflection;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Wodurch zwei Rechner im Gleichschritt auseinanderlaufen könnten (Prüfung vom 23.12.2026, docs/entwuerfe/mehrspieler-gleichheit-2312.md):
/// was auf jedem Rechner anders ist – offene Tafeln, Ländereinstellung, Zeitpunkt des Speicherns –, darf den Zustand nicht ändern.
/// </summary>
static class MehrspielerGleichheitTests
{
    static (Simulation Sim, Konto Spieler) Neu(int startwert, Siegbedingung sieg = Siegbedingung.Endlos) => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = sieg, Endjahr = 1401 },
        Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie(Rivalen: 3), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static void Gleich(Simulation a, Simulation b, string wann)
    {
        var (x, y) = (Dauertestregeln.Bytes(Dauertestregeln.Stand(a, false)), Dauertestregeln.Bytes(Dauertestregeln.Stand(b, false)));
        if (!x.AsSpan().SequenceEqual(y)) throw new Exception($"{wann} ({a.Zeit.Jahr}, {a.Zeit.UhrzeitText}): {Dauertestregeln.Unterschied(x, y)}");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Mehrspieler: Wirft ein Zuhörer der Oberfläche mitten in der Minute, rechnet der Kern sie zu Ende – und der Fehler kommt danach", () =>
        {
            var (a, _) = Neu(5);
            var (b, _) = Neu(5);
            var gemeldet = 0;
            b.Wirtschaft!.Gemeldet += _ => { if (++gemeldet % 3 == 0) throw new InvalidOperationException("Tafel kaputt"); };
            b.JahrBeendet += _ => throw new InvalidOperationException("Bericht kaputt");
            var fehler = 0;
            for (var i = 0; i < 1300; i++)
            {
                a.Tick();
                try { b.Tick(); }
                catch (InvalidOperationException ex) when (ex.Message is "Tafel kaputt" or "Bericht kaputt") { fehler++; }
                Pruefe.Gleich(a.Zeit.VergangeneMinuten, b.Zeit.VergangeneMinuten, "Uhr");
                if (i % 60 == 0 || i is >= 1138 and < 1142) Gleich(a, b, "mit und ohne Fehler der Oberfläche");
            }
            Pruefe.Wahr(fehler > 3, $"nur {fehler} Fehler kamen an – sonst prüft der Test nichts");
            Gleich(a, b, "am Ende");
        }),

        ("Mehrspieler: Zum Jahreswechsel gespeichert (Ereignis JahrBeendet), endet die geladene Partie wie das Original – auch am Endjahr", () =>
        {
            foreach (var sieg in new[] { Siegbedingung.Endlos, Siegbedingung.Endjahr })
            {
                var (a, spieler) = Neu(7, sieg);
                string? json = null;
                a.JahrBeendet += _ => json ??= Speicherung.Speichern(a, spieler, DateTime.UnixEpoch);
                while (json is null) a.Tick();
                var (b, _) = Speicherung.Laden(json);
                Pruefe.Gleich(sieg == Siegbedingung.Endjahr, a.IstBeendet, "Original beendet");
                Gleich(a, b, $"{sieg}: gleich nach dem Laden");
                for (var i = 0; i < 120; i++) { a.Tick(); b.Tick(); }
                Gleich(a, b, $"{sieg}: zwei Stunden später");
            }
        }),

        ("Mehrspieler: Das Kassenbuch der Stadt hat nach dem Laden bitgenau dieselben Summen, egal in welcher Reihenfolge gebucht wurde", () =>
        {
            var z = new Random(3); // nur für die Beträge des Tests
            for (var fall = 0; fall < 100; fall++)
            {
                var buch = new Kassenbuch(1400, 5);
                foreach (var p in Enum.GetValues<Kassenposten>().OrderBy(_ => z.Next())) buch.Buchen(p, z.NextDouble() * 900);
                var geladen = Kassenbuch.Laden(buch.Sichern(5), 5);
                Pruefe.Gleich(buch.Einnahmen, geladen.Einnahmen, $"Einnahmen (Fall {fall})");
                Pruefe.Gleich(buch.Ausgaben, geladen.Ausgaben, $"Ausgaben (Fall {fall})");
            }
        }),
    };
}
