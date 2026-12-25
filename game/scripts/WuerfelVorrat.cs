using Godot;

namespace Reichsgilde;

/// <summary>Ein echter, aufgezeichneter Wurf zweier Würfel: Lage und Drehung je Physikschritt. Wird nur abgespielt, nie neu gerechnet.</summary>
public sealed class Wurfbahn
{
    public required WuerfelModell.Ansatz Ansatz { get; init; }
    public required Vector3 Starttempo { get; init; }
    public List<Vector3>[] Ort { get; } = { new(), new() };
    public List<Quaternion>[] Drehung { get; } = { new(), new() };

    /// <summary>Aufschläge in zeitlicher Folge: Zeit (s), Stärke 0 bis 1, am Rand statt auf dem Brett.</summary>
    public List<(float Zeit, float Staerke, bool Rand)> Aufschlaege { get; } = new();
    public Wurflage Lage { get; set; } = Wurflage.Fehler;
    public float Dauer => (Ort[0].Count - 1) / (float)WuerfelModell.SchritteJeSekunde;

    public (Vector3 Ort, Quaternion Drehung) Bei(int wuerfel, float zeit)
    {
        var s = Mathf.Clamp(zeit * WuerfelModell.SchritteJeSekunde, 0, Ort[wuerfel].Count - 1);
        var i = Math.Min((int)s, Ort[wuerfel].Count - 2);
        return (Ort[wuerfel][i].Lerp(Ort[wuerfel][i + 1], s - i), Drehung[wuerfel][i].Slerp(Drehung[wuerfel][i + 1], s - i));
    }
}

/// <summary>
/// Der Vorrat echter Würfe der Würfelbühne: In einer eigenen, unsichtbaren Physikwelt (Jolt, direkt über den PhysicsServer3D, ohne Knoten) stehen mehrere
/// Bretter nebeneinander; auf jedem fällt ein Paar Würfel mit anderer Richtung und Stärke, und jeder Schritt wird aufgezeichnet. Ungültige Würfe (schräg,
/// gestapelt) bleiben im Vorrat, nur Fehlerbahnen fliegen heraus. Solange gerechnet wird, läuft die Physik mit 240 Schritten je Sekunde, danach wieder wie vorher.
/// </summary>
public sealed partial class WuerfelVorrat : Node
{
    private const int Bretter = 16;
    private const float Brettabstand = 12f;

    /// <summary>So viele Bahnen liegen bereit, wenn der Vorrat voll ist; ab <see cref="Mindestens"/> darf geworfen werden.</summary>
    public int Voll { get; set; } = 32;
    public const int Mindestens = 12;

    private sealed class Platz
    {
        public Vector3 Mitte;
        public readonly Rid[] Wuerfel = new Rid[2];
        public Wurfbahn? Bahn;
        public int Ruhig;
    }

    private readonly Random _zufall;
    private readonly List<Wurfbahn> _bahnen = new();
    private readonly List<Platz> _plaetze = new();
    private readonly List<Rid> _koerper = new(), _formen = new();
    private Rid _raum;
    private bool _laeuft;
    private int _alteSchritte, _alteHoechstzahl, _reihe;

    public WuerfelVorrat() : this(System.Environment.TickCount) { }
    public WuerfelVorrat(int startwert) => _zufall = new Random(startwert); // nur Darstellung: Der Kern hat seine eigene Zufallsquelle

    public int Anzahl => _bahnen.Count;
    public bool Bereit => _bahnen.Count >= Mindestens;

    /// <summary>Zählung seit dem Start, je Lage (für Messung und Protokoll).</summary>
    public int[] Gezaehlt { get; } = new int[4];

    /// <summary>Jede fertige Bahn, auch fehlerhafte (nur für die Messung).</summary>
    public event Action<Wurfbahn>? Aufgezeichnet;

    /// <summary>Klicktest <c>--wurfbahn=</c>: Nur Bahnen dieser Lage kommen in den Vorrat; für schräg und gestapelt fallen die Würfel dann dicht übereinander oder am Rand.</summary>
    public Wurflage? NurLage { get; set; }

    /// <summary>Klicktest <c>--wurfbahn=weit</c>: Die Würfel fallen in gegenüberliegende Ecken (Prüfung der Kamerafahrt).</summary>
    public bool Weit { get; set; }

