using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ein gemeinsamer Satz je Probekörper, nur für die Lebensdauer der Szene.
// Alle Flächen einschließlich Wäsche, Augen und Achselkorrekturen berücksichtigen.
internal sealed class KleiderVat
{
    internal readonly Vector3[][] Grund;
    // Bewegung aus dem Binderaum für die separaten Haarkarten, einschließlich Stand (Frisuren FR-5).
    private readonly Transform3D[] _kopfPosen;
    private readonly Transform3D _kopfInvers;
    private readonly int _kopf;
    private readonly ArrayMesh _netz = new();
    private readonly List<Flaeche> _flaechen = new();
    private readonly ShaderMaterial _stoff;
    private readonly int _breite, _hoehe, _schritt;
    private byte[] _lage, _richtung;

    private sealed class Flaeche
    {
        internal readonly MeshInstance3D Teil;
        internal readonly Vector3[] Punkte, Normalen;
        internal readonly Vector3[][] Formen, Formnormalen;
        internal readonly int[] Knochen, Bindung;
        internal readonly float[] Gewicht;
        internal readonly Transform3D[] Invers;
        private readonly int[] _ecken;
        private readonly int _anfang;
        internal readonly bool Relativ;

        internal Flaeche(MeshInstance3D teil, int i, Skeleton3D sk, Godot.Collections.Array a,
            int anfang, int[] ecken)
        {
            _anfang = anfang;
            _ecken = ecken;
            Teil = teil;
            Punkte=a[(int)A.Vertex].AsVector3Array();
            Normalen=a[(int)A.Normal].AsVector3Array();
            Knochen=a[(int)A.Bones].AsInt32Array();
            Gewicht=a[(int)A.Weights].AsFloat32Array();
            var skin=teil.Skin;
            var slots=Enumerable.Range(0,skin.GetBindCount());
            Bindung=slots.Select(b=>skin.GetBindBone(b)>=0?skin.GetBindBone(b):sk.FindBone(skin.GetBindName(b))).ToArray();
            Invers=slots.Select(skin.GetBindPose).ToArray();
            if (Bindung.Any(b=>b<0)) throw new InvalidOperationException("Bindung fehlt: "+teil.Name);
            var formen=teil.Mesh.SurfaceGetBlendShapeArrays(i);
            Formen=formen.Select(f=>f[(int)A.Vertex].AsVector3Array()).ToArray();
            Formnormalen=formen.Select(f=>f[(int)A.Normal].AsVector3Array()).ToArray();
            Relativ=((ArrayMesh)teil.Mesh).BlendShapeMode==Mesh.BlendShapeMode.Relative;
        }

        internal void Backen(int start, Skeleton3D sk, byte[] lage, byte[] richtung)
        {
            var haut=Bindung.Select((b,i)=>sk.GetBoneGlobalPose(b)*Invers[i]).ToArray();
            var werte=Enumerable.Range(0,Formen.Length).Select(Teil.GetBlendShapeValue).ToArray();
            int einfluesse=Knochen.Length/Punkte.Length;
            for (int e = 0; e < _ecken.Length; e++)
            {
                int i = _ecken[e];
                var p=Punkte[i]; var n=Normalen[i];
                for (int j=0;j<werte.Length;j++)
                {
                    if (werte[j]==0) continue;
                    p+=werte[j]*(Relativ?Formen[j][i]:Formen[j][i]-Punkte[i]);
                    if (Formnormalen[j].Length>i)
                        n+=werte[j]*(Relativ?Formnormalen[j][i]:Formnormalen[j][i]-Normalen[i]);
                }
                var ziel=Vector3.Zero; var normal=Vector3.Zero;
                for (int j=i*einfluesse;j<(i+1)*einfluesse;j++)
                {
                    if (Gewicht[j]==0) continue;
                    var t=haut[Knochen[j]];
                    ziel+=Gewicht[j]*(t*p);
                    normal+=Gewicht[j]*(t.Basis*n);
                }
                normal=normal.Normalized();
                // Abstand zur Ruhelage: 16 Bit lösen in Kopfhöhe sonst nur 1 mm auf, der Kragen flimmerte in der Breite.
                ziel -= Punkte[i];
                int q = (start + _anfang + e) * 4;
                for (int c=0;c<3;c++)
                {
                    BitConverter.TryWriteBytes(lage.AsSpan((q+c)*2,2),(Half)ziel[c]);
                    richtung[q+c]=(byte)Math.Clamp(Mathf.RoundToInt((normal[c]+1)*127.5f),0,255);
                }
                richtung[q+3]=255;
            }
        }
    }

