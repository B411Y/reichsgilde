using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Fertige Kleidung aus <c>game/assets/modelle/figuren/kleidung/kleid_&lt;Körper&gt;.glb</c> (Schnittstelle „kd-1“): das ganze Oberteil und die
/// Halsbindung des Kopfs. Passt etwas nicht, gibt es eine Warnung je Körper und <see cref="KleiderNetz.OberteilBauen"/> geht ganz den alten Weg.
/// </summary>
internal static class KleiderDatei
{
    internal const string Ordner = "res://assets/modelle/figuren/kleidung";
    internal static string Pfad(string koerper) => $"{Ordner}/kleid_{koerper}.glb";
    private const float Bindelage = .001f;
    private static readonly HashSet<string> Gemeldet = new();
    private static readonly Dictionary<string, PackedScene> Vorgeladen = new();

    /// <summary>Lädt die Datei schon jetzt (hinter dem Ladebild, Stadtansicht.Kleiderablage.cs). Gehalten wird sie, bis das Oberteil daraus entsteht.</summary>
    internal static void Vorladen(string koerper)
    {
        if (!Vorgeladen.ContainsKey(koerper) && ResourceLoader.Exists(Pfad(koerper)) && ResourceLoader.Load(Pfad(koerper)) is PackedScene szene) Vorgeladen[koerper] = szene;
    }

    /// <summary>
    /// Oberteil und Kopfnetz in den Nummern der Bindungen im Spiel, noch ohne Stoffe. Die Flächen heißen nach der Hautfläche des Körpers.
    /// </summary>
    /// <param name="bindung">Bindung des Rumpfs mit <c>Stoff_0_0</c> als letztem Eintrag.</param>
    /// <param name="aus">Nach dem letzten Schritt Oberteil und Kopfnetz, oder null, wenn die Datei fehlt oder nicht passt.</param>
    internal static IEnumerable<string> Laden(ArrayMesh rumpf, MeshInstance3D kopf, Skin bindung, Skeleton3D sk, Kleidmass mass, Vector3[] ruhe,
        Ergebnis<(ArrayMesh Oberteil, ArrayMesh Kopf)?> aus)
    {
        string pfad = Pfad(mass.Koerper);
        aus.Wert = null;
        if (!ResourceLoader.Exists(pfad)) yield break;
        using var lauf = Lesen(pfad, rumpf, kopf, bindung, sk, mass, ruhe, aus).GetEnumerator();
        while (true)
        {
            try { if (!lauf.MoveNext()) yield break; }
            // InvalidCastException: Unter dem Pfad liegt keine Szene. Alles andere wäre ein Fehler im Programm und bleibt sichtbar.
            catch (Exception fehler) when (fehler is InvalidDataException or InvalidCastException)
            {
                if (Gemeldet.Add(mass.Koerper))
                    GD.PushWarning($"[Stadtgewand] {pfad} wird nicht benutzt: {fehler.Message}. Die Kleidung entsteht wie ohne Datei.");
                aus.Wert = null;
                yield break;
            }
            yield return lauf.Current;
        }
    }

    private static IEnumerable<string> Lesen(string pfad, ArrayMesh rumpf, MeshInstance3D kopf, Skin bindung, Skeleton3D sk, Kleidmass mass, Vector3[] ruhe,
        Ergebnis<(ArrayMesh, ArrayMesh)?> aus)
    {
        Node? wurzel = null;
        try
        {
            var szene = Vorgeladen.Remove(mass.Koerper, out var da) ? da : ResourceLoader.Load<PackedScene>(pfad);
            yield return "Kleiderdatei laden";
            wurzel = szene?.Instantiate() ?? throw new InvalidDataException("lässt sich nicht laden");
            var teile = new Dictionary<string, MeshInstance3D>(StringComparer.Ordinal);
            foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
                if (!teile.TryAdd(teil.Name.ToString(), teil)) throw new InvalidDataException($"Knoten {teil.Name} steht doppelt darin");
            var ausweis = teile.TryGetValue(Kleiderausweis.Oberteil, out var stoff) && stoff.HasMeta("extras")
                ? Kleiderausweis.Lesen(Json.Stringify(stoff.GetMeta("extras"))) : null;
            yield return "Kleiderdatei öffnen";
            var kopfnetz = (ArrayMesh)kopf.Mesh;
            var (summe, punkte) = KleiderKragen.Netzsumme(rumpf, kopfnetz, mass);
            if (Kleiderausweis.Grund(ausweis, teile.Keys, mass.Koerper, summe, punkte) is { } grund) throw new InvalidDataException(grund);
            yield return "Netzsumme";
            var oberteil = new Ergebnis<ArrayMesh>();
            foreach (var schritt in Oberteil(teile[Kleiderausweis.Oberteil], rumpf, bindung, sk, oberteil)) yield return schritt;
            Bundpruefen(oberteil.Wert, bindung.GetBindCount() - 1, ruhe, mass);
            yield return "Bund prüfen";
            var hals = new Ergebnis<ArrayMesh>();
            foreach (var schritt in Hals(teile[Kleiderausweis.Hals], kopf, sk, hals)) yield return schritt;
            aus.Wert = (oberteil.Wert, hals.Wert);
        }
        finally { wurzel?.Free(); }
    }

