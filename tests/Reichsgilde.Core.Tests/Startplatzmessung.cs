using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

// ═════════════════════════════════════════════════════════════════════════════
//  Startplatzmessung – wie nah die Rivalen beim Würfelstart zur Stadtmitte setzen und was das ausmacht (24.12.2026; Messung, kein Test)
//
//  Aufruf:  dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen startplatz [Jahre] [Startwerte] [--karten=koeln,probestadt,greybox]
//           [--rivalen=3,7] [--stufen=Leicht:1,Normal:1,Normal:1.2,Schwer:1,Schwer:3] [--ab=1] [--letzter] [--parallel=4] [--csv=datei]
//           Jahre 0: nur würfeln und setzen. --ab: der erste Startwert. --letzter: nur Startwerte, bei denen der Spieler am schlechtesten würfelt.
//           Ohne --stufen: jede Stärke mit 1 (alle Stellen gleich wahrscheinlich) und mit dem Wert aus den Daten.
//
//  Jede Partie beginnt wie aus dem Menü mit Würfeln. „Normal:1.2“ heißt Rivalen der Stärke Normal, eine Stelle mit halb so langem Weg zum Markt ist
//  1,2-mal so wahrscheinlich (kiStaerke.stadtmitteNormal). Dieselbe Startzahl gibt in jeder Stufe dieselben Häuser, Berufe und Würfe – nur die Plätze
//  sind anders. Der Spieler wählt vernünftig: die Werkstatt auf der freien Stelle mit der kürzesten Fahrt, das Wohnhaus so nah am Markt, wie es geht, ohne
//  sie zu verbauen. Danach führt ihn die KI wie ein normales Haus.
// ═════════════════════════════════════════════════════════════════════════════

static class Startplatzmessung
{
    sealed record Aufbau(string Karte, int Rivalen, KiStaerke Staerke, double Zug, int Startwert);

    /// <summary>Ein Haus: wo es steht, wie lange der Handkarren von der Werkstatt zum Markt fährt, was es nach 5, 10 und 20 Jahren hat.</summary>
    sealed class Haus
    {
        public string Name = "", Beruf = "";
        public bool Spieler, Bankrott;
        public int Platz, HausMinuten, Fahrzeit;
        /// <summary>Nur beim Spieler: wie viele Stellen ihm für die Werkstatt bleiben, die Minuten der besten, dasselbe nur innerhalb der Mauern.</summary>
        public int Frei, Beste, BesteInnen;
        public double Meter;
        public Lage HausLage, WerkstattLage;
        public (double X, double Z) HausOrt, WerkstattOrt;
        public readonly SortedDictionary<int, double> Vermoegen = new();
    }

    static readonly ThreadLocal<Dictionary<string, Stadtkarte>> Karten = new(() => new Dictionary<string, Stadtkarte>()); // je Faden eine Karte, von allen ihren Partien geteilt

