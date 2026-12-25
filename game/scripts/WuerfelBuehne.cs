using Godot;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

public enum Buehnenlage { Ruht, InDerHand, Kippt, Rollt, Liegt, Einsammeln }

/// <summary>
/// Die Würfelbühne: Brett, Becher, zwei Würfel, eine Kerze und ein alter Stadtplan auf einem Holztisch, der das ganze Bild füllt, in einem SubViewport (<c>scenes/wuerfel_buehne.tscn</c>). Ein Wurf ist eine echte, vorher aufgezeichnete
/// Bahn aus dem <see cref="WuerfelVorrat"/>; die Drehung der Würfel im Becher wird so gewählt, dass sie auf die Augen fallen, die der Kern schon kennt.
/// Vom Kern kennt die Bühne nur den Typ <see cref="Augen"/>; wer wann wirft und was danach geschieht, entscheidet der Aufrufer.
/// Ablauf: <see cref="Vorbereiten"/> (hinter dem Ladebild) → <see cref="Bereit"/> → <see cref="BecherNehmen"/>, <see cref="BecherFuehren"/> →
/// <see cref="Werfen"/> → <see cref="WurfEnde"/>. Nach einem ungültigen Wurf wandern die Würfel von selbst zurück in den Becher, nach einem gültigen
/// bleiben sie liegen, bis <see cref="Einsammeln"/> gerufen wird (nächste Runde). Am Anfang kann der Tisch im Dunkeln liegen (<see cref="KerzeLoeschen"/>,
/// <see cref="KerzeAnzuenden"/>), am Ende fährt die Kamera auf den Stadtplan (<see cref="ZumPlan"/>).
/// </summary>
public sealed partial class WuerfelBuehne : Node
{
    private const string SzenePfad = "res://scenes/wuerfel_buehne.tscn";
    private const float Kippzeit = 0.2f, Rueckzugzeit = 0.7f, Sammelzeit = 0.55f, UngueltigStehen = 0.7f, Haltehoehe = 0.55f;

    /// <summary>So schnell läuft die echte Bahn ab. Kleine Würfel fallen in echt sehr rasch (nach einer halben Sekunde liegen sie); groß im Bild wirkt das gehetzt. Langsamer
    /// abgespielt sieht der Wurf genau so aus wie einer mit doppelt so großen Würfeln – die Bahn selbst bleibt unverändert.</summary>
    private const float Abspieltempo = 0.7f;

