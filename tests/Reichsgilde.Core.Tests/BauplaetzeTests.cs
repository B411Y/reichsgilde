using System.Reflection;
using Reichsgilde.Core.Entwickler;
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
    static (Simulation Sim, Stadtwirtschaft W) Partie(string karte, int startwert = 1400, Wirtschaftsdaten? daten = null, bool einziehen = true, NeuePartie? neu = null)
    {
        if (!Vorlagen.TryGetValue(karte, out var v))
            Vorlagen[karte] = v = (Stadtkarte.AusDatei(Datenpfad.Karte(karte)), Math.Min(7, Kartenhaeuser.Anzahl(File.ReadAllText(Datenpfad.Karte(karte)))));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos },
            daten ?? Daten.Value, neu ?? new NeuePartie(Rivalen: v.Rivalen), karte: v.Karte);
        if (einziehen) sim.Tick(); // die Einwohner ziehen ein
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
            var gemerkt = typeof(Bauwesen).GetField("_plaetze", BindingFlags.NonPublic | BindingFlags.Instance)!;
            foreach (var karte in Karten)
            {
                // Ohne Rivalen und mit offener Startwahl steht noch kein Haus: sonst fragt schon der Partieaufbau beim Setzen der Häuser
                var wahl = new NeuePartie(Rivalen: 0, Startwahl: true);
                var (simA, a) = Partie(karte, 7, einziehen: false, neu: wahl);
                var (simB, b) = Partie(karte, 7, einziehen: false, neu: wahl);
                Pruefe.Wahr(gemerkt.GetValue(a.Bauen) is null && gemerkt.GetValue(b.Bauen) is null, karte + ": noch hat niemand nach den Plätzen gefragt");
                _ = b.Bauen.FuellhaeuserJetzt(); // b: zuerst die Darstellung, vor dem ersten Tick
                _ = b.Bauen.Zeilenplaetze;
                Pruefe.Wahr(gemerkt.GetValue(b.Bauen) is not null, karte + ": die Darstellung hat die Plätze ausgelöst");
                simA.Tick(); // a: zuerst der Kern (die Einwohner ziehen ein)
                simB.Tick();
                Pruefe.Wahr(gemerkt.GetValue(a.Bauen) is not null, karte + ": der Kern hat die Plätze ausgelöst");
                Pruefe.Gleich(Belegung(a), Belegung(b), karte);
                Pruefe.Gleich(Fuell(a), Fuell(b), karte);
                Pruefe.Gleich(Einwohner(a), Einwohner(b), karte);
                Pruefe.Gleich(a.Zufall.Wuerfe, b.Zufall.Wuerfe, karte + ": keine Würfe aus dem laufenden Strom");
                for (var i = 0; i < 200; i++) { simA.Tick(); simB.Tick(); }
                Pruefe.Gleich(Speicherung.Speichern(simA, a.Konten.First(), DateTime.UnixEpoch), Speicherung.Speichern(simB, b.Konten.First(), DateTime.UnixEpoch), karte + ": gleicher Zustand");

                var (_, c) = Partie(karte, 8, neu: wahl);
                Pruefe.Wahr(Fuell(a) != Fuell(c), karte + ": andere Füllhäuser");
                var (fa, fc) = (Startleer(a), Startleer(c));
                Pruefe.Wahr(!fa.SetEquals(fc), karte + ": andere leere Plätze");
            }

            static HashSet<string> Startleer(Stadtwirtschaft w) => w.Bauen.ZeilenFronten!.Parzellen.Where(p => p.StartFrei).Select(p => p.Kennung).ToHashSet();
        }),

        ("Bauplätze: Bei der Gründung ziehen die Haushalte zuerst auf Plätze ohne gelostes Füllhaus", () =>
        {
            var geprueft = 0;
            foreach (var karte in Karten)
                for (var startwert = 1; startwert <= 3; startwert++)
                {
                    var (_, w) = Partie(karte, startwert);
                    var gelost = w.Bauen.Fuellhaeuser;
                    var breit = w.Bauen.Zeilenplaetze.Where(p => p.Zustand != Zeilenzustand.Frei && p.Breite >= w.Bauen.Zeilendaten!.MindestEinwohnerhaus - 1e-6).ToList();
                    var fuellBewohnt = breit.Count(p => gelost.Ist(p.Parzelle.Kennung) && p.Zustand == Zeilenzustand.Einwohnerhaus);
                    var andereLeer = breit.Count(p => !gelost.Ist(p.Parzelle.Kennung) && p.Zustand == Zeilenzustand.Kulisse);
                    var wo = $"{karte}, Startwert {startwert}";
                    Pruefe.Wahr(breit.Any(p => p.Zustand == Zeilenzustand.Einwohnerhaus), wo + ": die Haushalte sind eingezogen");
                    Pruefe.Wahr(fuellBewohnt == 0 || andereLeer == 0, $"{wo}: {fuellBewohnt} Haushalte im Füllhaus, obwohl {andereLeer} andere Plätze leer stehen");
                    if (breit.Any(p => gelost.Ist(p.Parzelle.Kennung) && p.Zustand == Zeilenzustand.Kulisse)) geprueft++; // sonst gäbe es nichts zu bevorzugen
                }
            Pruefe.Wahr(geprueft > 0, "mindestens eine Partie hat Füllhäuser, die stehen bleiben");
        }),

        ("Bauplätze: Auf ein brennendes Haus wird erst gebaut, wenn das Feuer aus ist – Spieler und KI, Füllhaus, Einwohnerhaus und nachgewachsenes Füllhaus (BS-5)", () =>
        {
            var (sim, w) = Partie("greybox");
            sim.EntwicklerErlaubt = true;
            var haus = new WohnhausBauen(0, 0, 0, 0);
            var ki = w.Rivalen.First();
            ki.Konto.Umsatz(1_000_000);
            ki.Konto.Stand = 3;
            var werk = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            bool Weicht(BauBefehl o, int n) => w.Bauen.Abriss(o).Weichen.Any(p => p.Nummer == n);
            foreach (var zustand in new[] { Zeilenzustand.Kulisse, Zeilenzustand.Einwohnerhaus })
            {
                var k = w.KontoEroeffnen("Haus " + zustand, startvermoegen: 1_000_000);
                k.Stand = 3;
                var kiHaus = new WohnhausBauen(ki.Konto.WohnhausStufe, 0, 0, 0); // ein Rivale baut nie kleiner, als er wohnt
                var (kiOrte, kiWerk) = (ki.KiBauorte(kiHaus, 1e9), ki.BauplaetzeOhneHandwerk(werk, 1e9).ToList());
                var stellen = w.Bauen.Frontorte(k, haus).SelectMany(o => w.Bauen.Abriss(o).Weichen.Where(p => p.Zustand == zustand).Select(p => (o, p.Nummer))).ToList();
                var (gefunden, nummer) = stellen.FirstOrDefault(x => kiOrte.Any(o => Weicht(o, x.Nummer)) && kiWerk.Any(o => Weicht(o, x.Nummer))); // vor dem Brand baut auch die KI dort
                Pruefe.Wahr(gefunden is not null, $"{zustand}: keine Stelle für Spieler und KI (Spieler {stellen.Count}, KI-Haus {kiOrte.Count}, KI-Werkstatt {kiWerk.Count}, " +
                    $"gemeinsam Haus {stellen.Count(x => kiOrte.Any(o => Weicht(o, x.Nummer)))}, Werkstatt {stellen.Count(x => kiWerk.Any(o => Weicht(o, x.Nummer)))}; {w.Bauen.BauherrVerboten(ki.Konto, kiHaus)})");
                var ort = gefunden!; // eben geprüft
                var kennung = "zeile:" + nummer;
                Pruefe.Wahr(w.Bauen.BauVerboten(k, ort) is null, zustand + ": vor dem Brand erlaubt"); // der Klick
                var blitz = sim.Bote.SofortAusfuehren(k, new EntwicklerBlitz(kennung));
                Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
                var feuer = w.Blitz.Einschlaege[^1];

                Pruefe.Gleich("Hier brennt es noch.", w.Bauen.BauVerboten(k, ort), zustand + ": Grund");
                Pruefe.Gleich("Hier brennt es noch.", w.Bauen.Vorschau(k, ort).Verboten, zustand + ": Bauvorschau");
                var (geld, grundstuecke) = (k.Vermoegen, w.Bauen.Grundstuecke.Count);
                var ergebnis = w.Ausfuehren(k, ort); // der Befehl kommt erst an, wenn es schon brennt
                Pruefe.Wahr(!ergebnis.Erfolg, zustand + ": abgelehnt");
                Pruefe.Gleich("Hier brennt es noch.", ergebnis.Meldung);
                Pruefe.Gleich(geld, k.Vermoegen, zustand + ": kein Geld abgezogen");
                Pruefe.Gleich(grundstuecke, w.Bauen.Grundstuecke.Count);
                Pruefe.Wahr(w.Bauen.Zeilenplatz(nummer)!.Zustand == zustand, zustand + ": das Haus steht noch");
                Pruefe.Wahr(w.Bauen.Frontorte(k, haus).All(o => w.Bauen.Abriss(o).Weichen.All(p => p.Nummer != nummer)), zustand + ": kein Bauort (auch nicht für die KI)");
                var jetzt = ki.KiBauorte(kiHaus, 1e9);
                Pruefe.Wahr(jetzt.Count > 0 && jetzt.All(o => !Weicht(o, nummer)), zustand + ": auch die KI findet dort nichts");
                Pruefe.Wahr(ki.BauplaetzeOhneHandwerk(werk, 1e9).All(o => !Weicht(o, nummer)), zustand + ": auch nicht für eine KI-Werkstatt");

                var json = Speicherung.Speichern(sim, k, DateTime.UnixEpoch);
                var (kopie, _) = Speicherung.Laden(json, Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                var w2 = kopie.Wirtschaft!;
                var k2 = w2.Konten.First(x => x.Inhaber == k.Inhaber);
                Pruefe.Gleich("Hier brennt es noch.", w2.Bauen.BauVerboten(k2, ort), zustand + ": auch im geladenen Spielstand");

                while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) { sim.Tick(); kopie.Tick(); }
                Pruefe.Wahr(w.Bauen.BauVerboten(k, ort) != "Hier brennt es noch.", zustand + ": das Feuer ist aus");
                Pruefe.Gleich(Speicherung.Speichern(sim, k, DateTime.UnixEpoch), Speicherung.Speichern(kopie, k2, DateTime.UnixEpoch), zustand + ": geladen läuft gleich weiter");

                var bau = w.Ausfuehren(k, ort);
                Pruefe.Wahr(bau.Erfolg, zustand + ": nach dem Brand gebaut – " + bau.Meldung);
                var neubau = w.Bauen.Grundstuecke[^1];
                for (var i = 0; i < 3 * Spielzeit.MinutenProTag && neubau.Arbeit is not null; i++) sim.Tick();
                Pruefe.Wahr(w.Bauen.Wohnhaus(k) == neubau, zustand + ": das Haus steht");
                Pruefe.Wahr(w.Bauen.Zeilenplatz(nummer) is null || w.Bauen.Zeilenplatz(nummer)!.Zustand != zustand, zustand + ": das alte ist gewichen");
            }

            // Das brennende alte Wohnhaus wird nach einem Umzug abgerissen: An seiner Stelle wird erst gebaut, wenn das Feuer aus ist
            var bauherr = w.KontoEroeffnen("Haus Birk", startvermoegen: 1_000_000);
            var erster = w.Bauen.Frontorte(bauherr, haus).First(o => w.Bauen.Abriss(o).Weichen.Any(w.Bauen.IstFuellhaus));
            Pruefe.Wahr(w.Ausfuehren(bauherr, erster).Erfolg, "erstes Haus");
            Laufen(sim, 1.5);
            var alt = w.Bauen.Wohnhaus(bauherr)!;
            var parzellen = alt.Parzellen.Select(x => x.Parzelle).Distinct().ToList();
            var fern = w.Bauen.Frontorte(bauherr, haus).First(o => Math.Abs(o.X - alt.Grundriss.X) + Math.Abs(o.Z - alt.Grundriss.Z) > 40);
            Pruefe.Wahr(w.Ausfuehren(bauherr, fern).Erfolg, "Umzug");
            var fertig = w.Bauen.Grundstuecke[^1].FertigAb!.Value;
            while (sim.Zeit.VergangeneMinuten < fertig - 1) sim.Tick();
            var drittes = sim.Bote.SofortAusfuehren(bauherr, new EntwicklerBlitz("grundstueck:" + alt.Nummer));
            Pruefe.Wahr(drittes.Erfolg, drittes.Meldung);
            var brand = w.Blitz.Einschlaege[^1];
            for (var i = 0; i < 5 && w.Bauen.Grundstuecke.Contains(alt); i++) sim.Tick();
            Pruefe.Wahr(!w.Bauen.Grundstuecke.Contains(alt) && brand.BrenntUm(sim.Zeit.VergangeneMinuten), "abgerissen, während es brennt");
            var k4 = w.KontoEroeffnen("Haus Au", startvermoegen: 1_000_000);
            var gesperrt = parzellen.SelectMany(x => new[] { 0.0, 2, 4 }.Select(von => new WohnhausBauen(0, 0, 0, 0) { Front = new Frontstelle(x, von) }))
                .Where(o => w.Bauen.BauVerboten(k4, o) == "Hier brennt es noch.").ToList();
            Pruefe.Wahr(gesperrt.Count > 0, "die Lücke ist gesperrt, solange es brennt");
            // die ganze Grundfläche sperrt, nicht nur die Mitte: auch eine kleine Fläche in einer Ecke des abgerissenen Hauses, ebenso nach dem Laden
            var ecke = Bauwesen.RechteckVon(alt) with { Breite = 0.5, Tiefe = 0.5 };
            Pruefe.Wahr(!ecke.Enthaelt(brand.Ziel.X, brand.Ziel.Z) && w.Blitz.BrenntAufAbrissflaeche(ecke), "die Ecke ist gesperrt");
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, k4, DateTime.UnixEpoch), Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            Pruefe.Wahr(geladen.Wirtschaft!.Blitz.BrenntAufAbrissflaeche(ecke), "die Ecke ist auch geladen gesperrt");
            while (sim.Zeit.VergangeneMinuten < brand.BrandEnde) sim.Tick();
            Pruefe.Wahr(gesperrt.All(o => w.Bauen.BauVerboten(k4, o) is null) && !w.Blitz.BrenntAufAbrissflaeche(ecke), "danach ist sie frei");

            // Die Lücke wächst wieder zu: Das nachgewachsene Füllhaus ist gesperrt wie jedes andere, sobald es brennt
            var luecke = w.Bauen.Zeilenplaetze.First(p => p.FreiBis is not null && parzellen.Contains(p.Parzelle.Kennung));
            Laufen(sim, 2.1);
            var neu = w.Bauen.Zeilenplatz(luecke.Nummer)!;
            Pruefe.Wahr(w.Bauen.IstFuellhaus(neu), "nachgewachsen");
            var k3 = w.KontoEroeffnen("Haus Ried", startvermoegen: 1_000_000);
            var dort = w.Bauen.Frontorte(k3, haus).First(o => w.Bauen.Abriss(o).Weichen.Any(p => p.Nummer == neu.Nummer));
            var zweiter = sim.Bote.SofortAusfuehren(k3, new EntwicklerBlitz("zeile:" + neu.Nummer));
            Pruefe.Wahr(zweiter.Erfolg, zweiter.Meldung);
            Pruefe.Gleich("Hier brennt es noch.", w.Bauen.BauVerboten(k3, dort), "nachgewachsenes Füllhaus");
            Stimmig(w, "nach den Bränden");
        }),

        ("Bauplätze: Brennende Werkstatt und brennender Umlandbetrieb – kein Kauf, keine Pacht, kein Rückkauf, kein Ausbau, bis gelöscht ist (BS-6)", () =>
        {
            foreach (var ort in new[] { Arbeitsort.Werkstatt, Arbeitsort.Umland })
            foreach (var pleite in new[] { false, true })
            {
                var (sim, w) = Partie("greybox");
                sim.EntwicklerErlaubt = true;
                var mensch = Bauherr(w);
                var wo = ort + (pleite ? ", Pleite" : ", Verkauf");
                Betrieb? MitPlatz() => w.Betriebe.FirstOrDefault(b => b.Ort == ort && w.Rivalen.Any(r => r.Konto == b.Konto) && w.Blitz.Ziele().Any(z => z.Betrieb == b));
                if (MitPlatz() is null) // am Start hat kein Rivale einen solchen Betrieb: Er holt sich vorher einen
                {
                    var frei = w.Daten.Liegenschaften.First(l => w.Daten.Art(l.Art).Ort == ort && w.Betriebe.All(b => b.Name != l.Name) && w.Bauen.PlatzVon(l.Name) is not null);
                    var holt = w.Rivalen.First().Konto;
                    holt.Umsatz(1_000_000);
                    holt.Stand = 3;
                    holt.BerufLernen(w.Daten.Art(frei.Art).Beruf);
                    var erworben = w.Ausfuehren(holt, new LiegenschaftErwerben(frei.Name));
                    Pruefe.Wahr(erworben.Erfolg, wo + ": " + erworben.Meldung);
                }
                var betrieb = MitPlatz();
                Pruefe.Wahr(betrieb is not null, wo + ": ein Betrieb eines Rivalen mit Platz");
                var (name, art, beruf, ausbaubar) = (betrieb!.Name, betrieb.Art, betrieb.Artdaten.Beruf, betrieb.Artdaten.Ausbau is not null);
                var alter = betrieb.Konto;
                var rivale = w.Rivalen.First(r => r.Konto != alter);
                var kaeufer = pleite ? new[] { mensch, rivale.Konto } : new[] { mensch, rivale.Konto, alter };
                foreach (var k in kaeufer)
                {
                    k.Umsatz(1_000_000);
                    k.Stand = 3;
                    k.BerufLernen(beruf);
                }
                if (!pleite) w.BetriebEroeffnen("Zweitbetrieb", art, alter); // den letzten Betrieb verkauft man nicht
                var blitz = sim.Bote.SofortAusfuehren(mensch, new EntwicklerBlitz(w.Blitz.Ziele().First(z => z.Betrieb == betrieb).Kennung));
                Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
                var feuer = w.Blitz.Einschlaege[^1];

                if (pleite) { alter.IstBankrott = true; w.ToteBetriebeFreigeben(); }
                else
                {
                    var verkauf = w.Ausfuehren(alter, new BetriebVerkaufen(name));
                    Pruefe.Wahr(verkauf.Erfolg, wo + ": verkaufen geht auch im Brand – " + verkauf.Meldung);
                }
                Pruefe.Wahr(w.FreieLiegenschaften.Any(l => l.Name == name), wo + ": frei");
                foreach (var k in kaeufer)
                {
                    Pruefe.Gleich("Hier brennt es noch.", w.LiegenschaftErwerbVerboten(k, name), wo + ": " + k.Inhaber);
                    var geld = k.Vermoegen;
                    var ergebnis = w.Ausfuehren(k, new LiegenschaftErwerben(name));
                    Pruefe.Wahr(!ergebnis.Erfolg, wo + ": abgelehnt");
                    Pruefe.Gleich("Hier brennt es noch.", ergebnis.Meldung);
                    Pruefe.Gleich(geld, k.Vermoegen, wo + ": kein Geld abgezogen");
                }
                Pruefe.Wahr(w.Betriebe.All(b => b.Name != name), wo + ": niemandem gehörend");
                Pruefe.Wahr(rivale.Expansionskandidaten().All(x => x.Angebot.Name != name), wo + ": die KI nimmt es nicht in die Wahl");

                // Auch ein neuer Besitzer, der anders dazu käme, baut nicht aus: gefragt wird nach dem Platz (im Spielstand fehlt Ziel.Betrieb)
                var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, mensch, DateTime.UnixEpoch), Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                var w2 = kopie.Wirtschaft!;
                var neuer = w2.Konten.First(x => x.Inhaber == mensch.Inhaber);
                Pruefe.Gleich("Hier brennt es noch.", w2.LiegenschaftErwerbVerboten(neuer, name), wo + ": auch geladen");
                var dort = w2.BetriebEroeffnen(name, art, neuer);
                if (ausbaubar) Pruefe.Gleich("Hier brennt es noch.", w2.AusbauVerboten(neuer, dort), wo + ": Ausbau durch den neuen Besitzer");
                if (ort == Arbeitsort.Werkstatt) Pruefe.Wahr(ausbaubar, wo + ": die Werkstatt lässt sich ausbauen");

                while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) sim.Tick();
                Pruefe.Wahr(w.LiegenschaftErwerbVerboten(mensch, name) != "Hier brennt es noch.", wo + ": nach dem Löschen nicht mehr deswegen gesperrt");
                var kauf = w.Ausfuehren(mensch, new LiegenschaftErwerben(name));
                Pruefe.Wahr(kauf.Erfolg, wo + ": nach dem Löschen erworben – " + kauf.Meldung);
            }
        }),
        ("Bauplätze: In der freien Form sperrt das im Brand abgerissene Haus seinen Platz, bis gelöscht ist (BS-5)", () =>
        {
            var (sim, w) = Partie("greybox", daten: BauenTests.SpieldatenOhneZeilen.Value);
            sim.EntwicklerErlaubt = true;
            Pruefe.Wahr(!w.Bauen.ZeilenAktiv, "freie Form");
            var haus = new WohnhausBauen(0, 0, 0, 0);
            var bauherr = w.KontoEroeffnen("Haus Birk", startvermoegen: 1_000_000);
            Pruefe.Wahr(w.Ausfuehren(bauherr, w.Bauen.Bauorte(bauherr, haus).First()).Erfolg, "erstes Haus");
            Laufen(sim, 1.5);
            var alt = w.Bauen.Wohnhaus(bauherr)!;
            var fern = w.Bauen.Bauorte(bauherr, haus).First(o => Math.Abs(o.X - alt.Grundriss.X) + Math.Abs(o.Z - alt.Grundriss.Z) > 40);
            Pruefe.Wahr(w.Ausfuehren(bauherr, fern).Erfolg, "Umzug");
            var fertig = w.Bauen.Grundstuecke[^1].FertigAb!.Value;
            while (sim.Zeit.VergangeneMinuten < fertig - 1) sim.Tick();
            var blitz = sim.Bote.SofortAusfuehren(bauherr, new EntwicklerBlitz("grundstueck:" + alt.Nummer));
            Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
            var feuer = w.Blitz.Einschlaege[^1];
            for (var i = 0; i < 5 && w.Bauen.Grundstuecke.Contains(alt); i++) sim.Tick();
            Pruefe.Wahr(!w.Bauen.Grundstuecke.Contains(alt) && feuer.BrenntUm(sim.Zeit.VergangeneMinuten), "abgerissen, während es brennt");
            var dort = new WohnhausBauen(0, alt.Grundriss.X, alt.Grundriss.Z, alt.Grundriss.Drehung);
            var k = w.KontoEroeffnen("Haus Au", startvermoegen: 1_000_000);
            Pruefe.Gleich("Hier brennt es noch.", w.Bauen.BauVerboten(k, dort), "freie Form");
            var geld = k.Vermoegen;
            Pruefe.Wahr(!w.Ausfuehren(k, dort).Erfolg, "abgelehnt");
            Pruefe.Gleich(geld, k.Vermoegen, "kein Geld abgezogen");
            while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) sim.Tick();
            var bau = w.Ausfuehren(k, dort);
            Pruefe.Wahr(bau.Erfolg, "nach dem Löschen gebaut – " + bau.Meldung);
        }),
        ("Bauplätze: Die Startform baut nicht über ein brennendes Haus, erst nach dem Löschen (BS-5)", () =>
        {
            var (sim, w) = Partie("greybox", neu: new NeuePartie(Rivalen: 0, Startwahl: true));
            sim.EntwicklerErlaubt = true;
            var k = w.Konten.First(x => w.Bauen.StartwahlVon(x) is not null);
            var haus = new WohnhausBauen(0, 0, 0, 0);
            var (ort, nummer) = w.Bauen.Frontorte(k, haus).SelectMany(o => w.Bauen.Abriss(o).Weichen.Where(p => p.Zustand == Zeilenzustand.Kulisse).Select(p => (o, p.Nummer))).First();
            var blitz = sim.Bote.SofortAusfuehren(k, new EntwicklerBlitz("zeile:" + nummer));
            Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
            var feuer = w.Blitz.Einschlaege[^1];
            Pruefe.Gleich("Hier brennt es noch.", w.Bauen.BauVerboten(k, ort), "Startform");
            Pruefe.Wahr(!w.Ausfuehren(k, ort).Erfolg, "abgelehnt");
            Pruefe.Wahr(w.Bauen.StartwahlVon(k) is not null && w.Bauen.Zeilenplatz(nummer) is not null, "die Wahl bleibt offen, das Haus steht");
            while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) sim.Tick();
            var bau = w.Ausfuehren(k, ort);
            Pruefe.Wahr(bau.Erfolg, "nach dem Löschen gebaut – " + bau.Meldung);
        }),
        ("Bauplätze: Ein brennendes Wohnhaus und eine brennende Werkstatt werden nicht ausgebaut – Spieler und KI, kein Geld (BS-5)", () =>
        {
            var (sim, w) = Partie("greybox");
            sim.EntwicklerErlaubt = true;
            var mensch = Bauherr(w);
            var ki = w.Rivalen.First().Konto;
            var betrieb = w.Betriebe.First(b => b.Konto == ki && b.Artdaten.Ausbau is not null);
            foreach (var (ziel, befehl) in new (string, Befehl)[] { ("grundstueck:" + w.Bauen.Wohnhaus(ki)!.Nummer, new WohnhausAusbauen()), ("", new BetriebAusbauen(betrieb.Name)) })
            {
                var kennung = ziel != "" ? ziel : w.Blitz.Ziele().First(z => z.Betrieb == betrieb).Kennung;
                var blitz = sim.Bote.SofortAusfuehren(mensch, new EntwicklerBlitz(kennung));
                Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
                var feuer = w.Blitz.Einschlaege[^1];
                Func<string?> grund = befehl is WohnhausAusbauen ? () => w.Wohnen.AusbauVerboten(ki) : () => w.AusbauVerboten(ki, betrieb);
                Pruefe.Gleich("Hier brennt es noch.", grund(), befehl.ToString()); // auch die KI fragt hier
                var geld = ki.Vermoegen;
                var ergebnis = w.Ausfuehren(ki, befehl);
                Pruefe.Wahr(!ergebnis.Erfolg, befehl + ": abgelehnt");
                Pruefe.Gleich("Hier brennt es noch.", ergebnis.Meldung);
                Pruefe.Gleich(geld, ki.Vermoegen, befehl + ": kein Geld abgezogen");
                var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, mensch, DateTime.UnixEpoch), Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                var w2 = geladen.Wirtschaft!;
                var k2 = w2.Konten.First(x => x.Inhaber == ki.Inhaber);
                Pruefe.Gleich("Hier brennt es noch.", befehl is WohnhausAusbauen ? w2.Wohnen.AusbauVerboten(k2) : w2.AusbauVerboten(k2, w2.Betriebe.First(b => b.Name == betrieb.Name)), "geladen");
                while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) sim.Tick();
                Pruefe.Wahr(grund() != "Hier brennt es noch.", befehl + ": nach dem Brand nicht mehr deswegen gesperrt");
            }
        }),

        ("Bauplätze: Einwohner ziehen in kein brennendes Haus; ist sonst nichts frei, warten sie, und niemand geht verloren (BS-6)", () =>
        {
            foreach (var wartet in new[] { false, true })
            {
                var (sim, w) = Partie("greybox");
                sim.EntwicklerErlaubt = true;
                var k = Bauherr(w);
                var ew = w.Einwohnerschaft;
                var haus = new WohnhausBauen(0, 0, 0, 0);
                var ort = w.Bauen.Frontorte(k, haus).First(o => w.Bauen.Abriss(o).Weichen is { Count: > 0 } weg && weg.All(p => p.Zustand == Zeilenzustand.Einwohnerhaus));
                var (koepfe, haeuser) = (ew.Einwohner.Count, ew.Wohnhaeuser.Count);
                if (wartet) // die freien Bauplätze sind belegt: Es bleiben nur Füllhäuser, und die brennen alle
                    foreach (var nummer in w.Bauen.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Frei).Select(p => p.Nummer).ToList())
                        w.Bauen.EinwohnerhausSetzen(nummer, true);
                var fuell = w.Bauen.Zeilenplaetze.Where(w.Bauen.IstFuellhaus).Select(p => p.Nummer).ToList();
                var brennend = new HashSet<int>();
                foreach (var nummer in wartet ? fuell : fuell.Take(fuell.Count / 2).ToList())
                {
                    var blitz = sim.Bote.SofortAusfuehren(k, new EntwicklerBlitz("zeile:" + nummer));
                    if (blitz.Erfolg) brennend.Add(nummer);
                }
                Pruefe.Wahr(brennend.Count > 0 && (!wartet || brennend.Count == fuell.Count), $"{brennend.Count} von {fuell.Count} Füllhäusern brennen");
                var vorher = ew.Wohnhaeuser.ToDictionary(h => h.Nummer, h => h.Platz);
                Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "gebaut");
                Pruefe.Wahr(ew.Wohnhaeuser.All(h => h.Platz == vorher[h.Nummer] || !brennend.Contains(h.Platz)), "niemand zieht in ein brennendes Haus");
                Pruefe.Gleich((koepfe, haeuser), (ew.Einwohner.Count, ew.Wohnhaeuser.Count), "niemand geht verloren");
                var suchend = ew.Wohnhaeuser.Count(h => h.SuchtPlatz);
                Pruefe.Wahr(wartet ? suchend > 0 : suchend == 0, $"{suchend} Haushalte warten");
                if (!wartet) continue;

                var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, DateTime.UnixEpoch), Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                var ende = w.Blitz.Einschlaege.Max(e => e.BrandEnde);
                while (sim.Zeit.VergangeneMinuten <= ende) { sim.Tick(); kopie.Tick(); }
                Pruefe.Gleich(0, ew.Wohnhaeuser.Count(h => h.SuchtPlatz), "nach dem Brand ziehen die Wartenden ein");
                Pruefe.Gleich(Einwohner(w), Einwohner(kopie.Wirtschaft!), "geladen ebenso");
                Pruefe.Gleich(koepfe, ew.Einwohner.Count);
                Stimmig(w, "nach dem Einzug");
            }
        }),

        ("Bauplätze: Spieler und KI ziehen in kein brennendes Haus; ein laufender Umzug wartet, bis das Feuer aus ist (BS-6)", () =>
        {
            var (sim, w) = Partie("greybox");
            sim.EntwicklerErlaubt = true;
            var spieler = Bauherr(w);
            var leere = new[] { w.Rivalen[0].Konto, w.Rivalen[1].Konto };
            var umzuege = new List<(Konto Konto, Grundstueck Haus, Reichsgilde.Core.Gefahren.Blitzeinschlag Feuer)>();
            foreach (var (k, leer) in new[] { (spieler, leere[0]), (w.Rivalen[2].Konto, leere[1]) })
            {
                var g = w.Bauen.Wohnhaus(leer)!;
                leer.IstBankrott = true;
                var blitz = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz("grundstueck:" + g.Nummer));
                Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
                // Der Umzug läuft schon, während es brennt (im Spiel brennen Baustellen nicht, darum von Hand gestellt)
                g.Besitzer = k;
                g.LeerSeit = null;
                g.Arbeit = Bauarbeit.Sanierung;
                g.GespeicherteStufe = 1;
                g.FertigAb = sim.Zeit.VergangeneMinuten + 1;
                umzuege.Add((k, g, w.Blitz.Einschlaege[^1]));
            }
            var geld = spieler.Vermoegen;
            sim.Tick();
            sim.Tick();
            foreach (var (k, g, _) in umzuege)
            {
                Pruefe.Wahr(g.Arbeit == Bauarbeit.Sanierung && w.Bauen.Wohnhaus(k) != g, k.Inhaber + ": zieht nicht in das brennende Haus");
                Pruefe.Wahr(w.Meldungsverlauf.Any(m => m.Text == $"{k.Inhaber} kann noch nicht umziehen. Hier brennt es noch."), k.Inhaber + ": Meldung");
            }
            Pruefe.Gleich(geld, spieler.Vermoegen, "kein Geld abgezogen");

            var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch), Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            var w2 = kopie.Wirtschaft!;
            var ende = umzuege.Max(u => u.Feuer.BrandEnde);
            while (sim.Zeit.VergangeneMinuten <= ende) { sim.Tick(); kopie.Tick(); }
            foreach (var (k, g, _) in umzuege)
            {
                Pruefe.Wahr(g.Arbeit is null && w.Bauen.Wohnhaus(k) == g, k.Inhaber + ": nach dem Brand eingezogen");
                var k2 = w2.Konten.First(x => x.Inhaber == k.Inhaber);
                Pruefe.Gleich(g.Nummer, w2.Bauen.Wohnhaus(k2)!.Nummer, k.Inhaber + ": geladen ebenso");
            }
        }),

        ("Bauplätze: Ein brennender Leerstand wird weder gekauft noch abgerissen – Spieler und KI, kein Geld (BS-6)", () =>
        {
            var (sim, w) = Partie("greybox");
            sim.EntwicklerErlaubt = true;
            var leer = w.Rivalen.First().Konto;
            var g = w.Bauen.Wohnhaus(leer)!;
            g.GespeicherteStufe = 1;
            leer.WohnhausStufe = 1; // größer als das Haus der Käufer
            leer.IstBankrott = true;
            var spieler = w.KontoEroeffnen("Haus Lind", startvermoegen: 1_000_000);
            spieler.Stand = 3;
            var ki = w.Rivalen.Last().Konto;
            ki.Stand = 3;
            ki.Umsatz(1_000_000);
            var blitz = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz("grundstueck:" + g.Nummer));
            Pruefe.Wahr(blitz.Erfolg, blitz.Meldung);
            var feuer = w.Blitz.Einschlaege[^1];
            foreach (var k in new[] { spieler, ki })
            {
                var v = w.Bauen.LeerstandVorschau(k, leer);
                Pruefe.Gleich("Hier brennt es noch.", v.KaufVerboten);
                Pruefe.Gleich("Hier brennt es noch.", v.AbrissVerboten);
                var geld = k.Vermoegen;
                foreach (var befehl in new Befehl[] { new LeerstandKaufen(leer.Inhaber), new LeerstandAbreissen(leer.Inhaber) })
                {
                    var ergebnis = w.Ausfuehren(k, befehl);
                    Pruefe.Wahr(!ergebnis.Erfolg, befehl + ": abgelehnt");
                    Pruefe.Gleich("Hier brennt es noch.", ergebnis.Meldung);
                }
                Pruefe.Gleich(geld, k.Vermoegen, "kein Geld abgezogen");
            }
            while (sim.Zeit.VergangeneMinuten < feuer.BrandEnde) sim.Tick();
            var e = w.Ausfuehren(spieler, new LeerstandKaufen(leer.Inhaber));
            Pruefe.Wahr(e.Erfolg, "nach dem Brand gekauft: " + e.Meldung);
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
