using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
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
    private bool _formNeu; // Gesichtsregler bewegt, der Bart zieht im nächsten Bild nach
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

    internal static string Haargruppe(Volk volk, Geschlecht geschlecht)
    {
        var g = geschlecht == Geschlecht.Frau ? "w" : "m";
        return volk == Volk.Mensch ? g : volk.ToString().ToLowerInvariant() + "_" + g;
    }

    internal static string FormFuer(string gruppe, int wert, bool editor = false) =>
        Frisuren() is { } k ? Frisurwahl.Form(k.RootElement, gruppe, wert, editor) : "";

    internal static IEnumerable<(string Id, string Name)> Auswahl(string gruppe) =>
        Frisuren() is { } k ? Frisurwahl.Alle(k.RootElement, gruppe) : [];

    internal static bool ProbeRuheform; // nur Prüfläufe (--portraetprobe=wuchs:)
    internal bool Ruheform { get; set; } = !HaarBartKopf.TressfxDa;

    // Pro Kopf und Form teilen sich Editor, Porträt und Innenraum nur die Ruheform.
    private static System.Text.Json.JsonDocument? _frisuren;
    private Node3D? _frisur;
    private string _form = "";
    private float? _haarUnten;
    private float _haarObenCm, _zugabeCm;

    internal static System.Text.Json.JsonDocument? Frisuren()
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
            _haltung.RemoveChild(_frisur);
            _frisur.Free();
            _frisur = null;
        }
        _form = "";
        _haarUnten = null;
        _haarObenCm = 0;
    }

    private Color _haarton = Colors.White, _bartton = Colors.White;
    private string _bartKennung = "";

    public void HaarfarbeSetzen(Color farbe)
    {
        _haarton = farbe;
        _frisur?.Call("farbe_setzen", farbe);
    }

    // Der Cache ist je Datenstand, Kopf und gekürztem Hals getrennt, auch wenn vier Köpfe dieselben Quellen verwenden.
    private static bool KopfhaarBereit(string ordner, string skalp, string id, string cache, System.Text.Json.JsonElement eintrag, Halskuerzung? hals)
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
            var ziel = eintrag.GetProperty("ordner").GetString()!;
            var netz = HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(ziel + skalp + ".gz"));
            var dreiecke = HaarAnpassung.Einpassen(straehnen, netz, ziel != ordner);
            hals?.StraehnenAnheben(straehnen);
            HaarRuhe.Setzen(straehnen, Koerperkapseln(eintrag, hals));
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

    /// <summary>Kapseln von Kopf und Körper, an denen das Haar anliegt. Auf einem Körper mit gekürztem Hals sitzen Schultern und Rücken näher am Kopf.</summary>
    internal static HaarKapsel[] Koerperkapseln(System.Text.Json.JsonElement kopf, Halskuerzung? hals) =>
        hals is { } h ? h.KapselnAnheben(HaarRuhe.Lesen(kopf)) : HaarRuhe.Lesen(kopf);

    private Halskuerzung? Hals => _figur is { } f ? Halskuerzung.Fuer(f.Daten.Datei) : null;

    public bool FrisurSetzen(string id, Color farbe)
    {
        if (id == _form)
        {
            HaarfarbeSetzen(farbe);
            return true;
        }
        FrisurAbnehmen();
        _haarton = farbe;
        if (_verdeckt)
        {
            _form = id; // das Bild steht still, FigurAbwarten setzt Haar und Bart am fertigen Kopf
            return true;
        }
        BildEinpassen();
        if (id.Length == 0) return true;
        if (_kopf is null || _platzhalter || _kopfhaut is null) return false;
        var lage = new Transform3D(Basis.FromScale(_kopf.Scale * HaarBartKopf.KopfraumFaktor), _kopf.Position);
        if (HaarAnlegen(_haltung, lage, _kopfName, id, _kopfhaut, farbe, _figur?.Daten.Kleid ?? "", Ruheform || ProbeRuheform, _figur != null ? _drehpunkt : null, Hals) is not { } haar) return false;
        if (ProbeOhneAnsatz) _kopfhaut.NextPass = _kopfhaut.NextPass?.NextPass;
        _frisur = haar;
        _form = id;
        var katalog = Frisuren()!.RootElement;
        var oben = katalog.GetProperty("oberkante").GetProperty(id).GetSingle();
        var unten = katalog.GetProperty("koepfe").EnumerateObject()
            .Where(k => k.Value.GetProperty("unterkante").TryGetProperty(id, out _))
            .Min(k => k.Value.GetProperty("unterkante").GetProperty(id).GetSingle());
        if (Hals is { } hals) unten = hals.Anheben(new System.Numerics.Vector3(0, unten, 0)).Y;
        _haarObenCm = (haar.Position.Y + oben * haar.Scale.Y) * 100f;
        _haarUnten = (haar.Position.Y + unten * haar.Scale.Y) * 100f;
        BildEinpassen();
        return true;
    }

    /// <param name="hals">Kürzung des Halses am Stadtkörper unter dem Kopf, null ohne Körper, am Arbeitsmodell und bei Körpern mit unverändertem Hals.</param>
    internal static Node3D? HaarAnlegen(Node3D eltern, Transform3D lage, string kopf, string id, Material? haut, Color farbe, string kleidung = "", bool ruhe = false, Node3D? koerper = null, Halskuerzung? hals = null)
    {
        if ((!ruhe && !HaarBartKopf.TressfxDa) ||
            Frisuren() is not { } daten ||
            !daten.RootElement.GetProperty("koepfe").TryGetProperty(kopf, out var eintrag) ||
            !daten.RootElement.GetProperty("oberkante").TryGetProperty(id, out _)) return null;

        var ordner = Frisurwahl.Ordner(daten.RootElement, id);
        var skalp = eintrag.GetProperty("skalp").GetString()!;
        var cache = $"user://haar_cache/{daten.RootElement.GetProperty("datenstand").GetInt32()}/{kopf}";
        if (hals is { } gekuerzt) cache += "_" + gekuerzt.Koerper;
        if (!KopfhaarBereit(ordner, skalp, id, cache, eintrag, hals)) return null;
        if (GD.Load<GDScript>("res://scripts/HaarBart.gd").New().AsGodotObject() is not Node3D haar) return null;
        haar.Name = "Kopfhaar";
        haar.SetMeta("haar_kopf", kopf);
        haar.SetMeta("ruheform", ruhe);
        haar.SetMeta("haar_kleidung", kleidung);
        haar.SetMeta("haar_hals", hals?.Koerper ?? "");
        if (koerper != null) haar.SetMeta("haar_koerper", koerper); // Schultern drehen mit dem Körper, nicht mit dem Kopf
        haar.Transform = lage;
        eltern.AddChild(haar);
        if (!haar.Call("frisur_bauen", ordner, cache, id, haut is null ? default(Variant) : haut, farbe).AsBool())
        {
            eltern.RemoveChild(haar);
            haar.Free();
            return null;
        }
        return haar;
    }

    /// <summary>Büste: Anteil der Bildhöhe, den der Rahmen oben abdeckt. Hohe Frisuren bleiben darunter.</summary>
    internal float VerdecktOben { get; init; }

    // Nur für Prüfläufe: die Büste wie ohne Platz für die Frisur, und die Maße, aus denen der Ausschnitt entsteht.
    internal static bool ProbeOhneHaarplatz, ProbeOhneAnsatz;
    internal string AusschnittProbe() => FormattableString.Invariant(
        $"haarlage {(_frisur?.Position.Y ?? 0) * 100f:F3} cm, massstab {_frisur?.Scale.Y ?? 0:F5}, fest {_figur?.AusschnittCm(Bildausschnitt.Portraet)}, kamera {_kamera.Size * 100f:F2} / {_kamera.Position.Y * 100f:F2}, haaroben {_haarObenCm:F2}");

    internal Texture2D Bild => _fenster.GetTexture();
    internal Rid Bildfenster => _fenster.GetViewportRid();

    internal void AlsPortraet(bool lebendig)
    {
        CustomMinimumSize = Vector2.Zero;
        MouseFilter = MouseFilterEnum.Ignore;
        FocusMode = FocusModeEnum.None;
        _fenster.GuiDisableInput = true;
        _fenster.TransparentBg = true;
        if (!lebendig)
        {
            _fenster.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            ProcessMode = ProcessModeEnum.Disabled;
        }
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
        _fenster.AddChild(new WorldEnvironment { Environment = _umwelt = new Godot.Environment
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

    private readonly Godot.Environment _umwelt;
    private readonly List<DirectionalLight3D> _gleichmaessig = [];

    private void Licht(Vector3 gradDrehung, float staerke)
    {
        var licht = new DirectionalLight3D { RotationDegrees = gradDrehung, LightColor = EditorStil.Farbe("licht"), LightEnergy = staerke };
        _gleichmaessig.Add(licht);
        _fenster.AddChild(licht);
    }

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
        if (!_verdeckt) BildEinpassen();
        _kopf?.QueueFree();
        _kopf = null;
        _mimik.Clear();
        _kiefer = null;
        _wimpern = null;
        _hautNetz = _editorhaut = null;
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
            _editorhaut = _hautNetz;
            _hautMaterialien = HautShaderAnwenden(modell, zeile, out _kopfhaut);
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
            FigurAnlegen();
            return false;
        }
        _haltung.AddChild(_kopf);
        Einpassen();
        FigurAnlegen();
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
            if (m.Name.ToString().Contains("_Auge_", StringComparison.Ordinal)) AugeBinden(m); // Lichtpunkt der Büste (KopfVorschau.Raumlicht.cs)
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

    /// <summary>
    /// Die Büste der Leiste wird höchstens 30-mal je Sekunde bewegt und gezeichnet, bei 60 Bildern also jedes zweite Mal: Atem und Blick sind so langsam, dass man es nicht sieht, und die
    /// Grafikkarte spart die Hälfte. <paramref name="delta"/> wird zur Zeit seit dem letzten Mal.
    /// </summary>
    private bool BuesteDran(ref double delta)
    {
        if (_verdeckt || _probeGross || !IsVisibleInTree())
        {
            _imTakt = false;
            return true;
        }
        _seit += delta;
        if (!_imTakt || ProbeJedesBild) (_imTakt, _takt) = (true, 0); // das erste sichtbare Bild sofort, erst danach sammeln
        else
        {
            _takt += delta;
            if (_takt < BuestenTakt - .001) return false;
            _takt = Math.Min(_takt - BuestenTakt, BuestenTakt / 2);
        }
        (delta, _seit) = (_seit, 0);
        _fenster.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; // jedes Mal neu, denn der Behälter stellt beim Einblenden auf „immer“
        Gezeichnet++;
        return true;
    }

    private const double BuestenTakt = 1 / 30.0;
    private double _seit, _takt;
    private bool _imTakt, _probeGross;
    internal static bool ProbeJedesBild; // nur Prüfläufe
    internal int Gezeichnet { get; private set; }

    public override void _Process(double delta)
    {
        BewegungSchritt(delta);
        FigurAbwarten();
        if (_kerze != null && IsVisibleInTree()) RaumlichtSchritt(delta);
        if (AlsBueste && !BuesteDran(ref delta)) return;
        if (_kopf is null || _platzhalter || !IsVisibleInTree()) return;
        var neu = ProbePose ?? _idle.Schritt(delta);
        if (_figur != null) _haltung.Transform = _figur.Stellen(new Vector3(neu.Nicken, neu.Gier, neu.Schraeg), _idle.Atem, (float)delta);
        if (_formNeu) { _formNeu = false; _bart?.MimikFolgen(); }
        if (neu == _pose) return;
        if (_figur == null && (neu.Nicken != _pose.Nicken || neu.Gier != _pose.Gier || neu.Schraeg != _pose.Schraeg))
        {
            // Der Modellursprung ist das gemeinsame Gelenk von Kopf und Bartrahmen.
            _haltung.RotationDegrees = new Vector3(neu.Nicken, neu.Gier, neu.Schraeg);
            _haltung.Position = _kopf.Position - _haltung.Basis * _kopf.Position;
            var q = _haltung.Quaternion.Inverse();
            _hautNetz?.SetInstanceShaderParameter("hals_rueck", new Vector4(q.X, q.Y, q.Z, q.W));
        }
        foreach (var (netz, i, wert) in _mimik)
            if (wert(neu) != wert(_pose)) netz.SetBlendShapeValue(i, wert(neu));
        _bart?.MimikFolgen();
        if (_wimpern != null && neu.Lid != _pose.Lid) _wimpern.Transparency = Math.Min(1, neu.Lid * 1.6f);
        if (neu.Kiefer != _pose.Kiefer) _kiefer?.Invoke(neu.Kiefer);
        _pose = neu;
    }

    /// <summary>Zeigt die gewählte Form, sofern der geladene Kopf sie unterstützt. Leer räumt auch das Haut-Decal ab.</summary>
    public void BartSetzen(string kennung, Color farbe)
    {
        if (_bart is null)
        {
            _bart = new HaarBartKopf { Name = "Bartrahmen", Koerper = _drehpunkt, Kleinbild = AlsBueste };
            _haltung.AddChild(_bart);
        }
        (_bartKennung, _bartton) = (kennung, farbe);
        if (_kopf is null || _platzhalter || _verdeckt || kennung.Length == 0)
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
        _bart.Hautnetz = _figur?.Kopf;
        _bart.Bauen(_kopf, _kopfName, kennung, farbe, Ruheform);
        BildEinpassen();
    }

    /// <summary>Nur die Haarfarbe des Barts ändern (kein Neubau).</summary>
    public void BartFarbeSetzen(Color farbe)
    {
        _bartton = farbe;
        _bart?.FarbeSetzen(farbe);
    }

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
    /// <param name="kopfhaut">Das Material der Kopfhaut, an dem der Haaransatz hängt.</param>
    internal static List<ShaderMaterial> HautShaderAnwenden(Node modell, KopfZeile zeile, out ShaderMaterial? kopfhaut)
    {
        kopfhaut = null;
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
                if (kopf) { kopfhaut = m; break; }
            }
        }
        return liste;
    }

    private List<ShaderMaterial> _hautMaterialien = new();

    /// <summary>Alle Blend-Shape-Namen am Kopf (über alle Netze).</summary>
    private List<string> Formschluessel()
    {
        var namen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var m in Kopfnetze())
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
    public bool HatFormschluessel(IEnumerable<string> namen) => namen.Any(n => Kopfnetze().Any(m => m.FindBlendShapeByName(n) >= 0));

    /// <summary>
    /// Stellt Formschlüssel ein: <paramref name="form"/> −1…1 (Volksmittel des Gens = 0, Gen 0 = −1, Gen 255 = +1, schon mit der Grenze des Reglers verrechnet). Derselbe Wert geht auf jedes
    /// Netz, das den Formschlüssel hat (Augen, Lider, Wimpern, Zähne und Zunge wandern mit). Godot lässt Werte über ±1 zu, darum wird hier begrenzt.
    /// </summary>
    public void FormSetzen(IEnumerable<string> namen, float form)
    {
        form = Math.Clamp(form, -1f, 1f);
        _formNeu = true;
        foreach (var name in namen)
            foreach (var m in Kopfnetze())
                if (m.FindBlendShapeByName(name) is var i and >= 0)
                    m.SetBlendShapeValue(i, form);
    }

    /// <summary>Die Hautfarbe: mit dem Hautfarben-Shader des Kopfpakets (Zielfarbe in sRGB, Stärke 1), sonst als Tönung des Hautmaterials.</summary>
    public void HautSetzen(Color farbe)
    {
        _haut = farbe;
        _figur?.HautSetzen(farbe);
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
        // Die Büste prüft bei jeder Frisur neu: Ihr Rand oben ist ein anderer als der der Kopfansicht.
        if (!AlsBueste && ueberstand == _ueberstandCm && zugabe == _zugabeCm) return;
        var ganz = Figuranteil > .05f;
        _zugabeCm = zugabe;
        _ueberstandCm = ueberstand;
        // Eine andere Frisur holt niemanden aus der ganzen Figur zurück zum Kopf.
        ZoomSetzen(ganz ? _kamera.Size * 100f : _ausschnitt.StartCm + ueberstand + _zugabeCm);
    }

    /// <summary>Ansicht für Prüfbilder: Drehung in Grad und sichtbare Höhe in cm (0 = unverändert).</summary>
    public void AnsichtSetzen(float gierGrad, int bildhoeheCm = 0)
    {
        _gier = Mathf.DegToRad(gierGrad);
        if (bildhoeheCm > 0) ZoomSetzen(bildhoeheCm);
        Drehen();
    }

    /// <summary>Nahaufnahme für Prüfbilder: Drehung und Neigung in Grad, sichtbare Höhe und Bildmitte über der Kopfmitte in cm.</summary>
    /// <summary>Nur Prüfläufe: rechnet die Büste in dieser Größe, unabhängig vom Fenster.</summary>
    internal void ProbeGross(int kante)
    {
        _probeGross = true;
        Stretch = false;
        _fenster.Size = new Vector2I(kante, kante);
        _fenster.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
    }

    internal static KopfPose? ProbePose; // nur Prüfläufe: hält einen Ausdruck fest

    internal void ProbeNah(float gierGrad, float neigungGrad, float hoeheCm, float mitteCm)
    {
        _drehpunkt.Rotation = new Vector3(Mathf.DegToRad(neigungGrad), Mathf.DegToRad(gierGrad), 0);
        _kamera.Size = hoeheCm / 100f;
        _kamera.Position = new Vector3(0, (_kopf?.Position.Y ?? 0) + mitteCm / 100f, _kamera.Position.Z);
    }

    private void ZoomSetzen(float hoeheCm)
    {
        if (_portraetmodus) hoeheCm = Math.Min(hoeheCm, KopfhoeheCm);
        var (hoehe, mitte) = _ausschnitt.BildCm(AlsBueste ? _figur?.AusschnittCm(Bildausschnitt.Portraet) : null, hoeheCm, _ueberstandCm, _figur?.GrenzenCm, _zugabeCm,
            // Tonsur und kahler Kopf: Über dem Haar steht der Schädel, auch er bleibt unter dem Steinbogen.
            ProbeOhneHaarplatz ? 0 : Math.Max(_haarObenCm, _figur?.GrenzenCm.Oben ?? 0), VerdecktOben);
        _kamera.Size = hoehe / 100f;
        _kamera.Position = new Vector3(0, mitte / 100f, _kamera.Position.Z);
        Drehen();
        AnsichtGeaendert?.Invoke();
    }

    private void Zoomen(bool naeher)
    {
        if (!_portraetmodus && FigurFehlt.Length == 0) _wunschCm = null; // wo es nur den Kopf gibt, bleibt die Wahl „Ganze Figur“ gemerkt
        ZoomSetzen(_kamera.Size * 100f * (naeher ? 0.92f : 1 / 0.92f));
    }

    private void Drehen() => _drehpunkt.Rotation = new Vector3(_neigung * (1 - Figuranteil), _gier, 0);

    // Nur für Prüfläufe (--editorbewegung): der Kopf bewegt sich selbst, damit Haar- und Bartphysik ohne Maus zu sehen ist.
    private string _bewegung = "";
    private double _bewegungZeit;

    /// <summary><c>drehen</c>, <c>nicken</c>, <c>gehen</c> oder <c>ablauf</c> (2 s Ruhe, Drehen ±45°, Nicken ±18°, Gehen, 3 s Ruhe); leer = aus.</summary>
    public void BewegungSetzen(string art)
    {
        _bewegung = art;
        _bewegungZeit = 0;
        if (art.Length == 0) { _drehpunkt.Position = Vector3.Zero; Drehen(); }
        else SetProcess(true);   // die Kopf-Idles brauchen _Process weiter, daher hier nie abschalten
    }

    /// <summary>Prüfbewegung (--editorbewegung) je Bild; aufgerufen aus <see cref="_Process"/>.</summary>
    private void BewegungSchritt(double delta)
    {
        if (_bewegung.Length == 0) return;
        _bewegungZeit += delta;
        var t = _bewegungZeit;
        if (_bewegung == "ablauf") t = t % 11.0;
        float gier = _gier, neigung = _neigung;
        var versatz = Vector3.Zero;
        bool Phase(string name, double von, double bis) => _bewegung == name || (_bewegung == "ablauf" && t >= von && t < bis);
        double Lauf(double von, double bis) => _bewegung == "ablauf" ? (t - von) / (bis - von) : (_bewegungZeit % 2.0) / 2.0;
        if (_bewegung == "pruefen") gier += Mathf.DegToRad(40f * (float)Math.Sin(Math.PI * t));
        else if (Phase("drehen", 2, 4)) gier = Mathf.DegToRad(-45f + 90f * (float)(0.5 - 0.5 * Math.Cos(Math.PI * Lauf(2, 4))));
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
            case InputEventJoypadButton { Pressed: true } j when j.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder:
                Zoomen(j.ButtonIndex == JoyButton.RightShoulder);
                AcceptEvent();
                break;
            case InputEventJoypadButton { Pressed: true } j when j.ButtonIndex is JoyButton.DpadLeft or JoyButton.DpadRight:
                _gier += Mathf.DegToRad(j.ButtonIndex == JoyButton.DpadLeft ? -8f : 8f);
                Drehen();
                AcceptEvent();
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
