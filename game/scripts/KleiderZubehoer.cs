using Godot;
using A=Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ringe im Binderaum des jeweiligen Stufe-20-Körpers. Jede Ecke folgt
// höchstens vier Knochen. Auch die Schuhe bleiben Teil derselben VAT.
internal sealed class KleiderZubehoer(Skeleton3D sk, FigurenLod.Gewandsatz satz)
{
    private readonly bool frau = satz.Lang;
    private readonly List<Vector3> _punkte=[], _normalen=[];
    private readonly List<Vector2> _muster=[];
    private readonly List<int> _index=[], _knochen=[];
    private readonly List<float> _anteile=[];
    private readonly Dictionary<int,int> _plaetze=new();
    private readonly Skin _haut=new();

    private int Bindung(int knochen)
    {
        if (knochen<0) throw new InvalidOperationException("Stufe 20 ohne Kleiderbindung");
        if (!_plaetze.TryGetValue(knochen,out int platz))
        {
            _plaetze[knochen]=platz=_haut.GetBindCount();
            _haut.AddBind(knochen,sk.GetBoneGlobalRest(knochen).AffineInverse());
        }
        return platz;
    }

    private readonly record struct Ecke(Vector3 Ort,Vector2 Uv,float Anteil=0);
    private void Bahn(int umfang, int reihen, int a, int b, Func<int,float,Ecke> form)
    {
        int start=_punkte.Count, breite=umfang+1;
        int links=Bindung(a), rechts=Bindung(b);
        for (int j=0;j<=reihen;j++)
        for (int k=0;k<=umfang;k++)
        {
            var e=form(j,k/(float)umfang);
            int i=_punkte.Count;
            _punkte.Add(e.Ort);
            _muster.Add(e.Uv);
            _knochen.AddRange([links,rechts,0,0]);
            _anteile.AddRange([1-e.Anteil,e.Anteil,0,0]);
            if (j<reihen && k<umfang)
                _index.AddRange([i,i+1,i+breite,i+1,i+breite+1,i+breite]);
        }
        for (int j=0;j<=reihen;j++)
        for (int k=0;k<=umfang;k++)
        {
            int i=start+j*breite+k;
            bool zu=_punkte[start+j*breite].DistanceSquaredTo(_punkte[start+j*breite+umfang])<1e-8f;
            int vor=k==0?(zu?umfang-1:0):k-1, nach=k==umfang?(zu?1:umfang):k+1;
            var quer=_punkte[i-k+nach]-_punkte[i-k+vor];
            var hoch=_punkte[j==0?i:i-breite]-_punkte[j==reihen?i:i+breite];
            var n=quer.Cross(hoch).Normalized();
            _normalen.Add(n==Vector3.Zero?Vector3.Up:n);
        }
    }

