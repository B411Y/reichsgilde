using System.Text.Json.Nodes;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Je Startwert dieselbe Messpartie zweimal. Nur blitz.eimerkette fehlt im Vergleichslauf.</summary>
static class Eimerkettenmessung
{
    private sealed class Bilanz
    {
        public int Braende, Spruenge, Ketten, MitSchaden;
        public long Minuten;
        public double Schaden;
    }

    internal static string OhneKette(string json)
    {
        var daten = JsonNode.Parse(json)!;
        if (!daten["blitz"]!.AsObject().Remove("eimerkette"))
            throw new InvalidOperationException("blitz.eimerkette fehlt bereits in den Ausgangsdaten.");
        return daten.ToJsonString();
    }

    public static int Erstellen(string[] args)
    {
        int jahre = args.Length > 0 ? int.Parse(args[0]) : 20;
        int anzahl = args.Length > 1 ? int.Parse(args[1]) : 20;
        var mit = new Messquellen();
        var ohne = new Messquellen(anpassen: OhneKette);
        Console.WriteLine($"main {Balancingbericht.Git("rev-parse --short origin/main")}, Stand {Balancingbericht.Git("rev-parse --short HEAD")}, " +
            $"Datenversion {Wirtschaftsdaten.AusJson(mit.Wirtschaft).Version}, Schmied, {jahre} Jahre, Startwerte 101 × 1 bis {anzahl}");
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
                    w.Blitz.Brandschaden += (e, schaden) =>
                    {
                        b.Braende++;
                        if (e.IstUebersprung) b.Spruenge++;
                        if (e.Kette != null) b.Ketten++;
                        if (schaden > 0) b.MitSchaden++;
                        b.Minuten += e.BrandEnde - e.Minute;
                        b.Schaden += schaden;
                    };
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