    /// <summary>Füllt den Vorrat auf, wenn er nicht voll ist.</summary>
    public void Auffuellen()
    {
        if (_laeuft || _bahnen.Count >= Voll) return;
        if (!_raum.IsValid) Aufbauen();
        (_alteSchritte, _alteHoechstzahl) = (Engine.PhysicsTicksPerSecond, Engine.MaxPhysicsStepsPerFrame);
        Engine.PhysicsTicksPerSecond = (int)Math.Round(WuerfelModell.SchritteJeSekunde * Math.Max(Engine.TimeScale, 0.1));
        Engine.MaxPhysicsStepsPerFrame = Math.Max(_alteHoechstzahl, 48);
        PhysicsServer3D.SpaceSetActive(_raum, true);
        _laeuft = true;
        SetPhysicsProcess(true);
        foreach (var p in _plaetze.Take(Voll - _bahnen.Count)) Abwerfen(p);
    }

    /// <summary>Nimmt die passendste Bahn heraus (jede wird nur einmal gezeigt) und füllt im Hintergrund nach. Null: noch keine da.</summary>
    public Wurfbahn? Nehmen(WuerfelModell.Ansatz hand)
    {
        var i = WuerfelModell.Waehlen(_bahnen.Select(b => b.Ansatz).ToList(), hand);
        if (i < 0) return null;
        var bahn = _bahnen[i];
        _bahnen.RemoveAt(i);
        Auffuellen();
        return bahn;
    }

    public override void _Ready() => SetPhysicsProcess(_laeuft);

    public override void _ExitTree()
    {
        Anhalten();
        foreach (var r in _koerper.Concat(_formen)) PhysicsServer3D.FreeRid(r);
        if (_raum.IsValid) PhysicsServer3D.FreeRid(_raum);
        _koerper.Clear();
        _formen.Clear();
        _plaetze.Clear();
        _raum = default;
    }

    private void Anhalten()
    {
        if (!_laeuft) return;
        _laeuft = false;
        SetPhysicsProcess(false);
        PhysicsServer3D.SpaceSetActive(_raum, false);
        (Engine.PhysicsTicksPerSecond, Engine.MaxPhysicsStepsPerFrame) = (_alteSchritte, _alteHoechstzahl);
        foreach (var p in _plaetze) p.Bahn = null;
    }

    private void Aufbauen()
    {
        _raum = PhysicsServer3D.SpaceCreate();
        PhysicsServer3D.AreaSetParam(_raum, PhysicsServer3D.AreaParameter.Gravity, WuerfelModell.Schwerkraft);
        PhysicsServer3D.AreaSetParam(_raum, PhysicsServer3D.AreaParameter.GravityVector, Vector3.Down);
        const float dick = 1f, hoch = 4f, b = WuerfelModell.BrettBreite, t = WuerfelModell.BrettTiefe;
        // Boden, Decke und vier Wände: unten der sichtbare Rand, darüber bündig die unsichtbare Wand
        var teile = new (Vector3 Mitte, Vector3 Groesse)[]
        {
            (new(0, -dick / 2, 0), new(b + 2 * dick, dick, t + 2 * dick)), (new(0, hoch + dick / 2, 0), new(b + 2 * dick, dick, t + 2 * dick)),
            (new(b / 2 + dick / 2, hoch / 2, 0), new(dick, hoch, t + 2 * dick)), (new(-b / 2 - dick / 2, hoch / 2, 0), new(dick, hoch, t + 2 * dick)),
            (new(0, hoch / 2, t / 2 + dick / 2), new(b, hoch, dick)), (new(0, hoch / 2, -t / 2 - dick / 2), new(b, hoch, dick)),
        };
        var formen = teile.Select(x => Kiste(x.Groesse)).ToList();
        var wuerfel = Kiste(Vector3.One * WuerfelModell.Kante);
        for (var i = 0; i < Bretter; i++)
        {
            var platz = new Platz { Mitte = new Vector3((i % 4 - 1.5f) * Brettabstand, 0, (i / 4 - 1.5f) * Brettabstand) };
            var brett = Koerper(PhysicsServer3D.BodyMode.Static, 0.5f);
            for (var k = 0; k < teile.Length; k++) PhysicsServer3D.BodyAddShape(brett, formen[k], new Transform3D(Basis.Identity, teile[k].Mitte));
            PhysicsServer3D.BodySetState(brett, PhysicsServer3D.BodyState.Transform, new Transform3D(Basis.Identity, platz.Mitte));
            for (var w = 0; w < 2; w++)
            {
                var k = platz.Wuerfel[w] = Koerper(PhysicsServer3D.BodyMode.Rigid, 0.32f);
                PhysicsServer3D.BodyAddShape(k, wuerfel);
                PhysicsServer3D.BodySetParam(k, PhysicsServer3D.BodyParameter.Mass, 1f);
                PhysicsServer3D.BodySetEnableContinuousCollisionDetection(k, true);
            }
            _plaetze.Add(platz);
        }
    }

