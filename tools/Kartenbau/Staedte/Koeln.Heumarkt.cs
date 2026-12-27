using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Staedte;

// Der Heumarkt als Marktplatz mit Ringfahrbahn (HM-1 vom 25.12.2026) westlich der Rheingasse (HM-10 vom 27.12.2026): Platz x -2 bis 34, z 78,5 bis
// 116,5. Pferdewagen fahren eine Einbahnrunde um die Stände und halten in vier langen Halten, Handkarren halten in Buchten vor der Platzkante.
// Karren kommen durch die Salzgasse (Norden) und den Filzengraben (Süden). Beide Straßen laufen genau auf die Platzmitte zu und sind auf 16 m
// gerade: Es genügen die Vorgaben des Kerns für Spuren, Schwenks und Haltebuchten. Zu Fuß geht es auch durch den Malzbüchel und von der Rheingasse.
public sealed partial class Koeln
{
    private const double HeumarktX = 16, HeumarktZ = 97.5;
    private const double HeumarktNordkante = HeumarktZ - 19, HeumarktSuedkante = HeumarktZ + 19, HeumarktWestkante = HeumarktX - 18;
    /// <summary>Hier enden beide Mauern am Rhein (bis 27.12.2026 x = 50): Sie decken auch die Bauplätze zwischen Rheingasse und Ufer (HM-11).</summary>
    private const double MauerendeX = 57;

    private void HeumarktStrassen()
    {
        Weg(Wegklasse.Haupt, "Salzgasse", P(HeumarktX, 57), P(HeumarktX, HeumarktNordkante));             // von der Bayenstraße
        Weg(Wegklasse.Haupt, "Filzengraben", P(HeumarktX, HeumarktSuedkante), P(HeumarktX, 137.77));      // vom Kartäuserwall
        Weg(Wegklasse.Gasse, "Malzbüchel", P(-13.6, HeumarktZ), P(HeumarktWestkante, HeumarktZ));         // von der Severinstraße, zu Fuß
        // Die Rheingasse läuft 0,5 m neben dem Pflaster vorbei: Ohne diese drei Meter gingen Fußgänger und Streife den ganzen Weg außen herum
        Weg(Wegklasse.Gasse, "Malzbüchel Ost", P(RheinX, HeumarktZ), P(HeumarktX + 18, HeumarktZ));
    }

    private void HeumarktAnschliessen() => E.MarktAnschliessen(MarktSued.Kennung, new List<Marktanschluss>
    {
        new() { Seite = "nord", Weg = "Salzgasse", Achse = [HeumarktX, HeumarktX], Einfahrt = [15.75, -6.5], Ausfahrt = [-15.75, -6.5] },
        new() { Seite = "sued", Weg = "Filzengraben", Achse = [HeumarktX, HeumarktX], Einfahrt = [-15.75, 6.5], Ausfahrt = [15.75, 6.5] },
    });
}
