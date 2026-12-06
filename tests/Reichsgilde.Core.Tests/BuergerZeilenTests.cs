using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Häuserzeilen PR 3 (Plan 3 vom 21.11.2026): Einwohner und KI an den Zeilen – Hausplätze aus der Frontlänge, jedes Haus der Einwohner auf einem
/// Platz (große nahe am Markt), Umzug, wenn ein Einwohnerhaus einem Neubau weicht, und die KI baut an der Front.
/// </summary>
static class BuergerZeilenTests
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

    /// <summary>Ein reiches Haus, das Gießereien bauen darf.</summary>
    static Konto Bauherr(Stadtwirtschaft w)
    {
        var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 100_000);
        k.Stand = 3;
        k.BerufLernen("Schmied");
        return k;
    }

    static double Markt(Stadtwirtschaft w, Zeilenplatz p) => w.Karte!.MarktAbstandQuadrat(p.Flaeche.X, p.Flaeche.Z);

    /// <summary>Jedes Haus mit Platz steht auf einem eigenen Einwohnerhaus, und jedes Einwohnerhaus gehört genau einem Haus.</summary>
    static void Stimmig(Stadtwirtschaft w, string wo)
    {
        var ew = w.Einwohnerschaft;
        var mitPlatz = ew.Wohnhaeuser.Where(h => h.Platz > 0).ToList();
        Pruefe.Gleich(mitPlatz.Count, mitPlatz.Select(h => h.Platz).Distinct().Count(), $"{wo}: jeder Platz nur einmal");
        foreach (var h in mitPlatz)
            Pruefe.Gleich(Zeilenzustand.Einwohnerhaus, w.Bauen.Zeilenplatz(h.Platz)?.Zustand, $"{wo}: Haus {h.Nummer} auf Platz {h.Platz}");
        var einwohnerhaeuser = w.Bauen.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Einwohnerhaus).ToList();
        Pruefe.Gleich(mitPlatz.Count, einwohnerhaeuser.Count, $"{wo}: so viele Einwohnerhäuser wie Häuser mit Platz");
        foreach (var p in einwohnerhaeuser)
            Pruefe.Gleich(p.Nummer, ew.HausAufPlatz(p.Nummer)?.Platz, $"{wo}: Platz {p.Nummer} hat sein Haus");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bürger an den Zeilen: Hausplätze aus der Frontlänge – in Köln jeder bebaute Platz ab 4 m ein Einwohnerhaus mit einem Haushalt von jeHausplatz ± 1", () =>
        {
            var (_, w) = Partie("koeln");
            var ew = w.Einwohnerschaft;
            Pruefe.Wahr(w.Bauen.ZeilenAktiv, "Köln hat Häuserzeilen");
            Pruefe.Wahr(ew.Hausplaetze > 100, $"Köln: {ew.Hausplaetze} Hausplätze aus der Frontlänge");
            Pruefe.Gleich(ew.Zeilenhausplaetze, ew.Hausplaetze);
            Pruefe.Gleich(ew.Hausplaetze, ew.Wohnhaeuser.Count, "ein Haus je Hausplatz");
            Pruefe.Wahr(ew.Wohnhaeuser.All(h => h.Platz > 0), "jedes Haus hat seinen Platz");
            Pruefe.Gleich(0, w.Bauen.Zeilenplaetze.Count(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite >= 4 - 1e-6 && !w.Bauen.IstFuellhaus(p)), "keine bewohnbare Kulisse übrig (Füllhäuser sind nicht bewohnbar)");
            Stimmig(w, "Köln");
            foreach (var h in ew.Wohnhaeuser.Where(h => h.Art == Hausart.Wohnhaus))
            {
                var n = ew.Bewohner(h.Nummer).Count(e => e.Herkunft == Herkunft.Stadt);
                Pruefe.Wahr(Math.Abs(n - ew.Daten.JeHausplatz) <= 1, $"Haus {h.Nummer} mit {n} Bewohnern");
            }
        }),

        ("Bürger an den Zeilen: Ratsherren- und Bürgerhäuser stehen am nächsten zum Markt (keine Schmalhäuser)", () =>
        {
            var (_, w) = Partie("koeln");
            var ew = w.Einwohnerschaft;
            var gross = ew.Wohnhaeuser.Where(h => h.Art != Hausart.Wohnhaus).Select(h => w.Bauen.Zeilenplatz(h.Platz)!).ToList();
            var einfach = ew.Wohnhaeuser.Where(h => h.Art == Hausart.Wohnhaus).Select(h => w.Bauen.Zeilenplatz(h.Platz)!).ToList();
            Pruefe.Wahr(gross.Count > 0 && einfach.Count > 0, "beide Arten");
            Pruefe.Wahr(gross.All(p => p.Breite >= 6 - 1e-6), "große Häuser ab 6 m");
            var weitestesGrosses = gross.Max(p => Markt(w, p));
            var breiteEinfache = einfach.Where(p => p.Breite >= 6 - 1e-6).ToList();
            Pruefe.Wahr(breiteEinfache.All(p => Markt(w, p) >= weitestesGrosses - 1e-6), "kein breiter Platz eines einfachen Hauses liegt näher am Markt als ein großes");
        }),

        ("Bürger an den Zeilen: Weicht ein Einwohnerhaus einem Neubau, zieht der Haushalt um – die Bewohner bleiben im selben Haus, nur der Platz ist neu", () =>
        {
            var (sim, w) = Partie("koeln");
            var ew = w.Einwohnerschaft;
            var k = Bauherr(w);
            var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            // eine Stelle, an der ein Einwohnerhaus weicht
            var ort = w.Bauen.Frontorte(k, vorlage).First(o => w.Bauen.Abriss(o).Weichen.Any(p => p.Zustand == Zeilenzustand.Einwohnerhaus));
            var vorher = ew.Wohnhaeuser.ToDictionary(h => h.Nummer, h => h.Platz);
            var bewohner = ew.Einwohner.Where(e => e.Herkunft == Herkunft.Stadt).ToDictionary(e => e.Nummer, e => e.Wohnhaus);
            var ergebnis = w.Ausfuehren(k, ort);
            Pruefe.Wahr(ergebnis.Erfolg, ergebnis.Meldung);
            var umgezogen = ew.Wohnhaeuser.Where(h => vorher[h.Nummer] != h.Platz).ToList();
            Pruefe.Wahr(umgezogen.Count >= 1, "mindestens ein Haushalt zieht um");
            foreach (var h in umgezogen)
            {
                Pruefe.Wahr(h.Platz > 0 && !h.SuchtPlatz, $"Haus {h.Nummer} hat einen neuen Platz");
                Pruefe.Wahr(ew.HausAufPlatz(vorher[h.Nummer])?.Nummer != h.Nummer, $"Haus {h.Nummer} hat den alten Platz verlassen");
            }
            Stimmig(w, "nach dem Umzug");
            foreach (var e in ew.Einwohner.Where(e => e.Herkunft == Herkunft.Stadt))
                Pruefe.Gleich(bewohner[e.Nummer], e.Wohnhaus, $"{e.Name} wohnt im selben Haus");
            for (var i = 0; i < 300; i++) sim.Tick();
            Stimmig(w, "300 Minuten später");
        }),

        ("Bürger an den Zeilen: Ist keine Kulisse frei, zieht der Haushalt auf eine Lücke oder freies Bauland ab 4 m", () =>
        {
            var (_, w) = Partie("koeln");
            var ew = w.Einwohnerschaft;
            var k = Bauherr(w);
            Pruefe.Gleich(0, w.Bauen.Zeilenplaetze.Count(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite >= 4 - 1e-6 && !w.Bauen.IstFuellhaus(p)), "keine bewohnbare Kulisse ab 4 m (Füllhäuser sind nicht bewohnbar)");
            var freiVorher = w.Bauen.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Frei && p.Breite >= 4 - 1e-6).Select(p => p.Nummer).ToHashSet();
            var vorher = ew.Wohnhaeuser.ToDictionary(h => h.Nummer, h => h.Platz);
            var ort = w.Bauen.Frontorte(k, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0))
                .First(o => w.Bauen.Abriss(o).Weichen.Any(p => p.Zustand == Zeilenzustand.Einwohnerhaus));
            Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "gebaut");
            foreach (var h in ew.Wohnhaeuser.Where(h => vorher[h.Nummer] != h.Platz))
            {
                var p = w.Bauen.Zeilenplatz(h.Platz)!;
                Pruefe.Wahr(p.FreiBis is null, "keine Frist mehr");
                Pruefe.Wahr(freiVorher.Contains(p.Nummer) || p.Breite >= 4 - 1e-6, $"Haus {h.Nummer} auf Platz {p.Nummer} ({p.Breite} m)");
            }
            Stimmig(w, "Umzug aufs Bauland");
        }),

        ("Bürger an den Zeilen: Plätze der Häuser und Umzug überstehen Speichern und Laden – und laufen gleich weiter", () =>
        {
            var (sim, w) = Partie("koeln");
            var k = Bauherr(w);
            var ort = w.Bauen.Frontorte(k, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0))
                .First(o => w.Bauen.Abriss(o).Weichen.Any(p => p.Zustand == Zeilenzustand.Einwohnerhaus));
            Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "gebaut");
            var json = Speicherung.Speichern(sim, k, DateTime.UnixEpoch);
            var (kopie, _) = Speicherung.Laden(json, Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
            var a = w.Einwohnerschaft.Wohnhaeuser;
            var b = kopie.Wirtschaft!.Einwohnerschaft.Wohnhaeuser;
            Pruefe.Gleich(a.Count, b.Count);
            for (var i = 0; i < a.Count; i++) Pruefe.Gleich(a[i], b[i], $"Haus {a[i].Nummer}");
            Stimmig(kopie.Wirtschaft, "geladen");
            for (var i = 0; i < 200; i++) { sim.Tick(); kopie.Tick(); }
            Pruefe.Gleich(Speicherung.Speichern(sim, k, DateTime.UnixEpoch),
                          Speicherung.Speichern(kopie, kopie.Wirtschaft.Konten.First(x => x.Inhaber == k.Inhaber), DateTime.UnixEpoch), "gleich weiter");
        }),

        ("KI an den Zeilen: Die KI baut ihre Werkstatt an der Front (eingerastet, Spieler- und KI-Häuser nie darunter) und behält ihre Rücklage", () =>
        {
            var (sim, w) = Partie("greybox");
            var stadt = w.KontoEroeffnen("Haus Stadt");
            foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, stadt, "");
            var k = w.KontoEroeffnen("Haus Gold", startvermoegen: 15_000);
            k.Stand = 1;
            k.WohnhausStufe = 1;
            w.Wohnen.HauswertAktualisieren(k);
            k.BerufLernen("Schmied");
            var ki = w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
            var fremde = w.Bauen.Grundstuecke.Select(g => Bauwesen.RechteckVon(g)).ToList();
            for (var i = 0; i < Spielzeit.MinutenProTag; i++) sim.Tick();
            var baustelle = w.Bauen.Grundstuecke.Single(g => g.Besitzer == k && g.Art == Grundstuecksart.Werkstatt);
            Pruefe.Wahr(baustelle.Front is not null, "an der Front");
            Pruefe.Wahr(baustelle.Parzellen.Count > 0, "auf Parzellen der Zeile");
            Pruefe.Wahr(fremde.All(r => !r.Ueberlappt(Bauwesen.RechteckVon(baustelle))), "über keinem anderen Haus");
            Pruefe.Wahr(k.Vermoegen >= ki.Profil.Reserve, $"Rücklage bleibt ({k.Vermoegen})");
        }),

        ("KI an den Zeilen: Ohne Spielraum für Abriss-Geld nimmt die KI nur Stellen ohne Abriss; ohne Zeilen wie die Bauorte des Kerns", () =>
        {
            var (_, w) = Partie("greybox");
            var k = Bauherr(w);
            var ki = w.KiAnmelden(k, new KiProfil(MaxBetriebe: 1));
            var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            var alle = ki.KiBauorte(vorlage, double.MaxValue);
            var ohne = ki.KiBauorte(vorlage, 0);
            Pruefe.Wahr(alle.Count > ohne.Count, $"mit Spielraum mehr Stellen ({alle.Count} gegen {ohne.Count})");
            Pruefe.Wahr(ohne.All(o => w.Bauen.Abriss(o).Geld == 0), "ohne Spielraum kein Abriss-Geld");
            Pruefe.Wahr(alle.All(o => o.Front is not null), "an der Front");
        }),
    };
}