    // Nur vollständige Ringe auslassen. Am Bund bleibt der schmale Lederumschlag,
    // am Saum bleiben alle 48 Faltenpunkte und an der Längsnaht beide UV-Werte.
    private static int[] Fernindex(int zone, int[] index, Vector2[] schnitt, Kleidmass mass)
    {
        if (zone is 2 or 5)
        {
            const int breite = KleiderNetz.SaumUmfang + 1;
            var neu = new List<int>();
            int letzte = schnitt.Length / breite - 1;
            for (int j = 0; j < letzte;)
            {
                int weiter = zone == 2 && j == 0 ? 1 : Math.Min(j + KleiderNetz.FernSchritt, letzte);
                for (int k = 0; k < breite - 1; k++)
                {
                    int a = j * breite + k, b = weiter * breite + k;
                    neu.AddRange([a, a+1, b, a+1, b+1, b]);
                }
                j = weiter;
            }
            return neu.ToArray();
        }
        // Dieselben Schnittgrenzen wie im Fragmentshader. Dreiecke quer
        // zur Grenze bleiben ganz erhalten, damit kein Spalt entsteht.
        if (zone is not (1 or 7)) return index;
        float unten = zone == 7 ? mass.BeinAb : mass.RumpfAb;
        float oben = zone == 7 ? mass.BeinBis : float.PositiveInfinity;
        return index.Chunk(3).Where(d => d.Any(i => schnitt[i].Y >= unten)
            && d.Any(i => schnitt[i].Y <= oben)).SelectMany(d => d).ToArray();
    }

