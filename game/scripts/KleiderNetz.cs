using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// KS-9. Das enganliegende Oberteil ersetzt die abgedeckte Haut
// auf einer lokalen Kopie einschließlich aller Achselformen. Keine zweite Haut.
internal static class KleiderNetz
{
    internal const int SaumUmfang = 48, FernSchritt = 3;
    private static readonly Dictionary<int, Shader> ShaderJeSchichtzahl = new();

    // Die Nahstufe nutzt nur „haut“. Im Fernnetz teilen sich Kopf, Körper
    // und Karten den Shader, behalten aber ihre Originaltexturen und Töne.
    private static Shader Programm(int schichten)
    {
        if (ShaderJeSchichtzahl.TryGetValue(schichten, out var shader)) return shader;
        var nummern = Enumerable.Range(1, schichten);
        var texturen = string.Join("\n", nummern.Select(i =>
            $"uniform sampler2D haut{i} : source_color, filter_linear_mipmap, hint_default_white; uniform vec4 ton{i} : source_color = vec4(1.);"));
        var auswahl = string.Join("\n", nummern.Select(i =>
            $"if (schicht == {i}) basis = texture(haut{i},UV)*ton{i};"));
        return ShaderJeSchichtzahl[schichten] = new Shader { Code = $$"""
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
            {{texturen}}
            uniform int nahzone;
            uniform int bildhoehe;
            uniform int stand;
            varying flat int zone;
            varying flat int schicht;
            varying flat float maske;
            uniform bool gebacken;
            uniform bool lang;
            // Zuschnitt des Körpers aus Kleidmass
            uniform float rumpf_ab; uniform float hals_y; uniform float hals_form; uniform float hals_innen; uniform float kragen_naht;
            uniform float kragen_leinen; uniform float kragen_borte; uniform float schlitz_ab; uniform float mittelnaht_ab;
            uniform float buendchen; uniform float manschette; uniform float aermel_borte;
            uniform float bein_ab; uniform float bein_bis; uniform float bein_naht_unten; uniform float bein_naht_oben; uniform float strumpfband;
            uniform float rocklaenge; uniform float riemenmass; uniform vec3 schuhmuster;
            instance uniform vec4 zeile;
            instance uniform bool kopf_frei;
            varying vec2 schnitt;
            void vertex() {
                schnitt = UV2;
                zone = nahzone;
                schicht = 0;
                maske = 0.;
                if (gebacken) {
                    zone = int(round(COLOR.r*255.));
                    schicht = int(round(COLOR.g*255.));
                    maske = COLOR.b;
                    int breite = textureSize(lage,0).x;
                    ivec2 uv = ivec2(VERTEX_ID % breite, VERTEX_ID / breite);
                    ivec2 a = uv + ivec2(0, int(zeile.x)*bildhoehe);
                    ivec2 b = uv + ivec2(0, int(zeile.y)*bildhoehe);
                    VERTEX = mix(texelFetch(lage,a,0).xyz, texelFetch(lage,b,0).xyz, zeile.z);
                    vec3 n = mix(texelFetch(richtung,a,0).xyz,texelFetch(richtung,b,0).xyz,zeile.z);
                    if (zeile.w < 1.) {
                        ivec2 ruhe = uv + ivec2(0,stand*bildhoehe);
                        VERTEX = mix(texelFetch(lage,ruhe,0).xyz,VERTEX,zeile.w);
                        n = mix(texelFetch(richtung,ruhe,0).xyz,n,zeile.w);
                    }
                    NORMAL = normalize(n*2.-1.);
                }
                // Eine gemeinsame VAT für beide Varianten (Frisuren FR-5): bei freiem Kopf die Dreiecke von Gugel oder Leinenhaube auf einen Punkt legen.
                if (zone==4 && kopf_frei) VERTEX = vec3(0.);
            }
            float streifen(float x, float mitte, float breite) {
                return 1.-smoothstep(breite,breite+max(.001,fwidth(x)),abs(x-mitte));
            }
            void fragment() {
                vec4 basis = texture(haut,UV)*ton;
                {{auswahl}}
                if (basis.a < maske) discard;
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
                    if (y < rumpf_ab) discard;
                    float kragen = length(vec2(x,(y-hals_y)*hals_form));
                    float bund = buendchen;
                    if (x<bund && kragen>hals_innen) {
                        // Das Leinen bleibt am Hals und unter den Wollärmeln sichtbar.
                        if (zone==6 || x>bund-manschette || kragen<kragen_leinen) {
                            farbe = leinen*(1.-.22*max(streifen(kragen,kragen_naht,.002),streifen(x,bund-.009,.002)));
                            if (!lang && y>schlitz_ab) farbe *= 1.-.6*streifen(x,0.,.002);
                        } else {
                            farbe = mix(tuch,band,max(streifen(kragen,kragen_borte,.003),streifen(x,bund-aermel_borte,.005)));
                            farbe *= 1.-.25*streifen(x,.002,.001)*step(mittelnaht_ab,y);
                        }
                    }
                }
                if (zone==7) {
                    if (p.y<bein_ab || p.y>bein_bis) discard;
                    farbe=palette1[int(round(wahl.y))].rgb*texture(muster1,p*4.).r/.753;
                    farbe*=1.-.26*streifen(p.y,bein_naht_unten,.003)-.18*streifen(p.y,bein_naht_oben,.002);
                    if (lang) farbe=mix(farbe,leder,streifen(p.y,strumpfband,.008));
                }
                if (zone==3) {
                    // UV2 auf dem Schuh in Modellmetern, x nach außen, y nach vorn.
                    float h=UV.y/schuhmuster.y;
                    farbe=palette0[int(round(wahl.x))].rgb*texture(muster0,p*6.).r/.753;
                    p/=schuhmuster.xz;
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
                    float v = t*rocklaenge/riemenmass;
                    float saum = (1.-t)*rocklaenge;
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
            """ };
    }

