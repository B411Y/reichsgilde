using Godot;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>
/// Der Boden der Marktplätze (HM-14, HM-16, HM-17): Der Shader legt dort das Pflaster der Gassen, auf einem Platz mit Ringfahrbahn dazu in die Mitte einen
/// groben Kopfstein mit einer Reihe Randsteine (<see cref="Marktmitte"/>). Alles kommt aus der Karte, nichts ist gemalt.
/// </summary>
public partial class Stadtansicht
{
    private const string MarktsteinFarbe = "res://assets/texturen/modelle/relief_farbe_hoehe.webp";
    private const string MarktsteinNormale = "res://assets/texturen/modelle/relief_normal_rauheit_ao.webp";

    /// <summary>Länge eines Randsteins (m).</summary>
    private const double RandsteinLang = 0.45;

    private Marktmitte? _marktmitte;
    private ImageTexture? _marktmitteBild;

    /// <summary>Gibt dem Stoff einer Bodenkachel die Marktplätze, die auf ihr liegen (höchstens vier), und die Mitte des Platzes mit Ringfahrbahn.</summary>
    private void MarktbodenSetzen(int ti, int tj, ShaderMaterial stoff)
    {
        const float kachel = KachelZellen * 2f;
        var (x0, z0) = (ti * kachel, tj * kachel);
        var lage = new Vector4[4];
        var achsen = new Vector4[4];
        var zahl = 0;
        var ring = false;
        foreach (var platz in _karte?.Marktplaetze ?? Array.Empty<Kartengebaeude>())
        {
            var ecken = Kartengrenzen.GebaeudeEcken(platz.Baustein, platz.Punkt[0], platz.Punkt[1], platz.Drehung, platz.Massstab);
            if (ecken.Max(p => p.X) < x0 - 2 || ecken.Min(p => p.X) > x0 + kachel + 2 || ecken.Max(p => p.Z) < z0 - 2 || ecken.Min(p => p.Z) > z0 + kachel + 2) continue;
            if (zahl == lage.Length) break;
            var a = new Vector2((float)(ecken[1].X - ecken[0].X), (float)(ecken[1].Z - ecken[0].Z));
            var b = new Vector2((float)(ecken[2].X - ecken[1].X), (float)(ecken[2].Z - ecken[1].Z));
            lage[zahl] = new Vector4((float)(ecken[0].X + ecken[2].X) / 2, (float)(ecken[0].Z + ecken[2].Z) / 2, a.Length() / 2, b.Length() / 2);
            (a, b) = (a.Normalized(), b.Normalized());
            achsen[zahl++] = new Vector4(a.X, a.Y, b.X, b.Y);
            ring |= platz.Katalog == Stadtkarte.MarktringKatalog;
        }
        stoff.SetShaderParameter("maerkte_zahl", zahl);
        stoff.SetShaderParameter("markt_steine", 0f);
        if (zahl == 0) return;
        stoff.SetShaderParameter("maerkte", lage);
        stoff.SetShaderParameter("maerkte_achsen", achsen);
        if (!ring || Marktmitte.Fuer(_karte) is not { } mitte) return;
        if (!ResourceLoader.Exists(MarktsteinFarbe) || Vorladen.Laden<TextureLayered>(MarktsteinFarbe) is not { } farbe) return; // ohne die Texturen bleibt das Pflaster der Gassen
        if (_marktmitteBild is null || !ReferenceEquals(mitte, _marktmitte)) (_marktmitte, _marktmitteBild) = (mitte, MarktmitteBild(mitte));
        stoff.SetShaderParameter("markt_mitte", _marktmitteBild);
        stoff.SetShaderParameter("markt_fh", farbe);
        if (_bodenStufe == Bodenqualitaet.Hoch && Vorladen.Laden<TextureLayered>(MarktsteinNormale) is { } normale) stoff.SetShaderParameter("markt_nr", normale);
        const double z = Marktmitte.Zelle; // Bildpunkte liegen mittig auf den Rasterpunkten
        stoff.SetShaderParameter("markt_feld", new Vector4((float)(mitte.X0 - z / 2), (float)(mitte.Z0 - z / 2), (float)(1 / (mitte.Breite * z)), (float)(1 / (mitte.Hoehe * z))));
        stoff.SetShaderParameter("markt_steine", (float)Math.Round(mitte.Umfang / RandsteinLang));
    }

    private static ImageTexture MarktmitteBild(Marktmitte m)
    {
        var bild = Image.CreateEmpty(m.Breite, m.Hoehe, false, Image.Format.Rgbah);
        for (var j = 0; j < m.Hoehe; j++)
            for (var i = 0; i < m.Breite; i++)
            {
                var k = j * m.Breite + i;
                var winkel = m.Lauf[k] / m.Umfang * Math.Tau;
                bild.SetPixel(i, j, new Color(m.Abstand[k], (float)Math.Cos(winkel), (float)Math.Sin(winkel), 1f));
            }
        return ImageTexture.CreateFromImage(bild);
    }
}
