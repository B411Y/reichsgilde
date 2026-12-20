using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Je Startwert dieselbe Messpartie zweimal. Im Vergleich fehlt die ganze Kette oder nur ihr Alarm (Teil 1).</summary>
static class Eimerkettenmessung
{
    private sealed class Bilanz
    {
        public int Braende, Spruenge, Ketten, MitSchaden;
        public long Minuten;
        public double Schaden;

        public void Erfassen(Reichsgilde.Core.Gefahren.Blitzeinschlag e, double schaden)
        {
            Braende++;
            if (e.IstUebersprung) Spruenge++;
            if (e.Kette != null) Ketten++;
            if (schaden > 0) MitSchaden++;
            Minuten += e.BrandEnde - e.Minute;
            Schaden += schaden;
        }
    }

    internal static string OhneKette(string json)
    {
        var daten = JsonNode.Parse(json)!;
        if (!daten["blitz"]!.AsObject().Remove("eimerkette"))
            throw new InvalidOperationException("blitz.eimerkette fehlt bereits in den Ausgangsdaten.");
        return daten.ToJsonString();
    }

    internal static string TeilEins(string json)
    {
        var daten = JsonNode.Parse(json)!;
        if (!daten["blitz"]!["eimerkette"]!.AsObject().Remove("alarm"))
            throw new InvalidOperationException("blitz.eimerkette.alarm fehlt in den Ausgangsdaten.");
        return daten.ToJsonString();
    }

    // Nur der erste Treffer in der eigenen Werkstatt. Diese Probe zählt weder Jahre noch Folgebrände.
    private static void Werkstaetten(Messquellen ohne, Messquellen mit, int anzahl)
    {
        Console.WriteLine("Karte | Kette | Treffer | Ketten | Minuten/Treffer | Gulden/Treffer");
        foreach (var karte in new[] { "greybox", "koeln" })
        foreach (var q in new[] { ohne, mit })
        {
            var b = new Bilanz();
            for (int i = 1; i <= anzahl; i++)
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = i * 101,
                    Siegbedingung = Siegbedingung.Endlos }, Wirtschaftsdaten.AusJson(q.Wirtschaft), new NeuePartie(Beruf: "Schmied"),
                    karte: Stadtkarte.AusJson(q.Karte(karte), Gebaeudekatalog.AusJson(q.Katalog)));
                sim.EntwicklerErlaubt = true;
                sim.Wirtschaft!.Blitz.Brandschaden += b.Erfassen;
                var treffer = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz("werkstatt"));
                if (!treffer.Erfolg) throw new InvalidOperationException(treffer.Meldung);
            }
            Console.WriteLine($"{karte} | {(q == mit ? "mit" : "ohne")} | {b.Braende} | {b.Ketten} | {(double)b.Minuten / anzahl:0.00} | {b.Schaden / anzahl:0.00}");
        }
    }

    public static int Erstellen(string[] args)
    {
        bool alarm = args.FirstOrDefault() == "alarm";
        if (alarm) args = args[1..];
        bool werkstatt = args.FirstOrDefault() == "werkstatt";
        int jahre = args.Length > 0 && !werkstatt ? int.Parse(args[0]) : 20;
        int anzahl = args.Length > 1 ? int.Parse(args[1]) : 20;
        var mit = new Messquellen();
        var ohne = new Messquellen(anpassen: alarm ? TeilEins : OhneKette);
        Console.WriteLine($"main {Balancingbericht.Git("merge-base HEAD origin/main")}, Stand {Balancingbericht.Git("rev-parse --short HEAD")}, " +
            $"Datenversion {Wirtschaftsdaten.AusJson(mit.Wirtschaft).Version}, Schmied, Startwerte 101 × 1 bis {anzahl}");
        if (alarm) Console.WriteLine("ohne = Teil 1, mit = Teil 3 (Alarm und Herkunft)");
        if (werkstatt)
        {
            Werkstaetten(ohne, mit, anzahl);
            return 0;
        }
        Console.WriteLine($"{jahre} Jahre je Partie");
        Console.WriteLine("Karte | Kette | Brände | Sprünge | Ketten | mit Schaden | Minuten | Gulden | Brände/Jahr | Sprünge/Jahr | Minuten/Jahr | Minuten/Brand | Gulden/Jahr");
        foreach (var karte in new[] { "greybox", "koeln" })
        {
            var bilanz = new Bilanz[anzahl * 2];
            int fertig = 0;
            Parallel.For(0, bilanz.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var a = new Messaufbau(karte, 101 * (1 + i / 2), jahre, Beruf: "Schmied");
                var b = bilanz[i] = new();
                var angemeldet = false;
                var ergebnis = Messpartie.Spielen(a, i % 2 == 0 ? ohne : mit, jeStunde: w =>
                {
                    if (angemeldet) return;
                    angemeldet = true;
                    w.Blitz.Brandschaden += b.Erfassen;
                });
                if (ergebnis.Fehler is { } fehler) throw new InvalidOperationException(fehler);
                var n = Interlocked.Increment(ref fertig);
                if (n % 4 == 0) Console.Error.WriteLine($"{karte} {n}/{bilanz.Length}");
            });
            foreach (var aktiv in new[] { false, true })
            {
                var werte = bilanz.Where((_, i) => (i % 2 == 1) == aktiv).ToArray();
                var braende = werte.Sum(b => b.Braende);
                var spruenge = werte.Sum(b => b.Spruenge);
                var minuten = werte.Sum(b => b.Minuten);
                var schaden = werte.Sum(b => b.Schaden);
                double zeit = anzahl * jahre;
                Console.WriteLine($"{karte} | {(aktiv ? "mit" : "ohne")} | {braende} | {spruenge} | {werte.Sum(b => b.Ketten)} | {werte.Sum(b => b.MitSchaden)} | " +
                    $"{minuten} | {schaden:0.00} | {braende / zeit:0.0000} | {spruenge / zeit:0.0000} | {minuten / zeit:0.00} | " +
                    $"{(double)minuten / Math.Max(1, braende):0.00} | {schaden / zeit:0.00}");
            }
        }
        return 0;
    }
}
