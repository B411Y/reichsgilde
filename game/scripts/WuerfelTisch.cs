using Godot;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

/// <summary>
/// Der Würfeltisch auf dem Bildschirm: zeigt die <see cref="WuerfelBuehne"/> und führt den Becher.
/// Maus: linke Taste auf dem Becher halten, schütteln, loslassen. Tastatur: Leertaste halten, Pfeile links/rechts (oder A/D) schütteln, loslassen.
/// Controller: A halten, linker Stick, loslassen. Auch ein kurzes Tippen gibt einen ganzen Wurf. Dieselben Tasten kürzen danach die Kamerafahrt an die Würfel ab. Der 3D-Handschuh hält den Becher als Faust.
///
/// So benutzt ihn die Oberfläche: <see cref="Buehne"/>.Vorbereiten() hinter dem Ladebild; <see cref="Augen"/> auf
/// <c>() =&gt; w.Startreihenfolge?.VorgemerkteAugen(konto)</c> setzen (null: gerade kein Wurf nötig, der Becher bleibt stehen); bei
/// <see cref="Gewuerfelt"/> den Befehl <c>StartWerfen</c> schicken und die Ergebnisse zeigen; bei <see cref="Ungueltig"/> höchstens einen Hinweis zeigen;
/// vor der nächsten Runde <see cref="NaechsterWurf"/>. Texte und Tafeln gehören nicht hierher.
/// </summary>
public sealed partial class WuerfelTisch : Control
{
    private enum Halter { Niemand, Maus, Tastatur, Controller, Selbst }

    private readonly TextureRect _flaeche = new() { MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
    private readonly Queue<(double Zeit, Vector2 Ort)> _spur = new();
    private Halter _halter;
    private Vector2 _stelle, _mausBeimWurf;
    private double _uhr, _seit;
    private int _geraet;
    private bool _losgelassen, _handFrei = true;

    public WuerfelBuehne Buehne { get; } = new() { Name = "Buehne" };

    /// <summary>Was der nächste gültige Wurf zeigt; null: Es darf gerade nicht geworfen werden.</summary>
    public Func<Augen?>? Augen { get; set; }

    /// <summary>Ein gültiger Wurf liegt still: jetzt <c>StartWerfen</c> an den Kern.</summary>
    public event Action? Gewuerfelt;

    /// <summary>Der Wurf gilt nicht (schräg oder gestapelt); die Würfel wandern von selbst zurück in den Becher.</summary>
    public event Action? Ungueltig;

    /// <summary>Die Hand hat den Becher genommen: Ein Hinweis zum vorigen Wurf ist jetzt überholt.</summary>
    public event Action? Genommen;

    /// <summary>Der Becher wirft von selbst, sobald er darf und die Kerze brennt (Klicktest <c>--wurfauto=1</c>).</summary>
    public bool Selbst { get; set; }

    /// <summary>Über dem Tisch steht ein Menü: Der Becher bleibt stehen, bis es wieder zu ist.</summary>
    public bool Gesperrt { get; set; }

    public WuerfelTisch()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ProcessPriority = 1; // nach der Bühne, damit die Hand am Becher dieses Bildes liegt und nicht am vorigen
    }

    public override void _Ready()
    {
        AddChild(Buehne);
        AddChild(_flaeche);
        _flaeche.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _flaeche.Texture = Buehne.Bild;
        Buehne.WurfEnde += gueltig => (gueltig ? Gewuerfelt : Ungueltig)?.Invoke();
        AddChild(new KlangWuerfel(Buehne) { Name = "Klang" });
    }

    public override void _ExitTree() => HandschuhZeiger.Fuehrung = null;

    /// <summary>Holt die Würfel nach einem gültigen Wurf zurück in den Becher.</summary>
    public void NaechsterWurf() => Buehne.Einsammeln();

    private bool Darf => !Gesperrt && IsVisibleInTree() && Buehne.Lage == Buehnenlage.Ruht && Augen?.Invoke() is not null;

