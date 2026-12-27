using Godot;
using Punkt = System.Numerics.Vector3;

namespace Reichsgilde;

/// <summary>
/// Die Raumlaterne aus Eiche, Eisen und Horn (<c>innen/props/laterne.glb</c>, gebaut von <c>tools/modelle/laterne/</c>) – ein Teil der <c>partial class Stadtansicht</c>.
/// Beim Laden eines Raums ersetzt sie die eingebauten Laternen der Raummodelle: Das Spiel nimmt deren Rahmen und Scheiben heraus (<see cref="Raumlaternen.RahmenEntfernen"/>)
/// und hängt das Modell an die Stange, die bleibt. Endet diese unter der Decke oder fehlt sie, kommt im selben Eisen das fehlende Stück dazu (<see cref="Raumlaternen.Verlaengerungen"/>). Das Licht des Raums (Knoten <c>Licht_&lt;n&gt;</c>) ändert sich nicht.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Leuchten der Hornscheiben, solange die Kerze brennt: ein matter Schein, die Flamme bleibt der hellste Punkt.</summary>
    private const float LaternenhornSchein = 0.35f;

    /// <summary>Drehung (Grad) der hängenden Laterne: Die Kamera sieht die Tür und eine Seite. Die Laterne auf dem Bord der Wachstube blickt von der Wand weg in den Raum.</summary>
    private const float LaterneHaengtDrehung = -22f, LaterneStehtDrehung = -90f;

    /// <summary>Nimmt die Rahmen der alten Laternen aus dem Eisen des Netzes, führt die Stangen bis zur Decke und merkt, wo die neuen hängen oder stehen.</summary>
    private static ArrayMesh LaternenrahmenEntfernen(ArrayMesh netz, List<RaumLaterne> laternen, MeshInstance3D teil, Altflammen alt, string raum)
    {
        var orte = laternen.Select(l => new Punkt(l.Mitte.X, l.MinY, l.Mitte.Z)).ToArray();
        var stangen = new (float Unten, float Oben)?[orte.Length];
        var kopie = new ArrayMesh();
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var felder = netz.SurfaceGetArrays(i);
            if (netz.SurfaceGetMaterial(i)?.ResourceName == "Eisen")
            {
                var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p => new Punkt(p.X, p.Y, p.Z)).ToArray();
                var index = felder[(int)Mesh.ArrayType.Index];
                (var rest, stangen) = Raumlaternen.RahmenEntfernen(ecken, index.VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : index.AsInt32Array(), orte);
                StangenVerlaengern(felder, ecken, rest, orte, stangen, raum);
                if (rest.Count == 0) continue;
                felder[(int)Mesh.ArrayType.Index] = rest.ToArray();
            }
            kopie.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
            kopie.SurfaceSetMaterial(kopie.GetSurfaceCount() - 1, netz.SurfaceGetMaterial(i));
        }
        for (var l = 0; l < orte.Length; l++)
        {
            var (stellung, hoehe) = Raumlaternen.Aufstellen(stangen[l], orte[l].Y, teil.Name.ToString().StartsWith("Bedienung_"));
            alt.Laternen.Add((new Vector3(orte[l].X, hoehe, orte[l].Z), teil, stellung));
        }
        return kopie;
    }

    /// <summary>Hängt die fehlenden Stangenstücke an die Eisenfläche an: gleicher Stoff, gleiches Netz, kein Zeichenaufruf mehr. Farbe und Bildort kommen von der nächsten Ecke des alten Eisens.</summary>
    private static void StangenVerlaengern(Godot.Collections.Array felder, Punkt[] ecken, List<int> dreiecke, Punkt[] orte, (float Unten, float Oben)?[] stangen, string raum)
    {
        var neu = new List<(Punkt Ecke, Punkt Normale, int Vorlage)>();
        for (var l = 0; l < orte.Length; l++)
        {
            if (Raumlaternen.Verlaengern(raum, orte[l]) is not { } bis) continue;
            var von = stangen[l]?.Oben ?? Raumlaternen.Aufstellen(null, orte[l].Y, false).Hoehe + Raumlaternen.Haengepunkt;
            var oben = new Punkt(orte[l].X, von, orte[l].Z);
            var vorlage = 0;
            for (var e = 1; e < ecken.Length; e++)
                if (System.Numerics.Vector3.DistanceSquared(ecken[e], oben) < System.Numerics.Vector3.DistanceSquared(ecken[vorlage], oben)) vorlage = e;
            var stueck = Raumlaternen.Stangenstueck(orte[l], von, bis);
            var ab = ecken.Length + neu.Count;
            for (var e = 0; e < stueck.Ecken.Length; e++) neu.Add((stueck.Ecken[e], stueck.Normalen[e], vorlage));
            dreiecke.AddRange(stueck.Dreiecke.Select(d => d + ab));
        }
        if (neu.Count == 0) return;
        static Vector3 Godots(Punkt p) => new(p.X, p.Y, p.Z);
        for (var f = 0; f < (int)Mesh.ArrayType.Index; f++)
        {
            var feld = felder[f];
            if (feld.VariantType == Variant.Type.Nil) continue;
            // je Ecke gleich viele Werte (Farbe, Bildort, Tangente): die der Vorlage wiederholen
            T[] Mit<T>(T[] alt)
            {
                var je = alt.Length / ecken.Length;
                return alt.Concat(neu.SelectMany(n => alt.Skip(n.Vorlage * je).Take(je))).ToArray();
            }
            if (f == (int)Mesh.ArrayType.Vertex) felder[f] = feld.AsVector3Array().Concat(neu.Select(n => Godots(n.Ecke))).ToArray();
            else if (f == (int)Mesh.ArrayType.Normal) felder[f] = feld.AsVector3Array().Concat(neu.Select(n => Godots(n.Normale))).ToArray();
            else felder[f] = feld.VariantType switch
            {
                Variant.Type.PackedColorArray => Mit(feld.AsColorArray()),
                Variant.Type.PackedVector2Array => Mit(feld.AsVector2Array()),
                Variant.Type.PackedFloat32Array => Mit(feld.AsFloat32Array()),
                Variant.Type.PackedInt32Array => Mit(feld.AsInt32Array()),
                Variant.Type.PackedByteArray => Mit(feld.AsByteArray()),
                _ => feld,
            };
        }
    }

    /// <summary>
    /// Eine Laterne in dieser Stellung, ohne Flamme (sie gehört an den Knoten <c>Flamme</c>). Die Hornscheiben haben innen und außen eigene Flächen: Die abgewandten
    /// zeichnet das Spiel vor der Flamme, die zugewandten danach, so stimmt die Reihenfolge aus jeder Richtung.
    /// </summary>
    private static Node3D? RaumlaterneBauen(Laternenstellung stellung, ModellRaumDaten md)
    {
        if (Modell(Raumlaternen.Modell)?.Instantiate<Node3D>() is not { } laterne) return null;
        laterne.Name = "Raumlaterne";
        var (buegel, ring, haken) = Raumlaternen.Winkel(stellung);
        laterne.GetNode<Node3D>("Buegel").RotationDegrees = new Vector3(buegel, 0, 0);
        laterne.GetNode<Node3D>("Buegel/Ring").RotationDegrees = new Vector3(ring, 0, 0);
        laterne.GetNode<Node3D>("Haken").Visible = haken;
        laterne.RotationDegrees = new Vector3(0, stellung == Laternenstellung.Steht ? LaterneStehtDrehung : LaterneHaengtDrehung, 0);
        var horn = laterne.GetNode<MeshInstance3D>("Horn");
        horn.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        for (var i = 0; i < horn.Mesh.GetSurfaceCount(); i++)
        {
            if (horn.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D vorlage) continue;
            var stoff = md.Laternenhorn.FirstOrDefault(s => s.ResourceName == vorlage.ResourceName);
            if (stoff is null)
            {
                stoff = (StandardMaterial3D)vorlage.Duplicate();
                stoff.ResourceName = vorlage.ResourceName;
                stoff.RenderPriority = vorlage.ResourceName.EndsWith("innen") ? -1 : 1;
                stoff.EmissionEnabled = true;
                stoff.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply;
                stoff.Emission = new Color(1f, 0.62f, 0.25f);
                stoff.EmissionTexture = vorlage.AlbedoTexture;
                stoff.EmissionEnergyMultiplier = md.Glueht ? LaternenhornSchein : 0f;
                md.Laternenhorn.Add(stoff);
            }
            horn.SetSurfaceOverrideMaterial(i, stoff);
        }
        return laterne;
    }
}