    static List<Haus> Spielen(Aufbau a, string json, int jahre)
    {
        var name = a.Staerke == KiStaerke.Schwer ? "stadtmitteSchwer" : "stadtmitteNormal";
        var wert = a.Zug.ToString(CultureInfo.InvariantCulture);
        json = Regex.Replace(json, "\"stadtmitteNormal\": [0-9.]+", "\"stadtmitteNormal\": " + (a.Staerke == KiStaerke.Schwer ? "1" : wert));
        json = Regex.Replace(json, "\"stadtmitteSchwer\": [0-9.]+", "\"stadtmitteSchwer\": " + wert);
        var daten = Wirtschaftsdaten.AusJson(json);
        if (a.Staerke != KiStaerke.Leicht && daten.KiStaerke!.Stadtmitte(a.Staerke) != a.Zug) throw new InvalidOperationException($"{name} steht nicht in den Daten.");
        if (!Karten.Value!.TryGetValue(a.Karte, out var karte)) Karten.Value[a.Karte] = karte = Stadtkarte.AusDatei(Datenpfad.Karte(a.Karte));
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = a.Startwert }, daten,
            new NeuePartie(Rivalen: a.Rivalen, KiStaerke: a.Staerke, Wuerfeln: true), karte: karte);
        var w = sim.Wirtschaft!;
        var s = w.Startreihenfolge!;
        void Ausfuehren(Befehl b) { if (w.Ausfuehren(spieler, b) is { Erfolg: false } e) throw new InvalidOperationException($"{a}: {e.Meldung}"); }
        while (s.Phase == Startphase.Wuerfeln) Ausfuehren(new StartWerfen());
        int Minuten(Hausflaeche f) => w.MinutenZurStadtmitte(f, "Handkarren") ?? 0;
        int Bis(BauBefehl o) => Minuten(w.Bauen.Flaeche(o));
        var (frei, beste, innen) = (0, 0, 0);
        while (s.AmZug is { } dran)
        {
            if (dran != spieler) { Ausfuehren(new RivalSetzen()); continue; }
            if (w.Bauen.StartwahlVon(spieler)!.WohnhausOffen)
            {
                var werkstatt = w.Bauen.Startvorrat(new WerkstattBauen(w.Bauen.StartwahlVon(spieler)!.Werkstatt, 0, 0, 0), nurInnen: false).OrderBy(Bis).Select(w.Bauen.RechteckVon).First();
                var orte = w.Bauen.Startorte(spieler).OrderBy(Bis).ToList();
                Ausfuehren(orte.FirstOrDefault(o => !w.Bauen.RechteckVon(o).Ueberlappt(werkstatt)) ?? orte[0]);
            }
            else
            {
                var orte = w.Bauen.Startorte(spieler).OrderBy(Bis).ToList();
                var stadt = w.Bauen.Startvorrat(orte[0], nurInnen: true).ToHashSet();
                (frei, beste, innen) = (orte.Count, Bis(orte[0]), orte.Where(stadt.Contains).Select(Bis).DefaultIfEmpty(w.Daten.Logistik.Weglaenge!.HoechstMinuten).First());
                Ausfuehren(orte[0]);
            }
        }
        var haeuser = s.Haeuser.Select(k =>
        {
            var (haus, werkstatt) = (s.Setzungen.First(x => x.Haus == k && !x.IstWerkstatt).Grundstueck, s.Setzungen.First(x => x.Haus == k && x.IstWerkstatt).Grundstueck);
            var betrieb = w.Betriebe.First(b => b.Name == werkstatt.Betrieb);
            return new Haus
            {
                Name = k.Inhaber, Beruf = betrieb.Artdaten.Beruf, Spieler = k == spieler, Platz = s.Reihenfolge.ToList().IndexOf(k) + 1,
                HausMinuten = Minuten(w.Bauen.Flaeche(haus)),
                Fahrzeit = w.Fahrzeit(betrieb, "Handkarren", zumMarkt: true), Meter = w.Fahrten(betrieb)?.Hin.Sum(x => x.Laenge) ?? 0,
                HausLage = haus.Lage ?? default, WerkstattLage = werkstatt.Lage ?? default, HausOrt = w.Bauen.Flaeche(haus).Eingang, WerkstattOrt = w.Bauen.Flaeche(werkstatt).Eingang,
                Frei = k == spieler ? frei : 0, Beste = k == spieler ? beste : 0, BesteInnen = k == spieler ? innen : 0,
            };
        }).ToList();
        if (jahre > 0) w.KiAnmelden(spieler, Partieaufbau.ProfilFuer(KiCharakter.Ausgewogen));
        for (var j = 1; j <= jahre; j++)
        {
            for (var jahr = sim.Zeit.Jahr; sim.Zeit.Jahr == jahr;) sim.Tick();
            for (var i = 0; i < haeuser.Count; i++)
            {
                if (j % 5 == 0) haeuser[i].Vermoegen[j] = w.Konten[i].Reinvermoegen;
                haeuser[i].Bankrott |= w.Konten[i].IstBankrott;
            }
        }
        return haeuser;
    }

    public static int Erstellen(string[] args)
    {
        string? Schalter(string n) => args.FirstOrDefault(x => x.StartsWith($"--{n}=", StringComparison.Ordinal))?[(n.Length + 3)..];
        var zahlen = args.Where(x => !x.StartsWith("--")).Select(int.Parse).ToList();
        var (jahre, startwerte) = (zahlen.ElementAtOrDefault(0), zahlen.Count > 1 ? zahlen[1] : 20);
        var ab = int.Parse(Schalter("ab") ?? "1");
        var letzter = args.Contains("--letzter");
        // Der Spieler hat Konto 0, die Rivalen folgen; ein höherer Rang ist schlechter.
        bool Zaehlt(int startwert, int rivalen) => !letzter || Rang(startwert, 0) > Enumerable.Range(1, rivalen).Max(k => Rang(startwert, k));
        static int Rang(int startwert, int konto) => Startwertung.Rang(Startreihenfolge.Wuerfeln(startwert, konto, 1));
        var json = File.ReadAllText(Datenpfad.Wirtschaft());
        var d = Wirtschaftsdaten.AusJson(json).KiStaerke!;
        var stufen = Schalter("stufen")?.Split(',').Select(x => x.Split(':')).Select(x => (Enum.Parse<KiStaerke>(x[0], true), double.Parse(x[1], CultureInfo.InvariantCulture))).ToList()
            ?? new() { (KiStaerke.Leicht, 1), (KiStaerke.Normal, 1), (KiStaerke.Normal, d.StadtmitteNormal), (KiStaerke.Schwer, 1), (KiStaerke.Schwer, d.StadtmitteSchwer) };
        var liste = (from karte in (Schalter("karten") ?? "koeln,probestadt,greybox").Split(',')
                     from rivalen in (Schalter("rivalen") ?? "3,7").Split(',').Select(int.Parse).Select(r => karte == "greybox" ? Math.Min(r, 3) : r).Distinct() // die Greybox fasst vier Häuser
                     from stufe in stufen
                     from startwert in Enumerable.Range(ab, int.MaxValue - ab).Where(s => Zaehlt(s, rivalen)).Take(startwerte)
                     select new Aufbau(karte, rivalen, stufe.Item1, stufe.Item2, startwert)).ToList();
        Console.WriteLine($"main {Balancingbericht.Git("merge-base HEAD origin/main")[..8]}, dieser Stand {Balancingbericht.Git("rev-parse --short HEAD")}; {liste.Count} Partien zu {jahre} Jahren, je {startwerte} Startwerte ab {ab}{(letzter ? ", der Spieler setzt als Letzter" : "")}");
        var ergebnis = new List<Haus>?[liste.Count];
        var fertig = 0;
        // nach Startwert: Wird der Lauf abgebrochen, sind alle Stufen gleich weit
        Parallel.ForEach(Enumerable.Range(0, liste.Count).OrderBy(i => liste[i].Startwert).ToList(), new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Schalter("parallel") ?? "4") }, i =>
        {
            ergebnis[i] = Spielen(liste[i], json, jahre);
            if (Interlocked.Increment(ref fertig) % 20 == 0) Console.Error.WriteLine($"  {fertig}/{liste.Count}");
        });
        if (Schalter("csv") is { } datei) File.WriteAllText(datei, Tabelle(liste, ergebnis!));

        string Mittel(IEnumerable<double> x) => x.ToList() is { Count: > 0 } l ? l.Average().ToString("0", CultureInfo.InvariantCulture) : "–";
        string Streuung(IEnumerable<double> x) { var l = x.ToList(); var m = l.Average(); return Math.Sqrt(l.Sum(v => (v - m) * (v - m)) / Math.Max(1, l.Count - 1)).ToString("0", CultureInfo.InvariantCulture); }
        Console.WriteLine("| Karte | Rivalen | Stufe | Fahrt Werkstatt min | Haus min | Kern/Mauerring/Vorstadt % | Vermögen der Rivalen | Bankrott | Spieler: freie Stellen, beste (in der Stadt) min | als Letzter | Vermögen des Spielers |");
        Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var g in Enumerable.Range(0, liste.Count).GroupBy(i => liste[i] with { Startwert = 0 }))
        {
            var ki = g.SelectMany(i => ergebnis[i]!.Where(h => !h.Spieler)).ToList();
            var spieler = g.Select(i => ergebnis[i]!.Single(h => h.Spieler)).ToList();
            var letzte = spieler.Where(h => h.Platz == g.Key.Rivalen + 1).ToList();
            string Anteil(Lage l) => (100.0 * ki.Count(h => h.WerkstattLage == l) / ki.Count).ToString("0", CultureInfo.InvariantCulture);
            string Rest(List<Haus> x) => x.Count == 0 ? "–" : $"{Mittel(x.Select(h => (double)h.Frei))}, {Mittel(x.Select(h => (double)h.Beste))} ({Mittel(x.Select(h => (double)h.BesteInnen))})";
            string Geld(List<Haus> x) => string.Join(" / ", x[0].Vermoegen.Keys.Select(j => Mittel(x.Select(h => h.Vermoegen[j]))));
            Console.WriteLine($"| {g.Key.Karte} | {g.Key.Rivalen} | {g.Key.Staerke}:{g.Key.Zug.ToString(CultureInfo.InvariantCulture)} | {Mittel(ki.Select(h => (double)h.Fahrzeit))} ± {Streuung(ki.Select(h => (double)h.Fahrzeit))} "
                + $"| {Mittel(ki.Select(h => (double)h.HausMinuten))} | {Anteil(Lage.Kern)}/{Anteil(Lage.Mauerring)}/{Anteil(Lage.Vorstadt)} | {Geld(ki)} | {ki.Count(h => h.Bankrott)} von {ki.Count} "
                + $"| {Rest(spieler)} | {Rest(letzte)}, {letzte.Count} Partien | {Geld(spieler)} |");
        }
        return 0;
    }

    /// <summary>Jedes Haus als Zeile (für Auswertungen außerhalb).</summary>
    static string Tabelle(List<Aufbau> liste, List<Haus>[] ergebnis)
    {
        var t = new StringBuilder("karte,rivalen,staerke,zug,startwert,spieler,platz,beruf,hausMinuten,fahrzeit,meter,hausLage,werkstattLage,hausX,hausZ,werkstattX,werkstattZ,frei,beste,besteInnen,bankrott,vermoegen\n");
        for (var i = 0; i < liste.Count; i++)
            foreach (var h in ergebnis[i])
                t.Append(CultureInfo.InvariantCulture, $"{liste[i].Karte},{liste[i].Rivalen},{liste[i].Staerke},{liste[i].Zug},{liste[i].Startwert},{(h.Spieler ? 1 : 0)},{h.Platz},{h.Beruf},{h.HausMinuten},{h.Fahrzeit},{h.Meter:0.0},")
                    .Append(CultureInfo.InvariantCulture, $"{h.HausLage},{h.WerkstattLage},{h.HausOrt.X:0.0},{h.HausOrt.Z:0.0},{h.WerkstattOrt.X:0.0},{h.WerkstattOrt.Z:0.0},{h.Frei},{h.Beste},{h.BesteInnen},{(h.Bankrott ? 1 : 0)},")
                    .AppendJoin('/', h.Vermoegen.Values.Select(v => v.ToString("0", CultureInfo.InvariantCulture))).Append('\n');
        return t.ToString();
    }
}
