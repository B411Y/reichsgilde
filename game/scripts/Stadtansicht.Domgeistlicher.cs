using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Wirtschaft;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Kopf, Haar, Bart und Hautton des Geistlichen im ahtnischen Dom – Teil der <c>partial class Stadtansicht</c>. Wer dort steht, sagt
/// <see cref="Domgeistlicher"/>; hier kommt der Kopf aus dem gemeinsamen Baukasten auf das Gewand aus <c>geistlicher.glb</c>.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Hautfarbe des gemalten Körperbilds an den Händen (OKLab), gemessen an den Händen aus <c>geistlicher.glb</c>.</summary>
    private static readonly Vector3 DomHandbezug = new(0.6609f, 0.0391f, 0.0425f);

    private static ShaderMaterial DomHandstoff(BaseMaterial3D bild)
    {
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>(EditorKoepfe.HautShader) };
        stoff.SetShaderParameter("albedo_bild", bild.AlbedoTexture);
        stoff.SetShaderParameter("normal_bild", bild.NormalTexture);
        stoff.SetShaderParameter("hat_normal_bild", bild.NormalTexture is not null);
        stoff.SetShaderParameter("rauheit", bild.Roughness);
        stoff.SetShaderParameter("hautbezug_oklab", DomHandbezug);
        return stoff;
    }

    /// <summary>Zeigt die Person, die heute am Altar steht. Gebaut wird nur, wenn es eine andere ist als zuletzt.</summary>
    private void DomGeistlicherNachfuehren(DomAhtnisch d, Stadtwirtschaft w)
    {
        if (_simulation is null || d.Geistlicher is not { } figur) return;
        if (!_domHaarSpaeter && d.HaarOffen is { } haarOffen)
        {
            d.HaarOffen = null;
            var beginn = Time.GetTicksUsec();
            haarOffen();
            GD.Print($"[domahtnisch] Geistlicher: Haar und Bart {(Time.GetTicksUsec() - beginn) / 1000} ms");
        }
        Person? amt = null;
        amt = w.Domamt.Inhaber is { } haus ? w.Familien.Von(haus)?.Oberhaupt : null; // Amtsinhaber am Altar; ohne diese Zeile steht immer die feste Person dort
        var glaube = DomGlaubeOption is { Gesetzt: true } vorgabe ? vorgabe.Glaube : w.Glaube.Stadtglaube;
        var alt = amt is not null && w.Familien.Menschenjahre(amt) is var jahre && jahre >= FigurenBaukasten.GrauAb;
        if (d.Stand == (amt, glaube, alt)) return;
        d.Stand = (amt, glaube, alt);
        var person = Domgeistlicher.Waehlen(amt, amt is null ? 0 : w.Familien.Menschenjahre(amt), glaube, _simulation.Einstellungen.Zufallsstartwert);
        // Das Erbgut hat keinen Wertvergleich; beim selben Oberhaupt ist es dasselbe Objekt, bei der festen Person folgt es aus Volk und Startwert.
        if (d.Person is { } bisher && bisher with { Erbgut = person.Erbgut } == person && (amt is null || bisher.Erbgut == person.Erbgut)) return;
        d.Person = person;
        var anfang = Time.GetTicksUsec();
        DomKopfBauen(d, figur, person);
        GD.Print($"[domahtnisch] Geistlicher: {person.Kopf}, {(person.Bart ?? "ohne Bart")}, {(amt is null ? "feste Person der Partie" : "Amtsinhaber oder Ersatz")}, {(Time.GetTicksUsec() - anfang) / 1000} ms");
    }

    private bool _domHaarSpaeter; // Schritt „Vorbereiten“ der Blende: Haar und Bart erst im nächsten Bild (Stadtansicht.Uebergang.cs)

    private void DomKopfBauen(DomAhtnisch d, Node3D figur, Domgeistlicher person)
    {
        d.Kopf?.Free();
        d.Kopf = null;
        d.HaarOffen = null;
        d.Wert = -1f;
        figur.Scale = Vector3.One * person.Mass;
        if (figur.FindChild("Kopf_Sitz", true, false) is not Node3D sitz || figur.FindChild("Halsansatz", true, false) is not MeshInstance3D { Mesh: { } hals } vorlage)
            throw new InvalidOperationException("Kopf_Sitz oder Halsansatz fehlt");
        vorlage.Visible = false;
        var zeile = EditorKoepfe.Zeile(person.Kopf) ?? throw new InvalidOperationException($"{person.Kopf} fehlt in editor_koepfe.json");
        // Kopfraum des Baukastens: Kopf, Haar und Bart liegen darin wie im Charaktereditor.
        var halter = new Node3D { Name = "Kopf" };
        sitz.AddChild(halter);
        d.Kopf = halter;
        var kopf = GD.Load<PackedScene>(zeile.Modell).Instantiate<Node3D>();
        halter.AddChild(kopf);

        int Gen(string id) => person.Erbgut.SichtbarerWert(id);
        var formen = new Dictionary<string, float>(StringComparer.Ordinal);
        foreach (var gen in Kopfkatalog.Editorgene(Erbgutvorlage.Standard))
        {
            if (EditorKoepfe.Form(gen.Kennung) is not { } z) continue;
            var mittel = gen.Grenzen(person.Volk).Mittel;
            var weg = Gen(gen.Kennung) - mittel;
            foreach (var name in z.Formschluessel) formen[name] = Math.Clamp(z.Grenze * weg / Math.Max(1f, weg >= 0 ? 255 - mittel : mittel), -1f, 1f);
        }
        var stoffe = KopfVorschau.HautShaderAnwenden(kopf, zeile, out var kopfhaut);
        foreach (var netz in kopf.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (netz.Name.ToString().EndsWith("_Kopf", StringComparison.Ordinal)) netz.Mesh = DomKopfnetz((ArrayMesh)netz.Mesh, formen, hals);
            else
                foreach (var (name, wert) in formen)
                    if (netz.FindBlendShapeByName(name) is var i and >= 0) netz.SetBlendShapeValue(i, wert);
        }

        var haut = person.Haut is { } h ? Color.Color8((byte)h.Rot, (byte)h.Gruen, (byte)h.Blau)
            : EditorStil.HautAusGenen(Gen(Kopfkatalog.HautHelligkeit), Gen(Kopfkatalog.HautTon));
        foreach (var stoff in stoffe.Concat(d.Hand))
        {
            stoff?.SetShaderParameter("zielfarbe", haut);
            if (stoff?.Shader.ResourcePath == EditorKoepfe.HautShader) stoff.SetShaderParameter("staerke", 1f); // an der Hand heißt so die Stärke des Reliefs
        }

        if (_domHaarSpaeter) d.HaarOffen = () => DomHaarBauen(figur, sitz, halter, kopf, kopfhaut, person);
        else DomHaarBauen(figur, sitz, halter, kopf, kopfhaut, person);
    }

    private static void DomHaarBauen(Node3D figur, Node3D sitz, Node3D halter, Node3D kopf, ShaderMaterial? kopfhaut, Domgeistlicher person)
    {
        var haarfarbe = person.Grau ? HaarFarbe.Grau : person.Haar is { } haar ? PortraetAnzeige.Farbe(haar) : HaarFarbe.AusWerten(person.Haarton);
        var form = KopfVorschau.FormFuer(KopfVorschau.Haargruppe(person.Volk, person.Geschlecht), person.Erbgut.SichtbarerWert("frisur"), person.Editorfrisur);
        var lage = new Transform3D(Basis.FromScale(Vector3.One * HaarBartKopf.KopfraumFaktor), Vector3.Zero);
        if (KopfVorschau.HaarAnlegen(halter, lage, person.Kopf, form, kopfhaut, haarfarbe, ruhe: true) is null)
            GD.PushWarning($"Dom ahtnisch: Frisur {form} für {person.Kopf} fehlt.");
        DomHaarImRaum(halter, figur, sitz.Transform.AffineInverse());
        if (person.Bart is { } bart)
        {
            var rahmen = new HaarBartKopf { Name = "Bart", Scale = Vector3.One * HaarBartKopf.KopfraumFaktor };
            halter.AddChild(rahmen);
            rahmen.Bauen(kopf, person.Kopf, bart, person.Bartton is { } ton && !person.Grau ? HaarFarbe.AusWerten(ton) : haarfarbe, ruhe: true);
            DomHaarstoff(rahmen);
        }
    }

    private static Shader? _domHaarShader;

    /// <summary>
    /// Haarbänder ohne die Umgebungsverdeckung des Raums: Zwischen den feinen Bändern macht sie schwarze Flecken, und der Haaransatz auf der
    /// Haut (durchscheinend) bekommt sie auch nicht. Durchscheinend gezeichnet mit eigener Tiefe sehen beide gleich aus.
    /// </summary>
    private static List<MeshInstance3D> DomHaarstoff(Node3D haar)
    {
        var baender = new List<MeshInstance3D>();
        foreach (var netz in haar.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (netz.MaterialOverride is not ShaderMaterial stoff || stoff.Shader is not { } shader) continue;
            if (shader != _domHaarShader)
            {
                if (shader.ResourcePath != "res://assets/shader/haar_band.gdshader") continue;
                _domHaarShader ??= new Shader
                {
                    Code = shader.Code.Replace("render_mode world_vertex_coords, cull_disabled;", "render_mode world_vertex_coords, cull_disabled, depth_draw_always;")
                        .Replace("    ALBEDO = farbe;", "    ALBEDO = farbe;\n    ALPHA = 1.0;"),
                };
                stoff.Shader = _domHaarShader;
            }
            baender.Add(netz);
        }
        return baender;
    }

    /// <summary>
    /// Langes Haar liegt auf dem Gewand statt darin: Aus dem Netz des Gewands entsteht ein Raster mit Vorder- und Rückseite, jeder Haarpunkt
    /// darin rückt davor bzw. dahinter. Die Strähnen bleiben dabei leicht gestaffelt.
    /// </summary>
    /// <param name="inKopf">Vom Raum der Figur in den Kopfraum.</param>
    private static void DomHaarImRaum(Node3D halter, Node3D figur, Transform3D inKopf)
    {
        if (halter.FindChild("Kopfhaar", true, false) is not Node3D haar) return;
        var baender = DomHaarstoff(haar);
        if (figur.FindChild("Geistlicher", true, false) is not MeshInstance3D { Mesh: ArrayMesh gewand }) return;
        const float Weite = 0.05f; // Kopfraum, knapp 6 mm
        const int Breit = 96, Hoch = 80;
        var (vorn, hinten) = (new float[Breit * Hoch], new float[Breit * Hoch]);
        Array.Fill(vorn, float.NegativeInfinity);
        Array.Fill(hinten, float.PositiveInfinity);
        const float Links = -Breit * Weite / 2, Oben = -0.7f;
        for (var s = 0; s < gewand.GetSurfaceCount(); s++)
        {
            if (gewand.SurfaceGetMaterial(s)?.ResourceName is not ("Kleid" or "Aermel")) continue;
            using var daten = gewand.SurfaceGetArrays(s);
            var punkte = Array.ConvertAll(daten[(int)A.Vertex].AsVector3Array(), v => inKopf * v);
            var index = daten[(int)A.Index].AsInt32Array();
            for (var d = 0; d < index.Length; d += 3)
            {
                var (a, b, c) = (punkte[index[d]], punkte[index[d + 1]], punkte[index[d + 2]]);
                if (Math.Max(a.Y, Math.Max(b.Y, c.Y)) < Oben - Hoch * Weite) continue;
                var schritte = Math.Clamp((int)(Math.Max(a.DistanceTo(b), Math.Max(b.DistanceTo(c), c.DistanceTo(a))) / Weite * 1.5f) + 1, 1, 40);
                for (var i = 0; i <= schritte; i++)
                    for (var j = 0; j <= schritte - i; j++)
                    {
                        var p = a + (b - a) * ((float)i / schritte) + (c - a) * ((float)j / schritte);
                        var (x, y) = ((int)((p.X - Links) / Weite), (int)((Oben - p.Y) / Weite));
                        if (x < 0 || y < 0 || x >= Breit || y >= Hoch) continue;
                        vorn[y * Breit + x] = Math.Max(vorn[y * Breit + x], p.Z);
                        hinten[y * Breit + x] = Math.Min(hinten[y * Breit + x], p.Z);
                    }
            }
        }
        // Zwischen den Rasterpunkten gemittelt, sonst bekäme das Haar Stufen.
        static float Lesen(float[] feld, float x, float y)
        {
            var (x0, y0) = ((int)x, (int)y);
            if (x0 < 0 || y0 < 0 || x0 + 1 >= Breit || y0 + 1 >= Hoch) return float.NaN;
            var (fx, fy) = (x - x0, y - y0);
            float summe = 0f, gewicht = 0f;
            for (var k = 0; k < 4; k++)
            {
                var wert = feld[(y0 + (k >> 1)) * Breit + x0 + (k & 1)];
                if (!float.IsFinite(wert)) continue;
                var g = ((k & 1) == 1 ? fx : 1f - fx) * (k >> 1 == 1 ? fy : 1f - fy) + 1e-4f;
                summe += wert * g;
                gewicht += g;
            }
            return gewicht > 0f ? summe / gewicht : float.NaN;
        }
        // Die Kapseln rücken das Haar vom Hals des Editorkopfs ab, hier übernimmt das der Kragen.
        foreach (var band in baender) (band.MaterialOverride as ShaderMaterial)?.SetShaderParameter("kapsel_zahl", 0);
        if (haar.FindChildren("*", "", true, false).OfType<HaarBartPhysik>().FirstOrDefault() is { } regler)
            regler.StufenAendern((punkte, kennung) =>
            {
                for (var i = 0; i < punkte.Length; i++)
                {
                    var p = punkte[i] * HaarBartKopf.KopfraumFaktor; // die Werkstatt rechnet in Metern, ein Zehntel des Kopfraums
                    var (x, y) = ((p.X - Links) / Weite - 0.5f, (Oben - p.Y) / Weite - 0.5f);
                    if (y < 0f) continue;
                    var (v, h) = (Lesen(vorn, x, y), Lesen(hinten, x, y));
                    if (float.IsNaN(v) || p.Z > v + 0.04f || p.Z < h - 0.04f) continue;
                    var staffel = 0.04f + 0.08f * ((int)Math.Abs(kennung[i].X) * 7919 % 64 / 63f);
                    p.Z = p.Z > (v + h) / 2f ? v + staffel : h - staffel;
                    punkte[i] = p / HaarBartKopf.KopfraumFaktor;
                }
            });
    }

    /// <summary>
    /// Das Kopfnetz mit eingerechneten Gesichtszügen. Zum Kragen hin geht der Hals in den des Gewands über (gemeinsame UV aller Köpfe), so sitzt
    /// jeder Kopf gleich dicht darin. Über dem Kiefer bleibt der Kopf unverändert.
    /// </summary>
    private static ArrayMesh DomKopfnetz(ArrayMesh quelle, Dictionary<string, float> formen, Mesh hals)
    {
        var neu = new ArrayMesh();
        var absolut = quelle.BlendShapeMode == Mesh.BlendShapeMode.Normalized;
        var gewichte = Enumerable.Range(0, quelle.GetBlendShapeCount()).Select(i => formen.GetValueOrDefault(quelle.GetBlendShapeName(i))).ToArray();
        using var ansatz = hals.SurfaceGetArrays(0);
        var (hv, hn, hu) = (ansatz[(int)A.Vertex].AsVector3Array(), ansatz[(int)A.Normal].AsVector3Array(), ansatz[(int)A.TexUV].AsVector2Array());
        for (var s = 0; s < quelle.GetSurfaceCount(); s++)
        {
            using var daten = quelle.SurfaceGetArrays(s);
            var (v, n, u) = (daten[(int)A.Vertex].AsVector3Array(), daten[(int)A.Normal].AsVector3Array(), daten[(int)A.TexUV].AsVector2Array());
            var (rv, rn) = ((Vector3[])v.Clone(), (Vector3[])n.Clone());
            var alle = quelle.SurfaceGetBlendShapeArrays(s);
            for (var k = 0; k < gewichte.Length; k++)
            {
                if (gewichte[k] == 0f) continue;
                var (fv, fn) = (alle[k][(int)A.Vertex].AsVector3Array(), alle[k][(int)A.Normal].AsVector3Array());
                for (var i = 0; i < v.Length; i++)
                {
                    v[i] += (absolut ? fv[i] - rv[i] : fv[i]) * gewichte[k];
                    n[i] += (absolut ? fn[i] - rn[i] : fn[i]) * gewichte[k];
                }
            }
            var haut = s == 0;
            for (var i = 0; i < v.Length; i++)
            {
                n[i] = n[i].Normalized();
                if (!haut || Figurbueste.Halsanteil(rv[i]) is var anteil && anteil <= 0f) continue;
                var paar = Enumerable.Range(0, hu.Length).MinBy(j => hu[j].DistanceSquaredTo(u[i]));
                if (hu[paar].DistanceSquaredTo(u[i]) > 1e-6f) continue;
                v[i] = v[i].Lerp(hv[paar], anteil);
                n[i] = n[i].Lerp(hn[paar], anteil).Normalized();
            }
            daten[(int)A.Vertex] = v;
            daten[(int)A.Normal] = n;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
            neu.SurfaceSetMaterial(s, quelle.SurfaceGetMaterial(s));
        }
        return neu;
    }
}
