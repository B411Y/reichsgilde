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
    private const string FernMeta = "dach_fern";

    // Beim Einbau der Kantendaten wird das Netz in einzelne Dreiecke zerlegt. Die
    // ursprünglichen Dreiecke stehen auch dann vorn, aber ihre Indizes ändern sich.
    public static Godot.Collections.Dictionary? Fernstufe(Mesh netz, int teil, Feld daten)
    {
        if (!netz.HasMeta(FernMeta)) return null;
        var zahlen = netz.GetMeta(FernMeta).AsInt32Array();
        if (teil >= zahlen.Length || zahlen[teil] == 0) return null;
        if (daten[(int)Typ.Index].VariantType == Variant.Type.Nil)
            daten[(int)Typ.Index] = Enumerable.Range(0, daten[(int)Typ.Vertex].AsVector3Array().Length).ToArray();
        var index = daten[(int)Typ.Index].AsInt32Array();
        return new Godot.Collections.Dictionary { [FernFehler] = index[..zahlen[teil]] };
    }

    private readonly record struct Ecke(Vector3 Ort, Vector2 Uv, Vector2 Atlas, Color Farbe, Vector4 Tangente)
    {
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
            var fern = Reihen(daten, mass, trim, rat, ziegel);
            if (fern is null) continue;
            // Wie FensterNetz: fremde Oberflächen samt LOD und eigenen Kanälen im Originalformat lassen.
            flaechen ??= netz.Get("_surfaces").AsGodotArray();
            fernzahlen ??= new int[netz.GetSurfaceCount()];
            fernzahlen[i] = fern.Length;
            using var hilfe = new ArrayMesh();
            hilfe.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, null,
                new Godot.Collections.Dictionary { [FernFehler] = fern });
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
    public static void Ziegelmodul(Feld daten)
    {
        if (Ziegelreihen) Reihen(daten, 0.45f, trim: true, rat: false, ziegel: true, modul: true);
    }

    private static int[]? Reihen(Feld a, float mass, bool trim, bool rat, bool ziegel, bool modul = false)
    {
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
            normalen.Add(n); normalen.Add(n); normalen.Add(n);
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
                Ziegelbogen(p, q, r, n, trim ? n : nor[index[i]].Normalized(), trim, modul, Dreieck);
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

    // Die vorhandenen Stufen geben die Reihen vor. Drei bis vier Sehnen spannen einen
    // flachen Bogen zwischen ihren beiden Kanten. Bei Walmdächern werden die
    // schrägen Ränder auf denselben Höhen geschnitten wie die Felddiagonale.
    private static void Ziegelbogen(Ecke p, Ecke q, Ecke r, Vector3 n, Vector3 projektion,
        bool trim, bool modul, Action<Ecke, Ecke, Ecke, Vector3> dreieck)
    {
        float hoehe = r.Ort.Y - p.Ort.Y;
        float tiefe = hoehe / Mathf.Sqrt(1 - n.Y * n.Y);
        if (tiefe < 0.095f || tiefe > 1.8f) return; // Stirnseiten, Einzelteile und Unterbau
        if (trim && Mathf.Max(p.Uv.Y, Mathf.Max(q.Uv.Y, r.Uv.Y)) > 0.251f) return;
        // Die Module zerlegen eine Lage in viele nebeneinanderliegende Stücke.
        // Einzelpfannen und Firstteile tragen nur Ausschnitte des Dachbands.
        if (modul && (Mathf.Max(p.Uv.Y, Mathf.Max(q.Uv.Y, r.Uv.Y)) < 0.249f ||
                      Mathf.Min(p.Uv.Y, Mathf.Min(q.Uv.Y, r.Uv.Y)) > 0.189f)) return;
        float mitte = (q.Ort.Y - p.Ort.Y) / hoehe;
        Ecke Rand(float t) => t == mitte ? q : t < mitte
            ? p.Bei(q, t / mitte) : q.Bei(r, (t - mitte) / (1 - mitte));

        // Auf ebenen, markierten Pultdächern liegen die Reihen nur im Shader.
        // Der Spaltenversatz wechselt dort an jeder 45-cm-Grenze.
        if (!trim && p.Uv.X == 1 && q.Uv.X == 1 && r.Uv.X == 1)
        {
            // Das rechteckige Feld einmal von seiner waagerechten Traufe aus aufbauen.
            if (mitte > 0.001f) return;
            var u = Vector3.Up.Cross(projektion).Normalized();
            var v = projektion.Cross(u);
            float unten = p.Ort.Dot(v), oben = r.Ort.Dot(v);
            for (int k = Mathf.FloorToInt(unten / 0.45f); k * 0.45f < oben; k++)
            {
                float a = Mathf.Max(unten, k * 0.45f), b = Mathf.Min(oben, (k + 1) * 0.45f);
                if (b - a < 0.0001f) continue;
                float d = k * 0.0537f;
                float versatz = d * 7.31f + 0.37f * Mathf.Sin(d * 113) + 0.23f * Mathf.Sin(d * 271);
                // 23 Tonpfannen je 1,25 m der bestehenden Relieftextur.
                const float breite = 1.25f / 23;
                float start = (0.87f - 23 * versatz) * breite;
                float links = Mathf.Min(p.Ort.Dot(u), Mathf.Min(q.Ort.Dot(u), r.Ort.Dot(u)));
                float rechts = Mathf.Max(p.Ort.Dot(u), Mathf.Max(q.Ort.Dot(u), r.Ort.Dot(u)));
                for (int j = Mathf.FloorToInt((links - start) / breite); start + j * breite < rechts; j++)
                {
                    float x = start + j * breite;
                    for (int s = 0; s < 4; s++)
                    {
                        float l = Mathf.Max(links, x + s * breite / 4);
                        float h = Mathf.Min(rechts, x + (s + 1) * breite / 4);
                        if (h - l < 0.00001f) continue;
                        float Hub(float t)
                        {
                            float radius = 2 * (t - x) / breite - 1;
                            return 0.012f * Mathf.Max(0, 1 - radius * radius);
                        }
                        Ecke Ort(float t, float y, float hub) => Woelben(p with
                        {
                            Ort = p.Ort + u * (t - p.Ort.Dot(u)) + v * (y - unten)
                        }, hub);
                        var la = Ort(l, a, Hub(l)); var ha = Ort(h, a, Hub(h));
                        var lb = Ort(l, b, Hub(l)); var hb = Ort(h, b, Hub(h));
                        dreieck(la, ha, lb, n);
                        dreieck(ha, hb, lb, n);
                        dreieck(la, ha, Ort(l, a, 0), -v);
                        dreieck(ha, Ort(h, a, 0), Ort(l, a, 0), -v);
                        dreieck(lb, hb, Ort(l, b, 0), v);
                        dreieck(hb, Ort(h, b, 0), Ort(l, b, 0), v);
                        // Am Ortgang schließt auch eine angeschnittene Pfanne.
                        if (l == links)
                        {
                            dreieck(la, lb, Ort(l, a, 0), -u);
                            dreieck(lb, Ort(l, b, 0), Ort(l, a, 0), -u);
                        }
                        if (h == rechts)
                        {
                            dreieck(ha, hb, Ort(h, a, 0), u);
                            dreieck(hb, Ort(h, b, 0), Ort(h, a, 0), u);
                        }
                    }
                }
            }
            return;
        }

        // Im Trim bleiben UV, AO-Atlas und Eckfarben interpoliert. Die klassische
        // Materialbibliothek projiziert anhand der ursprünglichen Ebene (UV2).
        Ecke Woelben(Ecke e, float hub)
        {
            var ort = e.Ort + projektion * hub;
            return trim ? e with { Ort = ort } : e with
            {
                Ort = ort, Uv = new Vector2(-2 - p.Uv.X - hub, e.Uv.Y),
                Atlas = new Vector2(projektion.X, projektion.Z)
            };
        }
        float Bogen(float t) => Mathf.Min(0.021f, tiefe * 0.063f) * 4 * t * (1 - t);
        void Streifen(float a, float b)
        {
            var l = Woelben(p.Bei(r, a), Bogen(a));
            var h = Woelben(Rand(a), Bogen(a));
            var o = Woelben(p.Bei(r, b), Bogen(b));
            var e = Woelben(Rand(b), Bogen(b));
            dreieck(l, h, o, n);
            dreieck(h, e, o, n);
            // Bei einem Reihenpaar verläuft p-r auf der gemeinsamen Diagonale.
            // Nur den äußeren, schrägen Rand der Lage bis zum Grund schließen.
            if (!modul && (mitte < 0.001f || mitte > 0.999f))
            {
                var seite = (h.Ort - l.Ort) + (e.Ort - o.Ort);
                var fuss = Woelben(Rand(a), 0);
                var kopf = Woelben(Rand(b), 0);
                dreieck(h, e, fuss, seite);
                dreieck(e, kopf, fuss, seite);
            }
        }
        int segmente = modul ? 3 : 4;
        for (int i = 0; i < segmente; i++)
        {
            float a = (float)i / segmente, b = (float)(i + 1) / segmente;
            if (a < mitte && mitte < b) { Streifen(a, mitte); Streifen(mitte, b); }
            else Streifen(a, b);
        }
    }
}
