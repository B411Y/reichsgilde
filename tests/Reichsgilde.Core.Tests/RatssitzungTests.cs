using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Kartenbau.Staedte;

/// <summary>
/// Tests für die sichtbare Ratssitzung (PR #202): Tagesordnung mit Stimmen und Begründungen, Ergebnis je Punkt. Seit der Stimmrunde
/// (Ratssitzung PR 8) läuft die Sitzung am Jahresende in einem Zug, gestimmt wird vorher; der frühere Halt ist entfernt (30.11.2026).
/// </summary>
static class RatssitzungTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Simulation NeueSimulation(int startwert = 7) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert }, wirtschaftsdaten: Daten.Value);

    static void Ok(Stadtwirtschaft w, Konto k, Befehl befehl)
    {
        var e = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(e.Erfolg, e.Meldung);
    }

    static void Abgelehnt(Stadtwirtschaft w, Konto k, Befehl befehl, string grund)
    {
        var e = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains(grund), $"erwartet abgelehnt mit „{grund}“, war: {e.Erfolg} – {e.Meldung}");
    }

    /// <summary>Tickt bis zum Jahresende; danach ist die Ratssitzung abgehalten (<see cref="Stadtrat.LetzteRatssitzung"/>).</summary>
    static void BisJahresende(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    /// <summary>Tickt bis zur Stimmrunde vor der Ratssitzung (die letzten Minuten des Jahres).</summary>
    static void BisStimmrunde(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (!sim.Wirtschaft!.Rat.StimmrundeLaeuft && sim.Zeit.Jahr == jahr) sim.Tick();
        Pruefe.Wahr(sim.Wirtschaft.Rat.StimmrundeLaeuft, "Die Stimmrunde sollte laufen.");
    }

    /// <summary>
    /// Ruft <paramref name="aktion"/> einmal mitten in der nächsten Ratssitzung auf: aus ihrer ersten Meldung (die Sitzung meldet ihr Protokoll,
    /// bevor sie endet). Sonst ist eine laufende Sitzung von außen nicht zu sehen – sie läuft am Jahresende in einem Zug. Dort läuft ein Tick:
    /// Befehle darum direkt an die Wirtschaft (<see cref="Stadtwirtschaft.Ausfuehren"/>), nicht über den Boten.
    /// </summary>
    internal static void InDerSitzung(Stadtwirtschaft w, Action aktion)
    {
        var erledigt = false;
        w.Meldung += _ =>
        {
            if (erledigt || w.Rat.LaufendeSitzung is null) return;
            erledigt = true;
            aktion();
        };
    }

    /// <summary>
    /// Ein voller Rat: Reformer (Gefängniswärter) beantragt Statut A, katholischen Stadtglauben, 4 % Steuer und ein Fest; ein Bewerber will
    /// Zöllner werden (hat zwei Ratsherren beschenkt); der Spieler sitzt als Marktmeister, eine KI als Stadthauptmann.
    /// Ohne den Spieler steht es beim Statut 3 zu 3 (der Bürgermeister ist dafür), bei der Wahl 2 zu 3 für den Ratsherrn im Amt.
    /// Läuft ein Jahr, stellt die KI womöglich eigene Anträge oder bewirbt sich – Tests, die ticken, zählen die Punkte deshalb nicht fest.
    /// </summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto Spieler, Konto Reformer, Konto Bewerber, Konto Ki) Aufbau(int startwert = 7)
    {
        var sim = NeueSimulation(startwert);
        var w = sim.Wirtschaft!;
        var reformer = StadtkasseTests.Haus(w, "Reformer", 50_000);
        StadtkasseTests.Sitz(w, "Gefängniswärter", reformer);
        var spieler = StadtkasseTests.Haus(w, "Spieler", 50_000);
        StadtkasseTests.Sitz(w, "Marktmeister", spieler);
        var ki = StadtkasseTests.Haus(w, "KI-Haus", 50_000);
        w.KiAnmelden(ki, KiProfil.Standard);
        StadtkasseTests.Sitz(w, "Stadthauptmann", ki);
        var bewerber = w.KontoEroeffnen("Bewerber", startvermoegen: 1_000_000);
        Ok(w, Wohnhaushilfe.MitWohnhaus(w, bewerber), new StandErwerben());
        bewerber.Schaden(bewerber.Vermoegen - 20_000);
        Ok(w, reformer, new StatutBeantragen(Fronstatut.FreieStadt));
        Ok(w, reformer, new StadtglaubeBeantragen(Konfession.Katholisch));
        StadtkasseTests.KasseAuf(w, 9_000);
        Ok(w, reformer, new SteuersatzBeantragen(4));
        Ok(w, reformer, new FestBeantragen());
        return (sim, w, spieler, reformer, bewerber, ki);
    }

    /// <summary>Bewerbung um den Zöllner mit Geschenken an zwei Ratsherren – erst nach dem Antrag, damit die Gunst dort nicht zählt.</summary>
    static void Bewerben(Stadtwirtschaft w, Konto bewerber)
    {
        Ok(w, bewerber, new AmtBewerben("Zöllner"));
        foreach (var name in new[] { "Ulrich Wendelstein", "Aelindra vom Silberhain" })
            Ok(w, bewerber, new Schenken(name, 1000));
    }

    static string Zaehlung(Sitzungsergebnis e) =>
        $"{e.Ja}:{e.Nein}:{e.Enthaltung}:{e.Buergermeister}:{e.Angenommen}:{e.Gewaehlt}:{string.Join(",", e.Zaehlung.Select(z => $"{z.Kandidat}={z.Stimmen}"))}";

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Ratssitzung: Die Tagesordnung nennt alle Punkte in der Reihenfolge der Sitzung – mit Antragsteller, Begründung und je Sitz Stimme und Grund", () =>
        {
            var (_, w, spieler, reformer, bewerber, ki) = Aufbau();
            Bewerben(w, bewerber);
            var punkte = w.Rat.Sitzungsvorschau();
            Pruefe.Gleich("Statut|Stadtglaube|Steuersatz|Fest|Wahl", string.Join("|", punkte.Select(p => p.Thema)));
            Pruefe.Gleich("1|2|3|4|5", string.Join("|", punkte.Select(p => p.Nummer)));
            Pruefe.Gleich("Wahl zum Zöllner", punkte[4].Titel);
            Pruefe.Gleich("Bewerber|Hinnerk Tannenkamp", string.Join("|", punkte[4].Kandidaten.Select(k => k.Name)));
            foreach (var p in punkte)
            {
                Pruefe.Wahr(p.Begruendung.Length > 10 && p.Text.Length > 3, $"{p.Titel}: „{p.Text}“ – „{p.Begruendung}“");
                Pruefe.Wahr(p.Stimmen.Count > 0 && p.Stimmen.All(s => s.Begruendung.Length > 5), $"{p.Titel}: {string.Join(" | ", p.Stimmen.Select(s => s.Begruendung))}");
                Pruefe.Gleich<Sitzungsergebnis?>(null, p.Ergebnis);
                if (p.Thema != Sitzungsthema.Wahl)
                {
                    Pruefe.Gleich(reformer, p.Antragsteller);
                    Pruefe.Gleich(7, p.Stimmen.Count);
                    // Die Vorschau zählt dieselben Stimmen wie die Liste.
                    Pruefe.Gleich((p.Stimmen.Count(s => s.Ja == true), p.Stimmen.Count(s => s.Ja == false), p.Stimmen.Count(s => s.Ja is null)),
                                  (p.Vorschau.Ja, p.Vorschau.Nein, p.Vorschau.Enthaltung));
                    Pruefe.Gleich("Eigener Antrag.", p.Stimmen.Single(s => s.Haus == reformer).Begruendung);
                }
            }
            // Wie die Prognosen der Ratskammer.
            Pruefe.Gleich((3, 3, 1, (bool?)true), (punkte[0].Vorschau.Ja, punkte[0].Vorschau.Nein, punkte[0].Vorschau.Enthaltung, punkte[0].Vorschau.Buergermeister));
            Pruefe.Gleich(w.Rat.AbstimmungsPrognose(reformer, Fronstatut.FreieStadt), (punkte[0].Vorschau.Ja, punkte[0].Vorschau.Nein, punkte[0].Vorschau.Enthaltung, punkte[0].Vorschau.Buergermeister));
            Pruefe.Gleich(w.Glaube.AbstimmungsPrognose(reformer, Konfession.Katholisch), (punkte[1].Vorschau.Ja, punkte[1].Vorschau.Nein, punkte[1].Vorschau.Enthaltung, punkte[1].Vorschau.Buergermeister));
            Pruefe.Gleich(w.Ratsantraege.Prognose(w.Ratsantraege.Antrag(Antragsart.Fest)!), (punkte[3].Vorschau.Ja, punkte[3].Vorschau.Nein, punkte[3].Vorschau.Enthaltung, punkte[3].Vorschau.Buergermeister));
            // Der Spieler darf stimmen (Frei), die KI und die Ratsherren nicht; die KI begründet aus ihrer Rechnung.
            var statut = punkte[0];
            Pruefe.Wahr(statut.Stimmen.Single(s => s.Haus == spieler).Frei, "Spieler frei");
            Pruefe.Wahr(statut.Stimmen.Where(s => s.Haus != spieler).All(s => !s.Frei), "nur der Spieler frei");
            Pruefe.Gleich("Keine Stimme gesetzt – Enthaltung.", statut.Stimmen.Single(s => s.Haus == spieler).Begruendung);
            Pruefe.Wahr(statut.Stimmen.Single(s => s.Haus == ki).Begruendung.Contains("Gulden"), statut.Stimmen.Single(s => s.Haus == ki).Begruendung);
            Pruefe.Wahr(statut.Stimmen.Where(s => s.Haus is null).All(s => s.Begruendung.Contains("Haltung") || s.Begruendung.Contains("Meinung")),
                        string.Join(" | ", statut.Stimmen.Select(s => s.Begruendung)));
            // Wahl: Es wählen die höheren Ämter (ohne Kandidaten); der Spieler wählt nach der Vorgabe.
            var wahl = punkte[4];
            Pruefe.Gleich(5, wahl.Stimmen.Count);
            Pruefe.Wahr(wahl.Stimmen.Single(s => s.Haus == spieler).Begruendung.Contains("Vorgabe"), wahl.Stimmen.Single(s => s.Haus == spieler).Begruendung);
            Pruefe.Gleich("Hinnerk Tannenkamp", wahl.Stimmen.Single(s => s.Haus == spieler).Kandidat);
            Pruefe.Wahr(wahl.Stimmen.Where(s => s.Haus is null && !s.Los).All(s => s.Begruendung.Contains("Punkte")), string.Join(" | ", wahl.Stimmen.Select(s => s.Begruendung)));
            Pruefe.Gleich("Bewerber=2,Hinnerk Tannenkamp=3", string.Join(",", wahl.Vorschau.Zaehlung.Select(z => $"{z.Kandidat}={z.Stimmen}")));
            Pruefe.Gleich("Hinnerk Tannenkamp", wahl.Vorschau.Gewaehlt);
            // Ohne Rat keine Punkte.
            var ohne = new Simulation(Partieeinstellungen.Standard, wirtschaftsdaten: Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));
            Pruefe.Wahr(ohne.Wirtschaft!.Rat.Sitzungsvorschau().Count == 0 || ohne.Wirtschaft.Rat.IstAktiv, "ohne Anträge keine Punkte");
        }),

        ("Ratssitzung: Am Jahresende in einem Zug – jeder Punkt abgehalten, seine Vorschau beim Abhalten ist sein Ergebnis, danach JahrBeendet", () =>
        {
            var (sim, w, spieler, reformer, bewerber, _) = Aufbau();
            Bewerben(w, bewerber);
            var jahre = new List<int>();
            sim.JahrBeendet += j =>
            {
                jahre.Add(j);
                Pruefe.Wahr(sim.Ratssitzung is null && w.Rat.LetzteRatssitzung is { IstBeendet: true }, "JahrBeendet erst nach der Sitzung");
            };
            var jahr = sim.Zeit.Jahr;
            BisJahresende(sim);
            Pruefe.Gleich<Ratssitzung?>(null, sim.Ratssitzung);
            var sitzung = w.Rat.LetzteRatssitzung!;
            Pruefe.Gleich(jahr, sitzung.Jahr);
            Pruefe.Wahr(sitzung.IstBeendet, "beendet");
            var anzahl = sitzung.Anzahl;
            Pruefe.Wahr(anzahl >= 5, $"{anzahl} Punkte");
            Pruefe.Gleich(anzahl, sitzung.Punkte.Count);
            Pruefe.Gleich(anzahl, sitzung.Abgehalten.Count);
            Pruefe.Gleich("Statut|Stadtglaube|Steuersatz", string.Join("|", sitzung.Punkte.Take(3).Select(p => p.Thema)));
            var n = 0;
            foreach (var punkt in sitzung.Abgehalten)
            {
                n++;
                Pruefe.Gleich(n, punkt.Nummer);
                Pruefe.Wahr(punkt.Ergebnis is not null && punkt.Ergebnis.Protokoll.Count > 0, $"{punkt.Titel}: Ergebnis mit Protokoll");
                if (!punkt.Stimmen.Any(s => s.Los) && !punkt.Vorschau.Stichentscheid || punkt.Thema != Sitzungsthema.Wahl)
                    Pruefe.Gleich(Zaehlung(punkt.Vorschau), Zaehlung(punkt.Ergebnis! with { Protokoll = Array.Empty<string>() }), punkt.Titel);
                Pruefe.Wahr(sitzung.StimmeVerboten(punkt, spieler)!.Contains("schon abgestimmt"), "abgehalten");
            }
            Pruefe.Gleich($"{jahr}", string.Join(",", jahre));
            Pruefe.Gleich(Fronstatut.FreieStadt, w.Statut);
            Pruefe.Gleich((Konfession?)Konfession.Katholisch, w.Glaube.Stadtglaube);
            Pruefe.Gleich("Hinnerk Tannenkamp", w.Rat.AmtNamens("Zöllner")!.Inhaber);
            Pruefe.Gleich("Hinnerk Tannenkamp", sitzung.Abgehalten.Single(p => p.Amt?.Name == "Zöllner").Ergebnis!.Gewaehlt);
            // Die Zeit läuft gleich weiter, Speichern geht.
            var minuten = sim.Zeit.VergangeneMinuten;
            sim.Tick();
            Pruefe.Gleich(minuten + 1, sim.Zeit.VergangeneMinuten);
            Pruefe.Gleich<string?>(null, Speicherung.SpeichernVerboten(sim));
        }),

        ("Ratssitzung: Der Spieler stimmt in der Stimmrunde – sein Nein kippt Statut und Glauben, seine Stimme entscheidet die Wahl; in der Sitzung wird nur abgestimmt", () =>
        {
            var (sim, w, spieler, reformer, bewerber, _) = Aufbau();
            Bewerben(w, bewerber);
            BisStimmrunde(sim);
            var statut = w.Rat.Stimmrunde(spieler).Single(p => p.Thema == Sitzungsthema.Statut);
            Pruefe.Gleich(true, statut.Vorschau.Angenommen);
            Ok(w, spieler, new StatutStimme(false));
            statut = w.Rat.Stimmrunde(spieler).Single(p => p.Thema == Sitzungsthema.Statut);
            Pruefe.Gleich((bool?)false, statut.Stimmen.Single(s => s.Haus == spieler).Ja);
            Pruefe.Gleich("Stimme des Hauses.", statut.Stimmen.Single(s => s.Haus == spieler).Begruendung);
            Pruefe.Gleich(false, statut.Vorschau.Angenommen);
            Ok(w, spieler, new StadtglaubeStimme(false));
            Ok(w, spieler, new WahlStimme("Zöllner", "Bewerber"));
            var glaubeVorher = w.Rat.Stimmrunde(spieler).Single(p => p.Thema == Sitzungsthema.Stadtglaube);
            Pruefe.Gleich((bool?)false, glaubeVorher.Stimmen.Single(s => s.Haus == spieler).Ja);
            // In der Sitzung (aus ihrer Meldung) wird nur abgestimmt – alles andere wartet, bis sie vorbei ist.
            var inDerSitzung = new List<Befehlsergebnis>();
            InDerSitzung(w, () =>
            {
                inDerSitzung.Add(w.Ausfuehren(spieler, new AmtBewerben("Kämmerer")));
                inDerSitzung.Add(w.Ausfuehren(reformer, new Schenken("Ulrich Wendelstein", 10)));
            });
            BisJahresende(sim);
            Pruefe.Gleich(2, inDerSitzung.Count);
            Pruefe.Wahr(inDerSitzung.All(e => !e.Erfolg && e.Meldung.Contains("Ratssitzung läuft")), string.Join(" | ", inDerSitzung.Select(e => e.Meldung)));
            var sitzung = w.Rat.LetzteRatssitzung!;
            Pruefe.Gleich(4, sitzung.Abgehalten.Single(p => p.Thema == Sitzungsthema.Statut).Ergebnis!.Nein);
            Pruefe.Gleich(glaubeVorher.Vorschau.Nein, sitzung.Abgehalten.Single(p => p.Thema == Sitzungsthema.Stadtglaube).Ergebnis!.Nein);
            Abgelehnt(w, spieler, new StatutStimme(true), "kein Antrag zum Statut"); // schon abgestimmt
            Pruefe.Gleich(Fronstatut.Bestienfron, w.Statut);
            Pruefe.Gleich(bewerber, w.Rat.AmtNamens("Zöllner")!.Konto);
            var wahl = sitzung.Abgehalten.Single(p => p.Amt?.Name == "Zöllner");
            Pruefe.Gleich("Bewerber", wahl.Ergebnis!.Gewaehlt);
            Pruefe.Gleich(3, wahl.Ergebnis.Zaehlung.Single(z => z.Haus == bewerber).Stimmen);
        }),

        ("Ratssitzung: Ohne Punkte (keine Anträge, keine Wahl) keine Sitzung; während der Sitzung ruht die Zeit und Speichern ist gesperrt", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var gesehen = false;
            InDerSitzung(w, () => gesehen = true);
            var (statut, glaube, steuer) = (w.Statut, w.Glaube.Stadtglaube, w.Kasse.SteuersatzProzent);
            var inhaber = string.Join("|", w.Rat.Aemter.Select(a => a.Inhaber));
            BisJahresende(sim);
            Pruefe.Wahr(!gesehen, "keine Sitzung ohne Punkte");
            Pruefe.Wahr(w.Rat.LetzteRatssitzung is null or { Abgehalten.Count: 0 }, "nichts abgehalten");
            // Eine leere Sitzung ändert nichts am Rat: Statut, Stadtglaube, Steuersatz, Ämter; die Kasse nur durch das Jahr, nicht durch Beschlüsse.
            Pruefe.Gleich((statut, glaube, steuer), (w.Statut, w.Glaube.Stadtglaube, w.Kasse.SteuersatzProzent));
            Pruefe.Gleich(inhaber, string.Join("|", w.Rat.Aemter.Select(a => a.Inhaber)));
            Pruefe.Gleich(0.0, w.Kasse.Vorjahr![Kassenposten.Feste] + w.Kasse.Vorjahr[Kassenposten.Bauvorhaben]);
            Pruefe.Gleich<Ratssitzung?>(null, sim.Ratssitzung);

            var (sim2, w2, spieler, _, _, _) = Aufbau();
            var geprueft = false;
            InDerSitzung(w2, () =>
            {
                geprueft = true;
                var minuten = sim2.Zeit.VergangeneMinuten;
                sim2.Tick();
                Pruefe.Gleich(0, sim2.Aktualisieren(60));
                Pruefe.Gleich(minuten, sim2.Zeit.VergangeneMinuten);
                Pruefe.Wahr(sim2.Bote.ZeitSteht, "Die Zeit steht in der Sitzung");
                Pruefe.Wahr(Speicherung.SpeichernVerboten(sim2)!.Contains("Ratssitzung"), "Speichern gesperrt");
                var geworfen = false;
                try { Speicherung.Speichern(sim2, spieler); } catch (InvalidOperationException) { geworfen = true; }
                Pruefe.Wahr(geworfen, "Speichern wirft");
            });
            BisJahresende(sim2);
            Pruefe.Wahr(geprueft, "In der Sitzung geprüft");
            Pruefe.Gleich<Ratssitzung?>(null, sim2.Ratssitzung);
            Pruefe.Wahr(w2.Rat.LetzteRatssitzung!.Abgehalten.Count >= 4 && w2.Rat.LetzteRatssitzung.IstBeendet, "durchgelaufen");
            Pruefe.Gleich<string?>(null, Speicherung.SpeichernVerboten(sim2));
        }),

        ("Ratssitzung: Ein Gleichstand bei der Wahl zeigt die Vorschau als Los; im Ergebnis steht der gezogene Kandidat", () =>
        {
            // Zwei Bewerber ohne Geschenke um ein freies Amt ohne Ratsherrn: Jeder Ratsherr sieht beide gleichauf.
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var a = w.KontoEroeffnen("Anna", startvermoegen: 1_000_000);
            var b = w.KontoEroeffnen("Berta", startvermoegen: 1_000_000);
            foreach (var k in new[] { a, b })
            {
                Ok(w, Wohnhaushilfe.MitWohnhaus(w, k), new StandErwerben());
                k.Schaden(k.Vermoegen - 20_000);
                Ok(w, k, new AmtBewerben("Zöllner"));
            }
            var zoellner = w.Rat.AmtNamens("Zöllner")!;
            zoellner.Ratsherr = null;
            var vorschau = w.Rat.Sitzungsvorschau().Single();
            Pruefe.Wahr(vorschau.Stimmen.All(s => s.Los) && vorschau.Vorschau.Stichentscheid, string.Join(" | ", vorschau.Stimmen.Select(s => s.Begruendung)));
            Pruefe.Wahr(vorschau.Stimmen.All(s => s.Begruendung.Contains("Los")), vorschau.Stimmen[0].Begruendung);
            BisJahresende(sim);
            var ergebnis = w.Rat.LetzteRatssitzung!.Abgehalten.Single();
            Pruefe.Wahr(ergebnis.Ergebnis!.Gewaehlt is "Anna" or "Berta", ergebnis.Ergebnis.Gewaehlt ?? "niemand");
            Pruefe.Gleich(ergebnis.Ergebnis.Gewaehlt, zoellner.Inhaber);
            Pruefe.Gleich(ergebnis.Stimmen.Count, ergebnis.Ergebnis.Zaehlung.Sum(z => z.Stimmen));
            foreach (var z in ergebnis.Ergebnis.Zaehlung)
                Pruefe.Gleich(z.Stimmen, ergebnis.Stimmen.Count(s => s.Kandidat == z.Kandidat), z.Kandidat);
            Pruefe.Wahr(ergebnis.Stimmen.All(s => s.Begruendung.Contains("Das Los fiel auf")), ergebnis.Stimmen[0].Begruendung);
        }),

        ("Ratssitzung: Zum Pflaster stimmt der Spieler erst in der Stimmrunde – sein Nein kippt den Antrag", () =>
        {
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json"));
            var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            foreach (var nein in new[] { false, true })
            {
                var (sim, spieler) = Probestadtvorlage.Entwurf(katalog, daten).Ausprobieren(daten, "Schmied");
                var w = sim.Wirtschaft!;
                // Der Spieler beantragt (er hat Aktionspunkte), ein zweites Haus ohne KI stimmt – es spielt hier den Spieler am Tisch.
                var nachbar = w.KontoEroeffnen("Nachbar", startvermoegen: 20_000);
                var nr = w.Karte!.Wege.FindIndex(x => x.Name == "Hauptstraße");
                var aemter = w.Rat.Aemter.OrderBy(a => a.Stufe).ToList();
                (aemter[0].Ratsherr, aemter[0].Konto) = (null, spieler);
                (aemter[1].Ratsherr, aemter[1].Konto) = (null, nachbar);
                Ok(w, spieler, new WegPflasterBeantragen(nr, 0, 40));
                Abgelehnt(w, nachbar, new PflasterStimme(false), "erst in der Stimmrunde");
                Abgelehnt(w, spieler, new PflasterStimme(false), "stimmt ohnehin dafür");
                BisStimmrunde(sim);
                var vorher = w.Rat.Stimmrunde(nachbar).Single(p => p.Thema == Sitzungsthema.Pflaster);
                Pruefe.Wahr(vorher.Text.Contains("Hauptstraße") && vorher.Begruendung.Contains("Karren"), $"{vorher.Text} – {vorher.Begruendung}");
                Pruefe.Wahr(vorher.Stimmen.Single(s => s.Haus == nachbar).Frei, "Nachbar frei");
                Pruefe.Wahr(!vorher.Stimmen.Single(s => s.Haus == spieler).Frei, "Antragsteller nicht frei");
                Pruefe.Wahr(w.Rat.Stimmrunde(spieler).All(p => p.Thema != Sitzungsthema.Pflaster), "Der Antragsteller stimmt nicht in der Stimmrunde");
                if (nein) Ok(w, nachbar, new PflasterStimme(false));
                var p2 = w.Rat.Stimmrunde(nachbar).Single(p => p.Thema == Sitzungsthema.Pflaster);
                BisJahresende(sim);
                var ergebnis = w.Rat.LetzteRatssitzung!.Abgehalten.Single(p => p.Thema == Sitzungsthema.Pflaster).Ergebnis!;
                Pruefe.Gleich(Zaehlung(p2.Vorschau), Zaehlung(ergebnis with { Protokoll = Array.Empty<string>() }));
                Pruefe.Gleich(nein ? 1 : 0, ergebnis.Nein - vorher.Vorschau.Nein, "das Nein des Spielers zählt");
                Pruefe.Wahr(w.Wegebau.Antrag is null, "erledigt");
            }
        }),

        ("Ratssitzung: Das Fest gilt dem Jahr nach der Sitzung – Stimmrunde, Sitzung, Protokoll und Wirkung nennen dasselbe Jahr (Nutzer 30.11.2026)", () =>
        {
            var (sim, w, spieler, reformer, _, _) = Aufbau();
            BisStimmrunde(sim);
            var jahr = sim.Zeit.Jahr; // die Sitzung dieses Jahres tagt am Jahreswechsel jahr/jahr+1
            var festjahr = jahr + 1;
            Ok(w, spieler, new RatsantragStimme(Antragsart.Fest, true)); // damit das Fest sicher angenommen wird
            var vorab = w.Rat.Stimmrunde(spieler).Single(p => p.Antragsart == Antragsart.Fest);
            Pruefe.Wahr(vorab.Text.Contains($"Fest im Jahr {festjahr} "), vorab.Text);
            Pruefe.Wahr(vorab.Vorschau.Angenommen, "Das Fest sollte angenommen werden.");
            var antrag = w.Ratsantraege.Antrag(Antragsart.Fest)!;
            Pruefe.Gleich(vorab.Text, w.Ratsantraege.Beschreibung(antrag));
            Pruefe.Gleich(vorab.Text, w.Ratsantraege.Beschreibung(antrag, jahr));
            Pruefe.Gleich(festjahr, Ratsantraege.FestjahrZurSitzung(jahr));
            string? textInDerSitzung = null;
            InDerSitzung(w, () =>
            {
                Pruefe.Gleich(festjahr, w.Jahr); // die Jahresrechnung steht in der Sitzung schon im neuen Jahr …
                textInDerSitzung = w.Ratsantraege.Beschreibung(antrag, w.Rat.LaufendeSitzung!.Jahr); // … die Sitzung nennt ihr Jahr
            });
            BisJahresende(sim);
            Pruefe.Gleich(vorab.Text, textInDerSitzung);
            var sitzung = w.Rat.LetzteRatssitzung!;
            Pruefe.Gleich(jahr, sitzung.Jahr);
            var punkt = sitzung.Abgehalten.Single(p => p.Antragsart == Antragsart.Fest);
            Pruefe.Gleich(vorab.Text, punkt.Text); // die Szene zeigt denselben Text wie die Stimmrunde
            Pruefe.Wahr(punkt.Ergebnis!.Angenommen, "angenommen");
            var protokoll = string.Join(" | ", punkt.Ergebnis.Protokoll);
            Pruefe.Wahr(protokoll.Contains($"Fest im Jahr {festjahr} ") && protokoll.Contains($"Im Jahr {festjahr} feiert die Stadt"), protokoll);
            Pruefe.Wahr(!protokoll.Contains($"{festjahr + 1}"), "kein Jahr danach: " + protokoll);
            // Die Wirkung: genau im Jahr nach der Sitzung.
            Pruefe.Gleich((int?)festjahr, w.Ratsantraege.FestJahr);
            Pruefe.Gleich(festjahr, sim.Zeit.Jahr);
            Pruefe.Wahr(w.Ratsantraege.FestLaeuft, "Das Fest läuft im Jahr nach der Sitzung.");
            Pruefe.Wahr(w.Ratsantraege.AnsehenBonus(reformer) > 0, "Ansehen im Festjahr");
            // Ein neuer Festantrag nach der Sitzung gilt dem Jahr nach der nächsten Sitzung.
            Pruefe.Wahr(w.Ratsantraege.Beschreibung(new Ratsantrag(Antragsart.Fest, reformer)).Contains($"Fest im Jahr {festjahr + 1} "), "nächstes Fest");
            BisJahresende(sim);
            Pruefe.Wahr(!w.Ratsantraege.FestLaeuft, "Im Jahr danach ist das Fest vorbei.");
        }),
    };
}
