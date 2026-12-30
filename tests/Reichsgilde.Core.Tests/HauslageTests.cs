using Rechteck = Reichsgilde.Core.Bauen.Rechteck;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using System.Numerics;

static class HauslageTests
{
    sealed record Bau(string Name, Rechteck Dach, string? Parzelle = null, int? Restplatz = null, string? Partner = null, Rechteck? EckL = null);
    sealed record Befund(List<string> Schnitte, List<string> Tueren);
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Neubau – alle Wohnformen und Werkstätten passen samt Gerüst hinter den gemeinsamen Vorplatz", Modelle);
        yield return ("Straßenfront – Feldweg und Trampelpfad ersetzen keine Gasse, ein gepflasterter Zugang zählt", () =>
        {
            var haus = new Rechteck(0, 0, 1, 0, 0, -1, 6, 8);
            int Fehler(Wegklasse klasse, bool pflaster = false)
            {
                var karte = new Stadtkarte();
                karte.Wege.Add(new Kartenweg { Klasse = klasse, Breite = 2, Linie = new() { new[] { 0d, 2d }, new[] { 6d, 2d } },
                    Belag = pflaster ? new() { new() { Stufe = Belagstufe.Pflaster } } : null });
                var befund = new Befund(new(), new());
                Strasse("Testhaus", haus, 0, karte, befund, 3);
                return befund.Tueren.Count;
            }
            Pruefe.Gleich(1, Fehler(Wegklasse.Feldweg));
            Pruefe.Gleich(1, Fehler(Wegklasse.Fussweg));
            Pruefe.Gleich(0, Fehler(Wegklasse.Fussweg, true));
            Pruefe.Gleich(0, Fehler(Wegklasse.Gasse));
        });
        yield return ("Köln – Zeilenprobe 6 und Fülltest stehen frei und haben einen Eingang zur Straße", () =>
        {
            var foto = Pruefen("koeln", fotoprobe: true);
            Leer(foto.Schnitte.Concat(foto.Tueren).ToList());
        });
        foreach (var (name, datei) in new[] { ("Köln", "koeln"), ("Greybox", "greybox"), ("Messstadt", "messstadt"), ("Probestadt", "probestadt") })
        {
            var stadt = new Lazy<Befund>(() => Pruefen(datei));
            yield return (name + " – keine Gebäudeüberschneidung einschließlich Dach", () => Leer(stadt.Value.Schnitte));
            yield return (name + " – Tür zeigt zur Straße", () => Leer(stadt.Value.Tueren));
        }
    }

    static void Leer(List<string> fehler) => Pruefe.Wahr(fehler.Count == 0, string.Join("\n", fehler));

    static void Modelle()
    {
        var befund = new Befund(new(), new());
        var katalog = Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(Datenpfad.Karte("koeln")));
        foreach (var typ in katalog.Bausteine.Where(t => t.Art is Bausteinart.Werkstatt or Bausteinart.Wohnhaus))
        {
            var (b, t) = (typ.Groesse![0], typ.Groesse[1]);
            void Passt(Hausmodell modell, Hauslage lage)
            {
                var h = Huelle(Rahmen(new(0, 0, b, t, 0)), lage, modell.Huelle()).Rahmen();
                Pruefe.Wahr(h.X0 >= -b / 2 - 1e-6 && h.X1 <= b / 2 + 1e-6 &&
                            h.Z0 >= -t / 2 - 1e-6 && h.Z1 <= t / 2 - 1 + 1e-6, $"{modell.Datei} {h}");
            }
            if (typ.Art == Bausteinart.Werkstatt)
            {
                var modell = new Hausmodell(typ.Modell!);
                Passt(modell, Hauslage.Werkstatt(b, t));
                Pruefe.Wahr(modell.Anker("Anker_Tuer").Z > 0, modell.Datei);
                continue;
            }
            foreach (var volk in Zeilenbelegung.Voelker)
                for (int form = 1; form <= (typ.Stufe >= 3 ? 1 : 4); form++)
                {
                    var pfad = $"gebaeude/neubau/wohnhaus_{volk}_s{typ.Stufe + 1}_g{form}";
                    var modell = new Hausmodell(pfad);
                    var lage = Hauslage.Wohnhaus(pfad, b, t, 0);
                    Passt(modell, lage);
                    Tuer(pfad, lage, modell.Anker("Anker_Tuer") - new Hausmodell(pfad + "_innen").Anker("Tuer_Innen"), false, befund);
                }
        }
        Leer(befund.Tueren);
    }

    static Befund Pruefen(string name, bool fotoprobe = false)
    {
        var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
        var pfad = Datenpfad.Karte(name);
        var karte = Stadtkarte.AusDatei(pfad);
        // Die Bilder vom PC entstanden beim Direktstart ohne Menü (Hauptszene, drei Rivalen).
        var startpartie = fotoprobe ? new NeuePartie(Beruf: "Schmied", Rivalen: 3)
            : new NeuePartie(Rivalen: Math.Min(7, Kartenhaeuser.Anzahl(File.ReadAllText(pfad))));
        var einstellungen = fotoprobe ? Partieeinstellungen.Standard with { KarrenSelbstFahren = true }
            : Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos };
        var (sim, _) = Partieaufbau.Erstellen(einstellungen, daten, startpartie, karte: karte);
        sim.Tick();
        var w = sim.Wirtschaft!;
        var b = w.Bauen;
        var f = b.ZeilenFronten!;
        var gewichte = new[] { Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling }
            .Select(v => (v.ToString().ToLowerInvariant(), daten.Buerger!.Voelker[v])).ToList();
        var stuecke = new List<Zeilenbelegung.Stueck>();
        foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Frei))
        {
            var h = w.Einwohnerschaft.HausAufPlatz(p.Nummer);
            if (h is null) stuecke.Add(new(p.Parzelle.Kennung, p.Von, p.Bis, Zeilenbelegung.Art.Kulisse));
            else
            {
                var volk = w.Einwohnerschaft.Bewohner(h.Nummer).GroupBy(e => e.Volk).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault()?.Key;
                stuecke.Add(new(p.Parzelle.Kennung, p.Von, p.Bis, Zeilenbelegung.Art.Einwohnerhaus, volk?.ToString().ToLowerInvariant(),
                    h.Art switch { Hausart.Ratsherrenhaus => 3, Hausart.Buergerhaus => 2, _ => 1 }, h.Nummer));
            }
        }
        var grund = b.Grundstuecke.Where(g => g.Zustand != Bauzustand.Bauplatz).ToList();
        var flaechen = grund.Select(g => g.Front ?? Rechteck.Von(g.Grundriss)).ToList();
        var fuell = b.FuellhaeuserJetzt();
        List<Zeilenbelegung.Haus> Plan(Zeilenbelegung.Mischung m, bool alleKulissen = false) =>
            Zeilenbelegung.Planen(f, stuecke, flaechen, karte.Wege, m, b.Zeilendaten!.Vorgaben(), fuell, alleKulissen);
        var plan = Plan(Zeilenbelegung.MischungFuer(gewichte, Plan(new(gewichte, 0))));
        var befund = new Befund(new(), new());
        var modelle = new Dictionary<string, Hausmodell>(StringComparer.Ordinal);
        Hausmodell Lies(string datei) => modelle.TryGetValue(datei, out var m) ? m : modelle[datei] = new(datei);
        var fest = new List<Bau>();
        foreach (var g in karte.Gebaeude.Where(g => g.Art != Bausteinart.Berg))
        {
            var typ = g.Baustein!;
            var (x, z) = (g.Punkt[0], g.Punkt[1]);
            var r = Rahmen(new(x, z, typ.Groesse![0] * g.Massstab, typ.Groesse[1] * g.Massstab, g.Drehung));
            if (g.Katalog == Stadtkarte.MarktringKatalog)
            {
                fest.Add(new(g.Kennung, r)); // der Platz mit Ringfahrbahn hat (noch) kein Modell: Hier zählt sein ganzes Pflaster
                continue;
            }
            var m = Lies(typ.Modell!);
            var lage = new Hauslage(g.Massstab, 0, 0, g.Massstab, (typ.Versatz?[0] ?? 0) * g.Massstab, (typ.Versatz?[1] ?? 0) * g.Massstab);
            var teile = m.Huelle(n => typ.Modell != "umland/umland_stellen" || n == typ.Knoten);
            fest.Add(new(g.Kennung, Huelle(r, lage, teile)));
            if (g.Katalog is "markt" or "ziehbrunnen") continue;
            // Die +Z-Front eines Hofes ist sein Zugang. Anker_Tuer kann im Hof liegen (z. B. Stollen).
            m.Anker("Anker_Tuer");
            // Das Hafenbecken hat einen landseitigen Karrenanschluss, auch außerhalb der Stadt.
            Strasse(g.Kennung, r, 0, karte, befund, hafen: g.Katalog == "hafenplatz");
        }

        var bauten = new List<Bau>(fest);
        foreach (var g in grund)
        {
            var werk = g.Art == Grundstuecksart.Werkstatt;
            var fl = werk ? b.PlatzVon(g.Betrieb!)!.Flaeche : b.Flaeche(g);
            var r = Rahmen(fl);
            string datei;
            var lage = new Hauslage(1, 0, 0, 1, 0, 0);
            if (werk)
            {
                lage = Hauslage.Werkstatt(fl.Breite, fl.Tiefe);
                datei = karte.Katalog!.Werkstatt(daten.Art(g.Betriebsart!.Value).Beruf)!.Modell!;
                if (Lies(datei).Anker("Anker_Tuer").Z <= 0) befund.Tueren.Add(datei);
            }
            else
            {
                var volk = w.Familien.Von(g.Besitzer!)?.Oberhaupt.Volk ?? Volk.Mensch;
                var form = g.Stufe >= 3 ? 1 : 1 + Hauslage.PlatzSaat((float)fl.X, (float)fl.Z) % 4;
                datei = $"gebaeude/neubau/wohnhaus_{volk.ToString().ToLowerInvariant()}_s{g.Stufe + 1}_g{form}";
                lage = Hauslage.Wohnhaus(datei, fl.Breite, fl.Tiefe, 0);
                Tuer(datei, lage, Lies(datei).Anker("Anker_Tuer") - Lies(datei + "_innen").Anker("Tuer_Innen"), false, befund);
            }
            var ort = $"{g.Nummer} {datei}";
            bauten.Add(new(ort, Huelle(r, lage, Lies(datei).Huelle())));
            Strasse(ort, r, 2, karte, befund);
        }
        // Ohne Startgrundstücke stehen im Menü auch die später freigeräumten Kulissen.
        var start = f.Parzellen.Where(p => !p.StartFrei)
            .Select(p => new Zeilenbelegung.Stueck(p.Kennung, 0, p.Breite, Zeilenbelegung.Art.Kulisse)).ToList();
        var v = b.Zeilendaten!.Vorgaben();
        var menu = Fuellhausplan.Planen(f, karte, v);
        List<Zeilenbelegung.Haus> Vorschau(Zeilenbelegung.Mischung m) =>
            Zeilenbelegung.Planen(f, start, Array.Empty<Rechteck>(), karte.Wege, m, v, menu, alleKulissen: fotoprobe);

        if (fotoprobe)
        {
            var mitFuelltest = new List<Bau>(bauten);
            var direkt = Plan(Zeilenbelegung.MischungFuer(gewichte, Plan(new(gewichte, 0), true)), true);
            Zeilen(direkt, mitFuelltest);
            Vergleichen(mitFuelltest, "Direktstart mit Fülltest", befund);

            // Die Kamera steht bei (−38 | 25), der Standardwunsch der Zeilenprobe bei (−38 | 22).
            // Ein freier Ort allein genügt nicht. Alle vier Dächer werden gegeneinander und gegen die Stadt geprüft.
            var ort = Hauslage.Probenfront(karte, b, (-38, 22), new())
                ?? throw new InvalidOperationException("Kein Platz für Zeilenprobe 6");
            var probe = Zeilenplan.Strohprobe(ort, "mensch_s1");
            var lagen = Zeilenplan.Planen(probe.Linie, true, probe.Haeuser, out var gestellt);
            Pruefe.Gleich(4, gestellt);
            var haeuser = lagen.Where(l => l.Parzelle >= 0 && Zeilenplan.Breite(l.Modul) > 0).ToList();
            Pruefe.Gleich(4, haeuser.Count);
            foreach (var l in haeuser)
            {
                var teile = lagen.Where(t => t.Parzelle == l.Parzelle);
                Giebel($"Probe {l.Parzelle}", new(l.Ox, l.Oz, l.Ex, l.Ez, l.Tx, l.Tz, l.Breite, Zeilenplan.Tiefe),
                    l.Satz, l.Modul, teile, bauten, null);
            }
            Zeilen(plan, bauten);
            Vergleichen(bauten, "Zeilenprobe 6", befund);

            // Alle Kulissen ohne Startgrundstücke. In der laufenden Partie sind die
            // meisten Plätze bereits bewohnt, dort greift --fuelltest=1 kaum noch.
            var voll = Vorschau(Zeilenbelegung.MischungFuer(gewichte, Vorschau(new(gewichte, 0))));
            Pruefe.Wahr(voll.Count(h => Fuellhaeuser.Ist(h.Modul)) > plan.Count(h => Fuellhaeuser.Ist(h.Modul)),
                "Der Fülltest muss zusätzliche Kulissen belegen");
            Zeilen(voll, fest);
            Vergleichen(fest, "Fülltest", befund);
            return befund;
        }

        Zeilen(plan, bauten);
        Vergleichen(bauten, "Partie", befund);

        // Alle zugelassenen Frontstellen je Baugröße getrennt gegen den Bestand.
        // Kulissen an der Baustelle weichen. Ihre übrig bleibenden Stücke plant der Kern neu.
        var suche = new Bauwesen.Platzsuche(karte);
        var anzahl = 0;
        foreach (var vorlage in new BauBefehl[] { new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0),
                     new WohnhausBauen(0, 0, 0, 0), new WohnhausBauen(3, 0, 0, 0), new WohnhausBauen(4, 0, 0, 0) })
        {
            foreach (var (stelle, r) in b.Frontstellen(f, b.Mass(vorlage)!.Breite, vorlage))
            {
                var befehl = vorlage with { Front = stelle, X = r.X, Z = r.Z, Drehung = r.Umschliessend().Drehung };
                if (b.PlatzVerboten(befehl, suche) is not null) continue;
                anzahl++;
                var ort = $"Neubau {stelle} {r.Breite} × {r.Tiefe}";
                Strasse(ort, r, 2, karte, befund);
                var weichen = b.Abriss(befehl).Weichen;
                var huelle = r with { Ax = r.Ax + r.Tx, Az = r.Az + r.Tz, Tiefe = r.Tiefe - 1 };
                foreach (var alt in bauten)
                    if (huelle.Ueberlappt(alt.Dach) && !(alt.EckL is { } eckL && r.Ueberlappt(eckL)) && !weichen.Any(p =>
                        p.Parzelle.Kennung == alt.Parzelle || p.Nummer == alt.Restplatz || p.Parzelle.Kennung == alt.Partner))
                        befund.Schnitte.Add($"{ort} × {alt.Name}");
            }
        }

        Pruefe.Wahr(anzahl > 0, name + " hat keine geprüften Neubauorte");

        Zeilen(Vorschau(Zeilenbelegung.MischungFuer(gewichte, Vorschau(new(gewichte, 0)))), fest);
        Vergleichen(fest, "Menü", befund);
        return befund;

        void Zeilen(List<Zeilenbelegung.Haus> haeuser, List<Bau> ziel)
        {
            static Rechteck Platz(Zeilenbelegung.Haus h) =>
                new(h.Ox, h.Oz, h.Ex, h.Ez, h.Tx, h.Tz, h.Breite, h.TiefeWirksam);
            foreach (var h in haeuser)
            {
                var ort = $"{h.Parzelle} {h.Modul} {h.Satz}";
                var r = Platz(h);
                if (Fuellhaeuser.Von(h.Modul) is { } art)
                {
                    var lage = Hauslage.Fuellhaus(art, r.Breite, r.Tiefe);
                    var pf = $"gebaeude/fuellhaus/{art.Datei}_lod";
                    var m = Lies(pf + "0");
                    var suffix = h.Modul == "f_t8_ziegel" ? "_3" : "";
                    var schwelle = m.Anker("Tuer_" + h.Modul[2..] + suffix);
                    var normal = m.Anker("Anker_Tuer" + suffix) - schwelle;
                    var links = false; // alle neuen Füllhäuser, auch das Stroh-Eckhaus, haben ihren Eingang an der Vorderseite
                    Tuer(ort, lage, normal, links, befund);
                    var (x, z) = lage.Punkt(schwelle.X, schwelle.Z);
                    if (links ? x >= r.Breite / 2 : -z >= r.Tiefe / 2)
                        befund.Tueren.Add(ort + " – Schwelle hinter der Hausmitte");
                    var dach = Huelle(r, lage, Enumerable.Range(0, 3).SelectMany(i => Lies(pf + i).Huelle()), true);
                    ImPlatz(ort, r, dach, Fuellhaeuser.IstEckL(h.Modul) ? 0 : 0.01);
                    // Ein Füllhaus weicht genau dann, wenn der Kern seinen konkreten Platz abreißt.
                    int? restplatz = b.Zeilenplaetze.FirstOrDefault(p => p.Zustand == Zeilenzustand.Kulisse &&
                        p.Parzelle.Kennung == h.Parzelle && p.Von <= h.Von + 1e-6 && h.Von < p.Bis - 1e-6)?.Nummer;
                    if (art == Fuellhaeuser.Schmalhaus)
                    {
                        var platz = b.Zeilenplaetze.Single(p => p.Parzelle.Kennung == h.Parzelle && p.Von == h.Von);
                        Pruefe.Wahr(platz.Zustand == Zeilenzustand.Kulisse &&
                            platz.Breite >= h.Breite && platz.Breite < 4, ort);
                        restplatz = platz.Nummer;
                    }
                    // Ein breites Füllhaus steht auf zwei Parzellen und verschwindet, sobald eine davon bebaut wird (BauplaetzeTests).
                    var partner = fuell.Paare.FirstOrDefault(p => p.Erste == h.Parzelle || p.Zweite == h.Parzelle);
                    ziel.Add(new(ort, dach, Restplatz: restplatz, Partner: partner?.Erste == h.Parzelle ? partner?.Zweite : partner?.Erste,
                        // Ein L-Eckhaus verschwindet, sobald ein Grundstück in seine Fläche ragt (BauplaetzeTests).
                        EckL: Fuellhaeuser.IstEckL(h.Modul) ? fuell.Eckhaeuser.FirstOrDefault(e => e.Ecke == h.Parzelle)?.Rechteck : null));
                    if (links) r = new(r.Ax, r.Az, r.Tx, r.Tz, r.Rx, r.Rz, r.Tiefe, r.Breite);
                    Strasse(ort, r, links ? x : -z, karte, befund, links ? -z : x);
                    // Bildprüfung Trankgasse: Bei freiem Rücken und passender Alternative
                    // soll auch von der Wiese aus kein zweiter Haupteingang zu sehen sein.
                    if (h.Zeile && art.Stroh && !links && m.HatAnker("Tuer_" + h.Modul[2..] + "_2"))
                    {
                        var hinten = r.Punkt(r.Breite / 2, r.Tiefe + 1);
                        var grundstueck = ziel != fest && flaechen.Any(fl => Innen(fl, hinten));
                        if (!grundstueck && !haeuser.Any(n => n != h && Innen(Platz(n), hinten)))
                            befund.Tueren.Add(ort + " – zweite Strohtür zur freien Rückseite");
                    }
                }
                else
                {
                    var teile = Zeilenplan.Glied(h.Satz, h.Modul, 0, 0, 1, 0, 0, -1, 0, h.NachbarLinks, h.NachbarRechts);
                    Giebel(ort, r, h.Satz, h.Modul, teile, ziel, h.Parzelle);
                }
                if (h.EckGiebel != 0 && !Fuellhaeuser.Ist(h.Modul))
                    Strasse(ort, r, r.Tiefe / 2, karte, befund, r.Breite / 2);
            }
        }

        void Giebel(string ort, Rechteck r, string satz, string modul, IEnumerable<Zeilenplan.Lage> teile,
            List<Bau> ziel, string? parzelle)
        {
            var m = Lies($"gebaeude/zeilen/zeile_{satz}");
            var lage = Hauslage.Zeile(satz, r.Breite);
            var punkte = new List<Vector3>();
            foreach (var teil in teile)
            {
                var ecken = m.Huelle(n => n == teil.Modul || n.StartsWith(teil.Modul + "_", StringComparison.Ordinal));
                foreach (var p in ecken) punkte.Add(teil.Gespiegelt ? p with { X = teil.Breite - p.X } : p);
            }
            if (satz == "mensch_s1" && modul == "k_g6")
                punkte.AddRange(Lies("gebaeude/zeilen/strohdach_mensch_s1_v3i").Huelle());
            foreach (var suffix in new[] { "", "_a", "_b", "_c" })
            {
                var tuer = m.Anker("Tuer_" + modul + suffix);
                var (x, z) = lage.Punkt(tuer.X, tuer.Z);
                Strasse(ort + suffix, r, -z, karte, befund, x, 0.48 * lage.Xx);
                if (Math.Abs(tuer.Z) > 0.001 || x < 0 || x > r.Breite || -z >= r.Tiefe / 2 || lage.Zz <= 0)
                    befund.Tueren.Add(ort + suffix);
            }
            var dach = Huelle(r, lage, punkte, true);
            ImPlatz(ort, r, dach);
            ziel.Add(new(ort, dach, parzelle));
        }

        // Auch am freien Zeilenende und ohne Nachbar darf kein Dach die Platzgrenze überschreiten.
        void ImPlatz(string ort, Rechteck r, Rechteck dach, double seitenrand = 0)
        {
            var (dx, dz) = (dach.Ax - r.Ax, dach.Az - r.Az);
            var u = dx * r.Rx + dz * r.Rz;
            var t = dx * r.Tx + dz * r.Tz;
            if (u < seitenrand - 1e-6 || t < -1e-6 || u + dach.Breite > r.Breite - seitenrand + 1e-6 || t + dach.Tiefe > r.Tiefe + 1e-6)
                befund.Schnitte.Add($"{ort} – Platzgrenze oder Seitenabstand verletzt bei ({r.Ax:F2} | {r.Az:F2})");
        }
    }

    static bool Innen(Rechteck r, (double X, double Z) p) =>
        Math.Abs((p.X - r.X) * r.Rx + (p.Z - r.Z) * r.Rz) < r.Breite / 2 &&
        Math.Abs((p.X - r.X) * r.Tx + (p.Z - r.Z) * r.Tz) < r.Tiefe / 2;

    static void Tuer(string ort, Hauslage lage, Vector3 normal, bool links, Befund befund)
    {
        var (x, z) = lage.Punkt(normal.X, normal.Z);
        if (links ? x >= lage.X || Math.Abs(z - lage.Z) > 0.001 : z <= lage.Z || Math.Abs(x - lage.X) > 0.001)
            befund.Tueren.Add(ort + " – Modell zeigt zur falschen Seite");
    }

    static Rechteck Rahmen(Hausflaeche f)
    {
        var (x, z) = f.Vorne;
        return new(f.Eingang.X - z * f.Breite / 2, f.Eingang.Z + x * f.Breite / 2, z, -x, -x, -z, f.Breite, f.Tiefe);
    }

    static Rechteck Huelle(Rechteck r, Hauslage lage, IEnumerable<Vector3> punkte, bool zeile = false)
    {
        var ecken = punkte.Select(p => lage.Punkt(p.X, p.Z)).ToList();
        var x = ecken.Min(p => p.X);
        var z = ecken.Max(p => p.Z);
        var (ax, az) = r.Punkt(x + (zeile ? 0 : r.Breite / 2), -z + (zeile ? 0 : r.Tiefe / 2));
        return r with { Ax = ax, Az = az, Breite = ecken.Max(p => p.X) - x, Tiefe = z - ecken.Min(p => p.Z) };
    }

    static void Vergleichen(List<Bau> alle, string stand, Befund befund)
    {
        static string Ort(Bau h) => $"{h.Name} ({h.Dach.X:F2} | {h.Dach.Z:F2})";
        for (int i = 0; i < alle.Count; i++)
            for (int j = 0; j < i; j++)
                if (alle[i].Dach.Ueberlappt(alle[j].Dach))
                    befund.Schnitte.Add($"{stand} – {Ort(alle[i])} × {Ort(alle[j])}");
    }

    // Abstand zum Fahrbahnrand, nicht zur Achse. Bei zwei gleich nahen Straßen
    // genügt eine passende. Für Zeilen gilt die Schwelle jeder Variante.
    // Am quadratischen Eckhaus wird zusätzlich unabhängig von der Drehung ab Mitte gemessen.
    static void Strasse(string ort, Rechteck r, double vorplatz, Stadtkarte karte, Befund befund, double? schwelle = null, double halbeTuer = 0, bool hafen = false)
    {
        var (x, z) = r.Punkt(schwelle ?? r.Breite / 2, vorplatz);
        var best = double.PositiveInfinity;
        var passt = false;
        string weg = "";
        foreach (var w in karte.Wege.Where(w => hafen ? w.IstKarrenstrasse :
                     Frontvorgaben.HatFront(w.Klasse) || (w.Klasse == Wegklasse.Fussweg && w.Belag is not null &&
                     Wegbelag.StufeBei(w.Klasse, w.Laenge, w.Belag, Wegbelag.Projektion(w.Verlauf, x, z).Stelle).Stufe == Belagstufe.Pflaster)))
            for (int i = 1; i < w.Verlauf.Count; i++)
            {
                var a = w.Verlauf[i - 1];
                var b = w.Verlauf[i];
                var (dx, dz) = (b[0] - a[0], b[1] - a[1]);
                var q = dx * dx + dz * dz;
                var t = q == 0 ? 0 : Math.Clamp(((x - a[0]) * dx + (z - a[1]) * dz) / q, 0, 1);
                var (u, v) = (a[0] + t * dx - x, a[1] + t * dz - z);
                var d = Math.Sqrt(u * u + v * v) - w.BreiteWirksam / 2;
                if (d > best + 1e-5 || (passt && d >= best - 1e-5)) continue;
                best = d;
                weg = w.Name;
                var vor = -r.Tx * u - r.Tz * v;
                var quer = Math.Abs(r.Rx * u + r.Rz * v);
                // Auch wenn ein Wegende knapp in den Hof reicht, muss die Fahrbahn die
                // Vorderseite erreichen. Ein Weg hinter dem Haus genügt nie.
                passt = schwelle.HasValue
                    ? vor > 0 && quer <= w.BreiteWirksam / 2 + halbeTuer && d <= vorplatz + 1
                    : vor + w.BreiteWirksam / 2 > 0 && quer <= r.Breite / 2 + w.BreiteWirksam / 2;
            }
        if (!passt) befund.Tueren.Add($"{ort} ({x:F2} | {z:F2}) – nächste Straße {weg}, Rand {best:F2} m");
    }
}
