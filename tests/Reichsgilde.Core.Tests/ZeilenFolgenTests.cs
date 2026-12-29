using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

// ─────────────────────────────────────────────────────────────────────────────
//  Häuserzeilen, Befunde der Prüfung vom 02.12.2026: Blitzziele und Fußverkehr kennen die Häuser der Zeilen (sie standen bis Datenversion 101 in
//  der Karte), Einzelhäuser vor der Mauer bleiben einzeln, schmale Lücken schließen sich, Vorplätze über einer schmalen Gasse stören nicht.
// ─────────────────────────────────────────────────────────────────────────────

static class ZeilenFolgenTests
{
    static readonly Lazy<string> Json = new(() => Datenpfad.OhneAktionspunkte());
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Json.Value));

    static (Simulation Sim, Stadtwirtschaft W) Stadt(string karte, string? json = null)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: json is null ? Daten.Value : Wirtschaftsdaten.AusJson(json));
        sim.Wirtschaft!.KarteSetzen(karte.StartsWith('{') ? Stadtkarte.AusJson(karte, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)) : Stadtkarte.AusDatei(Datenpfad.Karte(karte)));
        return (sim, sim.Wirtschaft);
    }

    static Konto Haus(Stadtwirtschaft w, string name, double vermoegen)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: vermoegen);
        k.Stand = 1;
        k.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(k);
        return k;
    }

    static void Ticken(Simulation sim, int minuten)
    {
        for (var i = 0; i < minuten; i++) sim.Tick();
    }

    // Die Frist ist eine Zwischenprüfung. Auch ohne offene Lücke laufen alle Folgejahre
    // bis zur ursprünglichen Belegungsprüfung weiter.
    static long? FristUndFolgejahre(Simulation sim, int dauer = 5 * Spielzeit.MinutenProTag)
    {
        var b = sim.Wirtschaft!.Bauen;
        var frist = b.Zeilenplaetze.Max(p => p.FreiBis);
        if (frist is { } letzte)
        {
            var minuten = letzte - sim.Zeit.VergangeneMinuten + 1;
            Pruefe.Wahr(minuten > 0 && minuten <= dauer, $"Ungültige Restfrist: {minuten} Minuten");
            Ticken(sim, (int)minuten);
            Pruefe.Wahr(b.Zeilenplaetze.All(p => p.FreiBis is null), "Alle Lückenfristen abgelaufen");
            dauer -= (int)minuten;
        }
        Ticken(sim, dauer);
        return frist;
    }

    /// <summary>Hauptstraße vor der Mauer (Einzelhäuser), die Stadt selbst liegt weit im Süden.</summary>
    const string VorDerMauer = """
    {
      "format": 2, "kennung": "einzeltest", "stadt": "Einzelstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, 100], [150, 100], [150, 250], [-150, 250]] } ],
      "wege": [ { "name": "Landweg", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [ { "kennung": "V", "art": "vorstadt", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] } ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, 180] } ]
    }
    """;

    /// <summary>Eine 2 m breite Gasse: Die Vorplätze (je 2 m vor der Vorderlinie) der Häuser gegenüber überdecken sich um 1 m.</summary>
    const string SchmaleGasse = """
    {
      "format": 2, "kennung": "gassentest", "stadt": "Gassenstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Enge Gasse", "klasse": "gasse", "breite": 2, "linie": [[-60, 0], [60, 0]] } ],
      "bauzonen": [
        { "kennung": "N", "art": "mauerring", "flaeche": [[-50, -30], [50, -30], [50, -2], [-50, -2]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-50, 2], [50, 2], [50, 30], [-50, 30]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Zeilenfolgen: Blitz – jedes bebaute Haus der Zeilen ist ein Ziel mit fester Kennung, freie Parzellen nicht; ein Einschlag kostet nichts und übersteht das Speichern", Blitz),
        ("Zeilenfolgen: Wege – die Häuser der Zeilen halten die Gassen von Köln begangen wie früher die Einwohnerplätze; nach Jahren und Laden dieselben Zahlen", Wege),
        ("Zeilenfolgen: Vor der Mauer bleibt ein Neubau an der Front 4 m vom Nachbarn weg; ein angeschnittenes Einzelhaus weicht ganz", Einzelhaeuser),
        ("Zeilenfolgen: Eine Lücke unter 3 m fällt nach der Frist dem angrenzenden Haus derselben Parzelle zu", SchmaleLuecke),
        ("Zeilenfolgen: Über einer 2 m breiten Gasse dürfen sich die Vorplätze zweier Fronthäuser überdecken", Vorplaetze),
        ("Zeilenfolgen: Zwei Häuser teilen sich den Rest einer Parzelle – nach dem Abriss des einen steht keine Lücke und keine Kulisse im anderen, auch nach dem Laden", GeteilterRest),
        ("Zeilenfolgen: Drei Häuser nebeneinander, abgerissen in drei Reihenfolgen – die Belegung stimmt nach jedem Abriss", DreiHaeuser),
        ("Zeilenfolgen: Vor der Mauer steht nach dem Abriss keine Kulisse näher als 4 m am stehenden Nachbarn", EinzelhausAbriss),
        ("Zeilenfolgen: Zwei schmale Lücken nebeneinander werden zusammen ein Haus; eine schmale zwischen Haus und Rest nimmt den Rest mit", SchmaleLueckenZusammen),
        ("Zeilenfolgen: Auch vor der Mauer stören sich über einem 2 m breiten Weg nur Haus und Vorplatz, nicht die Vorplätze", VorplaetzeVorDerMauer),
        ("Zeilenfolgen: Wege – der Fußverkehr der Häuser summiert sich je Karte etwa wie früher der der Einwohnerplätze; Spielstände ohne den Schlüssel rechnen wie zuvor", Hausverkehr),
        ("Zeilenfolgen: Wege – mit den ausgelieferten Daten treten die Wege in Köln, Greybox und Probestadt nach der Formel aus und verwildern", Austritt),
        ("Zeilenfolgen: Blitz – das Feuer springt nicht auf ein Haus der Zeile über, das inzwischen einem Neubau gewichen ist", SprungAufAbgerissenes),
    };

    static void Blitz()
    {
        foreach (var karte in new[] { "koeln", "greybox" })
        {
            var (sim, w) = Stadt(karte);
            Haus(w, "Haus Funke", 5_000);
            var bebaut = w.Bauen.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Frei).ToList();
            var ziele = w.Blitz.Ziele();
            var zeilen = ziele.Where(z => z.Kennung.StartsWith("zeile:", StringComparison.Ordinal)).ToList();
            Pruefe.Gleich(string.Join(",", bebaut.Select(p => $"zeile:{p.Nummer}")), string.Join(",", zeilen.Select(z => z.Kennung)), karte);
            Pruefe.Gleich(ziele.Count, ziele.Select(z => z.Kennung).Distinct().Count(), $"{karte}: Kennungen eindeutig");
            Pruefe.Wahr(zeilen.All(z => z is { Name: "ein Bürgerhaus", Besitzer: null, Stadtbau: null } && z.HalbX >= 2 && z.Hoehe is 8 or 10), $"{karte}: ohne Besitzer, 8 oder 10 m hoch");
            var mittel = ziele.Average(z => z.Boden);
            if (karte == "koeln") Pruefe.Wahr(zeilen.Sum(z => Reichsgilde.Core.Gefahren.Blitzwesen.Gewicht(z, mittel)) > 1_000, "Köln: Die Häuser der Zeilen tragen das meiste Gewicht");

            var geld = string.Join("|", w.Konten.Select(k => k.Vermoegen));
            var e = w.Blitz.Entwicklerblitz(zeilen[3].Kennung, null);
            Pruefe.Wahr(e.Erfolg, e.Meldung);
            Pruefe.Gleich(geld, string.Join("|", w.Konten.Select(k => k.Vermoegen)), $"{karte}: kein Schaden");
            var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, null, DateTime.UnixEpoch));
            Pruefe.Wahr(kopie.Wirtschaft!.Blitz.Brand(zeilen[3].Kennung) is { } f && f.Ziel.X == zeilen[3].X, $"{karte}: brennt nach dem Laden weiter");
            Pruefe.Gleich(string.Join(",", w.Blitz.Ziele().Select(z => z.Kennung)), string.Join(",", kopie.Wirtschaft.Blitz.Ziele().Select(z => z.Kennung)), $"{karte}: Ziele nach dem Laden");
        }
    }

    static (int Unter, int Alle) Gassen(Stadtwirtschaft w)
    {
        var (unter, alle) = (0, 0);
        for (var i = 0; i < w.Karte!.Wege.Count; i++)
        {
            if (w.Karte.Wege[i].Klasse != Wegklasse.Gasse) continue;
            for (var s = 0; s < w.Wegebau.StueckZahl(i); s++)
            {
                alle++;
                if (w.Wegebau.Verkehr(i, (s + 0.5) * w.Daten.Wegebau!.Stueck) < w.Wegebau.Daten!.Verkehr.Halten) unter++;
            }
        }
        return (unter, alle);
    }

    static string Fussverkehr(Stadtwirtschaft w) =>
        string.Join(",", Enumerable.Range(0, w.Karte!.Wege.Count).SelectMany(i => Enumerable.Range(0, w.Wegebau.StueckZahl(i)).Select(s => w.Wegebau.Verkehr(i, (s + 0.5) * w.Daten.Wegebau!.Stueck))));

    static void Wege()
    {
        var (_, koeln) = Stadt("koeln");
        var (unter, alle) = Gassen(koeln);
        var (ohne, _) = Gassen(Stadt("koeln", BauenTests.OhneZeilen(Json.Value)).W);
        Pruefe.Wahr(alle > 50 && unter is >= 2 and <= 7 && ohne > 20, $"Köln, Gassenstücke unter „halten“: {unter} von {alle} (vor den Häuserzeilen 7), ohne die Zeilen {ohne}");

        // Der Fußverkehr kommt aus der Belegung am Partiebeginn: Ein Neubau über der Zeile und das Laden ändern ihn nicht
        var (sim, w) = Stadt("greybox");
        var k = Haus(w, "Haus Weg", 50_000);
        var vorher = Fussverkehr(w);
        var ort = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First(o => w.Bauen.Abriss(o).Weichen.Count > 0);
        Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "gebaut");
        Pruefe.Gleich(vorher, Fussverkehr(w));
        var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, DateTime.UnixEpoch));
        Pruefe.Gleich(vorher, Fussverkehr(kopie.Wirtschaft!), "nach dem Laden");
    }

    static double SeitlicherAbstand(Rechteck a, Rechteck b) => Math.Max(0, Math.Abs(a.X - b.X) - (a.Breite + b.Breite) / 2);

    static void Einzelhaeuser()
    {
        var (_, w) = Stadt(VorDerMauer);
        var b = w.Bauen;
        Pruefe.Wahr(b.ZeilenFronten!.Abschnitte.All(a => !a.Zeile), "nur Einzelhäuser");
        var k = Haus(w, "Haus Solo", 50_000);
        var orte = b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0));
        Pruefe.Wahr(orte.Count > 3, $"Bauorte vor der Mauer: {orte.Count}");
        foreach (var o in orte)
        {
            var r = b.RechteckVon(o);
            var weichen = b.Abriss(o).Weichen.Select(p => p.Nummer).ToHashSet();
            foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Frei && !weichen.Contains(p.Nummer)))
                Pruefe.Wahr(SeitlicherAbstand(r, p.Rechteck) >= 4 - 1e-6, $"{o.Front}: {SeitlicherAbstand(r, p.Rechteck)} m zu {p.Parzelle.Kennung}");
        }
        // Auf der Karte stimmt die Stelle: Beginn oder Ende liegt bündig an einer Parzelle, nie im Abstand daneben
        foreach (var o in orte)
        {
            var p = b.ZeilenFronten.Parzellen.First(x => x.Kennung == o.Front!.Parzelle);
            Pruefe.Wahr(o.Front!.Von >= -1e-6 && o.Front.Von < p.Breite, $"{o.Front}");
            var x = b.RechteckVon(o).Punkt(0, 2).X;
            Pruefe.Wahr(b.ZeilenFronten.Parzellen.Any(q => Math.Abs(x - q.Ax) < 1e-6 || Math.Abs(x + q.Rx * 8 - q.Ax - q.Rx * q.Breite) < 1e-6), $"bündig an einer Parzelle: {x} ({o.Front}): " + string.Join(" ", b.ZeilenFronten.Parzellen.Select(q => $"{q.Ax}+{q.Breite}{(q.StartFrei ? "f" : "")}")));
        }
        var ueber = orte.First(o => b.Abriss(o).Weichen.Count > 0);
        var weg = b.Abriss(ueber).Weichen.Select(p => p.Parzelle.Kennung).ToList();
        Pruefe.Wahr(w.Ausfuehren(k, ueber).Erfolg, "gebaut");
        Pruefe.Wahr(b.Zeilenplaetze.All(p => p.Zustand == Zeilenzustand.Frei || !weg.Contains(p.Parzelle.Kennung)), "kein Rest des Einzelhauses an der Wand");
        // Der nächste Bauherr (ein anderes Haus) hält ebenso Abstand
        var n = Haus(w, "Haus Nachbar", 50_000);
        var steht = b.RechteckVon(ueber);
        Pruefe.Wahr(b.Frontorte(n, new WohnhausBauen(0, 0, 0, 0)).All(o => SeitlicherAbstand(b.RechteckVon(o), steht) >= 4 - 1e-6), "Abstand zum Haus des Spielers");
    }

    static void SchmaleLuecke()
    {
        var (sim, w) = Stadt("koeln");
        var b = w.Bauen;
        // Ein Haus, das eine Parzelle nur um 2 m anschneidet und ihr einen Rest ab 3 m lässt; dazu ein zweites Haus zum Umziehen
        var k = Haus(w, "Haus Schmal", 100_000);
        var ort = b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First(o =>
            b.ZeilenFronten!.Abschnitte.First(a => a.Parzellen.Any(p => p.Kennung == o.Front!.Parzelle)).Zeile
            && b.Ueberdeckt(b.RechteckVon(o)).Any(u => u.Platz.Zustand == Zeilenzustand.Kulisse && Math.Abs(u.Breite - 2) < 1e-6));
        var schmal = b.Ueberdeckt(b.RechteckVon(ort)).First(u => u.Platz.Zustand == Zeilenzustand.Kulisse && Math.Abs(u.Breite - 2) < 1e-6);
        var (parzelle, breite) = (schmal.Platz.Parzelle.Kennung, schmal.Platz.Breite);
        Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "erstes Haus");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        var fern = b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).Last(o => b.Ueberdeckt(b.RechteckVon(o)).All(u => u.Platz.Parzelle.Kennung != parzelle));
        Pruefe.Wahr(w.Ausfuehren(k, fern).Erfolg, "zweites Haus");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        List<Zeilenplatz> Hier() => b.Zeilenplaetze.Where(p => p.Parzelle.Kennung == parzelle).ToList();
        Pruefe.Wahr(Hier().Any(p => p.FreiBis is not null && p.Breite < 3), "schmale Lücke mit Frist");
        FristUndFolgejahre(sim);
        Pruefe.Gleich(1, Hier().Count, "ein Haus auf der Parzelle");
        Pruefe.Wahr(Hier()[0] is { Zustand: not Zeilenzustand.Frei, FreiBis: null } p1 && Math.Abs(p1.Breite - breite) < 1e-6, "so breit wie vorher");
        var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, DateTime.UnixEpoch));
        Pruefe.Gleich(string.Join("|", b.Zeilenplaetze.Select(p => $"{p.Nummer} {p.Parzelle.Kennung} {p.Von} {p.Bis} {p.Zustand}")),
                      string.Join("|", kopie.Wirtschaft!.Bauen.Zeilenplaetze.Select(p => $"{p.Nummer} {p.Parzelle.Kennung} {p.Von} {p.Bis} {p.Zustand}")), "nach dem Laden");
    }

    static void Vorplaetze()
    {
        var (_, w) = Stadt(SchmaleGasse);
        var b = w.Bauen;
        var (k1, k2) = (Haus(w, "Haus Nord", 50_000), Haus(w, "Haus Süd", 50_000));
        // der erste Ort im Norden, dem im Süden einer gegenübersteht (seit jedem vierten Füllhaus, 05.12.2026, liegt gegenüber dem allerersten eines)
        var suedOrte = b.Frontorte(k2, new WohnhausBauen(0, 0, 0, 0)).Where(o => o.Z > 0).ToList();
        var nord = b.Frontorte(k1, new WohnhausBauen(0, 0, 0, 0)).First(o => o.Z < 0 && suedOrte.Any(s => Math.Abs(s.X - o.X) < 4));
        Pruefe.Wahr(w.Ausfuehren(k1, nord).Erfolg, "Haus im Norden");
        var r = b.RechteckVon(nord);
        var sued = b.Frontorte(k2, new WohnhausBauen(0, 0, 0, 0)).FirstOrDefault(o => o.Z > 0 && Math.Abs(o.X - nord.X) < 4);
        Pruefe.Wahr(sued is not null && b.RechteckVon(sued).Ueberlappt(r), "gegenüber erlaubt, nur die Vorplätze überdecken sich");
        Pruefe.Wahr(w.Ausfuehren(k2, sued!).Erfolg, "Haus im Süden");
    }

    static string Belegung(Stadtwirtschaft w) =>
        string.Join("|", w.Bauen.Zeilenplaetze.Select(p => $"{p.Nummer} {p.Parzelle.Kennung} {p.Von} {p.Bis} {p.Zustand} {p.FreiBis}")) + " / " +
        string.Join("|", w.Bauen.Grundstuecke.Select(g => $"{g.Nummer}: " + string.Join(", ", g.Parzellen.Select(s => $"{s.Parzelle} {s.Von} {s.Bis}"))));

    /// <summary>Kein Stück der Zeilen liegt in einem Grundstück, und jede Parzelle ist lückenlos und ohne Doppelung verteilt (Plätze und Grundstücke).</summary>
    static void BelegungStimmt(Stadtwirtschaft w, string wann)
    {
        var b = w.Bauen;
        foreach (var p in b.Zeilenplaetze)
            foreach (var g in b.Grundstuecke)
                Pruefe.Wahr(!p.Rechteck.Ueberlappt(Bauwesen.RechteckVon(g)), $"{wann}: {p.Zustand} {p.Parzelle.Kennung} {p.Von}–{p.Bis} steht in Grundstück {g.Nummer}");
        var stuecke = b.Zeilenplaetze.Select(p => (p.Parzelle.Kennung, p.Von, p.Bis))
            .Concat(b.Grundstuecke.SelectMany(g => g.Parzellen.Select(s => (Kennung: s.Parzelle, s.Von, s.Bis)))).ToLookup(x => x.Kennung);
        foreach (var p in b.ZeilenFronten!.Parzellen)
        {
            var ende = 0.0;
            foreach (var (_, von, bis) in stuecke[p.Kennung].OrderBy(x => x.Von))
            {
                Pruefe.Wahr(Math.Abs(von - ende) < 1e-6, $"{wann}: {p.Kennung} geht bei {ende} nicht weiter, sondern bei {von}");
                ende = bis;
            }
            Pruefe.Wahr(Math.Abs(ende - p.Breite) < 1e-6, $"{wann}: {p.Kennung} endet bei {ende} statt {p.Breite}");
        }
    }

    /// <summary>Zwei Bauorte in Köln: A nimmt einen Rest unter 3 m mit, den es nicht überdeckt; B steht danach auf genau diesem Rest.</summary>
    static (BauBefehl A, BauBefehl B)? GeteiltesPaar(Bauwesen b, Konto k)
    {
        (BauBefehl A, BauBefehl B)? paar = null;
        var orte = b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0));
        foreach (var o in orte)
        {
            var r = b.RechteckVon(o);
            foreach (var u in b.Ueberdeckt(r))
            {
                var p = u.Platz.Parzelle;
                var ende = r.Ecken().Max(e => (e.X - p.Ax) * p.Rx + (e.Z - p.Az) * p.Rz);
                if (u.Bis - ende < 1) continue;
                var rest = new Zeilenplatz(0, p, ende, u.Bis, Zeilenzustand.Frei, null).Rechteck;
                if (orte.FirstOrDefault(x => !b.RechteckVon(x).Ueberlappt(r) && b.RechteckVon(x).Ueberlappt(rest)) is { } nachbar) paar = (o, nachbar);
            }
            if (paar is not null) break;
        }
        return paar;
    }

    /// <summary>Das Haus zieht weit weg, das alte wird abgerissen.</summary>
    static void Wegziehen(Simulation sim, Konto k, string wann)
    {
        var w = sim.Wirtschaft!;
        var zahl = w.Bauen.Grundstuecke.Count;
        var bau = w.Ausfuehren(k, w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).Last());
        Pruefe.Wahr(bau.Erfolg, $"{wann}: {bau.Meldung}");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        Pruefe.Gleich(zahl, w.Bauen.Grundstuecke.Count, $"{wann}: abgerissen");
    }

    static void DreiHaeuser()
    {
        foreach (var reihenfolge in new[] { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 0, 2 } })
        {
            var (sim, w) = Stadt("koeln");
            var b = w.Bauen;
            var k = new[] { Haus(w, "Haus Anfang", 200_000), Haus(w, "Haus Boden", 200_000), Haus(w, "Haus Christ", 200_000) };
            var (ortA, ortB) = GeteiltesPaar(b, k[0])!.Value;
            Pruefe.Wahr(w.Ausfuehren(k[0], ortA).Erfolg, "A gebaut");
            Pruefe.Wahr(w.Ausfuehren(k[1], ortB).Erfolg, "B gebaut");
            // C: der nächste Bauort neben B
            var rb = b.RechteckVon(ortB);
            var ortC = b.Frontorte(k[2], new WohnhausBauen(0, 0, 0, 0)).OrderBy(o => { var r = b.RechteckVon(o); return (r.X - rb.X) * (r.X - rb.X) + (r.Z - rb.Z) * (r.Z - rb.Z); }).First();
            Pruefe.Wahr(w.Ausfuehren(k[2], ortC).Erfolg, "C gebaut");
            Ticken(sim, Spielzeit.MinutenProTag + 300);
            foreach (var i in reihenfolge)
            {
                var wann = $"Abrisse {string.Join(" ", reihenfolge)}, Haus {i} weg";
                Wegziehen(sim, k[i], wann);
                BelegungStimmt(w, wann);
            }
            FristUndFolgejahre(sim);
            BelegungStimmt(w, $"Abrisse {string.Join(" ", reihenfolge)}, Lücken geschlossen");
        }
    }

    static void EinzelhausAbriss()
    {
        // A an der Front nimmt Einzelhäuser ganz mit (auch den Teil, den es nicht überdeckt). B steht in freier Form (sie kennt den Abstand der
        // Einzelhäuser nicht; an der Front rastet kein zweites Haus so nah ein) auf oder neben diesem Rest. Zieht A weg, entsteht dort keine Kulisse an der Wand von B.
        // Seit H12 (09.12.2026) baut niemand mehr in freier Form, wo es Zeilen gibt; B steht wie in einem Spielstand von vorher: gesetzt an einer
        // Rasterstelle, die dieselbe Karte ohne Zeilen erlaubt.
        var raster = Stadt(VorDerMauer, BauenTests.OhneZeilen(Json.Value)).W;
        var rasterorte = raster.Bauen.Bauorte(Haus(raster, "Haus Raster", 200_000), new WohnhausBauen(0, 0, 0, 0));
        var (faelle, kulissen) = (0, 0);
        for (var n = 0; n < 3; n++)
            for (var m = 0; m < 3; m++)
            {
                var (sim, w) = Stadt(VorDerMauer);
                var b = w.Bauen;
                var (k1, k2) = (Haus(w, "Haus Anfang", 200_000), Haus(w, "Haus Boden", 200_000));
                var orte = b.Frontorte(k1, new WohnhausBauen(0, 0, 0, 0));
                if (n >= orte.Count) break;
                Pruefe.Wahr(w.Ausfuehren(k1, orte[n]).Erfolg, "A gebaut");
                var reste = b.Grundstuecke[^1].Parzellen.Select(s => new Zeilenplatz(0, b.ZeilenFronten!.Parzellen.First(p => p.Kennung == s.Parzelle), s.Von, s.Bis, Zeilenzustand.Frei, null).Rechteck).ToList();
                var a = Bauwesen.RechteckVon(b.Grundstuecke[^1]);
                var nah = rasterorte.Where(o => !b.RechteckVon(o).Ueberlappt(a) && reste.Any(r => SeitlicherAbstand(r, b.RechteckVon(o)) < 4 - 1e-6)).ToList();
                if (nah.Count == 0) break;
                var fall = $"Ort {n}, Nachbar {m}";
                b.StartwohnhausSetzen(k2, b.Grundriss(nah[m * (nah.Count - 1) / 2])); // B wie aus einem alten Spielstand
                Ticken(sim, Spielzeit.MinutenProTag + 300);
                if (b.Frontorte(k1, new WohnhausBauen(0, 0, 0, 0)).Count == 0) continue; // A kann nirgends hin
                faelle++;
                var vorher = b.Zeilenplaetze.Select(p => p.Nummer).ToHashSet();
                Wegziehen(sim, k1, fall);
                FristUndFolgejahre(sim);
                BelegungStimmt(w, fall);
                foreach (var p in b.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Frei && !vorher.Contains(p.Nummer)))
                {
                    kulissen++;
                    foreach (var g in b.Grundstuecke)
                        Pruefe.Wahr(SeitlicherAbstand(p.Rechteck, Bauwesen.RechteckVon(g)) >= 4 - 1e-6,
                            $"{fall}: {p.Parzelle.Kennung} {p.Von}–{p.Bis} steht {SeitlicherAbstand(p.Rechteck, Bauwesen.RechteckVon(g))} m neben Grundstück {g.Nummer}");
                }
            }
        Pruefe.Wahr(faelle > 5, $"{faelle} Fälle, {kulissen} neue Kulissen");
    }

    static void GeteilterRest()
    {
        var (sim, w) = Stadt("koeln");
        var b = w.Bauen;
        var (k1, k2) = (Haus(w, "Haus Anfang", 200_000), Haus(w, "Haus Boden", 200_000));
        var paar = GeteiltesPaar(b, k1);
        Pruefe.Wahr(paar is not null, "zwei Bauorte, die sich einen schmalen Rest teilen");
        Pruefe.Wahr(w.Ausfuehren(k1, paar!.Value.A).Erfolg, "A gebaut");
        Pruefe.Wahr(w.Ausfuehren(k2, paar.Value.B) is { Erfolg: true }, "B gebaut");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        BelegungStimmt(w, "A und B stehen");

        // A zieht um und wird abgerissen
        var frei = b.Grundstuecke.Count;
        Pruefe.Wahr(w.Ausfuehren(k1, b.Frontorte(k1, new WohnhausBauen(0, 0, 0, 0)).Last()).Erfolg, "A zieht um");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        Pruefe.Gleich(frei, b.Grundstuecke.Count, "A ist abgerissen");
        BelegungStimmt(w, "A abgerissen");
        var (kopie, konto) = Speicherung.Laden(Speicherung.Speichern(sim, k1, DateTime.UnixEpoch));
        Pruefe.Gleich(Belegung(w), Belegung(kopie.Wirtschaft!), "nach dem Laden");

        // Nach der Frist stehen dort Kulissen, keine in B; gespielt wie geladen
        var frist = FristUndFolgejahre(sim);
        var geladen = FristUndFolgejahre(kopie);
        Pruefe.Gleich(frist, geladen, "gleiche Frist nach dem Laden");
        Pruefe.Gleich(sim.Zeit.VergangeneMinuten, kopie.Zeit.VergangeneMinuten, "gleiche Spielminute nach fünf Jahren");
        BelegungStimmt(w, "Lücken geschlossen");
        BelegungStimmt(kopie.Wirtschaft!, "Lücken geschlossen, geladen");
        Pruefe.Gleich(Belegung(w), Belegung(kopie.Wirtschaft!), "weitergespielt wie geladen");

        // Auch B weg: Der geteilte Rest gehört wieder zu seiner Parzelle
        Pruefe.Wahr(w.Ausfuehren(k2, b.Frontorte(k2, new WohnhausBauen(0, 0, 0, 0)).Last()).Erfolg, "B zieht um");
        const int bisAbriss = Spielzeit.MinutenProTag + 300;
        Ticken(sim, bisAbriss);
        Pruefe.Gleich(frei, b.Grundstuecke.Count, "B ist abgerissen");
        FristUndFolgejahre(sim, 6 * Spielzeit.MinutenProTag - bisAbriss);
        BelegungStimmt(w, "B abgerissen");
    }

    /// <summary>Das Objekt des Spielstands mit der Belegung der Zeilen.</summary>
    static JsonObject? Zeilenstand(JsonNode? n) => n switch
    {
        JsonObject o when o.Any(x => x.Key.Equals("geaendert", StringComparison.OrdinalIgnoreCase)) && o.Any(x => x.Key.Equals("plaetze", StringComparison.OrdinalIgnoreCase)) => o,
        JsonObject o => o.Select(x => Zeilenstand(x.Value)).FirstOrDefault(x => x is not null),
        JsonArray a => a.Select(Zeilenstand).FirstOrDefault(x => x is not null),
        _ => null,
    };

    static void SchmaleLueckenZusammen()
    {
        var (sim, w) = Stadt("koeln");
        var b = w.Bauen;
        var k = Haus(w, "Haus Schmal", 100_000);
        Pruefe.Wahr(w.Ausfuehren(k, b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First()).Erfolg, "ein Haus, damit der Stand Zeilen hat");
        var belegt = b.Grundstuecke.SelectMany(g => g.Parzellen).Select(x => x.Parzelle).ToHashSet();
        var vier = b.ZeilenFronten!.Parzellen.First(p => !belegt.Contains(p.Kennung) && Math.Abs(p.Breite - 4) < 1e-6).Kennung;
        var acht = b.ZeilenFronten.Parzellen.First(p => !belegt.Contains(p.Kennung) && Math.Abs(p.Breite - 8) < 1e-6).Kennung;
        // Im Spielstand beide Parzellen teilen (so schmale Stücke nebeneinander entstehen im Spiel nur selten)
        var wurzel = JsonNode.Parse(Speicherung.Speichern(sim, k, DateTime.UnixEpoch))!;
        var stand = Zeilenstand(wurzel)!;
        string Name(string n) => stand.First(x => x.Key.Equals(n, StringComparison.OrdinalIgnoreCase)).Key;
        var gross = char.IsUpper(Name("plaetze")[0]);
        string Feld(string n) => gross ? n : char.ToLowerInvariant(n[0]) + n[1..];
        var frist = w.Uhr.VergangeneMinuten + 5;
        var nummer = 100_000;
        void Stueck(string parzelle, double von, double bis, Zeilenzustand zustand, long? freiBis)
        {
            var o = new JsonObject { [Feld("Nummer")] = nummer++, [Feld("Parzelle")] = parzelle, [Feld("Von")] = von, [Feld("Bis")] = bis, [Feld("Zustand")] = zustand.ToString() };
            if (freiBis is { } f) o[Feld("FreiBis")] = f;
            stand[Name("plaetze")]!.AsArray().Add(o);
        }
        foreach (var p in new[] { vier, acht }) stand[Name("geaendert")]!.AsArray().Add(p);
        Stueck(vier, 0, 2, Zeilenzustand.Frei, null);
        Stueck(vier, 2, 4, Zeilenzustand.Frei, frist);
        Stueck(acht, 0, 4, Zeilenzustand.Kulisse, null);
        Stueck(acht, 4, 6, Zeilenzustand.Frei, frist);
        Stueck(acht, 6, 8, Zeilenzustand.Frei, null);
        var (kopie, _) = Speicherung.Laden(wurzel.ToJsonString());
        Ticken(kopie, 10);
        foreach (var (parzelle, breite) in new[] { (vier, 4.0), (acht, 8.0) })
        {
            var hier = kopie.Wirtschaft!.Bauen.Zeilenplaetze.Where(p => p.Parzelle.Kennung == parzelle).ToList();
            Pruefe.Wahr(hier is [{ Zustand: not Zeilenzustand.Frei, FreiBis: null }] && Math.Abs(hier[0].Breite - breite) < 1e-6,
                $"{parzelle}: " + string.Join(", ", hier.Select(p => $"{p.Von}–{p.Bis} {p.Zustand} {p.FreiBis}")));
        }
    }

    /// <summary>Wie <see cref="SchmaleGasse"/>, aber vor der Mauer (Einzelhäuser).</summary>
    static string SchmalerWegVorDerMauer => SchmaleGasse.Replace("gassentest", "wegtest").Replace("Gassenstadt", "Wegstadt").Replace("mauerring", "vorstadt")
        .Replace("[[-150, -150], [150, -150], [150, 150], [-150, 150]]", "[[-150, 100], [150, 100], [150, 250], [-150, 250]]").Replace("[0, -80]", "[0, 180]");

    static void VorplaetzeVorDerMauer()
    {
        var (_, w) = Stadt(SchmalerWegVorDerMauer);
        var b = w.Bauen;
        Pruefe.Wahr(b.ZeilenFronten!.Abschnitte.Count > 1 && b.ZeilenFronten.Abschnitte.All(a => !a.Zeile), "nur Einzelhäuser, auf beiden Seiten");
        var (k1, k2) = (Haus(w, "Haus Nord", 50_000), Haus(w, "Haus Süd", 50_000));
        // Zwei Stellen gegenüber, beide vorher frei, deren Vorplätze sich überdecken
        var orte = b.Frontorte(k1, new WohnhausBauen(0, 0, 0, 0));
        var (nord, sued) = orte.Where(o => o.Z < 0).SelectMany(n => orte.Where(o => o.Z > 0).Select(s => (n, s)))
            .First(x => b.RechteckVon(x.n).Ueberlappt(b.RechteckVon(x.s)));
        Pruefe.Wahr(w.Ausfuehren(k1, nord).Erfolg, "Haus im Norden");
        var r = b.RechteckVon(nord);
        var bau = w.Ausfuehren(k2, sued);
        Pruefe.Wahr(bau.Erfolg, "gegenüber erlaubt, nur die Vorplätze überdecken sich: " + bau.Meldung);
        // Auf derselben Seite bleibt der Abstand
        var n3 = Haus(w, "Haus Nachbar", 50_000);
        Pruefe.Wahr(b.Frontorte(n3, new WohnhausBauen(0, 0, 0, 0)).Where(o => o.Z < 0).All(o => SeitlicherAbstand(b.RechteckVon(o), r) >= 4 - 1e-6), "Abstand zum Nachbarn derselben Seite");
    }

    static Stadtwirtschaft Ausgeliefert(string karte) => Stadt(karte, File.ReadAllText(Datenpfad.Wirtschaft())).W;

    static void Hausverkehr()
    {
        // Einwohnerplätze der Karten bis Datenversion 101 (main 58687265), je Gewicht 1
        foreach (var (karte, frueher) in new[] { ("koeln", 69), ("greybox", 36), ("probestadt", 30), ("messstadt", 42) })
        {
            var w = Ausgeliefert(karte);
            var haeuser = w.Karte!.FrontenMit(w.Bauen.Zeilendaten!.Vorgaben()).Parzellen.Count(p => !p.StartFrei);
            var summe = haeuser * w.Daten.Wegebau!.Verkehr.ZeilenhausGewicht(w.Karte!.Kennung);
            Pruefe.Wahr(summe >= 0.8 * frueher && summe <= 1.2 * frueher, $"{karte}: {haeuser} Häuser, Summe {summe}, früher {frueher}");
        }
        // Daten ohne den Schlüssel (Spielstand mit Datenversion 103): wie ein Einwohnerplatz
        var alt = JsonNode.Parse(File.ReadAllText(Datenpfad.Wirtschaft()))!;
        var gewicht = alt["wegebau"]!["verkehr"]!["fussGewicht"]!.AsObject();
        foreach (var k in gewicht.Select(x => x.Key).Where(k => k.StartsWith("zeilenhaus")).ToList()) gewicht.Remove(k);
        Pruefe.Gleich(1.0, Wirtschaftsdaten.AusJson(alt.ToJsonString()).Wegebau!.Verkehr.ZeilenhausGewicht("greybox"));
    }

    static void Austritt()
    {
        foreach (var karte in new[] { "koeln", "greybox", "probestadt" })
        {
            var (sim, w) = Stadt(karte, File.ReadAllText(Datenpfad.Wirtschaft()));
            var wb = w.Wegebau;
            var v = wb.Daten!.Verkehr;
            List<Belagabschnitt> Alle() => Enumerable.Range(0, w.Karte!.Wege.Count).SelectMany(wb.Stuecke).ToList();
            var vorher = Alle();
            Ticken(sim, Spielzeit.MinutenProTag + 1);
            var nachher = Alle();
            var (geprueft, gestiegen) = (0, 0);
            for (var i = 0; i < vorher.Count; i++)
            {
                if (Wegbelag.IstBefestigt(vorher[i].Stufe) || nachher[i].Stufe != vorher[i].Stufe || nachher[i].Baustelle) continue;
                var soll = Math.Clamp(vorher[i].Austritt + Math.Clamp((nachher[i].Verkehr - v.Halten) / v.Voll, -v.Verwildern, v.HoechstensJeJahr), 0, 1);
                Pruefe.Ungefaehr(soll, nachher[i].Austritt, 1e-9);
                geprueft++;
                if (nachher[i].Austritt > vorher[i].Austritt) gestiegen++;
            }
            Pruefe.Wahr(geprueft > 100, $"{karte}: {geprueft} Stücke geprüft, {gestiegen} traten aus");
        }
    }

    static void SprungAufAbgerissenes()
    {
        var daten = JsonNode.Parse(Json.Value)!;
        daten["blitz"]!["sprung"]!["chanceJeStunde"] = 1;
        daten["blitz"]!["chance"] = 0;
        var (sim, w) = Stadt("koeln", daten.ToJsonString());
        sim.EntwicklerErlaubt = true;
        var b = w.Bauen;
        var k = Haus(w, "Haus Funke", 100_000);
        Ticken(sim, 300);
        // Ein Bauort, der ein Haus der Zeile ganz überdeckt, und daneben ein anderes, in das der Blitz einschlägt
        var abstand = w.Daten.Blitz!.Sprung!.Abstand;
        var ziele = w.Blitz.Ziele().Where(z => z.Kennung.StartsWith("zeile:")).ToList();
        BauBefehl? ort = null;
        Blitzziel? weicht = null, getroffen = null;
        foreach (var o in b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)))
        {
            var u = b.Ueberdeckt(b.RechteckVon(o)).Where(x => x.Platz.Zustand != Zeilenzustand.Frei).ToList();
            if (u.FirstOrDefault(x => Math.Abs(x.Breite - x.Platz.Breite) < 1e-6) is not { } ganz) continue;
            weicht = ziele.First(z => z.Kennung == $"zeile:{ganz.Platz.Nummer}");
            getroffen = ziele.FirstOrDefault(z => u.All(x => z.Kennung != $"zeile:{x.Platz.Nummer}") && z.AbstandImQuadrat(weicht) <= abstand * abstand);
            if (getroffen is null) continue;
            ort = o;
            break;
        }
        Pruefe.Wahr(ort is not null, "Bauort neben einem Haus der Zeile");
        Pruefe.Wahr(sim.Bote.SofortAusfuehren(k, new EntwicklerBlitz(getroffen!.Kennung)).Erfolg, "Einschlag");
        Pruefe.Wahr(w.Blitz.Anstehend.Any(j => j.Ziel.Kennung == weicht!.Kennung), "der Sprung ist gewürfelt");
        var bisSprung = (int)(w.Blitz.Anstehend.Max(j => j.Minute) - sim.Zeit.VergangeneMinuten) + 1; // bis alle gewürfelten Sprünge dran waren
        Pruefe.Wahr(w.Ausfuehren(k, ort!).Erfolg, "gebaut");
        Ticken(sim, bisSprung);
        Pruefe.Gleich(0, w.Blitz.Anstehend.Count);
        Pruefe.Wahr(w.Blitz.Einschlaege.All(e => e.Ziel.Kennung != weicht!.Kennung), "auf das gewichene Haus springt nichts über");
    }
}
