using Godot;
using Feld = Godot.Collections.Array;
using Typ = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Deckt die langen, bisher nur texturierten Dachflächen beim Einsetzen einmal je Netz.
/// Das Profil folgt der Höhe, damit sich die beiden Dreiecke eines Dachfeldes und die
/// Flächen am Grat wieder treffen. Die ursprünglichen Flächen schließen die Unterseite.
/// </summary>
internal static class Dachreihen
{
    // Größenordnung der vorstehenden Kante. Erst wenn diese unter einen Bildpunkt
    // fällt, darf Godot auf das ursprüngliche Dach ohne Reihen zurückschalten.
    private const float FernFehler = 0.08f;
    // Die Wölbung der kleinen Pfannen ist nur in der Nähe auflösbar.
    // First, Rand und Gebälk bleiben bis zur bisherigen Fernstufe sichtbar.
    public const float ZiegelFehler = 0.012f;
    private const string FernMeta = "dach_fern";

    // Beim Einbau der Kantendaten wird das Netz in einzelne Dreiecke zerlegt. Die
    // ursprünglichen Dreiecke stehen auch dann vorn, aber ihre Indizes ändern sich.
    public static Godot.Collections.Dictionary? Fernstufe(Mesh netz, int teil, Feld daten)
    {
        if (!netz.HasMeta(FernMeta)) return null;
        var zahlen = netz.GetMeta(FernMeta).AsInt32Array();
        if (2 * teil + 1 >= zahlen.Length) return null;
        int fern = zahlen[2 * teil], mittel = zahlen[2 * teil + 1];
        if (fern == 0) return null;
        if (daten[(int)Typ.Index].VariantType == Variant.Type.Nil)
            daten[(int)Typ.Index] = Enumerable.Range(0, daten[(int)Typ.Vertex].AsVector3Array().Length).ToArray();
        var index = daten[(int)Typ.Index].AsInt32Array();
        return Stufen(index, fern, mittel);
    }

    // Der gemeinsame Schattenwerfer besitzt keine eigenen Detailstufen.
    // Auf ihm genügen die Silhouette an First und Traufe und das geschlossene Dach.
    public static int SchattenIndizes(Mesh netz, int teil)
    {
        if (!netz.HasMeta(FernMeta)) return 0;
        var zahlen = netz.GetMeta(FernMeta).AsInt32Array();
        return 2 * teil + 1 < zahlen.Length ? zahlen[2 * teil + 1] : 0;
    }

    // Die Indizes stehen in der Reihenfolge Grundfläche, Abschlüsse, Deckung.
    private static Godot.Collections.Dictionary Stufen(int[] index, int fern, int mittel)
    {
        var stufen = new Godot.Collections.Dictionary { [FernFehler] = index[..fern] };
        if (mittel > fern && mittel < index.Length) stufen[ZiegelFehler] = index[..mittel];
        else if (mittel == fern) return new Godot.Collections.Dictionary { [ZiegelFehler] = index[..fern] };
        return stufen;
    }

    private readonly record struct Ecke(Vector3 Ort, Vector2 Uv, Vector2 Atlas, Color Farbe, Vector4 Tangente)
    {
        public Vector3 Rund { get; init; }
        public Ecke Bei(Ecke b, float t) => new(Ort.Lerp(b.Ort, t), Uv.Lerp(b.Uv, t),
            Atlas.Lerp(b.Atlas, t), Farbe.Lerp(b.Farbe, t), Tangente.Lerp(b.Tangente, t));
        public Ecke Heben(float h) => this with { Ort = Ort + Vector3.Up * h };
    }

    private const bool Ziegelreihen = true;

