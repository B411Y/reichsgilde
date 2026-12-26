using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Bauen;

/// <summary>Der alte Stadtplan unter dem Würfelbrett (<c>game/scripts/Stadtplanzeichnung.cs</c>, <c>Planblatt.cs</c>): Er entsteht aus jeder Karte und zeigt, was sie ausmacht.</summary>
static class StadtplanTests
{
    private const int Breite = 768, Hoehe = 522; // klein, damit es schnell geht; gezeichnet wird dasselbe

    private static IReadOnlyList<IReadOnlyList<Vector2>> Name => new[] { new Vector2[] { new(0, 0), new(60, 0), new(60, -40), new(0, -40) } };

    private static Stadtkarte Karte(string kennung) => Stadtkarte.AusDatei(Datenpfad.Karte(kennung));

    private static void JedeKarteBekommtIhrenPlan()
    {
        foreach (var kennung in new[] { "koeln", "probestadt", "greybox", "messstadt" })
        {
            var karte = Karte(kennung);
            var plan = new Stadtplanzeichnung(karte, Breite, Hoehe);
            void Drauf(string was, double x, double z)
            {
                var s = plan.Stelle(x, z);
                Pruefe.Wahr(s.X is > 0.03f and < 0.97f && s.Y is > 0.03f and < 0.97f, $"{kennung}: {was} liegt nicht auf dem Plan ({s})");
            }
            foreach (var m in karte.Mauern)
            {
                foreach (var p in m.Linie) Drauf(m.Name, p[0], p[1]);
                foreach (var t in m.Tore) Drauf(t.Name, t.Punkt[0], t.Punkt[1]);
            }
            foreach (var g in karte.Gebaeude.Where(g => g.Katalog == Stadtkarte.MarktKatalog || g.Katalog.Contains("dom") || g.Katalog.Contains("rathaus"))) Drauf(g.Name, g.Punkt[0], g.Punkt[1]);
            if (karte.Kamera is { } k) Drauf("der erste Blick auf die Stadt", k.Punkt[0], k.Punkt[1]);

            var bild = plan.Zeichnen(Name);
            Pruefe.Gleich(Breite * Hoehe * 3, bild.Length);
            Pruefe.Wahr(plan.Tintenanteil is > 0.02 and < 0.3, $"{kennung}: Tinte auf {plan.Tintenanteil:P1} des Blattes");
            Pruefe.Wahr(bild.AsSpan().SequenceEqual(new Stadtplanzeichnung(karte, Breite, Hoehe).Zeichnen(Name)), $"{kennung}: dieselbe Karte gibt nicht denselben Plan");
        }
    }

    private static void WasserIstBlauUndNurAufKartenMitWasser()
    {
        static double Blau(byte[] bild)
        {
            var zahl = 0;
            for (var i = 0; i < bild.Length; i += 3) if (bild[i] < 0.93 * bild[i + 1] && bild[i + 2] > 0.93 * bild[i + 1]) zahl++; // wenig Rot, viel Grün und Blau; Laub hat wenig Blau
            return zahl / (bild.Length / 3.0);
        }
        Pruefe.Wahr(Blau(new Stadtplanzeichnung(Karte("koeln"), Breite, Hoehe).Zeichnen()) > 0.05, "der Rhein fehlt auf dem Plan von Köln");
        Pruefe.Wahr(Blau(new Stadtplanzeichnung(Karte("messstadt"), Breite, Hoehe).Zeichnen()) < 0.03, "die Messstadt hat kein Wasser");
    }

