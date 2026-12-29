using System.Text;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Würfeln um die Startplätze und Setzen reihum (Nutzer 23.12.2026, <see cref="Startreihenfolge"/>): Wertung, Gleichstand, gleiche Verteilung,
/// Rivalen vor und nach dem Spieler, Platz für alle auch bei ungünstigen Wahlen, Speichern in jeder Phase, mehrere Menschen.
/// </summary>
static class StartreihenfolgeTests
{
    internal static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly Dictionary<string, Stadtkarte> Karten = new();
    internal static Stadtkarte Karte(string kennung) => Karten.TryGetValue(kennung, out var k) ? k : Karten[kennung] = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));

    internal static (Simulation Sim, Konto Spieler) Partie(string karte, int startwert = 7, int rivalen = 3, Schwierigkeit schwierigkeit = Schwierigkeit.Normal,
        KiStaerke staerke = KiStaerke.Normal) =>
        Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert, Schwierigkeit = schwierigkeit },
            Daten.Value, new NeuePartie(Rivalen: rivalen, KiStaerke: staerke, Wuerfeln: true), karte: Karte(karte));

    /// <summary>Eine Partie mit mehreren Menschen: Der Test stellt die Häuser selbst auf, mit gleichen Berufen und Stärken nach Wahl (über den Partieaufbau: <see cref="MehrereMenschenTests"/>).</summary>
    /// <param name="staerken">Die Stärke der Rivalen, der Reihe nach (fehlt sie: jede Stelle gleich wahrscheinlich).</param>
    internal static Simulation MehrereMenschen(string karte, int menschen, int rivalen, int startwert, params KiStaerke[] staerken)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert }, null, Daten.Value);
        var w = sim.Wirtschaft!;
        w.KarteSetzen(Karte(karte).OhneStadtplaetze());
        var arten = new[] { Betriebsart.Giesserei, Betriebsart.Giesserei, Betriebsart.Tischlerei }; // zweimal derselbe Beruf: Der Startreihenfolge ist das gleich (der Partieaufbau lehnt es ab)
        var haeuser = new List<Startteilnehmer>();
        for (var i = 0; i < menschen + rivalen; i++)
        {
            var k = w.KontoEroeffnen($"Haus {(char)('A' + i)}");
            w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann);
            haeuser.Add(new Startteilnehmer(k, arten[i % arten.Length], i < menschen ? null : KiProfil.Standard, i < menschen ? null : $"Werkstatt {(char)('A' + i)}",
                Staerke: i >= menschen && i - menschen < staerken.Length ? staerken[i - menschen] : null));
        }
        Startreihenfolge.Eroeffnen(w, startwert, haeuser, Startortlos.DichteOrte(Karte(karte), Daten.Value, haeuser.Count));
        return sim;
    }

    internal static void Gelingt(Befehlsergebnis e, string wo = "") => Pruefe.Wahr(e.Erfolg, wo + e.Meldung);
    static void Scheitert(Befehlsergebnis e, string text) => Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains(text), $"erwartet „{text}“, war „{e.Meldung}“");

    internal static void Auswuerfeln(Stadtwirtschaft w)
    {
        var s = w.Startreihenfolge!;
        while (s.Phase == Startphase.Wuerfeln)
            foreach (var k in s.Haeuser.Where(s.MussWerfen).Where(s.IstMensch).ToList()) Gelingt(w.Ausfuehren(k, new StartWerfen()));
    }

    /// <summary>Setzt bis zum Ende: Rivalen mit RivalSetzen, Menschen mit der Stelle, die <paramref name="wahl"/> aus den erlaubten nimmt.</summary>
    internal static void Aussetzen(Stadtwirtschaft w, Func<IReadOnlyList<BauBefehl>, BauBefehl> wahl, Action? nachher = null)
    {
        var s = w.Startreihenfolge!;
        var mensch = s.Haeuser.First(s.IstMensch);
        for (var schritt = 0; s.AmZug is { } k; schritt++)
        {
            Pruefe.Wahr(schritt < 2 * s.Haeuser.Count, "Das Setzen endet nicht.");
            if (s.WirdGesetzt) Gelingt(w.Ausfuehren(mensch, new RivalSetzen()), $"{k.Inhaber}: ");
            else
            {
                var orte = w.Bauen.Startorte(k);
                Pruefe.Wahr(orte.Count > 0, k.Inhaber + ": kein Platz mehr");
                Gelingt(w.Ausfuehren(k, wahl(orte)), $"{k.Inhaber}: ");
            }
            nachher?.Invoke();
        }
        Pruefe.Gleich(Startphase.Fertig, s.Phase);
    }

    internal static void AlleStehen(Stadtwirtschaft w, string wo)
    {
        foreach (var k in w.Konten)
        {
            Pruefe.Wahr(w.Bauen.Wohnhaus(k) is { Zustand: Bauzustand.Bewohnt }, $"{wo}: {k.Inhaber} ohne Wohnhaus");
            Pruefe.Wahr(w.Betriebe.FirstOrDefault(b => b.Konto == k && b.InDerStadt) is { } b && w.Bauen.PlatzVon(b.Name) is { Grundstueck: not null } && b.Arbeiter.Count > 0, $"{wo}: {k.Inhaber} ohne Werkstatt");
        }
        var flaechen = w.Bauen.Grundstuecke.Select(Bauwesen.RechteckVon).ToList();
        for (var i = 0; i < flaechen.Count; i++)
            for (var j = i + 1; j < flaechen.Count; j++)
                Pruefe.Wahr(OhneVorplatz(flaechen[i]) is var a && !a.Ueberlappt(OhneVorplatz(flaechen[j])), $"{wo}: Grundstück {i + 1} und {j + 1} überdecken sich");
        static Rechteck OhneVorplatz(Rechteck r) => r with { Ax = r.Ax + r.Tx * 2, Az = r.Az + r.Tz * 2, Tiefe = r.Tiefe - 2 };
    }

    internal static string Text(Stadtwirtschaft w)
    {
        var s = w.Startreihenfolge!;
        var t = new StringBuilder();
        for (var r = 1; r <= s.FertigeRunden; r++) t.Append($"Runde {r}: ").AppendJoin(", ", s.Wuerfe(r).Select(x => $"{x.Haus.Inhaber} {x.Augen}")).Append('\n');
        t.Append("Reihenfolge: ").AppendJoin(", ", s.Reihenfolge.Select(k => k.Inhaber)).Append('\n');
        foreach (var x in s.Setzungen) t.Append($"{x.Haus.Inhaber} {x.Grundstueck.Art} {x.Grundstueck.Betrieb} {Zahlenformat.Knapp(x.Grundstueck.Grundriss.X)}|{Zahlenformat.Knapp(x.Grundstueck.Grundriss.Z)}\n");
        return t.ToString();
    }

    /// <summary>
    /// Für den Gleichheitstest: drei Menschen (einer verfällt) und zwei Rivalen (Schwer und Normal) in Köln und ein Mensch auf der Greybox würfeln und setzen, danach
    /// laufen 300 Minuten. Mit <paramref name="laden"/> wird nach jedem Schritt gespeichert und geladen.
    /// </summary>
    public static string Ablauf(bool laden)
    {
        var text = new StringBuilder();
        foreach (var sim0 in new[] { MehrereMenschen("koeln", 3, 2, 11, KiStaerke.Schwer, KiStaerke.Normal), Partie("greybox", 5).Sim })
        {
            var sim = sim0;
            void Neu() { if (laden) sim = Speicherung.Laden(Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[0], DateTime.UnixEpoch)).Simulation; }
            Startreihenfolge S() => sim.Wirtschaft!.Startreihenfolge!;
            Neu();
            while (S().Phase == Startphase.Wuerfeln)
            {
                Gelingt(sim.Bote.SofortAusfuehren(S().Haeuser.Last(k => S().IstMensch(k) && S().MussWerfen(k)), new StartWerfen()));
                Neu();
            }
            var verfallen = false;
            while (S().AmZug is { } k)
            {
                var zuletzt = Text(sim.Wirtschaft!);
                var letztes = S().Haeuser.Count * 2 - 1 == S().Setzungen.Count;
                if (S().WirdGesetzt) Gelingt(sim.Bote.SofortAusfuehren(sim.Wirtschaft!.Konten[0], new RivalSetzen()));
                else if (!verfallen && S().Haeuser.Count(S().IstMensch) > 1) { verfallen = true; Gelingt(sim.Bote.SofortAusfuehren(sim.Wirtschaft!.Konten[0], new StartplatzVerfallen(k.Inhaber))); }
                else { var orte = sim.Wirtschaft!.Bauen.Startorte(k); Gelingt(sim.Bote.SofortAusfuehren(k, orte[orte.Count / 3])); }
                if (letztes) break; // danach steht die Reihenfolge nicht mehr im Spielstand
                text.Append(zuletzt.Length).Append(' ');
                Neu();
            }
            text.Append(Text(sim.Wirtschaft!));
            for (var i = 0; i < 300; i++) sim.Tick();
            text.Append(Reichsgilde.Core.Mehrspieler.Zustandspruefsumme.Berechnen(sim)).Append('\n');
        }
        return text.ToString();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Startwürfeln: Wertung – Meier, Pasche 66 bis 11, dann 65 bis 31; 36 Augenpaare geben 21 Ränge", () =>
        {
            var folge = "21 66 55 44 33 22 11 65 64 63 62 61 54 53 52 51 43 42 41 32 31".Split(' ');
            for (var i = 0; i < folge.Length; i++)
            {
                var (a, b) = (folge[i][0] - '0', folge[i][1] - '0');
                Pruefe.Gleich(i + 1, Startwertung.Rang(new Augen(a, b)), folge[i]);
                Pruefe.Gleich(i + 1, Startwertung.Rang(new Augen(b, a)), folge[i] + " vertauscht");
            }
            var alle = Enumerable.Range(1, 6).SelectMany(a => Enumerable.Range(1, 6).Select(b => Startwertung.Rang(new Augen(a, b)))).ToList();
            Pruefe.Gleich(21, alle.Distinct().Count());
            Pruefe.Wirft(() => new Augen(0, 3));
        }),

        ("Startwürfeln: Die 36 Augenpaare sind gleich verteilt – über Startwerte, Häuser und Runden", () =>
        {
            // Geordnet sind es 36 gleich wahrscheinliche Paare, ungeordnet 21 Würfe: ein Pasch zählt einfach, der Rest doppelt. Die Würfe sind fest.
            foreach (var (name, wurf) in new (string, Func<int, (int, int, int)>)[]
                { ("Startwerte", i => (i, 0, 1)), ("Häuser und Startwerte", i => (i / 8, i % 8, 1)), ("Runden", i => (i / 5, 3, 1 + i % 5)) })
            {
                var zahl = new int[7, 7];
                const int n = 72_000;
                for (var i = 0; i < n; i++) { var (s, k, r) = wurf(i); var a = Startreihenfolge.Wuerfeln(s, k, r); zahl[a.Hoch, a.Tief]++; }
                double chi = 0;
                for (var h = 1; h <= 6; h++)
                    for (var t = 1; t <= h; t++)
                    {
                        var soll = n / 36.0 * (h == t ? 1 : 2);
                        chi += (zahl[h, t] - soll) * (zahl[h, t] - soll) / soll;
                    }
                Pruefe.Wahr(chi < 45.3, $"{name}: Chi-Quadrat {chi:F1} (20 Freiheitsgrade, 45,3 = ein Promille)");
            }
            // Kein Haus ist durch seine Kontonummer im Vorteil: Von acht Häusern gewinnt jedes etwa gleich oft den besten Wurf.
            var siege = new int[8];
            for (var s = 0; s < 20_000; s++)
            {
                var raenge = Enumerable.Range(0, 8).Select(k => Startwertung.Rang(Startreihenfolge.Wuerfeln(s, k, 1))).ToList();
                if (raenge.Count(r => r == raenge.Min()) == 1) siege[raenge.IndexOf(raenge.Min())]++;
            }
            var mittel = siege.Average();
            Pruefe.Wahr(siege.All(x => Math.Abs(x - mittel) < 0.08 * mittel), string.Join(", ", siege));
        }),

        ("Startwürfeln: Gleichstand – nur die Gleichen würfeln weiter und behalten ihre Plätze; die Klickreihenfolge ändert nichts; niemand sieht fremde Würfe vor dem Ende der Runde", () =>
        {
            var (gleich, mehrfach) = (0, 0);
            for (var startwert = 1; startwert <= 40; startwert++)
            {
                var texte = new List<string>();
                foreach (var rueckwaerts in new[] { false, true })
                {
                    var w = MehrereMenschen("koeln", 5, 3, startwert).Wirtschaft!;
                    var s = w.Startreihenfolge!;
                    while (s.Phase == Startphase.Wuerfeln)
                    {
                        var dran = s.Haeuser.Where(s.IstMensch).Where(s.MussWerfen).ToList();
                        if (rueckwaerts) dran.Reverse();
                        var runde = s.Runde;
                        foreach (var k in dran)
                        {
                            Pruefe.Gleich(0, s.Wuerfe(runde).Count, "Die Runde ist noch offen.");
                            var erwartet = s.VorgemerkteAugen(k);
                            Gelingt(w.Ausfuehren(k, new StartWerfen()));
                            Pruefe.Gleich(erwartet, s.EigenerWurf(k, runde)!.Augen);
                            Pruefe.Wahr(!w.Ausfuehren(k, new StartWerfen()).Erfolg || s.Runde > runde, "zweimal in einer Runde");
                            if (s.Runde > runde) break; // der letzte Wurf hat die Runde geschlossen; ein weiterer zählte schon zur nächsten
                        }
                    }
                    // Gegenrechnung: Die Reihenfolge ist die der Rangfolgen, Runde für Runde verglichen.
                    var soll = s.Haeuser.OrderBy(k => string.Join(".", Enumerable.Range(1, s.FertigeRunden).Select(r => (s.EigenerWurf(k, r) is { } x ? Startwertung.Rang(x.Augen) : 0).ToString("00"))), StringComparer.Ordinal);
                    Pruefe.Gleich(string.Join(",", soll.Select(k => k.Inhaber)), string.Join(",", s.Reihenfolge.Select(k => k.Inhaber)), $"Startwert {startwert}");
                    for (var r = 2; r <= s.FertigeRunden; r++) // in Runde r würfelt genau, wer in r-1 gleich mit einem aus seiner Gruppe war
                        Pruefe.Wahr(s.Wuerfe(r).All(x => s.Wuerfe(r - 1).Count(y => Startwertung.Rang(y.Augen) == Startwertung.Rang(s.EigenerWurf(x.Haus, r - 1)!.Augen)) > 1), "nur die Gleichen");
                    if (s.FertigeRunden > 1) gleich++;
                    if (s.FertigeRunden > 2) mehrfach++;
                    texte.Add(Text(w));
                }
                Pruefe.Gleich(texte[0], texte[1], "Klickreihenfolge");
            }
            Pruefe.Wahr(gleich > 40 && mehrfach > 0, $"Gleichstände kommen vor ({gleich}, mehrfach {mehrfach})");
        }),

        ("Startwürfeln: Die Partie beginnt ohne Häuser; die Zeit steht; der Baubefehl geht nur, wer dran ist, und wird nie ein bezahlter Neubau; danach beginnt die KI", () =>
        {
            var plaetze = new HashSet<int>();
            for (var startwert = 1; startwert <= 12; startwert++)
            {
                var (sim, spieler) = Partie("koeln", startwert);
                var w = sim.Wirtschaft!;
                var s = w.Startreihenfolge!;
                Pruefe.Wahr(w.Bauen.Grundstuecke.Count == 0 && w.Rivalen.Count == 0 && s.MussWerfen(spieler) && s.AmZug is null, "vor dem Würfeln steht nichts");
                Scheitert(w.Ausfuehren(spieler, new WohnhausBauen(0, 0, 0, 0)), "Erst würfeln");
                Scheitert(w.Ausfuehren(spieler, new RivalSetzen()), "Erst würfeln");
                Scheitert(w.Ausfuehren(w.Konten[1], new StartWerfen()), "nur die Spieler");
                sim.Tick();
                Pruefe.Gleich(0L, sim.Zeit.VergangeneMinuten, "die Zeit steht");
                Pruefe.Wahr(sim.Bote.ZeitSteht, "der Bote weiß es");
                Auswuerfeln(w);
                Pruefe.Gleich(4, s.Reihenfolge.Count);
                plaetze.Add(s.Reihenfolge.ToList().IndexOf(spieler));
                var geld = w.Konten.Select(k => k.Vermoegen).ToList();
                var ap = spieler.Aktionspunkte.Vorrat;
                while (s.AmZug != spieler)
                {
                    Pruefe.Wahr(w.Bauen.StartwahlVon(spieler) is { AmZug: false } && w.Bauen.Startorte(spieler).Count == 0, "noch nicht dran");
                    var ort = w.Bauen.Startvorrat(new WohnhausBauen(0, 0, 0, 0), true)[0];
                    Scheitert(w.Ausfuehren(spieler, ort), "noch nicht an der Reihe");
                    Gelingt(w.Ausfuehren(spieler, new RivalSetzen()));
                    Pruefe.Wahr(s.LetzteSetzung is { } x && x.Haus != spieler && x.Grundstueck.Front is not null, "die letzte Setzung mit Lage");
                }
                Pruefe.Wahr(w.Bauen.StartwahlVon(spieler) is { AmZug: true, WohnhausOffen: true }, "jetzt dran");
                Scheitert(w.Ausfuehren(spieler, new RivalSetzen()), "selbst");
                Pruefe.Gleich(0, w.Rivalen.Count, "die KI wartet");
                Aussetzen(w, o => o[o.Count / 2]);
                Pruefe.Gleich(3, w.Rivalen.Count);
                Pruefe.Gleich(8, s.Setzungen.Count);
                AlleStehen(w, $"Startwert {startwert}");
                Pruefe.Gleich(geld[0], spieler.Vermoegen, "kostenlos");
                Pruefe.Gleich(ap, spieler.Aktionspunkte.Vorrat);
                Scheitert(w.Ausfuehren(spieler, new RivalSetzen()), "nicht gewürfelt");
                for (var i = 0; i < 60; i++) sim.Tick();
                Pruefe.Gleich(60L, sim.Zeit.VergangeneMinuten);
            }
            Pruefe.Wahr(plaetze.Contains(0) && plaetze.Contains(3) && plaetze.Count >= 3, "der Spieler war Erster, mittendrin und Letzter");
        }),

        ("Startwürfeln: Häuser, Familien, Berufe und Betriebe der Rivalen sind dieselben wie ohne Würfeln (auch „Schwer“ mit Umlandbetrieb)", () =>
        {
            foreach (var schwer in new[] { Schwierigkeit.Normal, Schwierigkeit.Schwer })
            {
                var (sim, _) = Partie("koeln", 9, 5, schwer);
                var w = sim.Wirtschaft!;
                Auswuerfeln(w);
                Aussetzen(w, o => o[0]);
                var ohne = Partieaufbau.Erstellen(sim.Einstellungen, Daten.Value, new NeuePartie(Rivalen: 5), karte: Karte("koeln")).Simulation.Wirtschaft!;
                string Bild(Stadtwirtschaft x, Konto k) => $"{k.Inhaber} {k.Wappen} {x.Familien.Von(k)!.Oberhaupt.Volk} {x.Familien.Von(k)!.Oberhaupt.Glaube}: "
                    + string.Join(", ", x.Betriebe.Where(b => b.Konto == k).Select(b => $"{b.Name}/{b.Art}/{b.Belegt}"));
                for (var i = 1; i < 6; i++) Pruefe.Gleich(Bild(ohne, ohne.Konten[i]), Bild(w, w.Konten[i]));
                Pruefe.Gleich(ohne.WirtschaftendeHaeuser, w.WirtschaftendeHaeuser);
                Pruefe.Gleich(ohne.Markt.Einwohnerfaktor, w.Markt.Einwohnerfaktor, "Nachfrage der Stadt");
            }
        }),

        ("Startwürfeln: Platz für alle – volle Häuserzahl auf jeder Karte, auch wenn jeder dem Nächsten die freigehaltene Stelle nimmt", () =>
        {
            foreach (var (karte, haeuser) in new[] { ("greybox", 4), ("probestadt", 8), ("messstadt", 8), ("koeln", 8) })
            {
                foreach (var gierig in new[] { true, false })
                {
                    var sim = MehrereMenschen(karte, haeuser, 0, 3); // lauter Menschen: Der Test wählt für alle
                    var w = sim.Wirtschaft!;
                    var s = w.Startreihenfolge!;
                    Auswuerfeln(w);
                    var vorstadt = 0;
                    Aussetzen(w, orte =>
                    {
                        // gierig: die erlaubte Stelle, die die meisten freigehaltenen Stellen anderer verdrängt; sonst die innere, die am meisten andere freie Stellen verbaut
                        var am = s.AmZug!;
                        var reserve = w.Bauen.StartreserveSichern(k => w.Konten.ToList().IndexOf(k)).Where(r => w.Konten[r.Konto] != am).Select(r => w.Bauen.RechteckVon((BauBefehl)r.Ort)).ToList();
                        var andere = gierig ? reserve : w.Bauen.Startvorrat(new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0), true).Select(w.Bauen.RechteckVon).ToList();
                        return orte.MaxBy(o => andere.Count(w.Bauen.RechteckVon(o).Ueberlappt))!;
                    }, () =>
                    {
                        foreach (var r in w.Bauen.StartreserveSichern(k => w.Konten.ToList().IndexOf(k)))
                            Pruefe.Gleich(null, w.Bauen.OhneFuellhaeuser(() => w.Bauen.PlatzVerboten((BauBefehl)r.Ort)), karte + ": die freigehaltene Stelle ist bebaubar");
                        if (s.LetzteSetzung!.Grundstueck.Lage is { } l && !Bauwesen.ImStadtinneren(l)) vorstadt++;
                    });
                    AlleStehen(w, karte);
                    Console.WriteLine($"      {karte}, {(gierig ? "nimmt Reserven" : "verbaut Stellen")}: {vorstadt} Gebäude vor der Mauer");
                }
            }
        }),

        ("Startwürfeln: Greybox mit vier Häusern geht immer auf – ein gieriger Spieler als Erster, drei Rivalen danach; sie weichen in die Vorstadt aus, wenn innen nichts frei ist", () =>
        {
            var aussen = 0;
            for (var startwert = 1; startwert <= 25; startwert++)
            {
                var (sim, spieler) = Partie("greybox", startwert);
                var w = sim.Wirtschaft!;
                Auswuerfeln(w);
                Aussetzen(w, orte =>
                {
                    var stellen = w.Bauen.Startvorrat(new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0), true).Select(w.Bauen.RechteckVon).ToList();
                    return orte.MaxBy(o => stellen.Count(w.Bauen.RechteckVon(o).Ueberlappt))!;
                });
                AlleStehen(w, $"Startwert {startwert}");
                foreach (var x in w.Startreihenfolge!.Setzungen.Where(x => x.Haus != spieler && !Bauwesen.ImStadtinneren(x.Grundstueck.Lage!.Value))) aussen++;
            }
            Console.WriteLine($"      Rivalen vor der Mauer: {aussen} Gebäude in 25 Partien");
            Pruefe.Wahr(aussen > 0, "Kein Rivale musste ausweichen – der Test prüft den Fall nicht mehr.");
        }),

        ("Startwürfeln: Reserve – eine Stelle, nach der für ein anderes Haus nichts mehr bliebe, ist verboten; die eigene ist es nie", () =>
        {
            // Die Regel selbst, ohne Karte, die so eng ist: alle freien Stellen bis auf die Reserve werden verbaut.
            var w = MehrereMenschen("greybox", 2, 0, 1).Wirtschaft!;
            var s = w.Startreihenfolge!;
            Auswuerfeln(w);
            Func<Konto, int> nummer = k => w.Konten.ToList().IndexOf(k);
            var (erster, zweiter) = (s.Reihenfolge[0], s.Reihenfolge[1]);
            foreach (var werkstatt in new[] { true, false })
            {
                BauBefehl vorlage = werkstatt ? new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) : new WohnhausBauen(0, 0, 0, 0);
                for (var n = 0; n < 500; n++)
                {
                    var fest = w.Bauen.StartreserveSichern(nummer).Select(r => w.Bauen.RechteckVon((BauBefehl)r.Ort)).ToList();
                    if (w.Bauen.Startvorrat(vorlage, false).FirstOrDefault(o => !fest.Any(w.Bauen.RechteckVon(o).Ueberlappt)) is not { } frei) break;
                    w.Bauen.StartwohnhausSetzen(w.Konten[0], w.Bauen.Grundriss(frei), frei).Besitzer = null; // ein Klotz ohne Besitzer
                }
            }
            var reserve = w.Bauen.StartreserveSichern(nummer);
            var eigen = (BauBefehl)reserve.Single(r => r.Konto == nummer(erster) && r.Ort is WohnhausBauen).Ort;
            Pruefe.Wahr(w.Bauen.BauVerboten(erster, eigen) is null, "die eigene Stelle ist immer erlaubt");
            // Gegenrechnung ohne die Reserve: Bleiben nach diesem Wohnhaus noch zwei Stellen für die beiden Werkstätten, die sich nicht überdecken?
            var werke = w.Bauen.Startvorrat(new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0), false).Select(w.Bauen.RechteckVon).ToList();
            var zuEng = w.Bauen.Startvorrat(new WohnhausBauen(0, 0, 0, 0), false).Where(o =>
            {
                var haus = w.Bauen.RechteckVon(o);
                var rest = werke.Where(x => !x.Ueberlappt(haus)).ToList();
                return !rest.Any(x => rest.Any(y => !x.Ueberlappt(y)));
            }).ToList();
            Pruefe.Wahr(zuEng.Count > 0, "Es gibt Stellen, die einer Werkstatt den letzten Platz nähmen.");
            foreach (var o in zuEng) Scheitert(w.Ausfuehren(erster, o), Bauwesen.ReserveText);
            var orte = w.Bauen.Startorte(erster);
            Pruefe.Wahr(orte.Contains(eigen) && !orte.Any(zuEng.Contains), "die Liste kennt die Regel");
            Aussetzen(w, o => o[^1]);
        }),

        ("Startwürfeln: Ein Haus, das zu lange wartet, kommt hinter alle und wird gelost – beim Setzen und beim Würfeln", () =>
        {
            var w = MehrereMenschen("koeln", 3, 2, 4).Wirtschaft!;
            var s = w.Startreihenfolge!;
            var (a, b, c) = (w.Konten[0], w.Konten[1], w.Konten[2]);
            Gelingt(w.Ausfuehren(a, new StartWerfen()));
            Scheitert(w.Ausfuehren(a, new StartplatzVerfallen(a.Inhaber)), "wartet gerade niemand"); // hat schon geworfen
            Scheitert(w.Ausfuehren(a, new StartplatzVerfallen(w.Konten[3].Inhaber)), "kein Haus eines Spielers");
            Gelingt(w.Ausfuehren(a, new StartplatzVerfallen(b.Inhaber))); // b würfelt nicht
            Auswuerfeln(w);
            Pruefe.Gleich(b, s.Reihenfolge[^1]);
            while (s.WirdGesetzt) Gelingt(w.Ausfuehren(a, new RivalSetzen()));
            var dran = s.AmZug!;
            Gelingt(w.Ausfuehren(dran, w.Bauen.Startorte(dran)[5])); // das Wohnhaus steht, dann ist er weg
            var haus = w.Bauen.Wohnhaus(dran);
            Gelingt(w.Ausfuehren(a, new StartplatzVerfallen(dran.Inhaber)));
            Pruefe.Wahr(s.Reihenfolge[^1] == dran && s.Reihenfolge[^2] == b && s.Reihenfolge.Count == 5, "hinter allen");
            Pruefe.Wahr(!w.Ausfuehren(a, new StartplatzVerfallen(dran.Inhaber)).Erfolg, "nur einmal");
            Aussetzen(w, o => o[0], () => { if (s.AmZug == b) Scheitert(w.Ausfuehren(b, w.Bauen.Startvorrat(new WohnhausBauen(0, 0, 0, 0), true)[0]), "ausgelost"); });
            Pruefe.Wahr(w.Bauen.Wohnhaus(dran) == haus && w.Rivalen.Count == 2 && c.IstAktiv, "sein Wohnhaus bleibt, die KI führt nur die Rivalen");
            AlleStehen(w, "nach dem Losen");
        }),

        ("Startwürfeln: ohne Rivalen gleich zum Setzen; ohne Karte ohne Wirkung; ohne den Schalter gibt es keine Reihenfolge; Startorte schließen sich aus", () =>
        {
            var (sim, spieler) = Partie("koeln", rivalen: 0);
            Pruefe.Wahr(sim.Wirtschaft!.Startreihenfolge is { Phase: Startphase.Setzen, FertigeRunden: 0 } s && s.AmZug == spieler, "niemand zum Würfeln");
            Aussetzen(sim.Wirtschaft!, o => o[0]);
            var (ohneKarte, k) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Wuerfeln: true));
            Pruefe.Wahr(ohneKarte.Wirtschaft!.Startreihenfolge is null && ohneKarte.Wirtschaft.Betriebe.Any(b => b.Konto == k), "ohne Karte wie bisher");
            var alt = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Startwahl: true), karte: Karte("koeln"));
            Pruefe.Wahr(alt.Simulation.Wirtschaft!.Startreihenfolge is null && alt.Simulation.Wirtschaft.Bauen.StartwahlVon(alt.Spieler) is { AmZug: true }, "die alte Platzwahl bleibt");
            Scheitert(alt.Simulation.Wirtschaft!.Ausfuehren(alt.Spieler, new StartWerfen()), "nicht gewürfelt");
            Pruefe.Wirft(() => Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, FesteStartorte.Partie("koeln", new NeuePartie(Wuerfeln: true)), karte: Karte("koeln")));
        }),

        ("Startwürfeln: Speichern und Laden nach jedem Schritt ergibt dieselbe Partie; danach steht nichts mehr davon im Spielstand", () =>
        {
            Pruefe.Gleich(Ablauf(laden: false), Ablauf(laden: true));
            var (sim, spieler) = Partie("greybox", 2);
            Pruefe.Wahr(Speicherung.Speichern(sim, spieler).Contains("\"Startreihenfolge\""), "während des Würfelns im Spielstand");
            Auswuerfeln(sim.Wirtschaft!);
            Aussetzen(sim.Wirtschaft!, o => o[0]);
            Pruefe.Wahr(!Speicherung.Speichern(sim, spieler).Contains("\"Startreihenfolge\""), "danach nicht mehr");
            Pruefe.Wahr(Speicherung.Laden(Speicherung.Speichern(sim, spieler)).Simulation.Wirtschaft!.Startreihenfolge is null, "nach dem Laden");
        }),
    };
}
