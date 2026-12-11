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
            var kirche = e.Gebaeude.First(g => g.Katalog == "kirche");
            var (kennung, name, x, z, drehung, stelle) = (kirche.Kennung, kirche.Name, kirche.X, kirche.Z, kirche.Drehung, e.Gebaeude.ToList().IndexOf(kirche));
            var vorher = e.ZuJson();
            e.BausteinSetzen(kennung, "dom_evangelisch");
            var neu = e.GebaeudeMit(kennung)!;
            Pruefe.Gleich(("dom_evangelisch", name, x, z, drehung, stelle), (neu.Katalog, neu.Name, neu.X, neu.Z, neu.Drehung, e.Gebaeude.ToList().IndexOf(neu)));
            Pruefe.Wahr(neu.Baustein is { Kennung: "dom_evangelisch" } && neu.Groesse is (20, 38), $"Baustein {neu.Baustein?.Kennung}, Größe {neu.Groesse}");
            Pruefe.Wahr(e.ZuJson().Contains("\"katalog\": \"dom_evangelisch\""), "geschrieben");
            Pruefe.Wahr(e.Rueckgaengig(), "Rückgängig");
            Pruefe.Gleich(vorher, e.ZuJson());
            // derselbe Baustein noch einmal: kein Schritt
            var schritte = e.Geschichte.KannRueckgaengig;
            e.BausteinSetzen(kennung, "kirche");
            Pruefe.Gleich(schritte, e.Geschichte.KannRueckgaengig);
            Pruefe.Wirft(() => e.BausteinSetzen(kennung, "gibt_es_nicht"));
            Pruefe.Wirft(() => e.BausteinSetzen("gibt_es_nicht", "dom_evangelisch"));
            Pruefe.Wirft(() => e.BausteinSetzen(kennung, "stadtmauer")); // eine Mauer steht nicht unter gebaeude
        });
    }
}