    private static void AuchEineFastLeereKarteBekommtEinenPlan()
    {
        var katalog = Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(Datenpfad.Karte("koeln")));
        foreach (var (was, inhalt) in new[]
        {
            ("nichts", ""),
            ("nur ein Weg", ",\"wege\":[{\"name\":\"Weg\",\"klasse\":\"land\",\"linie\":[[-100,0],[100,20]]}]"),
            ("nur eine Mauer ohne Tor", ",\"mauern\":[{\"name\":\"Mauer\",\"linie\":[[-40,-30],[40,-30],[40,30],[-40,30]],\"geschlossen\":true,\"tore\":[]}]"),
            ("eine weite Stadt", ",\"mauern\":[{\"name\":\"Mauer\",\"linie\":[[-900,-700],[900,-700],[900,700],[-900,700]],\"geschlossen\":true,\"tore\":[{\"name\":\"Tor\",\"punkt\":[900,0]}]}]"),
        })
        {
            var karte = Stadtkarte.AusJson("{\"format\":2,\"kennung\":\"leer\",\"stadt\":\"Leer\",\"groesse\":[2000,2000]" + inhalt + "}", katalog);
            var plan = new Stadtplanzeichnung(karte, Breite, Hoehe);
            plan.Zeichnen(Name);
            Pruefe.Wahr(plan.Tintenanteil > 0.005, $"{was}: der Rahmen und der Name stehen da");
            Pruefe.Wahr(plan.Ausschnitt.Breite is > 50 and < 6000, $"{was}: der Ausschnitt ist {plan.Ausschnitt.Breite:0} m breit");
        }
    }

    private static void FlaechenDeckenGenau()
    {
        var blatt = new Planblatt(200, 120) { Zittern = 0 };
        blatt.Schwarz(new[] { new Vector2[] { new(10.25f, 10.5f), new(90.75f, 14), new(70, 80.25f), new(20, 60) } }, 1, false);
        // Fläche nach der Gaußschen Formel
        var p = new Vector2[] { new(10.25f, 10.5f), new(90.75f, 14), new(70, 80.25f), new(20, 60) };
        var flaeche = Math.Abs(Enumerable.Range(0, 4).Sum(i => p[i].X * p[(i + 1) % 4].Y - p[(i + 1) % 4].X * p[i].Y)) / 2;
        Pruefe.Wahr(Math.Abs(blatt.Tintenanteil * 200 * 120 - flaeche) < flaeche * 0.01, $"gedeckt {blatt.Tintenanteil * 200 * 120:0}, Fläche {flaeche:0}");

        // Ein Loch (wie im „o“) bleibt frei
        var ring = new Planblatt(100, 100) { Zittern = 0 };
        ring.Schwarz(new[] { new Vector2[] { new(10, 10), new(90, 10), new(90, 90), new(10, 90) }, new Vector2[] { new(30, 30), new(30, 70), new(70, 70), new(70, 30) } }, 1, false);
        Pruefe.Wahr(ring.TinteIn(new(35, 35), new(65, 65)) < 0.01 && ring.TinteIn(new(12, 12), new(28, 88)) > 0.99, "das Loch im Buchstaben bleibt frei");
    }

    private static void WasUeberDenRandRagtSchadetNicht()
    {
        var blatt = new Planblatt(64, 48);
        var weit = new Vector2[] { new(-500, -300), new(700, -20), new(30, 900) };
        blatt.Flaeche(weit, new Planfarbe(0.5f, 0.5f, 0.5f));
        blatt.Schwarz(new[] { weit });
        blatt.Strich(weit, 4, 1, true);
        blatt.Pinsel(weit, 30, new Planfarbe(0.5f, 0.6f, 0.7f), 1);
        blatt.Schraffur(weit, new(1, 1), 40, 2);
        blatt.Frei(weit);
        blatt.Flaeche(new Vector2[] { new(200, 200), new(300, 200), new(250, 300) }, new Planfarbe(0, 0, 0)); // ganz daneben
        blatt.Altern(new Planfarbe(0.8f, 0.7f, 0.5f), new[] { 0.5f }, new[] { 0.5f });
        Pruefe.Gleich(64 * 48 * 3, blatt.Rgb().Length);
    }

    private static void BuchstabenKommenAusDenKurvenDerSchrift()
    {
        // Ein Kreis aus acht Stützpunkten ohne einen Punkt auf der Linie dazwischen, wie ihn Schriftdateien speichern
        var punkte = new List<Vector3> { new(10, 0, 1) };
        for (var i = 0; i < 8; i++)
        {
            var a = MathF.Tau * (i + 0.5f) / 8;
            punkte.Add(new Vector3(MathF.Cos(a) * 10.82f, MathF.Sin(a) * 10.82f, 0));
        }
        var kreis = Planblatt.Buchstabe(punkte);
        Pruefe.Wahr(kreis.All(p => Math.Abs(p.Length() - 10) < 0.25f), $"Halbmesser {kreis.Min(p => p.Length())} bis {kreis.Max(p => p.Length())}");
        Pruefe.Wahr(kreis.Count > 40, "die Kurve ist fein genug geteilt");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Stadtplan: Jede Karte bekommt ihren Plan, mit Mauern, Toren, Märkten, Dom und Rathaus, immer denselben", JedeKarteBekommtIhrenPlan);
        yield return ("Stadtplan: Wasser ist blau, und nur auf Karten mit Wasser", WasserIstBlauUndNurAufKartenMitWasser);
        yield return ("Stadtplan: Auch eine fast leere oder sehr weite Karte bekommt einen Plan", AuchEineFastLeereKarteBekommtEinenPlan);
        yield return ("Stadtplan: Flächen decken genau, Löcher in Buchstaben bleiben frei", FlaechenDeckenGenau);
        yield return ("Stadtplan: Was über den Blattrand ragt, schadet nicht", WasUeberDenRandRagtSchadetNicht);
        yield return ("Stadtplan: Die Buchstaben folgen den Kurven der Schriftdatei", BuchstabenKommenAusDenKurvenDerSchrift);
    }
}