    internal static ShaderMaterial Stoff(FigurenLod.Gewandsatz satz, Kleidmass mass, int zone, BaseMaterial3D? original = null, int schichten = 0)
    {
        var mat = new ShaderMaterial { Shader = Programm(schichten) };
        mat.SetShaderParameter("lang", satz.Lang);
        foreach (var (name, wert) in new[] { ("rumpf_ab", mass.RumpfAb), ("hals_y", mass.HalsY), ("hals_form", mass.HalsForm), ("hals_innen", mass.HalsInnen),
                     ("kragen_naht", mass.KragenNaht), ("kragen_leinen", mass.KragenLeinen), ("kragen_borte", mass.KragenBorte),
                     ("schlitz_ab", mass.SchlitzAb), ("mittelnaht_ab", mass.MittelnahtAb), ("buendchen", mass.Buendchen),
                     ("manschette", mass.Manschette), ("aermel_borte", mass.AermelBorte), ("bein_ab", mass.BeinAb), ("bein_bis", mass.BeinBis),
                     ("bein_naht_unten", mass.BeinNahtUnten), ("bein_naht_oben", mass.BeinNahtOben), ("strumpfband", mass.Strumpfband),
                     ("rocklaenge", mass.Rocklaenge), ("riemenmass", mass.Riemen) })
            mat.SetShaderParameter(name, wert);
        mat.SetShaderParameter("schuhmuster", new Vector3(mass.SchuhMuster[0], mass.SchuhMuster[1], mass.SchuhMuster[2]));
        mat.SetShaderParameter("nahzone", zone);
        mat.SetShaderParameter("gebacken", schichten > 0);
        KleiderKatalog.Belegen(mat,satz);
        if (original != null)
        {
            mat.SetShaderParameter("ton", original.AlbedoColor);
            if (original.AlbedoTexture != null) mat.SetShaderParameter("haut", original.AlbedoTexture);
        }
        return mat;
    }

