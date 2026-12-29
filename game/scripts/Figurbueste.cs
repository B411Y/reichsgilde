using System.Text.Json;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Der Stadtkörper unter einem Editor-Kopf: Kopf mit Mimik und Reglern auf dem 66-Knochen-Skelett, Stadtkleidung oder Leinenwäsche,
/// Hände und Hals in der gewählten Hautfarbe. <see cref="KopfVorschau"/> hält Kamera, Licht, Haar und Bart und stellt den Körper so auf,
/// dass der Kopf genau dort steht wie ohne Körper. Welche Köpfe einen Körper haben, steht in <c>game/daten/editor_koerper.json</c>.
/// </summary>
internal sealed partial class Figurbueste : Node3D
{
    internal sealed record Zeile(int Art, string Datei, string Koepfe, string Vorlage, Vector3 Hautbezug, string Kleid, Vector2 Portraet)
    {
        internal string Pfad => $"res://assets/modelle/figuren/koerper/{Datei}.glb";
    }

    private static List<Zeile>? _zeilen;

    private static List<Zeile> Zeilen()
    {
        if (_zeilen != null) return _zeilen;
        _zeilen = new();
        try
        {
            using var datei = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/editor_koerper.json"));
            static Vector3 Drei(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
            foreach (var z in datei.RootElement.GetProperty("koerper").EnumerateArray())
                _zeilen.Add(new(z.GetProperty("art").GetInt32(), z.GetProperty("datei").GetString()!, z.GetProperty("koepfe").GetString()!, z.GetProperty("vorlage").GetString()!,
                    Drei(z.GetProperty("hautbezug")), z.GetProperty("kleid").GetString()!, new(z.GetProperty("portraet")[0].GetSingle(), z.GetProperty("portraet")[1].GetSingle())));
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.PushWarning($"[editorfigur] editor_koerper.json unlesbar: {e.Message}");
        }
        return _zeilen;
    }

    /// <summary>Der Körper zu einem Kopf („mensch_m3“), null ohne freigegebenen Körper.</summary>
    internal static Zeile? Fuer(string kopf) => Zeilen().FirstOrDefault(z => kopf.StartsWith(z.Koepfe, StringComparison.Ordinal));

    internal Zeile Daten { get; }
    /// <summary>Der sichtbare Kopf der Figur im Kopfraum des Editors, mit allen Formschlüsseln.</summary>
    internal MeshInstance3D Kopf { get; }

    private readonly Stadtansicht.Kleidprobe _figur;
    private readonly Skeleton3D _sk;
    private readonly int _kopfKnochen, _brust;
    private readonly Transform3D _kopfRuhe;
    private readonly ArrayMesh _oberteil, _kragenkopf;
    private readonly Skin _oberteilBindung, _kopfBindung;
    private readonly Texture2D? _halsbild;
    private readonly ShaderMaterial?[] _hautWaesche, _hautKleid;
    private readonly ShaderMaterial _rockstoff;
    private readonly ShaderMaterial[] _handstoff;
    private static ShaderMaterial? _ohneHaut;
    private bool _stadt = true;

    /// <summary>Liest den Körper und schneidert die Kleidung. Der Editor baut über <see cref="Aufbau"/>, damit kein einzelnes Bild alles trägt.</summary>
    internal Figurbueste(Zeile daten)
    {
        Daten = daten;
        Name = "Koerper";
        _figur = Stadtansicht.KleidprobeBauen(this, daten.Art, 0, nurNah: true);
        _sk = _figur.Skelett;
        _kopfKnochen = _sk.FindBone("Head");
        _brust = _sk.FindBone("spine_03");
        _kopfRuhe = _sk.GetBoneGlobalRest(_kopfKnochen);
        Kopf = KleiderKragen.Kopf(_figur.Rumpf);
        (_oberteil, _oberteilBindung, _kragenkopf, _kopfBindung) = ((ArrayMesh)_figur.Rumpf.Mesh, _figur.Rumpf.Skin, (ArrayMesh)Kopf.Mesh, Kopf.Skin);
        var kopfpunkte = _figur.Kopfnetz.SurfaceGetArrays(0);
        _hoehe = kopfpunkte[(int)A.Vertex].AsVector3Array().Max(p => p.Y);
        _kopfraum = KopfraumMessen(daten, kopfpunkte);
        _halsbild = (_figur.Kopfnetz.SurfaceGetMaterial(0) as BaseMaterial3D)?.AlbedoTexture;
        // Augen, Zähne und Lider bringt der Editor-Kopf mit.
        foreach (var teil in _figur.Koerper.Where(t => t != _figur.Rumpf && t != Kopf)) teil.Visible = false;

        var haut = (ArrayMesh)_figur.Haut;
        _hautWaesche = Enumerable.Range(0, haut.GetSurfaceCount()).Select(i => Hautstoff(haut.SurfaceGetMaterial(i) as BaseMaterial3D)).ToArray();
        _hautKleid = Enumerable.Range(0, _oberteil.GetSurfaceCount()).Select(i =>
        {
            var original = haut.SurfaceGetMaterial(int.Parse(_oberteil.SurfaceGetName(i), System.Globalization.CultureInfo.InvariantCulture)) as BaseMaterial3D;
            var neu = KleiderNetz.Editorstoff((ShaderMaterial)_oberteil.SurfaceGetMaterial(i));
            Hautwerte(neu, original!);
            return neu;
        }).ToArray();
        // Der Rock ist das vierte Teil (KleiderTraeger). Schuhe, Beinkleid und Hemd bleiben, wie die Stadt sie webt.
        var rock = _figur.Kleid.Saum;
        // Die Hände sind eigene Netze (Handansatz) und nehmen dieselbe Hautfarbe an wie der Arm. Eigener Stoff, der gemeinsame gehört der Stadt.
        _handstoff = _figur.Hand?.Umfaerbbar(daten.Hautbezug) ?? [];
        _rockstoff = KleiderNetz.Editorstoff((ShaderMaterial)rock.Mesh.SurfaceGetMaterial(0));
        rock.SetSurfaceOverrideMaterial(0, _rockstoff);
        _figur.Kleid.Feder.Aktiv = true;
    }

    // Kopfraum der v6-Köpfe in den Binderaum des Körpers, und die Scheitelhöhe in Metern.
    private readonly Transform3D _kopfraum;
    private readonly float _hoehe;
    // Um so viel steht der Körper tiefer als in seiner Ruhelage (Standfuss.cs). Der Kopf bleibt im Bild, die Füße rücken höher.
    private Transform3D Senkung => new(Basis.Identity, new Vector3(0, _figur.Mass.SchuhHub, 0));

    // Der Körper trägt seinen eigenen Editor-Kopf, nur verkleinert und verschoben. Beides steht in den gemeinsamen UV-Punkten über dem Kiefer.
    // Gemessen statt gespeichert, damit eine neue Körperdatei gleichen Namens ohne Nacharbeit passt.
    private static Transform3D KopfraumMessen(Zeile daten, Godot.Collections.Array koerper)
    {
        var szene = GD.Load<PackedScene>(EditorKoepfe.Zeile(daten.Vorlage)!.Modell).Instantiate();
        var netz = szene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
            .Single(m => m.Name.ToString().EndsWith("_Kopf", StringComparison.Ordinal)).Mesh;
        var kopf = netz.SurfaceGetArrays(0);
        szene.Free();
        static (int, int) Feld(Vector2 p) => (Mathf.RoundToInt(p.X * 5000), Mathf.RoundToInt(p.Y * 5000));
        static Dictionary<(int, int), Vector3> Punkte(Godot.Collections.Array a) => a[(int)A.Vertex].AsVector3Array().Zip(a[(int)A.TexUV].AsVector2Array())
            .GroupBy(p => Feld(p.Second)).Where(g => g.Select(p => p.First).Distinct().Count() == 1).ToDictionary(g => g.Key, g => g.First().First);
        var (hier, dort) = (Punkte(kopf), Punkte(koerper));
        var paare = hier.Where(p => p.Value.Y > -.4f && dort.ContainsKey(p.Key)).Select(p => (Kopf: p.Value, Koerper: dort[p.Key])).ToList();
        if (paare.Count < 100) throw new InvalidDataException($"{daten.Datei}: nur {paare.Count} gemeinsame Punkte mit {daten.Vorlage}, der Kopf lässt sich nicht aufsetzen");
        var raum = Transform3D.Identity;
        // Zweimal: Einzelne falsch gepaarte Punkte fallen nach der ersten Runde heraus.
        for (int runde = 0; runde < 2; runde++)
        {
            Vector3 Mitte(Func<(Vector3 Kopf, Vector3 Koerper), Vector3> wert) => paare.Aggregate(Vector3.Zero, (m, p) => m + wert(p)) / paare.Count;
            var (a, b) = (Mitte(p => p.Kopf), Mitte(p => p.Koerper));
            float mass = paare.Sum(p => (p.Kopf - a).Dot(p.Koerper - b)) / paare.Sum(p => (p.Kopf - a).LengthSquared());
            raum = new(Basis.FromScale(Vector3.One * mass), b - a * mass);
            var rest = paare.Select(p => (raum * p.Kopf).DistanceTo(p.Koerper)).ToArray();
            float grenze = Mathf.Max(.0005f, rest.Order().ElementAt(rest.Length / 2) * 4);
            if (runde == 0) paare = paare.Where((_, i) => rest[i] <= grenze).ToList();
            else GD.Print($"[editorfigur] {daten.Datei}: Kopfmaß {mass:F5} aus {paare.Count} Punkten, Rest höchstens {rest.Max() * 1000:F2} mm");
        }
        return raum;
    }

    // Flächen des Körpers: Haut, Hautstreifen am Wäscherand, Hose und Brusttuch.
    private static bool IstHaut(BaseMaterial3D? m) => m != null && !m.ResourceName.EndsWith("_Hose", StringComparison.Ordinal) && !m.ResourceName.EndsWith("_Brusttuch", StringComparison.Ordinal);

    private void Hautwerte(ShaderMaterial neu, BaseMaterial3D original)
    {
        neu.SetShaderParameter("normal_bild", original.NormalTexture);
        neu.SetShaderParameter("rauheit", original.Roughness);
        neu.SetShaderParameter("hautbezug_oklab", Daten.Hautbezug);
        neu.SetShaderParameter("haut_saum", original.ResourceName.EndsWith("_Saum", StringComparison.Ordinal));
    }

    private ShaderMaterial? Hautstoff(BaseMaterial3D? original)
    {
        if (!IstHaut(original)) return null;
        var neu = new ShaderMaterial { Shader = GD.Load<Shader>(EditorKoepfe.HautShader) };
        neu.SetShaderParameter("albedo_bild", original!.AlbedoTexture);
        neu.SetShaderParameter("hat_normal_bild", original.NormalTexture != null);
        Hautwerte(neu, original);
        return neu;
    }

    /// <summary>
    /// Setzt den Editor-Kopf auf den Hals dieses Körpers. Danach zeigt <see cref="Kopf"/> das gemeinsame Netz, vom alten Kopfnetz bleiben nur Mundraum und Lidränder sichtbar.
    /// </summary>
    /// <param name="kopf">Name der Kopfform („mensch_m3“).</param>
    /// <param name="editorkopf">Netz „…_Kopf“ des geladenen Editor-Kopfs.</param>
    /// <param name="haut">Sein Hautmaterial. Es bleibt dasselbe Objekt, damit Haaransatz und Hautfarbe weiter daran hängen.</param>
    internal void KopfAufsetzen(string kopf, MeshInstance3D editorkopf, ShaderMaterial haut)
    {
        var quelle = (ArrayMesh)editorkopf.Mesh;
        var bindung = (Skin)_kopfBindung.Duplicate();
        for (int i = 0; i < bindung.GetBindCount(); i++) bindung.SetBindPose(i, bindung.GetBindPose(i) * _kopfraum);
        foreach (int _ in Hals.Rechnen(kopf, quelle)) { }
        (_kopfKleid, _kopfWaesche) = (Fertig[(kopf, Daten.Datei, true)], Fertig[(kopf, Daten.Datei, false)]);
        var werte = Enumerable.Range(0, quelle.GetBlendShapeCount()).Select(editorkopf.GetBlendShapeValue).ToArray();
        Kopf.Mesh = _stadt ? _kopfKleid : _kopfWaesche;
        Kopf.Skin = bindung;
        haut.SetShaderParameter("ecken_toenung", Kopftoenung != null);
        haut.SetShaderParameter("hals_an", true);
        haut.SetShaderParameter("hals_bild", _halsbild);
        haut.SetShaderParameter("hals_bezug_oklab", Daten.Hautbezug);
        Kopf.SetSurfaceOverrideMaterial(0, haut);
        for (int i = 0; i < werte.Length; i++) Kopf.SetBlendShapeValue(i, werte[i]);
        // Mundraum und Lidränder bleiben am alten Netz, sie hängen ganz am Kopf. Nur seine Haut verschwindet.
        editorkopf.SetSurfaceOverrideMaterial(0, _ohneHaut ??= new ShaderMaterial { Shader = new Shader
            { Code = "shader_type spatial; render_mode unshaded, shadows_disabled; void vertex() { POSITION = vec4(2., 2., 2., 1.); }" } });
        KleidungSetzen(_stadt);
    }

    // Kleidung und Wäsche binden den Hals verschieden. Jedes Paar aus Kopf und Hals wird nur einmal gerechnet, bis eine neue Tönung kommt.
    private static readonly Dictionary<(string Kopf, string Koerper, bool Kleid), ArrayMesh> Fertig = new();
    private static Func<string, Vector3, Color>? _kopftoenung;
    private ArrayMesh? _kopfKleid, _kopfWaesche; // festgehalten, denn eine neue Tönung leert den Vorrat

    /// <summary>Beide Netze dieses Kopfs liegen mit der heutigen Tönung bereit.</summary>
    internal bool KopfBereit(string kopf) => Fertig.ContainsKey((kopf, Daten.Datei, true)) && Fertig.ContainsKey((kopf, Daten.Datei, false));

    /// <summary>Vergisst alle fertigen Köpfe, sobald die letzte Vorschau mit Körper weg ist (Editor, Porträt der Leiste). Jeder hält zwei Netze mit sämtlichen Formen.</summary>
    internal static void VorratLeeren() => Fertig.Clear();

    /// <summary>
    /// Was ein Kopf vom Körper braucht. Nur Netze, kein Knoten: Der Aufbau darf weiterlaufen, wenn die Figur inzwischen weg ist.
    /// </summary>
    internal sealed record Halsnetze(Zeile Daten, Transform3D Kopfraum, ArrayMesh Kragen, ArrayMesh Waesche, int Brust, HashSet<int> Schultern)
    {
        /// <summary>Rechnet die zwei gemeinsamen Netze dieses Kopfs vor, soweit sie fehlen. Jeder Schritt ist ein Teil der Arbeit, siehe <see cref="Aufbau"/>.</summary>
        internal IEnumerable<int> Rechnen(string kopf, ArrayMesh editorkopf)
        {
            Kopfquelle? quelle = null;
            foreach (bool kleid in new[] { true, false })
            {
                if (Fertig.ContainsKey((kopf, Daten.Datei, kleid))) continue;
                if (quelle == null)
                {
                    quelle = new(editorkopf);
                    yield return 0;
                }
                Fertig[(kopf, Daten.Datei, kleid)] = Verbinden(Kopfraum, quelle, kleid ? Kragen : Waesche, kopf, kleid ? this : null);
                yield return 0;
            }
        }
    }

    /// <summary>Nur für Prüfbilder der Ladeanzeige (<c>--editorprobe=laden</c>): So viele ms wartet jeder Aufbau vor dem ersten Schritt.</summary>
    internal static int ProbePause;

    internal Halsnetze Hals
    {
        get
        {
            string Knochen(int i) => _kopfBindung.GetBindBone(i) >= 0 ? _sk.GetBoneName(_kopfBindung.GetBindBone(i)) : _kopfBindung.GetBindName(i);
            var namen = Enumerable.Range(0, _kopfBindung.GetBindCount()).Select(Knochen).ToList();
            return new(Daten, _kopfraum, _kragenkopf, _figur.Kopfnetz, namen.IndexOf("spine_03"),
                Enumerable.Range(0, namen.Count).Where(i => namen[i].StartsWith("clavicle_", StringComparison.Ordinal) || namen[i].StartsWith("upperarm_", StringComparison.Ordinal)).ToHashSet());
        }
    }

    /// <summary>
    /// Die eine Stelle für eine Tönung je Kopf: Faktor auf das gemalte Kopfbild an diesem Punkt (Kopfraum), vor dem Umfärben. Die im Editor
    /// gewählte Hautfarbe bleibt damit das Ziel. Vorgabe null heißt keine Tönung. Die Werte kommen später aus einer gemeinsamen Datei für
    /// Stadt, Räume, Porträt und Editor (RM-3). Ein neuer Wert gilt auch für schon gezeigte Köpfe.
    /// </summary>
    internal static Func<string, Vector3, Color>? Kopftoenung
    {
        get => _kopftoenung;
        set
        {
            _kopftoenung = value;
            Fertig.Clear();
        }
    }

    /// <summary>Anteil des Körperhalses: oben am Kopf 0, an der Naht zum Rumpf 1. Das vorspringende Kinn gehört ganz zum Kopf (wie kopf_hals.gdshaderinc).</summary>
    internal static float Halsanteil(Vector3 p)
    {
        float kinn = Mathf.SmoothStep(.50f, .80f, p.Z) * Mathf.SmoothStep(-1.05f, -.86f, p.Y);
        return 1 - Mathf.Max(Mathf.SmoothStep(-.86f, -.38f, p.Y), kinn);
    }

    // Haut des Editor-Kopfs samt allen Formen, einmal ausgelesen für beide Netze.
    private sealed class Kopfquelle
    {
        internal readonly ArrayMesh Netz;
        internal readonly Vector3[] Punkte, Normalen;
        internal readonly Vector2[] Uv;
        internal readonly (Vector3[] Punkte, Vector3[] Normalen)[] Formen;

        internal Kopfquelle(ArrayMesh netz)
        {
            Netz = netz;
            using var a = netz.SurfaceGetArrays(0);
            (Punkte, Normalen, Uv) = (a[(int)A.Vertex].AsVector3Array(), a[(int)A.Normal].AsVector3Array(), a[(int)A.TexUV].AsVector2Array());
            Formen = netz.SurfaceGetBlendShapeArrays(0).Select(f => (f[(int)A.Vertex].AsVector3Array(), f[(int)A.Normal].AsVector3Array())).ToArray();
        }
    }

    // Ecken und Dreiecke der Haut kommen vom Körperkopf, dessen Rand genau auf dem Rumpf liegt. Form und Mimik kommen vom Editor-Kopf,
    // zugeordnet über die gemeinsamen UV. Alles bleibt im Kopfraum, damit Bart und Haaransatz ihre Maße behalten. Den Maßstab trägt die Bindung.
    private static ArrayMesh Verbinden(Transform3D kopfraum, Kopfquelle quelle, ArrayMesh koerper, string kopf, Halsnetze? kragen)
    {
        var editor = quelle.Netz;
        var netz = new ArrayMesh { BlendShapeMode = editor.BlendShapeMode };
        for (int k = 0; k < editor.GetBlendShapeCount(); k++) netz.AddBlendShape(editor.GetBlendShapeName(k));
        bool absolut = editor.BlendShapeMode == Mesh.BlendShapeMode.Normalized;

        using var b = koerper.SurfaceGetArrays(0);
        var (ev, en, eu) = (quelle.Punkte, quelle.Normalen, quelle.Uv);
        var (v, n, u) = (b[(int)A.Vertex].AsVector3Array(), b[(int)A.Normal].AsVector3Array(), b[(int)A.TexUV].AsVector2Array());
        const float Raster = 5000f;
        static (int, int) Feld(Vector2 p) => (Mathf.RoundToInt(p.X * Raster), Mathf.RoundToInt(p.Y * Raster));
        var felder = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < eu.Length; i++)
        {
            if (!felder.TryGetValue(Feld(eu[i]), out var liste)) felder[Feld(eu[i])] = liste = [];
            liste.Add(i);
        }
        var zurueck = kopfraum.AffineInverse();
        var paar = new int[v.Length];
        var hals = new float[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var q = zurueck * v[i];
            hals[i] = Halsanteil(q);
            paar[i] = -1;
            float beste = float.PositiveInfinity;
            var (fx, fy) = Feld(u[i]);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (felder.TryGetValue((fx + dx, fy + dy), out var liste))
                    foreach (int j in liste)
                        // Gespiegelte Lider teilen sich UV, dort entscheidet die Lage.
                        if (eu[j].DistanceSquaredTo(u[i]) < 1e-7f && ev[j].DistanceSquaredTo(q) is var d && d < beste) (beste, paar[i]) = (d, j);
            // Eingesetzte Randecken gibt es nur im Körper.
            if (paar[i] < 0) hals[i] = 1;
            var (ort, normale) = paar[i] < 0 ? (q, n[i]) : (ev[paar[i]].Lerp(q, hals[i]), en[paar[i]].Lerp(n[i], hals[i]).Normalized());
            v[i] = ort;
            n[i] = normale;
        }
        using var daten = new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        foreach (var teil in new[] { A.Tangent, A.Color, A.TexUV, A.Bones, A.Weights, A.Index }) daten[(int)teil] = b[(int)teil];
        if (kragen != null) SchulternLoesen(daten, kopfraum, v, kragen);
        daten[(int)A.Vertex] = v;
        if (Kopftoenung is { } ton) daten[(int)A.Color] = Array.ConvertAll(v, p => ton(kopf, p));
        daten[(int)A.Normal] = n;
        daten[(int)A.TexUV2] = Array.ConvertAll(hals, h => new Vector2(h, 0));
        var formen = new Godot.Collections.Array<Godot.Collections.Array>();
        foreach (var (fv, fn) in quelle.Formen)
        {
            var (zv, zn) = (new Vector3[v.Length], new Vector3[v.Length]);
            for (int i = 0; i < v.Length; i++)
            {
                var (dv, dn) = (Vector3.Zero, Vector3.Zero);
                if (paar[i] is >= 0 and var j && hals[i] < 1)
                    (dv, dn) = ((fv[j] - (absolut ? ev[j] : Vector3.Zero)) * (1 - hals[i]), (fn[j] - (absolut ? en[j] : Vector3.Zero)) * (1 - hals[i]));
                (zv[i], zn[i]) = absolut ? (v[i] + dv, n[i] + dn) : (dv, dn);
            }
            var form = new Godot.Collections.Array();
            form.Resize((int)A.Max);
            form[(int)A.Vertex] = zv;
            form[(int)A.Normal] = zn;
            formen.Add(form);
        }
        int je = b[(int)A.Bones].AsInt32Array().Length / v.Length;
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, formen, flags: je == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0);