    // Ein zu weites Hemd ist kein Grund für den alten Weg, aber es verdeckt den Gürtel. KleiderausweisTests lehnt solche Dateien ab.
    private static void Bundpruefen(ArrayMesh netz, int bund, Vector3[] ruhe, Kleidmass mass)
    {
        var mitte = (ruhe[0] + ruhe[16]) * .5f;
        for (int i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var a = netz.SurfaceGetArrays(i);
            var (knochen, gewichte) = (a[(int)A.Bones].AsInt32Array(), a[(int)A.Weights].AsFloat32Array());
            var orte = Zahlen(a[(int)A.Vertex].AsVector3Array());
            int je = gewichte.Length / orte.Length;
            float weit = Kleiderausweis.Bundweite(orte, e => Enumerable.Range(e * je, je).Sum(k => knochen[k] == bund ? gewichte[k] : 0),
                new(mitte.X, mitte.Y, mitte.Z), ruhe[8].X - mitte.X, ruhe[0].Z - mitte.Z);
            if (weit > 1 && Gemeldet.Add(mass.Koerper))
                GD.PushWarning($"[Stadtgewand] kleid_{mass.Koerper}.glb: Das Hemd ist am Bund {weit * 100 - 100:F1} % weiter als der Rock und sticht durch den Gürtel.");
        }
    }

    private static System.Numerics.Vector3[] Zahlen(Vector3[] v) => Array.ConvertAll(v, p => new System.Numerics.Vector3(p.X, p.Y, p.Z));

    // Bindung eines Teils am Körper, mit Knochennummern oder Namen
    private static string[] Knochen(Skin skin, Skeleton3D sk) => Enumerable.Range(0, skin.GetBindCount())
        .Select(b => skin.GetBindBone(b) >= 0 ? sk.GetBoneName(skin.GetBindBone(b)) : skin.GetBindName(b).ToString()).ToArray();

    // Nummern der Datei → Nummern der Bindung im Spiel, über die Knochennamen. Nur benutzte Knochen müssen vorkommen und gleich liegen.
    private static int[] Umnummern(int ecken, int[] knochen, float[] gewichte, MeshInstance3D teil, Skin ziel, Skeleton3D sk)
    {
        var quelle = teil.Skin ?? throw new InvalidDataException($"{teil.Name} hat keine Bindung");
        // Die Datei hat ihr eigenes Skelett, darum zählen nur Namen (skins/use_named_skins)
        var namen = Enumerable.Range(0, quelle.GetBindCount()).Select(b => quelle.GetBindName(b).ToString()).ToArray();
        var platz = Kleiderausweis.Plaetze(namen, Knochen(ziel, sk), out _);
        var geprueft = new bool[namen.Length];
        if (Kleiderausweis.Gewichtsfehler(ecken, knochen, gewichte, namen.Length) is { } grund) throw new InvalidDataException($"{teil.Name}: {grund}");
        var neu = new int[knochen.Length];
        for (int i = 0; i < neu.Length; i++)
        {
            if (gewichte[i] == 0) continue;
            int alt = knochen[i], p = platz[alt];
            if (!geprueft[alt])
            {
                if (p < 0) throw new InvalidDataException($"{teil.Name}: Knochen „{namen[alt]}“ fehlt am Körper");
                var (a, b) = (quelle.GetBindPose(alt), ziel.GetBindPose(p));
                if (a.Origin.DistanceTo(b.Origin) > Bindelage || a.Basis.X.DistanceTo(b.Basis.X) > Bindelage || a.Basis.Y.DistanceTo(b.Basis.Y) > Bindelage)
                    throw new InvalidDataException($"{teil.Name}: Bindelage von {namen[alt]} weicht ab ({a.Origin} statt {b.Origin})");
                geprueft[alt] = true;
            }
            neu[i] = p;
        }
        return neu;
    }

    private static ArrayMesh Netz(MeshInstance3D teil) =>
        teil.Mesh is ArrayMesh netz && netz.GetSurfaceCount() > 0 ? netz : throw new InvalidDataException($"{teil.Name} hat kein Netz");

