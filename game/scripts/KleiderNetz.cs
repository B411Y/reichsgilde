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
            uniform int armzeile;
            uniform int armhoehe;
            uniform int stand;
            varying flat int zone;
            varying flat int schicht;
            varying flat float maske;
            uniform bool gebacken;
            uniform bool lang;
            // Zuschnitt des Körpers aus Kleidmass
            uniform float rumpf_ab; uniform float kragen_naht;
            uniform float kragen_leinen; uniform float kragen_borte; uniform float schlitz_ab; uniform float mittelnaht_ab;
            uniform float buendchen; uniform float manschette; uniform float aermel_borte;
            uniform float bein_ab; uniform float bein_bis; uniform float bein_naht_unten; uniform float bein_naht_oben; uniform float strumpfband;
            uniform float rocklaenge; uniform float riemenmass; uniform vec3 schuhmuster;
            instance uniform vec4 zeile;
            instance uniform bool kopf_frei;
            instance uniform float fackel;
            varying vec2 schnitt;
            varying float kragen;
            varying vec2 webe;
            void gangbild(ivec2 uv, int hoehe, vec4 z, out vec3 weg, out vec3 n) {
                ivec2 a = uv + ivec2(0, int(z.x)*hoehe);
                ivec2 b = uv + ivec2(0, int(z.y)*hoehe);
                weg = mix(texelFetch(lage,a,0).xyz, texelFetch(lage,b,0).xyz, z.z);
                n = mix(texelFetch(richtung,a,0).xyz,texelFetch(richtung,b,0).xyz,z.z);
                if (z.w < 1.) {
                    ivec2 ruhe = uv + ivec2(0,stand*hoehe);
                    weg = mix(texelFetch(lage,ruhe,0).xyz,weg,z.w);
                    n = mix(texelFetch(richtung,ruhe,0).xyz,n,z.w);
                }
            }
            void vertex() {
                schnitt = UV2;
                kragen = CUSTOM0.x;
                webe = CUSTOM0.zw;
                zone = nahzone;
                schicht = 0;
                maske = 0.;
                if (gebacken) {
                    zone = int(round(COLOR.r*255.));
                    schicht = int(round(COLOR.g*255.));
                    maske = COLOR.b;
                    int breite = textureSize(lage,0).x;
                    ivec2 uv = ivec2(VERTEX_ID % breite, VERTEX_ID / breite);
                    vec3 weg, n;
                    gangbild(uv, bildhoehe, zeile, weg, n);
                    // Der gehobene Arm eines Fackelträgers steht als eigene Reihe unter den Gangbildern, nur mit den Ecken, die er bewegt
                    if (fackel > 0. && CUSTOM1.x >= 0.) {
                        int platz = int(CUSTOM1.x+.5);
                        vec3 weg_hoch, n_hoch;
                        gangbild(ivec2(platz % breite, armzeile + platz / breite), armhoehe, zeile, weg_hoch, n_hoch);
                        weg = mix(weg,weg_hoch,fackel);
                        n = mix(n,n_hoch,fackel);
                    }
                    VERTEX += weg;
                    NORMAL = normalize(n*2.-1.);
                }
                // Eine gemeinsame VAT für beide Varianten (Frisuren FR-5): bei freiem Kopf die Dreiecke von Gugel oder Leinenhaube auf einen Punkt legen.
                if (zone==4 && kopf_frei) VERTEX = vec3(0.);
                // Nur das Oberteil hat ein eigenes Stoffmuster, alle übrigen Teile weben über ihr Schnittmaß.
                if (zone!=1) webe = schnitt;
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
                vec3 tuch = wolle*texture(muster3,webe*3.).r/.753;
                vec3 leinen = palette2[int(round(wahl.z))].rgb*texture(muster2,webe*4.).r/.753;
                if (zone==1 || zone==6) {
                    float y = p.y;
                    float x = abs(p.x);
                    if (y < rumpf_ab) discard;
                    float bund = buendchen;
                    if (x<bund && kragen>0.) {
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

    private static Shader? _editorprogramm;

    /// <summary>
    /// Kopie eines nahen Stoffs für den Charaktereditor. Hände und Halsansatz zeigen die gewählte Hautfarbe und das Normalbild des Körpers,
    /// Gewand und Borten zwei freie Farben (<c>haupt</c>, <c>akzent</c>). Das Programm der Stadt bleibt unverändert.
    /// </summary>
    internal static ShaderMaterial Editorstoff(ShaderMaterial stoff)
    {
        string Tausch(string text, string alt, string neu) => text.Contains(alt, StringComparison.Ordinal) ? text.Replace(alt, neu, StringComparison.Ordinal)
            : throw new InvalidOperationException("Der Stoffshader hat sich geändert, die Editorfassung passt nicht mehr: " + alt);
        if (_editorprogramm == null)
        {
            var code = Tausch(Programm(0).Code, "void vertex() {", """
                #include "res://assets/shader/hautfarbe.gdshaderinc"
                uniform sampler2D normal_bild : hint_normal, filter_linear_mipmap;
                uniform float rauheit = .9;
                uniform vec3 hautbezug_oklab = vec3(.7,.05,.05);
                uniform vec4 zielfarbe : source_color = vec4(1.);
                uniform bool haut_saum;
                uniform vec4 haupt : source_color = vec4(1.);
                uniform vec4 akzent : source_color = vec4(1.);
                void vertex() {
                """);
            code = Tausch(code, "vec3 farbe = basis.rgb;", "vec3 farbe = basis.rgb; bool haut_hier = zone==1;");
            code = Tausch(code, "if (x<bund && kragen>0.) {", "if (x<bund && kragen>0.) { haut_hier = false;");
            code = Tausch(code, "vec3 wolle = palette3[code%5].rgb;", "vec3 wolle = haupt.rgb;");
            code = Tausch(code, "vec3 leinen = ", "vec3 borte = akzent.rgb*texture(muster3,webe*3.).r/.753;\nvec3 leinen = ");
            // Die Borten der Stadt sind schmale Zierlinien. Aus der Nähe tragen sie als gewebtes Band die Zweitfarbe.
            code = Tausch(code, "farbe = mix(tuch,band,max(streifen(kragen,kragen_borte,.003),streifen(x,bund-aermel_borte,.005)));",
                "farbe = mix(tuch,borte,max(1.-smoothstep(kragen_borte+.014,kragen_borte+.0155,kragen),smoothstep(bund-aermel_borte-.0175,bund-aermel_borte-.016,x)));");
            code = Tausch(code, "farbe = mix(farbe,band,streifen(saum,.024,.004)+.62*streifen(saum,.011,.002));",
                "farbe = mix(farbe,borte*(.94+.06*cos(6.283185*p.x*12.)),1.-smoothstep(.030,.0315,saum));");
            code = Tausch(code, "ROUGHNESS = .87;", """
                ROUGHNESS = .87;
                if (haut_hier) {
                    ALBEDO = haut_umfaerben(farbe, zielfarbe.rgb, hautbezug_oklab, 1., haut_saum);
                    ROUGHNESS = rauheit;
                    NORMAL_MAP = texture(normal_bild, UV).rgb;
                }
                """);
            _editorprogramm = new Shader { Code = code };
        }
        var neu = (ShaderMaterial)stoff.Duplicate();
        neu.Shader = _editorprogramm;
        return neu;
    }

    internal static ShaderMaterial Stoff(FigurenLod.Gewandsatz satz, Kleidmass mass, int zone, BaseMaterial3D? original = null, int schichten = 0)
    {
        var stoff = new Ergebnis<ShaderMaterial>();
        StoffSchritte(satz, mass, zone, stoff, original, schichten).Durchlaufen();
        return stoff.Wert;
    }

    /// <summary>Dasselbe in Schritten: Beim ersten Stoff übersetzt Godot das Programm und lädt die fünf Muster.</summary>
    internal static IEnumerable<string> StoffSchritte(FigurenLod.Gewandsatz satz, Kleidmass mass, int zone, Ergebnis<ShaderMaterial> aus, BaseMaterial3D? original = null, int schichten = 0)
    {
        var programm = Programm(schichten);
        yield return "Stoffprogramm";
        var mat = new ShaderMaterial { Shader = programm };
        yield return "Stoffprogramm";
        mat.SetShaderParameter("lang", satz.Lang);
        foreach (var (name, wert) in new[] { ("rumpf_ab", mass.RumpfAb), ("kragen_naht", mass.KragenNaht - mass.HalsInnen),
                     ("kragen_leinen", mass.KragenLeinen - mass.HalsInnen), ("kragen_borte", mass.KragenLeinen - mass.HalsInnen + .003f),
                     ("schlitz_ab", mass.SchlitzAb), ("mittelnaht_ab", mass.MittelnahtAb), ("buendchen", mass.Buendchen),
                     ("manschette", mass.Manschette), ("aermel_borte", mass.AermelBorte), ("bein_ab", mass.BeinAb), ("bein_bis", mass.BeinBis),
                     ("bein_naht_unten", mass.BeinNahtUnten), ("bein_naht_oben", mass.BeinNahtOben), ("strumpfband", mass.Strumpfband),
                     ("rocklaenge", mass.Rocklaenge), ("riemenmass", mass.Riemen) })
            mat.SetShaderParameter(name, wert);
        mat.SetShaderParameter("schuhmuster", new Vector3(mass.SchuhMuster[0], mass.SchuhMuster[1], mass.SchuhMuster[2]));
        mat.SetShaderParameter("nahzone", zone);
        mat.SetShaderParameter("gebacken", schichten > 0);
        yield return "Stoffwerte";
        foreach (var schritt in KleiderKatalog.Belegen(mat,satz)) yield return schritt;
        if (original != null)
        {
            mat.SetShaderParameter("ton", original.AlbedoColor);
            if (original.AlbedoTexture != null) mat.SetShaderParameter("haut", original.AlbedoTexture);
        }
        aus.Wert = mat;
    }

    // Nur die tatsächlich benötigten Punkte der Waden und Knie übernehmen.
    // Der Beinling reicht 75 mm unter den Hemdsaum. Darüber beginnen die
    // ausladenden Flächen der ursprünglichen Hose und ihrer Einfassung.
    internal static IEnumerable<string> Beine(Skeleton3D sk, MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Ergebnis<MeshInstance3D> aus)
    {
        var mesh=new ArrayMesh();
        for (int i=0;i<rumpf.Mesh.GetSurfaceCount();i++)
        {
            var a=rumpf.Mesh.SurfaceGetArrays(i);
            var v=a[(int)A.Vertex].AsVector3Array();
            var index=a[(int)A.Index].AsInt32Array().Chunk(3)
                .Where(d=>(mass.StrumpfTief>0 || d.Any(j=>v[j].Y>mass.BeinNetzAb)) && d.Any(j=>v[j].Y<mass.BeinNetzBis))
                .SelectMany(d=>d).ToArray();
            if (index.Length==0) continue;
            var ids=index.Distinct().ToArray();
            var neu=new int[v.Length];
            for(int j=0;j<ids.Length;j++) neu[ids[j]]=j;
            yield return "Beinlinge wählen";
            var n=a[(int)A.Normal].AsVector3Array();
            var b=a[(int)A.Bones].AsInt32Array();
            var w=a[(int)A.Weights].AsFloat32Array();
            int anzahl=b.Length/v.Length;
            var slots=ids.SelectMany(j=>Enumerable.Range(j*anzahl,anzahl)).ToArray();
            var daten=new Godot.Collections.Array();
            daten.Resize((int)A.Max);
            float Reserve(float y)=>.002f+.003f*Mathf.Exp(-Mathf.Pow((y-mass.Knie)/mass.Knieweite,2));
            if (mass.StrumpfTief>0)
            {
                var ende=KleiderStrumpf.Einpassen(ids.Select(j=>v[j]+n[j]*Reserve(v[j].Y)).ToArray(),ids.Select(j=>n[j]).ToArray(),
                    slots.Select(j=>b[j]).ToArray(),slots.Select(j=>w[j]).ToArray(),index.Select(j=>neu[j]).ToArray(),sk,rumpf.Skin,mass);
                if (ende.Index.Count==0) continue;
                daten[(int)A.Vertex]=ende.Orte.ToArray();
                daten[(int)A.Normal]=ende.Normalen.ToArray();
                // Der Rand ist schon geschnitten: weder Shader noch Fernindex dürfen ihn an der festen Höhe kürzen.
                daten[(int)A.TexUV2]=ende.Orte.Select(p=>new Vector2(p.X,Mathf.Max(p.Y,mass.BeinAb+.0005f))).ToArray();
                daten[(int)A.Bones]=ende.Knochen.ToArray();
                daten[(int)A.Weights]=ende.Gewichte.ToArray();
                daten[(int)A.Index]=ende.Index.ToArray();
            }
            else
            {
                daten[(int)A.Vertex]=ids.Select(j=>v[j]+n[j]*Reserve(v[j].Y)).ToArray();
                daten[(int)A.Normal]=ids.Select(j=>n[j]).ToArray();
                daten[(int)A.TexUV2]=ids.Select(j=>new Vector2(v[j].X,v[j].Y)).ToArray();
                daten[(int)A.Bones]=slots.Select(j=>b[j]).ToArray();
                daten[(int)A.Weights]=slots.Select(j=>w[j]).ToArray();
                daten[(int)A.Index]=index.Select(j=>neu[j]).ToArray();
            }
            yield return "Beinlinge einpassen";
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,daten,flags:
                anzahl==8?Mesh.ArrayFormat.FlagUse8BoneWeights:0);
            yield return "Beinlinge";
            var stoff=new Ergebnis<ShaderMaterial>();
            foreach (var schritt in StoffSchritte(satz,mass,7,stoff)) yield return schritt;
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,stoff.Wert);
        }
        var teil=new MeshInstance3D { Name=KleiderKatalog.Name(satz,1),Mesh=mesh,Skin=rumpf.Skin,Skeleton=".." };
        sk.AddChild(teil);
        aus.Wert=teil;
    }

    /// <summary>CUSTOM0 als vier Kommazahlen: Weg zur Innenlinie des Kragens, Zone und zwei für das Stoffmuster in Metern.</summary>
    internal const Mesh.ArrayFormat WegFormat = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);

    // Glättung und Kragen rechnen je Körper dasselbe Ergebnis. Netz und Bindung gehören danach allen Figuren dieses Körpers.
    private static readonly Einmalvorrat<(ulong Rumpf, ulong Kopf, Kleidmass, FigurenLod.Gewandsatz, int), (ArrayMesh Netz, Skin Bindung, ArrayMesh Kopf)> Oberteile = new();

    /// <summary>Nur für den Prüflauf: das Oberteil danach neu bauen. Angezogene Figuren behalten ihres.</summary>
    internal static void OberteileVergessen() => Oberteile.Leeren();

    internal static ArrayMesh Oberteil(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster)
    {
        var netz = new Ergebnis<ArrayMesh>();
        OberteilSchritte(rumpf, satz, mass, ruhe, erster, netz).Durchlaufen();
        return netz.Wert;
    }

    /// <summary>Dasselbe in Schritten. In den Vorrat kommt nur das fertige Oberteil; war jemand schneller, trägt auch diese Figur dessen Netze.</summary>
    internal static IEnumerable<string> OberteilSchritte(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster, Ergebnis<ArrayMesh> aus)
    {
        var kopf = KleiderKragen.Kopf(rumpf);
        var schluessel = (rumpf.Mesh.GetInstanceId(), kopf.Mesh.GetInstanceId(), mass, satz, erster);
        if (!Oberteile.Da(schluessel, out var fertig))
        {
            var netz = new Ergebnis<ArrayMesh>();
            foreach (var schritt in OberteilBauen(rumpf, satz, mass, ruhe, erster, false, netz)) yield return schritt;
            fertig = Oberteile.Ablegen(schluessel, (netz.Wert, rumpf.Skin, (ArrayMesh)kopf.Mesh));
        }
        kopf.Mesh = fertig.Kopf;
        rumpf.Skin = fertig.Bindung;
        aus.Wert = fertig.Netz;
    }

    /// <summary>
    /// Baut immer neu, wenn möglich aus der Kleiderdatei, sonst aus den fertigen Netzen in game/daten. Tauscht am Rumpf die Bindung und am Kopf das Netz.
    /// Außer <see cref="Oberteil"/> ruft das nur die Kleiderprobe auf.
    /// </summary>
    /// <param name="rechnen">Fertige Netze nicht verwenden.</param>
    internal static ArrayMesh OberteilBauen(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster, bool rechnen = false)
    {
        var netz = new Ergebnis<ArrayMesh>();
        OberteilBauen(rumpf, satz, mass, ruhe, erster, rechnen, netz).Durchlaufen();
        return netz.Wert;
    }

    /// <summary>So weit vor dem Handring beginnt der Stoff, sich bei Körpern mit eigener Hand an die Haut zu legen.</summary>
    private const float HandAuslauf = .02f;

    /// <summary>
    /// Punkte des offenen Rands am Handgelenk, wo die Hand als eigenes Netz ansitzt (Handansatz). Leer bei Körpern, deren Hand noch im Netz steckt.
    /// Der Rand kann bis 1,5 cm schräg zum Bündchen stehen, darum zählt er selbst und nicht das Maß.
    /// </summary>
    private static Vector3[] Handrand(KleiderFlaeche[] flaechen, Kleidmass mass)
    {
        const float Nah = .04f;
        if (flaechen.Max(f => f.Orte[0].Max(o => Mathf.Abs(o.X))) > mass.Buendchen + Nah) return [];
        var kanten = new Dictionary<(Vector3I, Vector3I), (int Zahl, Vector3 A, Vector3 B)>();
        foreach (var f in flaechen)
            for (int d = 0; d < f.Index.Count; d += 3)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = f.Orte[0][f.Index[d + i]], b = f.Orte[0][f.Index[d + (i + 1) % 3]];
                    if (Mathf.Min(Mathf.Abs(a.X), Mathf.Abs(b.X)) < mass.Buendchen - Nah) continue;
                    Vector3I ka = (Vector3I)(a * 1e5f).Round(), kb = (Vector3I)(b * 1e5f).Round();
                    var k = ka < kb ? (ka, kb) : (kb, ka);
                    kanten[k] = (kanten.GetValueOrDefault(k).Zahl + 1, a, b);
                }
        return kanten.Values.Where(k => k.Zahl == 1).SelectMany(k => new[] { k.A, k.B }).ToArray();
    }

    private static IEnumerable<string> OberteilBauen(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[] ruhe, int erster, bool rechnen, Ergebnis<ArrayMesh> aus)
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
        var skelett = rumpf.GetNode<Skeleton3D>(rumpf.Skeleton);
        var kopf = KleiderKragen.Kopf(rumpf);
        var kopfAlt = (ArrayMesh)kopf.Mesh;
        var datei = new Ergebnis<(ArrayMesh, ArrayMesh)?>();
        if (!rechnen)
            foreach (var schritt in KleiderDatei.Laden(alt, kopf, skin, skelett, mass, ruhe, datei)) yield return schritt;
        if (!rechnen && (datei.Wert ?? KleiderVorrat.Laden(alt, kopfAlt, mass, ruhe)) is var (oberteil, kopfFertig))
        {
            for (int i = 0; i < oberteil.GetSurfaceCount(); i++)
                oberteil.SurfaceSetMaterial(i, Stoff(satz, mass, 1, alt.SurfaceGetMaterial(int.Parse(oberteil.SurfaceGetName(i))) as BaseMaterial3D));
            Kopfstoffe(kopfFertig);
            aus.Wert = oberteil;
            yield break;
        }
        void Kopfstoffe(ArrayMesh netz)
        {
            for (int i = 0; i < netz.GetSurfaceCount(); i++) netz.SurfaceSetMaterial(i, kopfAlt.SurfaceGetMaterial(i));
            kopf.Mesh = netz;
        }
        var (flaechen, naht, kopfNeu) = KleiderKragen.Bauen(alt, kopf, skin, skelett, mass);
        Kopfstoffe(kopfNeu);
        // Sitzt die Hand als eigenes Netz an, läuft der Stoff auf den Handring aus, sonst klafft die Naht um die Dicke des Stoffs.
        // Darunter liegt keine zweite Haut: Stoff und Haut des Arms sind dieselbe Fläche.
        var handrand = Handrand(flaechen, mass);
        for (int i = 0; i < alt.GetSurfaceCount(); i++)
        {
            var f = flaechen[i];
            var v = f.Orte[0].ToArray();
            var ursprung = (Vector3[])v.Clone();
            var normalen = f.Normalen[0].ToArray();
            var knochen = f.Knochen.ToArray();
            var gewichte = f.Gewichte.ToArray();
            var weg = new float[v.Length];
            int anzahl = f.Je;
            var richtung = (Vector3[])normalen.Clone();
            for (int j=0;j<v.Length;j++)
            {
                weg[j]=f.Weg[j]*KleiderKragenplan.Wegmass;
                float x=Mathf.Abs(v[j].X), y=v[j].Y;
                float hals=KleiderKragen.Halsmass(v[j],mass);
                float zugabe=mass.Zugabe*Mathf.SmoothStep(mass.ZugabeAb,mass.HalsWeit,hals)*(1-Mathf.SmoothStep(mass.AermelAb,mass.Buendchen,x));
                zugabe=Mathf.Max(zugabe,KleiderKragen.Hub(weg[j],f.Punkt[j]>=0 && naht[f.Punkt[j]],mass));
                if (handrand.Length>0 && x>mass.Buendchen-2*HandAuslauf)
                {
                    var ort=v[j];
                    zugabe*=Mathf.SmoothStep(0,HandAuslauf,handrand.Min(p => p.DistanceTo(ort)));
                }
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
            bool Verdeckt(int n) => v[n].Y < mass.RumpfVerdeckt;
            var rest = new List<int>(f.Index.Count);
            for (int d = 0; d < f.Index.Count; d += 3)
                if (!(Verdeckt(f.Index[d]) && Verdeckt(f.Index[d + 1]) && Verdeckt(f.Index[d + 2]))) rest.AddRange([f.Index[d], f.Index[d + 1], f.Index[d + 2]]);
            if (rest.Count == 0) continue;
            var a = new Godot.Collections.Array();
            a.Resize((int)A.Max);
            a[(int)A.Vertex]=v;
            a[(int)A.Normal]=normalen;
            if (f.Tangenten != null) a[(int)A.Tangent]=f.Tangenten.ToArray();
            if (f.Farben != null) a[(int)A.Color]=f.Farben.ToArray();
            if (f.Uv != null) a[(int)A.TexUV]=f.Uv.ToArray();
            a[(int)A.TexUV2]=System.Array.ConvertAll(ursprung,p => new Vector2(p.X,p.Y));
            a[(int)A.Custom0]=Kleiderausweis.Kanal<Vector2>(weg,a[(int)A.TexUV2].AsVector2Array(),1);
            a[(int)A.Bones]=knochen;
            a[(int)A.Weights]=gewichte;
            a[(int)A.Index]=rest.ToArray();
            // Absolute Achselformen müssen dieselbe Schnittänderung erhalten.
            // Sonst kehren zwei aktive Formen den Einzug am Bund ins Gegenteil um.
            var formen=new Godot.Collections.Array<Godot.Collections.Array>();
            for (int k=1;k<f.Orte.Length;k++)
            {
                var (punkte,n)=(f.Orte[k].ToArray(),f.Normalen[k].ToArray());
                if (alt.BlendShapeMode==Mesh.BlendShapeMode.Normalized)
                    for (int j=0;j<v.Length;j++) { punkte[j]+=v[j]-ursprung[j]; n[j]+=normalen[j]-richtung[j]; }
                var form=new Godot.Collections.Array();
                form.Resize((int)A.Max);
                form[(int)A.Vertex]=punkte;
                form[(int)A.Normal]=n;
                formen.Add(form);
            }
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,formen,flags: WegFormat |
                (anzahl==8?Mesh.ArrayFormat.FlagUse8BoneWeights:0));
            neu.SurfaceSetMaterial(neu.GetSurfaceCount()-1, Stoff(satz,mass,1,alt.SurfaceGetMaterial(i) as BaseMaterial3D));
            // Der Vorrat findet damit die Hautfläche des Körpers wieder, verdeckte Flächen fehlen.
            neu.SurfaceSetName(neu.GetSurfaceCount()-1, i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            yield return "Oberteil";
        }
        aus.Wert = neu;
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
