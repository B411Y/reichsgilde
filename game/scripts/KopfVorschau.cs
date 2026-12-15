using Godot;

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

    private ShaderMaterial? _kopfhaut;

    // Die Form gehört nur zur Vorschau. Die Haarfarbe kommt aus den vorhandenen Genen.
    private static System.Text.Json.JsonDocument? _frisuren;
    private Node3D? _frisur;
    private string _form = "";
    private float? _haarUnten;
    private float _haarObenCm, _zugabeCm;

    private static System.Text.Json.JsonDocument? Frisuren()
    {
        if (_frisuren is not null) return _frisuren;
        try
        {
            return _frisuren = System.Text.Json.JsonDocument.Parse(
                Godot.FileAccess.GetFileAsString("res://daten/haar_frisuren.json"));
        }
        catch (System.Text.Json.JsonException fehler)
        {
            GD.PushWarning($"[haar] Frisurenkatalog fehlt oder ist unlesbar. {fehler.Message}");
            return null;
        }
    }

    public static IEnumerable<(string Id, string Name)> FrisurenFuer(string gruppe)
    {
        if (Frisuren() is not { } daten ||
            !daten.RootElement.GetProperty("formen").TryGetProperty(gruppe, out var formen)) yield break;
        foreach (var form in formen.EnumerateObject()) yield return (form.Name, form.Value.GetString()!);
    }

    private void FrisurAbnehmen()
    {
        if (_frisur is not null)
        {
            _drehpunkt.RemoveChild(_frisur);
            _frisur.Free();
            _frisur = null;
        }
        _form = "";
        _haarUnten = null;
        _haarObenCm = 0;
    }

    public void HaarfarbeSetzen(Color farbe) => _frisur?.Call("farbe_setzen", farbe);

    // Der Cache ist je Datenstand und Kopf getrennt, auch wenn vier Köpfe dieselben Quellen verwenden.
    private static bool KopfhaarBereit(string ordner, string skalp, string id, string cache)
    {
        if (DirAccess.MakeDirRecursiveAbsolute(cache) != Error.Ok) return false;
        string tfx = cache + "/" + id + ".tfx", anker = cache + "/" + id + ".anker";
        if (Godot.FileAccess.FileExists(tfx) && Godot.FileAccess.FileExists(anker)) return true;

        static void Ablegen(string pfad, byte[] daten)
        {
            using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Write);
            if (datei is null || !datei.StoreBuffer(daten)) throw new System.IO.IOException(pfad);
        }
        try
        {
            byte[] Lesen(string name) => HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(ordner + name + ".gz"));
            var straehnen = Lesen(id + ".tfx");
            var dreiecke = HaarAnpassung.Einpassen(straehnen, Lesen(skalp));
            Ablegen(tfx, straehnen);
            Ablegen(anker, dreiecke);
            return true;
        }
        catch (Exception fehler) when (fehler is System.IO.IOException or System.IO.InvalidDataException)
        {
            GD.PushWarning($"[haar] {skalp} {id} – {fehler.Message}");
            return false;
        }
    }

    public bool FrisurSetzen(string id, Color farbe)
    {
        if (id == _form)
        {
            HaarfarbeSetzen(farbe);
            return true;
        }
        FrisurAbnehmen();
        BildEinpassen();
        if (id.Length == 0) return true;
        if (_kopf is null || _platzhalter || _kopfhaut is null || !HaarBartKopf.TressfxDa ||
            Frisuren() is not { } daten ||
            !daten.RootElement.GetProperty("koepfe").TryGetProperty(_kopfName, out var eintrag) ||
            !eintrag.GetProperty("unterkante").TryGetProperty(id, out var unten)) return false;

        var ordner = eintrag.GetProperty("ordner").GetString()!;
        var skalp = eintrag.GetProperty("skalp").GetString()!;
        var cache = $"user://haar_cache/{daten.RootElement.GetProperty("datenstand").GetInt32()}/{_kopfName}";
        if (!KopfhaarBereit(ordner, skalp, id, cache)) return false;
        if (GD.Load<GDScript>("res://scripts/HaarBart.gd").New().AsGodotObject() is not Node3D haar) return false;
        haar.Name = "Kopfhaar";
        haar.Position = _kopf.Position;
        haar.Scale = _kopf.Scale * HaarBartKopf.KopfraumFaktor;
        _drehpunkt.AddChild(haar);
        if (!haar.Call("frisur_bauen", ordner, cache, skalp, id, _kopfhaut, farbe).AsBool())
        {
            _drehpunkt.RemoveChild(haar);
            haar.Free();
            return false;
        }
        _frisur = haar;
        _form = id;
        var oben = daten.RootElement.GetProperty("oberkante").GetProperty(id).GetSingle();
        _haarObenCm = (haar.Position.Y + oben * haar.Scale.Y) * 100f;
        _haarUnten = (haar.Position.Y + unten.GetSingle() * haar.Scale.Y) * 100f;
        BildEinpassen();
        return true;
    }

    public bool PlatzhalterAktiv => _platzhalter;

    public KopfVorschau()
    {
        Theme = EditorStil.Thema;
        Stretch = true;
        FocusMode = FocusModeEnum.All;
        CustomMinimumSize = new Vector2(EditorStil.Mass("vorschau_breite"), EditorStil.Mass("vorschau_hoehe"));
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _fenster.OwnWorld3D = true;
        _fenster.SetMeta("kopfeditor", true);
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
        FrisurAbnehmen();
        _kopfhaut = null;
        _bart?.Entfernen();
        BildEinpassen();
        _kopf?.QueueFree();
        _kopf = null;
        _kopfName = name;
        _platzhalter = false;
        _hautMaterialien = new();
        var zeile = EditorKoepfe.Zeile(name);
        if (EditorKoepfe.Fehlt(name) is null && zeile is not null && GD.Load<PackedScene>(zeile.Modell) is { } szene && szene.Instantiate() is Node3D modell)
        {
            _kopf = modell;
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
        _drehpunkt.AddChild(_kopf);
        Einpassen();
        HautSetzen(_haut);
        return !_platzhalter;
    }

    /// <summary>Zeigt die gewählte Form, sofern der geladene Kopf sie unterstützt. Leer räumt auch das Haut-Decal ab.</summary>
    public void BartSetzen(string kennung, Color farbe)
    {
        if (_bart is null)
        {
            _bart = new HaarBartKopf { Name = "Bartrahmen" };
            _drehpunkt.AddChild(_bart);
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
    private List<ShaderMaterial> HautShaderAnwenden(Node modell, KopfZeile zeile)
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
                if (kopf) { _kopfhaut = m; break; }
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
        var ueberstand = Math.Max(_ausschnitt.UeberstandCm(unten), _ausschnitt.UeberstandCm(_haarUnten));
        // Hohe Knoten und Locken brauchen auch oben Platz. Den Zoom beim Farbwechsel erhalten.
        var zugabe = Math.Max(0f, 2 * (_haarObenCm + 1.5f) - _ausschnitt.StartCm);
        if (ueberstand == _ueberstandCm && zugabe == _zugabeCm) return;
        _zugabeCm = zugabe;
        _ueberstandCm = ueberstand;
        ZoomSetzen(_ausschnitt.StartCm + ueberstand + _zugabeCm);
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

    // Nur für Prüfläufe (--editorbewegung): der Kopf bewegt sich selbst, damit Haar- und Bartphysik ohne Maus zu sehen ist.
    private string _bewegung = "";
    private double _bewegungZeit;

    /// <summary><c>drehen</c>, <c>nicken</c>, <c>gehen</c> oder <c>ablauf</c> (2 s Ruhe, Drehen ±45°, Nicken ±18°, Gehen, 3 s Ruhe); leer = aus.</summary>
    public void BewegungSetzen(string art)
    {
        _bewegung = art;
        _bewegungZeit = 0;
        SetProcess(art.Length > 0);
    }

    public override void _Process(double delta)
    {
        if (_bewegung.Length == 0) return;
        _bewegungZeit += delta;
        var t = _bewegungZeit;
        if (_bewegung == "ablauf") t = t % 11.0;
        float gier = _gier, neigung = _neigung;
        var versatz = Vector3.Zero;
        bool Phase(string name, double von, double bis) => _bewegung == name || (_bewegung == "ablauf" && t >= von && t < bis);
        double Lauf(double von, double bis) => _bewegung == "ablauf" ? (t - von) / (bis - von) : (_bewegungZeit % 2.0) / 2.0;
        if (Phase("drehen", 2, 4)) gier = Mathf.DegToRad(-45f + 90f * (float)(0.5 - 0.5 * Math.Cos(Math.PI * Lauf(2, 4))));
        else if (_bewegung == "ablauf" && t >= 4 && t < 6) gier = Mathf.DegToRad(45f);
        else if (_bewegung == "ablauf" && t >= 6) gier = Mathf.DegToRad(45f);
        if (Phase("nicken", 4, 6)) neigung = Mathf.DegToRad(18f * (float)Math.Sin(2 * Math.PI * Lauf(4, 6)));
        if (Phase("gehen", 6, 8))
        {
            var l = 2 * Math.PI * Lauf(6, 8) * 2; // zwei Schritte in 2 s
            versatz = new Vector3(0.012f * (float)Math.Sin(l / 2), 0.014f * (float)Math.Abs(Math.Sin(l)), 0);
        }
        _drehpunkt.Rotation = new Vector3(neigung, gier, 0);
        _drehpunkt.Position = versatz;
    }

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
