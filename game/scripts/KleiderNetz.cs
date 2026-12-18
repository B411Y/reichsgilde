using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// KS-8. Das enganliegende Oberteil ersetzt die abgedeckte Haut
// auf einer lokalen Kopie einschließlich aller Achselformen. Keine zweite Haut.
internal static class KleiderNetz
{
    private static Shader? _shader;
    internal static ShaderMaterial Stoff(bool lang, int zone, bool vat, BaseMaterial3D? original = null)
    {
        var mat = new ShaderMaterial { Shader = _shader ??= new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled;
            uniform sampler2D lage : filter_nearest, repeat_disable;
            uniform sampler2D richtung : filter_nearest, repeat_disable;
            uniform sampler2D haut : source_color, filter_linear_mipmap, hint_default_white;
            uniform vec4 ton : source_color = vec4(1.);
            instance uniform vec4 wahl;
            uniform sampler2D muster0 : filter_linear_mipmap, repeat_enable;
            uniform vec4 palette0[5];
            uniform sampler2D muster1 : filter_linear_mipmap, repeat_enable;
            uniform vec4 palette1[5];
            uniform sampler2D muster2 : filter_linear_mipmap, repeat_enable;
            uniform vec4 palette2[5];
            uniform sampler2D muster3 : filter_linear_mipmap, repeat_enable;
            uniform vec4 palette3[5];
            uniform sampler2D muster4 : filter_linear_mipmap, repeat_enable;
            uniform vec4 palette4[5];
            uniform int zone;
            uniform bool gebacken;
            uniform bool lang;
            instance uniform vec3 zeile;
            varying vec2 schnitt;
            void vertex() {
                schnitt = UV2;
                if (gebacken) {
                    ivec2 a = ivec2(VERTEX_ID, int(zeile.x));
                    ivec2 b = ivec2(VERTEX_ID, int(zeile.y));
                    VERTEX = mix(texelFetch(lage,a,0).xyz, texelFetch(lage,b,0).xyz, zeile.z);
                    NORMAL = normalize(mix(texelFetch(richtung,a,0).xyz,texelFetch(richtung,b,0).xyz,zeile.z)*2.-1.);
                }
            }
            float streifen(float x, float mitte, float breite) {
                return 1.-smoothstep(breite,breite+max(.001,fwidth(x)),abs(x-mitte));
            }
            void fragment() {
                vec4 basis = texture(haut,UV)*ton;
                vec3 farbe = basis.rgb;
                vec3 band = vec3(.45,.259,.095);
                vec3 leder = vec3(.087,.043,.024);
                vec2 p = schnitt;
                // Fünf voneinander unabhängige Farben, dieselbe Auswahl in der VAT.
                int code = int(round(wahl.w));
                vec3 wolle = palette3[code%5].rgb;
                vec3 tuch = wolle*texture(muster3,p*3.).r/.753;
                vec3 leinen = palette2[int(round(wahl.z))].rgb*texture(muster2,p*4.).r/.753;
                if (zone==1 || zone==6) {
                    float y = p.y;
                    float x = abs(p.x);
                    if (y < (lang?1.034:1.108)) discard;
                    float kragen = length(vec2(x,(y-(lang?1.438:1.55))*.76));
                    float bund = lang?.618:.682;
                    if (x<bund && kragen>.067) {
                        // Das Leinen bleibt am Hals und unter den Wollärmeln sichtbar.
                        if (zone==6 || x>bund-.042 || kragen<(lang?.112:.098)) {
                            farbe = leinen*(1.-.22*max(streifen(kragen,.072,.002),streifen(x,bund-.009,.002)));
                            if (!lang && y>1.418) farbe *= 1.-.6*streifen(x,0.,.002);
                        } else {
                            farbe = mix(tuch,band,max(streifen(kragen,lang?.116:.102,.003),streifen(x,bund-.052,.005)));
                            farbe *= 1.-.25*streifen(x,.002,.001)*step(1.15,y);
                        }
                    }
                }
                if (zone==7) {
                    if (p.y<.079 || p.y>(lang?.495:.76)) discard;
                    farbe=palette1[int(round(wahl.y))].rgb*texture(muster1,p*4.).r/.753;
                    farbe*=1.-.26*streifen(p.y,.115,.003)-.18*streifen(p.y,.126,.002);
                    if (lang) farbe=mix(farbe,leder,streifen(p.y,.47,.008));
                }
                if (zone==3) {
                    // UV2 auf dem Schuh in Modellmetern, x nach außen, y nach vorn.
                    float h=UV.y;
                    farbe=palette0[int(round(wahl.x))].rgb*texture(muster0,p*6.).r/.753;
                    float riemen=lang?streifen(p.y,-.014,.009):streifen(p.x,.047,.005);
                    if(h>.046) farbe=mix(farbe,leder,riemen*.78);
                    if(!lang && p.x>.035 && h>.047 && p.y<.012)
                        farbe+=band*.5*max(streifen(p.y,-.026,.003),streifen(p.y,-.046,.003));
                    if(h<.013) farbe=leder*.48;
                    farbe*=1.+.23*streifen(h,.016,.0015)-.28*streifen(h,.092,.002);
                }
                if (zone==4) {
                    farbe=palette4[code/5].rgb*texture(muster4,p*vec2(2.,1.)).r/.753;
                    float rand = min(p.x,1.-p.x);
                    farbe*=1.+.19*streifen(rand,.019,.006)-.21*streifen(rand,.034,.003);
                    farbe*=1.-.22*streifen(p.y,.965,.006)+.13*streifen(p.y,.984,.008);
                }
                if (zone==5) {
                    farbe=leinen*(1.-.23*streifen(p.y,.975,.004));
                }
                if (zone==2) {
                    float t = p.y;
                    float v = t*(lang?.90:.565);
                    float saum = (1.-t)*(lang?.90:.565);
                    farbe = tuch*(.975+.05*cos(6.283185*p.x*12.));
                    farbe = mix(farbe,band,streifen(saum,.024,.004)+.62*streifen(saum,.011,.002));
                    farbe *= 1.-.35*streifen(saum,.034,.002);
                    if (v>=0. && v<.029) {
                        farbe = leder*(1.+.38*cos(190.*v));
                        farbe += band*.45*max(streifen(v,.026,.001),streifen(v,.003,.001));
                        float u = min(p.x,1.-p.x);
                        if (u<.033 && abs(v-.0145)<.012 && (u>.026 || abs(v-.0145)>.009)) farbe = band;
                    }
                }
                ALBEDO = farbe;
                ROUGHNESS = .87;
            }
            """ } };
        mat.SetShaderParameter("lang", lang);
        mat.SetShaderParameter("zone", zone);
        mat.SetShaderParameter("gebacken", vat);
        KleiderKatalog.Belegen(mat,lang);
        if (original != null)
        {
            mat.SetShaderParameter("ton", original.AlbedoColor);
            if (original.AlbedoTexture != null) mat.SetShaderParameter("haut", original.AlbedoTexture);
        }
        return mat;
    }

    // Nur die tatsächlich benötigten Punkte der Waden und Knie übernehmen.
    // Auf dem Körper selbst entfallen diese Dreiecke samt Fuß und Zehen.
    internal static MeshInstance3D Beine(Skeleton3D sk, MeshInstance3D rumpf, bool frau)
    {
        var mesh=new ArrayMesh();
        for (int i=0;i<rumpf.Mesh.GetSurfaceCount();i++)
        {
            var a=rumpf.Mesh.SurfaceGetArrays(i);
            var v=a[(int)A.Vertex].AsVector3Array();
            var index=a[(int)A.Index].AsInt32Array().Chunk(3)
                .Where(d=>d.Any(j=>v[j].Y>.07f) && d.Any(j=>v[j].Y<(frau?.51f:.78f)))
                .SelectMany(d=>d).ToArray();
            if (index.Length==0) continue;
            var ids=index.Distinct().ToArray();
            var neu=new int[v.Length];
            for(int j=0;j<ids.Length;j++) neu[ids[j]]=j;
            var n=a[(int)A.Normal].AsVector3Array();
            var b=a[(int)A.Bones].AsInt32Array();
            var w=a[(int)A.Weights].AsFloat32Array();
            int anzahl=b.Length/v.Length;
            var slots=ids.SelectMany(j=>Enumerable.Range(j*anzahl,anzahl)).ToArray();
            var daten=new Godot.Collections.Array();
            daten.Resize((int)A.Max);
            float Reserve(float y)=>.002f+.003f*Mathf.Exp(-Mathf.Pow((y-(frau?.494f:.53f))/.04f,2));
            daten[(int)A.Vertex]=ids.Select(j=>v[j]+n[j]*Reserve(v[j].Y)).ToArray();
            daten[(int)A.Normal]=ids.Select(j=>n[j]).ToArray();
            daten[(int)A.TexUV2]=ids.Select(j=>new Vector2(v[j].X,v[j].Y)).ToArray();
            daten[(int)A.Bones]=slots.Select(j=>b[j]).ToArray();
            daten[(int)A.Weights]=slots.Select(j=>w[j]).ToArray();
            daten[(int)A.Index]=index.Select(j=>neu[j]).ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten,flags:
                anzahl==8?Mesh.ArrayFormat.FlagUse8BoneWeights:0);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,Stoff(frau,7,false));
        }
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(frau,1),Mesh=mesh,Skin=rumpf.Skin,Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }

    internal static ArrayMesh Oberteil(MeshInstance3D rumpf, bool lang)
    {
        var alt = (ArrayMesh)rumpf.Mesh;
        var neu = new ArrayMesh { BlendShapeMode = alt.BlendShapeMode };
        for (int j = 0; j < alt.GetBlendShapeCount(); j++) neu.AddBlendShape(alt.GetBlendShapeName(j));
        for (int i = 0; i < alt.GetSurfaceCount(); i++)
        {
            var a = alt.SurfaceGetArrays(i);
            var v = a[(int)A.Vertex].AsVector3Array();
            a[(int)A.TexUV2] = v.Select(p => new Vector2(p.X,p.Y)).ToArray();
            // Kleine Stoffzugabe an Ärmel und Rumpf. Dieselben Achselformen
            // und dasselbe Skinning wie die überdeckte Haut.
            var normalen = a[(int)A.Normal].AsVector3Array();
            for (int j=0;j<v.Length;j++)
            {
                float x=Mathf.Abs(v[j].X), y=v[j].Y;
                float hals=new Vector2(x,(y-(lang?1.438f:1.55f))*.76f).Length();
                float zugabe=.009f*Mathf.SmoothStep(.067f,.109f,hals)*(1-Mathf.SmoothStep(lang?.575f:.64f,lang?.618f:.682f,x));
                v[j]+=normalen[j]*zugabe;
                // Das verdeckte Ende des Oberteils einziehen, damit auch beim
                // Verdrehen der Wirbelsäule keine abgeschnittene Kante vorsteht.
                float bund=lang?1.036f:1.110f, mitte=lang?-.008f:.029f;
                float faktor=.68f+.32f*Mathf.SmoothStep(bund+.015f,bund+.079f,y);
                v[j].X*=faktor;
                v[j].Z=mitte+(v[j].Z-mitte)*faktor;
            }
            a[(int)A.Vertex]=v;
            // Die Rumpfmaske lässt unter der Raffung einen Ring Überstand.
            var index = a[(int)A.Index].AsInt32Array();
            bool Verdeckt(int n) => v[n].Y < (lang ? .978f : 1.055f);
            var rest = index.Chunk(3).Where(d => !d.All(Verdeckt)).SelectMany(d => d).ToArray();
            if (rest.Length == 0) continue;
            a[(int)A.Index] = rest;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,alt.SurfaceGetBlendShapeArrays(i));
            neu.SurfaceSetMaterial(neu.GetSurfaceCount()-1, Stoff(lang,1,false,alt.SurfaceGetMaterial(i) as BaseMaterial3D));
        }
        return neu;
    }

    internal static MeshInstance3D Saum(Skeleton3D sk, bool lang, Vector3[] ruhe, int erster, bool hemd=false)
    {
        const int umfang = 48, ringe = 18, breite = umfang+1;
        const int raffung = 7;
        var v = new Vector3[breite*(ringe+1+raffung)];
        var uv = new Vector2[v.Length];
        var knochen = new int[v.Length*4];
        var gewichte = new float[knochen.Length];
        var index = new List<int>();
        var skin = new Skin();
        for (int i=0; i<ruhe.Length; i++)
            skin.AddBind(erster+i,new Transform3D(Basis.Identity,-ruhe[i]));
        for (int j=0; j<=ringe; j++)
        for (int k=0; k<=umfang; k++)
        {
            int n=(j+raffung)*breite+k;
            float t=(float)j/ringe, u=(float)k/umfang, a=Mathf.Tau*u;
            float laenge=t;
            if (hemd) t*=lang?.906f:.894f;
            int g=Math.Min(2,(int)(t*3)), b=k/6%8;
            float h=t*3-g, s=(k%6)/6f;
            int l=b*4+g, r=((b+1)%8)*4+g;
            var z=ruhe[g].Lerp(ruhe[g+1],h);
            var x=ruhe[8+g].Lerp(ruhe[9+g],h);
            float falte=(.020f*t)*Mathf.Sin(a*12+.6f*t+.3f*Mathf.Cos(3*a)) + .005f*t*Mathf.Sin(7*a);
            var m=(z+ruhe[16+g].Lerp(ruhe[17+g],h))*.5f;
            v[n]=m+new Vector3(Mathf.Sin(a)*(x.X-m.X+falte),0,Mathf.Cos(a)*(z.Z-m.Z+falte));
            // Der verdeckte Hemdrock hängt an denselben Bahnen. Sein Saum
            // liegt beim Kleid 85 mm, beim kurzen Kittel 60 mm höher.
            if (hemd) v[n]=m+(v[n]-m)*.94f;
            uv[n]=new Vector2(u,laenge);
            int i=n*4;
            knochen[i]=l; knochen[i+1]=r; knochen[i+2]=l+1; knochen[i+3]=r+1;
            gewichte[i]=(1-s)*(1-h); gewichte[i+1]=s*(1-h); gewichte[i+2]=(1-s)*h; gewichte[i+3]=s*h;
            if (k<umfang && j<ringe) index.AddRange([n,n+1,n+breite,n+1,n+breite+1,n+breite]);
        }
        var normal=new Vector3[v.Length];
        // Der Lederriemen ist ein 29 mm breiter Bereich derselben Fläche.
        // Die Raffung wächst aus dem Bund, läuft weich im Oberteil aus und
        // verschwindet dort unter dem Stoff. Kein waagerechter Deckring.
        var mitte=(ruhe[0]+ruhe[16])*.5f;
        for (int j=0;j<raffung;j++)
        for (int k=0;k<=umfang;k++)
        {
            int n=j*breite+k, basis=raffung*breite+k;
            float t=1-j/(float)raffung, a=Mathf.Tau*k/umfang;
            float hoehe=t*.105f;
            float welle=Mathf.Sin(12*a+.45f*Mathf.Cos(3*a)+t*.7f);
            float zug=(.004f+.0035f*welle)*Mathf.Sin(Mathf.Pi*t)
                -.025f*Mathf.SmoothStep(.35f,1,t);
            var radius=v[basis]-mitte;
            v[n]=v[basis]+radius.Normalized()*zug+Vector3.Up*hoehe;
            uv[n]=new Vector2(uv[basis].X,-hoehe/(lang?.90f:.565f));
            Array.Copy(knochen,basis*4,knochen,n*4,4);
            Array.Copy(gewichte,basis*4,gewichte,n*4,4);
            if(k<umfang) index.AddRange([n,n+1,n+breite,n+1,n+breite+1,n+breite]);
        }
        for (int j=0;j<=ringe+raffung;j++)
        for (int k=0;k<=umfang;k++)
        {
            int n=j*breite+k;
            var quer=v[j*breite+(k+1)%umfang]-v[j*breite+(k+umfang-1)%umfang];
            var hoch=v[Math.Max(0,j-1)*breite+k]-v[Math.Min(ringe+raffung,j+1)*breite+k];
            normal[n]=quer.Cross(hoch).Normalized();
        }
        var daten=new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex]=v; daten[(int)A.Index]=index.ToArray(); daten[(int)A.Normal]=normal;
        daten[(int)A.TexUV2]=uv; daten[(int)A.Bones]=knochen; daten[(int)A.Weights]=gewichte;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten);
        mesh.SurfaceSetMaterial(0,Stoff(lang,hemd?5:2,false));
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(lang,hemd?2:3), Mesh=mesh, Skin=skin, Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }
}
