using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ein gemeinsamer Satz je Probekörper, nur für die Lebensdauer der Szene.
// Alle Flächen einschließlich Wäsche, Augen und Achselkorrekturen berücksichtigen.
internal sealed class KleiderVat
{
    internal readonly Vector3[][] Grund;
    // Bewegung aus dem Binderaum für die separaten Haarkarten, einschließlich Stand.
    private readonly Transform3D[] _kopfPosen;
    private readonly Transform3D _kopfInvers;
    private readonly int _kopf;
    private readonly ArrayMesh _netz = new();
    private readonly List<Flaeche> _flaechen = new();

    private sealed class Flaeche
    {
        internal readonly MeshInstance3D Teil;
        internal readonly Vector3[] Punkte, Normalen;
        internal readonly Vector3[][] Formen, Formnormalen;
        internal readonly int[] Knochen, Bindung;
        internal readonly float[] Gewicht;
        internal readonly Transform3D[] Invers;
        internal readonly byte[] Lage, Richtung;
        internal readonly ShaderMaterial Stoff;
        internal readonly bool Relativ;
        internal Flaeche(MeshInstance3D teil, int i, Skeleton3D sk, int zeilen, ArrayMesh netz, bool lang, int zone)
        {
            Teil=teil;
            var a=teil.Mesh.SurfaceGetArrays(i);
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
            Lage=new byte[Punkte.Length*zeilen*8];
            Richtung=new byte[Punkte.Length*zeilen*4];
            var fern=new Godot.Collections.Array();
            fern.Resize((int)A.Max);
            foreach (var feld in new[]{A.Vertex,A.Normal,A.TexUV,A.TexUV2,A.Index}) fern[(int)feld]=a[(int)feld];
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,fern);
            var mat=teil.GetActiveMaterial(i);
            if (mat is ShaderMaterial schnitt) zone=schnitt.GetShaderParameter("zone").AsInt32();
            Stoff=KleiderNetz.Stoff(lang,zone,true,mat as BaseMaterial3D);
            if (mat is ShaderMaterial nah)
                foreach (var name in new[]{"ton","haut"}) Stoff.SetShaderParameter(name,nah.GetShaderParameter(name));
            netz.SurfaceSetMaterial(netz.GetSurfaceCount()-1,Stoff);
        }

        internal void Backen(int z, Skeleton3D sk)
        {
            var haut=Bindung.Select((b,i)=>sk.GetBoneGlobalPose(b)*Invers[i]).ToArray();
            var werte=Enumerable.Range(0,Formen.Length).Select(Teil.GetBlendShapeValue).ToArray();
            int einfluesse=Knochen.Length/Punkte.Length;
            for (int i=0;i<Punkte.Length;i++)
            {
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
                int q=(z*Punkte.Length+i)*4;
                for (int c=0;c<3;c++)
                {
                    BitConverter.TryWriteBytes(Lage.AsSpan((q+c)*2,2),(Half)ziel[c]);
                    Richtung[q+c]=(byte)Math.Clamp(Mathf.RoundToInt((normal[c]+1)*127.5f),0,255);
                }
                Richtung[q+3]=255;
            }
        }
        internal void Fertig(int zeilen)
        {
            using var lage=Image.CreateFromData(Punkte.Length,zeilen,false,Image.Format.Rgbah,Lage);
            using var normal=Image.CreateFromData(Punkte.Length,zeilen,false,Image.Format.Rgba8,Richtung);
            Stoff.SetShaderParameter("lage",ImageTexture.CreateFromImage(lage));
            Stoff.SetShaderParameter("richtung",ImageTexture.CreateFromImage(normal));
        }
    }

    internal KleiderVat(MeshInstance3D[] teile, MeshInstance3D rumpf, MeshInstance3D saum, Skeleton3D sk, bool lang, Vector3[][] grund)
    {
        Grund=grund;
        _kopf=sk.FindBone("Head");
        _kopfInvers=sk.GetBoneGlobalRest(_kopf).AffineInverse();
        _kopfPosen=new Transform3D[grund.Length+1];
        foreach (var teil in teile)
        for (int i=0;i<teil.Mesh.GetSurfaceCount();i++)
        {
            if (teil.GetActiveMaterial(i)?.ResourceName.Contains("Hornhaut")==true) continue;
            _flaechen.Add(new Flaeche(teil,i,sk,grund.Length+1,_netz,lang,teil==rumpf?1:teil==saum?2:0));
        }
        _netz.CustomAabb=new Aabb(-1,-.2f,-1,2,2.4f,2);
    }
    internal void Backen(int bild, Skeleton3D sk)
    {
        _kopfPosen[bild]=sk.GetBoneGlobalPose(_kopf)*_kopfInvers;
        foreach (var f in _flaechen) f.Backen(bild,sk);
    }
    internal void Fertig()
    {
        foreach (var f in _flaechen) f.Fertig(Grund.Length+1);
        GD.Print($"[KS9] VAT {_flaechen.Count} Flächen, {_flaechen.Sum(f=>f.Lage.Length+f.Richtung.Length)} Byte");
        _flaechen.Clear();
    }
    internal MeshInstance3D Instanz(Node3D eltern, Vector4 auswahl=default)
    {
        var fern=new MeshInstance3D { Name="Stufe20VAT", Mesh=_netz, Visible=false };
        eltern.AddChild(fern);
        fern.SetInstanceShaderParameter("wahl",auswahl);
        return fern;
    }
    internal Transform3D Zeigen(MeshInstance3D fern, double phase, bool geht)
    {
        float bild=(float)(phase*Grund.Length)%Grund.Length;
        var zeile=geht ? new Vector3((int)bild,((int)bild+1)%Grund.Length,bild-(int)bild)
            : new Vector3(Grund.Length,Grund.Length,0);
        fern.SetInstanceShaderParameter("zeile",zeile);
        fern.Visible=true;
        return _kopfPosen[(int)zeile.X].InterpolateWith(_kopfPosen[(int)zeile.Y],zeile.Z);
    }
}
