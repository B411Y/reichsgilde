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
    };
}
