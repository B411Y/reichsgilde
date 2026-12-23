using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Fehler, die der Dauertest gefunden hat (23.12.2026, <see cref="Dauertest"/>) – je Fund der kürzeste Ablauf, mit Gegenprobe.</summary>
static class DauertestFundeTests
{
    static readonly DateTime Zeitpunkt = new(2026, 12, 23, 12, 0, 0);
    static readonly Lazy<Stadtkarte> Koeln = Testdaten.Startkarte("koeln");
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    static (Simulation Sim, Konto Spieler) Partie(string beruf, int startwert = 1400, bool selbstFahren = false) => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert, KarrenSelbstFahren = selbstFahren },
        Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie(Beruf: beruf, Startvermoegen: 50_000), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static void Ticken(Simulation sim, int minuten) { for (var i = 0; i < minuten; i++) sim.Tick(); }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Fund Startnamen: In Köln heißen nie zwei Umlandplätze gleich, auch wenn ein KI-Haus den Namen einer anderen Grube trägt – sonst ließe sich der Spielstand nie laden", () =>
        {
            var karte = Koeln.Value;
            var alteNamen = karte.Gebaeude.Select(g => g.Betrieb).OfType<string>().ToList();
            var getauscht = 0;
            for (var startwert = 1; startwert <= 400; startwert++)
            {
                var haeuser = Partiebesetzung.KiHaeuser(karte, karte.Startbelegung, Daten.Value, 5, Wappen.Vorlagen[0], null, startwert);
                var a = Startaufstellung.Losen(karte, karte.Startbelegung, Daten.Value, "Wirt", Reichsgilde.Core.Glaube.Konfession.Katholisch, haeuser, startwert);
                var namen = a.Karte!.Gebaeude.Select(g => g.Betrieb).OfType<string>().ToList();
                var doppelt = namen.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1);
                Pruefe.Wahr(doppelt is null, $"Startwert {startwert}: „{doppelt?.Key}“ steht an {doppelt?.Count()} Plätzen");
                Pruefe.Wahr(a.Frei.All(f => namen.Contains(f.Name)), $"Startwert {startwert}: freie Plätze heißen wie auf der Karte ({string.Join(", ", a.Frei.Select(f => f.Name))})");
                // Gegenprobe: Der Fall kommt vor – ein Platz ohne Haus trägt einen anderen Namen als auf der Karte
                var vergeben = a.Belegung.Haeuser.SelectMany(h => h.Betriebe).Select(b => b.Platz).ToHashSet();
                if (a.Karte.Gebaeude.Any(g => g.Betrieb is not null && !vergeben.Contains(g.Kennung) && g.Betrieb != karte.GebaeudeMit(g.Kennung)!.Betrieb)) getauscht++;
            }
            Pruefe.Wahr(getauscht > 0, "Kein Startwert mit einem getauschten Namen – der Test prüft nichts");
            Pruefe.Gleich(string.Join(",", alteNamen), string.Join(",", karte.Gebaeude.Select(g => g.Betrieb).OfType<string>()), "Die Vorlage bleibt unverändert");
        }),

        ("Fund Taschendieb: Wird der letzte Dieb in der Stunde entlassen, in der er noch gestohlen hat, läuft die Partie weiter (vorher Absturz im Tick)", () =>
        {
            // Jede Stunde wird einer gefasst (die Chance der Daten ist 3 %), ohne Karte
            var daten = Testdaten.Mit(("\"fangJeStunde\": 0.03", "\"fangJeStunde\": 1"));
            foreach (var entlassen in new[] { true, false })
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, new NeuePartie(Beruf: "Dieb"));
                var w = sim.Wirtschaft!;
                var versteck = w.Betriebe.First(b => b.Konto == spieler);
                Ticken(sim, 4 * 60 + 50); // 8:50 Uhr, seit 8 Uhr wird gestohlen
                Pruefe.Gleich(1, versteck.Belegt, "ein Dieb arbeitet");
                if (entlassen) Pruefe.Wahr(w.Ausfuehren(spieler, new ArbeiterEntlassen(versteck.Name, versteck.Arbeiter[0].Nummer)).Erfolg, "entlassen");
                Ticken(sim, 20); // über die volle Stunde: Beute und Fang
                Pruefe.Wahr(w.Diebe.DiesesJahr(spieler).Beute > 0, "die Beute der 50 Minuten zählt");
                Pruefe.Gleich(entlassen ? 0 : 1, w.Diebe.DiesesJahr(spieler).Faenge, "gefasst"); // Gegenprobe: mit Dieb einer
            }
        }),

        ("Fund Aufzählungen: Ein Befehl mit einem Talent, Statut, Glauben … das es nicht gibt, wird abgelehnt und ändert nichts (vorher Absturz oder angenommen)", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie(Beruf: "Prediger"));
            var w = sim.Wirtschaft!;
            sim.EntwicklerErlaubt = true;
            spieler.Aktionspunkte.Setzen(12);
            var vorher = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            var geprueft = 0;
            foreach (var art in Befehlswuerfel.Arten)
            {
                var ctor = art.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
                var felder = ctor.GetParameters();
                for (var i = 0; i < felder.Length; i++)
                {
                    if (!(Nullable.GetUnderlyingType(felder[i].ParameterType) ?? felder[i].ParameterType).IsEnum) continue;
                    // alle übrigen Felder gewöhnlich, nur dieses eine Unfug
                    var werte = felder.Select((f, n) => (Nullable.GetUnderlyingType(f.ParameterType) ?? f.ParameterType) is var t && t.IsEnum ? Enum.ToObject(t, n == i ? 99 : 0)
                        : t == typeof(string) ? spieler.Inhaber : t.IsValueType ? Activator.CreateInstance(t) : null).ToArray();
                    var e = w.Ausfuehren(spieler, (Befehl)ctor.Invoke(werte));
                    Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains(felder[i].Name!) && e.Meldung.Contains("99"), $"{art.Name}.{felder[i].Name}: {e.Meldung}");
                    geprueft++;
                }
            }
            Pruefe.Wahr(geprueft >= 15, $"nur {geprueft} Felder");
            Pruefe.Gleich(vorher, Speicherung.Speichern(sim, spieler, Zeitpunkt), "Spielstand unverändert");
            // Gegenprobe: ein Talent, das es gibt, und die Enthaltung (kein Wert) gehen weiter
            Pruefe.Wahr(w.Ausfuehren(spieler, new TalentTrainieren(Talent.Handwerk)).Erfolg, "üben");
            Pruefe.Wahr(!w.Ausfuehren(spieler, new StreifeVerlegen(null)).Meldung.Contains("Wert"), "kein Wert ist erlaubt");
        }),

        ("Fund KI-Gedächtnis: Verkauft ein KI-Haus einen Betrieb per Befehl und kauft ihn zurück, lässt sich die Partie speichern, und geladen ist der Zustand derselbe", () =>
        {
            var (sim, _) = Partie("Wirt");
            var w = sim.Wirtschaft!;
            var ki = w.Rivalen[0].Konto;
            ki.Entwicklerhilfe(100_000);
            ki.Stand = 4;
            var frei = w.FreieLiegenschaften.First(l => w.Daten.Art(l.Art).InDerStadt == false && l.MindestGrad <= 1);
            ki.BerufLernen(w.Daten.Art(frei.Art).Beruf);
            Pruefe.Wahr(w.Ausfuehren(ki, new LiegenschaftErwerben(frei.Name)) is { Erfolg: true }, "pachten");
            Ticken(sim, 61); // die KI merkt sich den Betrieb zur vollen Stunde
            Pruefe.Wahr(w.Ausfuehren(ki, new BetriebVerkaufen(frei.Name)) is { Erfolg: true }, "abgeben");
            GleichNachDemLaden(sim, "nach dem Abgeben"); // vorher: stand noch im Spielstand, nach dem Laden nicht mehr
            Pruefe.Wahr(w.Ausfuehren(ki, new LiegenschaftErwerben(frei.Name)) is { Erfolg: true }, "wieder pachten");
            Ticken(sim, 61);
            GleichNachDemLaden(sim, "nach dem Zurückkaufen"); // vorher: „An item with the same key has already been added“
        }),

        ("Fund Zurückhalten: Eine Ware, die es nicht gibt, lässt sich nicht zurückhalten (vorher stand jeder Text im Spielstand)", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie());
            var b = sim.Wirtschaft!.Betriebe.First(x => x.Konto == spieler);
            foreach (var ware in new[] { "", "Luftschloss", new string('x', 5000) })
                foreach (var halten in new[] { true, false })
                    Pruefe.Wahr(!sim.Wirtschaft.Ausfuehren(spieler, new WareZurueckhalten(b.Name, ware, halten)).Erfolg, $"„{ware}“ {halten}");
            Pruefe.Gleich(0, b.Zurueckgehalten.Count);
            // Gegenprobe: Waren, die es gibt – auch wenn keine im Lager liegt; eine unbekannte aus einem alten Spielstand lässt sich lösen
            Pruefe.Wahr(sim.Wirtschaft.Ausfuehren(spieler, new WareZurueckhalten(b.Name, "Kerze", true)).Erfolg && b.HaeltZurueck("Kerze"), "Kerze");
            b.Zurueckhalten("Luftschloss", true);
            Pruefe.Wahr(sim.Wirtschaft.Ausfuehren(spieler, new WareZurueckhalten(b.Name, "Luftschloss", false)).Erfolg && !b.HaeltZurueck("Luftschloss"), "lösen");
        }),

        ("Fund Karren: Fährt ein beladener, selbst gefahrener Karren wieder automatisch, lädt er erst ab – nichts geht verloren, nichts ist zu viel", () =>
        {
            foreach (var vonHand in new[] { false, true }) // der Verwalter fährt los bzw. gleich ein Handelsauftrag
            {
                var (sim, spieler) = Partie("Schmied", selbstFahren: true);
                var w = sim.Wirtschaft!;
                sim.EntwicklerErlaubt = true;
                var b = w.Betriebe.First(x => x.Konto == spieler);
                var karren = b.Karren[0];
                Ticken(sim, 5 * 60); // 9 Uhr, der Markt ist offen
                b.Einlagern("Kerze", 200);
                b.Einlagern("Farbe", 10);
                Pruefe.Wahr(w.Ausfuehren(spieler, new KarrenBeladen(b.Name, 0, new Dictionary<string, int> { ["Farbe"] = 10 })).Erfolg, "beladen");
                Pruefe.Wahr(w.Ausfuehren(spieler, new EntwicklerKarrenAutomatisch(true)).Erfolg, "automatisch");
                if (vonHand)
                    Pruefe.Wahr(w.Ausfuehren(spieler, new Handelsauftrag(b.Name, 0, new Dictionary<string, int> { ["Kerze"] = 15 }, new Dictionary<string, int>())).Erfolg, "Handelsauftrag");
                for (var i = 0; i < 5 && karren.Zustand == KarrenZustand.AmBetrieb; i++) sim.Tick();
                Pruefe.Gleich(KarrenZustand.ZumMarkt, karren.Zustand, "unterwegs");
                Pruefe.Wahr(karren.BelegteFlaechen <= karren.Daten.Sorten, $"überladen: {string.Join(", ", karren.Ladung)}");
                Pruefe.Gleich(10, b.ImLager("Farbe") + karren.Ladung.GetValueOrDefault("Farbe"), "Farbe ist noch da");
                Pruefe.Gleich(200, b.ImLager("Kerze") + karren.Ladung.GetValueOrDefault("Kerze"), "Kerzen sind noch da");
            }
        }),

        ("Fund Brand: Wird eine brennende Werkstatt verkauft, läuft die Partie geladen und ungeladen gleich weiter (Einschlag, Funkenflug, Meldung am Ende)", () =>
        {
            var (sim, spieler) = Partie("Schmied");
            var w = sim.Wirtschaft!;
            sim.EntwicklerErlaubt = true;
            Pruefe.Wahr(w.Ausfuehren(spieler, new EntwicklerStand(4)).Erfolg, "Stand");
            var grube = w.FreieLiegenschaften.First(l => l.Art == Betriebsart.Mine).Name;
            Pruefe.Wahr(w.Ausfuehren(spieler, new LiegenschaftErwerben(grube)).Erfolg, "eine Grube, damit die Werkstatt nicht der letzte Betrieb ist");
            var werkstatt = w.Betriebe.First(b => b.Konto == spieler && b.IstWerkstatt).Name;
            Pruefe.Wahr(w.Ausfuehren(spieler, new EntwicklerBlitz(werkstatt)).Erfolg, "Blitz");
            var e = w.Blitz.Einschlaege[^1];
            GleichNachDemLaden(sim, "im Brand"); // Gegenprobe: vor dem Verkauf steht der Betrieb im Spielstand
            Pruefe.Wahr(Speicherung.Speichern(sim, spieler, Zeitpunkt).Contains($"\"Betrieb\": \"{werkstatt}\""), "Betrieb im Spielstand");
            Pruefe.Wahr(w.Ausfuehren(spieler, new BetriebVerkaufen(werkstatt)).Erfolg, "verkaufen");
            GleichNachDemLaden(sim, "nach dem Verkauf");
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, Zeitpunkt));
            while (sim.Zeit.VergangeneMinuten <= e.BrandEnde + 1) { sim.Tick(); geladen.Tick(); }
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen), "nach dem Brand");
            Pruefe.Wahr(w.Meldungsverlauf.Any(m => m.Text.Contains("brennt nicht mehr – es bleibt Ruß.")), "Meldung ohne Haus");
        }),

        ("Fund Entwicklergulden: Zweimal die größte Zahl ergibt nicht Unendlich", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie());
            sim.EntwicklerErlaubt = true;
            Pruefe.Wahr(sim.Wirtschaft!.Ausfuehren(spieler, new EntwicklerGulden(double.MaxValue)).Erfolg, "einmal"); // Gegenprobe
            Pruefe.Wahr(!sim.Wirtschaft.Ausfuehren(spieler, new EntwicklerGulden(double.MaxValue)).Erfolg, "zweimal");
            Pruefe.Wahr(double.IsFinite(spieler.Vermoegen), "endlich");
        }),

        ("Fund Entwicklertod: Stirbt ein Haus per Entwicklerbefehl aus, stehen seine Betriebe sofort zum Verkauf – in der Pause gespeichert und geladen ist es derselbe Zustand", () =>
        {
            var (sim, spieler) = Partie("Schmied");
            var w = sim.Wirtschaft!;
            sim.EntwicklerErlaubt = true;
            var haus = w.Rivalen[0].Konto;
            var betrieb = w.Betriebe.First(b => b.Konto == haus).Name;
            GleichNachDemLaden(sim, "vorher"); // Gegenprobe
            Pruefe.Wahr(w.Ausfuehren(spieler, new EntwicklerTod(w.Familien.Von(haus)!.Oberhaupt.Nummer)).Erfolg, "Tod");
            Pruefe.Wahr(haus.IstErloschen, "ledig und ohne Kinder: erloschen");
            GleichNachDemLaden(sim, "nach dem Tod");
            Pruefe.Wahr(w.FreieLiegenschaften.Any(l => l.Name == betrieb), $"{betrieb} steht zum Verkauf");
        }),
    };

    /// <summary>Speichern, laden: derselbe Zustand (Prüfsumme des Kerns).</summary>
    static void GleichNachDemLaden(Simulation sim, string wann)
    {
        var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, null, Zeitpunkt));
        Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen), $"Zustand {wann}: {Dauertestregeln.Unterschied(
            Dauertestregeln.Bytes(Dauertestregeln.Stand(sim, true)), Dauertestregeln.Bytes(Dauertestregeln.Stand(geladen, true)))}");
    }
}
