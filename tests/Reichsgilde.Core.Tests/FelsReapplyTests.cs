using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Felspinsel D4 („Reapply“ mit Zufallsreglern): „Neu verteilen“ an gewählten Stücken würfelt mit genau den Reglern des Streuens (Größe mit
/// Streuung, Einsinken mit Streuung, Neigung, Bereiche unter „Erweitert“). Jeder neue Wert liegt in seinem Bereich, gleiche Auswahl, gleicher
/// Pinsel und gleicher Startwert ergeben dieselbe Karte (deterministisch), ein Strg+Z stellt alles wieder her.
/// </summary>
static class FelsReapplyTests
{
    static string Datenordner => Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Datenordner, "katalog.json")));

    static Kartenort O(double x, double z) => new(x, z);

    /// <summary>Die Regler, wie sie in der Tafel stehen könnten: alle Zufallswerte des Streuens anders als die Vorgabe.</summary>
    static readonly Felspinsel Regler = new(Formen: new[] { "wand", "block", "platte" }, Radius: 20, Dichte: 0.3, Groesse: 1.6, Streuung: 0.3,
        Einsinken: 0.3, EinsinkenStreuung: 0.1, Neigung: 0.2, ZumHang: false, Boden: false,
        AchseX: new(0.7, 1.3), AchseY: new(1.2, 1.8), AchseZ: new(0.5, 0.9), Drehbereich: new(30, 60), Kippbereich: new(-20, -10),
        Rollbereich: new(5, 15), Versatzbereich: new(0.5, 1.5));

    /// <summary>Ebene Karte mit einem Strich aus Stücken mit Vorgabewerten (Größe 1, ohne Bereiche).</summary>
    static Kartenentwurf Gestreut()
    {
        var e = Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);
        e.FelsStreuen(new Felspinsel(Formen: new[] { "wand", "block", "platte" }, Radius: 20, Dichte: 0.3, Boden: false),
            Enumerable.Range(0, 9).Select(i => O(-80 + i * 20, 10)).ToList(), startwert: 5);
        return e;
    }

    static void Im(double wert, double von, double bis, string text) =>
        Pruefe.Wahr(wert >= von - 0.011 && wert <= bis + 0.011, $"{text}: {wert} liegt nicht in {von} … {bis}");

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Fels D4: Neu verteilen mit den Reglern des Streuens – jeder Wert liegt im Bereich seines Reglers", () =>
        {
            var e = Gestreut();
            Pruefe.Wahr(e.Felsen.Count >= 8, $"es wurde gestreut ({e.Felsen.Count})");
            var gewaehlt = e.Felsen.Where((_, i) => i % 2 == 0).ToList();
            e.FelsNeuWuerfeln(gewaehlt, Regler, Felswurf.Alle, startwert: 11);
            foreach (var f in gewaehlt)
            {
                Im(f.Massstab, Regler.GroesseMin, Regler.GroesseMax, "Maßstab aus Größe ± Streuung");
                Im(f.AchseX, 0.7, 1.3, "Breite");
                Im(f.AchseY, 1.2, 1.8, "Höhe");
                Im(f.AchseZ, 0.5, 0.9, "Tiefe");
                Im(f.KippenX, -20, -10, "Kippen");
                Im(f.KippenZ, 5, 15, "Rollen");
                Im(f.Versatz, 0.5, 1.5, "Höhenversatz");
                Im(f.Drehung, 30, 60, "Drehung (ebener Boden, ab Norden)");
                Im(f.Einsinken, 0.2, 0.4, "Einsinken ± Streuung");
            }
            Pruefe.Wahr(gewaehlt.Select(f => f.Massstab).Distinct().Count() > 1, "die Größen streuen");
            foreach (var f in e.Felsen.Where((_, i) => i % 2 == 1))
                Pruefe.Wahr(f.Massstab < 1.3 && f.AchseY == 1, "nicht gewählte Stücke bleiben, wie sie waren");
        }),

        ("Fels D4: Neu verteilen ist deterministisch – gleicher Pinsel und Startwert gleiche Datei, anderer Startwert andere, Strg+Z stellt sie her", () =>
        {
            string Lauf(int startwert, bool zurueck = false)
            {
                var e = Gestreut();
                e.FelsNeuWuerfeln(e.Felsen, Regler, Felswurf.Alle, startwert);
                if (zurueck) e.Rueckgaengig();
                return e.ZuJson();
            }
            Pruefe.Gleich(Lauf(11), Lauf(11), "zweimal derselbe Wurf");
            Pruefe.Wahr(Lauf(11) != Lauf(12), "ein anderer Startwert würfelt anders");
            Pruefe.Gleich(Gestreut().ZuJson(), Lauf(11, zurueck: true), "Strg+Z: wieder die gestreute Karte");
        }),

        ("Fels D4: Nur die angehakten Werte ändern sich (Häkchen Größe allein lässt Achsen, Kippen und Höhe)", () =>
        {
            var e = Gestreut();
            string Werte() => string.Join(";", e.Felsen.Select(f => $"{f.AchseY}|{f.KippenX}|{f.Versatz}|{f.Einsinken}"));
            var vorher = Werte();
            e.FelsNeuWuerfeln(e.Felsen, Regler, Felswurf.Groesse, startwert: 3);
            Pruefe.Gleich(vorher, Werte(), "nur die Größe neu");
            Pruefe.Wahr(e.Felsen.All(f => f.Massstab >= Regler.GroesseMin - 0.011), "Größe aus dem Regler");
        }),
    };
}
