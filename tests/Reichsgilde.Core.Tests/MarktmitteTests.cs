using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>Die Mitte des Marktplatzes mit Ringfahrbahn: kein Wagen fährt über den groben Stein, die Grenze ist eine glatte, geschlossene Linie.</summary>
static class MarktmitteTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static Stadtkarte Karte(string name) => Stadtkarte.AusJson(File.ReadAllText(Datenpfad.Karte(name)), Katalog.Value);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktmitte: Am Heumarkt fährt kein Pferdewagen über den groben Stein, die Grenze liegt dicht an der Fahrbahn", () =>
        {
            var karte = Karte("koeln");
            var m = Marktmitte.Fuer(karte)!;
            var platz = Marktring.Fuer(karte)!.Platz;
            Pruefe.Wahr(m.AbstandBei(platz.Punkt[0], platz.Punkt[1]) > 5, "die Platzmitte gehört zur Mitte");
            var naechster = double.MinValue;
            foreach (var r in Marktring.Fuer(karte)!.Befahren())
                for (var k = 0; k < r.Count; k++)
                {
                    var (p, q) = (r[k], r[(k + 1) % r.Count]);
                    for (var t = 0.0; t < 1; t += 0.1) naechster = Math.Max(naechster, m.AbstandBei(p.X + t * (q.X - p.X), p.Z + t * (q.Z - p.Z)));
                }
            Pruefe.Wahr(naechster is < -0.2 and > -0.4, $"nächste Stelle eines Wagens: {naechster:0.00} m bis zur Grenze (dazwischen liegen die Randsteine, 0,28 m)");
            Pruefe.Wahr(m.Flaeche is > 290 and < 340, $"Fläche {m.Flaeche:0} m²");
        }),

        ("Marktmitte: Die Grenze ist geschlossen und glatt, die Stelle auf ihr läuft einmal herum", () =>
        {
            var m = Marktmitte.Fuer(Karte("koeln"))!;
            Pruefe.Wahr(m.Umfang * m.Umfang / m.Flaeche < 15, $"Umfang {m.Umfang:0.0} m für {m.Flaeche:0} m²: keine Zacken (Kreis 12,6)");
            for (var j = 0; j < m.Hoehe; j++)
                for (var i = 0; i < m.Breite; i++)
                {
                    var d = m.Abstand[j * m.Breite + i];
                    if (i == 0 || j == 0 || i == m.Breite - 1 || j == m.Hoehe - 1) Pruefe.Wahr(d < 0, "am Rand des Platzes liegt nie die Mitte");
                    if (i + 1 < m.Breite && Math.Abs(d) < Marktmitte.Genau - 0.5) Pruefe.Wahr(Math.Abs(m.Abstand[j * m.Breite + i + 1] - d) < Marktmitte.Zelle + 1e-4, "ein Abstand ändert sich höchstens um den Weg");
                    if (i + 1 < m.Breite && Math.Abs(d) < 0.5)
                    {
                        var s = Math.Abs(m.Lauf[j * m.Breite + i + 1] - m.Lauf[j * m.Breite + i]);
                        Pruefe.Wahr(Math.Min(s, m.Umfang - s) < 0.4, $"Stelle auf der Grenze springt um {s:0.00} m");
                    }
                }
        }),

        ("Marktmitte: Ein anderer Ringplatz (drei Straßen) bekommt seine Mitte ohne Handarbeit", () =>
        {
            var karte = Ringpruefkarte.Karte;
            var m = Marktmitte.Fuer(karte)!;
            var platz = Marktring.Fuer(karte)!.Platz;
            Pruefe.Wahr(m.Flaeche > 250 && m.AbstandBei(platz.Punkt[0], platz.Punkt[1]) > 5, $"Fläche {m.Flaeche:0} m²");
        }),

        ("Marktmitte: Ein Platz ohne Ringfahrbahn hat keine, dieselbe Karte rechnet immer dasselbe", () =>
        {
            Pruefe.Wahr(Marktmitte.Fuer(Karte("greybox")) is null && Marktmitte.Fuer(null) is null, "ohne Ringfahrbahn keine Mitte");
            var (a, b) = (Marktmitte.Fuer(Karte("koeln"))!, Marktmitte.Fuer(Karte("koeln"))!);
            Pruefe.Wahr(!ReferenceEquals(a, b) && a.Abstand.SequenceEqual(b.Abstand) && a.Lauf.SequenceEqual(b.Lauf), "zweimal gerechnet, zweimal gleich");
        }),

        ("Kartenwerkstatt: Q und E drehen den Marktplatz mit Ringfahrbahn je Druck um 90 Grad, auch mit Alt; viermal ist einmal herum", () =>
        {
            var e = Reichsgilde.Core.Kartenwerkstatt.Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte("koeln")), Katalog.Value);
            var platz = e.Gebaeude.First(g => g.Katalog == Stadtkarte.MarktringKatalog);
            foreach (var frei in new[] { false, true })
                foreach (var (richtung, folge) in new[] { (1, new[] { 90.0, 180, 270, 0 }), (-1, new[] { 270.0, 180, 90, 0 }) })
                    foreach (var soll in folge)
                    {
                        e.Drehen(platz.Kennung, Reichsgilde.Core.Kartenwerkstatt.Kartenraster.Tastendrehung(platz.Katalog, platz.Drehung, richtung, frei));
                        Pruefe.Gleich(soll, platz.Drehung, $"Richtung {richtung}, Alt {frei}");
                    }
        }),

        ("Marktmitte: In der Kartenwerkstatt wandert sie mit dem versetzten Platz, Rückgängig bringt sie zurück", () =>
        {
            var e = Reichsgilde.Core.Kartenwerkstatt.Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte("koeln")), Katalog.Value);
            var platz = e.Gebaeude.First(g => g.Katalog == Stadtkarte.MarktringKatalog);
            var (x, z) = (platz.X, platz.Z);
            var vorher = Marktmitte.Fuer(e.Marktkarte())!;
            var echt = Marktmitte.Fuer(Karte("koeln"))!;
            Pruefe.Wahr(vorher.Abstand.SequenceEqual(echt.Abstand), "die kleine Karte rechnet dieselbe Mitte wie die ganze");
            Pruefe.Gleich(3, e.Marktkarte()!.Marktplaetze.Count(), "alle Plätze sind dabei");
            e.Versetzen(platz.Kennung, x + 12, z - 6, platz.Drehung);
            var neu = Marktmitte.Fuer(e.Marktkarte())!;
            Pruefe.Wahr(neu.AbstandBei(x + 12, z - 6) > 5 && neu.Flaeche > 250, $"Fläche {neu.Flaeche:0} m²");
            Pruefe.Wahr(Math.Abs(neu.X0 - vorher.X0 - 12) < 2 && Math.Abs(neu.Z0 - vorher.Z0 + 6) < 2, $"um {neu.X0 - vorher.X0:0.0}/{neu.Z0 - vorher.Z0:0.0} m gewandert");
            Pruefe.Wahr(Math.Abs(neu.Flaeche - vorher.Flaeche) < 40, $"dieselbe Form: {neu.Flaeche:0} statt {vorher.Flaeche:0} m²");
            e.Versetzen(platz.Kennung, x, z, platz.Drehung + 90);
            Pruefe.Wahr(Marktmitte.Fuer(e.Marktkarte())!.AbstandBei(x, z) > 5, "auch gedreht");
            e.Rueckgaengig();
            e.Rueckgaengig();
            Pruefe.Wahr(Marktmitte.Fuer(e.Marktkarte())!.Abstand.SequenceEqual(vorher.Abstand), "Rückgängig");
        }),
    };
}