    // Nur die tatsächlich benötigten Punkte der Waden und Knie übernehmen.
    // Der Beinling reicht 75 mm unter den Hemdsaum. Darüber beginnen die
    // ausladenden Flächen der ursprünglichen Hose und ihrer Einfassung.
    internal static MeshInstance3D Beine(Skeleton3D sk, MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass)
    {
        var mesh=new ArrayMesh();
        for (int i=0;i<rumpf.Mesh.GetSurfaceCount();i++)
        {
            var a=rumpf.Mesh.SurfaceGetArrays(i);
            var v=a[(int)A.Vertex].AsVector3Array();
            var index=a[(int)A.Index].AsInt32Array().Chunk(3)
                .Where(d=>d.Any(j=>v[j].Y>mass.BeinNetzAb) && d.Any(j=>v[j].Y<mass.BeinNetzBis))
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
            float Reserve(float y)=>.002f+.003f*Mathf.Exp(-Mathf.Pow((y-mass.Knie)/mass.Knieweite,2));
            daten[(int)A.Vertex]=ids.Select(j=>v[j]+n[j]*Reserve(v[j].Y)).ToArray();
            daten[(int)A.Normal]=ids.Select(j=>n[j]).ToArray();
            daten[(int)A.TexUV2]=ids.Select(j=>new Vector2(v[j].X,v[j].Y)).ToArray();
            daten[(int)A.Bones]=slots.Select(j=>b[j]).ToArray();
            daten[(int)A.Weights]=slots.Select(j=>w[j]).ToArray();
            daten[(int)A.Index]=index.Select(j=>neu[j]).ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten,flags:
                anzahl==8?Mesh.ArrayFormat.FlagUse8BoneWeights:0);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,Stoff(satz,mass,7));
        }
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(satz,1),Mesh=mesh,Skin=rumpf.Skin,Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }

    // Glättung und Kragenansatz rechnen je Körper dasselbe Ergebnis. Netz und Bindung gehören danach allen Figuren dieses Körpers.
    private static readonly Dictionary<(ulong Rumpf, ulong Kopf, Kleidmass, FigurenLod.Gewandsatz, int), (ArrayMesh Netz, Skin Bindung)> Oberteile = new();

    internal static ArrayMesh Oberteil(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster)
    {
        if (mass.AchselGlatt == 0 && mass.KragenAnsatz == 0) return OberteilBauen(rumpf, satz, mass, ruhe, erster);
        ulong kopf = mass.KragenAnsatz > 0 ? KleiderKragen.Kopf(rumpf).Mesh.GetInstanceId() : 0;
        var schluessel = (rumpf.Mesh.GetInstanceId(), kopf, mass, satz, erster);
        if (!Oberteile.TryGetValue(schluessel, out var fertig))
        {
            var netz = OberteilBauen(rumpf, satz, mass, ruhe, erster);
            Oberteile[schluessel] = fertig = (netz, rumpf.Skin);
        }
        rumpf.Skin = fertig.Bindung;
        return fertig.Netz;
    }

    /// <summary>Baut immer neu. Außer <see cref="Oberteil"/> ruft das nur die Zeitmessung der Kleiderprobe auf.</summary>
    internal static ArrayMesh OberteilBauen(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster)
    {
        // Alle acht Bundpunkte folgen derselben Verschiebung ohne Beckendrehung.
        // Ein einziger zusätzlicher Eintrag genügt. Die Beine behalten die alte Bindung.
        var skin = (Skin)rumpf.Skin.Duplicate();
        int bund = skin.GetBindCount();
        skin.AddBind(erster, new Transform3D(Basis.Identity, -ruhe[0]));
        rumpf.Skin = skin;
        var mitte = (ruhe[0]+ruhe[16])*.5f;
        float rx = ruhe[8].X-mitte.X, rz = ruhe[0].Z-mitte.Z;
        var alt = (ArrayMesh)rumpf.Mesh;
        var neu = new ArrayMesh { BlendShapeMode = alt.BlendShapeMode };
        for (int j = 0; j < alt.GetBlendShapeCount(); j++) neu.AddBlendShape(alt.GetBlendShapeName(j));
        var glatt = mass.AchselGlatt > 0 ? KleiderAchsel.Glaetten(alt, skin, rumpf.GetNode<Skeleton3D>(rumpf.Skeleton), mass) : null;
        for (int i = 0; i < alt.GetSurfaceCount(); i++)
        {
            var a = glatt?[i].Netz ?? alt.SurfaceGetArrays(i);
            var v = a[(int)A.Vertex].AsVector3Array();
            a[(int)A.TexUV2] = v.Select(p => KleiderKragen.Stoffort(p,mass)).ToArray();
            var knochen = a[(int)A.Bones].AsInt32Array();
            var gewichte = a[(int)A.Weights].AsFloat32Array();
            int anzahl = knochen.Length/v.Length;
            var ursprung = (Vector3[])v.Clone();
            var normalen = a[(int)A.Normal].AsVector3Array();
            var richtung = (Vector3[])normalen.Clone();
            for (int j=0;j<v.Length;j++)
            {
                float x=Mathf.Abs(v[j].X), y=v[j].Y;
                float hals=mass.HalsTiefe==0 ? new Vector2(x,(y-mass.HalsY)*mass.HalsForm).Length() : KleiderKragen.Halsmass(v[j],mass);
                float zugabe=mass.Zugabe*Mathf.SmoothStep(mass.ZugabeAb,mass.HalsWeit,hals)*(1-Mathf.SmoothStep(mass.AermelAb,mass.Buendchen,x));
                if (mass.KragenAnsatz>0) zugabe=Mathf.Max(zugabe,KleiderKragen.Abstand(hals,mass));
                v[j]+=normalen[j]*zugabe;
                // Zum Bund hin übernimmt die Ellipse des Leders den Querschnitt.
                // Ein kurzer Überstand liegt unter dem Riemen, auch in der Wende.
                float anteil=1-Mathf.SmoothStep(mass.BundAb,mass.BundBis,y-mitte.Y);
                if (anteil<=0) continue;
                var radial=new Vector2(ursprung[j].X/rx,(ursprung[j].Z-mitte.Z)/rz).Normalized();
                var rand=mitte+new Vector3(radial.X*rx*.974f,y-mitte.Y,radial.Y*rz*.974f);
                v[j]=v[j].Lerp(rand,anteil);
                normalen[j]=normalen[j].Lerp(new Vector3(radial.X/rx,0,radial.Y/rz).Normalized(),anteil).Normalized();

                int start=j*anzahl, frei=start;
                for (int k=start+1;k<start+anzahl;k++)
                    if (gewichte[k]<gewichte[frei]) frei=k;
                float faktor=(1-anteil)/(1-gewichte[frei]);
                for (int k=start;k<start+anzahl;k++)
                    gewichte[k]=k==frei ? anteil : gewichte[k]*faktor;
                knochen[frei]=bund;
            }
            a[(int)A.Vertex]=v;
            a[(int)A.Normal]=normalen;
            a[(int)A.Bones]=knochen;
            a[(int)A.Weights]=gewichte;
            // Absolute Achselformen müssen dieselbe Schnittänderung erhalten.
            // Sonst kehren zwei aktive Formen den Einzug am Bund ins Gegenteil um.
            var formen=glatt?[i].Formen ?? alt.SurfaceGetBlendShapeArrays(i);
            if (alt.BlendShapeMode==Mesh.BlendShapeMode.Normalized)
            {
                foreach (var form in formen)
                {
                    var punkte=form[(int)A.Vertex].AsVector3Array();
                    var n=form[(int)A.Normal].AsVector3Array();
                    for (int j=0;j<v.Length;j++) punkte[j]+=v[j]-ursprung[j];
                    for (int j=0;j<n.Length;j++) n[j]+=normalen[j]-richtung[j];
                    form[(int)A.Vertex]=punkte;
                    if (n.Length>0) form[(int)A.Normal]=n;
                }
            }
            var index = a[(int)A.Index].AsInt32Array();
            bool Verdeckt(int n) => v[n].Y < mass.RumpfVerdeckt;
            var rest = index.Chunk(3).Where(d => !d.All(Verdeckt)).SelectMany(d => d).ToArray();
            if (rest.Length == 0) continue;
            a[(int)A.Index] = rest;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,formen,flags:
                anzahl==8?Mesh.ArrayFormat.FlagUse8BoneWeights:0);
            neu.SurfaceSetMaterial(neu.GetSurfaceCount()-1, Stoff(satz,mass,1,alt.SurfaceGetMaterial(i) as BaseMaterial3D));
        }
        if (mass.KragenAnsatz > 0)
        {
            if (KleiderKragen.Streifen(alt, KleiderKragen.Kopf(rumpf), skin, rumpf.GetNode<Skeleton3D>(rumpf.Skeleton), mass) is { } a)
            {
                var v = a[(int)A.Vertex].AsVector3Array();
                var n = a[(int)A.Normal].AsVector3Array();
                for (int j = 0; j < v.Length; j++)
                {
                    float hals = KleiderKragen.Halsmass(v[j], mass);
                    v[j] += n[j] * Mathf.Max(KleiderKragen.Abstand(hals, mass), mass.Zugabe * Mathf.SmoothStep(mass.ZugabeAb, mass.HalsWeit, hals));
                }
                a[(int)A.Vertex] = v;
                var formen = new Godot.Collections.Array<Godot.Collections.Array>();
                for (int j = 0; j < alt.GetBlendShapeCount(); j++)
                {
                    var form = new Godot.Collections.Array();
                    form.Resize((int)A.Max);
                    bool relativ = alt.BlendShapeMode == Mesh.BlendShapeMode.Relative;
                    form[(int)A.Vertex] = relativ ? new Vector3[v.Length] : v;
                    form[(int)A.Normal] = relativ ? new Vector3[v.Length] : n;
                    formen.Add(form);
                }
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, formen, flags:
                    a[(int)A.Bones].AsInt32Array().Length == 8 * v.Length ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0);
                neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, Stoff(satz, mass, 1));
            }
        }
        return neu;
    }

    internal static MeshInstance3D Saum(Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster, bool hemd=false)
    {
        bool lang = satz.Lang;
        const int umfang = SaumUmfang, ringe = 18, breite = umfang+1;
        int kante = hemd ? 0 : 1;
        var v = new Vector3[breite*(ringe+1+kante)];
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
            int n=(j+kante)*breite+k;
            float t=(float)j/ringe, u=(float)k/umfang, a=Mathf.Tau*u;
            float laenge=t;
            // Die gemeinsamen Ringe müssen auch nach dem Ausdünnen genau
            // aufeinanderliegen. Sonst schneidet das Hemd beim langen Schritt
            // quer durch die Kniefalte. Nur das letzte Feld wird kürzer.
            if (hemd && j > ringe - FernSchritt)
                t = Mathf.Lerp((float)(ringe - FernSchritt) / ringe, mass.Hemdsaum,
                    (float)(j - ringe + FernSchritt) / FernSchritt);
            int g=Math.Min(2,(int)(t*3)), b=k/6%8;
            float h=t*3-g, s=(k%6)/6f;
            int l=b*4+g, r=((b+1)%8)*4+g;
            var z=ruhe[g].Lerp(ruhe[g+1],h);
            var x=ruhe[8+g].Lerp(ruhe[9+g],h);
            float falte=mass.Falten*((.020f*t)*Mathf.Sin(a*12+.6f*t+.3f*Mathf.Cos(3*a)) + .005f*t*Mathf.Sin(7*a));
            // Den Keil auf Kniehöhe in beiden Lagen gleichzeitig öffnen.
            // So bleibt auch beim langen Schritt Platz in den Faltentälern.
            falte+=lang ? mass.Kniekeil*Mathf.SmoothStep(.25f,.48f,t)*(1-Mathf.SmoothStep(.62f,.92f,t))
                        : mass.Kniekeil*Mathf.SmoothStep(.32f,.64f,t);
            // Eigene Weite je Ring, am gekürzten Hemdsaum zwischen zwei Ringen gemittelt.
            float ring=t*ringe;
            int w=Math.Min(ringe-1,(int)ring);
            float Ring(float[] reihe)=>Mathf.Lerp(reihe[w],reihe[w+1],ring-w);
            var m=(z+ruhe[16+g].Lerp(ruhe[17+g],h))*.5f;
            float mitteX=m.X, tiefe=z.Z-m.Z;
            m.Z+=Ring(mass.RingVor);
            v[n]=m+new Vector3(Mathf.Sin(a)*(x.X-mitteX+falte+Ring(mass.RingBreite)),0,Mathf.Cos(a)*(tiefe+falte+Ring(mass.RingTiefe)));
            // Der verdeckte Hemdrock hängt an denselben Bahnen. Sein Saum
            // liegt beim Kleid 85 mm, beim kurzen Kittel 60 mm höher.
            if (hemd)
            {
                float weite=mass.Hemdweite+.025f*Mathf.SmoothStep(.22f,.46f,t);
                v[n]=m+(v[n]-m)*weite;
            }
            uv[n]=new Vector2(u,laenge);
            int i=n*4;
            knochen[i]=l; knochen[i+1]=r; knochen[i+2]=l+1; knochen[i+3]=r+1;
            gewichte[i]=(1-s)*(1-h); gewichte[i+1]=s*(1-h); gewichte[i+2]=(1-s)*h; gewichte[i+3]=s*h;
            if (k<umfang && j<ringe) index.AddRange([n,n+1,n+breite,n+1,n+breite+1,n+breite]);
        }
        var normal=new Vector3[v.Length];
        // Der Lederriemen ist ein 29 mm breiter Bereich derselben Fläche.
        // Nur die obere Lederkante läuft schräg unter den Stoff.
        var mitte=(ruhe[0]+ruhe[16])*.5f;
        for (int n=0; n<kante*breite; n++)
        {
            int basis=breite+n;
            v[n]=v[basis]-(v[basis]-mitte).Normalized()*.011f+Vector3.Up*.002f;
            uv[n]=uv[basis];
            Array.Copy(knochen,basis*4,knochen,n*4,4);
            Array.Copy(gewichte,basis*4,gewichte,n*4,4);
            if(n<umfang) index.AddRange([n,n+1,n+breite,n+1,n+breite+1,n+breite]);
        }
        for (int j=0;j<=ringe+kante;j++)
        for (int k=0;k<=umfang;k++)
        {
            int n=j*breite+k;
            var quer=v[j*breite+(k+1)%umfang]-v[j*breite+(k+umfang-1)%umfang];
            var hoch=v[Math.Max(kante,j-1)*breite+k]-v[Math.Clamp(j+1,kante+1,ringe+kante)*breite+k];
            normal[n]=quer.Cross(hoch).Normalized();
        }
        var daten=new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex]=v; daten[(int)A.Index]=index.ToArray(); daten[(int)A.Normal]=normal;
        daten[(int)A.TexUV2]=uv; daten[(int)A.Bones]=knochen; daten[(int)A.Weights]=gewichte;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten);
        mesh.SurfaceSetMaterial(0,Stoff(satz,mass,hemd?5:2));
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(satz,hemd?2:3), Mesh=mesh, Skin=skin, Skeleton=".." };
        sk.AddChild(teil);
        return teil;
    }
}
