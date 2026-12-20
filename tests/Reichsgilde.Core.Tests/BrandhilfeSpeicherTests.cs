using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

static class BrandhilfeSpeicherTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Brandhilfe laden bei Tag in allen fünf Phasen mit Werkstatt und Arbeitern", () =>
            Phasen(Stadtwirtschaft.Arbeitsbeginn + 5 - Spielzeit.TagesbeginnMinute, "werkstatt", 7));
        yield return ("Brandhilfe laden bei Nacht in allen fünf Phasen über den Jahreswechsel mit Torwache", () =>
            Phasen(Spielzeit.MinutenProTag - 5, "haus", 12));
        yield return ("Brandhilfe laden aus Teil 1 ohne Alarm und Hilfe behält den alten Verlauf", TeilEins);
    }

    private static void Phasen(int start, string ziel, int verzug)
    {
        var (sim, spieler) = EimerketteTests.Partie(sprungSicher: true);
        for (int i = 0; i < start; i++) sim.Tick();
        EimerketteTests.Blitz(sim, spieler, ziel);
        var blitz = sim.Wirtschaft!.Blitz;
        var k = blitz.Eimerketten.Single(x => x.Start == start);
        var hilfe = k.Hilfe!;
        Pruefe.Gleich(k.Start + verzug, hilfe.Alarmminute);
        if (ziel == "werkstatt")
            Pruefe.Wahr(hilfe.Helfer.Any(p => p.Art == Helferart.Arbeiter), "Arbeiter im Einsatz");
        else
            Pruefe.Wahr(hilfe.Wache != null, "Torwache im Einsatz");

        var zulauf = hilfe.Alarmminute + 2;
        var loeschen = k.Start + hilfe.AufbauMinuten + 1;
        var abbau = k.Ende + 1;
        var laden = new Dictionary<long, string>
        {
            [k.Start + 2] = "vor Entdeckung",
            [hilfe.Alarmminute] = "Sturmläuten",
            [zulauf] = "Helfer unterwegs",
            [loeschen] = "Kette steht",
            [abbau] = "Abbau",
        };
        var bis = k.Ende + blitz.Daten!.Eimerkette!.AbbauMinuten;
        // Jede Kopie stammt direkt aus dem ununterbrochenen Lauf und spielt bis nach dem Abbau weiter.
        var kopien = new List<(string Phase, Simulation Spiel)>();
        for (long minute = start; minute <= bis; minute++)
        {
            if (laden.TryGetValue(minute, out var phase))
            {
                var (neu, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(neu), phase);
                kopien.Add((phase, neu));
            }
            var erwartet = Verlauf(sim, start);
            if (minute == hilfe.Alarmminute) Pruefe.Gleich(minute, erwartet.Alarm, "Glocke zur Alarmminute");
            if (minute == zulauf) Pruefe.Wahr(erwartet.Unterwegs > 0, "Helfer laufen");
            if (minute == loeschen)
                Pruefe.Wahr(erwartet.Phase == Loeschphase.Loeschen && erwartet.Eimer > 0, "Kette liefert");
            if (minute == abbau) Pruefe.Gleich(Loeschphase.Abbau, erwartet.Phase);
            if (minute == bis) Pruefe.Wahr(erwartet.Phase == null, "Kette aufgelöst");
            foreach (var (beimLaden, spiel) in kopien)
            {
                Pruefe.Gleich(erwartet, Verlauf(spiel, start), $"{beimLaden}, Minute {minute}");
                spiel.Tick();
            }
            sim.Tick();
        }
        Pruefe.Gleich(5, kopien.Count);
        var ende = Zustandspruefsumme.Berechnen(sim);
        foreach (var (phase, spiel) in kopien)
            Pruefe.Gleich(ende, Zustandspruefsumme.Berechnen(spiel), $"nach Abbau, geladen bei {phase}");
    }

    // Phase und Lieferzahl stehen nicht im Spielstand. Der Zulauf folgt den gespeicherten Zeiten.
    private static (long? Alarm, Loeschphase? Phase, int Eimer, int Unterwegs, int AmPlatz, bool WacheDa)
        Verlauf(Simulation sim, long start)
    {
        var blitz = sim.Wirtschaft!.Blitz;
        var k = blitz.Eimerketten.SingleOrDefault(x => x.Start == start);
        if (k == null) return default;
        var h = k.Hilfe!;
        var sekunden = (sim.Zeit.VergangeneMinuten - start) * Taktgeber.SekundenJeSpielminute;
        var alarm = blitz.Alarmminute(blitz.Einschlaege.Single(e => e.Minute == start));
        return (alarm, k.Phase, k.Geliefert,
            h.Helfer.Count(p => p.Abmarsch <= sekunden && sekunden < p.Ankunft),
            h.Helfer.Count(p => p.Ankunft <= sekunden), h.Wache?.Ankunft <= sekunden);
    }

    private static void TeilEins()
    {
        var daten = Wirtschaftsdaten.AusJson(Eimerkettenmessung.TeilEins(File.ReadAllText(Datenpfad.Wirtschaft())));
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, new NeuePartie(),
            karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
        sim.EntwicklerErlaubt = true;
        EimerketteTests.Blitz(sim, spieler, "haus");
        var blitz = sim.Wirtschaft!.Blitz;
        var k = blitz.Eimerketten.Single();
        for (int i = 0; i < 5; i++) sim.Tick();
        var json = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
        var alt = JsonNode.Parse(json)!;
        Pruefe.Wahr(!alt["Daten"]!["Blitz"]!["Eimerkette"]!.AsObject().ContainsKey("Alarm"), "Altstand ohne Alarm");
        Pruefe.Wahr(!alt["Wirtschaft"]!["Blitz"]!["Einschlaege"]![0]!["Kette"]!.AsObject().ContainsKey("Hilfe"),
            "Altstand ohne Hilfe");
        var (neu, konto) = Speicherung.Laden(json);
        Pruefe.Wahr(json == Speicherung.Speichern(neu, konto, DateTime.UnixEpoch), "Altstand bleibt zeichengleich");
        var geladen = neu.Wirtschaft!.Blitz;
        Pruefe.Gleich(blitz.Alarmminute(blitz.Einschlaege.Single()), geladen.Alarmminute(geladen.Einschlaege.Single()));
        for (long m = sim.Zeit.VergangeneMinuten; m <= k.Ende + daten.Blitz!.Eimerkette!.AbbauMinuten; m++)
        {
            Pruefe.Gleich(blitz.Eimerketten.SingleOrDefault()?.Geliefert, geladen.Eimerketten.SingleOrDefault()?.Geliefert);
            sim.Tick();
            neu.Tick();
        }
        Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(neu));
    }
}
