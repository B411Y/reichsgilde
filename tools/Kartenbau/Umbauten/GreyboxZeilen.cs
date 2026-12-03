using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Umbauten;

// ═════════════════════════════════════════════════════════════════════════════
//  Greybox: keine festen Einwohner- und Kulissenplätze mehr (Häuserzeilen PR 4, Nutzer 21.11.2026)
//
//  Zwischen den Straßen gibt es nur Bauzonen; fest stehen nur Markt, Rathaus, Dom, Hafen und die Umlandbetriebe. Dieser Umbau löscht die
//  Einwohnerplätze (einwohnerplatz_ring, einwohnerplatz_vorstadt) und die Kulissenhäuser (kulisse_buergerhaus, leerstand) und rechnet die
//  Bauzonen aus dem Raster neu – ihre Flächen werden Bauland. Die Häuserzeilen rechnet der Kern (Stadtkarte.Fronten).
//  Aufruf: dotnet run --project tools/Kartenbau -- umbauen greybox-zeilen
// ═════════════════════════════════════════════════════════════════════════════

public sealed class GreyboxZeilen : Umbau
{
    public override string Kennung => "greybox-zeilen";
    public override string Karte => "greybox";
    public override string Beschreibung => "greybox – ohne Einwohner- und Kulissenplätze (Häuserzeilen); die Flächen werden Bauzonen aus dem Raster";

    /// <summary>Die Bausteine, die mit den Häuserzeilen aus den Karten verschwinden.</summary>
    public static readonly string[] Entfallen = { "einwohnerplatz_ring", "einwohnerplatz_vorstadt", "kulisse_buergerhaus", "leerstand" };

    public override void Anwenden(Kartenentwurf e, TextWriter aus)
    {
        var weg = e.Gebaeude.Where(g => Entfallen.Contains(g.Katalog)).Select(g => g.Kennung).ToList();
        foreach (var kennung in weg) e.Loeschen(kennung);
        aus.WriteLine($"   {weg.Count} Einwohner- und Kulissenplätze gelöscht");
        Befehle.BauzonenRechnen(e, aus);
    }
}
