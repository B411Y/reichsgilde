using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

/// <summary>Die Regeln hinter den Rückfragen im Karren- und Marktfenster (ohne Godot).</summary>
public static class RueckfrageTests
{
    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb Haus, Betrieb Zweite) Aufbau()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 1_000_000);
        var haus = w.BetriebEroeffnen("Werkstatt B", Betriebsart.Giesserei, k, startkarren: "");
        var zweite = w.BetriebEroeffnen("Werkstatt A", Betriebsart.Giesserei, k, startkarren: "");
        foreach (var b in new[] { haus, zweite }) Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Pferdekarren")));
        return (sim, w, k, haus, zweite);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Rückfrage Karrenverkauf: volles Lager sperrt, auch wenn es sich erst nach dem Fragen füllt", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            haus.Einlagern("Eisen", 10);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 10 })));
            Pruefe.Wahr(Karrenrechnung.VerkaufGrund(w, k, haus, karren) is null, "beim Fragen ist Platz");
            haus.Einlagern("Eisen", haus.LagerKapazitaetJeWare - 6);
            var grund = Karrenrechnung.VerkaufGrund(w, k, haus, karren);
            Pruefe.Wahr(grund is not null && grund.Contains("4 Eisen"), grund ?? "beim Bestätigen gesperrt");
        });
        yield return ("Rückfrage Karrenverkauf: verkaufter Karren wird nicht noch einmal verkauft", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            Ok(w.Ausfuehren(k, new KarrenVerkaufen(haus.Name, 0)));
            Pruefe.Wahr(Karrenrechnung.VerkaufGrund(w, k, haus, karren) is not null, "nicht mehr da");
        });
        yield return ("Rückfrage Karrenverkauf: ein freigegebener Betrieb verkauft nichts mehr", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            Ok(w.Ausfuehren(k, new BetriebVerkaufen(haus.Name)));
            Pruefe.Wahr(Karrenrechnung.VerkaufGrund(w, k, haus, karren) is not null, "Betrieb weg");
        });
        yield return ("Rückfrage Preis: der angezeigte Betrag gilt, nach einem Wechsel wird mit dem neuen gefragt", () =>
        {
            var (sim, w, k, haus, _) = Aufbau();
            haus.Einlagern("Eisen", 20);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 20 })));
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { 0 }, null)));
            for (var i = 0; i < 400 && haus.Karren[0].Unterwegs; i++) sim.Tick();
            string Betrag() => Zahlenformat.Kommazahl(w.KarrenKaufpreis("Eisen", 10));
            var angebot = new Angebot { Gezeigt = Betrag() };
            Pruefe.Wahr(angebot.Bestaetigen(Betrag()), "unverändert: es wird gehandelt");
            Ok(w.Ausfuehren(k, new KarrenHandeln(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 20 }, new Dictionary<string, int>())));
            Pruefe.Wahr(!angebot.Bestaetigen(Betrag()), "Preis hat sich geändert: nicht handeln");
            Pruefe.Gleich(Betrag(), angebot.Gezeigt);
            Pruefe.Wahr(angebot.Bestaetigen(Betrag()), "zweites Bestätigen gilt");
        });
        yield return ("Rückfrage Marktfenster: nur eine neue Vorwahl verwirft die alte Frage", () =>
        {
            var (_, _, _, haus, zweite) = Aufbau();
            var (a, b) = (haus.Karren[0], zweite.Karren[0]);
            Pruefe.Wahr(Karrenrechnung.Verwerfen(a, b, zweite), "anderer Karren");
            Pruefe.Wahr(Karrenrechnung.Verwerfen(a, null, zweite), "anderer Betrieb ohne Karren am Markt");
            Pruefe.Wahr(!Karrenrechnung.Verwerfen(a, a, haus), "derselbe Karren");
            Pruefe.Wahr(!Karrenrechnung.Verwerfen(a, null, null), "keine Vorwahl");
        });
        yield return ("Rückfrage: eine zweite Frage schließt die erste, es ist nur eine offen", () =>
        {
            var fragen = new NurEine<string>();
            Pruefe.Wahr(fragen.Nehmen("Markt") is null, "erste");
            Pruefe.Wahr(fragen.Nehmen("Markt") is null, "dieselbe neu aufgebaut");
            Pruefe.Gleich("Markt", fragen.Nehmen("Karren"));
            fragen.Freigeben("Markt"); // die alte geht zu: die neue bleibt
            Pruefe.Gleich("Karren", fragen.Offen);
            fragen.Freigeben("Karren");
            Pruefe.Wahr(fragen.Offen is null, "keine mehr");
        });
        yield return ("Rückfrage: Geleit und Nachtfahrt sind unterwegs gesperrt", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            Pruefe.Wahr(Karrenrechnung.UmstellGrund(karren) is null, "steht");
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { 0 }, null)));
            Pruefe.Wahr(Karrenrechnung.UmstellGrund(karren) is not null, "unterwegs");
        });
    }
}