        return netz;
    }

    // Der Kragen hängt starr an der oberen Brust, der Hals darüber zum Teil an den Schlüsselbeinen. Sinken die Schultern in der Standhaltung,
    // zieht das den Hals über dem Kragen nach unten und außen: im Umriss eine Stufe. Über dem Kragen folgt er darum der Brust.
    // Am Rand zum Rumpf bleibt die Bindung, wie sie ist, sonst risse die Haut im Ausschnitt auf.
    private static void SchulternLoesen(Godot.Collections.Array daten, Transform3D kopfraum, Vector3[] v, Halsnetze kragen)
    {
        const float Ab = .008f, Bis = .025f;
        var index = daten[(int)A.Index].AsInt32Array();
        var (knochen, gewichte) = (daten[(int)A.Bones].AsInt32Array(), daten[(int)A.Weights].AsFloat32Array());
        static (int, int, int) Ort(Vector3 p) => (Mathf.RoundToInt(p.X * 2e3f), Mathf.RoundToInt(p.Y * 2e3f), Mathf.RoundToInt(p.Z * 2e3f));
        var kanten = new Dictionary<((int, int, int), (int, int, int)), (int Zahl, int Ecke)>();
        for (int d = 0; d < index.Length; d += 3)
            for (int j = 0; j < 3; j++)
            {
                var (a, b) = (Ort(v[index[d + j]]), Ort(v[index[d + (j + 1) % 3]]));
                var k = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                kanten[k] = (kanten.GetValueOrDefault(k).Zahl + 1, index[d + j]);
            }
        var rand = kanten.Values.Where(k => k.Zahl == 1).Select(k => v[k.Ecke]).ToArray();
        int je = knochen.Length / v.Length;
        for (int i = 0; i < v.Length; i++)
        {
            float schulter = 0;
            for (int k = i * je; k < (i + 1) * je; k++) if (kragen.Schultern.Contains(knochen[k])) schulter += gewichte[k];
            if (schulter <= 0) continue;
            float weit = rand.Min(p => p.DistanceTo(v[i])) * kopfraum.Basis.Scale.Y;
            float loesen = Mathf.SmoothStep(Ab, Bis, weit);
            if (loesen <= 0) continue;
            int platz = -1;
            for (int k = i * je; k < (i + 1) * je; k++)
            {
                if (kragen.Schultern.Contains(knochen[k])) gewichte[k] *= 1 - loesen;
                if (knochen[k] == kragen.Brust || platz < 0 && gewichte[k] < 1e-4f) platz = k;
            }
            // Ohne freien Platz trägt der stärkste übrige Knochen den Anteil mit.
            if (platz < 0) platz = Enumerable.Range(i * je, je).Where(k => !kragen.Schultern.Contains(knochen[k])).DefaultIfEmpty(i * je).MaxBy(k => gewichte[k]);
            else knochen[platz] = kragen.Brust;
            gewichte[platz] += schulter * loesen;
        }
        daten[(int)A.Bones] = knochen;
        daten[(int)A.Weights] = gewichte;
    }

    /// <summary>Stadtkleidung oder die Leinenwäsche, die der Körper darunter trägt.</summary>
    internal void KleidungSetzen(bool stadt)
    {
        _stadt = stadt;
        var rumpf = _figur.Rumpf;
        // Die Kleidung bindet an einen Knochen mehr. Netz und Bindung dürfen darum nie gemischt sein, auch nicht für einen Aufruf.
        rumpf.Mesh = null;
        rumpf.Skin = stadt ? _oberteilBindung : _figur.Hautbindung;
        rumpf.Mesh = stadt ? _oberteil : _figur.Haut;
        var stoffe = stadt ? _hautKleid : _hautWaesche;
        for (int i = 0; i < stoffe.Length; i++) rumpf.SetSurfaceOverrideMaterial(i, stoffe[i]);
        if (_kopfKleid != null) Kopf.Mesh = stadt ? _kopfKleid : _kopfWaesche;
        foreach (var teil in _figur.Kleid.Teile) teil.Visible = stadt;
    }

    /// <summary>Farben des Hauses für Gewand und Borten, siehe <see cref="Gewandfarbe"/>. Ändert nur die Stoffe, nichts wird neu geschneidert.</summary>
    internal void WappenSetzen(Reichsgilde.Core.Dynastie.Wappen wappen)
    {
        var (gewand, borte) = Gewandfarbe.Zu(wappen);
        foreach (var m in _hautKleid.Append(_rockstoff))
        {
            m?.SetShaderParameter("haupt", new Color(gewand.R, gewand.G, gewand.B));
            m?.SetShaderParameter("akzent", new Color(borte.R, borte.G, borte.B));
        }
    }

    internal void HautSetzen(Color farbe)
    {
        foreach (var m in _hautWaesche.Concat(_hautKleid).Concat(_handstoff)) m?.SetShaderParameter("zielfarbe", farbe);
    }

    /// <summary>
    /// Laufende Bewegung (<see cref="BewegungenSetzen"/>) oder Standhaltung der Stadt, darüber Atem und Kopfdrehung. Gibt die Lage des Kopfes gegenüber der Ruhelage zurück, im Raum des Elternknotens.
    /// </summary>
    /// <param name="kopfGrad">Nicken, Drehen und Neigen aus <see cref="KopfIdle"/> in Grad.</param>
    /// <param name="atem">−1 bis 1.</param>
    internal Transform3D Stellen(Vector3 kopfGrad, float atem, float dt)
    {
        bool bewegt = ClipStellen(dt);
        if (!bewegt)
            for (int i = 0; i < _figur.Stand.Length; i++) _sk.SetBonePose(i, _figur.Stand[i]);
        _sk.SetBonePoseRotation(_brust, _sk.GetBonePoseRotation(_brust) * new Quaternion(Vector3.Right, Mathf.DegToRad(1.25f) * atem));
        var eltern = _sk.GetBoneGlobalPose(_sk.GetBoneParent(_kopfKnochen));
        var lage = _sk.GetBoneGlobalPose(_kopfKnochen);
        lage.Basis = Basis.FromEuler(kopfGrad * (Mathf.Pi / 180)) * lage.Basis;
        _sk.SetBonePoseRotation(_kopfKnochen, (eltern.Basis.Inverse() * lage.Basis).Orthonormalized().GetRotationQuaternion());
        if (bewegt) _figur.Kleid.Bewegen(dt);
        else _figur.Kleid.Stehen(dt);
        var raum = Transform * _figur.Modell.Transform * Skelettlage();
        return raum * _sk.GetBoneGlobalPose(_kopfKnochen) * (Senkung * _kopfRuhe).AffineInverse() * raum.AffineInverse();
    }

    private Transform3D Skelettlage()
    {
        var lage = _sk.Transform;
        for (var k = _sk.GetParent(); k != _figur.Modell && k is Node3D n; k = k.GetParent()) lage = n.Transform * lage;
        return lage;
    }

    /// <summary>Stellt den Körper so auf, dass sein Kopf dort liegt, wo <paramref name="kopf"/> (Lage des Editor-Kopfs) ist.</summary>
    internal void Aufstellen(Transform3D kopf) => Transform = kopf * (_figur.Modell.Transform * Skelettlage() * Senkung * _kopfraum).AffineInverse();

    /// <summary>Scheitel und Sohle in cm im Raum des Elternknotens.</summary>
    internal (float Oben, float Unten) GrenzenCm => ((Transform * new Vector3(0, _hoehe + _figur.Mass.SchuhHub, 0)).Y * 100, Transform.Origin.Y * 100);
}
