using System.Text;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Häuserzeilen PR 2 (Plan 3, Nutzer 21.11.2026): Bauen an der Front – Kulissen und Einwohnerhäuser weichen gegen Abriss-Geld nach Lage, Häuser
/// von Spielern und KI-Häusern nie („wer zuerst kommt, mahlt zuerst“), Lücken werden nach 2 bis 4 Jahren wieder Kulisse, alles im Spielstand.
/// </summary>
static class ZeilenBauenTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Zeilen: Am Partiebeginn steht auf jeder Parzelle eine Kulisse, nur das Bauland (30 %) ist frei; ohne Abschnitt „zeilen“ gibt es keine Plätze", Start),
        ("Zeilen: An der Front rastet das Haus bündig ein (Richtung der Straße, Vorplatz vor der Vorderlinie), auch an einer schrägen Gasse", Einrasten),
        ("Zeilen: Über Kulissen kostet Bauen Abriss-Geld – 100 je angefangene 4 m, Kern ×2, Mauerring ×1,5, Vorstadt ×1; die Bauzeit wächst um 240 Minuten, ein Rest ab 3 m bleibt Kulisse", AbrissGeld),
        ("Zeilen: Ein Einwohnerhaus kostet 200 je angefangene 4 m (mal Lage); reicht das Geld nicht, wird nicht gebaut", Einwohnerhaus),
        ("Zeilen: Wer zuerst kommt, mahlt zuerst – über ein Spieler-Wohnhaus, eine Spieler-Werkstatt und ein KI-Haus wird nie gebaut, an der Front wie in freier Form", WerZuerstKommt),
        ("Zeilen: Am Start (Startform) und auf freiem Bauland kostet Bauen kein Abriss-Geld; auch die freie Form zahlt über Kulissen", OhneAbrissGeld),
        ("Zeilen: Nach dem Umzug wird das alte Haus zur Lücke – frühestens nach 2, spätestens nach 4 Spieljahren steht dort wieder eine Kulisse", Luecke),
        ("Zeilen: Belegung, Lücken und Häuser an der Front überstehen Speichern und Laden – und laufen gleich weiter", SpeichernUndLaden),
    };

    // ── Hilfen ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Eine Stadt in einer Mauer: Hauptstraße West–Ost (z = 0) mit Kern im Norden und Mauerring im Süden, eine schräge Gasse (45°) mit Vorstadt,
    /// der Markt außerhalb der Zonen.
    /// </summary>
    const string KarteJson = """
    {
      "format": 2, "kennung": "zeilentest", "stadt": "Zeilenstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [
        { "name": "Hauptstraße", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] },
        { "name": "Schräge Gasse", "klasse": "gasse", "linie": [[-100, 80], [-40, 140]] }
      ],
      "bauzonen": [
        { "kennung": "N", "art": "kern", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-90, 4], [90, 4], [90, 42], [-90, 42]] },
        { "kennung": "D", "art": "vorstadt", "flaeche": [[-97.17, 77.17], [-37.17, 137.17], [-11.72, 111.72], [-71.72, 51.72]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static (Simulation Sim, Stadtwirtschaft W) Stadt(Wirtschaftsdaten? daten = null)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten ?? Daten.Value);
        sim.Wirtschaft!.KarteSetzen(Stadtkarte.AusJson(KarteJson, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
        return (sim, sim.Wirtschaft);
    }

    static Konto Haus(Stadtwirtschaft w, string name, double vermoegen, int stand = 1)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: vermoegen);
        k.Stand = stand;
        k.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(k);
        return k;
    }

    static void Ticken(Simulation sim, int minuten)
    {
        for (var i = 0; i < minuten; i++) sim.Tick();
    }

    /// <summary>Der Abschnitt einer Seite der Hauptstraße (Nord = Kern, Süd = Mauerring) bzw. der schrägen Gasse (Vorstadt).</summary>
    static Frontabschnitt Seite(Bauwesen b, Lage lage) =>
        b.ZeilenFronten!.Abschnitte.First(a => a.Weg == (lage == Lage.Vorstadt ? "Schräge Gasse" : "Hauptstraße") && a.Parzellen.All(p => p.Lage == lage));

    /// <summary>
    /// Die erste Stelle eines Abschnitts, ab der <paramref name="breite"/> Meter nur Kulissen stehen (beginnend an einer Parzelle) – die Parzelle
    /// und die Parzellen, die das Haus berührt.
    /// </summary>
    static (Parzelle Start, List<Parzelle> Beruehrt) Kulissenreihe(Bauwesen b, Frontabschnitt a, double breite, bool genau = false)
    {
        // ohne die Füllhäuser (05.12.2026): auf ihnen wird nicht gebaut
        var kulisse = b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite == p.Parzelle.Breite && !b.IstFuellhaus(p)).Select(p => p.Parzelle.Kennung).ToHashSet();
        for (var i = 0; i < a.Parzellen.Count; i++)
        {
            var summe = 0.0;
            var beruehrt = new List<Parzelle>();
            for (var j = i; j < a.Parzellen.Count && summe < breite; j++)
            {
                if (!kulisse.Contains(a.Parzellen[j].Kennung)) break;
                beruehrt.Add(a.Parzellen[j]);
                summe += a.Parzellen[j].Breite;
            }
            if (genau ? Math.Abs(summe - breite) < 1e-6 : summe >= breite) return (a.Parzellen[i], beruehrt);
        }
        throw new InvalidOperationException("Keine Reihe von Kulissen gefunden.");
    }

    /// <summary>Erwartetes Abriss-Geld: überdeckte Meter (ein Rest unter 3 m fällt dem Haus zu), je angefangene 4 m Grundwert × Faktor.</summary>
    static double Erwartet(List<Parzelle> beruehrt, double breite, double grund, double faktor)
    {
        var summe = beruehrt.Sum(p => p.Breite);
        var rest = summe - breite;
        var meter = rest < 3 ? summe : breite;
        return Math.Ceiling(meter / 4 - 1e-9) * grund * faktor;
    }

    static string Ex(double d) => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    static string Fingerabdruck(Bauwesen b)
    {
        var s = new StringBuilder();
        foreach (var p in b.Zeilenplaetze)
            s.Append(p.Nummer).Append('|').Append(p.Parzelle.Kennung).Append('|').Append(Ex(p.Von)).Append('|').Append(Ex(p.Bis))
                .Append('|').Append(p.Zustand).Append('|').Append(p.FreiBis).Append('\n');
        foreach (var g in b.Grundstuecke)
        {
            s.Append('#').Append(g.Nummer).Append(' ').Append(g.Front is { } r ? $"{Ex(r.Ax)} {Ex(r.Az)} {Ex(r.DrehungGrad)}" : "frei");
            foreach (var p in g.Parzellen) s.Append(' ').Append(p.Parzelle).Append(':').Append(Ex(p.Von)).Append('-').Append(Ex(p.Bis));
            s.Append('\n');
        }
        return s.ToString();
    }

    static void Nahe(double erwartet, double wert, string was) =>
        Pruefe.Wahr(Math.Abs(erwartet - wert) < 1e-6, $"{was}: erwartet {erwartet}, war {wert}");

    /// <summary>
    /// Fester Ablauf für den Gleichheitstest: Wohnhaus an der Front über Kulissen, Umzug an die Südseite, die alten Stücke werden Lücken, fünf
    /// Jahre weiter (wieder Kulissen) – der Fingerabdruck aller Plätze und Grundstücke (Zahlen bitgenau).
    /// </summary>
    public static string Ablauf()
    {
        var (sim, w) = Stadt();
        var b = w.Bauen;
        var k = Haus(w, "Haus Gleich", 10_000);
        var (start, _) = Kulissenreihe(b, Seite(b, Lage.Kern), 8);
        var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        Pruefe.Wahr(w.Ausfuehren(k, befehl).Erfolg, "erstes Haus");
        // an einer Kulisse der schrägen Gasse, nicht an einem Füllhaus (seit jedem vierten Haus, 05.12.2026, stand bei (−60, 110) eines)
        var (gs, _) = Kulissenreihe(b, Seite(b, Lage.Vorstadt), 8);
        var schraeg = b.AnDieFront(new WohnhausBauen(0, gs.X, gs.Z, 0))!;
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        Pruefe.Wahr(w.Ausfuehren(k, schraeg).Erfolg, "zweites Haus an der schrägen Gasse");
        Ticken(sim, Spielzeit.MinutenProTag + 300);
        var zwischen = Fingerabdruck(b);
        Ticken(sim, 5 * Spielzeit.MinutenProTag);
        return zwischen + "--\n" + Fingerabdruck(b);
    }

    // ── Tests ────────────────────────────────────────────────────────────────

    static void Start()
    {
        var (_, w) = Stadt();
        var b = w.Bauen;
        Pruefe.Wahr(b.ZeilenAktiv, "Zeilen an");
        var fronten = b.ZeilenFronten!;
        Pruefe.Gleich(fronten.Parzellen.Count, b.Zeilenplaetze.Count, "ein Platz je Parzelle");
        foreach (var p in b.Zeilenplaetze)
        {
            Pruefe.Gleich(p.Parzelle.StartFrei ? Zeilenzustand.Frei : Zeilenzustand.Kulisse, p.Zustand, p.Parzelle.Kennung);
            Pruefe.Gleich((0.0, p.Parzelle.Breite, (long?)null), (p.Von, p.Bis, p.FreiBis));
        }
        Pruefe.Wahr(b.Zeilenplaetze.Any(p => p.Zustand == Zeilenzustand.Frei) && b.Zeilenplaetze.Any(p => p.Zustand == Zeilenzustand.Kulisse), "beides da");
        Pruefe.Wahr(fronten.Abschnitte.Any(a => a.Weg == "Schräge Gasse"), "auch an der schrägen Gasse");

        var (_, ohne) = Stadt(Wirtschaftsdaten.AusJson(BauenTests.OhneZeilen(Datenpfad.OhneAktionspunkte())));
        Pruefe.Wahr(!ohne.Bauen.ZeilenAktiv && ohne.Bauen.Zeilenplaetze.Count == 0 && ohne.Bauen.ZeilenFronten is null, "ohne Abschnitt keine Zeilen");
        Pruefe.Gleich(null, ohne.Bauen.AnDieFront(new WohnhausBauen(0, 0, 3, 0)), "ohne Zeilen rastet nichts an der Front ein");
    }

    static void Einrasten()
    {
        var (_, w) = Stadt();
        var b = w.Bauen;
        var raster = b.Daten!.Raster;
        // Maus 5 m nördlich der Hauptstraße bei x = 1: Das Haus rastet an der Nordseite ein, an einer Grenze der Zeile
        var befehl = b.AnDieFront(new WohnhausBauen(0, 1, -5, 0))!;
        Pruefe.Wahr(befehl.Front is not null, "an der Front");
        var p = b.ZeilenFronten!.Parzellen.First(x => x.Kennung == befehl.Front!.Parzelle);
        Pruefe.Gleich(Lage.Kern, p.Lage);
        var r = b.FrontRechteck(befehl)!.Value;
        Nahe(p.DrehungGrad, r.DrehungGrad, "Drehung wie die Parzelle");
        Nahe(8, r.Breite, "Breite des Fachwerkhauses");
        Nahe(10, r.Tiefe, "Tiefe samt Vorplatz");
        // bündig: die Vorderlinie der Parzelle liegt ein Rasterfeld hinter der Vorderkante (dem Vorplatz)
        var (fx, fz) = r.Punkt(0, raster);
        Nahe(0, (fx - p.Ax) * p.Tx + (fz - p.Az) * p.Tz, "Fassade auf der Vorderlinie");
        Nahe(befehl.Front!.Von, (fx - p.Ax) * p.Rx + (fz - p.Az) * p.Rz, "Anfang in der Parzelle");
        // die Stelle ist eine Grenze der Zeile: Anfang oder Ende einer Parzelle
        var abschnitt = b.ZeilenFronten.Abschnitte.First(a => a.Kennung == p.Front);
        double Anfang(Parzelle q) => abschnitt.Parzellen.TakeWhile(x => x != q).Sum(x => x.Breite);
        var grenzen = b.Zeilenplaetze.Where(x => x.Parzelle.Front == p.Front).SelectMany(x => new[] { Anfang(x.Parzelle) + x.Von, Anfang(x.Parzelle) + x.Bis }).ToList();
        var s = Anfang(p) + befehl.Front.Von;
        Pruefe.Wahr(grenzen.Any(g => Math.Abs(g - s) < 1e-6 || Math.Abs(g - s - 8) < 1e-6), "bündig: Anfang oder Ende an einer Grenze der Zeile");
        Nahe(r.X, befehl.X, "X ist die Mitte");
        Pruefe.Gleich(r.Umschliessend().Drehung, befehl.Drehung);
        Pruefe.Gleich(null, b.PlatzVerboten(befehl), "an der Front darf gebaut werden");
        Nahe(r.Flaeche.X, b.Flaeche(befehl).X, "Fläche wie das Rechteck");

        // schräge Gasse (45°): das Haus steht schräg, in Richtung der Gasse
        // an einer Kulisse der schrägen Gasse, nicht an einem Füllhaus (seit jedem vierten Haus, 05.12.2026, stand bei (−60, 110) eines)
        var (gs, _) = Kulissenreihe(b, Seite(b, Lage.Vorstadt), 8);
        var schraeg = b.AnDieFront(new WohnhausBauen(0, gs.X, gs.Z, 0))!;
        var ps = b.ZeilenFronten.Parzellen.First(x => x.Kennung == schraeg.Front!.Parzelle);
        var rs = b.FrontRechteck(schraeg)!.Value;
        Pruefe.Gleich("Schräge Gasse", b.ZeilenFronten.Abschnitte.First(a => a.Kennung == ps.Front).Weg);
        Nahe(ps.DrehungGrad, rs.DrehungGrad, "schräg wie die Gasse");
        Pruefe.Wahr(Math.Abs(rs.DrehungGrad % 90) > 10, $"wirklich schräg: {rs.DrehungGrad}°");
        Pruefe.Gleich(null, b.PlatzVerboten(schraeg), "an der schrägen Gasse darf gebaut werden");

        // weit weg von jeder Front: nichts
        Pruefe.Gleich(null, b.AnDieFront(new WohnhausBauen(0, 120, -120, 0)));
        // eine Werkstatt braucht eine Karrenstraße – an der Gasse nicht
        var (gw, _) = Kulissenreihe(b, Seite(b, Lage.Vorstadt), 16); // an Kulissen, nicht an Füllhäusern
        var werkstatt = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) { Front = new Frontstelle(gw.Kennung, 0) };
        Pruefe.Wahr(b.PlatzVerboten(werkstatt)?.Contains("Karrenstraße") == true, $"Werkstatt nicht an der Gasse: {b.PlatzVerboten(werkstatt)}");
    }

    static void AbrissGeld()
    {
        foreach (var (lage, faktor) in new[] { (Lage.Kern, 2.0), (Lage.Mauerring, 1.5), (Lage.Vorstadt, 1.0) })
        {
            var (sim, w) = Stadt();
            var b = w.Bauen;
            var k = Haus(w, "Haus Ziegel", 10_000);
            var (start, beruehrt) = Kulissenreihe(b, Seite(b, lage), 8);
            var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
            var v = b.Vorschau(k, befehl);
            Pruefe.Gleich(null, v.Verboten);
            var erwartet = Erwartet(beruehrt, 8, 100, faktor);
            Pruefe.Gleich(erwartet, v.Abriss, $"{lage}: Abriss-Geld");
            Pruefe.Gleich(erwartet, v.Kosten, $"{lage}: Fachwerkhaus kostet nichts, nur den Abriss");
            Pruefe.Gleich(Spielzeit.MinutenProTag + 240, v.BauzeitMinuten, "Bauzeit samt Abriss");
            Pruefe.Gleich(beruehrt.Count, v.Weichen.Count, "die berührten Kulissen weichen");
            Pruefe.Wahr(v.Front is not null, "Fläche an der Front");

            var e = w.Ausfuehren(k, befehl);
            Pruefe.Wahr(e.Erfolg, e.Meldung);
            Pruefe.Gleich(10_000 - erwartet, k.Vermoegen);
            var g = b.Umzug(k)!;
            Pruefe.Wahr(g.Front is not null, "das Grundstück steht schräg an der Front");
            Pruefe.Gleich(lage, g.Lage);
            var ueberdeckt = g.Parzellen.Sum(p => p.Breite);
            Pruefe.Wahr(ueberdeckt >= 8 - 1e-6 && ueberdeckt < 11, $"überdeckt 8 m (samt Rest unter 3 m), war {ueberdeckt}");
            foreach (var p in beruehrt.Take(beruehrt.Count - 1))
                Pruefe.Wahr(b.Zeilenplaetze.All(x => x.Parzelle.Kennung != p.Kennung), $"{p.Kennung} ist weg");
            // ein Rest der letzten Parzelle ab 3 m bleibt als schmalere Kulisse stehen
            var letzte = beruehrt[^1];
            var rest = beruehrt.Sum(p => p.Breite) - 8;
            var reste = b.Zeilenplaetze.Where(x => x.Parzelle.Kennung == letzte.Kennung).ToList();
            if (rest >= 3) Pruefe.Wahr(reste.Count == 1 && reste[0].Zustand == Zeilenzustand.Kulisse && Math.Abs(reste[0].Breite - rest) < 1e-6, "Rest bleibt Kulisse");
            else Pruefe.Gleich(0, reste.Count, "schmaler Rest fällt dem Haus zu");
            Pruefe.Wahr(b.PlatzVerboten(befehl)!.Contains("Hier steht schon"), "dort steht jetzt die Baustelle");
            Ticken(sim, Spielzeit.MinutenProTag + 240 + 1);
            Pruefe.Gleich(g, b.Wohnhaus(k), "eingezogen nach Bauzeit und Abriss");
        }
    }

    static void Einwohnerhaus()
    {
        foreach (var (lage, faktor) in new[] { (Lage.Kern, 2.0), (Lage.Mauerring, 1.5), (Lage.Vorstadt, 1.0) }) EinwohnerhausIn(lage, faktor);
    }

    static void EinwohnerhausIn(Lage lage, double faktor)
    {
        var (_, w) = Stadt();
        var b = w.Bauen;
        var (start, beruehrt) = Kulissenreihe(b, Seite(b, lage), 8);
        foreach (var p in beruehrt)
            Pruefe.Wahr(b.EinwohnerhausSetzen(b.Zeilenplaetze.First(x => x.Parzelle.Kennung == p.Kennung).Nummer, true), "Einwohnerhaus setzen");
        var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        var erwartet = Erwartet(beruehrt, 8, 200, faktor);
        var arm = Haus(w, "Haus Arm", erwartet - 1);
        var meldung = b.BauVerboten(arm, befehl);
        Pruefe.Wahr(meldung is not null && meldung.Contains("es fehlen 1"), meldung ?? "erlaubt?");
        // Das Wohnhaus der Stufe 0 kostet selbst nichts: Die Meldung nennt nur den Abriss, keine Summe mit einem Bau für 0 (08.12.2026)
        Pruefe.Wahr(meldung!.Contains($"Der Abriss kostet {Zahlenformat.Ganz(erwartet)} ") && !meldung.Contains("zusammen") && !meldung.Contains("Der Bau"), meldung);
        Pruefe.Wahr(!w.Ausfuehren(arm, befehl).Erfolg, "abgelehnt");
        Pruefe.Wahr(b.Bauorte(arm, befehl).All(o => b.Abriss(o).Geld <= arm.Vermoegen), "Bauorte nur, wo das Geld reicht");
        var reich = Haus(w, "Haus Reich", erwartet);
        var weicht = new List<int>();
        b.EinwohnerhausWeicht += p => weicht.Add(p.Nummer);
        Pruefe.Gleich(erwartet, b.Vorschau(reich, befehl).Abriss);
        Pruefe.Wahr(w.Ausfuehren(reich, befehl).Erfolg, "mit genug Geld gebaut");
        Pruefe.Gleich(0.0, reich.Vermoegen);
        Pruefe.Wahr(weicht.Count >= beruehrt.Count - 1, $"die Haushalte weichen ({weicht.Count})");
    }

    static void WerZuerstKommt()
    {
        var (_, w) = Stadt();
        var b = w.Bauen;
        var spieler = Haus(w, "Haus Spieler", 50_000);
        var anderer = Haus(w, "Haus Neid", 50_000);
        var ki = Haus(w, "Haus Rivale", 50_000);
        var nord = Seite(b, Lage.Kern);

        // Spieler-Wohnhaus
        var (start, _) = Kulissenreihe(b, nord, 8);
        var wohnhaus = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        Pruefe.Wahr(w.Ausfuehren(spieler, wohnhaus).Erfolg, "Spieler baut");
        Pruefe.Wahr(b.BauVerboten(anderer, wohnhaus)!.Contains("Hier steht schon"), "über das Spieler-Wohnhaus nicht");
        var fl = b.Umzug(spieler)!;
        Pruefe.Wahr(b.BauVerboten(anderer, new WohnhausBauen(0, fl.Grundriss.X, fl.Grundriss.Z, fl.Grundriss.Drehung))?.Contains("Hier steht schon") == true
                    || b.PlatzVerboten(new WohnhausBauen(0, fl.Grundriss.X, fl.Grundriss.Z, fl.Grundriss.Drehung)) is not null, "auch nicht in freier Form");
        Pruefe.Gleich(0, b.Frontorte(anderer, wohnhaus).Count(o => b.RechteckVon(o).Ueberlappt(fl.Front!.Value)), "kein Frontort über dem Spielerhaus");

        // Spieler-Werkstatt (Karrenstraße: Hauptstraße, Südseite)
        var (wstart, _) = Kulissenreihe(b, Seite(b, Lage.Mauerring), 16);
        var werkstatt = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) { Front = new Frontstelle(wstart.Kennung, 0) };
        var ew = w.Ausfuehren(spieler, werkstatt);
        Pruefe.Wahr(ew.Erfolg, ew.Meldung);
        Pruefe.Wahr(b.BauVerboten(anderer, werkstatt with { Art = Betriebsart.Giesserei })!.Contains("Hier steht schon"), "über die Spieler-Werkstatt nicht");
        Pruefe.Wahr(b.BauVerboten(anderer, wohnhaus with { Front = werkstatt.Front })!.Contains("Hier steht schon"), "auch kein Wohnhaus darüber");

        // KI-Haus
        var (kstart, _) = Kulissenreihe(b, nord, 16); // 16 m: dahinter noch eine Kulisse (kein Füllhaus) zum seitlichen Anstoßen
        var kiHaus = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(kstart.Kennung, 0) };
        var eki = w.Ausfuehren(ki, kiHaus);
        Pruefe.Wahr(eki.Erfolg, eki.Meldung);
        w.KiAnmelden(ki, new KiProfil(MaxBetriebe: 1)); // jetzt ein KI-Haus (angemeldet erst nach dem Bau: die KI plant sonst selbst einen Ausbau)
        Pruefe.Wahr(w.Rivalen.Any(r => r.Konto == ki), "KI-Haus");
        Pruefe.Wahr(b.BauVerboten(anderer, kiHaus)!.Contains("Hier steht schon"), "über das KI-Haus nicht");
        Pruefe.Wahr(b.BauVerboten(spieler, kiHaus) is not null, "auch der Spieler nicht");
        // seitlich anstoßen geht: direkt hinter dem KI-Haus
        var g = b.Umzug(ki)!;
        var nachbar = b.Frontorte(anderer, kiHaus).FirstOrDefault(o => Math.Abs(b.RechteckVon(o).Punkt(0, 0).X - g.Front!.Value.Punkt(8, 0).X) < 1e-6
                                                                     && Math.Abs(b.RechteckVon(o).Punkt(0, 0).Z - g.Front.Value.Punkt(8, 0).Z) < 1e-6);
        Pruefe.Wahr(nachbar is not null, "ein Haus darf seitlich anstoßen");
    }

    static void OhneAbrissGeld()
    {
        var (_, w) = Stadt();
        var b = w.Bauen;
        // Startform: kostenlos, auch über Kulissen
        var k = Haus(w, "Haus Start", 1_000);
        var (start, beruehrt) = Kulissenreihe(b, Seite(b, Lage.Kern), 8);
        var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        b.StartwahlEroeffnen(k, Betriebsart.Giesserei);
        var v = b.Vorschau(k, befehl);
        Pruefe.Gleich((0.0, 0.0, 0), (v.Kosten, v.Abriss, v.BauzeitMinuten), "Startform kostenlos und sofort");
        Pruefe.Wahr(w.Ausfuehren(k, befehl).Erfolg, "Startform");
        Pruefe.Gleich(1_000.0, k.Vermoegen);
        Pruefe.Wahr(b.Wohnhaus(k)!.Front is not null, "steht an der Front");
        Pruefe.Wahr(b.Zeilenplaetze.All(x => x.Parzelle.Kennung != start.Kennung), "die Kulisse ist weg");

        // freies Bauland: kein Abriss-Geld (eine Lücke vom Start ist mindestens 8 m breit, über eine oder mehrere freie Parzellen)
        var zweiter = Haus(w, "Haus Frei", 0);
        var frei = b.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Frei && p.Parzelle.Lage == Lage.Kern)
            .Select(p => new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(p.Parzelle.Kennung, p.Von) })
            .First(f => b.PlatzVerboten(f) is null && b.Abriss(f).Weichen.Count == 0);
        var vf = b.Vorschau(zweiter, frei);
        Pruefe.Gleich((0.0, 0.0, null as string), (vf.Kosten, vf.Abriss, vf.Verboten), "Bauland kostet nichts");
        Pruefe.Gleich(Spielzeit.MinutenProTag, vf.BauzeitMinuten, "ohne Abriss keine Abrisszeit");

        // freie Form (Raster, Viertel) über Kulissen zahlt dasselbe Abriss-Geld: Fachwerkhaus 8 × 10, Eingang nach Süden zur Hauptstraße
        // (bis 05.12.2026 fest 6 m in die erste Reihe von 12 m Kulissen; seit den Füllhäusern gibt es die nicht mehr – die erste Rasterstelle an der Nordseite,
        // an der das Haus nur gewöhnliche Kulissen überdeckt)
        var reich = Haus(w, "Haus Form", 10_000);
        var nord = Seite(b, Lage.Kern);
        var freieForm = Enumerable.Range(0, 200).Select(i => new WohnhausBauen(0, 2 * Math.Round(nord.Parzellen[0].Ax / 2) + 2 * (i - 100), -9, 0))
            .First(f => b.Vorschau(reich, f) is { Verboten: null, Abriss: > 0 });
        var vff = b.Vorschau(reich, freieForm);
        Pruefe.Gleich(null, vff.Verboten, "freie Form an der Hauptstraße");
        Pruefe.Wahr(vff.Abriss > 0 && vff.Weichen.Count > 0 && vff.Front is null, "freie Form über Kulissen zahlt");
        Pruefe.Gleich(vff.Abriss, vff.Kosten);
        Pruefe.Wahr(w.Ausfuehren(reich, freieForm).Erfolg, "gebaut");
        Pruefe.Gleich(10_000 - vff.Abriss, reich.Vermoegen);
        Pruefe.Wahr(b.Umzug(reich)!.Parzellen.Count > 0 && b.Umzug(reich)!.Front is null, "steht achsparallel auf Stücken der Zeile");
    }

    static void Luecke()
    {
        var (sim, w) = Stadt();
        var b = w.Bauen;
        var k = Haus(w, "Haus Umzug", 10_000);
        // genau 8 m ganzer Parzellen: ein angeschnittenes Stück unter der Mindestbreite bliebe nach der Frist frei (seit jedem vierten Füllhaus,
        // 05.12.2026, wäre die erste Reihe eine solche)
        var (start, _) = Kulissenreihe(b, Seite(b, Lage.Kern), 8, genau: true);
        var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        b.StartwohnhausSetzen(k, b.Grundriss(befehl), b.FrontRechteck(befehl), Lage.Kern);
        var alt = b.Wohnhaus(k)!;
        var stuecke = alt.Parzellen.ToList();
        Pruefe.Wahr(stuecke.Count > 0, "das alte Haus steht auf Stücken der Zeile");

        // neues Haus an der Südseite, Umzug nach einem Jahr und 240 Minuten
        var (s2, _) = Kulissenreihe(b, Seite(b, Lage.Mauerring), 8);
        Pruefe.Wahr(w.Ausfuehren(k, befehl with { Front = new Frontstelle(s2.Kennung, 0) }).Erfolg, "neues Haus");
        Ticken(sim, Spielzeit.MinutenProTag + 240 + 1);
        Pruefe.Wahr(b.Grundstuecke.All(g => g != alt), "das alte Haus ist abgerissen");
        var jetzt = sim.Zeit.VergangeneMinuten;
        var luecken = b.Zeilenplaetze.Where(p => p.FreiBis is not null).ToList();
        Pruefe.Wahr(luecken.Count >= 1, "Lücken entstanden");
        Pruefe.Wahr(Math.Abs(luecken.Sum(l => l.Breite) - stuecke.Sum(s => s.Breite)) < 1e-6, "die Lücken sind genau die Stücke des alten Hauses");
        foreach (var l in luecken)
        {
            Pruefe.Gleich(Zeilenzustand.Frei, l.Zustand);
            var jahre = (l.FreiBis!.Value - jetzt) / (double)Spielzeit.MinutenProTag;
            Pruefe.Wahr(jahre >= 2 - 0.01 && jahre <= 4 + 0.01, $"Frist 2 bis 4 Jahre, war {jahre}");
        }
        var spaetestens = luecken.Max(l => l.FreiBis!.Value);
        var erste = luecken.Min(l => l.FreiBis!.Value);
        Ticken(sim, (int)(erste - sim.Zeit.VergangeneMinuten) - 1);
        Pruefe.Wahr(luecken.All(l => l.Zustand == Zeilenzustand.Frei), "vor der Frist noch frei");
        Ticken(sim, (int)(spaetestens - sim.Zeit.VergangeneMinuten) + 1);
        Pruefe.Wahr(luecken.All(l => l.Zustand == Zeilenzustand.Kulisse && l.FreiBis is null), $"nach der Frist wieder Kulisse: {string.Join(", ", luecken.Select(l => $"{l.Parzelle.Kennung} {l.Zustand} {l.FreiBis}"))}");
        // das Bauland vom Start bleibt frei
        Pruefe.Wahr(b.Zeilenplaetze.Where(p => p.Parzelle.StartFrei && p.Von == 0 && p.Bis == p.Parzelle.Breite).All(p => p.Zustand == Zeilenzustand.Frei), "Bauland bleibt frei");
    }

    static void SpeichernUndLaden()
    {
        var (sim, w) = Stadt();
        var b = w.Bauen;
        var k = Haus(w, "Haus Truhe", 10_000);
        var (start, _) = Kulissenreihe(b, Seite(b, Lage.Kern), 8);
        var befehl = new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(start.Kennung, 0) };
        b.StartwohnhausSetzen(k, b.Grundriss(befehl), b.FrontRechteck(befehl), Lage.Kern);
        var (s2, _) = Kulissenreihe(b, Seite(b, Lage.Mauerring), 8);
        Pruefe.Wahr(w.Ausfuehren(k, befehl with { Front = new Frontstelle(s2.Kennung, 0) }).Erfolg, "neues Haus");
        var e = b.Zeilenplaetze.First(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite >= 4);
        Pruefe.Wahr(b.EinwohnerhausSetzen(e.Nummer, true), "ein Einwohnerhaus");
        Ticken(sim, Spielzeit.MinutenProTag + 300); // Umzug: das alte Haus wird Lücke
        Pruefe.Wahr(b.Zeilenplaetze.Any(p => p.FreiBis is not null), "eine Lücke läuft");

        var json = Speicherung.Speichern(sim, k, DateTime.UnixEpoch);
        var (kopie, _) = Speicherung.Laden(json);
        var bk = kopie.Wirtschaft!.Bauen;
        Pruefe.Gleich(Fingerabdruck(b), Fingerabdruck(bk), "gleich nach dem Laden");
        Pruefe.Gleich(json, Speicherung.Speichern(kopie, kopie.Wirtschaft.Konten.First(x => x.Inhaber == "Haus Truhe"), DateTime.UnixEpoch), "gleich gespeichert");
        Ticken(sim, 5 * Spielzeit.MinutenProTag);
        Ticken(kopie, 5 * Spielzeit.MinutenProTag);
        Pruefe.Gleich(Fingerabdruck(b), Fingerabdruck(bk), "gleich nach fünf Jahren (Lücken wieder Kulisse)");
        Pruefe.Wahr(bk.Zeilenplaetze.All(p => p.FreiBis is null), "alle Lücken wieder Kulisse");
        // nur geänderte Parzellen stehen im Spielstand
        var stand = System.Text.Json.Nodes.JsonNode.Parse(json)!["Wirtschaft"]!["Bauen"]!["Zeilen"]!;
        Pruefe.Wahr(stand["Plaetze"]!.AsArray().Count < b.Zeilenplaetze.Count, "nur die Änderungen");
    }
}
