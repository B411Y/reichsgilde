using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Bausystem „nur Bauplätze“ (Nutzer 29.12.2026, BS-1 bis BS-4): Füllhäuser werden je Partie gelost, weichen Spielern, KI und umziehenden Haushalten und
/// wachsen in Lücken nach 1 bis 2 Spieljahren nach. Die Einwohnerzahl hängt nicht am Los.
/// </summary>
static class BauplaetzeTests
{
    static readonly Dictionary<string, (Stadtkarte Karte, int Rivalen)> Vorlagen = new(StringComparer.Ordinal); // nur nachgeschlagen
    static readonly string[] Karten = { "koeln", "greybox", "messstadt", "probestadt" };

    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    /// <summary>Wie <see cref="TestStartkarten"/>, aber höchstens sieben Rivalen (die Messstadt nennt acht Häuser).</summary>
    static (Simulation Sim, Stadtwirtschaft W) Partie(string karte, int startwert = 1400, Wirtschaftsdaten? daten = null)
    {
        if (!Vorlagen.TryGetValue(karte, out var v))
            Vorlagen[karte] = v = (Stadtkarte.AusDatei(Datenpfad.Karte(karte)), Math.Min(7, Kartenhaeuser.Anzahl(File.ReadAllText(Datenpfad.Karte(karte)))));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos },
            daten ?? Daten.Value, new NeuePartie(Rivalen: v.Rivalen), karte: v.Karte);
        sim.Tick(); // die Einwohner ziehen ein
        return (sim, sim.Wirtschaft!);
    }

    static Konto Bauherr(Stadtwirtschaft w)
    {
        var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 1_000_000);
        k.Stand = 3;
        k.BerufLernen("Schmied");
        return k;
    }

    static string Belegung(Stadtwirtschaft w) =>
        string.Join(";", w.Bauen.Zeilenplaetze.Select(p => $"{p.Nummer}|{p.Parzelle.Kennung}|{p.Von}|{p.Bis}|{p.Zustand}|{p.FreiBis}"));

    static string Fuell(Stadtwirtschaft w)
    {
        var f = w.Bauen.FuellhaeuserJetzt();
        return string.Join(",", f.Parzellen) + "#" + string.Join(",", f.Eckhaeuser.Select(e => e.Ecke)) + "#" + string.Join(",", f.Paare.Select(p => p.Erste + "+" + p.Zweite));
    }

    static string Einwohner(Stadtwirtschaft w) =>
        string.Join(";", w.Einwohnerschaft.Einwohner.Select(e => $"{e.Nummer}|{e.Name}|{e.Wohnhaus}")) + "#" + w.Einwohnerschaft.Wohnhaeuser.Count;

    /// <summary>Nichts steht ineinander: kein Platz der Zeilen in einem Grundstück, keine zwei Stücke einer Parzelle übereinander, kein L-Eckhaus in einem Haus.</summary>
    static void Stimmig(Stadtwirtschaft w, string wo)
    {
        var b = w.Bauen;
        var plaetze = b.Zeilenplaetze;
        foreach (var g in b.Grundstuecke)
            foreach (var p in plaetze)
                Pruefe.Wahr(p.Zustand == Zeilenzustand.Frei || !Bauwesen.RechteckVon(g).Ueberlappt(p.Rechteck), $"{wo}: Platz {p.Parzelle.Kennung} steht in Grundstück {g.Nummer}");
        for (var i = 1; i < plaetze.Count; i++)
            Pruefe.Wahr(plaetze[i - 1].Parzelle.Kennung != plaetze[i].Parzelle.Kennung || plaetze[i - 1].Bis <= plaetze[i].Von + 1e-6, $"{wo}: {plaetze[i].Parzelle.Kennung} doppelt belegt");
        var fuell = b.FuellhaeuserJetzt();
        foreach (var k in fuell.Parzellen)
            Pruefe.Wahr(plaetze.Any(p => p.Parzelle.Kennung == k && b.IstFuellhaus(p)), $"{wo}: {k} trägt ein Füllhaus");
        foreach (var e in fuell.Eckhaeuser)
        {
            var eigene = new[] { e.Ecke, e.Nachbar1, e.Nachbar2 };
            Pruefe.Wahr(eigene.All(fuell.Ist), $"{wo}: L-Eckhaus {e.Ecke} nur auf Füllhaus-Parzellen");
            Pruefe.Wahr(!b.Grundstuecke.Any(g => Bauwesen.RechteckVon(g).Ueberlappt(e.Rechteck)), $"{wo}: L-Eckhaus {e.Ecke} steht in keinem Grundstück");
        }
        foreach (var h in w.Einwohnerschaft.Wohnhaeuser.Where(h => h.Platz > 0))
            Pruefe.Gleich(Zeilenzustand.Einwohnerhaus, b.Zeilenplatz(h.Platz)?.Zustand, $"{wo}: Haus {h.Nummer} wohnt auf seinem Platz");
    }

    static void Laufen(Simulation sim, double jahre)
    {
        for (var i = 0; i < jahre * Spielzeit.MinutenProTag; i++) sim.Tick();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bauplätze: Am Partiebeginn tragen auf jeder Karte etwa drei von vier Plätzen ohne Haushalt ein Füllhaus", () =>
        {
            foreach (var karte in Karten)
            {
                int fuell = 0, frei = 0;
                foreach (var startwert in new[] { 1400, 7, 77, 2024, 99 })
                {
                    var (_, w) = Partie(karte, startwert);
                    var f = w.Bauen.Zeilenplaetze.Count(p => p.Zustand == Zeilenzustand.Kulisse);
                    var l = w.Bauen.Zeilenplaetze.Count(p => p.Zustand == Zeilenzustand.Frei);
                    fuell += f;
                    frei += l;
                    // je Partie weiter: Die Startorte schneiden Parzellen an (Reste zählen als Plätze), eine Lücke hat zwei Parzellen, und kleine Karten haben nur einige Dutzend Plätze
                    Pruefe.Wahr(f / (double)(f + l) is > 0.62 and < 0.88, $"{karte} {startwert}: {f} Füllhäuser, {l} leer");
                    Stimmig(w, $"{karte} {startwert}");
                }
                Pruefe.Wahr(fuell / (double)(fuell + frei) is > 0.68 and < 0.82, $"{karte}: {fuell} Füllhäuser, {frei} leer über fünf Partien");
            }
        }),

        ("Bauplätze: Gleicher Startwert, gleiche Stadt; andere Startwerte, andere Stadt – egal, wer zuerst nach den Plätzen fragt", () =>
        {
            foreach (var karte in Karten)
            {
                var (_, a) = Partie(karte, 7);
                var (_, b) = Partie(karte, 7);
                var (_, c) = Partie(karte, 8);
                _ = b.Bauen.FuellhaeuserJetzt(); // wie die Darstellung: Abfragen verändern nichts
                Pruefe.Gleich(Belegung(a), Belegung(b), karte);
                Pruefe.Gleich(Fuell(a), Fuell(b), karte);
                Pruefe.Gleich(a.Zufall.Wuerfe, b.Zufall.Wuerfe, karte + ": keine Würfe aus dem laufenden Strom");
                Pruefe.Wahr(Fuell(a) != Fuell(c), karte + ": andere Füllhäuser");
                var (fa, fc) = (Startleer(a), Startleer(c));
                Pruefe.Wahr(!fa.SetEquals(fc), karte + ": andere leere Plätze");
            }

            static HashSet<string> Startleer(Stadtwirtschaft w) => w.Bauen.ZeilenFronten!.Parzellen.Where(p => p.StartFrei).Select(p => p.Kennung).ToHashSet();
        }),

        ("Bauplätze: Die Einwohnerzahl hängt nicht am Anteil der Füllhäuser (BS-4) – dieselben Leute in gleich vielen Häusern", () =>
        {
            var json = File.ReadAllText(Datenpfad.Wirtschaft());
            const string wert = "\"anteilFuellhaus\": 0.75";
            Pruefe.Wahr(json.Contains(wert), "Wert in den Daten");
            foreach (var karte in Karten)
            {
                var (_, w) = Partie(karte);
                foreach (var anteil in new[] { "0.3", "1" })
                {
                    var anders = Partie(karte, 1400, Wirtschaftsdaten.AusJson(json.Replace(wert, "\"anteilFuellhaus\": " + anteil))).W;
                    Pruefe.Gleich(Einwohner(w), Einwohner(anders), $"{karte} mit Anteil {anteil}");
                    Pruefe.Gleich(w.Einwohnerschaft.Hausplaetze, anders.Einwohnerschaft.Hausplaetze, karte);
                }
            }
        }),

        ("Bauplätze: Ein breites Füllhaus auf zwei Plätzen verschwindet, sobald nur einer davon bebaut wird; der andere bleibt ein Füllhaus", () =>
        {
            foreach (var karte in new[] { "koeln", "greybox" })
            {
                var (_, w) = Partie(karte);
                var k = Bauherr(w);
                var paare = w.Bauen.FuellhaeuserJetzt().Paare;
                var (ort, paar) = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0))
                    .Select(o => (Ort: o, Paar: paare.FirstOrDefault(p => w.Bauen.Abriss(o).Weichen.Count(z => z.Parzelle.Kennung == p.Erste || z.Parzelle.Kennung == p.Zweite) == 1)))
                    .First(x => x.Paar is not null);
                var bebaut = w.Bauen.Abriss(ort).Weichen.Select(z => z.Parzelle.Kennung).ToHashSet();
                var rest = bebaut.Contains(paar!.Erste) ? paar.Zweite : paar.Erste;
                var ergebnis = w.Ausfuehren(k, ort);
                Pruefe.Wahr(ergebnis.Erfolg, $"{karte}: {ergebnis.Meldung}");
                var danach = w.Bauen.FuellhaeuserJetzt();
                Pruefe.Wahr(!danach.IstPaar(paar.Erste, paar.Zweite), $"{karte}: {paar} ist aufgelöst");
                Pruefe.Wahr(danach.Ist(rest), $"{karte}: {rest} bleibt ein Füllhaus");
                Stimmig(w, karte + ": halbes Paar bebaut");
            }
        }),

        ("Bauplätze: Ein L-Eckhaus verschwindet, sobald ein Neubau in seine Fläche ragt; unbebaute Plätze davon bleiben Füllhäuser", () =>
        {
            for (var startwert = 1400; startwert < 1410; startwert++)
            {
                var (_, w) = Partie("koeln", startwert);
                var k = Bauherr(w);
                var ecken = w.Bauen.FuellhaeuserJetzt().Eckhaeuser;
                var (ort, ecke) = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0))
                    .Select(o => (Ort: o, Ecke: ecken.FirstOrDefault(e => w.Bauen.FrontRechteck(o) is { } r && r.Ueberlappt(e.Rechteck))))
                    .FirstOrDefault(x => x.Ecke is not null);
                if (ecke is null) continue;
                var weichen = w.Bauen.Abriss(ort).Weichen.Select(z => z.Parzelle.Kennung).ToHashSet();
                var ergebnis = w.Ausfuehren(k, ort);
                Pruefe.Wahr(ergebnis.Erfolg, ergebnis.Meldung);
                var danach = w.Bauen.FuellhaeuserJetzt();
                Pruefe.Wahr(danach.Eckhaeuser.All(e => e.Ecke != ecke.Ecke), $"{ecke.Ecke} ist weg");
                foreach (var rest in new[] { ecke.Ecke, ecke.Nachbar1, ecke.Nachbar2 }.Where(p => !weichen.Contains(p)))
                    Pruefe.Wahr(danach.Ist(rest), $"{rest} bleibt ein Füllhaus");
                Stimmig(w, "L-Eckhaus bebaut");
                return;
            }
            throw new InvalidOperationException("Kein Bauort an einem L-Eckhaus gefunden");
        }),

        ("Bauplätze: Der Spieler baut auf ein Füllhaus (Abriss-Geld einer Kulisse) und auf eine Lücke (kostenlos)", () =>
        {
            foreach (var karte in new[] { "koeln", "greybox" })
            {
                var (_, w) = Partie(karte);
                var k = Bauherr(w);
                var orte = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0));
                var auf = orte.First(o => w.Bauen.Abriss(o).Weichen is { Count: > 0 } weg && weg.All(w.Bauen.IstFuellhaus));
                var (geld, weichen) = w.Bauen.Abriss(auf);
                Pruefe.Wahr(geld >= 100, $"{karte}: Abriss-Geld {geld}");
                var ergebnis = w.Ausfuehren(k, auf);
                Pruefe.Wahr(ergebnis.Erfolg, $"{karte}: {ergebnis.Meldung}");
                foreach (var p in weichen) Pruefe.Wahr(w.Bauen.Zeilenplatz(p.Nummer) is null || w.Bauen.Zeilenplatz(p.Nummer)!.Breite < p.Breite, $"{karte}: {p.Parzelle.Kennung} weicht");
                Stimmig(w, karte + ": auf Füllhaus");

                var k2 = w.KontoEroeffnen("Haus Birk", startvermoegen: 1_000_000);
                var leer = w.Bauen.Frontorte(k2, new WohnhausBauen(0, 0, 0, 0)).First(o => w.Bauen.Abriss(o).Weichen.Count == 0);
                Pruefe.Gleich(0.0, w.Bauen.Abriss(leer).Geld);
                Pruefe.Wahr(w.Ausfuehren(k2, leer).Erfolg, karte + ": auf Lücke gebaut");
                Stimmig(w, karte + ": auf Lücke");
            }
        }),

        ("Bauplätze: Die KI findet Bauorte auf Füllhäusern, und über zehn Jahre Köln weichen ihr welche", () =>
        {
            var (sim, w) = Partie("koeln", 77);
            var k = Bauherr(w);
            var orte = w.Bauen.Bauorte(k, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0));
            Pruefe.Wahr(orte.Any(o => w.Bauen.Abriss(o).Weichen.Any(w.Bauen.IstFuellhaus)), "die Bauorte der KI schließen Füllhäuser ein");
            var gelost = w.Bauen.Fuellhaeuser;
            var start = w.Bauen.Grundstuecke.Select(g => g.Nummer).ToHashSet();
            var koepfe = w.Einwohnerschaft.Einwohner.Count(e => e.Herkunft == Herkunft.Stadt);
            var aufFuell = 0;
            var gesehen = new HashSet<int>();
            for (var jahr = 1; jahr <= 10; jahr++)
            {
                Laufen(sim, 1);
                Stimmig(w, $"Jahr {jahr}");
                foreach (var g in w.Bauen.Grundstuecke.Where(g => !start.Contains(g.Nummer) && gesehen.Add(g.Nummer)))
                    if (g.Parzellen.Any(s => gelost.Ist(s.Parzelle))) aufFuell++;
            }
            Pruefe.Wahr(gesehen.Count > 0, "die KI hat gebaut");
            Pruefe.Wahr(aufFuell > 0, $"{aufFuell} von {gesehen.Count} Neubauten der KI auf gelosten Füllhaus-Plätzen");
            Pruefe.Gleich(koepfe, w.Einwohnerschaft.Einwohner.Count(e => e.Herkunft == Herkunft.Stadt), "gleich viele Einwohner nach zehn Jahren");
        }),

        ("Bauplätze: In einer Lücke wächst nach 1 bis 2 Spieljahren ein Füllhaus nach (BS-1)", () =>
        {
            var fristen = new List<double>();
            foreach (var startwert in new[] { 3, 4, 5 })
            {
                var (sim, w) = Partie("greybox", startwert);
                var b = w.Bauen;
                var k = Bauherr(w);
                Bauen(w, k);
                Laufen(sim, 1.5); // eingezogen
                var alt = b.Wohnhaus(k)!;
                var stuecke = alt.Parzellen.Select(s => s.Parzelle).ToHashSet();
                Bauen(w, k, fernVon: alt);
                long? ab = null;
                for (var i = 0; i < 3 * Spielzeit.MinutenProTag && ab is null; i++)
                {
                    sim.Tick();
                    if (!b.Grundstuecke.Contains(alt)) ab = w.Uhr.VergangeneMinuten;
                }
                Pruefe.Wahr(ab is not null, "das alte Haus ist abgerissen");
                var luecken = b.Zeilenplaetze.Where(p => stuecke.Contains(p.Parzelle.Kennung) && p.FreiBis is not null).ToList();
                foreach (var p in luecken)
                {
                    var jahre = (p.FreiBis!.Value - ab!.Value) / (double)Spielzeit.MinutenProTag;
                    Pruefe.Wahr(jahre is >= 0.999 and <= 2.001, $"Frist {jahre:0.00} Jahre");
                    fristen.Add(jahre);
                }
                Laufen(sim, 0.95);
                Pruefe.Wahr(luecken.All(p => b.Zeilenplatz(p.Nummer) is not { } q || !b.IstFuellhaus(q)), "vor einem Jahr steht noch kein Füllhaus");
                Laufen(sim, 1.1);
                foreach (var p in luecken.Where(p => p.Breite >= 4 && b.Zeilenplatz(p.Nummer) is { Zustand: not Zeilenzustand.Einwohnerhaus }))
                {
                    Pruefe.Wahr(b.IstFuellhaus(b.Zeilenplatz(p.Nummer)!), $"{p.Parzelle.Kennung}: nach zwei Jahren steht ein Füllhaus");
                    Pruefe.Wahr(b.FuellhaeuserJetzt().Ist(p.Parzelle.Kennung), $"{p.Parzelle.Kennung}: die Darstellung bekommt es");
                }
                Stimmig(w, $"nachgewachsen {startwert}");
            }
            Pruefe.Wahr(fristen.Count >= 3 && fristen.Max() - fristen.Min() > 0.05, $"Lücken: {string.Join(", ", fristen.Select(f => f.ToString("0.00")))}");

            static void Bauen(Stadtwirtschaft w, Konto k, Grundstueck? fernVon = null)
            {
                var ort = w.Bauen.Frontorte(k, new WohnhausBauen(k.WohnhausStufe, 0, 0, 0))
                    .First(o => fernVon is null || Math.Abs(o.X - fernVon.Grundriss.X) + Math.Abs(o.Z - fernVon.Grundriss.Z) > 40);
                var e = w.Ausfuehren(k, ort);
                Pruefe.Wahr(e.Erfolg, e.Meldung);
            }
        }),

        ("Bauplätze: Weicht ein Einwohnerhaus, zieht der Haushalt in das nächste Füllhaus (BS-3)", () =>
        {
            foreach (var karte in new[] { "koeln", "greybox" })
            {
                var (_, w) = Partie(karte);
                var ew = w.Einwohnerschaft;
                var k = Bauherr(w);
                var ort = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First(o => w.Bauen.Abriss(o).Weichen.Any(p => p.Zustand == Zeilenzustand.Einwohnerhaus));
                var vorher = ew.Wohnhaeuser.ToDictionary(h => h.Nummer, h => h.Platz);
                var koepfe = ew.Einwohner.Count;
                var fuell = w.Bauen.Zeilenplaetze.Where(w.Bauen.IstFuellhaus).Select(p => p.Nummer).ToHashSet();
                Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, karte + ": gebaut");
                var umgezogen = ew.Wohnhaeuser.Where(h => vorher[h.Nummer] != h.Platz).ToList();
                Pruefe.Wahr(umgezogen.Count > 0, karte + ": ein Haushalt zieht um");
                foreach (var h in umgezogen)
                {
                    Pruefe.Wahr(fuell.Contains(h.Platz), $"{karte}: Haus {h.Nummer} zog in ein Füllhaus");
                    var p = w.Bauen.Zeilenplatz(h.Platz)!;
                    Pruefe.Wahr(!w.Bauen.IstFuellhaus(p) && !w.Bauen.FuellhaeuserJetzt().Ist(p.Parzelle.Kennung), karte + ": das Füllhaus ist weg");
                }
                Pruefe.Gleich(koepfe, ew.Einwohner.Count, karte + ": gleich viele Einwohner");
                Stimmig(w, karte);
            }
        }),

        ("Bauplätze: Speichern und Laden erhält Belegung, Füllhäuser und Fristen; danach läuft die Partie gleich weiter", () =>
        {
            foreach (var karte in new[] { "koeln", "greybox" })
            {
                var (sim, w) = Partie(karte, 5);
                var k = Bauherr(w);
                Pruefe.Wahr(w.Ausfuehren(k, w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First(o => w.Bauen.Abriss(o).Weichen.Any(w.Bauen.IstFuellhaus))).Erfolg, "gebaut");
                Laufen(sim, 1.2);
                var json = Speicherung.Speichern(sim, k, DateTime.UnixEpoch);
                var (kopie, _) = Speicherung.Laden(json, Stadtkarte.AusDatei(Datenpfad.Karte(karte)));
                var w2 = kopie.Wirtschaft!;
                Pruefe.Gleich(Belegung(w), Belegung(w2), karte);
                Pruefe.Gleich(Fuell(w), Fuell(w2), karte);
                for (var i = 0; i < 400; i++) { sim.Tick(); kopie.Tick(); }
                Pruefe.Gleich(Speicherung.Speichern(sim, k, DateTime.UnixEpoch),
                              Speicherung.Speichern(kopie, w2.Konten.First(x => x.Inhaber == k.Inhaber), DateTime.UnixEpoch), karte + ": gleich weiter");
            }
        }),
    };
}