    private MeshInstance3D Anlegen(int zone, int platz)
    {
        var daten=new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex]=_punkte.ToArray();
        daten[(int)A.Normal]=_normalen.ToArray();
        daten[(int)A.TexUV]=_punkte.Select(p=>new Vector2(p.X,p.Y)).ToArray();
        daten[(int)A.TexUV2]=_muster.ToArray();
        daten[(int)A.Bones]=_knochen.ToArray();
        daten[(int)A.Weights]=_anteile.ToArray();
        daten[(int)A.Index]=_index.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten);
        mesh.SurfaceSetMaterial(0,KleiderNetz.Stoff(satz,zone));
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(satz,platz), Mesh=mesh, Skin=_haut, Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }

    internal MeshInstance3D Schuhe()
    {
        // Höhe, halbe Breite, Ferse, Spitze. Die letzte Bahn schließt die Sohle.
        (float y,float x,float hinten,float vorn)[] schnitt=[
            (.108f,.035f,-.122f,-.013f),(.103f,.049f,-.131f,-.006f),
            (.087f,.052f,-.137f,.012f),(.066f,.055f,-.139f,.074f),
            (.046f,.059f,-.141f,.151f),(.029f,.061f,-.14f,.174f),
            (.013f,.062f,-.14f,.178f),(.003f,.061f,-.138f,.176f),
            (.001f,0,.005f,.005f)];
        foreach (string seite in new[]{"l","r"})
        {
            int fuss=sk.FindBone("foot_"+seite), zehe=sk.FindBone("ball_"+seite);
            var ferse=sk.GetBoneGlobalRest(fuss).Origin;
            var ballen=sk.GetBoneGlobalRest(zehe).Origin;
            Bahn(24,schnitt.Length-1,fuss,zehe,(j,u)=>{
                var (y,x,h,v)=schnitt[j];
                if (frau) { x*=.91f; v=v*.88f-.017f; h-=.005f; }
                float a=u*Mathf.Tau, c=Mathf.Cos(a);
                float z=Mathf.Lerp(h,v,(c+1)*.5f);
                float t=Mathf.Clamp((z-ferse.Z)/(ballen.Z-ferse.Z),0,1.35f);
                float quer=x*Mathf.Sin(a)*(1+.12f*c);
                float mitte=Mathf.Lerp(ferse.X,ballen.X,t);
                var ort=new Vector3(mitte+quer,y,z);
                return new Ecke(ort,new Vector2(quer*Mathf.Sign(ferse.X),z),
                    Mathf.SmoothStep(ballen.Z-.035f,ballen.Z+.061f,z));
            });
        }
        return Anlegen(3,0);
    }

    // Die Konturen stammen aus den vier getrennten Kopfschnitten in
    // tools/modelle/kp1_bauen.py. Im Stadtgewand gibt es keine Haarfläche.
    private sealed record Kopfschnitt(string[] Knochen, float[][] Punkte, float[][] Normalen,
        float[][] Muster, int[][] Bindung, float[][] Gewicht, int[][] Dreiecke, float[][] Kette);

    private static readonly Lazy<Kopfschnitt> Mann = new(() => Lesen("m_m1"));
    private static readonly Lazy<Kopfschnitt> Frau = new(() => Lesen("m_w1"));

    private static Kopfschnitt Lesen(string id) =>
        System.Text.Json.JsonSerializer.Deserialize<Kopfschnitt>(
            Godot.FileAccess.GetFileAsString($"res://daten/schnitt_{id}.json"))
        ?? throw new System.IO.InvalidDataException($"Kopfschnitt fehlt für {id}");

    private static Vector3 Vektor(float[] p) => new(p[0],p[1],p[2]);
    internal static Vector3[] Zipfelbahn() => Mann.Value.Kette.Select(p => Vektor(p) * .001f).ToArray();

    private static readonly Lazy<Kopfschnitt> Barett = new(() => Lesen("m_m1_barett"));

    internal MeshInstance3D Kopf(bool barett)
    {
        var schnitt = (frau ? Frau : barett ? Barett : Mann).Value;
        var plaetze = new Dictionary<int, int>();
        for (int i = 0; i < schnitt.Punkte.Length; i++)
        {
            _punkte.Add(Vektor(schnitt.Punkte[i]) * .001f);
            _normalen.Add(Vektor(schnitt.Normalen[i]));
            _muster.Add(new Vector2(schnitt.Muster[i][0], schnitt.Muster[i][1]));
            for (int j = 0; j < 4; j++)
            {
                float anteil = schnitt.Gewicht[i][j];
                int id = schnitt.Bindung[i][j];
                int platz = 0;
                if (anteil > 0 && !plaetze.TryGetValue(id, out platz))
                    plaetze[id] = platz = Bindung(sk.FindBone(schnitt.Knochen[id]));
                _knochen.Add(platz);
                _anteile.Add(anteil);
            }
        }
        // glTF läuft von außen gegen den Uhrzeigersinn, Godot im Uhrzeigersinn.
        foreach (var d in schnitt.Dreiecke) _index.AddRange([d[0],d[2],d[1]]);
        return Anlegen(4,4);
    }
}
