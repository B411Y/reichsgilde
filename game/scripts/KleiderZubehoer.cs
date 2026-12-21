using Godot;
using A=Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ringe im Binderaum des jeweiligen Stufe-20-Körpers. Jede Ecke folgt
// höchstens zwei Knochen. Auch die Schuhe bleiben Teil derselben VAT.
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

    internal MeshInstance3D Kopf(int zipfel)
    {
        int kopf=sk.FindBone("Head"), brust=sk.FindBone("spine_03");
        // Blicköffnung zwischen Stirn und Kinn. Die Haube endet im Nacken.
        (float y,float x,float z,float offen)[] rand=frau?
            [(1.683f,0,0,0),(1.671f,.052f,.058f,0),(1.65f,.077f,.084f,0),
             (1.614f,.091f,.107f,0),(1.598f,.094f,.109f,.58f),
             (1.57f,.096f,.111f,1.03f),(1.517f,.091f,.111f,1.25f),
             (1.473f,.076f,.108f,1.58f),(1.451f,.061f,.091f,1.92f)]:
            [(1.842f,0,0,0),(1.833f,.061f,.065f,0),(1.80f,.092f,.105f,0),
             (1.759f,.109f,.127f,0),(1.738f,.112f,.133f,.55f),
             (1.695f,.114f,.135f,.90f),(1.623f,.111f,.132f,.96f),
             (1.574f,.108f,.13f,.77f),(1.549f,.113f,.139f,0),(1.511f,.127f,.149f,0)];
        Bahn(32,rand.Length-1,kopf,brust,(j,u)=>{
            var (y,x,z,offen)=rand[j];
            float a=Mathf.Lerp(offen,Mathf.Tau-offen,u);
            float falte=(frau?.006f:.004f)*Mathf.SmoothStep(4,8,j)*Mathf.Cos(10*a);
            var ort=new Vector3((x+falte)*Mathf.Sin(a),y,(frau?-.035f:.006f)+(z+falte)*Mathf.Cos(a));
            return new Ecke(ort,new Vector2(u,j/(rand.Length-1f)),frau?0:Mathf.SmoothStep(6,10,j));
        });
        if (!frau)
        {
            // Der Kragen liegt breit auf den Schultern und fällt vorne spitz.
            Bahn(32,6,kopf,brust,(j,u)=>{
                float a=u*Mathf.Tau,t=j/6f, c=Mathf.Cos(a);
                float y=1.538f-t*(.087f+.103f*Mathf.Pow(Mathf.Abs(c),4));
                float rx=.121f+.152f*t, rz=.141f+.052f*t+.005f*t*Mathf.Sin(10*a);
                return new Ecke(new Vector3(rx*Mathf.Sin(a),y,rz*c-.029f*t),
                    new Vector2(u,t),Mathf.Lerp(.6f,1,t));
            });
            Bahn(12,10,zipfel,zipfel+1,(j,u)=>{
                float a=u*Mathf.Tau,t=j/10f,r=.042f*(1-t)+.003f;
                var ort=new Vector3(r*Mathf.Sin(a),1.81f-.144f*t*t+r*Mathf.Cos(a)*(1-t),
                    -.049f-.157f*t+r*Mathf.Cos(a)*t);
                return new Ecke(ort,new Vector2(u,t),Mathf.SmoothStep(.32f,.9f,t));
            });
        }
        else
        {
            // Knoten und kurze, übereinander gebundene Leinenenden.
            foreach (int seite in new[]{-1,1})
                Bahn(10,6,kopf,kopf,(j,u)=>{
                    float t=j/6f,a=u*Mathf.Tau,r=j==1?.024f:.014f;
                    var ort=new Vector3(seite*t*.038f+r*Mathf.Sin(a),1.49f-.098f*t,
                        -.131f-.028f*t+r*.65f*Mathf.Cos(a));
                    return new Ecke(ort,new Vector2(u,t));
                });
        }
        return Anlegen(4,4);
    }
}