    private static string? Option(string name) => OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith($"--{name}="))?.Split('=', 2)[1];

    /// <summary>Nach dem Ausrollen fährt die Kamera an beide Würfel heran, bleibt kurz und fährt zurück (Nutzer, WU-14). Prüfoption <c>--wurfkamera=ruhig</c>: Sie bleibt stehen.</summary>
    private static readonly bool Heranfahren = Option("wurfkamera") != "ruhig";

    /// <summary><c>--wurfsaat=n</c>: immer dieselben Bahnen, für Vergleichsfilme (mit festem Bildtakt).</summary>
    private static readonly int? Startwert = int.TryParse(Option("wurfsaat"), out var n) ? n : null;

    private const float Fahrzeit = 0.6f, Nahzeit = 1f, KurzeRueckfahrt = 0.2f;

    private const float HalbeBreite = WuerfelModell.BrettBreite / 2, HalbeTiefe = WuerfelModell.BrettTiefe / 2;

    private static readonly Vector3 Ruheplatz = God(WuerfelModell.Becherplatz);
    private static Vector3 God(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    private SubViewport? _bild;
    private Camera3D _kamera = null!;
    private Node3D _becher = null!, _brett = null!, _flammenkasten = null!;
    private readonly List<ShaderMaterial> _imKerzenlicht = new(); // Tisch, Plan, Brett, Becher, Würfel: Sie rechnen ihre Schatten selbst (kerzenschatten.gdshaderinc)
    private OmniLight3D _kerzenlicht = null!;
    private Godot.Environment _umgebung = null!;
    private (float Kerze, float Reichweite, float Umgebung) _kraft; // Helligkeiten aus der Szene, um die das Flackern schwankt
    private ShaderMaterial _flamme = null!, _leuchter = null!, _tropfen = null!, _plan = null!;
    private float _seitZuendung = float.PositiveInfinity; // Sekunden; +∞: Sie brennt schon immer, −∞: Sie ist aus
    private bool _planLiegt;   // Der Stoff hat die Zeichnung
    private float _gezeichnet; // Zeichnung auf dem Plan: 0 noch leer, 1 ganz zu sehen
    private float _planfahrt = -1; // Sekunden seit dem Aufbruch zum Plan, −1: keine Fahrt
    private Vector3 _planziel;
    private bool _abgehoben;
    private Vector3 _docht;
    private double _brennt; // Sekunden
    private (float Verhaeltnis, float Abstand, float Tiefe) _ruhig; // ruhiger Blick zum Seitenverhältnis (WuerfelModell.RuhigerBlick)
    private readonly Node3D[] _wuerfel = new Node3D[2];
    private readonly WuerfelVorrat _vorrat = new(Startwert ?? System.Environment.TickCount) { Name = "Vorrat" };
    private readonly Random _zufall = Startwert is { } saat ? new Random(saat) : new Random(); // nur Darstellung

    // Becher
    private Vector3 _ziel = Ruheplatz, _becherOrt = Ruheplatz, _becherTempo;
    private Quaternion _becherDrehung = Quaternion.Identity;
    private float _schwung;

    // Würfel im Becher (Ort und Tempo vom Becherboden aus)
    private readonly Vector3[] _imBecher = { new(-0.11f, 0.13f, 0), new(0.11f, 0.13f, 0.02f) }, _imTempo = new Vector3[2], _imDrall = new Vector3[2];
    private readonly Quaternion[] _imDrehung = { Quaternion.Identity, Quaternion.Identity };

    // Wurf
    private Wurfbahn? _bahn;
    private readonly Quaternion[] _start = new Quaternion[2];
    private readonly (Vector3 Ort, Quaternion Drehung)[] _ab = new (Vector3, Quaternion)[2];
    private (Vector3 Ort, Quaternion Drehung) _becherAb, _becherWurf;
    private Vector3 _wurfAchse;
    private float _zeit, _wurfZeit, _naehe; // _wurfZeit: seit die Würfel den Becher verlassen haben
    private int _naechsterAufschlag;
    private bool _gueltig;

    /// <summary>Der Wurf liegt still. Gültig: jetzt <c>StartWerfen</c> an den Kern. Ungültig (schräg, gestapelt): Die Würfel wandern zurück in den Becher.</summary>
    public event Action<bool>? WurfEnde;

    /// <summary>Gilt der gezeigte Wurf? Erst zeigen, wenn er liegt.</summary>
    public bool WurfGilt => _gueltig;

    /// <summary>Für den Klang: ein Würfel schlägt auf (Stärke 0 bis 1; am Rand oder auf dem Brett).</summary>
    public event Action<float, bool>? Aufschlag;

    /// <summary>Für den Klang: Die Würfel klappern im Becher (Stärke 0 bis 1).</summary>
    public event Action<float>? Klappern;

    /// <summary>Für den Klang: Der Becher steht wieder auf dem Tisch.</summary>
    public event Action? Abgesetzt;

    /// <summary>Für den Klang: Die Kerze ist gerade angegangen.</summary>
    public event Action? Angezuendet;

    /// <summary>Der gezeichnete Stadtplan; das Blatt liegt immer da, die Zeichnung erscheint, sobald sie fertig ist.</summary>
    public StadtplanBild? Stadtplan { get; set; }

    public Buehnenlage Lage { get; private set; }

    /// <summary>Liegen genug echte Würfe bereit?</summary>
    public bool Bereit => _bild is not null && _vorrat.Bereit;

    /// <summary>Wie voll der Vorrat ist, 0 bis 1 (für das Ladebild).</summary>
    public float Fortschritt => Math.Min(1f, _vorrat.Anzahl / (float)WuerfelVorrat.Mindestens);

    public WuerfelVorrat Vorrat => _vorrat;
    public Texture2D? Bild => _bild?.GetTexture();

    /// <summary>Welche Augen gerade oben liegen – aus dem gezeigten Modell gelesen, nur für Prüfung und Klicktest.</summary>
    public (int A, int B) GezeigteAugen => (WuerfelModell.Oben(WuerfelVorrat.Num(_wuerfel[0].Quaternion)), WuerfelModell.Oben(WuerfelVorrat.Num(_wuerfel[1].Quaternion)));

    /// <summary>Baut die Bühne und beginnt mit dem Vorrat; mehrfaches Rufen schadet nicht.</summary>
    public void Vorbereiten() => _vorrat.Auffuellen();

    public override void _Ready()
    {
        AddChild(_vorrat);
        _bild = GD.Load<PackedScene>(SzenePfad).Instantiate<SubViewport>();
        AddChild(_bild);
        _kamera = _bild.GetNode<Camera3D>("Kamera");
        var dinge = _bild.GetNode<Node3D>("Dinge");
        _umgebung = _kamera.Environment = (Godot.Environment)_kamera.Environment.Duplicate(); // sie wird beim Anzünden heller, die Vorlage der Szene bleibt
        dinge.AddChild(WuerfelFormen.Tisch(_imKerzenlicht));
        dinge.AddChild(WuerfelFormen.Plan(_imKerzenlicht, out _plan));
        dinge.AddChild(_brett = WuerfelFormen.Brett(_imKerzenlicht));
        dinge.AddChild(_becher = WuerfelFormen.Becher(_imKerzenlicht));
        for (var i = 0; i < 2; i++)
        {
            dinge.AddChild(_wuerfel[i] = WuerfelFormen.Wuerfel(i, _imKerzenlicht));
            _imDrehung[i] = new Quaternion(Vector3.Up, i * 0.7f + 0.3f);
        }
        KameraSetzen();
        BecherZeigen();
        WuerfelImBecherZeigen();
        KerzeAufstellen(dinge);
    }

    /// <summary>Gibt Stoffe und Bilder gleich frei (<c>WuerfelFormen.BilderUebernehmen</c>).</summary>
    public override void _ExitTree()
    {
        foreach (var stoff in _imKerzenlicht.Append(_leuchter).Append(_flamme).Append(_tropfen)) stoff.Dispose();
        _imKerzenlicht.Clear();
    }

    /// <summary>
    /// Die Kerze neben dem Brett, die einzige sichtbare Lichtquelle. Die Flamme steht am Knoten „Anker_Kerze“ des Leuchters; ein anderer Leuchter braucht nur diesen Knoten am
    /// Docht und seine Maße in <see cref="WuerfelModell"/>.
    /// </summary>
    private void KerzeAufstellen(Node3D dinge)
    {
        var leuchter = WuerfelFormen.Kerze(out _leuchter);
        leuchter.Position = God(WuerfelModell.Kerzenplatz);
        dinge.AddChild(leuchter);
        var tropfen = WuerfelFormen.Wachstropfen(out _tropfen);
        tropfen.Position = leuchter.Position;
        dinge.AddChild(tropfen);
        _docht = (leuchter.FindChild("Anker_Kerze", true, false) as Node3D)?.GlobalPosition ?? leuchter.Position + Vector3.Up * WuerfelModell.KerzeHoehe;
        _flammenkasten = WuerfelFormen.Flamme(out _flamme);
        _flammenkasten.Position = _docht;
        dinge.AddChild(_flammenkasten);
        _kerzenlicht = _bild!.GetNode<OmniLight3D>("Kerzenlicht");
        _kraft = (_kerzenlicht.LightEnergy, _kerzenlicht.OmniRange, _umgebung.AmbientLightEnergy);
        KerzeBrennen(0);
    }

    /// <summary>Die Kerze ist noch aus, über dem Tisch liegt nur schwaches Mondlicht (Nutzer, WU-24). Ohne diesen Aufruf brennt sie von Anfang an.</summary>
    public void KerzeLoeschen() => _seitZuendung = float.NegativeInfinity;

    /// <summary>Nach einem Augenblick im Dunkeln geht die Kerze an (<see cref="WuerfelModell.Anzuenden"/>). Der Becher lässt sich derweil schon nehmen. Brennt sie schon, geschieht nichts.</summary>
    public void KerzeAnzuenden()
    {
        if (float.IsNegativeInfinity(_seitZuendung)) _seitZuendung = -WuerfelModell.Dunkelzeit;
    }

    /// <summary>Wie hell die Kerze schon brennt, 0 bis 1.</summary>
    public float Kerzenhelle => WuerfelModell.Anzuenden(_seitZuendung).Helle;

    /// <summary>Ist es hell genug zum Lesen? Mit dem Licht erscheint die Schrift.</summary>
    public bool HellGenug => _seitZuendung > WuerfelModell.Anzuendzeit * 0.6f;

    /// <summary>
    /// Flackern, am Ende jedes Bildes: Flamme, Licht, Schatten und Wachs folgen einem gemeinsamen Stand (<see cref="WuerfelModell.Flamme"/>), darum wandern die Schatten mit der
    /// Flamme. Die Stoffe bekommen dazu, wo Würfel und Becher gerade sind, die ihnen im Licht stehen.
    /// </summary>
    private void KerzeBrennen(double delta)
    {
        var f = WuerfelModell.Flamme(_brennt += delta);
        var z = WuerfelModell.Anzuenden(_seitZuendung);
        // Das Licht sitzt in ihrer Mitte und wandert fast so weit wie die Spitze, damit man den Schatten die Bewegung ansieht
        var mitte = _docht + new Vector3(f.X * 0.9f, WuerfelModell.FlammeHoehe * 0.57f * f.Hoehe * z.Hoehe, f.Z * 0.9f);
        (_kerzenlicht.Position, _kerzenlicht.LightEnergy) = (mitte, _kraft.Kerze * f.Helle * z.Helle);
        _kerzenlicht.OmniRange = Mathf.Lerp(1.7f, _kraft.Reichweite, z.Weite * z.Weite); // beim Anzünden breitet sich das Licht von der Kerze her aus
        _umgebung.AmbientLightEnergy = _kraft.Umgebung * Mathf.Lerp(0.3f, 1, z.Helle); // was im Raum davon widerscheint
        _kerzenlicht.Visible = _flammenkasten.Visible = z.Hoehe > 0.01f;
        _flamme.SetShaderParameter("neigung", new Vector2(f.X, f.Z) * z.Hoehe);
        _flamme.SetShaderParameter("hoehe", WuerfelModell.FlammeHoehe * f.Hoehe * z.Hoehe);
        _flamme.SetShaderParameter("breite", WuerfelModell.FlammeBreite * (0.45f + 0.55f * z.Hoehe));
        _flamme.SetShaderParameter("helle", f.Helle);
        foreach (var stoff in new[] { _leuchter, _tropfen })
        {
            stoff.SetShaderParameter("flamme", mitte);
            stoff.SetShaderParameter("helle", f.Helle * z.Helle);
        }
        var (eins, zwei, becher, brett) = (_wuerfel[0].Transform.AffineInverse(), _wuerfel[1].Transform.AffineInverse(), _becher.Transform.AffineInverse(), _brett.Transform.AffineInverse());
        foreach (var stoff in _imKerzenlicht)
        {
            stoff.SetShaderParameter(ParamLicht, mitte);
            stoff.SetShaderParameter(ParamWuerfel1, eins);
            stoff.SetShaderParameter(ParamWuerfel2, zwei);
            stoff.SetShaderParameter(ParamBecher, becher);
            stoff.SetShaderParameter(ParamBrett, brett);
        }
    }

    private static readonly StringName ParamLicht = "licht", ParamWuerfel1 = "wuerfel_1", ParamWuerfel2 = "wuerfel_2", ParamBecher = "becher", ParamBrett = "brett";

    /// <summary>Legt die fertige Zeichnung auf das Blatt. Ist sie erst fertig, wenn der Tisch schon zu sehen ist, erscheint sie weich.</summary>
    private void PlanZeigen(float dt)
    {
        if (_gezeichnet >= 1 || Stadtplan is null) return;
        if (!_planLiegt)
        {
            using var bild = Stadtplan.Abholen();
            if (bild is null) return;
            _plan.SetShaderParameter("zeichnung", bild);
            _planLiegt = true;
        }
        _gezeichnet = _brennt < 0.3 ? 1 : Mathf.Min(1, _gezeichnet + dt / 0.6f);
        _plan.SetShaderParameter("gezeichnet", _gezeichnet);
    }

    // ── Fahrt auf den Stadtplan ──────────────────────────────────────────────

    /// <summary>
    /// Das Ende am Tisch (Nutzer, WU-25): Das Brett wird nach hinten geschoben und gibt den Stadtplan frei, die Kamera fährt auf ihn zu, auf <paramref name="stelle"/> (0 bis 1
    /// auf dem Blatt). Das Schwarz darüber macht die Oberfläche (<see cref="Stadtblende"/>). <paramref name="zurueck"/>: Ist die Kamera dort, steht beim nächsten Ruf alles
    /// wieder wie vorher (Testszene).
    /// </summary>
    public void ZumPlan(Vector2 stelle, bool zurueck = false)
    {
        if (zurueck && _planfahrt > WuerfelModell.Planfahrt) { (_planfahrt, _brett.Transform) = (-1, Transform3D.Identity); return; }
        if (_planfahrt >= 0) return;
        _planfahrt = 0;
        _planziel = God(WuerfelModell.PlanOrt(new(Mathf.Clamp(stelle.X, 0.25f, 0.75f), Mathf.Clamp(stelle.Y, 0.25f, 0.75f)))); // so weit vom Rand, dass am Ende nur Plan im Bild ist
    }

    /// <summary>Bildgröße in echten Pixeln; (0, 0) hält das Zeichnen an.</summary>
    public void Groesse(Vector2I pixel)
    {
        if (_bild is null) return;
        var an = pixel.X > 1 && pixel.Y > 1;
        _bild.RenderTargetUpdateMode = an ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (!an || _bild.Size == pixel) return;
        _bild.Size = pixel;
        _bild.Msaa3D = pixel.X * pixel.Y > 5_000_000 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Msaa4X; // in 4K genügt die halbe Glättung, sie spart dort rund 300 MB Grafikspeicher (gemessen)
    }

    // ── Becher ───────────────────────────────────────────────────────────────

    /// <summary>Liegt die Stelle (0 bis 1 im Bild) auf dem ruhenden Becher?</summary>
    public bool UeberBecher(Vector2 stelle)
    {
        if (_bild is null || Lage != Buehnenlage.Ruht) return false;
        var mitte = ImBild(_becherOrt + Vector3.Up * 0.45f);
        var breite = Mathf.Abs(ImBild(_becherOrt + new Vector3(0.62f, 0.45f, 0)).X - mitte.X);
        var ab = (stelle - mitte) * new Vector2(1, _bild.Size.Y / (float)_bild.Size.X);
        return ab.Length() < breite;
    }

    /// <summary>Wo im Bild (0 bis 1) die Fingerspitze der Hand steht, damit die Faust vorn am Becher liegt (sie hängt unter der Fingerspitze).</summary>
    public Vector2 Griff => ImBild(_becherOrt + _becherDrehung * new Vector3(0.12f, 0.5f, 0.3f)) - new Vector2(0.02f / Verhaeltnis, 0.235f) * BrettHoehe;

    private Vector2 ImBild(Vector3 ort) => _kamera.UnprojectPosition(ort) / _bild!.Size;

    private float Verhaeltnis => _bild!.Size.X / (float)_bild.Size.Y;

    /// <summary>So viel der Bildhöhe füllt das Brett im ruhigen Blick (0 bis 1): das Maß für Hand und Handbewegung, gleich in jedem Bild.</summary>
    public float BrettHoehe { get; private set; } = WuerfelModell.BrettAnteil;

    /// <summary>So viel der Bildhöhe ist über und unter dem Stadtplan blankes Holz (0 bis 1, in der Bildmitte): Platz für Titel und Zeile.</summary>
    public (float Oben, float Unten) Holz { get; private set; } = (0.13f, 0.15f);

    /// <summary>Die Stelle im Bild (0 bis 1), an der die Hand den Becher über diese Stelle der Bühne hält (X rechts, Z zum Betrachter).</summary>
    public Vector2 StelleUeber(float x, float z) => ImBild(new Vector3(x, Haltehoehe + 0.45f, z));

    public bool BecherNehmen()
    {
        if (Lage != Buehnenlage.Ruht) return false;
        (Lage, _abgehoben) = (Buehnenlage.InDerHand, true);
        _ziel = new Vector3(Mathf.Min(_becherOrt.X, HalbeBreite), Haltehoehe, HalbeTiefe + 0.2f);
        return true;
    }

    /// <summary>Führt den Becher an eine Stelle im Bild (0 bis 1); er bleibt über der vorderen Hälfte des Bretts.</summary>
    public void BecherFuehren(Vector2 stelle)
    {
        if (_bild is null || Lage != Buehnenlage.InDerHand) return;
        var p = stelle * _bild.Size;
        var (von, richtung) = (_kamera.ProjectRayOrigin(p), _kamera.ProjectRayNormal(p));
        if (richtung.Y > -0.05f) return;
        var o = von + richtung * ((Haltehoehe + 0.45f - von.Y) / richtung.Y);
        _ziel = new Vector3(Mathf.Clamp(o.X, -HalbeBreite, HalbeBreite + 0.7f), Haltehoehe + 0.12f * Mathf.Clamp(HalbeTiefe - o.Z, -1, 1), Mathf.Clamp(o.Z, HalbeTiefe * 0.4f, HalbeTiefe + 0.45f));
    }

    /// <summary>Wohin die Hand zeigt, wenn sie ruhig loslässt: vom Becher zur Stelle auf dem Brett unter der Maus, zu nah am Becher zur Brettmitte (rechts X, nach hinten Y).</summary>
    public Vector2 ZumBrett(Vector2 stelle)
    {
        var p = stelle * _bild!.Size;
        var (von, richtung) = (_kamera.ProjectRayOrigin(p), _kamera.ProjectRayNormal(p));
        var o = von + richtung * (-von.Y / Mathf.Min(richtung.Y, -0.05f));
        var ab = new Vector2(o.X - _becherOrt.X, _becherOrt.Z - o.Z);
        return ab.Y > 0.6f ? ab : new Vector2(-_becherOrt.X * 0.6f, HalbeTiefe * 1.3f);
    }

    /// <summary>Legt den Becher ohne Wurf zurück (Fenster verliert den Fokus).</summary>
    public void BecherAblegen()
    {
        if (Lage == Buehnenlage.InDerHand) Lage = Buehnenlage.Ruht;
    }

    /// <summary>Wie kräftig zuletzt geschüttelt wurde, 0 bis 1.</summary>
    public float Schwung => _schwung;

    // ── Wurf ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Wirft: Die Bahn des Vorrats, die Stelle, Richtung und Stärke am nächsten kommt, läuft ab, und am Ende liegen <paramref name="augen"/> oben.
    /// <paramref name="richtung"/>: rechts X, zum hinteren Rand Y. Liegt noch keine Bahn bereit oder ist der Becher nicht in der Hand, geschieht nichts (falsch).
    /// </summary>
    public bool Werfen(Vector2 richtung, float staerke, Augen augen)
    {
        if (_bild is null || Lage != Buehnenlage.InDerHand) return false;
        var x = Mathf.Clamp(_becherOrt.X, -HalbeBreite + 0.3f, HalbeBreite - 0.3f);
        var winkel = richtung.LengthSquared() < 1e-4f ? 0 : Mathf.Clamp(Mathf.Atan2(richtung.X, Mathf.Max(richtung.Y, 0.15f)), -0.9f, 0.9f);
        var bahn = _vorrat.Nehmen(new WuerfelModell.Ansatz(x, WuerfelModell.WinkelBegrenzen(x, winkel), Mathf.Clamp(staerke, 0, 1)));
        if (bahn is null) return false;
        _bahn = bahn;
        _gueltig = bahn.Lage == Wurflage.Gueltig;
        // Ein ungültiger Wurf zeigt irgendwelche Augen, damit niemand sein Ergebnis vorher sieht
        var (a, b) = _gueltig ? (augen.Hoch, augen.Tief) : (_zufall.Next(1, 7), _zufall.Next(1, 7));
        if (_zufall.Next(2) == 0) (a, b) = (b, a);
        for (var i = 0; i < 2; i++)
        {
            var d = WuerfelModell.Startdrehung(WuerfelVorrat.Num(bahn.Drehung[i][^1]), i == 0 ? a : b, _zufall.Next(4));
            _start[i] = new Quaternion(d.X, d.Y, d.Z, d.W);
            _ab[i] = (_wuerfel[i].Position, _wuerfel[i].Quaternion);
        }
        _becherAb = (_becherOrt, _becherDrehung);
        _wurfAchse = (bahn.Starttempo.LengthSquared() < 1 ? new Vector3(0, -0.6f, -1) : bahn.Starttempo).Normalized();
        var drehung = new Quaternion(Vector3.Up, _wurfAchse);
        var muendung = (bahn.Ort[0][0] + bahn.Ort[1][0]) / 2;
        if (bahn.Starttempo.LengthSquared() < 1) muendung = new Vector3(muendung.X, 0.8f, 0.9f);
        _becherWurf = (muendung - _wurfAchse * (WuerfelModell.BecherHoehe - 0.1f), drehung);
        (_zeit, _naechsterAufschlag, Abgekuerzt) = (0, 0, false);
        Lage = Buehnenlage.Kippt;
        return true;
    }

    /// <summary>Die Würfel wandern zurück in den Becher (nächste Runde).</summary>
    public void Einsammeln()
    {
        if (Lage != Buehnenlage.Liegt) return;
        for (var i = 0; i < 2; i++) _ab[i] = (_wuerfel[i].Position, _wuerfel[i].Quaternion);
        (_zeit, Lage) = (0, Buehnenlage.Einsammeln);
    }

    public override void _Process(double delta)
    {
        if (_bild is null) return;
        var dt = Mathf.Min((float)delta, 0.05f);
        _zeit += dt;
        _wurfZeit += dt;
        switch (Lage)
        {
            case Buehnenlage.Ruht:
                BecherFolgen(Ruheplatz, dt);
                WuerfelKlappern(dt);
                break;
            case Buehnenlage.InDerHand:
                BecherFolgen(_ziel, dt);
                WuerfelKlappern(dt);
                break;
            case Buehnenlage.Kippt:
                Kippen();
                break;
            case Buehnenlage.Rollt:
                Rollen();
                break;
            case Buehnenlage.Liegt:
                BecherZurueck();
                if (!_gueltig && _zeit > UngueltigStehen) Einsammeln();
                break;
            case Buehnenlage.Einsammeln:
                Sammeln();
                break;
        }
        if (_abgehoben && Lage is not (Buehnenlage.InDerHand or Buehnenlage.Kippt) && _becherOrt.DistanceTo(Ruheplatz) < 0.04f)
        {
            _abgehoben = false;
            Abgesetzt?.Invoke();
        }
        _naehe = Mathf.MoveToward(_naehe, FaehrtHeran ? 1 : 0, dt / (Abgekuerzt ? KurzeRueckfahrt : Fahrzeit));
        if (_planfahrt >= 0)
        {
            var schub = WuerfelModell.Fahrtstand(_planfahrt += dt).Brett;
            _brett.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(WuerfelModell.SchubdrehungGrad * schub)), Vector3.Forward * WuerfelModell.Schubweg * schub);
        }
        KameraSetzen();
        BecherZeigen();
        if (float.IsFinite(_seitZuendung))
        {
            var dunkel = _seitZuendung < 0;
            _seitZuendung += Mathf.Min((float)delta, 0.1f);
            if (dunkel && _seitZuendung >= 0) Angezuendet?.Invoke();
        }
        PlanZeigen(dt);
        KerzeBrennen(dt);
    }

    /// <summary>Gehört die Kamera gerade an die Würfel? Nur nach einem gültigen Wurf, bei jedem Stechen wieder.</summary>
    private bool FaehrtHeran => Heranfahren && _gueltig && !Abgekuerzt && Lage is (Buehnenlage.Rollt or Buehnenlage.Liegt)
        && _wurfZeit > Fahrtbeginn && _wurfZeit < Fahrtbeginn + Fahrzeit + Nahzeit;

    /// <summary>Kommt die Kamerafahrt dieses Wurfs noch oder läuft sie? So lange soll der Tisch stehen bleiben, auch auf einem langsamen Rechner.</summary>
    public bool FahrtLaeuft => _naehe > 0 || (Heranfahren && _gueltig && !Abgekuerzt && Lage is (Buehnenlage.Rollt or Buehnenlage.Liegt) && _wurfZeit < Fahrtbeginn + Fahrzeit + Nahzeit);

    /// <summary>Hat der Spieler die Kamerafahrt dieses Wurfs abgekürzt?</summary>
    public bool Abgekuerzt { get; private set; }

    /// <summary>Kürzt die Kamerafahrt ab: Die Kamera geht rasch in den ruhigen Blick zurück, die Würfel bleiben liegen. Falsch, wenn gerade keine läuft.</summary>
    public bool FahrtAbkuerzen()
    {
        if (!FaehrtHeran && (_naehe <= 0 || Abgekuerzt)) return false;
        return Abgekuerzt = true;
    }

    /// <summary>Wann das Heranfahren beginnt (Sekunden seit dem Wurf): kurz nachdem beide Würfel still liegen und der Becher aus dem Blick ist.</summary>
    private float Fahrtbeginn => _bahn is { } b ? Mathf.Max((b.Dauer - WuerfelModell.Ruhezeit) / Abspieltempo + 0.15f, 0.6f) : float.MaxValue;

    private void BecherFolgen(Vector3 ziel, float dt)
    {
        var alt = _becherOrt;
        _becherOrt = _becherOrt.Lerp(ziel, 1 - Mathf.Exp(-dt / (Lage == Buehnenlage.Ruht ? 0.09f : 0.035f)));
        var tempo = (_becherOrt - alt) / Mathf.Max(dt, 1e-4f);
        var ruck = (tempo - _becherTempo) / Mathf.Max(dt, 1e-4f);
        _becherTempo = tempo;
        _schwung = Mathf.Lerp(_schwung, Mathf.Clamp(tempo.Length() / 14f, 0, 1), 1 - Mathf.Exp(-dt / 0.12f));
        // Die Hand neigt den Becher der Bewegung nach
        var neigung = new Vector3(Mathf.Clamp(tempo.Z * 0.045f, -0.5f, 0.5f), 0, Mathf.Clamp(-tempo.X * 0.045f, -0.5f, 0.5f));
        if (Lage == Buehnenlage.InDerHand) neigung.X -= 0.12f;
        _becherDrehung = _becherDrehung.Slerp(Quaternion.FromEuler(neigung), 1 - Mathf.Exp(-dt / 0.06f)).Normalized();
        _zug = _becherDrehung.Inverse() * (Vector3.Down * WuerfelModell.Schwerkraft - ruck.LimitLength(500));
    }

    private Vector3 _zug;

    /// <summary>Die Würfel im bewegten Becher: ein kleiner Stoßablauf in den Achsen des Bechers (Boden, runde Wand, gegenseitig). Nur zum Ansehen, ohne Einfluss auf den Wurf.</summary>
    private void WuerfelKlappern(float dt)
    {
        const float halb = WuerfelModell.Kante * 0.62f;
        const int schritte = 4;
        var h = dt / schritte;
        var laut = 0f;
        for (var s = 0; s < schritte; s++)
        {
            for (var i = 0; i < 2; i++)
            {
                _imTempo[i] = (_imTempo[i] + _zug * h).LimitLength(16);
                var ort = _imBecher[i] + _imTempo[i] * h;
                void Stoss(Vector3 n) // n zeigt nach innen
                {
                    var v = _imTempo[i].Dot(n);
                    if (v >= 0) return;
                    _imTempo[i] -= n * v * 1.4f;
                    _imTempo[i] *= 0.93f;
                    laut = Mathf.Max(laut, -v / 9f);
                    if (v < -1f) _imDrall[i] = (_imDrall[i] * 0.5f + new Vector3(_zufall.NextSingle() - 0.5f, _zufall.NextSingle() - 0.5f, _zufall.NextSingle() - 0.5f) * -v * 9f).LimitLength(30);
                }
                if (ort.Y < WuerfelModell.BecherBoden + WuerfelModell.Kante / 2) { ort.Y = WuerfelModell.BecherBoden + WuerfelModell.Kante / 2; Stoss(Vector3.Up); }
                if (ort.Y > WuerfelModell.BecherHoehe - 0.18f) { ort.Y = WuerfelModell.BecherHoehe - 0.18f; Stoss(Vector3.Down); }
                var flach = new Vector3(ort.X, 0, ort.Z);
                var platz = Mathf.Lerp(WuerfelModell.BecherInnenUnten, WuerfelModell.BecherInnenOben, ort.Y / WuerfelModell.BecherHoehe) - halb;
                if (flach.Length() > platz)
                {
                    var n = -flach.Normalized();
                    ort = new Vector3(0, ort.Y, 0) - n * platz;
                    Stoss(n);
                }
                _imBecher[i] = ort;
            }
            var ab = _imBecher[1] - _imBecher[0];
            var weg = WuerfelModell.Kante * 1.2f - ab.Length();
            if (weg > 0)
            {
                var n = ab.LengthSquared() > 1e-6f ? ab.Normalized() : Vector3.Right;
                (_imBecher[0], _imBecher[1]) = (_imBecher[0] - n * weg / 2, _imBecher[1] + n * weg / 2);
                var v = (_imTempo[1] - _imTempo[0]).Dot(n);
                if (v < 0) (_imTempo[0], _imTempo[1], laut) = (_imTempo[0] + n * v * 0.7f, _imTempo[1] - n * v * 0.7f, Mathf.Max(laut, -v / 9f));
            }
        }
        for (var i = 0; i < 2; i++)
        {
            if (_imDrall[i].Length() > 0.5f)
            {
                _imDrehung[i] = (new Quaternion(_imDrall[i].Normalized(), _imDrall[i].Length() * dt) * _imDrehung[i]).Normalized();
                _imDrall[i] *= Mathf.Exp(-dt / 0.18f);
            }
            // Zur Ruhe gekommen: auf die nächste Fläche legen
            var ruhe = 1 - Mathf.SmoothStep(0.5f, 6f, _imDrall[i].Length() + _imTempo[i].Length());
            var oben = Enumerable.Range(1, 6).Select(a => WuerfelModell.Achse(a)).Select(a => _imDrehung[i] * new Vector3(a.X, a.Y, a.Z)).MaxBy(a => a.Y);
            if (oben.Y < 0.9999f) _imDrehung[i] = (Quaternion.Identity.Slerp(new Quaternion(oben, Vector3.Up), ruhe * (1 - Mathf.Exp(-dt / 0.06f))) * _imDrehung[i]).Normalized();
        }
        if (laut > 0.15f) Klappern?.Invoke(Mathf.Min(laut, 1));
        WuerfelImBecherZeigen();
    }

    private void WuerfelImBecherZeigen()
    {
        for (var i = 0; i < 2; i++) WuerfelSetzen(i, _becherOrt + _becherDrehung * _imBecher[i], _becherDrehung * _imDrehung[i]);
    }

    private void WuerfelSetzen(int i, Vector3 ort, Quaternion drehung) => _wuerfel[i].Transform = new Transform3D(new Basis(drehung.Normalized()), ort);

    private void Kippen()
    {
        var t = Mathf.Min(_zeit / Kippzeit, 1);
        var schwung = t * t;
        _becherOrt = _becherAb.Ort.Lerp(_becherWurf.Ort, schwung) + Vector3.Up * 0.25f * Mathf.Sin(t * Mathf.Pi);
        _becherDrehung = _becherAb.Drehung.Slerp(_becherWurf.Drehung, schwung).Normalized();
        for (var i = 0; i < 2; i++)
        {
            // Im Becher bleiben, im letzten Drittel zur Öffnung rutschen – dort beginnt die Bahn. Die neue Drehung liegt schon im verdeckten Becher an.
            var innen = _becherOrt + _becherDrehung * _imBecher[i];
            var hin = Mathf.SmoothStep(0.45f, 1f, t);
            WuerfelSetzen(i, innen.Lerp(_bahn!.Ort[i][0], hin), _ab[i].Drehung.Slerp(_bahn.Drehung[i][0] * _start[i], Mathf.SmoothStep(0, 0.8f, t)));
        }
        if (t < 1) return;
        (_zeit, Lage) = (_zeit - Kippzeit, Buehnenlage.Rollt);
        _wurfZeit = _zeit;
        Rollen();
    }

    private void Rollen()
    {
        var bahn = _bahn!;
        for (var i = 0; i < 2; i++)
        {
            var (ort, drehung) = bahn.Bei(i, _zeit * Abspieltempo);
            WuerfelSetzen(i, ort, drehung * _start[i]);
        }
        while (_naechsterAufschlag < bahn.Aufschlaege.Count && bahn.Aufschlaege[_naechsterAufschlag].Zeit <= _zeit * Abspieltempo)
        {
            var a = bahn.Aufschlaege[_naechsterAufschlag++];
            Aufschlag?.Invoke(a.Staerke, a.Rand);
        }
        BecherZurueck();
        if (_zeit * Abspieltempo < bahn.Dauer) return;
        (_zeit, Lage) = (0, Buehnenlage.Liegt);
        WurfEnde?.Invoke(_gueltig);
    }

    /// <summary>Nach dem Wurf: kurz ausschwingen, dann stellt die Hand den Becher neben das Brett.</summary>
    private void BecherZurueck()
    {
        var t = Mathf.Clamp((_wurfZeit - 0.1f) / Rueckzugzeit, 0, 1);
        var aus = _becherWurf.Ort + _wurfAchse * 0.12f * Mathf.SmoothStep(0, 0.1f, _wurfZeit);
        var s = Mathf.SmoothStep(0, 1, t);
        _becherOrt = aus.Lerp(Ruheplatz, s) + new Vector3(0, 0.6f, 0.5f) * Mathf.Sin(s * Mathf.Pi);
        _becherDrehung = _becherWurf.Drehung.Slerp(Quaternion.Identity, Mathf.SmoothStep(0.1f, 0.85f, t)).Normalized();
    }

    /// <summary>Steht der Becher nach dem Wurf wieder auf dem Tisch (dann lässt die Hand los)?</summary>
    public bool BecherSteht => Lage is Buehnenlage.Ruht or Buehnenlage.Einsammeln || (Lage is Buehnenlage.Rollt or Buehnenlage.Liegt && _wurfZeit > 0.1f + Rueckzugzeit);

    private void Sammeln()
    {
        var alleDa = true;
        (_becherOrt, _becherDrehung) = (Ruheplatz, Quaternion.Identity);
        for (var i = 0; i < 2; i++)
        {
            var t = Mathf.Clamp((_zeit - 0.15f * i) / Sammelzeit, 0, 1);
            alleDa &= t >= 1;
            _imBecher[i] = new Vector3(i == 0 ? -0.11f : 0.11f, 0.4f, 0);
            _imTempo[i] = _imDrall[i] = Vector3.Zero;
            _imDrehung[i] = _ab[i].Drehung;
            var s = Mathf.SmoothStep(0, 1, t);
            var ziel = _becherOrt + _imBecher[i];
            WuerfelSetzen(i, new Vector3(Mathf.Lerp(_ab[i].Ort.X, ziel.X, s), Mathf.Lerp(_ab[i].Ort.Y, ziel.Y, s) + 1.5f * Mathf.Sin(t * Mathf.Pi), Mathf.Lerp(_ab[i].Ort.Z, ziel.Z, s)), _ab[i].Drehung);
        }
        if (!alleDa) return;
        (_bahn, Lage) = (null, Buehnenlage.Ruht);
    }

    private void BecherZeigen() => _becher.Transform = new Transform3D(new Basis(_becherDrehung), _becherOrt);

    /// <summary>Nur Testszene: Blick frei drehen (Grad seitlich, Grad Neigung) und näher heran oder weiter weg (Faktor).</summary>
    public (float Seite, float Neigung, float Weite) Ansicht { get; set; } = (0, 0, 1);

    /// <summary>
    /// Ruhiger Blick: das Brett genau in der Bildmitte, ringsum nur Tisch (<see cref="WuerfelModell.RuhigerBlick"/>). Nach einem gültigen Wurf fährt die Kamera an beide
    /// Würfel heran, so weit, dass sie ganz im Bild sind, nie näher als die Flamme hoch steht.
    /// </summary>
    private void KameraSetzen()
    {
        var verhaeltnis = Verhaeltnis;
        if (_ruhig.Verhaeltnis != verhaeltnis)
        {
            var (a, t) = WuerfelModell.RuhigerBlick(verhaeltnis);
            _ruhig = (verhaeltnis, a, t);
            var hoehen = WuerfelModell.Brettecken().Select(e => WuerfelModell.ImBild(e, new(0, 0, t), a, WuerfelModell.Neigung, verhaeltnis).Y).ToList();
            BrettHoehe = (hoehen.Max() - hoehen.Min()) / 2;
            float Kante(float v) => WuerfelModell.ImBild(WuerfelModell.PlanOrt(new(0.55f, v)), new(0, 0, t), a, WuerfelModell.Neigung, verhaeltnis).Y;
            Holz = ((1 - Kante(0)) / 2, (1 + Kante(1)) / 2);
        }
        _kamera.Fov = WuerfelModell.Bildwinkel;
        var blick = new Vector3(0, 0, _ruhig.Tiefe);
        var abstand = _ruhig.Abstand;
        var weg = Mathf.SmoothStep(0, 1, _naehe);
        // Von nahem steiler: Sonst verdeckt der vordere Rand einen Würfel, der an ihm liegt
        var w = Mathf.DegToRad(Mathf.Clamp(Mathf.Lerp(WuerfelModell.Neigung, WuerfelModell.NeigungNah, weg) + Ansicht.Neigung, 5, 89));
        var basis = new Basis(Vector3.Up, Mathf.DegToRad(Ansicht.Seite)) * new Basis(Vector3.Right, -w);
        if (_naehe > 0)
        {
            // Beide Würfel ganz im Bild: der Abstand richtet sich nach ihren Ecken, auch wenn sie weit auseinander liegen (nie weiter weg als der ruhige Blick)
            var mitte = (_wuerfel[0].Position + _wuerfel[1].Position) / 2;
            var ecken = _wuerfel.SelectMany(x => Enumerable.Range(0, 8).Select(k =>
                basis.Inverse() * (x.Transform * (new Vector3(k & 1, (k >> 1) & 1, k >> 2) * WuerfelModell.Kante - Vector3.One * (WuerfelModell.Kante / 2)) - mitte)));
            var hoch = Mathf.Tan(Mathf.DegToRad(WuerfelModell.Bildwinkel / 2));
            var noetig = WuerfelModell.AbstandFuer(ecken.Select(WuerfelVorrat.Num), hoch * verhaeltnis, hoch, WuerfelModell.NahAnteil);
            blick = blick.Lerp(mitte, Mathf.SmoothStep(0, 1, Mathf.Min(1, _naehe * 1.5f))); // erst schwenken, dann ganz heran: Die Mitte der Würfel ist früh in der Bildmitte
            abstand = Mathf.Lerp(abstand, Mathf.Clamp(noetig, WuerfelModell.Nahabstand, abstand), weg);
        }
        if (_planfahrt >= 0)
        {
            // Auf den Plan zu: gleichmäßig größer werdend, zuletzt fast senkrecht und so gedreht, dass das Blatt gerade liegt wie gleich darauf die Stadt
            var k = WuerfelModell.Fahrtstand(_planfahrt).Kamera;
            basis = new Basis(Vector3.Up, Mathf.DegToRad(Ansicht.Seite + WuerfelModell.PlanDrehungGrad * k)) * new Basis(Vector3.Right, -Mathf.Lerp(w, Mathf.DegToRad(WuerfelModell.PlanNeigung), k));
            blick = blick.Lerp(_planziel, k);
            abstand *= Mathf.Pow(WuerfelModell.PlanAbstand / abstand, k);
        }
        _kamera.Transform = new Transform3D(basis, blick + basis.Z * abstand * Ansicht.Weite);
    }
}