    private static IEnumerable<string> Oberteil(MeshInstance3D teil, ArrayMesh rumpf, Skin bindung, Skeleton3D sk, Ergebnis<ArrayMesh> aus)
    {
        var netz = Netz(teil);
        if (netz.BlendShapeMode != rumpf.BlendShapeMode) throw new InvalidDataException("Formschlüssel sind anders gespeichert als am Körper");
        string[] Formen(ArrayMesh m) => Enumerable.Range(0, m.GetBlendShapeCount()).Select(j => m.GetBlendShapeName(j).ToString()).ToArray();
        var namen = Formen(rumpf);
        var platz = Kleiderausweis.Formen(namen, Formen(netz), out var fehlt);
        if (fehlt != null) throw new InvalidDataException($"Formschlüssel {fehlt} fehlt");
        var neu = new ArrayMesh { BlendShapeMode = rumpf.BlendShapeMode };
        foreach (string name in namen[..platz.Length]) neu.AddBlendShape(name);
        for (int i = 0; i < netz.GetSurfaceCount(); i++)
        {
            string material = netz.SurfaceGetMaterial(i)?.ResourceName ?? "";
            int haut = Kleiderausweis.Hautflaeche(material);
            if (haut < 0 || haut >= rumpf.GetSurfaceCount()) throw new InvalidDataException($"Material „{material}“ nennt keine Hautfläche des Körpers");
            var alt = netz.SurfaceGetArrays(i);
            int ecken = alt[(int)A.Vertex].AsVector3Array().Length;
            if (alt[(int)A.Custom0].VariantType != Variant.Type.PackedFloat32Array || alt[(int)A.Custom0].AsFloat32Array().Length != ecken * Kleiderausweis.Kanalbreite)
                throw new InvalidDataException("Kragenweg, Zone oder Stoffmuster fehlt (TEXCOORD_2, TEXCOORD_3)");
            var gewichte = alt[(int)A.Weights].AsFloat32Array();
            var a = new Godot.Collections.Array();
            a.Resize((int)A.Max);
            foreach (var kanal in new[] { A.Vertex, A.Normal, A.TexUV, A.TexUV2, A.Custom0, A.Weights, A.Index }) a[(int)kanal] = alt[(int)kanal];
            a[(int)A.Bones] = Umnummern(ecken, alt[(int)A.Bones].AsInt32Array(), gewichte, teil, bindung, sk);
            var formen = netz.SurfaceGetBlendShapeArrays(i);
            var sortiert = new Godot.Collections.Array<Godot.Collections.Array>();
            foreach (int p in platz)
            {
                var form = new Godot.Collections.Array();
                form.Resize((int)A.Max);
                (form[(int)A.Vertex], form[(int)A.Normal]) = (formen[p][(int)A.Vertex], formen[p][(int)A.Normal]);
                sortiert.Add(form);
            }
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, sortiert, flags: KleiderNetz.WegFormat |
                (gewichte.Length == ecken * 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0));
            neu.SurfaceSetName(neu.GetSurfaceCount() - 1, haut.ToString(System.Globalization.CultureInfo.InvariantCulture));
            yield return "Oberteil";
        }
        aus.Wert = neu;
    }

    // Die Kopfform ist dieselbe wie am Körper. Aus der Datei kommen nur die Gewichte, zugeordnet über die Lage. Mimik, Bild und Augen bleiben so ganz die des Körpers.
    private static IEnumerable<string> Hals(MeshInstance3D teil, MeshInstance3D kopf, Skeleton3D sk, Ergebnis<ArrayMesh> aus)
    {
        var alt = (ArrayMesh)kopf.Mesh;
        var (quelle, ziel) = (Netz(teil).SurfaceGetArrays(0), alt.SurfaceGetArrays(0));
        var gewichte = quelle[(int)A.Weights].AsFloat32Array();
        var knochen = Umnummern(quelle[(int)A.Vertex].AsVector3Array().Length, quelle[(int)A.Bones].AsInt32Array(), gewichte, teil, kopf.Skin, sk);
        var (lage, punkte) = (quelle[(int)A.Vertex].AsVector3Array(), ziel[(int)A.Vertex].AsVector3Array());
        int je = gewichte.Length / lage.Length;
        var (punkt, schluessel) = KleiderKragenplan.Nummerieren([Zahlen(lage), Zahlen(punkte)]);
        var ecke = new int[schluessel.Length];
        Array.Fill(ecke, -1);
        for (int i = 0; i < lage.Length; i++) ecke[punkt[0][i]] = i;
        var (b, w) = (new int[punkte.Length * je], new float[punkte.Length * je]);
        for (int i = 0; i < punkte.Length; i++)
        {
            int e = ecke[punkt[1][i]];
            if (e < 0) throw new InvalidDataException($"Hals: am Punkt {punkte[i]} des Kopfs fehlt die Bindung");
            Array.Copy(knochen, e * je, b, i * je, je);
            Array.Copy(gewichte, e * je, w, i * je, je);
        }
        (ziel[(int)A.Bones], ziel[(int)A.Weights]) = (b, w);
        yield return "Halsbindung";
        var neu = new ArrayMesh { BlendShapeMode = alt.BlendShapeMode };
        for (int j = 0; j < alt.GetBlendShapeCount(); j++) neu.AddBlendShape(alt.GetBlendShapeName(j));
        for (int i = 0; i < alt.GetSurfaceCount(); i++)
        {
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, i == 0 ? ziel : alt.SurfaceGetArrays(i), alt.SurfaceGetBlendShapeArrays(i),
                flags: i == 0 ? (je == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0) : alt.SurfaceGetFormat(i) & Mesh.ArrayFormat.FlagUse8BoneWeights);
            neu.SurfaceSetName(i, alt.SurfaceGetName(i));
            yield return "Kopfnetz";
        }
        aus.Wert = neu;
    }
}
