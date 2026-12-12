using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Tests;

/// <summary>
/// <see cref="Kartenentwurf.BausteinSetzen"/> (12.12.2026, für Paket 3 der Dome): tauscht den Baustein eines Gebäudes der Karte, ohne Kennung, Name,
/// Lage oder die Stelle in der Liste zu ändern – so wird aus dem Dom einer Karte der Neubau-Dom, und wer auf die Kennung verweist, merkt nichts.
/// </summary>
static class BausteinTauschTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Kartenentwurf Oeffnen(string kennung)
    {
        var e = Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte(kennung)), Katalog.Value);
        e.Daten = Daten.Value;
        return e;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baustein tauschen: Kennung, Name, Lage und Stelle in der Liste bleiben, die Fläche ist die des neuen Bausteins; Rückgängig; unbekannter Baustein und Natur werden abgewiesen", () =>
        {
            var e = Oeffnen("probestadt");
            var kirche = e.Gebaeude.First(g => g.Katalog == "dom_evangelisch"); // seit Köln P1 (K1) trägt die Probestadt den evangelischen Dom statt der Kirche
            var (kennung, name, x, z, drehung, stelle) = (kirche.Kennung, kirche.Name, kirche.X, kirche.Z, kirche.Drehung, e.Gebaeude.ToList().IndexOf(kirche));
            var vorher = e.ZuJson();
            e.BausteinSetzen(kennung, "dom_katholisch");
            var neu = e.GebaeudeMit(kennung)!;
            Pruefe.Gleich(("dom_katholisch", name, x, z, drehung, stelle), (neu.Katalog, neu.Name, neu.X, neu.Z, neu.Drehung, e.Gebaeude.ToList().IndexOf(neu)));
            Pruefe.Wahr(neu.Baustein is { Kennung: "dom_katholisch" } && neu.Groesse is (20, 38), $"Baustein {neu.Baustein?.Kennung}, Größe {neu.Groesse}");
            Pruefe.Wahr(e.ZuJson().Contains("\"katalog\": \"dom_katholisch\""), "geschrieben");
            Pruefe.Wahr(e.Rueckgaengig(), "Rückgängig");
            Pruefe.Gleich(vorher, e.ZuJson());
            // derselbe Baustein noch einmal: kein Schritt
            var schritte = e.Geschichte.KannRueckgaengig;
            e.BausteinSetzen(kennung, "dom_evangelisch");
            Pruefe.Gleich(schritte, e.Geschichte.KannRueckgaengig);
            Pruefe.Wirft(() => e.BausteinSetzen(kennung, "gibt_es_nicht"));
            Pruefe.Wirft(() => e.BausteinSetzen("gibt_es_nicht", "dom_katholisch"));
            Pruefe.Wirft(() => e.BausteinSetzen(kennung, "stadtmauer")); // eine Mauer steht nicht unter gebaeude
        });

        yield return ("Baustein tauschen: Wird aus einem Hafen ein Gebäude ohne Ufer, verschwindet sein Hafenbecken sofort; Rückgängig und ein anderer Ufer-Baustein bringen es wieder", () =>
        {
            // ein Fluss 16 m breit entlang z = 0, der Hafen am Nordufer mit dem Kai zum Wasser (wie HafenbeckenTests)
            var e = Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);
            e.FlussAnlegen(new[] { new Kartenort(-150, 0), new Kartenort(0, 0), new Kartenort(150, 0) }, "fluss", 16);
            var hafen = e.Setzen(Kartenentwurf.HafenKatalog, 20, -16, 180);
            var vorn = hafen.Lokal(0, -7.5); // zwischen Kaimauer und Wasser, wo ohne Becken das Ufer steht
            var imBecken = e.Gelaendeform.Hoehe(vorn.X, vorn.Z);
            Pruefe.Gleich(1, e.Gelaendeform.Wasser.Becken.Count);
            Pruefe.Wahr(imBecken < e.Gelaendeform.Wasser.Becken[0].Spiegel, $"Becken vor dem Kai: Boden {imBecken:F2}");
            // Hafen -> Kirche (kein Ufer-Baustein): Becken weg, das Ufer steht wieder
            e.BausteinSetzen(hafen.Kennung, "kirche");
            Pruefe.Gleich(0, e.Gelaendeform.Wasser.Becken.Count);
            Pruefe.Wahr(e.Gelaendeform.Hoehe(vorn.X, vorn.Z) > imBecken + 0.2, $"Ufer wieder da: Boden {e.Gelaendeform.Hoehe(vorn.X, vorn.Z):F2} (im Becken {imBecken:F2})");
            // Rückgängig: wieder ein Hafen mit Becken
            Pruefe.Wahr(e.Rueckgaengig(), "Rückgängig");
            Pruefe.Gleich(1, e.Gelaendeform.Wasser.Becken.Count);
            Pruefe.Ungefaehr(imBecken, e.Gelaendeform.Hoehe(vorn.X, vorn.Z), 1e-9);
            // Hafen -> Zollstelle (auch am Ufer): Es bleibt ein Becken
            e.BausteinSetzen(hafen.Kennung, "zollstelle");
            Pruefe.Gleich(1, e.Gelaendeform.Wasser.Becken.Count);
        });
    }
}
