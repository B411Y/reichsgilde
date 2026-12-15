using System.Text.Json.Nodes;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Core.Bauen.Rechteck;

/// <summary>
/// Füllhäuser im Kern (Nutzer 05.12.2026: „die kann man dann als Spieler auch nicht nutzen oder andere NPC-Spieler auch nicht“): Der Kern bestimmt die
/// Parzellen fest aus der Karte (<see cref="Fuellhausplan"/>) und sperrt sie für Einwohner, Neubau, Kauf und Abriss; die Darstellung liest den Plan nur.
/// </summary>
static class FuellhausplanTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    /// <summary>Eine Partie mit allen KI-Häusern der Karte (wie im Spiel); die Einwohner ziehen in der ersten Minute ein.</summary>
    static (Simulation Sim, Stadtwirtschaft W) Partie(string karte, int startwert = 1400)
    {
        var rivalen = Kartenhaeuser.Anzahl(File.ReadAllText(Datenpfad.Karte(karte)));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos },
            Daten.Value, new NeuePartie(Rivalen: rivalen), karte: Stadtkarte.AusDatei(Datenpfad.Karte(karte)));
        sim.Tick();
        return (sim, sim.Wirtschaft!);
    }

    static Konto Bauherr(Stadtwirtschaft w)
    {
        var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 1_000_000);
        k.Stand = 3;
        k.BerufLernen("Schmied");
        return k;
    }

    /// <summary>
    /// Die Füllhäuser vom Partiebeginn (<paramref name="start"/>) sind alle noch da: je Parzelle genau ein Platz über ihre ganze Breite, eine Kulisse,
    /// niemand wohnt dort, kein Grundstück nimmt sie oder liegt in einem L-Eckhaus.
    /// </summary>
    static void Unberuehrt(Stadtwirtschaft w, Fuellhausplan start, string wo)
    {
        var jetzt = w.Bauen.FuellhaeuserJetzt();
        Pruefe.Gleich(string.Join(",", start.Parzellen), string.Join(",", jetzt.Parzellen), $"{wo}: dieselben Füllhäuser");
        Pruefe.Gleich(start.Eckhaeuser.Count, jetzt.Eckhaeuser.Count, $"{wo}: dieselben L-Eckhäuser");
        foreach (var kennung in start.Parzellen)
        {
            var plaetze = w.Bauen.Zeilenplaetze.Where(p => p.Parzelle.Kennung == kennung).ToList();
            Pruefe.Gleich(1, plaetze.Count, $"{wo}: ein Platz auf {kennung}");
            var p = plaetze[0];
            Pruefe.Wahr(p.Von < 1e-9 && Math.Abs(p.Bis - p.Parzelle.Breite) < 1e-9, $"{wo}: {kennung} ganz");
            Pruefe.Gleich(Zeilenzustand.Kulisse, p.Zustand, $"{wo}: {kennung} bleibt Kulisse");
            Pruefe.Wahr(w.Bauen.IstFuellhaus(p), $"{wo}: {kennung} ist Füllhaus");
            Pruefe.Wahr(w.Einwohnerschaft.HausAufPlatz(p.Nummer) is null, $"{wo}: niemand wohnt auf {kennung}");
            foreach (var g in w.Bauen.Grundstuecke.Where(g => g.Zustand != Bauzustand.Bauplatz))
                Pruefe.Wahr(!g.ParzellenListe.Any(s => s.Parzelle == kennung), $"{wo}: {kennung} gehört keinem Grundstück");
        }
        foreach (var e in start.Eckhaeuser)
            foreach (var g in w.Bauen.Grundstuecke.Where(g => g.Zustand != Bauzustand.Bauplatz))
                Pruefe.Wahr(!(g.Front ?? Rechteck.Von(g.Grundriss)).Ueberlappt(e.Rechteck), $"{wo}: kein Grundstück im L-Eckhaus {e.Ecke}");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Füllhausplan: breite Füllhäuser (F16) – der Nachbar eines Füllhauses kommt dazu, wenn beide Kante an Kante zusammen 10 bis 14 m breit sind, jedes zweite mögliche (F17 B); Paare in jeder Karte, nie mehr als drei Füllhaus-Parzellen nebeneinander, Nur nimmt ein Paar mit seiner Parzelle weg", () =>
        {
            foreach (var name in new[] { "koeln", "greybox", "messstadt", "probestadt" })
            {
                var karte = Stadtkarte.AusDatei(Datenpfad.Karte(name));
                var f = karte.Fronten;
                var plan = Fuellhausplan.Planen(f, karte);
                Pruefe.Wahr(plan.Paare.Count >= 1, $"{name}: {plan.Paare.Count} Paare");
                Pruefe.Gleich(string.Join(";", plan.Paare), string.Join(";", Fuellhausplan.Planen(f, karte).Paare), $"{name}: fest");
                var parz = f.Abschnitte.SelectMany((a, ai) => a.Parzellen.Select((p, i) => (P: p, A: ai, I: i))).ToDictionary(x => x.P.Kennung); // nur nachgeschlagen
                var gesehen = new HashSet<string>(); // nur nachgeschlagen
                foreach (var pp in plan.Paare)
                {
                    Pruefe.Wahr(plan.Ist(pp.Erste) && plan.Ist(pp.Zweite), $"{name}: {pp} im Plan");
                    Pruefe.Wahr(gesehen.Add(pp.Erste) && gesehen.Add(pp.Zweite), $"{name}: {pp} nur in einem Paar");
                    var (a, b) = (parz[pp.Erste], parz[pp.Zweite]);
                    Pruefe.Wahr(a.A == b.A && b.I == a.I + 1, $"{name}: {pp} Nachbarn eines Abschnitts");
                    var summe = Fuellhausplan.Koerperbreite(a.P.Breite) + Fuellhausplan.Koerperbreite(b.P.Breite);
                    Pruefe.Wahr(summe >= Fuellhausplan.PaarMin - 1e-6 && summe <= Fuellhausplan.PaarMax + 1e-6, $"{name}: {pp} {summe} m");
                    Pruefe.Wahr(a.P.Art != Parzellenart.Eckhaus && b.P.Art != Parzellenart.Eckhaus, $"{name}: {pp} keine Ecke");
                    Pruefe.Wahr(plan.IstPaar(pp.Zweite, pp.Erste), "IstPaar in beiden Richtungen");
                }
                foreach (var a in f.Abschnitte)
                {
                    var reihe = 0;
                    foreach (var p in a.Parzellen)
                    {
                        reihe = plan.Ist(p.Kennung) && !plan.Eckhaeuser.Any(e => e.Ecke == p.Kennung || e.Nachbar1 == p.Kennung || e.Nachbar2 == p.Kennung) ? reihe + 1 : 0;
                        Pruefe.Wahr(reihe <= Fuellhausplan.MaxReihe, $"{name}: höchstens {Fuellhausplan.MaxReihe} Füllhaus-Parzellen nebeneinander ({p.Kennung})");
                    }
                }
                var erstes = plan.Paare[0];
                var ohne = plan.Nur(k => k != erstes.Zweite);
                Pruefe.Wahr(!ohne.IstPaar(erstes.Erste, erstes.Zweite) && ohne.Ist(erstes.Erste) && ohne.Paare.Count == plan.Paare.Count - 1, $"{name}: Nur ohne eine Paar-Parzelle");
            }
        }),
        ("Füllhausplan: fest aus der Karte – rund ein Viertel der Häuser, nie mehr als drei nebeneinander, keine Ecke; die Darstellung setzt genau dort Füllhäuser", () =>
        {
            foreach (var name in new[] { "koeln", "greybox", "messstadt", "probestadt" })
            {
                var karte = Stadtkarte.AusDatei(Datenpfad.Karte(name));
                var f = karte.Fronten;
                var plan = Fuellhausplan.Planen(f, karte);
                Pruefe.Gleich(string.Join(",", plan.Parzellen), string.Join(",", Fuellhausplan.Planen(f, karte).Parzellen), $"{name}: fest");
                var haeuser = f.Parzellen.Where(p => !p.StartFrei && Fuellhausplan.Koerperbreite(p.Breite) > 0).ToList();
                // ein Paar (breites Füllhaus über zwei Parzellen, F16) ist ein Haus
                var anteil = (plan.Parzellen.Count - plan.Paare.Count) / (double)(haeuser.Count - plan.Paare.Count);
                Pruefe.Wahr(anteil > 0.15 && anteil < 0.33, $"{name}: Anteil {anteil:0.00} ({plan.Parzellen.Count} Parzellen, {plan.Paare.Count} Paare, von {haeuser.Count})");
                // Die Greybox hat seit dem Neubau-Dom (Paket 3 der Dome, 12.12.2026) kein L-Eckhaus mehr: Die Eckparzelle an der Ostgasse (30 | −7) steht
                // noch, aber ihre Nachbarn an der Ringgasse sind jetzt freie Parzellen (die 30 % freie Front verteilen sich mit dem größeren Dom anders).
                // Das ist eine Nebenwirkung und noch nicht entschieden (Frage an den Nutzer, docs/bereiche/leveldesign.md „Offen“): Darum ist für die
                // Greybox keine Zahl festgeschrieben – ob sie wieder eins bekommen soll, bleibt offen; die drei anderen Karten müssen eins haben.
                if (name != "greybox") Pruefe.Wahr(plan.Eckhaeuser.Count >= 1, $"{name}: L-Eckhaus");
                var eckParzellen = plan.Eckhaeuser.SelectMany(e => new[] { e.Ecke, e.Nachbar1, e.Nachbar2 }).ToHashSet();
                foreach (var k in plan.Parzellen)
                {
                    var p = f.Finde(k)!;
                    Pruefe.Wahr(!p.StartFrei, $"{name}: {k} kein Bauland");
                    if (!eckParzellen.Contains(k)) Pruefe.Wahr(p.Art != Parzellenart.Eckhaus || p.Breite < 7.95, $"{name}: {k} keine Ecke");
                }
                // nie mehr als drei nebeneinander (ohne die L-Eckhäuser) je Abschnitt
                foreach (var a in f.Abschnitte)
                {
                    int reihe = 0, laengste = 0;
                    foreach (var p in a.Parzellen.Where(p => !p.StartFrei && Fuellhausplan.Koerperbreite(p.Breite) > 0 && !eckParzellen.Contains(p.Kennung)))
                    {
                        reihe = plan.Ist(p.Kennung) ? reihe + 1 : 0;
                        laengste = Math.Max(laengste, reihe);
                    }
                    Pruefe.Wahr(laengste <= Fuellhausplan.MaxReihe, $"{name} {a.Kennung}: {laengste} nebeneinander");
                }
                // die Darstellung (Zeilenbelegung) setzt Füllhäuser genau auf die Parzellen des Kerns
                var stuecke = f.Parzellen.Where(p => !p.StartFrei).Select(p => new Zeilenbelegung.Stueck(p.Kennung, 0, p.Breite, Zeilenbelegung.Art.Kulisse)).ToList();
                var g = new List<(string, double)> { ("mensch", 1) };
                var ansicht = Zeilenbelegung.Planen(f, stuecke, Array.Empty<Rechteck>(), karte.Wege, new Zeilenbelegung.Mischung(g, 0), null, plan);
                var fuell = ansicht.Where(h => Fuellhaeuser.Ist(h.Modul)).ToList();
                Pruefe.Gleich(plan.Eckhaeuser.Count, fuell.Count(h => Fuellhaeuser.IstEckL(h.Modul)), $"{name}: alle L-Eckhäuser gezeichnet");
                foreach (var e in plan.Eckhaeuser)
                    foreach (var h in ansicht.Where(h => h.Parzelle != e.Ecke))
                        Pruefe.Wahr(!e.Rechteck.Ueberlappt(new Rechteck(h.Ox, h.Oz, h.Ex, h.Ez, h.Tx, h.Tz, h.Breite, h.TiefeWirksam)),
                            $"{name}: L-Eckhaus {e.Ecke} schneidet {h.Parzelle}");
                foreach (var k in plan.Parzellen)
                {
                    var p = f.Finde(k)!;
                    Pruefe.Wahr(fuell.Any(h =>
                    {
                        var (dx, dz) = (p.X - h.Ox, p.Z - h.Oz);
                        var (u, w) = (dx * h.Ex + dz * h.Ez, dx * h.Tx + dz * h.Tz);
                        return u > 0 && u < h.Breite && w > 0 && w < h.TiefeWirksam;
                    }), $"{name}: {k} gezeichnet als Füllhaus");
                }
                foreach (var h in fuell) Pruefe.Wahr(plan.Ist(h.Parzelle), $"{name}: Füllhaus {h.Parzelle} im Plan des Kerns");
            }
            // dieselbe Auswahl wie die Darstellung früher rechnete (Streuwert, Obergrenze)
            var schluessel = Enumerable.Range(0, 3000).Select(i => Fuellhausplan.Schluessel("P" + i, (i % 5) * 2)).ToList();
            Pruefe.Gleich(string.Join("", Fuellhausplan.Bestimmen(schluessel).Select(x => x ? 1 : 0)), string.Join("", Fuellhaeuser.Bestimmen(schluessel).Select(x => x ? 1 : 0)));
            Pruefe.Gleich(Fuellhausplan.Streuwert("koeln|eckl"), Zeilenplan.Streuwert("koeln|eckl"));
        }),

        ("Füllhäuser in der Partie: kein Einwohner zieht ein, die Hausplätze zählen sie nicht, Bauen und Kaufen auf ihnen ist verboten, die KI findet dort keinen Ort", () =>
        {
            var (_, w) = Partie("koeln");
            var ew = w.Einwohnerschaft;
            var plan = w.Bauen.FuellhaeuserJetzt();
            Pruefe.Wahr(plan.Parzellen.Count > 30, $"Köln: {plan.Parzellen.Count} Füllhaus-Parzellen");
            Pruefe.Wahr(plan.Parzellen.All(k => w.Bauen.Fuellhaeuser.Ist(k)), "nur Parzellen aus dem Plan der Karte");
            Unberuehrt(w, plan, "Start");
            var bewohnbar = w.Bauen.Zeilenplaetze.Count(p => p.Zustand != Zeilenzustand.Frei && p.Breite >= w.Bauen.Zeilendaten!.MindestEinwohnerhaus - 1e-6);
            var fuell = w.Bauen.Zeilenplaetze.Count(p => w.Bauen.IstFuellhaus(p) && p.Breite >= w.Bauen.Zeilendaten!.MindestEinwohnerhaus - 1e-6);
            Pruefe.Gleich(bewohnbar - fuell, ew.Zeilenhausplaetze, "Hausplätze ohne Füllhäuser");
            Pruefe.Gleich(0, w.Bauen.Zeilenplaetze.Count(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite >= 4 - 1e-6 && !w.Bauen.IstFuellhaus(p)),
                "keine bewohnbare Kulisse übrig außer den Füllhäusern");
            var k = Bauherr(w);
            foreach (var kennung in plan.Parzellen.Take(10))
            {
                var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(kennung, 0) };
                var grund = w.Bauen.BauVerboten(k, befehl);
                Pruefe.Wahr(grund is not null, $"{kennung}: Bauen verboten");
                Pruefe.Wahr(!w.Ausfuehren(k, befehl).Erfolg, $"{kennung}: nicht gebaut");
            }
            var befehlAufFuell = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(plan.Parzellen[0], 0) };
            Pruefe.Wahr(w.Bauen.BauVerboten(k, befehlAufFuell)!.Contains("nicht zu kaufen"), w.Bauen.BauVerboten(k, befehlAufFuell)!);
            foreach (var vorlage in new BauBefehl[] { new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0), new WohnhausBauen(0, 0, 0, 0) })
            {
                var orte = w.Bauen.Frontorte(k, vorlage);
                Pruefe.Wahr(orte.Count > 0, "es gibt Orte");
                foreach (var o in orte)
                    Pruefe.Wahr(!w.Bauen.Abriss(o).Weichen.Any(w.Bauen.IstFuellhaus), $"Ort {o.Front} reißt kein Füllhaus ab");
            }
            Unberuehrt(w, plan, "nach den Versuchen");
        }),

        ("Füllhäuser über zehn Jahre Köln mit allen KI-Häusern: kein Füllhaus wird bewohnt, gekauft, bebaut oder abgerissen", () =>
        {
            var (sim, w) = Partie("koeln", 77);
            var start = w.Bauen.FuellhaeuserJetzt();
            for (var jahr = 1; jahr <= 10; jahr++)
            {
                for (var i = 0; i < Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag; i++) sim.Tick();
                Unberuehrt(w, start, $"Jahr {jahr}");
            }
            Pruefe.Wahr(w.Bauen.Grundstuecke.Count > 2 * w.Konten.Count, $"die KI hat gebaut ({w.Bauen.Grundstuecke.Count} Grundstücke)");
        }),

        ("Füllhäuser: Startorte dürfen Füllhaus-Parzellen nehmen (dann sind es keine mehr); ein Spielstand von vor den Füllhäusern lädt, wer dort wohnte, bleibt", () =>
        {
            // Startorte: in Köln nehmen die Häuser am Partiebeginn einige Parzellen aus dem Plan der Karte – die sind keine Füllhäuser mehr
            var (sim, w) = Partie("koeln");
            var genommen = w.Bauen.Fuellhaeuser.Parzellen.Where(k => !w.Bauen.FuellhaeuserJetzt().Ist(k)).ToList();
            foreach (var k in genommen)
                Pruefe.Wahr(w.Bauen.Grundstuecke.Any(g => g.ParzellenListe.Any(s => s.Parzelle == k)), $"{k}: ein Startort nahm sie");
            Pruefe.Wahr(w.Bauen.Fuellhaeuser.Parzellen.Count > 0, "Plan");
            Pruefe.Gleich(1 + Kartenhaeuser.Anzahl(File.ReadAllText(Datenpfad.Karte("koeln"))), w.Konten.Count(k => w.Bauen.Wohnhaus(k) is not null),
                "jedes Haus hat seinen Startort");
            // alter Stand: ein Haushalt wohnt auf einer Parzelle des Plans (am Kern vorbei gesetzt, wie vor den Füllhäusern möglich)
            var ew = w.Einwohnerschaft;
            var platz = w.Bauen.Zeilenplaetze.First(p => w.Bauen.IstFuellhaus(p) && p.Breite >= 4);
            var haus = ew.Wohnhaeuser.First(h => h.Art == Hausart.Wohnhaus && h.Platz > 0);
            var alt = w.Bauen.Zeilenplatz(haus.Platz)!;
            alt.Zustand = Zeilenzustand.Kulisse;
            platz.Zustand = Zeilenzustand.Einwohnerhaus;
            var geaendert = (HashSet<string>)typeof(Bauwesen).GetField("_geaendert", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(w.Bauen)!;
            geaendert.Add(platz.Parzelle.Kennung);
            geaendert.Add(alt.Parzelle.Kennung);
            var text = Speicherung.Speichern(sim, w.Konten.First(), DateTime.UnixEpoch);
            var nummer = haus.Nummer;
            var muster = new System.Text.RegularExpressions.Regex($"(\"Nummer\": {nummer},\\s*\"Art\": [^,]+,\\s*\"Platz\": ){alt.Nummer}\\b");
            var json = muster.Replace(text, "${1}" + platz.Nummer, 1);
            Pruefe.Wahr(json != text, "Platz im Stand ersetzt");
            var (geladen, _) = Speicherung.Laden(json);
            var w2 = geladen.Wirtschaft!;
            var h2 = w2.Einwohnerschaft.Wohnhaeuser.First(h => h.Nummer == nummer);
            Pruefe.Gleich(platz.Nummer, h2.Platz, "der Haushalt bleibt");
            Pruefe.Wahr(!w2.Bauen.IstFuellhaus(w2.Bauen.Zeilenplatz(platz.Nummer)!), "die Parzelle ist kein Füllhaus mehr (geändert seit dem Partiebeginn)");
            Pruefe.Gleich(Zeilenzustand.Einwohnerhaus, w2.Bauen.Zeilenplatz(platz.Nummer)!.Zustand, "Einwohnerhaus");
        }),

        ("Füllhausplan: kein Füllhaus und kein L-Eckhaus in einer Bauzone für Werkstätten („nur“: „werkstatt“); sonst bleibt der Plan, wie er war", () =>
        {
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json"));
            var text = File.ReadAllText(Datenpfad.Karte("greybox"));
            var ohne = Stadtkarte.AusJson(text, katalog);
            var planOhne = Fuellhausplan.Planen(ohne.Fronten, ohne);
            var knoten = JsonNode.Parse(text)!.AsObject();
            var zonen = knoten["bauzonen"]!.AsArray().Select(z => z!.AsObject()).Where(z => (string)z["art"]! != "umland").ToList();
            var getroffen = 0;
            foreach (var zone in zonen)
            {
                zone["nur"] = Bauzone.NurWerkstatt;
                var karte = Stadtkarte.AusJson(knoten.ToJsonString(), katalog);
                zone.Remove("nur");
                var bauplatz = karte.Bauzonen.Single(z => z.NurWerkstaetten);
                var f = karte.Fronten;
                var plan = Fuellhausplan.Planen(f, karte);
                foreach (var k in plan.Parzellen)
                {
                    var p = f.Finde(k)!;
                    Pruefe.Wahr(!bauplatz.Enthaelt(p.X, p.Z), $"{bauplatz.Kennung}: Füllhaus {k} im Werkstatt-Bauplatz");
                    Pruefe.Wahr(planOhne.Ist(k), $"{bauplatz.Kennung}: {k} nur, wo es auch ohne „nur“ steht");
                }
                foreach (var e in plan.Eckhaeuser)
                    foreach (var k in new[] { e.Ecke, e.Nachbar1, e.Nachbar2 })
                        Pruefe.Wahr(!bauplatz.Enthaelt(f.Finde(k)!.X, f.Finde(k)!.Z), $"{bauplatz.Kennung}: L-Eckhaus an {k} im Werkstatt-Bauplatz");
                // was außerhalb des Bauplatzes liegt, bleibt Füllhaus wie ohne „nur“ (die Fronten sind dieselben)
                foreach (var k in planOhne.Parzellen.Where(k => f.Finde(k) is { } p && !bauplatz.Enthaelt(p.X, p.Z)
                             && !planOhne.Eckhaeuser.Any(e => k == e.Ecke || k == e.Nachbar1 || k == e.Nachbar2)))
                {
                    var p = f.Finde(k)!;
                    var (hx, hz) = (p.Ax + p.Tx * p.Tiefe, p.Az + p.Tz * p.Tiefe);
                    if (bauplatz.Enthaelt(hx, hz) || bauplatz.Enthaelt(hx + p.Rx * p.Breite, hz + p.Rz * p.Breite)) continue; // hinten im Bauplatz
                    Pruefe.Wahr(plan.Ist(k), $"{bauplatz.Kennung}: {k} bleibt Füllhaus");
                }
                if (plan.Parzellen.Count < planOhne.Parzellen.Count) getroffen++;
            }
            Pruefe.Wahr(getroffen > 0, "mindestens eine Zone nimmt Füllhäuser weg");
        }),
    };
}