    private Rid Kiste(Vector3 groesse)
    {
        var form = PhysicsServer3D.BoxShapeCreate();
        PhysicsServer3D.ShapeSetData(form, groesse / 2);
        _formen.Add(form);
        return form;
    }

    private Rid Koerper(PhysicsServer3D.BodyMode art, float reibung)
    {
        var k = PhysicsServer3D.BodyCreate();
        PhysicsServer3D.BodySetMode(k, art);
        PhysicsServer3D.BodySetSpace(k, _raum);
        PhysicsServer3D.BodySetParam(k, PhysicsServer3D.BodyParameter.Friction, reibung); // es gilt der kleinere Wert der beiden
        PhysicsServer3D.BodySetParam(k, PhysicsServer3D.BodyParameter.Bounce, 0.27f);     // die beiden Werte werden addiert
        _koerper.Add(k);
        return k;
    }

    private float Zwischen(float von, float bis) => von + (float)_zufall.NextDouble() * (bis - von);
    private Vector3 Zufallsrichtung() => new Vector3(Zwischen(-1, 1), Zwischen(-1, 1), Zwischen(-1, 1)).Normalized();

    private void Abwerfen(Platz p)
    {
        const float halbeTiefe = WuerfelModell.BrettTiefe / 2, seite = WuerfelModell.BrettBreite * 0.29f;
        // Die Ansätze gleichmäßig verteilen (3 Stellen × 4 Winkel × 3 Stärken, dazu Streuung), damit für jede Handbewegung etwas Passendes daliegt
        var n = _reihe++;
        var x = seite * (n % 3 - 1 + Zwischen(-0.4f, 0.4f));
        var winkel = WuerfelModell.WinkelBegrenzen(x, -0.6f + 0.4f * (n / 3 % 4) + Zwischen(-0.2f, 0.2f));
        var staerke = Math.Clamp((n / 12 % 3 + Zwischen(0, 1)) / 3f, 0, 1);
        var tempo = Mathf.Lerp(6f, 14f, staerke);
        var vor = new Vector3(Mathf.Sin(winkel), 0, -Mathf.Cos(winkel));
        var v = vor * tempo + Vector3.Up * Zwischen(-1f, 6f);
        var ort = new Vector3(x, Zwischen(0.75f, 1.05f), halbeTiefe - Zwischen(0.35f, 0.5f)); // Platz für beide Würfel vor der vorderen Wand
        var versatz = (vor.Cross(Vector3.Up) * Zwischen(-1, 1) + Vector3.Up * Zwischen(-0.6f, 0.6f) - vor * 0.8f).Normalized() * 0.29f;
        var orte = new[] { ort - versatz / 2, ort + versatz / 2 };
        if (NurLage == Wurflage.Gestapelt) // ein Würfel fällt sacht auf den liegenden
            (orte, v) = (new[] { new Vector3(x * 0.6f, 0.085f, 0.2f), new Vector3(x * 0.6f + Zwischen(-0.05f, 0.05f), 0.27f, 0.2f) }, Vector3.Zero);
        else if (NurLage == Wurflage.Schraeg) // ein Würfel liegt nah am Rand, der andere fällt in die Lücke und lehnt sich an
            (orte, v) = (new[] { new Vector3(x * 0.6f, 0.085f, -halbeTiefe + 0.08f + Zwischen(0.13f, 0.2f)), new Vector3(x * 0.6f, Zwischen(0.2f, 0.28f), -halbeTiefe + 0.1f) }, Vector3.Zero);
        else if (Weit)
            (orte, v) = (new[] { new Vector3(-WuerfelModell.BrettBreite / 2 + 0.12f, 0.3f, -halbeTiefe + 0.12f), new Vector3(WuerfelModell.BrettBreite / 2 - 0.12f, 0.3f, halbeTiefe - 0.12f) }, Vector3.Zero);
        p.Bahn = new Wurfbahn { Ansatz = new WuerfelModell.Ansatz(x, winkel, staerke), Starttempo = v };
        p.Ruhig = 0;
        for (var w = 0; w < 2; w++)
        {
            var sanft = v == Vector3.Zero;
            var basis = !sanft ? new Basis(Zufallsrichtung(), Zwischen(0, Mathf.Tau))
                : NurLage == Wurflage.Schraeg && w == 1 ? new Basis(Vector3.Right, Zwischen(0.3f, 1.2f)) : Basis.Identity;
            PhysicsServer3D.BodySetState(p.Wuerfel[w], PhysicsServer3D.BodyState.Sleeping, false);
            PhysicsServer3D.BodySetState(p.Wuerfel[w], PhysicsServer3D.BodyState.Transform, new Transform3D(basis, p.Mitte + orte[w]));
            PhysicsServer3D.BodySetState(p.Wuerfel[w], PhysicsServer3D.BodyState.LinearVelocity, sanft ? Vector3.Zero : v * Zwischen(0.92f, 1.08f) + Zufallsrichtung() * 0.6f);
            // Drall: vor allem Rollen in Wurfrichtung, dazu Taumeln
            PhysicsServer3D.BodySetState(p.Wuerfel[w], PhysicsServer3D.BodyState.AngularVelocity,
                sanft ? Vector3.Zero : Vector3.Up.Cross(vor) * Zwischen(15f, 42f) + Zufallsrichtung() * Zwischen(5f, 18f));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (var p in _plaetze)
        {
            if (p.Bahn is not { } bahn) continue;
            var ruhig = true;
            var heraus = false;
            for (var w = 0; w < 2; w++)
            {
                var lage = PhysicsServer3D.BodyGetState(p.Wuerfel[w], PhysicsServer3D.BodyState.Transform).AsTransform3D();
                var ort = lage.Origin - p.Mitte;
                bahn.Ort[w].Add(ort);
                bahn.Drehung[w].Add(lage.Basis.Orthonormalized().GetRotationQuaternion());
                ruhig &= PhysicsServer3D.BodyGetState(p.Wuerfel[w], PhysicsServer3D.BodyState.LinearVelocity).AsVector3().Length() < WuerfelModell.RuheTempo
                      && PhysicsServer3D.BodyGetState(p.Wuerfel[w], PhysicsServer3D.BodyState.AngularVelocity).AsVector3().Length() < WuerfelModell.RuheDrehung;
                heraus |= !WuerfelModell.ImBrett(new System.Numerics.Vector3(ort.X, ort.Y, ort.Z));
            }
            p.Ruhig = ruhig ? p.Ruhig + 1 : 0;
            var fertig = p.Ruhig >= WuerfelModell.Ruhezeit * WuerfelModell.SchritteJeSekunde;
            if (fertig || heraus || bahn.Dauer >= WuerfelModell.Hoechstdauer) Abschliessen(p, bahn, fertig && !heraus);
        }
        if (_plaetze.All(p => p.Bahn is null)) Anhalten();
    }

    private void Abschliessen(Platz p, Wurfbahn bahn, bool ruhig)
    {
        p.Bahn = null;
        bahn.Lage = WuerfelModell.Beurteilen(new[] { 0, 1 }.Select(w => (Num(bahn.Ort[w][^1]), Num(bahn.Drehung[w][^1]))).ToList(), ruhig);
        Gezaehlt[(int)bahn.Lage]++;
        if (bahn.Lage != Wurflage.Fehler)
        {
            AufschlaegeFinden(bahn);
            if (NurLage is null || NurLage == bahn.Lage) _bahnen.Add(bahn);
        }
        Aufgezeichnet?.Invoke(bahn);
        if (_bahnen.Count + _plaetze.Count(q => q.Bahn is not null) < Voll) Abwerfen(p);
    }

    /// <summary>Aufschläge aus den Sprüngen im Tempo: Zwischen zwei Schritten ändert die Schwerkraft es kaum, ein Stoß deutlich.</summary>
    private static void AufschlaegeFinden(Wurfbahn bahn)
    {
        const float dt = 1f / WuerfelModell.SchritteJeSekunde;
        for (var w = 0; w < 2; w++)
        {
            var letzter = -1f;
            for (var i = 2; i < bahn.Ort[w].Count; i++)
            {
                var sprung = (bahn.Ort[w][i] - 2 * bahn.Ort[w][i - 1] + bahn.Ort[w][i - 2]) / dt + Vector3.Up * WuerfelModell.Schwerkraft * dt;
                if (sprung.Length() < 1.2f || i * dt - letzter < 0.03f) continue;
                letzter = i * dt;
                var o = bahn.Ort[w][i];
                var rand = Mathf.Abs(sprung.Y) < new Vector2(sprung.X, sprung.Z).Length()
                    && (Mathf.Abs(o.X) > WuerfelModell.BrettBreite / 2 - 0.2f || Mathf.Abs(o.Z) > WuerfelModell.BrettTiefe / 2 - 0.2f);
                bahn.Aufschlaege.Add((letzter, Mathf.Clamp(sprung.Length() / 15f, 0, 1), rand));
            }
        }
        bahn.Aufschlaege.Sort((a, b) => a.Zeit.CompareTo(b.Zeit));
    }

    internal static System.Numerics.Vector3 Num(Vector3 v) => new(v.X, v.Y, v.Z);
    internal static System.Numerics.Quaternion Num(Quaternion q) => new(q.X, q.Y, q.Z, q.W);
}
