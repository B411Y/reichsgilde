using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Felspinsel P3c: Randabstand beim Aussparen. Mit „AussparenRand“ bleiben gestreute Stücke so viele Meter weiter von Gebäuden und Wegen weg;
/// 0 ist wie P3b (alte Striche gleich), der Wert wird begrenzt.
/// </summary>
static class FelsRandabstandTests
{
    static string Datenordner => Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Datenordner, "katalog.json")));

    static Kartenort O(double x, double z) => new(x, z);

    static Kartenentwurf Strasse(out EntwurfGebaeude haus, out EntwurfWeg weg)
    {
        var e = Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);
        haus = e.Setzen("werkstattplatz", -30, 0);
        weg = e.WegAnlegen(Wegklasse.Land, new[] { O(-80, 40), O(80, 40) }, glatt: false, einrasten: false);
        return e;
    }

    static readonly Kartenort[] Strich = Enumerable.Range(0, 11).Select(i => O(-70 + i * 14, 20)).ToArray();

    static Felspinsel Streu(double rand) => new(Formen: new[] { "block", "platte" }, Radius: 14, Dichte: 0.6, Boden: false, Aussparen: true, AussparenRand: rand);

    /// <summary>Kleinster Abstand der Grundfläche eines Stücks zum Weg (Rand zu Rand) und zum Haus.</summary>
    static double AbstandWeg(EntwurfFels f, EntwurfWeg weg) => Kartengeometrie.AbstandLinie(O(f.X, f.Z), weg.Verlauf) - f.Radius - weg.BreiteWirksam / 2;

    static double AbstandHaus(EntwurfFels f, EntwurfGebaeude haus)
    {
        var p = O(f.X, f.Z);
        var ecken = haus.Ecken();
        return Kartengeometrie.ImVieleck(p, ecken) ? -1 : Kartengeometrie.Strecken(ecken).Min(s => Kartengeometrie.AbstandStrecke(p, s.A, s.B)) - f.Radius;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Fels P3c: Mit Randabstand 6 m bleibt jedes gestreute Stück mindestens 6 m von Weg und Haus weg; ohne Rand stehen welche näher (Gegenprobe)", () =>
        {
            var e = Strasse(out var haus, out var weg);
            e.FelsStreuen(Streu(6), Strich, startwert: 7);
            Pruefe.Wahr(e.Felsen.Count > 10, $"es wurde gestreut ({e.Felsen.Count})");
            Pruefe.Wahr(e.Felsen.All(f => AbstandWeg(f, weg) >= 6 - 0.1), "alle mindestens 6 m vom Weg");
            Pruefe.Wahr(e.Felsen.All(f => AbstandHaus(f, haus) >= 6 - 0.1), "alle mindestens 6 m vom Haus");
            var e0 = Strasse(out var haus0, out var weg0);
            e0.FelsStreuen(Streu(0), Strich, startwert: 7);
            Pruefe.Wahr(e0.Felsen.Any(f => AbstandWeg(f, weg0) < 6 - 0.1 || AbstandHaus(f, haus0) < 6 - 0.1), "Gegenprobe: ohne Rand stehen welche näher als 6 m");
            Pruefe.Wahr(e0.Felsen.Count > e.Felsen.Count, "ohne Rand mehr Stücke");
        }),
        ("Fels P3c: Randabstand 0 entspricht dem Strich ohne Angabe (Vorgabe = 0); ein Wert über dem Höchstwert wird begrenzt, ein negativer wird 0", () =>
        {
            string Lauf(Felspinsel p)
            {
                var e = Strasse(out _, out _);
                e.FelsStreuen(p, Strich, startwert: 7);
                return e.ZuJson();
            }
            var vorgabe = new Felspinsel(Formen: new[] { "block", "platte" }, Radius: 14, Dichte: 0.6, Boden: false, Aussparen: true);
            Pruefe.Gleich(Lauf(vorgabe), Lauf(Streu(0)), "Rand 0 = Pinsel ohne Angabe");
            Pruefe.Wahr(Lauf(Streu(0)) != Lauf(Streu(6)), "…und Rand 6 gibt eine andere Datei (die Probe prüft etwas)");
            Pruefe.Gleich(Felspinsel.AbstandMax, Streu(500).Begrenzt().AussparenRand, "über dem Höchstwert begrenzt");
            Pruefe.Gleich(0.0, Streu(-3).Begrenzt().AussparenRand, "negativ wird 0");
        }),
        ("Fels P3c: Fläche füllen mit Rand 6 – Einfach und Voreinstellungen (über MitPinsel) halten 6 m von Weg und Haus", () =>
        {
            var kreis = Felsflaeche.Kreis(O(-30, 20), 60);
            void Pruefen(string was, Felsfuellung fuellung, double rand)
            {
                var e = Strasse(out var haus, out var weg);
                e.FelsFuellen(fuellung, kreis, startwert: 5);
                Pruefe.Wahr(e.Felsen.Count > 5, $"{was}: es wurde gefüllt ({e.Felsen.Count})");
                if (rand > 0)
                {
                    Pruefe.Wahr(e.Felsen.All(f => AbstandWeg(f, weg) >= rand - 0.1), $"{was}: alle mindestens {rand} m vom Weg");
                    Pruefe.Wahr(e.Felsen.All(f => AbstandHaus(f, haus) >= rand - 0.1), $"{was}: alle mindestens {rand} m vom Haus");
                }
                else
                    Pruefe.Wahr(e.Felsen.Any(f => AbstandWeg(f, weg) < 6 - 0.1 || AbstandHaus(f, haus) < 6 - 0.1), $"{was}: Gegenprobe ohne Rand, es stehen welche näher als 6 m");
            }
            var bloecke = new Felspinsel(Formen: new[] { "block", "platte" }, Dichte: 0.4, Boden: false, Aussparen: true);
            Pruefen("Einfach Rand 6", Felsfuellung.Einfach(bloecke with { AussparenRand = 6 }), 6);
            Pruefen("Einfach Rand 0", Felsfuellung.Einfach(bloecke), 0);
            foreach (var v in Felsfuellung.Voreinstellungen)
            {
                var p = new Felspinsel(Boden: false, Aussparen: true, AussparenRand: 6);
                Pruefen($"{v.Name} Rand 6", v.MitPinsel(p), 6);
                Pruefen($"{v.Name} Rand 0", v.MitPinsel(p with { AussparenRand = 0 }), 0);
            }
        }),
        ("Fels P3c: Ohne Aussparen wirkt der Randabstand nicht", () =>
        {
            var e = Strasse(out _, out _);
            e.FelsStreuen(Streu(6) with { Aussparen = false }, Strich, startwert: 7);
            var e2 = Strasse(out _, out _);
            e2.FelsStreuen(Streu(0) with { Aussparen = false }, Strich, startwert: 7);
            Pruefe.Gleich(e2.ZuJson(), e.ZuJson(), "ohne Aussparen derselbe Strich");
        }),
    };
}
