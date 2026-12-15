using Godot;
using System.Text.Json;

namespace Reichsgilde;

/// <summary>
/// Die 3D-Vorschau des Kopfes im Charaktereditor: ein eigenes Fenster in die Welt (eigene <see cref="World3D"/>, volle Auflösung, nicht im Pixel-Look), ein Kopf in der
/// Mitte, zwei Lichter von vorn, Kamera davor. Mit gedrückter linker Maustaste drehen, Mausrad oder +/- zoomen; ist die Vorschau angewählt, drehen Pfeil links/rechts.
/// Farben, Lichter und Maße stehen im Thema (<see cref="EditorStil"/>).
/// <para>
/// Kopf: Dateien und Formschlüssel stehen in <c>game/daten/editor_koepfe.json</c> und <c>editor_formschluessel.json</c> (<see cref="EditorKoepfe"/>); fehlt ein Kopf, bleibt das Bild leer.
/// Die Hautfarbe geht über den Hautfarben-Shader des Kopfpakets (sonst als Tönung des Hautmaterials).
/// </para>
/// </summary>
public partial class KopfVorschau : SubViewportContainer
{
    private readonly SubViewport _fenster = new();
    private readonly Node3D _drehpunkt = new();
    private readonly Node3D _haltung = new();
    private readonly KopfIdle _idle = new(IdleOption());
    private readonly List<(MeshInstance3D Netz, int Index, Func<KopfPose, float> Wert)> _mimik = new();
    private MeshInstance3D? _hautNetz;
    private MeshInstance3D? _wimpern;
    private Action<float>? _kiefer;
    private KopfPose _pose;
    private readonly Camera3D _kamera = new() { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Height };
    private readonly KopfAusschnitt _ausschnitt = new(EditorStil.Mass("kopf_hoehe"), EditorStil.Mass("zoom_start"),
        EditorStil.Mass("zoom_nah"), EditorStil.Mass("zoom_fern"));
    private Node3D? _kopf;
    private bool _platzhalter;
    private float _gier, _neigung;
    private float _ueberstandCm;
    private Color _haut = Colors.White;
    private string _kopfName = "";
    private HaarBartKopf? _bart;

    public bool PlatzhalterAktiv => _platzhalter;

