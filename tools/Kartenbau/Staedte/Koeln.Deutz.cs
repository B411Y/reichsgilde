using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Staedte;

// Köln: die Südhälfte von Deutz (Wunsch des Nutzers vom 1.11.2026): zwei Gassen, an denen die Häuserzeilen stehen (seit 22.11.2026 aus den
// Bauzonen, vorher Kulissenhäuser), dahinter Gärten und Höfe – wie in einer kleinen Stadt um 1400, in der hinter den Häusern an der Gasse
// Kohl- und Krautgärten bis an die Mauer reichen.
//
//    • Urbanusgasse (nach St. Urban, der Pfarrkirche von Deutz; die Gasse ist erfunden): von der Freiheit am Brückenkopf nach Süden, dann
//      nach Osten.
//    • Abteigasse (nach der Abtei Deutz, erfunden): von der Freiheit vor dem Osttor nach Süden bis vor die Südmauer, eine Sackgasse.
//
// Die Gassen sind Wege der Klasse Gasse (Karren nehmen sie nur, wenn nichts anderes geht – sie zählen im Karrennetz doppelt).

public sealed partial class Koeln
{
    /// <summary>Die beiden Gassen der Deutzer Südhälfte; jede beginnt knapp jenseits der Freiheit, damit die Kreuzung im Netz hängt.</summary>
    private void DeutzerGassen()
    {
        Weg(Wegklasse.Gasse, "Urbanusgasse", P(134, 7), P(134, 28), P(149, 28));
        Weg(Wegklasse.Gasse, "Abteigasse", P(206, -2.2), P(206, 36));
    }

    /// <summary>Gärten und Höfe hinter den Häusern der Deutzer Südhälfte (Bodentexturen; Natur und Äcker wachsen in der Stadt nicht).</summary>
    private void DeutzerGaerten()
    {
        // Kraut- und Kohlgärten (umgegrabene Erde; Wiese zeigt die Stadtansicht in der Mauer als Lehm): an der Ostmauer neben der Abteigasse,
        // zwischen WB_Neumarkt3 und dem Haus an der Abteigasse, hinter ihm bis an die Südmauer
        // Dazu grünes Kraut auf den Beeten (Moos, etwas kleiner und weich): Erde allein hob sich nicht vom Lehm der Stadt ab (Kleinkram 2.11.2026)
        TexturFlaeche(Bodentextur.Erde, 208, 4, 210.5, 36, radius: 2);
        TexturFlaeche(Bodentextur.Erde, 192.5, 23, 194.5, 37, radius: 2);
        TexturFlaeche(Bodentextur.Erde, 197, 32, 204, 37, radius: 2);
        TexturFlaeche(Bodentextur.Moos, 208.3, 5, 210.2, 35, radius: 1.2, staerke: 0.85);
        TexturFlaeche(Bodentextur.Moos, 192.7, 24, 194.3, 36, radius: 1.2, staerke: 0.85);
        TexturFlaeche(Bodentextur.Moos, 197.5, 32.6, 203.5, 36.4, radius: 1.2, staerke: 0.85);
        // Höfe: am Ende der Abteigasse, zwischen den Häusern an der Urbanusgasse und WB_Neumarkt2
        TexturFlaeche(Bodentextur.Mist, 205, 33, 207, 36, radius: 1.5, staerke: 0.7);
        TexturFlaeche(Bodentextur.Mist, 149, 30, 150.5, 37, radius: 1.5, staerke: 0.7);
    }
}
