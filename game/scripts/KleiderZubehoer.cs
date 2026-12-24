using Godot;
using A=Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ringe im Binderaum des jeweiligen Stufe-20-Körpers. Jede Ecke folgt
// höchstens vier Knochen. Auch die Schuhe bleiben Teil derselben VAT.
internal sealed class KleiderZubehoer(Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass)
{
    private readonly List<Vector3> _punkte=[], _normalen=[];
    private readonly List<Vector2> _muster=[], _lage=[];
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

    private readonly record struct Ecke(Vector3 Ort,Vector2 Uv,float Anteil,Vector2 Lage);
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
            _lage.Add(e.Lage);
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
        daten[(int)A.TexUV]=_lage.Count>0 ? _lage.ToArray() : _punkte.Select(p=>new Vector2(p.X,p.Y)).ToArray();
        daten[(int)A.TexUV2]=_muster.ToArray();
        daten[(int)A.Bones]=_knochen.ToArray();
        daten[(int)A.Weights]=_anteile.ToArray();
        daten[(int)A.Index]=_index.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten);
        mesh.SurfaceSetMaterial(0,KleiderNetz.Stoff(satz,mass,zone));
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(satz,platz), Mesh=mesh, Skin=_haut, Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }

    internal MeshInstance3D Schuhe()
    {
        // Höhe, halbe Breite, Ferse, Spitze. Die letzte Bahn schließt die Sohle.
        var schnitt=mass.Schuh;
        // Bei gestrecktem Fuß entsteht der Schuh flach und wird um den Knöchel in dessen Lage gedreht.
        float cos=Mathf.Cos(Mathf.DegToRad(mass.SchuhNeigung)), sin=Mathf.Sin(Mathf.DegToRad(mass.SchuhNeigung));
        foreach (string seite in new[]{"l","r"})
        {
            int fuss=sk.FindBone("foot_"+seite), zehe=sk.FindBone("ball_"+seite);
            var ferse=sk.GetBoneGlobalRest(fuss).Origin;
            var ballen=sk.GetBoneGlobalRest(zehe).Origin;
            Bahn(24,schnitt.Length-1,fuss,zehe,(j,u)=>{
                float y=schnitt[j][0], x=schnitt[j][1], h=schnitt[j][2], v=schnitt[j][3];
                float a=u*Mathf.Tau, c=Mathf.Cos(a);
                float z=Mathf.Lerp(h,v,(c+1)*.5f);
                float t=Mathf.Clamp((z-ferse.Z)/(ballen.Z-ferse.Z),0,1.35f);
                float quer=x*Mathf.Sin(a)*(1+.12f*c);
                float mitte=Mathf.Lerp(ferse.X,ballen.X,t);
                if (schnitt[j].Length>4) mitte+=schnitt[j][4]*Mathf.Sign(ferse.X);
                var ort=new Vector3(mitte+quer,y,z);
                if (mass.SchuhNeigung!=0)
                {
                    float hoch=y-mass.SchuhHub-ferse.Y, vor=z-ferse.Z;
                    ort=new Vector3(ort.X,ferse.Y+hoch*cos-vor*sin,ferse.Z+vor*cos+hoch*sin);
                }
                return new Ecke(ort,new Vector2(quer*Mathf.Sign(ferse.X),z),
                    Mathf.SmoothStep(ballen.Z+mass.SchuhBallenAb,ballen.Z+mass.SchuhBallenBis,z),new Vector2(ort.X,y));
            });
        }
        return Anlegen(3,0);
    }

    // Die Konturen stammen aus den vier getrennten Kopfschnitten in
    // tools/modelle/kp1_bauen.py. Im Stadtgewand gibt es keine Haarfläche.
    private sealed record Kopfschnitt(string[] Knochen, float[][] Punkte, float[][] Normalen,
        float[][] Muster, int[][] Bindung, float[][] Gewicht, int[][] Dreiecke, float[][] Kette);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Kopfschnitt> Schnitte = new();

    private static Kopfschnitt Schnitt(string id) =>
        Schnitte.TryGetValue(id, out var schnitt) ? schnitt : Schnitte[id] = Lesen(id);

    private static Kopfschnitt Lesen(string id) =>
        System.Text.Json.JsonSerializer.Deserialize<Kopfschnitt>(
            Godot.FileAccess.GetFileAsString($"res://daten/schnitt_{id}.json"))
        ?? throw new System.IO.InvalidDataException($"Kopfschnitt fehlt für {id}");

    private static Vector3 Vektor(float[] p) => new(p[0],p[1],p[2]);
    internal static Vector3[] Schnittpunkte(string id) => System.Array.ConvertAll(Schnitt(id).Punkte, p => Vektor(p) * .001f);
    internal static Vector3[] Zipfelbahn(string id) => Schnitt(id).Kette.Select(p => Vektor(p) * .001f).ToArray();

    internal MeshInstance3D Kopf(bool barett)
    {
        string name = barett && !satz.Lang ? mass.Kopfschnitt + "_barett" : mass.Kopfschnitt!;
        var schnitt = Schnitt(name);
        var starr = KleiderKopfbindung.Anteile(name);
        int brust = sk.FindBone("spine_03");
        var plaetze = new Dictionary<int, int>();
        for (int i = 0; i < schnitt.Punkte.Length; i++)
        {
            _punkte.Add(Vektor(schnitt.Punkte[i]) * .001f);
            _normalen.Add(Vektor(schnitt.Normalen[i]));
            _muster.Add(new Vector2(schnitt.Muster[i][0], schnitt.Muster[i][1]));
            var knochen = System.Array.ConvertAll(schnitt.Bindung[i], id => sk.FindBone(schnitt.Knochen[id]));
            var gewicht = (float[])schnitt.Gewicht[i].Clone();
            if (i < starr.Length) KleiderKopfbindung.Mischen(knochen, gewicht, brust, starr[i]);
            for (int j = 0; j < 4; j++)
            {
                float anteil = gewicht[j];
                int id = knochen[j];
                int platz = 0;
                if (anteil > 0 && !plaetze.TryGetValue(id, out platz))
                    plaetze[id] = platz = Bindung(id);
                _knochen.Add(platz);
                _anteile.Add(anteil);
            }
        }
        // glTF läuft von außen gegen den Uhrzeigersinn, Godot im Uhrzeigersinn.
        foreach (var d in schnitt.Dreiecke) _index.AddRange([d[0],d[2],d[1]]);
        return Anlegen(4,4);
    }
}