    public KopfVorschau()
    {
        Theme = EditorStil.Thema;
        Stretch = true;
        FocusMode = FocusModeEnum.All;
        CustomMinimumSize = new Vector2(EditorStil.Mass("vorschau_breite"), EditorStil.Mass("vorschau_hoehe"));
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _fenster.OwnWorld3D = true;
        _fenster.Msaa3D = Viewport.Msaa.Msaa4X;
        _fenster.HandleInputLocally = true;
        AddChild(_fenster);
        _fenster.AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = EditorStil.Farbe("vorschau_grund"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = EditorStil.Farbe("umgebung"),
            AmbientLightEnergy = 1f,
        } });
        _fenster.AddChild(_drehpunkt);
        _drehpunkt.AddChild(_haltung);
        _kamera.Position = new Vector3(0, 0, EditorStil.Mass("kamera_abstand") / 100f);
        ZoomSetzen(_ausschnitt.StartCm);
        _fenster.AddChild(_kamera);
        Licht(new Vector3(-28, -24, 0), EditorStil.Mass("licht_haupt") / 100f);
        Licht(new Vector3(-10, 40, 0), EditorStil.Mass("licht_fuell") / 100f);
    }

    private void Licht(Vector3 gradDrehung, float staerke) =>
        _fenster.AddChild(new DirectionalLight3D { RotationDegrees = gradDrehung, LightColor = EditorStil.Farbe("licht"), LightEnergy = staerke });

    /// <summary>
    /// Lädt den Kopf dieses Namens (Name der Kopfform im Kern, Dateien laut <see cref="EditorKoepfe"/>) und ersetzt den bisherigen. Fehlt er (keine Zeile, kein Modell), bleibt
    /// das Bild leer, der Grund steht im Protokoll und die Seite zeigt einen Hinweis – nur mit der Startoption <c>--editorregler=alle</c> steht ein Klotz da, damit sich Drehen
    /// und Zoom ohne Kopfpaket prüfen lassen. Gibt zurück, ob ein echtes Modell geladen ist.
    /// </summary>
    public bool KopfLaden(string name)
    {
        _bart?.Entfernen();
        BildEinpassen();
        _kopf?.QueueFree();
        _kopf = null;
        _mimik.Clear();
        _kiefer = null;
        _wimpern = null;
        _hautNetz = null;
        _haltung.Transform = Transform3D.Identity;
        _pose = default;
        _kopfName = name;
        _platzhalter = false;
        _hautMaterialien = new();
        var zeile = EditorKoepfe.Zeile(name);
        if (EditorKoepfe.Fehlt(name) is null && zeile is not null && GD.Load<PackedScene>(zeile.Modell) is { } szene && szene.Instantiate() is Node3D modell)
        {
            _kopf = modell;
            MimikBinden(modell, zeile.Modell);
            _hautMaterialien = HautShaderAnwenden(modell, zeile);
            EditorKoepfe.Abgleich(name, Formschluessel(), Editorgene.Where(g => EditorKoepfe.Form(g.Kennung) is null).Select(g => g.Kennung));
        }
        else if (EditorStil.ReglerOhneKopf)
        {
            _platzhalter = true;
            var klotz = new MeshInstance3D { Name = "Platzhalter", Mesh = new BoxMesh { Size = new Vector3(0.8f, 1f, 0.9f) }, MaterialOverride = new StandardMaterial3D() };
            _kopf = new Node3D();
            _kopf.AddChild(klotz);
        }
        else
        {
            _platzhalter = true;
            return false;
        }
        _haltung.AddChild(_kopf);
        Einpassen();
        HautSetzen(_haut);
        return !_platzhalter;
    }

    private static int IdleOption()
    {
        const string prefix = "--kopfidle=";
        var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
        return arg != null && int.TryParse(arg[prefix.Length..], out var probe) ? probe : -1;
    }

    private void MimikBinden(Node3D modell, string pfad)
    {
        // Einmal je Kopf auflösen. Auch Tränenrand, Wimpern und Lidschatten folgen der Haut.
        foreach (var m in Netze(modell))
        {
            void Binden(string name, Func<KopfPose, float> wert)
            {
                var i = m.FindBlendShapeByName(name);
                if (i >= 0) _mimik.Add((m, i, wert));
            }
            if (m.Name.ToString().EndsWith("_Kopf", StringComparison.Ordinal)) _hautNetz = m;
            // Bei diesen fünf v6-Netzen ziehen einzelne Wimpern beim Blinzeln quer über das Auge.
            // Nur die Wimpern ausblenden, die Lider selbst schließen ganz normal.
            if (m.Name.ToString() is "z_m1_Wimpern" or "z_m2_Wimpern" or "z_w1_Wimpern" or "z_w2_Wimpern" or "z_w3_Wimpern")
                _wimpern = m;
            else
            {
                Binden("eyeBlinkLeft", p => p.Lid);
                Binden("eyeBlinkRight", p => p.Lid);
            }
            Binden("eyeLookOutLeft", p => Math.Max(0, p.BlickX));
            Binden("eyeLookInRight", p => Math.Max(0, p.BlickX));
            Binden("eyeLookInLeft", p => Math.Max(0, -p.BlickX));
            Binden("eyeLookOutRight", p => Math.Max(0, -p.BlickX));
            Binden("eyeLookUpLeft", p => Math.Max(0, p.BlickY));
            Binden("eyeLookUpRight", p => Math.Max(0, p.BlickY));
            Binden("eyeLookDownLeft", p => Math.Max(0, -p.BlickY));
            Binden("eyeLookDownRight", p => Math.Max(0, -p.BlickY));
            Binden("jawOpen", p => p.Kiefer);
            Binden("mouthFunnel", p => p.Lippen);
            Binden("browOuterUpLeft", p => p.BrauenHoch + Math.Max(0, p.Braue));
            Binden("browOuterUpRight", p => p.BrauenHoch + Math.Max(0, -p.Braue));
            Binden("browInnerUp", p => p.Stirn);
            Binden("mouthLeft", p => Math.Max(0, p.MundX));
            Binden("mouthRight", p => Math.Max(0, -p.MundX));
            Binden("mouthSmileLeft", p => p.LaechelnLinks);
            Binden("mouthSmileRight", p => p.LaechelnRechts);
            Binden("eyeSquintLeft", p => p.EngeLinks);
            Binden("eyeSquintRight", p => p.EngeRechts);
            Binden("cheekSquintLeft", p => p.WangeLinks);
            Binden("cheekSquintRight", p => p.WangeRechts);
            foreach (var seite in new[] { "Left", "Right" })
            {
                Binden("noseSneer" + seite, p => p.Nase);
                Binden("mouthPress" + seite, p => p.Pressen);
                Binden("browDown" + seite, p => p.BrauenTief);
                Binden("mouthFrown" + seite, p => p.MundwinkelTief);
                Binden("eyeWide" + seite, p => p.Weite);
            }
        }

        if (_hautNetz is null)
            GD.PushWarning($"{pfad} enthält kein *_Kopf-Netz. Die Halskorrektur fehlt.");
        else if (!_hautNetz.Transform.IsEqualApprox(Transform3D.Identity))
            GD.PushWarning($"{pfad} hat eine lokale Transformation am *_Kopf-Netz. Die Halskorrektur setzt Identität voraus.");

        // Untere Zähne und Zunge hängen am Kiefer. Die v6o-Ohrkorrektur verwendet dieselben Kieferdaten wie v6.
        var sk = modell.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        if (sk is null) return;
        var id = sk.FindBone("Kiefer");
        if (id < 0) return;
        var datei = pfad.Replace("_kopf_v6o.glb", "_v6_kiefer.json").Replace("_kopf_v6.glb", "_v6_kiefer.json");
        if (datei == pfad || !Godot.FileAccess.FileExists(datei)) return;
        try
        {
            using var json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(datei));
            var offen = json.RootElement.GetProperty("anteile").GetProperty("jawOpen");
            static Vector3 Vektor(JsonElement v) => new(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
            // Kopfraum in das lokale System des Elternknochens umrechnen.
            var eltern = sk.GetBoneParent(id);
            var lokal = eltern < 0 ? Basis.Identity : sk.GetBoneGlobalRest(eltern).Basis.Inverse();
            var achse = (lokal * Vektor(offen.GetProperty("achse"))).Normalized();
            var weg = lokal * Vektor(offen.GetProperty("verschiebung"));
            var winkel = Mathf.DegToRad(offen.GetProperty("winkel_grad").GetSingle());
            var ruhe = sk.GetBoneRest(id);
            _kiefer = wert =>
            {
                sk.SetBonePosePosition(id, ruhe.Origin + weg * wert);
                sk.SetBonePoseRotation(id, new Quaternion(achse, winkel * wert) * ruhe.Basis.GetRotationQuaternion());
            };
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or FormatException)
        {
            GD.PushWarning($"[editor] Kieferdaten {datei} unlesbar: {e.Message}");
        }
    }

    public override void _Process(double delta)
    {
        if (_kopf is null || _platzhalter || !IsVisibleInTree()) return;
        var neu = _idle.Schritt(delta);
        if (neu == _pose) return;
        if (neu.Nicken != _pose.Nicken || neu.Gier != _pose.Gier || neu.Schraeg != _pose.Schraeg)
        {
            // Der Modellursprung ist das gemeinsame Gelenk von Kopf und Bartrahmen.
            _haltung.RotationDegrees = new Vector3(neu.Nicken, neu.Gier, neu.Schraeg);
            _haltung.Position = _kopf.Position - _haltung.Basis * _kopf.Position;
            var q = _haltung.Quaternion.Inverse();
            _hautNetz?.SetInstanceShaderParameter("hals_rueck", new Vector4(q.X, q.Y, q.Z, q.W));
        }
        foreach (var (netz, i, wert) in _mimik)
            if (wert(neu) != wert(_pose)) netz.SetBlendShapeValue(i, wert(neu));
        if (_wimpern != null && neu.Lid != _pose.Lid) _wimpern.Transparency = Math.Min(1, neu.Lid * 1.6f);
        if (neu.Kiefer != _pose.Kiefer) _kiefer?.Invoke(neu.Kiefer);
        _pose = neu;
    }

    /// <summary>Zeigt die gewählte Form, sofern der geladene Kopf sie unterstützt. Leer räumt auch das Haut-Decal ab.</summary>
    public void BartSetzen(string kennung, Color farbe)
    {
        if (_bart is null)
        {
            _bart = new HaarBartKopf { Name = "Bartrahmen" };
            _haltung.AddChild(_bart);
        }
        if (_kopf is null || _platzhalter || kennung.Length == 0)
        {
            _bart.Entfernen();
            BildEinpassen();
            return;
        }
        if (_bart.Kennung == kennung)
        {
            BartFarbeSetzen(farbe);
            return;
        }
        BartRahmenEinpassen();
        _bart.Bauen(_kopf, _kopfName, kennung, farbe);
        BildEinpassen();
    }

    /// <summary>Nur die Haarfarbe des Barts ändern (kein Neubau).</summary>
    public void BartFarbeSetzen(Color farbe) => _bart?.FarbeSetzen(farbe);

    /// <summary>Der Bart-Rahmen für Prüfungen und Messungen.</summary>
    public HaarBartKopf? Bart => _bart;

    /// <summary>Der Bart-Rahmen liegt wie das Kopfmodell, aber im Kopfraum der Werkstatt (Meter, Modell dort mit 0,1): Maßstab des Kopfes mal zehn.</summary>
    private void BartRahmenEinpassen()
    {
        if (_bart is null || _kopf is null) return;
        _bart.Position = _kopf.Position;
        _bart.Scale = _kopf.Scale * HaarBartKopf.KopfraumFaktor;
    }

    private static IReadOnlyList<Reichsgilde.Core.Dynastie.GenVorlage> Editorgene => Reichsgilde.Core.Dynastie.Kopfkatalog.Editorgene(Reichsgilde.Core.Dynastie.Erbgutvorlage.Standard);

    /// <summary>
    /// Hautfarben-Shader auf das Hautmaterial („…_Haut“ am Netz „…_Kopf“) und auf die Ohren (eigene Netze „…Ohr_L/R“, ohne Maske: alles Haut), wie im Kopfpaket beschrieben;
    /// gibt die Materialien zurück (leer ohne Shader, Maske oder Bezug). Bezug der Ohren: <c>hautbezug_ohr</c> der Zeile, sonst der des Kopfes.
    /// </summary>
    private static List<ShaderMaterial> HautShaderAnwenden(Node modell, KopfZeile zeile)
    {
        var liste = new List<ShaderMaterial>();
        if (zeile.Hautbezug.Length != 3 || !ResourceLoader.Exists(EditorKoepfe.HautShader) || !ResourceLoader.Exists(zeile.Hautmaske)) return liste;
        var shader = GD.Load<Shader>(EditorKoepfe.HautShader);
        var maske = GD.Load<Texture2D>(zeile.Hautmaske);
        var ohrBezug = zeile.HautbezugOhr.Length == 3 ? zeile.HautbezugOhr : zeile.Hautbezug;
        foreach (var n in modell.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh is null) continue;
            var name = mi.Name.ToString();
            var kopf = name.EndsWith("_Kopf", StringComparison.Ordinal);
            var ohr = name.Contains("ohr_", StringComparison.OrdinalIgnoreCase);
            if (!kopf && !ohr) continue;
            for (var s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                if (mi.Mesh.SurfaceGetMaterial(s) is not BaseMaterial3D alt) continue;
                if (kopf && !alt.ResourceName.EndsWith("_Haut", StringComparison.Ordinal)) continue;
                var bezug = kopf ? zeile.Hautbezug : ohrBezug;
                var m = new ShaderMaterial { Shader = shader };
                m.SetShaderParameter("albedo_bild", alt.AlbedoTexture);
                if (kopf) m.SetShaderParameter("hautmaske", maske);
                m.SetShaderParameter("rauheit", alt.Roughness);
                if (alt.NormalEnabled && alt.NormalTexture is not null)
                {
                    m.SetShaderParameter("normal_bild", alt.NormalTexture);
                    m.SetShaderParameter("normal_staerke", alt.NormalScale);
                    m.SetShaderParameter("hat_normal_bild", true);
                }
                m.SetShaderParameter("hautbezug_oklab", new Vector3(bezug[0], bezug[1], bezug[2]));
                m.SetShaderParameter("lippen_anteil", EditorKoepfe.LippenAnteil);
                mi.SetSurfaceOverrideMaterial(s, m);
                liste.Add(m);
                if (kopf) break;
            }
        }
        return liste;
    }

    private List<ShaderMaterial> _hautMaterialien = new();

    /// <summary>Alle Blend-Shape-Namen am Kopf (über alle Netze).</summary>
    private List<string> Formschluessel()
    {
        var namen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var m in Netze(_kopf))
            if (m.Mesh is ArrayMesh am)
                for (var i = 0; i < am.GetBlendShapeCount(); i++)
                    namen.Add(am.GetBlendShapeName(i).ToString());
        return namen.ToList();
    }

    /// <summary>Bringt den Kopf auf die Höhe aus dem Thema (<c>kopf_hoehe</c>, cm) und seine Mitte in den Drehpunkt.</summary>
    private void Einpassen()
    {
        if (_kopf is null) return;
        _kopf.Scale = Vector3.One;
        _kopf.Position = Vector3.Zero;
        var kasten = Umfang(_kopf, Transform3D.Identity);
        if (kasten is not { } box || box.Size.Y <= 0.0001f) return;
        var faktor = EditorStil.Mass("kopf_hoehe") / 100f / box.Size.Y;
        _kopf.Scale = Vector3.One * faktor;
        _kopf.Position = -(box.Position + box.Size / 2f) * faktor;
        BartRahmenEinpassen();
    }

    private static Aabb? Umfang(Node knoten, Transform3D bisher)
    {
        Aabb? summe = null;
        var hier = bisher;
        if (knoten is Node3D n3) hier = bisher * n3.Transform;
        if (knoten is MeshInstance3D mi && mi.Mesh is not null)
        {
            summe = hier * mi.Mesh.GetAabb();
        }
        foreach (var kind in knoten.GetChildren())
            if (Umfang(kind, hier) is { } teil)
                summe = summe is { } s ? s.Merge(teil) : teil;
        return summe;
    }

    private IEnumerable<MeshInstance3D> Netze(Node? wurzel)
    {
        if (wurzel is null) yield break;
        if (wurzel is MeshInstance3D mi) yield return mi;
        foreach (var kind in wurzel.GetChildren())
            foreach (var m in Netze(kind))
                yield return m;
    }

    /// <summary>Ob der Kopf mindestens einen dieser Formschlüssel (Blend Shapes) hat.</summary>
    public bool HatFormschluessel(IEnumerable<string> namen) => namen.Any(n => Netze(_kopf).Any(m => m.FindBlendShapeByName(n) >= 0));

    /// <summary>
    /// Stellt Formschlüssel ein: <paramref name="form"/> −1…1 (Volksmittel des Gens = 0, Gen 0 = −1, Gen 255 = +1, schon mit der Grenze des Reglers verrechnet). Derselbe Wert geht auf jedes
    /// Netz, das den Formschlüssel hat (Augen, Lider, Wimpern, Zähne und Zunge wandern mit). Godot lässt Werte über ±1 zu, darum wird hier begrenzt.
    /// </summary>
    public void FormSetzen(IEnumerable<string> namen, float form)
    {
        form = Math.Clamp(form, -1f, 1f);
        foreach (var name in namen)
            foreach (var m in Netze(_kopf))
                if (m.FindBlendShapeByName(name) is var i and >= 0)
                    m.SetBlendShapeValue(i, form);
    }

    /// <summary>Die Hautfarbe: mit dem Hautfarben-Shader des Kopfpakets (Zielfarbe in sRGB, Stärke 1), sonst als Tönung des Hautmaterials.</summary>
    public void HautSetzen(Color farbe)
    {
        _haut = farbe;
        if (_hautMaterialien.Count > 0)
        {
            foreach (var m in _hautMaterialien)
            {
                m.SetShaderParameter("zielfarbe", farbe);
                m.SetShaderParameter("staerke", 1f);
            }
            return;
        }
        foreach (var m in Netze(_kopf))
        {
            if (_platzhalter && m.MaterialOverride is StandardMaterial3D platz) { platz.AlbedoColor = farbe; continue; }
            for (var s = 0; s < (m.Mesh?.GetSurfaceCount() ?? 0); s++)
            {
                if (m.GetActiveMaterial(s) is not StandardMaterial3D mat) continue;
                var name = mat.ResourceName.ToLowerInvariant();
                if (!name.EndsWith("haut", StringComparison.Ordinal) && !name.Contains("skin")) continue;
                var eigen = (StandardMaterial3D)mat.Duplicate();
                eigen.AlbedoColor = farbe;
                m.SetSurfaceOverrideMaterial(s, eigen);
            }
        }
    }

    /// <summary>Bei längeren Bärten die Vorschau nach unten erweitern. Ein Farbwechsel lässt den Zoom stehen.</summary>
    private void BildEinpassen()
    {
        var unten = _bart?.Unterkante is { } y ? (_bart.Position.Y + y * _bart.Scale.Y) * 100f : (float?)null;
        var ueberstand = _ausschnitt.UeberstandCm(unten);
        if (ueberstand == _ueberstandCm) return;
        _ueberstandCm = ueberstand;
        ZoomSetzen(_ausschnitt.StartCm + ueberstand);
    }

    /// <summary>Ansicht für Prüfbilder: Drehung in Grad und sichtbare Höhe in cm (0 = unverändert).</summary>
    public void AnsichtSetzen(float gierGrad, int bildhoeheCm = 0)
    {
        _gier = Mathf.DegToRad(gierGrad);
        if (bildhoeheCm > 0) ZoomSetzen(bildhoeheCm);
        Drehen();
    }

    private void ZoomSetzen(float hoeheCm)
    {
        var (hoehe, mitte) = _ausschnitt.ZoomCm(hoeheCm, _ueberstandCm);
        _kamera.Size = hoehe / 100f;
        _kamera.Position = new Vector3(0, mitte / 100f, _kamera.Position.Z);
    }

    private void Zoomen(bool naeher) => ZoomSetzen(_kamera.Size * 100f * (naeher ? 0.92f : 1.08f));

    private void Drehen() => _drehpunkt.Rotation = new Vector3(_neigung, _gier, 0);

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseMotion m when (m.ButtonMask & MouseButtonMask.Left) != 0:
                var grad = EditorStil.Mass("maus_empfindlichkeit") / 100f;
                _gier += Mathf.DegToRad(m.Relative.X * grad);
                var grenze = Mathf.DegToRad(EditorStil.Mass("neigung_max"));
                _neigung = Math.Clamp(_neigung + Mathf.DegToRad(m.Relative.Y * grad), -grenze, grenze);
                Drehen();
                AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true } b when b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown:
                Zoomen(b.ButtonIndex == MouseButton.WheelUp);
                AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                GrabFocus();
                break;
            case InputEventKey { Pressed: true } k when k.Keycode is Key.Left or Key.Right:
                _gier += Mathf.DegToRad(k.Keycode == Key.Left ? -8f : 8f);
                Drehen();
                AcceptEvent();
                break;
            case InputEventKey { Pressed: true } k when k.Keycode is Key.Plus or Key.Equal or Key.KpAdd or Key.Minus or Key.KpSubtract:
                Zoomen(k.Keycode is not (Key.Minus or Key.KpSubtract));
                AcceptEvent();
                break;
        }
    }
}
