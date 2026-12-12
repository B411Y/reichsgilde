using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Haarfarbe je Figur für die Haar-Shader (Etappe H1, <c>game/assets/shader/haar_*.gdshader</c>): Zuordnung Aussehen bzw. Gene → Farbe und das Setzen als
/// <b>Instanzparameter</b> <c>haarfarbe</c> (linear) auf dem Haar-Netz einer Figur – kein globaler Parameter, zwei Köpfe in zwei Farben im selben Bild.
/// Die Darstellung liest den Kern nur: die Farbe kommt aus dem <see cref="FigurRezept"/> (Aussehen der Person, sonst „haar_helligkeit“ und „haar_rot“ des Erbguts).
/// </summary>
public static class HaarFarbe
{
    /// <summary>Name des Instanzparameters in allen Haar-Shadern.</summary>
    public const string Parameter = "haarfarbe";

    /// <summary>Graues Haar (wie <c>Stadtansicht.GrauesHaar</c>).</summary>
    public static readonly Color Grau = new(0.62f, 0.60f, 0.58f);

    /// <summary>Kopfhaarfarbe (sRGB) einer Figur: grau ab dem Greisenalter, sonst das Haar des Rezepts; „kahl“ ohne Farb-Gene fällt auf Mittelbraun.</summary>
    public static Color Kopfhaar(FigurRezept r)
    {
        if (r.Grau) return Grau;
        var haar = r.Haar != Haarfarbe.Kahl ? r.Haar : FigurenBaukasten.HaarAusGenen(r.Erbgut, r.Volk);
        return PortraetAnzeige.Farbe(haar);
    }

    /// <summary>Bartfarbe (sRGB): etwas dunkler als das Kopfhaar, mit „haar_rot“ röter; graues Haar bleibt grau (Regel wie <c>ProbeBartton</c>, Bartfarbe als eigener Wert folgt in H2).</summary>
    public static Color Bart(Color haar, Erbgut erbgut)
    {
        if (haar == Grau) return new Color(haar.R * 0.92f, haar.G * 0.92f, haar.B * 0.92f);
        var rot = erbgut.SichtbarerWert("haar_rot") / 255f;
        return new Color(Math.Min(1f, haar.R * (0.88f + 0.30f * rot)), haar.G * (0.76f - 0.10f * rot), haar.B * (0.68f - 0.14f * rot));
    }

    /// <summary>Die Farbe, wie die Shader sie erwarten: linear.</summary>
    public static Color Linear(Color srgb) => srgb.SrgbToLinear();

    /// <summary>Setzt die Haarfarbe (sRGB) als Instanzparameter auf dem Haar-Netz (oder der Decal-Fläche) dieser einen Figur.</summary>
    public static void Setzen(GeometryInstance3D netz, Color srgb) =>
        netz.SetInstanceShaderParameter(Parameter, Linear(srgb));
}
