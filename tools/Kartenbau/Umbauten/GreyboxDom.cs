using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Umbauten;

// ═════════════════════════════════════════════════════════════════════════════
//  Greybox: der katholische Neubau-Dom steht in der Karte (Paket 3 der Dome, Nutzer 23.11.2026: „Flächen vergrößern statt stauchen,
//  außen fest je Karte – Greybox katholisch“)
//
//  Bisher trug die Greybox den alten Dom des Katalogs (dom, 12,5 × 30,2 m mit Versatz); den Neubau setzte nur die Startoption --neuerdom=1
//  an seine Stelle, und er ragte dort über die alte Fläche in das Nachbarhaus. Dieser Umbau
//    • tauscht den Baustein des Gebäudes „Dom“ gegen dom_katholisch (20 × 38 m, ohne Versatz) – Kennung, Name und Stelle in der Liste bleiben,
//    • rückt ihn auf die größere Fläche: Portal und Türme weiter nach Süden zur Westgasse, die Rückwand (Chor) vor der Ringgasse im Norden,
//      nach Westen vom Marktplatz weg (je 1 m Luft zu Westgasse, Ringgasse und Markt),
//    • führt die Domgasse vom Portal zur Westgasse nach und
//    • rechnet die Bauzonen aus dem Raster neu (die Fläche hinter dem alten Dom an der Ringgasse gehört jetzt zum Dom).
//  Aufruf: dotnet run --project tools/Kartenbau -- umbauen greybox-dom
// ═════════════════════════════════════════════════════════════════════════════

public sealed class GreyboxDom : Umbau
{
    public override string Kennung => "greybox-dom";
    public override string Karte => "greybox";
    public override string Beschreibung => "greybox – der katholische Neubau-Dom (dom_katholisch, 20 × 38 m) statt des alten Doms, Fläche vergrößert, Bauzonen neu";

    /// <summary>Kennung des Doms in der Greybox und der neue Baustein.</summary>
    public const string Dom = "Dom", Baustein = "dom_katholisch";

    /// <summary>
    /// Die neue Mitte der Fläche: x −33 … −13 (Markt bis −12, Ringgasse im Westen ab −36,5), z −35,5 … 2,5 (Ringgasse im Norden bis −36,5,
    /// Westgasse im Süden ab 3,5). Das Portal zeigt wie bisher nach Süden (Drehung 0).
    /// </summary>
    public const double X = -23, Z = -16.5;

    public override void Anwenden(Kartenentwurf e, TextWriter aus)
    {
        var dom = e.GebaeudeMit(Dom) ?? throw new InvalidOperationException("Die Greybox hat kein Gebäude „Dom“.");
        if (dom.Katalog == Baustein && dom.X == X && dom.Z == Z)
        {
            aus.WriteLine("   Der Dom ist schon der Neubau – nichts zu tun.");
            return;
        }
        e.BausteinSetzen(Dom, Baustein);
        e.Versetzen(Dom, X, Z, 0);
        aus.WriteLine($"   Dom: Baustein {Baustein}, Mitte {X} | {Z}, Fläche 20 × 38 m");
        // Die Domgasse führte vom alten Portal (x = −20) zur Westgasse; jetzt vom neuen Portal (Vorderkante bei z = 2,5) auf die Westgasse (z = 6)
        if (e.Wege.FirstOrDefault(w => w.Name == "Domgasse") is { } gasse)
        {
            e.WegLoeschen(gasse);
            e.WegAnlegen(Wegklasse.Gasse, new[] { new Kartenort(X, 2.5), new Kartenort(X, 6) }, glatt: false, name: "Domgasse", breite: gasse.Breite);
            aus.WriteLine($"   Domgasse: {X} | 2,5 bis {X} | 6");
        }
        Befehle.BauzonenRechnen(e, aus);
    }
}
