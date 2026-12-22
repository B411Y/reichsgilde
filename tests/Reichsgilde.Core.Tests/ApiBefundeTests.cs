using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Befunde einer Code-Prüfung (22.12.2026): Marktfaktoren gleich nach dem Jahreswechsel, Befehle mit NaN und Unendlich, Überlauf bei riesigen
/// Mengen und die Reihenfolge von Dictionaries im Spielstand. Dazu Gegenproben: Gültige Beträge und Mengen gehen weiter.
/// </summary>
static class ApiBefundeTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly DateTime Zeitpunkt = new(2026, 12, 22, 12, 0, 0);
    static readonly double[] KeineZahlen = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
    static readonly Dictionary<string, int> Nichts = new();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("API-Befund 1: In der ersten Minute des Jahres kostet Schnaps im Original so viel wie in der geladenen Partie", Jahreswechsel),
        ("API-Befund 2: Kasse, Zins und Kredit lehnen NaN und Unendlich ab", BankOhneZahl),
        ("API-Befund 2: Schweigegeld, Schutzgeld und Lösegeld lehnen NaN und Unendlich ab", GaunerOhneZahl),
        ("API-Befund 2: Geschenke und Brautwerbung mit NaN oder Unendlich verderben kein Vermögen", GeschenkeOhneZahl),
        ("API-Befund 2: Bauen an der Front und Wegebau mit NaN oder Unendlich gehen nicht", BauenOhneZahl),
        ("API-Befund 3: Ein Handelsauftrag mit riesiger Menge scheitert am Platz, bevor der Preis gerechnet wird", HandelsauftragRiesig),
        ("API-Befund 3: Ein Schiffsauftrag mit riesiger Menge scheitert am Laderaum, bevor der Preis gerechnet wird", SchiffsauftragRiesig),
        ("API-Befund 3: Handeln am Markt mit riesiger Menge scheitert an den Ladeflächen", KarrenHandelnRiesig),
        ("API-Befund 3: Riesige Zahl an Arbeitern scheitert an den Plätzen", EinstellenRiesig),
        ("API-Befund 4: Bewerbung zurückgezogen und nach dem Laden erneuert – gleiche Prüfsumme", RatReihenfolge),
        ("API-Befund 4: Ware vom Karren geladen, abgeladen und nach dem Laden wieder geladen – gleiche Prüfsumme", KarrenReihenfolge),
        ("API-Befund 4: Das Gedächtnis der KI ergibt in jeder Reihenfolge dieselbe Prüfsumme", KiReihenfolge),
    };

    // ── Hilfen ───────────────────────────────────────────────────────────────

    static Simulation Neu(int stunde = 9, bool selbst = false, Wirtschaftsdaten? daten = null) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400, KarrenSelbstFahren = selbst },
            new Spielzeit(stunde * 60 - Spielzeit.TagesbeginnMinute), daten ?? Daten.Value);

    static Dictionary<string, int> D(params (string Ware, int Stueck)[] x) => x.ToDictionary(y => y.Ware, y => y.Stueck);

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static void Nein(Befehlsergebnis e, string teil) =>
        Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains(teil, StringComparison.Ordinal), $"abgelehnt mit „{teil}“ erwartet, war {(e.Erfolg ? "angenommen" : "abgelehnt")}: {e.Meldung}");

    /// <summary>Rechnet mit Frist: Ohne Prüfung vorab zählte der Preis Milliarden Stück einzeln.</summary>
    static T Schnell<T>(Func<T> rechnung)
    {
        var lauf = Task.Run(rechnung);
        Pruefe.Wahr(lauf.Wait(TimeSpan.FromSeconds(5)), "nach 5 Sekunden noch nicht fertig – die Menge wird nicht vorher abgelehnt");
        return lauf.Result;
    }

    static (Simulation Sim, Konto Spieler) Geladen(Simulation sim, Konto spieler)
    {
        var (kopie, k) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, Zeitpunkt));
        return (kopie, k!);
    }

    static void GleichePruefsumme(Simulation a, Simulation b, string wann) =>
        Pruefe.Gleich(Zustandspruefsumme.Berechnen(a), Zustandspruefsumme.Berechnen(b), wann);

    /// <summary>Sammelt die Fehler, damit ein Lauf alle Lücken auf einmal zeigt.</summary>
    static void Alles(IEnumerable<(string Name, Action Probe)> proben)
    {
        var fehler = new List<string>();
        foreach (var (name, probe) in proben)
            try { probe(); }
            catch (Exception e) { fehler.Add($"{name}: {e.Message}"); }
        Pruefe.Wahr(fehler.Count == 0, string.Join(" | ", fehler));
    }

    // ── Befund 1 ─────────────────────────────────────────────────────────────

    static void Jahreswechsel()
    {
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 33 },
            Daten.Value, new NeuePartie());
        var winter = false;
        for (var jahr = 0; jahr < 4; jahr++)
        {
            var altes = sim.Zeit.Jahr;
            while (sim.Zeit.Jahr == altes) sim.Tick();
            winter |= sim.Wirtschaft!.Jahreszeiten.DiesesJahr is not null;
            var (kopie, spieler2) = Geladen(sim, spieler);
            var a = sim.Wirtschaft.Ausfuehren(spieler, new SchnapsKaufen(3));
            var b = kopie.Wirtschaft!.Ausfuehren(spieler2, new SchnapsKaufen(3));
            Ok(a);
            Pruefe.Gleich(a.Meldung, b.Meldung, $"{sim.Zeit.DatumText}, erste Minute");
            GleichePruefsumme(sim, kopie, $"{sim.Zeit.DatumText}, nach dem Kauf");
            sim.Tick();
            kopie.Tick();
            GleichePruefsumme(sim, kopie, $"{sim.Zeit.DatumText}, eine Minute später");
        }
        Pruefe.Wahr(winter, "kein Winter unter den vier Jahren – der Test prüft den Preis nicht");
    }

    // ── Befund 2 ─────────────────────────────────────────────────────────────

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb B, Konto Nehmer) Bank()
    {
        var sim = Neu();
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Haus Fugger", startvermoegen: 20_000);
        var b = w.BetriebEroeffnen("Wechselstube Fugger", Betriebsart.Wechselstube, k, startkarren: "");
        w.Einstellen(b, "Geselle", b.Plaetze);
        Ok(w.Ausfuehren(k, new KasseEinlegen(b.Name, 1_000)));
        return (sim, w, k, b, w.KontoEroeffnen("Haus Nehmer", startvermoegen: 20_000));
    }

    static void BankOhneZahl()
    {
        IEnumerable<(string, Action)> Proben()
        {
            foreach (var x in KeineZahlen)
                foreach (var name in new[] { "KasseEinlegen", "KasseAbheben", "ZinsSetzen", "KreditAufnehmen" })
                    yield return ($"{name}({x})", () =>
                    {
                        var (sim, w, k, b, nehmer) = Bank();
                        var vorher = Zustandspruefsumme.Berechnen(sim);
                        var e = name switch
                        {
                            "KasseEinlegen" => w.Ausfuehren(k, new KasseEinlegen(b.Name, x)),
                            "KasseAbheben" => w.Ausfuehren(k, new KasseAbheben(b.Name, x)),
                            "ZinsSetzen" => w.Ausfuehren(k, new ZinsSetzen(b.Name, x)),
                            _ => w.Ausfuehren(nehmer, new KreditAufnehmen(k.Inhaber, x, 2)),
                        };
                        Pruefe.Wahr(!e.Erfolg, $"angenommen: {e.Meldung}");
                        Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(sim), "Zustand unverändert");
                        if (name == "KreditAufnehmen") Pruefe.Wahr(w.Bank.KreditVerboten(k, nehmer, x, 2) is not null, "Vorabprüfung der Oberfläche");
                    });
        }
        Alles(Proben());

        // Gegenprobe: gültige Beträge gehen weiter, Abheben nimmt weiter höchstens die Kasse.
        var (_, w, k, b, nehmer) = Bank();
        Ok(w.Ausfuehren(k, new KasseEinlegen(b.Name, 500)));
        Ok(w.Ausfuehren(k, new ZinsSetzen(b.Name, w.Bank.Daten.Kredit.ZinsHoechstens)));
        Ok(w.Ausfuehren(nehmer, new KreditAufnehmen(k.Inhaber, 100, 2)));
        Ok(w.Ausfuehren(k, new KasseAbheben(b.Name, 1e300)));
        Pruefe.Gleich(0.0, w.Bank.Kasse(b), "Kasse leer");
    }

    static (Simulation Sim, Stadtwirtschaft W, Konto Dieb, Konto Opfer, int Tochter) Diebeshaus()
    {
        var sim = Neu();
        var w = sim.Wirtschaft!;
        var dieb = w.KontoEroeffnen("Familie Elster", startvermoegen: 10_000);
        dieb.Aktionspunkte.Setzen(10);
        var gilde = w.BetriebEroeffnen("Diebesgilde Elster", Betriebsart.Diebesgilde, dieb, startkarren: "");
        w.Einstellen(gilde, "Geselle", gilde.Plaetze);
        var opfer = w.KontoEroeffnen("Haus Eisenbart", startvermoegen: 10_000);
        w.BetriebEroeffnen("Gießerei Eisenbart", Betriebsart.Giesserei, opfer, startkarren: "").Einlagern("Dolch", 20);
        w.Familien.Gruenden(opfer, Volk.Mensch, Geschlecht.Mann, alter: 50);
        var tochter = w.Familien.KindAufnehmen(opfer, 20).Nummer;
        for (var i = 0; i < 3; i++) // genug Beweise für einen Erpresserbrief
            w.Justiz.BeweisGeben(dieb, w.Justiz.TatMelden(opfer, Vergehen.Diebstahl, $"Bürger {i}", 100)!);
        return (sim, w, dieb, opfer, tochter);
    }

    static void GaunerOhneZahl()
    {
        IEnumerable<(string, Action)> Proben()
        {
            foreach (var x in KeineZahlen)
            {
                yield return ($"Erpressen({x})", () => { var (_, w, d, o, _) = Diebeshaus(); Nein(w.Ausfuehren(d, new Erpressen(o.Inhaber, x)), "Wie viel Schweigegeld"); });
                yield return ($"SchutzgeldFordern({x})", () => { var (_, w, d, o, _) = Diebeshaus(); Nein(w.Ausfuehren(d, new SchutzgeldFordern(o.Inhaber, x)), "Wie viel Schutzgeld"); });
                yield return ($"Entfuehren({x})", () => { var (_, w, d, o, t) = Diebeshaus(); Nein(w.Ausfuehren(d, new Entfuehren(o.Inhaber, t, x)), "Wie viel Lösegeld"); });
            }
            // Gegenprobe
            yield return ("gültige Beträge", () =>
            {
                var (_, w, d, o, t) = Diebeshaus();
                Ok(w.Ausfuehren(d, new Erpressen(o.Inhaber, 500)));
                Ok(w.Ausfuehren(d, new SchutzgeldFordern(o.Inhaber, 300)));
                Ok(w.Ausfuehren(d, new Entfuehren(o.Inhaber, t, 400)));
            });
        }
        Alles(Proben());
    }

    static void GeschenkeOhneZahl()
    {
        IEnumerable<(string, Action)> Proben()
        {
            foreach (var x in KeineZahlen)
                foreach (var name in new[] { "Schenken", "Aktivitaet", "Werben" })
                    yield return ($"{name}({x})", () =>
                    {
                        var sim = Neu();
                        var w = sim.Wirtschaft!;
                        var k = w.KontoEroeffnen("Haus Schenk", startvermoegen: 20_000);
                        k.Aktionspunkte.Setzen(10);
                        w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 25);
                        var ratsherr = w.Rat.Ratsherren[0];
                        var e = name switch
                        {
                            "Schenken" => w.Ausfuehren(k, new Schenken(ratsherr.Name, x)),
                            "Aktivitaet" => w.Ausfuehren(k, new Aktivitaet("Geschenk",ratsherr.Kennung, x)),
                            _ => w.Ausfuehren(k, new Werben(w.Familien.Kandidaten.First(c => w.Familien.WerbenVerboten(k, c) is null).Person.Nummer, x)),
                        };
                        // Werben zahlt höchstens, was dieses Jahr noch wirkt: Unendlich heißt dort „so viel wie möglich“ und bleibt eine Zahl.
                        Pruefe.Gleich(name == "Werben" && double.IsPositiveInfinity(x), e.Erfolg, e.Meldung);
                        Pruefe.Wahr(double.IsFinite(k.Vermoegen) && k.Vermoegen >= 0, $"Vermögen {k.Vermoegen}");
                        Pruefe.Wahr(Zustandspruefsumme.Berechnen(sim) is not null, "speicherbar");
                    });
        }
        Alles(Proben());
    }

    static void BauenOhneZahl()
    {
        var (sim, k) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Daten.Value, new NeuePartie(Startvermoegen: 100_000),
            karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
        var w = sim.Wirtschaft!;
        var parzellen = w.Bauen.ZeilenFronten!.Abschnitte.SelectMany(a => a.Parzellen).ToList();
        Pruefe.Wahr(parzellen.Count > 20, "Häuserzeilen");
        IEnumerable<(string, Action)> Proben()
        {
            foreach (var x in KeineZahlen)
            {
                yield return ($"freie Form({x})", () => Pruefe.Wahr(w.Bauen.PlatzVerboten(new WohnhausBauen(1, x, x, 0)) is not null, "erlaubt"));
                yield return ($"Weg({x})", () => Pruefe.Wahr(w.Wegebau.Vorschau(k, 0, x, x, Belagstufe.Pflaster).Verboten is not null, "erlaubt"));
                yield return ($"Front({x})", () =>
                {
                    foreach (var p in parzellen)
                        foreach (var b in new BauBefehl[] { new WohnhausBauen(1, 0, 0, 0), new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) })
                            Pruefe.Wahr(w.Bauen.PlatzVerboten(b with { Front = new Frontstelle(p.Kennung, x) }) is not null, $"erlaubt: {b.GetType().Name} an {p.Kennung}");
                });
            }
        }
        Alles(Proben());
    }

    // ── Befund 3 ─────────────────────────────────────────────────────────────

    static void HandelsauftragRiesig()
    {
        var w = Neu().Wirtschaft!;
        var k = w.KontoEroeffnen("Haus Händler", startvermoegen: 5_000);
        var b = w.BetriebEroeffnen("Gießerei Händler", Betriebsart.Giesserei, k);
        b.Einlagern("Gold", 10);
        IEnumerable<(string, Action)> Proben()
        {
            foreach (var menge in new[] { int.MaxValue, int.MaxValue - 5, 1_000_000_000 })
            {
                yield return ($"{menge} Gold", () => Nein(Schnell(() => w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Nichts, D(("Gold", menge))))), "Zu viel zum Einkaufen"));
                yield return ($"{menge} Gold und Eisen", () =>
                    Nein(Schnell(() => w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Nichts, D(("Gold", menge), ("Eisen", menge))))), "Zu viel zum Einkaufen"));
            }
        }
        Alles(Proben());
        var jeFlaeche = b.Karren[0].Daten.KapazitaetJeSorte;
        Nein(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Nichts, D(("Gold", jeFlaeche * b.Karren[0].Daten.Sorten + 1)))), "Zu viel zum Einkaufen");
        Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, Nichts, D(("Gold", jeFlaeche))))); // Gegenprobe: eine volle Ladefläche geht
    }

    static void SchiffsauftragRiesig()
    {
        var w = Neu(daten: Wirtschaftsdaten.AusJson(Datenpfad.MitSchiffshandel())).Wirtschaft!;
        w.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("probestadt")));
        var k = w.KontoEroeffnen("Haus Reeder", startvermoegen: 20_000);
        Ok(w.Ausfuehren(k, new SchiffKaufen()));
        var schiff = w.Schiffahrt.SchiffeVon(k).Single();
        var stadt = w.Schiffahrt.Staedte[0];
        var hin = w.Markt.Staende.Select(s => s.Ware).First(stadt.Kauft);
        var rueck = w.Markt.Staende.Select(s => s.Ware).First(stadt.Verkauft);
        Alles(new (string, Action)[]
        {
            ("Hinfracht", () => Nein(Schnell(() => w.Ausfuehren(k, new SchiffsauftragErteilen(schiff.Name, stadt.Name, D((hin, int.MaxValue)), Nichts))), "Zu viel Hinfracht")),
            ("Rückfracht", () => Nein(Schnell(() => w.Ausfuehren(k, new SchiffsauftragErteilen(schiff.Name, stadt.Name, Nichts, D((rueck, int.MaxValue))))), "Zu viel Rückfracht")),
        });
        Ok(w.Ausfuehren(k, new SchiffsauftragErteilen(schiff.Name, stadt.Name, D((hin, 5)), Nichts))); // Gegenprobe
    }

    static void KarrenHandelnRiesig()
    {
        var sim = Neu(10, selbst: true);
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 5_000);
        var b = w.BetriebEroeffnen("Gießerei Spieler", Betriebsart.Giesserei, k);
        b.Einlagern("Eisen", 10);
        var karren = b.Karren[0];
        Ok(w.Ausfuehren(k, new KarrenBeladen(b.Name, 0, D(("Eisen", 5)))));
        Ok(w.Ausfuehren(k, new KarrenLosschicken(b.Name, new[] { 0 }, null)));
        for (var i = 0; i < 300 && karren.Zustand != KarrenZustand.AmMarkt; i++) sim.Tick();
        Pruefe.Gleich(KarrenZustand.AmMarkt, karren.Zustand);
        Alles(new (string, Action)[]
        {
            ("int.MaxValue", () => Nein(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, Nichts, D(("Eisen", int.MaxValue)))), "So viel fasst")),
            ("int.MaxValue - 5", () => Nein(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, Nichts, D(("Eisen", int.MaxValue - 5)))), "So viel fasst")),
            ("Karren.Flaechen", () =>
            {
                var n = karren.Flaechen(D(("Eisen", int.MaxValue), ("Gold", int.MaxValue)));
                Pruefe.Wahr(n > karren.Daten.Sorten, $"{n} Ladeflächen");
            }),
        });
        Pruefe.Gleich(2, karren.Flaechen(D(("Eisen", karren.Daten.KapazitaetJeSorte + 1), ("Gold", 0))));
        Ok(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, Nichts, D(("Eisen", 3))))); // Gegenprobe
    }

    static void EinstellenRiesig()
    {
        var w = Neu().Wirtschaft!;
        var neue = 0;
        // Bremse: Ohne Prüfung vorab legte die Schleife Milliarden Arbeiter an – der Steckbrief bricht nach 100 ab.
        var b = new Betrieb("Probe", Betriebsart.Giesserei, w.KontoEroeffnen("Haus Probe"), w.Daten,
            steckbrief: (_, _) => { if (++neue > 100) throw new Exception("mehr als 100 Arbeiter eingestellt"); });
        b.Einstellen("Geselle", 1, w.Statut);
        var andere = w.Daten.Arbeitskraefte.Where(x => x.Key != "Geselle" && x.Value.IstErlaubt(w.Statut, b.Ort)).Select(x => x.Key).Order(StringComparer.Ordinal).First();
        Pruefe.WirftMitMeldung(() => b.Einstellen(andere, int.MaxValue, w.Statut), "Arbeitsplätze");
        Pruefe.WirftMitMeldung(() => b.Einstellen(andere, b.Plaetze, w.Statut), "Arbeitsplätze");
        b.Einstellen(andere, b.Plaetze - 1, w.Statut); // Gegenprobe: genau voll geht
        Pruefe.Gleich(b.Plaetze, b.Belegt);
    }

    // ── Befund 4 ─────────────────────────────────────────────────────────────

    static void RatReihenfolge()
    {
        var sim = Neu();
        var w = sim.Wirtschaft!;
        Konto Buerger(string name)
        {
            var k = w.KontoEroeffnen(name, startvermoegen: 1_000_000);
            k.Aktionspunkte.Setzen(50);
            Ok(w.Ausfuehren(Wohnhaushilfe.MitWohnhaus(w, k), new StandErwerben()));
            return k;
        }
        var a = Buerger("Haus A");
        var b = Buerger("Haus B");
        Ok(w.Ausfuehren(a, new AmtBewerben("Zöllner")));
        Ok(w.Ausfuehren(b, new AmtBewerben("Zöllner")));
        Ok(w.Ausfuehren(a, new BewerbungZurueckziehen("Zöllner")));
        var (kopie, a2) = Geladen(sim, a);
        GleichePruefsumme(sim, kopie, "nach dem Laden");
        Ok(w.Ausfuehren(a, new AmtBewerben("Zöllner")));
        Ok(kopie.Wirtschaft!.Ausfuehren(a2, new AmtBewerben("Zöllner")));
        GleichePruefsumme(sim, kopie, "nach der neuen Bewerbung");
    }

    static void KarrenReihenfolge()
    {
        var sim = Neu(selbst: true);
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 5_000);
        var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
        Pruefe.Wahr(grube.Karren[0].Daten.Sorten >= 2, "zwei Ladeflächen");
        grube.Einlagern("Eisen", 10);
        grube.Einlagern("Gold", 10);
        Ok(w.Ausfuehren(k, new KarrenBeladen("Grube", 0, D(("Eisen", 2), ("Gold", 2)))));
        Ok(w.Ausfuehren(k, new KarrenAbladen("Grube", 0, D(("Eisen", 2)))));
        var (kopie, k2) = Geladen(sim, k);
        GleichePruefsumme(sim, kopie, "nach dem Laden");
        Ok(w.Ausfuehren(k, new KarrenBeladen("Grube", 0, D(("Eisen", 1)))));
        Ok(kopie.Wirtschaft!.Ausfuehren(k2, new KarrenBeladen("Grube", 0, D(("Eisen", 1)))));
        GleichePruefsumme(sim, kopie, "wieder beladen");
    }

    static void KiReihenfolge()
    {
        var sim = Neu();
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Haus KI", startvermoegen: 5_000);
        w.BetriebEroeffnen("A-Gießerei", Betriebsart.Giesserei, k);
        w.BetriebEroeffnen("B-Gießerei", Betriebsart.Giesserei, k);
        w.KiAnmelden(k);
        var json = Speicherung.Speichern(sim, k, Zeitpunkt);
        // So stehen die Einträge da, wenn der erste Betrieb zwischendurch gelöscht und wieder eingetragen wurde – bzw. im anderen Rechner nicht.
        string? Pruefsumme(string feld, params string[] reihenfolge)
        {
            var stand = JsonNode.Parse(json)!;
            Rivale(stand)![feld] = new JsonObject(reihenfolge.Select(n => KeyValuePair.Create(n, (JsonNode?)JsonValue.Create(n[0] == 'A' ? 1 : 2))));
            return Zustandspruefsumme.Berechnen(Speicherung.Laden(stand.ToJsonString()).Simulation);
        }
        Alles(new[] { "StundenSeitWechsel", "Verlustjahre", "Lagerwert", "StundenOhnePersonal", "Gesperrt" }.Select(feld => (feld, (Action)(() =>
            Pruefe.Gleich(Pruefsumme(feld, "A-Gießerei", "B-Gießerei"), Pruefsumme(feld, "B-Gießerei", "A-Gießerei"))))));
        Pruefe.Wahr(Pruefsumme("Verlustjahre", "A-Gießerei") != Pruefsumme("Verlustjahre", "B-Gießerei"), "Die Einträge stehen in der Prüfsumme");
    }

    /// <summary>Der erste KI-Rivale im Spielstand, wo immer der Abschnitt „Rivalen“ steht.</summary>
    static JsonObject? Rivale(JsonNode? n) => n switch
    {
        JsonObject o when o["Rivalen"] is JsonArray { Count: > 0 } r => r[0] as JsonObject,
        JsonObject o => o.Select(x => Rivale(x.Value)).FirstOrDefault(x => x is not null),
        _ => null,
    };
}