    private Vector2 MausStelle => GetLocalMousePosition() / Size;

    public override void _GuiInput(InputEvent eingabe)
    {
        if (eingabe is not InputEventMouseButton { ButtonIndex: MouseButton.Left } taste) return;
        if (taste.Pressed && !Gesperrt && Buehne.FahrtAbkuerzen()) { }
        else if (taste.Pressed && Darf && Buehne.UeberBecher(taste.Position / Size)) Nehmen(Halter.Maus);
        AcceptEvent();
    }

    public override void _Input(InputEvent eingabe)
    {
        if (!IsVisibleInTree()) return;
        // Das Loslassen hier und nicht in _GuiInput: Verliert das Fenster kurz den Fokus, vergisst Godot, welcher Tafel die Maus gehört
        if (eingabe is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && _halter == Halter.Maus) _losgelassen = true;
        var (halter, unten) = eingabe switch
        {
            InputEventKey { Echo: false, PhysicalKeycode: Key.Space } t => (Halter.Tastatur, t.Pressed),
            InputEventKey { Echo: false, Keycode: Key.Space } t => (Halter.Tastatur, t.Pressed),
            InputEventJoypadButton { ButtonIndex: JoyButton.A } j => (Halter.Controller, j.Pressed),
            _ => (Halter.Niemand, false),
        };
        if (halter == Halter.Niemand || (Gesperrt && unten)) return;
        if (unten && (Fensterrahmen.IrgendeinesOffen || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)) return; // die Taste gehört dem Fenster, das über dem Tisch offen ist (Lexikon, Markt)
        if (unten && Buehne.FahrtAbkuerzen()) { }
        else if (unten && Darf)
        {
            _geraet = eingabe.Device;
            Nehmen(halter);
        }
        else if (!unten && _halter == halter) _losgelassen = true;
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Eine Leertaste, die gerade nichts bewirkt (die Würfel rollen noch), schaltet nicht ungesehen die Pause der Partie um.</summary>
    public override void _UnhandledInput(InputEvent eingabe)
    {
        if (!Gesperrt && IsVisibleInTree() && eingabe is InputEventKey { Keycode: Key.Space } or InputEventKey { PhysicalKeycode: Key.Space }) GetViewport().SetInputAsHandled();
    }

    /// <summary>Ist die Taste noch unten? Geht sie hoch, ohne dass ein Loslassen ankommt (Fenster gewechselt, Gerät weg), kommt der Becher ohne Wurf zurück.</summary>
    private bool NochGedrueckt => _halter switch
    {
        Halter.Maus => Input.IsMouseButtonPressed(MouseButton.Left),
        Halter.Tastatur => Input.IsPhysicalKeyPressed(Key.Space) || Input.IsKeyPressed(Key.Space),
        Halter.Controller => Input.IsJoyButtonPressed(_geraet, JoyButton.A),
        _ => true,
    };

    private void Nehmen(Halter halter)
    {
        if (!Buehne.BecherNehmen()) return;
        (_halter, _losgelassen, _handFrei, _seit) = (halter, false, false, _uhr);
        _stelle = halter == Halter.Maus ? MausStelle : Buehne.StelleUeber(0.45f, 0.85f);
        _spur.Clear();
        Genommen?.Invoke();
    }

    public override void _Process(double delta)
    {
        _uhr += delta;
        var skala = GetWindow().GetFinalTransform().Scale;
        Buehne.Groesse(IsVisibleInTree() ? (Vector2I)(Size * skala).Round() : Vector2I.Zero);
        if (Size.X < 1 || Size.Y < 1) return;
        if (Selbst && _halter == Halter.Niemand && Buehne.Bereit && Buehne.HellGenug && Darf) Nehmen(Halter.Selbst);
        if (_halter != Halter.Niemand) Fuehren(delta);
        HandZeigen();
    }

    private void Fuehren(double delta)
    {
        if (Gesperrt || (!_losgelassen && !NochGedrueckt)) { _halter = Halter.Niemand; Buehne.BecherAblegen(); return; }
        var t = (float)(_uhr - _seit);
        var seite = 0f;
        switch (_halter)
        {
            case Halter.Maus:
                _stelle = MausStelle;
                break;
            case Halter.Tastatur:
                seite = (Input.IsPhysicalKeyPressed(Key.Right) || Input.IsPhysicalKeyPressed(Key.D) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Left) || Input.IsPhysicalKeyPressed(Key.A) ? 1 : 0);
                _stelle = _stelle.Lerp(Buehne.StelleUeber(0.15f + seite * 0.64f, 0.85f), 1 - Mathf.Exp(-(float)delta / 0.05f));
                break;
            case Halter.Controller:
                var stick = new Vector2(Input.GetJoyAxis(_geraet, JoyAxis.LeftX), Input.GetJoyAxis(_geraet, JoyAxis.LeftY));
                if (stick.Length() < 0.15f) stick = Vector2.Zero;
                seite = stick.X;
                _stelle = _stelle.Lerp(Buehne.StelleUeber(0.15f + stick.X * 0.84f, 0.85f + stick.Y * 0.35f), 1 - Mathf.Exp(-(float)delta / 0.04f));
                break;
            case Halter.Selbst:
                _stelle = Buehne.StelleUeber(0.15f + 0.35f * Mathf.Sin(t * 17) * Mathf.Min(1, t * 3), 0.9f + 0.09f * Mathf.Sin(t * 23) - 0.36f * Mathf.SmoothStep(1.25f, 1.4f, t));
                _losgelassen |= t > 1.4f;
                break;
        }
        Buehne.BecherFuehren(_stelle);
        _spur.Enqueue((_uhr, _stelle));
        while (_spur.Count > 2 && _uhr - _spur.Peek().Zeit > 0.09) _spur.Dequeue();
        if (!_losgelassen || t < 0.12f) return; // auch ein kurzes Tippen: Die Hand hebt den Becher erst an
        if (Augen?.Invoke() is not { } augen) { _halter = Halter.Niemand; Buehne.BecherAblegen(); return; }

        var (zeit, ort) = _spur.Peek();
        var tempo = (_stelle - ort) * new Vector2(Size.X / Size.Y, 1) / Buehne.BrettHoehe / (float)Math.Max(_uhr - zeit, 0.01); // Bretthöhen je Sekunde, in jedem Bild dieselbe Hand
        var richtung = tempo.Length() > 0.4f ? new Vector2(tempo.X, -tempo.Y) : Buehne.ZumBrett(_stelle);
        if (_halter is Halter.Tastatur) richtung = new Vector2(seite * 0.6f, 1);
        var staerke = Mathf.Clamp(0.12f + 0.26f * tempo.Length() + 0.3f * Buehne.Schwung, 0, 1);
        // Liegt noch keine Bahn bereit, bleibt der Becher in der Hand und wirft, sobald eine da ist
        if (!Buehne.Bereit || !Buehne.Werfen(richtung, staerke, augen)) return;
        _mausBeimWurf = GetLocalMousePosition();
        _halter = Halter.Niemand;
    }

    /// <summary>Die Hand hält den Becher, bis er wieder steht – und bleibt danach dort, solange die Maus ruht, damit sie die Augen nicht verdeckt.</summary>
    private void HandZeigen()
    {
        if (_handFrei) return;
        var haelt = _halter != Halter.Niemand || !Buehne.BecherSteht;
        _handFrei = !haelt && (Buehne.Lage == Buehnenlage.Ruht || GetLocalMousePosition().DistanceTo(_mausBeimWurf) > 12);
        HandschuhZeiger.Fuehrung = _handFrei ? null : (GetGlobalTransformWithCanvas() * (Buehne.Griff * Size), Size.Y * Buehne.BrettHoehe * GetWindow().GetFinalTransform().Scale.Y * 0.376);
    }
}