    public static Mesh Decken(Mesh original, bool trim, bool rat, int? hausebene = null)
    {
        if (original is not ArrayMesh netz || netz.GetBlendShapeCount() != 0) return original;
        Feld? flaechen = null;
        int[]? fernzahlen = null;
        for (int i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var stoff = netz.SurfaceGetMaterial(i)?.ResourceName;
            // Bei Wohnhäusern bestimmt das Texturblatt die Deckung. Das gleiche Netzmaterial
            // heißt etwa bei Zwergen trotz Schiefer in Stufe 2 "Dachziegel" und umgekehrt
            // in Stufe 3 "Schiefer". Das abgenommene Reihenmaß folgt weiter dem Netz.
            bool ziegel = hausebene is null ? stoff == "Dachziegel"
                : hausebene is 1 or 5 && stoff is "Dachziegel" or "Schiefer";
            if (ziegel && !Ziegelreihen) continue;
            float mass = stoff switch
            {
                "Dachziegel" => 0.45f,
                "Schiefer" => 0.32f,
                "Schindel" => 0.28f,
                "Haus" when rat => 0.32f,
                _ => 0
            };
            if (mass == 0 || netz.SurfaceGetPrimitiveType(i) != Mesh.PrimitiveType.Triangles) continue;
            var daten = netz.SurfaceGetArrays(i);
            var fern = Reihen(daten, mass, trim, rat, out int mittel, ziegel);
            if (fern is null) continue;
            // Wie FensterNetz: fremde Oberflächen samt LOD und eigenen Kanälen im Originalformat lassen.
            flaechen ??= netz.Get("_surfaces").AsGodotArray();
            fernzahlen ??= new int[2 * netz.GetSurfaceCount()];
            fernzahlen[2 * i] = fern.Length;
            fernzahlen[2 * i + 1] = mittel;
            using var hilfe = new ArrayMesh();
            hilfe.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, null,
                Stufen(daten[(int)Typ.Index].AsInt32Array(), fern.Length, mittel));
            var neu = hilfe.Get("_surfaces").AsGodotArray()[0].AsGodotDictionary();
            var alt = flaechen[i].AsGodotDictionary();
            foreach (var schluessel in new[] { "material", "name" })
                if (alt.ContainsKey(schluessel)) neu[schluessel] = alt[schluessel];
            flaechen[i] = neu;
        }
        if (flaechen is null) return original;
        var kopie = new ArrayMesh { ResourceName = netz.ResourceName };
        kopie.Set("_surfaces", flaechen);
        kopie.SetMeta(FernMeta, fernzahlen!);
        return kopie;
    }

    // Zeilen und Füllhäuser schalten ihre Fernmodelle selbst. Nur das bereits
    // ausgewählte Nahmodul erhält die zusätzlichen Flächen, noch vor dem
    // Zusammenbau der Straße und der Anpassung an die benachbarte Traufe.
    public static int[]? Ziegelmodul(Feld daten)
    {
        if (!Ziegelreihen || Reihen(daten, 0.45f, true, false, out int mittel, ziegel: true, modul: true) is null)
            return null;
        var index = daten[(int)Typ.Index].AsInt32Array();
        return mittel < index.Length ? index[..mittel] : null;
    }

    private static int[]? Reihen(Feld a, float mass, bool trim, bool rat, out int mittel, bool ziegel, bool modul = false)
    {
        mittel = 0;
        bool Hat(Typ t) => a[(int)t].VariantType != Variant.Type.Nil;
        if (!Hat(Typ.Normal) || Hat(Typ.Bones) || Hat(Typ.Custom0) || Hat(Typ.Custom1) || Hat(Typ.Custom2) || Hat(Typ.Custom3)) return null;
        var pos = a[(int)Typ.Vertex].AsVector3Array();
        var index = Hat(Typ.Index) ? a[(int)Typ.Index].AsInt32Array() : Enumerable.Range(0, pos.Length).ToArray();
        // Wegkreuz, Grabkreuz und Fährglocke haben zwei glatte Schindelfelder ohne Reihenmarkierung.
        bool klein = !trim && mass == 0.28f && index.Length == 12;
        // Klassische Tonziegel ohne UV-Kanal liegen auf fertigen Modellreihen.
        // Wie im Shader ist der Vorgabewert für deren Reihenkennung null.
        if (!klein && (!ziegel || trim) && !Hat(Typ.TexUV)) return null;
        var uv = Hat(Typ.TexUV) ? a[(int)Typ.TexUV].AsVector2Array() : new Vector2[pos.Length];
        if (!ziegel && !klein && !trim && !uv.Any(p => Mathf.IsEqualApprox(p.X, 1))) return null;
        var nor = a[(int)Typ.Normal].AsVector3Array();
        var atlas = Hat(Typ.TexUV2) ? a[(int)Typ.TexUV2].AsVector2Array() : null;
        // Für die ursprüngliche Projektionsnormale ist UV2 nur bei den
        // klassischen Modellen frei. Neubauten behalten ihren AO-Atlas.
        if (ziegel && !trim) atlas = new Vector2[pos.Length];
        var farbe = Hat(Typ.Color) ? a[(int)Typ.Color].AsColorArray() : null;
        var tang = Hat(Typ.Tangent) ? a[(int)Typ.Tangent].AsFloat32Array() : null;
        if (ziegel && !trim) farbe ??= Enumerable.Repeat(Colors.White, pos.Length).ToArray();
        var ton = new List<(Ecke, Ecke, Ecke, Vector3)>();
        var zusatz = new List<Ecke>();
        var normalen = new List<Vector3>();
        var ind = new List<int>();
        Ecke Punkt(int i) => new(pos[i], uv[i], atlas?[i] ?? default, farbe?[i] ?? Colors.White,
            tang is null ? default : new(tang[4*i], tang[4*i+1], tang[4*i+2], tang[4*i+3]));

        // Godot hat im Uhrzeigersinn gewundene Vorderseiten. Die Stirn bekommt ihre eigene Normale.
        void Dreieck(Ecke p, Ecke q, Ecke r, Vector3 aussen)
        {
            Vector3 n = (r.Ort - p.Ort).Cross(q.Ort - p.Ort);
            if (n.LengthSquared() < 1e-12f) return;
            if (n.Dot(aussen) < 0) { (q, r) = (r, q); n = -n; }
            n = n.Normalized();
            int s = pos.Length + zusatz.Count;
            zusatz.Add(p); zusatz.Add(q); zusatz.Add(r);
            // An abgeschnittenen Walmspitzen kann sich die Bogenrichtung umkehren.
            // Dort bleibt die Flächennormale maßgeblich.
            Vector3 Normale(Ecke e) => e.Rund.Dot(n) > 0.05f ? e.Rund : n;
            normalen.Add(Normale(p)); normalen.Add(Normale(q)); normalen.Add(Normale(r));
            ind.Add(s); ind.Add(s+1); ind.Add(s+2);
        }

        // Nur Außenkanten und Knicke decken. Die Diagonale eines Vierecks bleibt unsichtbar.
        var raender = new Dictionary<(Vector3, Vector3), (Ecke A, Ecke B, Vector3 N)>();
        var spitzen = new HashSet<Vector3>();
        void RandMerken(Ecke l, Ecke r, Vector3 n)
        {
            var key = l.Ort < r.Ort ? (l.Ort, r.Ort) : (r.Ort, l.Ort);
            if (raender.TryGetValue(key, out var alt))
            {
                if (alt.N.Dot(n) > 0.999f) raender.Remove(key);
                return;
            }
            raender[key] = (l, r, n);
        }

        for (int i = 0; i < index.Length; i += 3)
        {
            var p = Punkt(index[i]);
            var q = Punkt(index[i+1]);
            var r = Punkt(index[i+2]);
            // Klassische Modelle: Markierung aus bausteine.reihen_markieren.
            // Trim: nur Dachband, keine Stirnen, Firstbleche oder bereits kurzen Keile.
            if (!ziegel && (trim ? Mathf.Max(p.Uv.Y, Mathf.Max(q.Uv.Y, r.Uv.Y)) > (rat ? 0.251f : 0.189f)
                     : !klein && (p.Uv.X < 0.99f || q.Uv.X < 0.99f || r.Uv.X < 0.99f))) continue;
            var n = (r.Ort - p.Ort).Cross(q.Ort - p.Ort).Normalized();
            if (n.Y < 0.025f || n.Y > 0.998f) continue;
            if (q.Ort.Y < p.Ort.Y) (p, q) = (q, p);
            if (r.Ort.Y < q.Ort.Y) (q, r) = (r, q);
            if (q.Ort.Y < p.Ort.Y) (p, q) = (q, p);
            if (ziegel)
            {
                ton.Add((p, q, r, n));
                continue;
            }
            float hoehe = r.Ort.Y - p.Ort.Y;
            float laenge = hoehe / Mathf.Sqrt(1 - n.Y*n.Y);
            if (laenge < (klein ? 0.14f : trim ? 1.0f : 0.89f)) continue;
            if (q.Ort.Y - p.Ort.Y < 0.001f) spitzen.Add(r.Ort);
            RandMerken(p, r, n);
            if (q.Ort.Y > p.Ort.Y + 0.001f) RandMerken(p, q, n);
            RandMerken(q, r, n);
            int zahl = Mathf.Clamp(Mathf.RoundToInt(laenge / mass), 2, 48);
            // Gleiche Endhöhen auf beiden Diagonalen. Dreiecke mit Zwischenpunkt
            // zusätzlich dort teilen, sonst würde der Streifen die Ecke abschneiden.
            float mitte = (q.Ort.Y - p.Ort.Y) / hoehe;
            // Bei waagerechter Traufe bzw. waagerechtem First liegt q genau bei 0 bzw. 1.
            // Dann endet der zweite Rand in q, sonst fehlt ein halbes Feld an der Diagonale.
            Ecke Rand(float t) => t == mitte ? q : t < mitte
                ? p.Bei(q, t / mitte) : q.Bei(r, (t - mitte) / (1 - mitte));
            var stirn = new Vector3(n.X, 0, n.Z).Normalized();
            float hub = Hub(n);
            for (int k = 0; k < zahl; k++)
            {
                float start = (float)k / zahl, ende = (float)(k+1) / zahl;
                float fuss = k == 0 ? hub * 1.2f : hub;
                var links = p.Bei(r, start);
                var rechts = Rand(start);
                Dreieck(links, rechts, links.Heben(fuss), stirn);
                Dreieck(rechts, rechts.Heben(fuss), links.Heben(fuss), stirn);
                void Lage(float unten, float oben)
                {
                    float H(float t) => Mathf.Lerp(fuss, 0.003f, (t-start)*zahl);
                    var l = p.Bei(r, unten).Heben(H(unten));
                    var s = Rand(unten).Heben(H(unten));
                    var o = p.Bei(r, oben).Heben(H(oben));
                    var e = Rand(oben).Heben(H(oben));
                    if (!trim)
                    {
                        // Je Reihe ein ganzzahliges Paar: ab 2/3 für die Traufe. Die alte Markierung 1
                        // bleibt nur auf der Grundfläche für den Fern-LOD.
                        Ecke MitLage(Ecke punkt, float t) => punkt with { Uv = new Vector2(2 + 2*k + (t-start)*zahl, punkt.Uv.Y) };
                        l = MitLage(l, unten); s = MitLage(s, unten);
                        o = MitLage(o, oben); e = MitLage(e, oben);
                    }
                    Dreieck(l, s, o, n);
                    Dreieck(s, e, o, n);
                }
                if (mitte > start && mitte < ende) { Lage(start, mitte); Lage(mitte, ende); }
                else Lage(start, ende);
            }
        }
        if (ziegel) mittel = index.Length + Ziegeldach(ton, trim, modul, Dreieck, ind);
        float Hub(Vector3 n) => klein ? 0.026f : Mathf.Min(0.095f, 0.16f * mass / Mathf.Max(n.Y, 0.35f));

        // Ein Eckpunkt eines waagerechten Firsts ist keine Turmspitze.
        foreach (var (p, q, _) in raender.Values)
            if (Mathf.Abs(p.Ort.Y - q.Ort.Y) < 0.001f)
            {
                spitzen.Remove(p.Ort);
                spitzen.Remove(q.Ort);
            }
        // Eine schmale gefaltete Haube schließt First, Grat und die offenen Enden am Ortgang.
        foreach (var (p, q, n) in raender.Values)
        {
            var quer = (q.Ort - p.Ort).Normalized().Cross(Vector3.Up).Normalized();
            if (quer.IsZeroApprox()) continue;
            float hub = Hub(n);
            var oben = p.Heben(1.25f * hub);
            // Am Turmhelm müssen die Grate vor der Bekrönung in der gemeinsamen Spitze auslaufen.
            bool spitze = spitzen.Contains(q.Ort);
            var ende = spitze ? q : q.Heben(1.25f * hub);
            var halb = quer * (klein ? 0.028f : 0.065f);
            var entlang = q.Ort - p.Ort;
            Dreieck(p with { Ort = p.Ort - halb }, p with { Ort = p.Ort + halb }, oben, -entlang);
            if (!spitze) Dreieck(q with { Ort = q.Ort - halb }, q with { Ort = q.Ort + halb }, ende, entlang);
            for (int seite = -1; seite <= 1; seite += 2)
            {
                var aus = quer * seite;
                var links = p with { Ort = p.Ort + halb * seite };
                var rechts = spitze ? q : q with { Ort = q.Ort + halb * seite };
                Dreieck(links, rechts, oben, aus);
                Dreieck(rechts, ende, oben, aus);
            }
        }
        if (zusatz.Count == 0) return null;
        a[(int)Typ.Vertex] = pos.Concat(zusatz.Select(e => e.Ort)).ToArray();
        a[(int)Typ.Normal] = nor.Concat(normalen).ToArray();
        a[(int)Typ.TexUV] = uv.Concat(zusatz.Select(e => ziegel || trim || e.Uv.X > 1.5f ? e.Uv : new Vector2(0, e.Uv.Y))).ToArray();
        if (atlas is not null) a[(int)Typ.TexUV2] = atlas.Concat(zusatz.Select(e => e.Atlas)).ToArray();
        if (farbe is not null) a[(int)Typ.Color] = farbe.Concat(zusatz.Select(e => e.Farbe)).ToArray();
        if (tang is not null) a[(int)Typ.Tangent] = tang.Concat(zusatz.SelectMany(e =>
            new[] { e.Tangente.X, e.Tangente.Y, e.Tangente.Z, e.Tangente.W })).ToArray();
        a[(int)Typ.Index] = index.Concat(ind).ToArray();
        return index;
    }

    // Die GLB enthält pro Lage zwei Dreiecke, am Walm auch einzelne Dreiecke.
    // Eine Pfanne darf über die Diagonale hinweg reichen. Erst das Feld zusammensetzen.
    private readonly record struct Feldrand(Ecke A, Ecke B, Vector3 N)
    {
        public Vector3 Mitte => (A.Ort + B.Ort) * 0.5f;
    }

    private static int Ziegeldach(List<(Ecke P, Ecke Q, Ecke R, Vector3 N)> teile,
        bool trim, bool modul, Action<Ecke, Ecke, Ecke, Vector3> dreieck, List<int> ind)
    {
        var innenlagen = new List<Action>();
        var oben = new Dictionary<(Vector3, Vector3), Feldrand>();
        var anfaenge = new List<(Feldrand Rand, Ecke Spitze)>();
        var abschluesse = new List<Feldrand>();
        foreach (var (p, q, r, n) in teile)
        {
            float tiefe = (r.Ort.Y - p.Ort.Y) / Mathf.Sqrt(1 - n.Y * n.Y);
            if (tiefe < 0.095f || tiefe > 1.8f) continue;
            float uvMax = Mathf.Max(p.Uv.Y, Mathf.Max(q.Uv.Y, r.Uv.Y));
            float uvMin = Mathf.Min(p.Uv.Y, Mathf.Min(q.Uv.Y, r.Uv.Y));
            // Kurze Stirnseiten und die schon einzeln modellierten Schmuckpfannen aussparen.
            if (trim && (uvMax > 0.251f || (modul && (uvMax < 0.249f || uvMin > 0.225f)))) continue;
            if (q.Ort.Y - p.Ort.Y < 0.001f)
                anfaenge.Add((new(p, q, n), r));
            else if (r.Ort.Y - q.Ort.Y < 0.001f)
            {
                var rand = new Feldrand(q, r, n);
                oben[(p.Ort, q.Ort)] = oben[(p.Ort, r.Ort)] = rand;
                abschluesse.Add(rand);
            }
        }

        // Der Höhenversatz zweier aufliegender Modellreihen ist je Haus verschieden.
        // Die nächste Reihe muss direkt vor der Kante und parallel zu ihr liegen.
        static bool Nachbar(Feldrand rand, List<Feldrand> kandidaten, bool first)
        {
            var quer = (rand.B.Ort - rand.A.Ort).Normalized();
            var aus = new Vector3(rand.N.X, 0, rand.N.Z).Normalized();
            foreach (var k in kandidaten)
            {
                var d = rand.Mitte - k.Mitte;
                if (Mathf.Abs(d.Y) > (first ? 0.025f : 0.245f) || Mathf.Abs(d.Dot(aus)) > 0.16f) continue;
                if ((first ? -1 : 1) * aus.Dot(k.N) < 0.15f) continue;
                if (Mathf.Abs(d.Dot(quer)) < (k.B.Ort - k.A.Ort).Length() * 0.5f + 0.001f) return true;
            }
            return false;
        }

        foreach (var (fuss, spitze) in anfaenge)
        {
            var n = fuss.N;
            var u = Vector3.Up.Cross(n).Normalized();
            var v = n.Cross(u);
            var (l, r, _) = fuss;
            if (l.Ort.Dot(u) > r.Ort.Dot(u)) (l, r) = (r, l);
            if (!oben.TryGetValue((l.Ort, spitze.Ort), out var kopf)
                && !oben.TryGetValue((r.Ort, spitze.Ort), out kopf))
                kopf = new(spitze, spitze, n);
            var (a, b, _) = kopf;
            if (a.Ort.Dot(u) > b.Ort.Dot(u)) (a, b) = (b, a);
            float breite = (r.Ort - l.Ort).Dot(u);
            float obenBreit = (b.Ort - a.Ort).Dot(u);
            if (breite < 0.04f) continue;

            bool traufe = !Nachbar(fuss, abschluesse, false);
            bool decktFirst = obenBreit > 0.12f && Nachbar(kopf, abschluesse, true);
            // Bei klassischen Sägezähnen ist die nächste Stufe zusätzlich nach außen
            // versetzt. Das obere Ziegelende folgt dem tatsächlichen Absatz der GLB.
            var absatz = Vector3.Zero;
            if (!trim && !decktFirst && obenBreit > 0.12f)
            {
                foreach (var (rand, _) in anfaenge)
                {
                    if (rand.N.Dot(n) < 0.999f) continue;
                    var d = rand.Mitte - kopf.Mitte;
                    if (Mathf.Abs(d.Dot(u)) > obenBreit / 2 || Mathf.Abs(d.Dot(v)) > 0.12f) continue;
                    if (d.Dot(n) > absatz.Dot(n) && d.Dot(n) <= 0.085f)
                        absatz = d - u * d.Dot(u);
                }
            }
            // Den Absatz über das ganze Feld verteilen. So endet die letzte
            // kleine Pfanne genau am Fuß der nächsten GLB-Lage.
            a = a with { Ort = a.Ort + absatz };
            b = b with { Ort = b.Ort + absatz };
            n = u.Cross(a.Ort - l.Ort).Normalized();
            float tiefe = (a.Ort - l.Ort).Dot(n.Cross(u));
            // Das Hausblatt enthält schon die Modelllagen. Die klassischen
            // Sägezähne umfassen mehrere Ziegel der 1,25 m großen Reliefkachel.
            int reihen = Mathf.Max(1, Mathf.RoundToInt(tiefe / (trim ? 0.25f : 0.12f)));
            for (int i = 0; i < reihen; i++)
            {
                float t = (float)i / reihen, ende = (float)(i+1) / reihen;
                bool offen = traufe && i == 0;
                bool unterlegen = i < reihen-1 || (!decktFirst && obenBreit > 0.12f);
                void Reihe() => Lage(l.Bei(a, t), r.Bei(b, t), l.Bei(a, ende), r.Bei(b, ende),
                    n, offen, false, unterlegen);
                // Das Hausblatt bringt schon eigene Traufpfannen mit. Dort
                // genügt im Mittelabstand der vorhandene Rand vor der Latte.
                if (offen && !trim) Reihe();
                else innenlagen.Add(Reihe);
            }
            if (traufe) Gebaelk(l, u, breite, fuss.N);
            // Beide Dachhälften treffen sich an demselben First. Nur eine Seite deckt ihn.
            if (decktFirst && (Mathf.Abs(n.X) > Mathf.Abs(n.Z) ? n.X : n.Z) > 0)
            {
                int zahl = Mathf.Max(1, Mathf.RoundToInt(obenBreit / 0.48f));
                var quer = new Vector3(n.X, 0, n.Z).Normalized() * 0.19f;
                for (int i = 0; i < zahl; i++)
                {
                    var p = a.Bei(b, (float)i / zahl);
                    var q = a.Bei(b, (float)(i+1) / zahl);
                    Lage(p with { Ort = p.Ort - quer }, p with { Ort = p.Ort + quer },
                         q with { Ort = q.Ort - quer }, q with { Ort = q.Ort + quer }, Vector3.Up, i == 0, true);
                }
            }
        }

        int abschluss = ind.Count;
        foreach (var lage in innenlagen) lage();
        return abschluss;

        void Viereck(Ecke p, Ecke q, Ecke r, Ecke s, Vector3 n)
        {
            dreieck(p, q, r, n);
            dreieck(q, s, r, n);
        }

        // Eine Spalte der vorhandenen Reliefkachel (23 Spalten) bzw. des Hausblatts
        // (46 Spalten). Der AO-Atlas und die Farbmasken bleiben am Ort der Pfanne.
        void Lage(Ecke l, Ecke r, Ecke a, Ecke b, Vector3 n, bool offen, bool first, bool unterlegen = false)
        {
            var quer = r.Ort - l.Ort;
            float breite = quer.Length();
            var u = quer / breite;
            var v = n.Cross(u);
            if (v.Dot(a.Ort - l.Ort) < 0) v = -v;
            // Eine Spalte je Pfanne, bei den Hausbändern nach deren ursprünglichem U-Maß.
            float spaltenzahl = trim ? Mathf.Abs(r.Uv.X - l.Uv.X) * 46 : breite * (23 / 1.25f);
            int zahl = first ? 1 : Mathf.Max(1, Mathf.RoundToInt(spaltenzahl));
            float mass = breite / zahl;
            int reihe = Mathf.RoundToInt(l.Ort.Y * 71);
            int anfang = Mathf.RoundToInt(l.Ort.Dot(u) / mass);
            int segmente = first || offen ? 5 : modul ? 3 : 4;
            int spalten = trim ? 46 : 23;
            for (int j = 0; j < zahl; j++)
            {
                uint samen = unchecked((uint)((anfang + j) * 73856093 ^ reihe * 19349663));
                samen = unchecked((samen ^ (samen >> 16)) * 0x7feb352du);
                float zufall = (samen & 255) / 255f;
                float hub = first ? 0.198f : Mathf.Min(0.083f, mass * 0.29f) * (0.95f + 0.1f * zufall);
                float dicke = first ? 0.026f : Mathf.Min(0.016f, mass * 0.07f);
                float ueber = first ? 0.06f + 0.022f * zufall
                    : (offen ? 0.16f : Mathf.Min(0.045f, mass * 0.24f)) + Mathf.Min(0.022f, mass * 0.12f) * zufall;
                float spalte = (samen >> 10) % spalten;
                float start = ((samen >> 18) % 10) * 0.1f;
                float ausschnitt = first ? 0.095f : ((a.Ort - l.Ort).Dot(v) + ueber) / 1.25f;
                Ecke Punkt(int k, bool hinten, bool innen)
                {
                    float t = (float)k / segmente;
                    float bogen = Mathf.Sin(t * Mathf.Pi);
                    // An den Flanken enger teilen als auf dem Scheitel.
                    t = Mathf.Lerp(t, 0.5f - 0.5f * Mathf.Cos(t * Mathf.Pi), 0.32f);
                    float x = (j + t) / zahl;
                    var e = hinten ? a.Bei(b, x) : l.Bei(r, x);
                    float h = (hinten ? Mathf.Min(0.003f, dicke * 0.35f) : dicke) + bogen * (hub - (hinten ? dicke : 0));
                    // Die alten Stirnbretter reichen auf einigen Vordächern
                    // bis über den Grund der schmalen Rinnen.
                    if (!trim && !first) h += 0.009f;
                    if (innen) h -= dicke;
                    // Das schmale Ende schiebt sich unter die nächste Lage. So bleibt
                    // zwischen zwei gewölbten Köpfen kein Blick auf die flache Grundtextur.
                    float tief = hinten ? (unterlegen ? Mathf.Min(0.085f, mass * 0.25f) : 0)
                        : -ueber - bogen * Mathf.Min(0.012f, mass * 0.055f);
                    var ort = e.Ort + n * h + v * tief;
                    float s = (spalte + 0.87f + t) / spalten;
                    var uv = trim ? new Vector2(s, first ? (hinten ? 0.19f : 0.248f) : e.Uv.Y)
                                  : new Vector2(-2 - s * 0.4f, start + (hinten ? 0 : ausschnitt));
                    var farbe = e.Farbe;
                    if (!trim)
                    {
                        float hell = (innen ? 0.54f : 0.89f) + zufall * 0.11f;
                        if (hinten && !first) hell *= 0.66f;
                        farbe = new Color(hell, hell, hell, hinten ? 1 : 0);
                    }
                    return e with { Ort = ort, Uv = uv, Farbe = farbe,
                        Atlas = trim ? e.Atlas : new Vector2(n.X, n.Z) };
                }
                Ecke Rund(Ecke e, int k)
                {
                    float winkel = ((float)k / segmente - 0.5f) * (first ? 2.6f : 1.65f);
                    return e with { Rund = n * Mathf.Cos(winkel) + u * Mathf.Sin(winkel) };
                }
                var vor = Punkt(0, false, false);
                var hinten = Punkt(0, true, false);
                var lippe = offen || first ? Punkt(0, false, true) : default;
                for (int k = 1; k <= segmente; k++)
                {
                    var p = Punkt(k, false, false);
                    var q = Punkt(k, true, false);
                    var rand = offen || first ? Punkt(k, false, true) : default;
                    Viereck(Rund(vor, k-1), Rund(p, k), Rund(hinten, k-1), Rund(q, k), n);
                    // Nur an First und Traufe ist die Wandstärke im Umriss sichtbar.
                    if (offen || first) Viereck(vor, p, lippe, rand, -v);
                    if (offen)
                    {
                        var tief = v * (ueber + 0.01f);
                        Viereck(lippe, rand, lippe with { Ort = lippe.Ort + tief },
                            rand with { Ort = rand.Ort + tief }, -n);
                    }
                    vor = p; hinten = q; lippe = rand;
                }
            }
        }

        // Die Latte sitzt hinter den offenen Mündungen, die kurzen Sparren reichen
        // vom Wandanschluss bis unter die Latte. Ein gemeinsames Material genügt.
        void Gebaelk(Ecke anker, Vector3 u, float breite, Vector3 n)
        {
            var aus = new Vector3(n.X, 0, n.Z).Normalized();
            void Holz(float start, float ende, float unten, float oben, float innen, float aussen)
            {
                Ecke Punkt(float x, float y, float z) => anker with
                {
                    Ort = anker.Ort + u*x + Vector3.Up*y + aus*z,
                    Uv = trim ? new Vector2((x+z)*0.25f, 0.375f+y*0.35f) : new Vector2(-3, 0),
                    Farbe = trim ? anker.Farbe : new Color(0.49f, 0.35f, 0.22f)
                };
                var a = Punkt(start, unten, aussen); var b = Punkt(ende, unten, aussen);
                var c = Punkt(start, oben, aussen); var d = Punkt(ende, oben, aussen);
                var e = Punkt(start, unten, innen); var f = Punkt(ende, unten, innen);
                var g = Punkt(start, oben, innen); var h = Punkt(ende, oben, innen);
                Viereck(a,b,c,d,aus); Viereck(e,f,g,h,-aus);
                Viereck(e,f,a,b,Vector3.Down); Viereck(g,h,c,d,Vector3.Up);
                Viereck(a,c,e,g,-u); Viereck(b,d,f,h,u);
            }
            float rand = Mathf.Min(0.065f, 0.033f * n.Y / Mathf.Max(0.25f, new Vector2(n.X, n.Z).Length()));
            Holz(0, breite, -0.164f, -0.047f, -0.21f, rand);
            // Unter den offenen Bögen liegt ein zurückgesetztes Mörtelbett.
            Ecke Bett(float x, float y) => anker with
            {
                Ort = anker.Ort + u*x + Vector3.Up*y + aus*(rand-0.012f),
                Uv = trim ? new Vector2(x*0.25f, 0.6f+y*0.3f) : new Vector2(-4, 0),
                Farbe = trim ? anker.Farbe : new Color(0.54f, 0.46f, 0.36f)
            };
            Viereck(Bett(0,-0.065f), Bett(breite,-0.065f), Bett(0,-0.011f), Bett(breite,-0.011f), aus);
            int zahl = Mathf.Max(1, Mathf.RoundToInt(breite / 0.86f));
            float halb = Mathf.Min(breite * 0.25f, 0.068f);
            for (int i = 0; i < zahl; i++)
            {
                float x = (i + 0.5f) * breite / zahl;
                Holz(x-halb, x+halb, -0.305f, -0.152f, -0.63f, 0.03f);
            }
        }
    }
}
