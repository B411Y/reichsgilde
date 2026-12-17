using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Zwei Probeschnitte. Das enganliegende Oberteil ersetzt die abgedeckte Haut
// auf einer lokalen Kopie einschließlich aller Achselformen. Keine zweite Haut.
internal static class KleiderNetz
{
    internal static ShaderMaterial Stoff(bool lang, int zone, bool vat, BaseMaterial3D? original = null)
    {
        var mat = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled;
            uniform sampler2D lage : filter_nearest, repeat_disable;
            uniform sampler2D richtung : filter_nearest, repeat_disable;
            uniform sampler2D haut : source_color, filter_linear_mipmap, hint_default_white;
            uniform vec4 ton : source_color = vec4(1.);
            uniform vec4 wolle : source_color;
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
                float korn = sin(p.x*612.)*sin(p.y*956.)*.034 + sin(p.y*252.+sin(p.x*67.))*.02;
                vec3 tuch = wolle.rgb*(1.+korn+.022*sin(37.*p.x+sin(25.*p.y)));
                if (zone==1) {
                    float y = p.y;
                    float x = abs(p.x);
                    if (y < (lang?1.012:1.079) && y > (lang?.32:.635)) discard;
                    float kragen = length(vec2(x,(y-(lang?1.438:1.55))*.76));
                    float bund = lang?.627:.689;
                    if (y < bund && x<.3) {
                        farbe = y < .108 ? leder : vec3(.108,.093,.074);
                    } else if (x<bund && kragen>.091) {
                        farbe = mix(tuch,band,max(streifen(kragen,.098,.005),streifen(x,bund-.02,.009)));
                        farbe *= 1.-.44*streifen(x,.002,.001)*step(1.15,y);
                    }
                }
                if (zone==2) {
                    float t = p.y;
                    float v = t*(lang?.90:.565);
                    float saum = (1.-t)*(lang?.90:.565);
                    farbe = tuch*(.975+.05*cos(6.283185*p.x*12.));
                    farbe = mix(farbe,band,streifen(saum,.024,.004)+.62*streifen(saum,.011,.002));
                    farbe *= 1.-.35*streifen(saum,.034,.002);
                    if (v<.051) {
                        farbe = leder*(1.+.38*cos(120.*v));
                        farbe += band*.45*max(streifen(v,.046,.001),streifen(v,.006,.001));
                        float u = min(p.x,1.-p.x);
                        if (u<.033 && abs(v-.026)<.018 && (u>.026 || abs(v-.026)>.013)) farbe = band;
                    }
                }
                ALBEDO = farbe;
                ROUGHNESS = .87;
            }
            """ } };
        mat.SetShaderParameter("lang", lang);
        mat.SetShaderParameter("zone", zone);
        mat.SetShaderParameter("gebacken", vat);
        mat.SetShaderParameter("wolle", new Color(lang ? "455e6b" : "874f42"));
        if (original != null)
        {
            mat.SetShaderParameter("ton", original.AlbedoColor);
            if (original.AlbedoTexture != null) mat.SetShaderParameter("haut", original.AlbedoTexture);
        }
        return mat;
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
            // Haut und Wäsche behalten je einen Ring Überstand am Bund und am Saum.
            var index = a[(int)A.Index].AsInt32Array();
            bool Verdeckt(int n) => v[n].Y < (lang ? .978f : 1.055f) && v[n].Y > (lang ? .32f : .635f);
            var rest = index.Chunk(3).Where(d => !d.All(Verdeckt)).SelectMany(d => d).ToArray();
            if (rest.Length == 0) continue;
            a[(int)A.Index] = rest;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,alt.SurfaceGetBlendShapeArrays(i));
            neu.SurfaceSetMaterial(neu.GetSurfaceCount()-1, Stoff(lang,1,false,alt.SurfaceGetMaterial(i) as BaseMaterial3D));
        }
        return neu;
    }

    internal static MeshInstance3D Saum(Skeleton3D sk, bool lang, Vector3[] ruhe, int erster)
    {
        const int umfang = 48, ringe = 18, breite = umfang+1;
        var v = new Vector3[breite*(ringe+2)];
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
            int n=j*breite+k;
            float t=(float)j/ringe, u=(float)k/umfang, a=Mathf.Tau*u;
            int g=Math.Min(2,j/6), b=k/6%8;
            float h=t*3-g, s=(k%6)/6f;
            int l=b*4+g, r=((b+1)%8)*4+g;
            var z=ruhe[g].Lerp(ruhe[g+1],h);
            var x=ruhe[8+g].Lerp(ruhe[9+g],h);
            float falte=(.002f+.018f*t)*Mathf.Sin(a*12+.6f*t+.3f*Mathf.Cos(3*a)) + .005f*t*Mathf.Sin(7*a);
            var m=(z+ruhe[16+g].Lerp(ruhe[17+g],h))*.5f;
            v[n]=m+new Vector3(Mathf.Sin(a)*(x.X-m.X+falte),0,Mathf.Cos(a)*(z.Z-m.Z+falte));
            uv[n]=new Vector2(u,t);
            int i=n*4;
            knochen[i]=l; knochen[i+1]=r; knochen[i+2]=l+1; knochen[i+3]=r+1;
            gewichte[i]=(1-s)*(1-h); gewichte[i+1]=s*(1-h); gewichte[i+2]=(1-s)*h; gewichte[i+3]=s*h;
            if (k<umfang && j<ringe) index.AddRange([n,n+1,n+breite,n+1,n+breite+1,n+breite]);
        }
        var normal=new Vector3[v.Length];
        // Obere Gürtelfläche schließt den Zwischenraum zur Taille auch in Aufsicht.
        for (int k=0;k<=umfang;k++)
        {
            int n=(ringe+1)*breite+k;
            v[n]=v[k].Lerp((ruhe[0]+ruhe[16])*.5f,.39f)-Vector3.Up*.005f;
            uv[n]=uv[k];
            normal[n]=Vector3.Up;
            Array.Copy(knochen,k*4,knochen,n*4,4);
            Array.Copy(gewichte,k*4,gewichte,n*4,4);
            if(k<umfang) index.AddRange([n,n+1,k,n+1,k+1,k]);
        }
        for (int j=0;j<=ringe;j++)
        for (int k=0;k<=umfang;k++)
        {
            int n=j*breite+k;
            var quer=v[j*breite+(k+1)%umfang]-v[j*breite+(k+umfang-1)%umfang];
            var hoch=v[Math.Max(0,j-1)*breite+k]-v[Math.Min(ringe,j+1)*breite+k];
            normal[n]=quer.Cross(hoch).Normalized();
        }
        var daten=new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex]=v; daten[(int)A.Index]=index.ToArray(); daten[(int)A.Normal]=normal;
        daten[(int)A.TexUV2]=uv; daten[(int)A.Bones]=knochen; daten[(int)A.Weights]=gewichte;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten);
        mesh.SurfaceSetMaterial(0,Stoff(lang,2,false));
        var teil=new MeshInstance3D { Name=lang?"Arbeitskleid":"Wollkittel", Mesh=mesh, Skin=skin, Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }
}
