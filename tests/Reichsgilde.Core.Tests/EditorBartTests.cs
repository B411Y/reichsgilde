using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

static class EditorBartTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Editor Bart: Startvorschläge begrenzen die Wahl nicht, Z-1 prüft alle vierzehn Formen und die eigene Farbe", () =>
        {
            foreach (var (volk, geschlecht, anzahl) in new[]
            {
                (Volk.Zwerg, Geschlecht.Mann, 4), (Volk.Zwerg, Geschlecht.Frau, 3),
                (Volk.Mensch, Geschlecht.Mann, 4), (Volk.Halbling, Geschlecht.Mann, 2),
                (Volk.Elb, Geschlecht.Mann, 0), (Volk.Elb, Geschlecht.Frau, 0),
                (Volk.Mensch, Geschlecht.Frau, 0), (Volk.Halbling, Geschlecht.Frau, 0),
            })
            {
                var wahl = new EditorWahl(volk, geschlecht);
                Pruefe.Gleich(anzahl, wahl.Startbaerte.Count);
                Pruefe.Gleich(Bartkatalog.KeinBart, wahl.Bart);
                Pruefe.Gleich(null, wahl.Fehler(volk, geschlecht));
                Pruefe.Gleich(anzahl == 0 ? null : geschlecht == Geschlecht.Frau ? "bartwuchs_frau" : "bartwuchs", wahl.Bartwuchs);
                Pruefe.Gleich(anzahl == 0 ? 0 : 1, wahl.Gene.Count(g => g.Gen.StartsWith("bartwuchs", StringComparison.Ordinal)));
                foreach (var bart in Bartkatalog.Baerte)
                {
                    wahl.Bart = bart.Kennung;
                    Pruefe.Gleich(anzahl > 0 && (!bart.NurZwergin || geschlecht == Geschlecht.Frau),
                        wahl.Fehler(volk, geschlecht) is null);
                }
                wahl.Bart = Bartkatalog.KeinBart;
                wahl.EigeneBartfarbe = wahl.Haarfarbe;
                Pruefe.Gleich(anzahl > 0, wahl.Fehler(volk, geschlecht) is null);
            }
        }),

        ("Editor Bart: Haarfarbe folgt den Volksgrenzen, Bartfarbe bleibt nach der ersten Änderung unabhängig", () =>
        {
            var wahl = new EditorWahl(Volk.Zwerg, Geschlecht.Mann) { Bart = "kurzbart9" };
            var neu = new NeuePartie(Volk: Volk.Zwerg);
            var (hell, rot) = Bartkatalog.Farbspanne(Erbgutvorlage.Standard, neu.Volk);
            wahl.Werte[Bartkatalog.HaarHelligkeit] = hell.Max;
            wahl.Werte[Bartkatalog.HaarRot] = rot.Min;
            Pruefe.Gleich(new Bartfarbe(hell.Max, rot.Min), wahl.Bartton);
            Pruefe.Gleich(null, wahl.Uebernehmen(neu).Bartfarbe);
            wahl.EigeneBartfarbe = wahl.Bartton with { Rot = rot.Max };
            wahl.Werte[Bartkatalog.HaarHelligkeit] = hell.Min;
            Pruefe.Gleich(new Bartfarbe(hell.Max, rot.Max), wahl.Uebernehmen(neu).Bartfarbe);
            Pruefe.Gleich(null, wahl.Fehler(neu.Volk, neu.Geschlecht));
            wahl.EigeneBartfarbe = wahl.Bartton with { Rot = rot.Max + 1 };
            Pruefe.Wahr(wahl.Fehler(neu.Volk, neu.Geschlecht) != null, "Rot außerhalb des Volksrahmens");
        }),

        ("Editor Bart: NeuePartie übernimmt die Zwergin mit Männerbart, gleiche Eingaben liefern gleiche Prüfsummen", () =>
        {
            var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            var neu = new NeuePartie(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Frau);
            var wahl = new EditorWahl(neu.Volk, neu.Geschlecht) { Bart = "mensch_vollbart", EigeneBartfarbe = new Bartfarbe(70, 165) };
            wahl.Werte["bartwuchs_frau"] = 190;
            wahl.Werte[Bartkatalog.HaarRot] = 45;
            wahl.Werte[Bartkatalog.HaarHelligkeit] = 125;
            var befehl = wahl.Uebernehmen(neu);
            wahl.Werte[Bartkatalog.HaarRot] = 80;
            var einstellungen = Partieeinstellungen.Standard with { Zufallsstartwert = 77 };
            var (sim, spieler) = Partieaufbau.Erstellen(einstellungen, daten, befehl);
            var person = sim.Wirtschaft!.Familien.Von(spieler)!.Oberhaupt;
            Pruefe.Gleich(befehl.Kopf, person.Kopf);
            Pruefe.Gleich("mensch_vollbart", person.Bart);
            Pruefe.Gleich(new Bartfarbe(70, 165), person.Bartfarbe);
            Pruefe.Gleich(190, person.Erbgut.SichtbarerWert("bartwuchs", person.Geschlecht));
            Pruefe.Gleich(45, person.Erbgut.SichtbarerWert(Bartkatalog.HaarRot));
            Pruefe.Gleich(125, person.Erbgut.SichtbarerWert(Bartkatalog.HaarHelligkeit));
            var summe = Zustandspruefsumme.Berechnen(sim);
            Pruefe.Wahr(summe != null, "Prüfsumme fehlt");
            Pruefe.Gleich(summe, Zustandspruefsumme.Berechnen(Partieaufbau.Erstellen(einstellungen, daten, befehl).Item1));
            Pruefe.Wahr(summe != Zustandspruefsumme.Berechnen(Partieaufbau.Erstellen(einstellungen, daten, befehl with { Bartfarbe = null }).Item1), "Bartfarbe fehlt in der Prüfsumme");
        }),
    };
}
