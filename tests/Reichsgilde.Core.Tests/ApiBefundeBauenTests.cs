using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>Befunde der API-Prüfung zu Bauen, Gelände und Kartenwerkstatt (22.12.2026): Jeder Test scheitert ohne die Behebung.</summary>
static class ApiBefundeBauenTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));

    static void Ungefaehr(double soll, double ist, double toleranz, string was = "") =>
        Pruefe.Wahr(Math.Abs(soll - ist) <= toleranz, $"{was}: erwartet {soll}, ist {ist}");

    static Kartenort O(double x, double z) => new(x, z);
    static Kartenentwurf Leer() => Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("API-Befunde Werkstatt: Rückgängig mitten im Gelände- oder Bodenstrich nimmt nur diesen Strich zurück, Wiederholen und Speichern beenden ihn", Strichmitte),
        ("API-Befunde Werkstatt: Die eigene Tiefe eines Flusspunkts wird beim Speichern keine eigene Breite", NurTiefe),
        ("API-Befunde Werkstatt: Eine Datei ohne „gebaeude“ behält neue Gebäude; ohne Gebäude bleibt sie, wie sie war", OhneGebaeude),
        ("API-Befunde Werkstatt: Ein neuer Umlandbetrieb ist an freier Stelle grün, die fertige Karte verlangt den Namen weiter", Umlandumriss),
        ("API-Befunde Gelände: Die Partiekarte ebnet ihre Häuser ein, auch wenn die Vorlage ihr Gelände schon gerechnet hat", WarmeVorlage),
        ("API-Befunde Gelände: Ein Fluss mit zwei Stützpunkten ist auf ganzer Länge Wasser, sein Spiegel folgt der Mulde", ZweiPunkteFluss),
        ("API-Befunde Gelände: Ein Mauerring am Hang hat am Anfangspunkt nur eine Höhe", Ringnaht),
        ("API-Befunde Bauen: Zwei Wege mit gleichem Namen haben eigene Parzellen", GleicheWegnamen),
        ("API-Befunde Bauen: Vor der Mauer wächst neben einem Neubau keine Kulisse in die Lücke", LueckeNebenNeubau),
        ("API-Befunde Bauen: Vor der Mauer zieht kein Haushalt in eine Lücke näher als 4 m an einem Neubau", EinzugNebenNeubau),
        ("API-Befunde Bauen: Nach einem Abriss vor der Mauer zieht ein suchender Haushalt sofort in die Lücke", EinzugNachAbriss),
    };

    static void Strichmitte()
    {
        var heben = new Pinsel(Pinselart.Heben, Radius: 10, Staerke: 1, Kante: 0);
        var e = Leer();
        e.GelaendePinseln(heben, new[] { O(0, 0) });
        e.GelaendeStrichBeginnen(heben);
        e.GelaendeStrichWeiter(O(0, 0));
        Ungefaehr(2, e.Gelaendeform.Punkthoehe(0, 0), 1e-6, "zwei Striche");
        Pruefe.Wahr(e.Rueckgaengig(), "Rückgängig im Strich");
        Pruefe.Wahr(!e.PinselstrichLaeuft, "der Strich ist beendet");
        Ungefaehr(1, e.Gelaendeform.Punkthoehe(0, 0), 1e-6, "nur der laufende Strich ist weg");
        Pruefe.Wahr(e.Rueckgaengig() && !e.Rueckgaengig(), "danach der erste, dann nichts mehr");
        Ungefaehr(0, e.Gelaendeform.Punkthoehe(0, 0), 1e-6, "wieder flach");

        // Speichern im Strich: Was in der Datei steht, ist der gespeicherte Stand
        e.GelaendeStrichBeginnen(heben);
        e.GelaendeStrichWeiter(O(0, 0));
        e.Geschichte.Gespeichert();
        Pruefe.Wahr(!e.Geschichte.IstGeaendert, "gespeichert");
        e.GelaendeStrichBeenden();
        Pruefe.Wahr(e.Rueckgaengig() && e.Geschichte.IstGeaendert, "Zurück hinter den gespeicherten Stand ist eine Änderung");

        // Wiederholen im Strich: Der Strich ist ein neuer Schritt, zu wiederholen gibt es nichts mehr
        e.GelaendeStrichBeginnen(heben);
        e.GelaendeStrichWeiter(O(50, 0));
        Pruefe.Wahr(!e.Wiederholen(), "nichts zu wiederholen");
        Ungefaehr(0, e.Gelaendeform.Punkthoehe(0, 0), 1e-6);

        // Der Bodenstrich ebenso
        var b = Leer();
        var leer = b.ZuJson();
        b.BodenMalen(new Bodenpinsel(Bodentextur.Erde), new[] { O(0, 0) });
        var eins = b.ZuJson();
        Pruefe.Wahr(eins != leer, "der Pinsel malt");
        b.BodenStrichBeginnen(new Bodenpinsel(Bodentextur.Erde));
        b.BodenStrichWeiter(O(12, 0));
        Pruefe.Wahr(b.Rueckgaengig() && !b.BodenStrichLaeuft, "Rückgängig im Bodenstrich");
        Pruefe.Gleich(eins, b.ZuJson(), "nur der laufende Strich ist weg");
    }

    static void NurTiefe()
    {
        var e = Leer();
        var f = e.FlussAnlegen(new[] { O(-100, 0), O(0, 0), O(100, 0) }, "fluss", 10);
        e.FlussTiefeSetzen(f, 1, 0.4);
        e.FlussBreiteSetzen(f, 2, 6);
        e.FlussTiefeSetzen(f, 2, 0.8);
        var json = e.ZuJson();
        var neu = Kartenentwurf.AusJson(json, Katalog.Value);
        var g = (EntwurfFluss)neu.Gewaesser.Single();
        Pruefe.Gleich((double?)null, g.Breiten[1], "keine eigene Breite");
        Pruefe.Gleich((double?)0.4, g.Tiefen[1], "die Tiefe bleibt");
        Pruefe.Gleich((double?)6, g.Breiten[2], "eine eigene Breite bleibt eine");
        Pruefe.Gleich(json, neu.ZuJson(), "dieselbe Datei");
        var punkt = Stadtkarte.AusJson(json, Katalog.Value).Gelaendeform.Wasser.Laeufe.Single().Punkte.First(p => p.Ort.Abstand(O(0, 0)) < 1e-6);
        Ungefaehr(10, punkt.Breite, 1e-9, "im Spiel so breit wie der Fluss");
        Ungefaehr(0.4, punkt.Tiefe, 1e-9);
    }

    static void OhneGebaeude()
    {
        var daten = JsonNode.Parse(Leer().ZuJson())!.AsObject();
        daten.Remove("gebaeude");
        var e = Kartenentwurf.AusJson(daten.ToJsonString(), Katalog.Value);
        Pruefe.Wahr(!JsonNode.Parse(e.ZuJson())!.AsObject().ContainsKey("gebaeude"), "leer bleibt der Abschnitt weg");
        e.Setzen("markt", 0, 0);
        Pruefe.Gleich(1, Kartenentwurf.AusJson(e.ZuJson(), Katalog.Value).Gebaeude.Count, "der Marktplatz steht in der Datei");
    }

    static void Umlandumriss()
    {
        var e = Leer();
        e.FlussAnlegen(new[] { O(-150, 0), O(0, 0), O(150, 0) }, "fluss", 10);
        var frei = Kartenpruefung.PruefeStelle(e, "bauernhof", 100, 100, 0);
        Pruefe.Wahr(frei.All(b => b.Regel != "betrieb"), string.Join(" | ", frei));
        var nass = Kartenpruefung.PruefeStelle(e, "bauernhof", 0, 0, 0).First(b => b.Schwere == Schwere.Fehler);
        Pruefe.Wahr(nass.Regel != "betrieb", nass.ToString());
        // Gesetzt fehlt der Name wirklich: Die Prüfung der Karte meldet ihn, auch der Umriss beim Ziehen
        var hof = e.Setzen("bauernhof", 100, 100);
        Pruefe.Wahr(e.Befunde.Any(b => b.Regel == "betrieb"), "die Karte verlangt den Namen");
        Pruefe.Wahr(Kartenpruefung.PruefeStelle(e, "bauernhof", 110, 100, 0, kennung: hof.Kennung).Any(b => b.Regel == "betrieb"), "auch beim Ziehen");
    }

    static void WarmeVorlage()
    {
        var e = Leer();
        e.GelaendePinseln(new Pinsel(Pinselart.Heben, Radius: 1, Staerke: 2, Kante: 0), new[] { O(100, 0) });
        e.GelaendePinseln(new Pinsel(Pinselart.Senken, Radius: 1, Staerke: 2, Kante: 0), new[] { O(-100, 0) });
        e.Rampe(O(-100, 0), O(100, 0), breite: 400, kante: 0);
        var vorlage = Stadtkarte.AusJson(e.ZuJson(), Katalog.Value);
        var vorher = vorlage.Gelaendeform.Punkthoehe(17, 0); // Rasterpunkt bei x = 34 m; das Hauptmenü hat die Karte schon gezeichnet
        var partie = vorlage.MitBelegung(new Startbelegung(), new Dictionary<string, string?>());
        partie.BauflaechenSetzen(() => new[] { new Hausflaeche(40, 0, 16, 14, 90).Ecken() });
        Ungefaehr(partie.Gelaendeform.Punkthoehe(23, 0), partie.Gelaendeform.Punkthoehe(17, 0), 1e-9, "eben unter dem Haus");
        Ungefaehr(vorher, vorlage.Gelaendeform.Punkthoehe(17, 0), 1e-12, "die Vorlage bleibt");
    }

    static void ZweiPunkteFluss()
    {
        var e = Leer();
        // eine Mulde in der Mitte
        e.GelaendePinseln(new Pinsel(Pinselart.Senken, Radius: 30, Staerke: 2, Kante: 0), new[] { O(0, 0) });
        e.FlussAnlegen(new[] { O(-150, 0), O(150, 0) }, "fluss", 10);
        e.Setzen("markt", 0, 0);
        Pruefe.Wahr(e.Wasserform.Ueberlappt(new[] { O(-5, -5), O(5, -5), O(5, 5), O(-5, 5) }) is not null, "Wasser in der Mitte");
        Pruefe.Wahr(e.Wasserform.Spiegel(0, 0)!.Value < -2, $"Spiegel in der Mulde: {e.Wasserform.Spiegel(0, 0)}");
        var l = e.Wasserform.Laeufe.Single();
        Pruefe.Wahr(l.Punkte[0].Ort == O(-150, 0) && l.Punkte[^1].Ort == O(150, 0), "die Enden bleiben");
    }

    static void Ringnaht()
    {
        var e = Leer();
        e.GelaendePinseln(new Pinsel(Pinselart.Heben, Radius: 1, Staerke: 10, Kante: 0), new[] { O(100, 0) });
        e.GelaendePinseln(new Pinsel(Pinselart.Senken, Radius: 1, Staerke: 10, Kante: 0), new[] { O(-100, 0) });
        e.Rampe(O(-100, 0), O(100, 0), breite: 400, kante: 0);
        // Der Ring beginnt mitten in einer Seite, die den Hang hinaufläuft
        var ring = new[] { O(0, -40), O(40, -40), O(40, 40), O(-40, 40), O(-40, -40) };
        e.MauerAnlegen(ring, geschlossen: true);
        var g = e.Gelaendeform;
        var profil = g.Profillinie(ring, geschlossen: true);
        Pruefe.Wahr(profil[0].Ort == profil[^1].Ort, "der Ring ist geschlossen");
        Pruefe.Gleich(profil[0].Hoehe, profil[^1].Hoehe, "eine Höhe am Anfangspunkt");
        Ungefaehr(0, profil[0].Hoehe, 0.01, "auf dem Hang");
        // offen bleibt es beim einseitigen Mittel der Enden
        Pruefe.Wahr(g.Profillinie(new[] { O(0, -40), O(40, -40) })[0].Hoehe > 0.09,"offene Linie wie bisher");
    }

    static string Doppelkarte(string zweiter) => $$"""
    {
      "format": 2, "kennung": "namenstest", "stadt": "Namensstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Krumme Gasse", "klasse": "haupt", "linie": [[-60, -60], [60, -60]] },
                { "name": "{{zweiter}}", "klasse": "haupt", "linie": [[-60, 60], [60, 60]] } ],
      "bauzonen": [ { "kennung": "K", "art": "kern", "flaeche": [[-100, -100], [100, -100], [100, 100], [-100, 100]] } ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, 0] } ]
    }
    """;

    static void GleicheWegnamen()
    {
        foreach (var karte in new[] { "koeln", "greybox" })
        {
            var doppelt = Stadtkarte.AusDatei(Datenpfad.Karte(karte)).Wege.Where(w => Frontvorgaben.HatFront(w.Klasse)).GroupBy(w => w.Name).Where(g => g.Count() > 1).Select(g => $"{g.Key} ×{g.Count()}").ToList();
            Console.WriteLine($"          {karte}: doppelte Wegnamen {(doppelt.Count == 0 ? "keine" : string.Join(", ", doppelt))}");
        }
        Stadtfronten Fronten(string zweiter) => Stadtfronten.Rechnen(Stadtkarte.AusJson(Doppelkarte(zweiter), Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
        var f = Fronten("Krumme Gasse");
        Pruefe.Wahr(f.Parzellen.Count > 10, "Parzellen an beiden Wegen");
        Pruefe.Gleich(f.Parzellen.Count, f.Parzellen.Select(p => p.Kennung).Distinct().Count(), "eindeutige Kennungen");
        foreach (var p in f.Parzellen) Pruefe.Wahr(ReferenceEquals(p, f.Finde(p.Kennung)), p.Kennung);
        // Der letzte Weg behält die Kennung aus dem Namen allein: Auf ihn zeigten sie bisher in Spielständen
        Pruefe.Wahr(f.Parzellen.Where(p => p.Z > 0).All(p => p.Kennung.StartsWith("Krumme Gasse|", StringComparison.Ordinal)), "der letzte Weg wie bisher");
        // Verschiedene Namen: nichts ändert sich
        Pruefe.Wahr(Fronten("Lange Gasse").Parzellen.All(p => p.Kennung.StartsWith(p.Z < 0 ? "Krumme Gasse|" : "Lange Gasse|", StringComparison.Ordinal)), "einmalige Namen bleiben");
    }

    const string VorDerMauer = """
    {
      "format": 2, "kennung": "einzeltest", "stadt": "Einzelstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, 100], [150, 100], [150, 250], [-150, 250]] } ],
      "wege": [ { "name": "Landweg", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [ { "kennung": "V", "art": "vorstadt", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] } ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, 180] } ]
    }
    """;

    static double SeitlicherAbstand(Rechteck a, Rechteck b) => Math.Max(0, Math.Abs(a.X - b.X) - (a.Breite + b.Breite) / 2);

    static void LueckeNebenNeubau()
    {
        var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte());
        var faelle = 0;
        for (var n = 0; n < 12 && faelle < 2; n++)
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten);
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(VorDerMauer, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
            var b = w.Bauen;
            Konto Haus(string name)
            {
                var k = w.KontoEroeffnen(name, startvermoegen: 200_000);
                k.Stand = 1;
                w.Wohnen.HauswertAktualisieren(k);
                return k;
            }
            void Ticken(long minuten) { for (var i = 0L; i < minuten; i++) sim.Tick(); }
            var bau = new WohnhausBauen(0, 0, 0, 0);
            // Nur Stellen, an denen kein Einwohnerhaus weicht: Ein Haushalt ohne Platz zöge sonst in die Lücke
            List<BauBefehl> Orte(Konto k) => b.Frontorte(k, bau).Where(o => b.Abriss(o).Weichen.All(p => p.Zustand != Zeilenzustand.Einwohnerhaus)).ToList<BauBefehl>();

            // A baut, zieht um (das alte Haus wird abgerissen) und hinterlässt eine Lücke mit Frist
            var a = Haus("Haus Anfang");
            var orte = Orte(a);
            if (n >= orte.Count) break;
            Pruefe.Wahr(w.Ausfuehren(a, orte[n]).Erfolg, "A gebaut");
            Ticken(Spielzeit.MinutenProTag + 300);
            var alt = b.RechteckVon(orte[n]);
            var fern = Orte(a).Where(o => SeitlicherAbstand(b.RechteckVon(o), alt) > 20).ToList();
            if (fern.Count == 0) continue;
            Pruefe.Wahr(w.Ausfuehren(a, fern[^1]).Erfolg, "A zieht um");
            for (var i = 0; i < 2 * Spielzeit.MinutenProTag && b.Zeilenplaetze.All(p => p.FreiBis is null); i++) sim.Tick();
            var luecken = b.Zeilenplaetze.Where(p => p.FreiBis is not null).ToList();
            if (luecken.Count == 0) continue;

            // C baut daneben: nicht auf der Lücke, aber näher als 4 m
            var c = Haus("Haus Daneben");
            var nah = Orte(c).FirstOrDefault(o => luecken.Any(l => !b.RechteckVon(o).Ueberlappt(l.Rechteck) && SeitlicherAbstand(b.RechteckVon(o), l.Rechteck) < 4 - 1e-6));
            if (nah is null) continue;
            Pruefe.Wahr(w.Ausfuehren(c, nah).Erfolg, "C gebaut");
            var haus =b.RechteckVon(nah);
            Ticken(luecken.Max(p => p.FreiBis!.Value) - sim.Zeit.VergangeneMinuten + 1);
            foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Kulisse))
                Pruefe.Wahr(SeitlicherAbstand(p.Rechteck, haus) >= 4 - 1e-6, $"Ort {n}: {p.Parzelle.Kennung} steht {SeitlicherAbstand(p.Rechteck, haus)} m neben dem Neubau");
            // Die Lücke gehört jetzt zum Neubau
            if (b.Grundstuecke.Any(g => g.Besitzer == c && luecken.Any(l => g.Parzellen.Any(s => s.Parzelle == l.Parzelle.Kennung)))) faelle++;
        }
        Pruefe.Wahr(faelle > 0, "mindestens ein Neubau neben einer Lücke");
    }

    /// <summary>
    /// Ein Haus baut vor der Mauer auf freiem Feld, alle übrigen Häuser sind bewohnt; dann muss ein Haushalt weichen und sucht einen Platz.
    /// </summary>
    static void EinzugNebenNeubau()
    {
        var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte());
        var (umgezogen, nebenNeubau) = (0, 0);
        for (var n = 0; n < 12; n++)
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten);
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(VorDerMauer, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
            var b = w.Bauen;
            Konto Haus(string name)
            {
                var k = w.KontoEroeffnen(name, startvermoegen: 200_000);
                k.Stand = 1;
                w.Wohnen.HauswertAktualisieren(k);
                return k;
            }
            var bau = new WohnhausBauen(0, 0, 0, 0);
            var a = Haus("Haus Anfang");
            var orte = b.Frontorte(a, bau).ToList<BauBefehl>();
            if (n >= orte.Count) break;
            Pruefe.Wahr(w.Ausfuehren(a, orte[n]).Erfolg, "A gebaut");
            for (var i = 0; i < Spielzeit.MinutenProTag + 300; i++) sim.Tick();
            var alt = b.RechteckVon(orte[n]);
            var fern = b.Frontorte(a, bau).Where(o => SeitlicherAbstand(b.RechteckVon(o), alt) > 20).ToList<BauBefehl>();
            if (fern.Count == 0) continue;
            Pruefe.Wahr(w.Ausfuehren(a, fern[^1]).Erfolg, "A zieht um");
            for (var i = 0; i < 2 * Spielzeit.MinutenProTag && b.Zeilenplaetze.All(p => p.FreiBis is null); i++) sim.Tick();
            foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Kulisse).ToList()) b.EinwohnerhausSetzen(p.Nummer, true);

            // C baut neben die Lücke, danach D auf das Haus eines Haushalts
            var c = Haus("Haus Daneben");
            var nah = b.Frontorte(c, bau).FirstOrDefault(o => b.Zeilenplaetze.Any(l =>
                l.FreiBis is not null && !b.RechteckVon(o).Ueberlappt(l.Rechteck) && SeitlicherAbstand(b.RechteckVon(o), l.Rechteck) < 4 - 1e-6));
            if (nah is null) continue;
            var d = Haus("Haus Verdraenger");
            var ew = w.Einwohnerschaft;
            var vorher = b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Einwohnerhaus).Select(p => p.Nummer).ToHashSet();
            Pruefe.Wahr(w.Ausfuehren(c, nah).Erfolg, "C gebaut");
            var ort = b.Frontorte(d, bau).FirstOrDefault(o => b.Abriss(o).Weichen.Any(p => ew.HausAufPlatz(p.Nummer) is not null));
            if (ort is not null) Pruefe.Wahr(w.Ausfuehren(d, ort).Erfolg, "D gebaut");
            if (b.Zeilenplaetze.Any(p => p.Zustand == Zeilenzustand.Frei && p.Breite >= 4 && NebenNeubau(b, p))) nebenNeubau++;
            foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Einwohnerhaus && !vorher.Contains(p.Nummer)))
            {
                umgezogen++;
                Pruefe.Wahr(!NebenNeubau(b, p), $"Ort {n}: Haushalt auf {p.Parzelle.Kennung}, näher als 4 m an einem Neubau");
            }
            // Jeder Haushalt hat genau ein Haus oder sucht weiter
            foreach (var h in ew.Wohnhaeuser)
                Pruefe.Wahr(h.Platz == 0 || b.Zeilenplatz(h.Platz)?.Zustand == Zeilenzustand.Einwohnerhaus, $"Haus {h.Nummer} auf Platz {h.Platz}");
        }
        Pruefe.Wahr(nebenNeubau > 0, "mindestens eine freie Stelle neben einem Neubau blieb frei");
        Pruefe.Wahr(umgezogen > 0, "mindestens ein Haushalt fand anderswo einen Platz");
    }

    /// <summary>
    /// Ein Haushalt sucht (alle Häuser bewohnt), dann reißt ein Haus vor der Mauer sein altes Wohnhaus ab: Die Lücke gilt nicht als „neben einem
    /// Neubau“, nur weil das abgerissene Haus dort stand – der Haushalt zieht in derselben Minute ein.
    /// </summary>
    static void EinzugNachAbriss()
    {
        var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte());
        var faelle = 0;
        for (var n = 0; n < 12 && faelle < 2; n++)
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten);
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(VorDerMauer, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
            var b = w.Bauen;
            var ew = w.Einwohnerschaft;
            Konto Haus(string name)
            {
                var k = w.KontoEroeffnen(name, startvermoegen: 200_000);
                k.Stand = 1;
                w.Wohnen.HauswertAktualisieren(k);
                return k;
            }
            var bau = new WohnhausBauen(0, 0, 0, 0);
            var a = Haus("Haus Anfang");
            var orte = b.Frontorte(a, bau).ToList<BauBefehl>();
            if (n >= orte.Count) break;
            Pruefe.Wahr(w.Ausfuehren(a, orte[n]).Erfolg, "A gebaut");
            for (var i = 0; i < Spielzeit.MinutenProTag + 300; i++) sim.Tick();
            var alt = b.RechteckVon(orte[n]);
            var fern = b.Frontorte(a, bau).Where(o => SeitlicherAbstand(b.RechteckVon(o), alt) > 20).ToList<BauBefehl>();
            if (fern.Count == 0) continue;
            Pruefe.Wahr(w.Ausfuehren(a, fern[^1]).Erfolg, "A zieht um");

            // Alle Plätze bewohnt, dann weicht ein Haushalt und findet nichts
            foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Einwohnerhaus).ToList()) b.EinwohnerhausSetzen(p.Nummer, true);
            var d = Haus("Haus Verdraenger");
            var ort = b.Frontorte(d, bau).FirstOrDefault(o => b.Abriss(o).Weichen.Any(p => ew.HausAufPlatz(p.Nummer) is not null));
            if (ort is null) continue;
            Pruefe.Wahr(w.Ausfuehren(d, ort).Erfolg, "D gebaut");
            var suchend = ew.Wohnhaeuser.Count(h => h.SuchtPlatz);
            if (suchend == 0) continue;

            var abgerissen = false;
            b.Abgerissen += _ => abgerissen = true;
            for (var i = 0; i < 2 * Spielzeit.MinutenProTag && !abgerissen; i++) sim.Tick();
            Pruefe.Wahr(abgerissen, $"Ort {n}: das alte Haus ist abgerissen");
            var jetzt = ew.Wohnhaeuser.Count(h => h.SuchtPlatz);
            // Bleibt keine brauchbare Lücke (zu schmal oder wirklich neben einem Neubau), sucht er weiter; sonst wohnt er jetzt dort
            Pruefe.Wahr(jetzt == 0 || !b.Zeilenplaetze.Any(p => p.FreiBis is not null && p.Breite >= 4 && !b.IstFuellhaus(p) && !NebenNeubau(b, p)),
                $"Ort {n}: {jetzt} Haushalte suchen neben einer freien Lücke");
            if (jetzt < suchend) faelle++;
        }
        Pruefe.Wahr(faelle > 0, "mindestens ein Haushalt zog beim Abriss in die Lücke");
    }

    static bool NebenNeubau(Bauwesen b, Zeilenplatz p) => b.Grundstuecke.Any(g =>
        g.Art != Grundstuecksart.Bauplatz && SeitlicherAbstand(p.Rechteck, Bauwesen.RechteckVon(g)) < 4 - 1e-6);
}
