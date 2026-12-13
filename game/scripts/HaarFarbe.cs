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

    // Prüftöne für --editorbart und die Vergleichsreihe von --haartest, alle im Rahmen der Zwerge.
    public static readonly Bartfarbe Dunkelbraun = new(75, 95);
    public static readonly Bartfarbe Rot = new(110, 207);
    public static readonly Bartfarbe Blond = new(175, 0);

    // sRGB-Stützstellen für die Vorschau ohne Filmic. Kinn des R9 im H3-Bild bei k_diffuse 2,0:
    // Dunkelbraun 74/30/18 statt 98/47/22 in der Werkstatt. Braun vor allem in Grün anheben,
    // Kupfer und Blond mit kleineren Kanalabständen mischen, statt alle Strähnen heller zu beleuchten.
    // Die Helligkeit bestimmt die Zeile, der Rotanteil den Übergang von Asch zu Kupfer.
    private static readonly (int Hell, Color Asch, Color Kupfer)[] Naturtoene =
    {
        (0,   new(0.20f, 0.18f, 0.16f), new(0.26f, 0.16f, 0.12f)),
        (75,  new(0.46f, 0.34f, 0.24f), new(0.59f, 0.28f, 0.13f)),
        (110, new(0.56f, 0.45f, 0.32f), new(0.61f, 0.35f, 0.21f)),
        (175, new(0.70f, 0.62f, 0.48f), new(0.70f, 0.48f, 0.32f)),
        (255, new(0.84f, 0.80f, 0.71f), new(0.82f, 0.66f, 0.50f)),
    };

    /// <summary>Dieselbe Farbtafel für Kopfhaar, Bart, Haut-Decal und Zöpfe. Erst im Bart-Baustein wird linearisiert.</summary>
    public static Color AusWerten(Bartfarbe wert)
    {
        var i = 1;
        while (i < Naturtoene.Length - 1 && wert.Helligkeit > Naturtoene[i].Hell) i++;
        var a = Naturtoene[i - 1];
        var b = Naturtoene[i];
        var t = (wert.Helligkeit - a.Hell) / (float)(b.Hell - a.Hell);
        return a.Asch.Lerp(b.Asch, t).Lerp(a.Kupfer.Lerp(b.Kupfer, t), wert.Rot / 255f);
    }

    /// <summary>Kopfhaarfarbe (sRGB) einer Figur: grau ab dem Greisenalter, sonst das Haar des Rezepts; „kahl“ ohne Farb-Gene fällt auf Mittelbraun.</summary>
    public static Color Kopfhaar(FigurRezept r)
    {
        if (r.Grau) return Grau;
        var haar = r.Haar != Haarfarbe.Kahl ? r.Haar : FigurenBaukasten.HaarAusGenen(r.Erbgut, r.Volk);
        return PortraetAnzeige.Farbe(haar);
    }

    /// <summary>Bartfarbe (sRGB): eine Spur dunkler als das Kopfhaar, mit „haar_rot“ etwas röter (Regel wie <c>ProbeBartton</c>, aber milder: Blond bleibt blond); graues Haar bleibt grau. Für den Editor siehe AusWerten.</summary>
    public static Color Bart(Color haar, Erbgut erbgut)
    {
        if (haar == Grau) return new Color(haar.R * 0.95f, haar.G * 0.95f, haar.B * 0.95f);
        var rot = erbgut.SichtbarerWert("haar_rot") / 255f;
        return new Color(Math.Min(1f, haar.R * (0.93f + 0.10f * rot)), haar.G * (0.90f - 0.05f * rot), haar.B * (0.86f - 0.08f * rot));
    }

    /// <summary>
    /// Werte des Haar-Materials nach der Werkstatt (<c>_haar_material</c>, Bühne z_m1): die Vorgaben der Shader sind die TressFX-Vorgaben und liefern unter dem Spiel-Licht
    /// fast schwarzes Haar (<c>k_diffuse</c> 0,07). Die Werkstatt hat 0,30 / <c>k_spec1</c> 0,01; im Nachbau der Testszene (Strähnen aus einer Positionstextur, noch
    /// ohne TressFX) kommt damit nur ein Viertel der Werkstatt-Helligkeit an, darum 1,2 / 0,04 (Kompromiss: mit 3,0 / 0,06 trifft Dunkelbraun das Werkstatt-Bild „z_m1 Vollbart 41d“ bei dE2000 4,3, aber Blond wird grell orange; so Dunkelbraun dE2000 etwa 9,
    /// Blond und Rot natürlich; beim TressFX-Einbau in H3 neu abstimmen). Gilt für <c>haar_strand</c> und <c>haar_strand_sb</c>.
    /// </summary>
    public static void WerkstattWerte(ShaderMaterial m)
    {
        m.SetShaderParameter("tip_percentage", 0.5f);
        m.SetShaderParameter("fiber_radius", 0.0008f);
        m.SetShaderParameter("fiber_ratio", 0.4f);
        m.SetShaderParameter("tip_fade", 0.3f);
        m.SetShaderParameter("k_diffuse", 1.2f);
        m.SetShaderParameter("k_spec1", 0.04f);
        m.SetShaderParameter("spec_exp1", 30.0f);
        m.SetShaderParameter("k_spec2", 0.03f);
        m.SetShaderParameter("spec_exp2", 12.0f);
        m.SetShaderParameter("root_shadow", 0.4f);
        m.SetShaderParameter("color_variation", 0.2f);
    }

    /// <summary>Die Farbe, wie die Shader sie erwarten: linear.</summary>
    public static Color Linear(Color srgb) => srgb.SrgbToLinear();

    /// <summary>Setzt die Haarfarbe (sRGB) als Instanzparameter auf dem Haar-Netz (oder der Decal-Fläche) dieser einen Figur.</summary>
    public static void Setzen(GeometryInstance3D netz, Color srgb) =>
        netz.SetInstanceShaderParameter(Parameter, Linear(srgb));
}
