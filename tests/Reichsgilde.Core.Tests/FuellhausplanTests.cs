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
/// Füllhäuser im Kern: der Plan der Karte ohne Los (<see cref="Fuellhausplan"/>; Hauptmenü und Zahl der Hausplätze) und seine Formen; die Darstellung liest den
/// Plan nur. Die Sperre vom 05.12.2026 gilt seit dem 29.12.2026 nicht mehr; Los, Bauen und Nachwachsen prüft BauplaetzeTests.
/// </summary>
static class FuellhausplanTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static readonly TestStartkarten Startkarten = new();

    static (Simulation Sim, Stadtwirtschaft W) Partie(string karte, int startwert = 1400) =>
        Startkarten.Partie(Daten.Value, karte, startwert);

    static Konto Bauherr(Stadtwirtschaft w, string name = "Haus Lind")
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 1_000_000);
        k.Stand = 3;
        k.BerufLernen("Schmied");
        return k;
    }

    /// <summary>Ablehnungen, die am Ort liegen und darum auch auf einem Füllhaus gelten dürfen.</summary>
    static readonly string[] AmOrt = { "So breit ist die Zeile hier nicht", "Vor der Mauer stehen die Häuser einzeln", "Hier verläuft ", "Hier ist keine Bauzone", "Hier steht ", "Im Umland wird nicht gebaut", "steht nur " };

    /// <summary>Ein erlaubter Bauort, an dem dieses Füllhaus weicht – angefangen auf seiner Parzelle oder auf einer davor – oder null.</summary>
    static BauBefehl? Bauort(Stadtwirtschaft w, Konto k, int nummer, string kennung, double breite)
    {
        bool Trifft(BauBefehl o) => w.Bauen.Abriss(o).Weichen.Any(p => p.Nummer == nummer);
        for (var von = 0.0; von < breite - 1e-6; von += 0.5)
        {
            var o = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(kennung, von) };
            if (w.Bauen.BauVerboten(k, o) is null && Trifft(o)) return o;
        }
        return w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).FirstOrDefault(Trifft);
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

        ("Füllhäuser in der Partie: Am Partiebeginn wohnt dort niemand, und auf jedem darf gebaut werden, wo das Haus Platz hat – danach ist das Füllhaus weg (bis 29.12.2026 gesperrt)", () =>
        {
            // Geld, Stand, Handwerk und „ein Wohnhaus je Haus“ sind ausgeklammert: je Bau ein neues, reiches Haus. Gebaut wird das kleinste Wohnhaus.
            foreach (var karte in new[] { "koeln", "greybox" })
            {
                var (sim, w) = Partie(karte);
                var anfang = Speicherung.Speichern(sim, w.Konten.First(), DateTime.UnixEpoch);
                var plan = w.Bauen.FuellhaeuserJetzt();
                var fuell = w.Bauen.Zeilenplaetze.Where(p => plan.Ist(p.Parzelle.Kennung)).Select(p => (p.Nummer, p.Parzelle.Kennung, p.Breite)).ToList();
                Pruefe.Wahr(fuell.Count > 10, $"{karte}: {fuell.Count} Füllhäuser");
                foreach (var p in w.Bauen.Zeilenplaetze.Where(p => plan.Ist(p.Parzelle.Kennung)))
                    Pruefe.Wahr(w.Bauen.IstFuellhaus(p) && w.Einwohnerschaft.HausAufPlatz(p.Nummer) is null, $"{karte}, {p.Parzelle.Kennung}: Füllhaus, in dem niemand wohnt");

                var gebaut = 0;
                var ausnahmen = new List<string>();
                foreach (var (nummer, kennung, breite) in fuell)
                {
                    var stadt = w;
                    var k = Bauherr(stadt, "Haus " + nummer);
                    var ort = Bauort(stadt, k, nummer, kennung, breite);
                    if (ort is null) // schon mit einem Nachbarn gewichen oder durch frühere Bauten verstellt: an der Stadt vom Partiebeginn prüfen
                    {
                        stadt = Speicherung.Laden(anfang).Simulation.Wirtschaft!;
                        k = Bauherr(stadt, "Haus " + nummer);
                        ort = Bauort(stadt, k, nummer, kennung, breite);
                    }
                    if (ort is null)
                    {
                        // Ausnahmen, die am Ort liegen (nicht am Füllhaus): Zeilenende, Abstand vor der Mauer, Weg, Bauzone, fester Bau
                        for (var von = 0.0; von < breite - 1e-6; von += 0.5)
                        {
                            var grund = stadt.Bauen.BauVerboten(k, new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(kennung, von) })!;
                            Pruefe.Wahr(AmOrt.Any(grund.Contains), $"{karte}, {kennung}: kein Bauort, und der Grund liegt nicht am Ort: {grund}");
                            if (von == 0) ausnahmen.Add($"{kennung}: {grund}");
                        }
                        continue;
                    }
                    var ergebnis = stadt.Ausfuehren(k, ort);
                    Pruefe.Wahr(ergebnis.Erfolg, $"{karte}, {kennung}: {ergebnis.Meldung}");
                    gebaut++;
                    var rest = stadt.Bauen.Zeilenplatz(nummer);
                    Pruefe.Wahr(rest is null || rest.Breite < breite - 1e-6, $"{karte}, {kennung}: das Füllhaus weicht");
                    var haus = Bauwesen.RechteckVon(stadt.Bauen.Grundstuecke[^1]);
                    Pruefe.Wahr(!stadt.Bauen.Zeilenplaetze.Any(p => stadt.Bauen.IstFuellhaus(p) && haus.Ueberlappt(p.Rechteck)), $"{karte}, {kennung}: kein Füllhaus steht im Neubau");
                    var danach = stadt.Bauen.FuellhaeuserJetzt();
                    Pruefe.Wahr(!danach.Paare.Any(q => q.Erste == kennung || q.Zweite == kennung), $"{karte}, {kennung}: kein breites Füllhaus mehr");
                    Pruefe.Wahr(!danach.Eckhaeuser.Any(e => e.Ecke == kennung || e.Nachbar1 == kennung || e.Nachbar2 == kennung), $"{karte}, {kennung}: kein L-Eckhaus mehr");
                }
                Console.WriteLine($"    {karte}: {gebaut} von {fuell.Count} Füllhäusern überbaut, Ausnahmen: {(ausnahmen.Count == 0 ? "keine" : string.Join(" | ", ausnahmen))}");
                Pruefe.Wahr(gebaut > fuell.Count / 2, $"{karte}: nur {gebaut} von {fuell.Count} überbaut");
            }
        }),

        ("Füllhäuser: Ein Spielstand ohne geloste Belegung (vor Datenversion 119) lädt – leer ist, was die Karte leer nennt", () =>
        {
            var (sim, w) = Partie("koeln");
            var knoten = JsonNode.Parse(Speicherung.Speichern(sim, w.Konten.First(), DateTime.UnixEpoch))!;
            var zeilen = Finde(knoten, "Startfrei")!;
            Pruefe.Wahr(zeilen.Remove("Startfrei"), "Startfrei entfernt");
            var (geladen, _) = Speicherung.Laden(knoten.ToJsonString());
            var w2 = geladen.Wirtschaft!;
            var frei = w2.Karte!.FrontenMit(w2.Bauen.Zeilendaten!.Vorgaben()).Parzellen.Where(p => p.StartFrei).Select(p => p.Kennung);
            Pruefe.Gleich(string.Join(",", frei), string.Join(",", w2.Bauen.ZeilenFronten!.Parzellen.Where(p => p.StartFrei).Select(p => p.Kennung)));
            for (var i = 0; i < 100; i++) geladen.Tick();

            static JsonObject? Finde(JsonNode? n, string schluessel) => n switch
            {
                JsonObject o when o.ContainsKey(schluessel) => o,
                JsonObject o => o.Select(x => Finde(x.Value, schluessel)).FirstOrDefault(x => x is not null),
                JsonArray a => a.Select(x => Finde(x, schluessel)).FirstOrDefault(x => x is not null),
                _ => null,
            };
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