    // Kurze innere Kanten zusammenziehen. Weder UV-Nähte noch offene
    // Schnittkanten dürfen wandern. Ein Ziel bleibt an seiner Originalecke
    // und übernimmt damit in jedem Gangbild exakt deren Knochengewichte.
    private static int[] Innenkanten(int[] index, Vector3[] ort, Vector3[] normalen, Func<int, bool> fest)
    {
        var ring = new List<(int A, int B)>[ort.Length];
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = index[j], b = index[j+1], c = index[j+2];
            (ring[a] ??= new()).Add((b,c));
            (ring[b] ??= new()).Add((c,a));
            (ring[c] ??= new()).Add((a,b));
        }
        var ziel = Enumerable.Range(0, ort.Length).ToArray();
        var belegt = new bool[ort.Length];
        for (int i = 0; i < ring.Length; i++)
        {
            if (belegt[i] || fest(i) || ring[i] is not { Count: >= 4 } um) continue;
            // Geschlossener Fächer und genau zwei gemeinsame Nachbarn.
            if (um.Any(e => !um.Any(r => r.B == e.A))) continue;
            float beste = .018f * .018f;
            foreach (var (k, _) in um)
            {
                float laenge = ort[k].DistanceSquaredTo(ort[i]);
                if (laenge >= beste || normalen[k].Dot(normalen[i]) < .85f) continue;
                if (um.Count(e => ring[k].Any(r => r.A == e.A || r.B == e.A)) != 2) continue;
                // Die verbleibenden Dreiecke dürfen weder kippen noch zusammenfallen.
                bool kippt = false;
                foreach (var (a,b) in um)
                {
                    if (a == k || b == k) continue;
                    var seite = ort[b]-ort[a];
                    if (seite.Cross(ort[i]-ort[a]).Dot(seite.Cross(ort[k]-ort[a])) <= 0)
                    {
                        kippt = true;
                        break;
                    }
                }
                if (!kippt) { ziel[i] = k; beste = laenge; }
            }
            if (ziel[i] != i)
                foreach (var (a,b) in um) belegt[a] = belegt[b] = true;
        }
        var neu = new List<int>(index.Length);
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = ziel[index[j]], b = ziel[index[j+1]], c = ziel[index[j+2]];
            if (a != b && b != c && a != c) neu.AddRange([a,b,c]);
        }
        return neu.ToArray();
    }

    // Ecken, die ganz an der oberen Brust hängen (KleiderKragenbindung)
    private static bool[] Starr(Skin skin, Skeleton3D sk, Godot.Collections.Array a)
    {
        int brust = sk.FindBone("spine_03"), ecken = a[(int)A.Vertex].AsVector3Array().Length;
        var (knochen, gewicht) = (a[(int)A.Bones].AsInt32Array(), a[(int)A.Weights].AsFloat32Array());
        var amBrustbein = Enumerable.Range(0, skin.GetBindCount()).Select(b => (skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b))) == brust).ToArray();
        int je = ecken == 0 ? 0 : knochen.Length / ecken;
        return Enumerable.Range(0, ecken).Select(e => Enumerable.Range(e * je, je).Any(k => gewicht[k] > .999f && amBrustbein[knochen[k]])).ToArray();
    }

    internal KleiderVat(MeshInstance3D[] teile, Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[][] grund)
    {
        Grund = grund;
        _kopf = sk.FindBone("Head");
        _kopfInvers = sk.GetBoneGlobalRest(_kopf).AffineInverse();
        _kopfPosen = new Transform3D[grund.Length + 1];
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var uv = new List<Vector2>();
        var schnitt = new List<Vector2>();
        var kennung = new List<Color>();
        var wege = new List<float>();
        var index = new List<int>();
        var schichten = new List<(Texture2D? Bild, Color Ton)>();
        int vorher = 0;
        foreach (var teil in teile)
        for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
        {
            var mat = teil.GetActiveMaterial(i);
            if (mat?.ResourceName.Contains("Hornhaut") == true) continue;
            var nah = mat as ShaderMaterial;
            var original = mat as BaseMaterial3D;
            int zone = nah?.GetShaderParameter("nahzone").AsInt32() ?? 0;
            var a = teil.Mesh.SurfaceGetArrays(i);
            var muster = a[(int)A.TexUV2].AsVector2Array();
            var textur = a[(int)A.TexUV].AsVector2Array();
            var weg = a[(int)A.Custom0].VariantType == Variant.Type.Nil ? [] : a[(int)A.Custom0].AsFloat32Array(); // vier Zahlen je Ecke
            var alt = a[(int)A.Index].AsInt32Array();
            if (alt.Length == 0) alt = Enumerable.Range(0, a[(int)A.Vertex].AsVector3Array().Length).ToArray();
            vorher += alt.Length;
            var starr = Starr(teil.Skin, sk, a);
            var dreiecke = Fernindex(zone, alt, muster, mass);
            if (dreiecke.Length == 0) continue;
            if (dreiecke.Length >= 1500 && zone is 0 or 1 or 7 &&
                original?.Transparency is null or BaseMaterial3D.TransparencyEnum.Disabled)
                dreiecke = Innenkanten(dreiecke, a[(int)A.Vertex].AsVector3Array(), a[(int)A.Normal].AsVector3Array(),
                    // Kragenkanten bleiben, sonst wandern Hautgrenze, Leinen und Borte.
                    // Dazu alle starr gebundenen Ecken im Umkreis, auch die der Haut darunter.
                    e => starr[e] && (weg.Length == 0 || weg[4 * e] < .1f) ||
                        weg.Length > 0 && weg[4 * e] > -.01f && weg[4 * e] < mass.KragenLeinen - mass.HalsInnen + .012f);

            // Die fünf Stoffe beziehen Muster und Farben wie nah aus dem
            // Katalog. Freie Haut, Augen und gebundene Karten behalten ihr Bild.
            int schicht = 0;
            if (zone is 0 or 1 or 6)
            {
                var bild = original?.AlbedoTexture ?? nah?.GetShaderParameter("haut").As<Texture2D>();
                var ton = original?.AlbedoColor ?? nah?.GetShaderParameter("ton").AsColor() ?? Colors.White;
                if (!schichten.Contains((bild, ton))) schichten.Add((bild, ton));
                schicht = 1 + schichten.IndexOf((bild, ton));
            }
            float maske = original?.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor
                ? original.AlphaScissorThreshold : 0f;
            var code = new Color(zone / 255f, schicht / 255f, maske);
            int start = punkte.Count;
            var ecken = dreiecke.Distinct().ToArray();
            var f = new Flaeche(teil, i, sk, a, start, ecken);
            _flaechen.Add(f);
            var ziel = new int[f.Punkte.Length];
            foreach (int e in ecken)
            {
                ziel[e] = punkte.Count;
                punkte.Add(f.Punkte[e]);
                normalen.Add(f.Normalen[e]);
                uv.Add(textur.Length > 0 ? textur[e] : Vector2.Zero);
                schnitt.Add(muster.Length > 0 ? muster[e] : Vector2.Zero);
                kennung.Add(code);
                if (weg.Length > 0) wege.AddRange(weg.AsSpan(4 * e, 4));
                else wege.AddRange([0, 0, 0, 0]);
            }
            index.AddRange(dreiecke.Select(e => ziel[e]));
        }

        // VERTEX_ID adressiert die dicht gepackten Spalten. Große Modelle
        // belegen mehrere Zeilen je Bild, auch mit zusätzlichen Haarkarten.
        _breite = Math.Min(4096, punkte.Count);
        int zeilen = (punkte.Count + _breite - 1) / _breite;
        _hoehe = (grund.Length + 1) * zeilen;
        _schritt = zeilen * _breite;
        _lage = new byte[_breite * _hoehe * 8];
        _richtung = new byte[_breite * _hoehe * 4];
        _stoff = KleiderNetz.Stoff(satz, mass, 0, schichten: schichten.Count);
        _stoff.SetShaderParameter("bildhoehe", zeilen);
        _stoff.SetShaderParameter("stand", grund.Length);
        for (int i = 0; i < schichten.Count; i++)
        {
            _stoff.SetShaderParameter($"ton{i+1}", schichten[i].Ton);
            if (schichten[i].Bild is { } bild) _stoff.SetShaderParameter($"haut{i+1}", bild);
        }
        var daten = new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex] = punkte.ToArray();
        daten[(int)A.Normal] = normalen.ToArray();
        daten[(int)A.TexUV] = uv.ToArray();
        daten[(int)A.TexUV2] = schnitt.ToArray();
        daten[(int)A.Color] = kennung.ToArray();
        daten[(int)A.Custom0] = wege.ToArray();
        daten[(int)A.Index] = index.ToArray();
        _netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, flags: KleiderNetz.WegFormat);
        _netz.SurfaceSetMaterial(0, _stoff);
        _netz.CustomAabb = new Aabb(-1, -.2f, -1, 2, 2.4f, 2);
        GD.Print($"[Stadtgewand] VAT {_flaechen.Count} Flächen in einer, {vorher/3} → {index.Count/3} Dreiecke, {punkte.Count} Ecken");
    }

    internal void Backen(int bild, Skeleton3D sk)
    {
        _kopfPosen[bild] = sk.GetBoneGlobalPose(_kopf) * _kopfInvers;
        foreach (var f in _flaechen) f.Backen(bild * _schritt, sk, _lage, _richtung);
    }

    internal void Fertig()
    {
        using var lage = Image.CreateFromData(_breite, _hoehe, false, Image.Format.Rgbah, _lage);
        using var normal = Image.CreateFromData(_breite, _hoehe, false, Image.Format.Rgba8, _richtung);
        _stoff.SetShaderParameter("lage", ImageTexture.CreateFromImage(lage));
        _stoff.SetShaderParameter("richtung", ImageTexture.CreateFromImage(normal));
        _lage = _richtung = [];
        _flaechen.Clear();
    }

    internal MeshInstance3D Instanz(Node3D eltern, Vector4 auswahl=default)
    {
        var fern=new MeshInstance3D { Name="Stufe20VAT", Mesh=_netz, Visible=false };
        eltern.AddChild(fern);
        fern.SetInstanceShaderParameter("wahl",auswahl);
        return fern;
    }
    /// <summary>Zeigt die Fassung in diesem Bild und gibt die Kopfpose (Binderaum) dazu zurück, damit die Haarkarten mitgehen.</summary>
    internal Transform3D Zeigen(MeshInstance3D fern, double phase, float ganganteil)
    {
        float bild=(float)(phase*Grund.Length)%Grund.Length;
        var zeile = new Vector4((int)bild, ((int)bild+1)%Grund.Length, bild-(int)bild, ganganteil);
        fern.SetInstanceShaderParameter("zeile",zeile);
        fern.Visible=true;
        var gehen = _kopfPosen[(int)zeile.X].InterpolateWith(_kopfPosen[(int)zeile.Y], zeile.Z);
        return _kopfPosen[Grund.Length].InterpolateWith(gehen, Math.Clamp(ganganteil, 0f, 1f));
    }
}
