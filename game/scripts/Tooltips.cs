using System.Text;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Tooltips des Spiels (PR #214), Vorbild ist die Bedienung in Crusader Kings 3 (nur die Mechanik):
///   • <b>Festheften:</b> Ein Tooltip zeigt oben rechts einen kleinen Füllkreis. Ist er nach <see cref="Fenster.TooltipFestZeit"/> voll – oder drückt man die
///     mittlere Maustaste bzw. T –, wird der Tooltip ein kleines Fenster mit ✕, das stehen bleibt und sich verschieben lässt.
///   • <b>Verweise:</b> Im Text steht <c>[[kennung]]</c> oder <c>[[kennung|Anzeigetext]]</c>. Das wird unterstrichen; verweilt die Maus darauf, öffnet sich ein
///     Tooltip zum Begriff (<see cref="BegriffSuchen"/>), der selbst wieder Verweise haben und festgeheftet werden kann – beliebig tief. Ein Klick heftet gleich fest. Das gilt auch in festen Tooltips; der neue Tooltip erscheint neben der Maus und bleibt offen, solange die Maus auf dem Verweis oder in ihm ist.
///
/// Wie es zu den rund 170 vorhandenen <c>TooltipText</c>-Stellen kommt, ohne sie umzubauen: Der eingebaute Tooltip ist in <c>project.godot</c> ausgeschaltet
/// (<c>gui/timers/tooltip_delay_sec</c> riesig). Dieser Autoload fragt jedes Bild, über welchem Steuerelement die Maus steht
/// (<see cref="Viewport.GuiGetHoveredControl"/>), liest dessen <see cref="Control.GetTooltip"/> – wie der eingebaute Tooltip, auch von den Eltern, bis ein Steuerelement
/// die Maus für sich beansprucht – und zeigt den Text im Stil der Tafeln.
///
/// Kein eigener Text für Begriffe: Den liefert das Lexikon über <see cref="BegriffSuchen"/>. Ohne Lexikon (oder ohne Treffer) bleibt ein Verweis normaler Text.
/// </summary>
public partial class Tooltips : Node
{
    /// <summary>Vom Lexikon gesetzt: Titel und Text zu einer Kennung, null bei keinem Treffer (der Verweis bleibt dann einfacher Text).</summary>
    public static Func<string, (string Titel, string Text)?>? BegriffSuchen;

    /// <summary>Vom Lexikon gesetzt: öffnet das Lexikon bei dieser Kennung; der feste Tooltip eines Begriffs bekommt dafür einen Knopf „Im Lexikon“.</summary>
    public static Action<string>? LexikonOeffnen;

    /// <summary>
    /// Vom Lexikon gesetzt (<c>Lexikon.VerweiseEinsetzen</c>): bekommt Text und Kennung des Begriffs, dem der Tooltip gehört (null bei normalen Tooltips),
    /// und macht aus Wörtern, die einen Lexikon-Titel nennen, Verweise – so verlinken auch die vorhandenen Tooltips ohne <c>[[…]]</c>.
    /// </summary>
    public static Func<string, string?, string>? VerweiseErgaenzen;

    /// <summary>Sekunden, die die Maus auf einem Steuerelement ruhen muss, bis sein Tooltip erscheint (wie der eingebaute Tooltip).</summary>
    private const double Verzoegerung = 0.5;
    /// <summary>Sekunden, die die Maus auf einem Verweis ruhen muss, bis sein Begriff erscheint.</summary>
    private const double VerweisVerzoegerung = 0.2;
    /// <summary>Sekunden, die ein Tooltip nach dem Weggehen der Maus bleibt – so lange braucht die Maus von der Quelle in den Tooltip.</summary>
    private const double Nachlauf = 0.4;

    /// <summary>Gruppe der Menüs (Spielmenü, Einstellungen, Hilfe, Jahresbericht): Liegt eines darüber, weichen festgeheftete Tooltips.</summary>
    public const string MenueGruppe = "rg_menue";

    private static Control? FensterVon(Control? wer)
    {
        for (Node? n = wer; n is not null; n = n.GetParent())
            if (n is Control c && (c.IsInGroup(MenueGruppe) || Fensterrahmen.Von(c) is not null))
                return c;
        return null;
    }

    private IEnumerable<ulong> OffeneMenues() =>
        GetTree().GetNodesInGroup(MenueGruppe).OfType<Control>().Where(m => m.IsVisibleInTree()).Select(m => m.GetInstanceId());

    /// <summary>Muss dieser festgeheftete Tooltip weichen (<see cref="TooltipSchliessRegel"/>)?</summary>
    private bool Weicht(Tipp t)
    {
        var lebt = t.Fenster is null || IsInstanceValid(t.Fenster) && t.Fenster.IsVisibleInTree();
        var eigenes = t.Fenster is { } f && IsInstanceValid(f) ? f.GetInstanceId() : (ulong?)null;
        return TooltipSchliessRegel.Schliessen(t.Bewusst, eigenes, lebt, t.MenuesDamals, OffeneMenues(), t.FensterDamals, Fensterrahmen.Offene(),
            t.DarueberDamals, lebt && t.Fenster is { } eigen ? Fensterrahmen.Ueber(eigen) : Array.Empty<ulong>());
    }

    private const string MerkTitel = "rg_tipp_titel", MerkFarbe = "rg_tipp_farbe";

    /// <summary>Gibt dem Tooltip eines Steuerelements eine Titelzeile und, für Waren, die Farbe der Wertigkeit für Titel und Rahmen.</summary>
    public static void Merken(Control wer, string titel, Color? farbe = null)
    {
        wer.SetMeta(MerkTitel, titel);
        if (farbe is { } f) wer.SetMeta(MerkFarbe, f);
        else if (wer.HasMeta(MerkFarbe)) wer.RemoveMeta(MerkFarbe);
    }

    private static Color? GemerkteFarbe(Control? wer) => wer is not null && wer.HasMeta(MerkFarbe) ? wer.GetMeta(MerkFarbe).AsColor() : null;

    private static Theme Thema => _thema ??= GD.Load<Theme>("res://scenes/tooltip_thema.tres");
    private static Theme? _thema;
    private static Color Gold => Thema.GetColor("gold", "TooltipFarben");
    private static int MaxBreite => Thema.GetConstant("breite", "TooltipMasse");
    private static int Schriftgroesse => Thema.GetConstant("schrift", "TooltipMasse");
    private static Color Hell => Thema.GetColor("hell", "TooltipFarben");

    private sealed class Tipp
    {
        public PanelContainer Tafel = null!;
        public RichTextLabel Text = null!;
        public Control Kreis = null!;
        public Control Rechts = null!;
        public VBoxContainer Spalte = null!;
        public Control? Quelle;
        public Control? Fenster; // Fenster oder Menü, aus dem er stammt (null: Anzeige außerhalb)
        public bool Bewusst;     // mit T, mittlerer Taste oder Klick festgeheftet
        public HashSet<ulong> FensterDamals = new(), MenuesDamals = new(), DarueberDamals = new();
        public Color? Farbe; // Rahmen in der Wertigkeit (nur Waren, sonst grau aus dem Thema)
        public Label? Kopf;
        public Tipp? Eltern;
        public List<Tipp> Kinder = new();
        public string Roh = "";
        public string? Kennung;
        public bool Fest, Gezogen;
        public double Fuellung, Inaktiv;
        public string? VerweisUnterMaus;
        public double VerweisSeit;
        public Vector2 Anker, Griff;
        public Rect2? Zeiger; // wo der Zeiger beim Öffnen lag: eingefroren, damit der Tooltip nicht mit der Hand wandert
        public int Bilder;
    }

    private CanvasLayer _ebene = null!;
    private readonly List<Tipp> _tipps = new();
    private Control? _quelle;
    private string _quelleText = "";
    private double _quelleSeit;
    private bool _unterdrueckt;

    /// <summary>Für Klicktests (<c>--tiptest=1</c>): Begriffe, wenn das Lexikon keine liefert, und ein Knopf mit einem Tooltip voller Verweise.</summary>
    private static readonly Dictionary<string, (string Titel, string Text)> Testbegriffe = new()
    {
        ["zunft"] = ("Zunft", "Der Zusammenschluss der Handwerker einer Stadt. Sie wacht über [[lehrling|Ausbildung]] und [[meister|Meistergrade]]."),
        ["lehrling"] = ("Lehrling", "Wer ein Handwerk lernt. Nach den Lehrjahren wird er Geselle, später vielleicht [[meister|Meister]]."),
        ["meister"] = ("Meister", "Wer die Meisterprüfung der [[zunft|Zunft]] besteht, darf eine eigene [[werkstatt]] führen."),
        ["werkstatt"] = ("Werkstatt", "Hier arbeiten Meister, Gesellen und [[lehrling|Lehrlinge]]. Der Ertrag hängt vom Meistergrad ab."),
    };

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _ebene = new CanvasLayer { Layer = 110, Name = "Tooltips" };
        AddChild(_ebene);
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--tiptest")))
        {
            var knopf = new Button
            {
                Text = "Tooltip-Test", FocusMode = Control.FocusModeEnum.None,
                TooltipText = "Die [[zunft|Zunft]] ordnet das Handwerk. Mehr zu [[meister]], [[werkstatt]] und [[unbekannt|einem Unbekannten]].\n(Verweilen: festheften)",
            };
            knopf.Position = new Vector2(620, 300);
            knopf.CustomMinimumSize = new Vector2(160, 40);
            var testEbene = new CanvasLayer { Layer = 90 };
            testEbene.AddChild(knopf);
            AddChild(testEbene);
        }
        if (OS.GetCmdlineUserArgs().Contains("--verweistest=1"))
            foreach (var satz in new[] { "Das Haus zahlt Steuern an den Stadtrat.", "Die Märkte öffnen um 8 Uhr; ein Betrieb braucht Gesellen.", "Aktionspunkte und Aktionspunkte, [[markt]] schon verlinkt, Stadtrats-Sitzung." })
                GD.PushWarning("VERWEISTEST " + satz + "  =>  " + Lexikon.VerweiseEinsetzen(satz));
        // --tooltipfest=<Sekunden|taste> für Klicktests (gilt nur für diesen Start)
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (!arg.StartsWith("--tooltipfest=")) continue;
            var wert = arg["--tooltipfest=".Length..];
            if (wert == "taste") Fenster.TooltipFestSetzen(Fenster.TooltipFestZeit, true, speichern: false);
            else if (double.TryParse(wert, System.Globalization.CultureInfo.InvariantCulture, out var sekunden))
                Fenster.TooltipFestSetzen(sekunden, false, speichern: false);
        }
    }

    // ── Eingabe ─────────────────────────────────────────────────────────────

    public override void _Input(InputEvent eingabe)
    {
        switch (eingabe)
        {
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.T, CtrlPressed: false, AltPressed: false, ShiftPressed: false }:
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Middle }:
                if (Ziel() is { } ziel)
                {
                    Festmachen(ziel, bewusst: true);
                    GetViewport().SetInputAsHandled();
                }
                break;
            case InputEventMouseButton { Pressed: true }:
                // Ein Klick außerhalb der Tooltips beendet die losen (wie beim eingebauten Tooltip) und bis zum nächsten Steuerelement kommt keiner wieder
                var maus = GetViewport().GetMousePosition();
                if (!ZeigerRegel.KlickNimmtTooltip(Mauszeiger.Einordnen(GetViewport().GuiGetHoveredControl()))) break;
                if (!_tipps.Any(t => t.Tafel.GetGlobalRect().HasPoint(maus)))
                {
                    foreach (var wurzel in _tipps.Where(t => !t.Fest && t.Eltern is null).ToArray()) Entfernen(wurzel);
                    _unterdrueckt = true;
                }
                break;
        }
    }

    /// <summary>Der Tooltip, den T bzw. die mittlere Maustaste festheftet: der jüngste lose unter der Maus oder an der gehaltenen Quelle.</summary>
    private Tipp? Ziel()
    {
        var maus = GetViewport().GetMousePosition();
        return _tipps.LastOrDefault(t => !t.Fest && (t.Tafel.GetGlobalRect().HasPoint(maus) || QuelleGehalten(t)));
    }

    /// <summary>Esc: schließt den obersten festen Tooltip. false, wenn keiner offen ist.</summary>
    public static bool ObersteFesteSchliessen() => _instanz?.ObersteFeste() ?? false;

    /// <summary>
    /// Alle Hinweise schließen, auch festgeheftete, deren Quelle unter <paramref name="wurzel"/> liegt: Zeigt der Bereich etwas anderes (andere
    /// Ware), gelten sie nicht mehr.
    /// </summary>
    public static void SchliessenAus(Node wurzel)
    {
        if (_instanz is null) return;
        // Auch über das Fenster, aus dem er stammt: Die Quelle eines festgehefteten Hinweises kann beim Neuaufbau verschwunden sein
        bool Darunter(Node? n) => n is not null && IsInstanceValid(n) && (n == wurzel || wurzel.IsAncestorOf(n));
        foreach (var t in _instanz._tipps.Where(x => Darunter(x.Quelle) || Darunter(x.Fenster)).ToArray())
            _instanz.Entfernen(t, auchFeste: true);
    }

    /// <summary>Schließt alle Tooltips, auch die festen (Taste X).</summary>
    public static void AlleSchliessen()
    {
        if (_instanz is null) return;
        foreach (var t in _instanz._tipps.ToArray()) _instanz.Entfernen(t, auchFeste: true);
    }

    /// <summary>Ist ein fester Tooltip offen?</summary>
    public static bool FesteOffen => _instanz?._tipps.Any(t => t.Fest) ?? false;

    private static Tooltips? _instanz;

    /// <summary>Das laufende Ziehen soll ohne neue Hinweise bleiben (Karrenfenster); gilt nur bis zum Ende dieses Ziehens.</summary>
    public static bool ZiehenOhneHinweise;

    public override void _EnterTree() => _instanz = this;

    public override void _ExitTree()
    {
        if (_instanz == this) _instanz = null;
        BegriffSuchen = null;
        LexikonOeffnen = null;
        VerweiseErgaenzen = null;
    }

    private bool ObersteFeste()
    {
        var t = _tipps.LastOrDefault(x => x.Fest);
        if (t is null) return false;
        Entfernen(t, auchFeste: true);
        return true;
    }

    // ── Jedes Bild ──────────────────────────────────────────────────────────

    public override void _Process(double delta)
    {
        var viewport = GetViewport();
        var maus = viewport.GetMousePosition();
        // Während eines Ziehens, das es verlangt (ZiehenOhneHinweise), geht kein neuer Hinweis auf: Er läge über dem Ziel.
        if (!viewport.GuiIsDragging()) ZiehenOhneHinweise = false;
        QuelleAktualisieren(ZiehenOhneHinweise ? null : ListeUnterMaus(maus) ?? viewport.GuiGetHoveredControl(), delta);

        if (_quelle is not null && _quelleSeit >= Verzoegerung && !_unterdrueckt && _quelleText != ""
            && !_tipps.Any(t => t.Eltern is null && t.Quelle == _quelle)) // auch nicht neben einem festgehefteten: nie zwei gleiche
        {
            foreach (var alt in _tipps.Where(t => !t.Fest && t.Eltern is null).ToArray()) Entfernen(alt);
            Neu(null, _quelleText, null, null, _quelle, maus);
        }

        var sichtbar = viewport.GetVisibleRect().Size;
        foreach (var t in _tipps.ToArray())
        {
            if (!IsInstanceValid(t.Tafel)) continue;
            t.Bilder++;
            if (t.Bilder == 2) t.Tafel.Modulate = Colors.White; // erst zeigen, wenn die Größe feststeht

            if (t.Gezogen)
            {
                if (Input.IsMouseButtonPressed(MouseButton.Left))
                    t.Tafel.GlobalPosition = Klemmen(maus - t.Griff, t.Tafel.Size, sichtbar);
                else
                    t.Gezogen = false;
            }
            else if (!t.Fest)
                t.Tafel.GlobalPosition = t.Eltern is { } vater && IsInstanceValid(vater.Tafel)
                    ? LageNebenEltern(t.Anker, t.Tafel.Size, sichtbar, vater.Tafel.GetGlobalRect(), t.Zeiger)
                    : _liste is not null && t.Quelle == _liste ? LageNebenListe(t.Anker, t.Tafel.Size, sichtbar, _liste.GetGlobalRect(), t.Zeiger)
                    : NaheQuelle(t) is { } quelle ? LageAmSteuerelement(quelle.GetGlobalRect(), t.Anker, t.Tafel.Size, sichtbar, t.Zeiger)
                    : Lage(t.Anker, t.Tafel.Size, sichtbar, t.Zeiger);

            // Verweilt die Maus auf einem Verweis, öffnet sich dessen Begriff – auch in einem festen Tooltip
            if (t.VerweisUnterMaus is { } kennung)
            {
                t.VerweisSeit += delta;
                if (t.VerweisSeit >= VerweisVerzoegerung && !t.Kinder.Any(k => k.Kennung == kennung))
                    BegriffOeffnen(t, kennung, maus, fest: false);
            }

            // Live: Liefert die Quelle jetzt einen anderen Text (Zahlen, die sich ändern), wird er im offenen Tooltip ersetzt
            if (t.Eltern is null && t.Quelle is { } lebendig && IsInstanceValid(lebendig) && lebendig.IsInsideTree()
                && lebendig.GetTooltip(lebendig.GetLocalMousePosition()) is { Length: > 0 } frisch && frisch != t.Roh) Auffrischen(t, frisch);

            // Titel und Rahmenfarbe der Quelle nachziehen
            if (t.Eltern is null && t.Quelle is { } merkt && IsInstanceValid(merkt) && merkt.HasMeta(MerkTitel))
            {
                if (t.Kopf is { } kopfzeile) kopfzeile.Text = merkt.GetMeta(MerkTitel).AsString();
                if (GemerkteFarbe(merkt) != t.Farbe)
                {
                    t.Farbe = GemerkteFarbe(merkt);
                    t.Kopf?.AddThemeColorOverride("font_color", t.Farbe ?? Gold);
                    t.Tafel.QueueRedraw();
                }
            }

            if (t.Fest)
            {
                if (Weicht(t)) Entfernen(t, auchFeste: true);
                continue;
            }

            var imTipp = t.Tafel.GetGlobalRect().HasPoint(maus);
            var gehalten = QuelleGehalten(t);
            if (imTipp || gehalten || t.Kinder.Any(k => Aktiv(k, maus))) t.Inaktiv = 0;
            else
            {
                t.Inaktiv += delta;
                if (t.Inaktiv > Nachlauf) { Entfernen(t); continue; }
            }

            if ((imTipp || gehalten) && !Fenster.TooltipNurMitTaste && !OhneFesthalten(t))
            {
                t.Fuellung += delta;
                t.Kreis.QueueRedraw();
                if (t.Fuellung >= Fenster.TooltipFestZeit) { Festmachen(t); continue; }
            }
        }
    }

    /// <summary>Meta-Name: Ein Steuerelement mit diesem Meta (Wert true) wird beim Verweilen oder Ziehen nicht festgeheftet (Regler im Charaktereditor); T und mittlere Maustaste gehen weiter.</summary>
    public const string NichtFesthalten = "tooltip_nicht_festhalten";

    /// <summary>Meta-Name: Der Tooltip dieses Steuerelements steht direkt unter (sonst über) ihm statt rechts neben der ganzen Hand (Regler im Charaktereditor: die Hand ist groß, der Tooltip stand sonst gut 300 Pixel entfernt).</summary>
    public const string NaheMeta = "tooltip_nah";

    private const string ZeileMeta = "tooltip_zeile";

    /// <summary>Der Tooltip steht unter (sonst über) der ganzen Zeile und verdeckt so keinen Nachbarn des Steuerelements.</summary>
    public static void Unter(Control wer, Control zeile)
    {
        wer.SetMeta(NaheMeta, true);
        wer.SetMeta(ZeileMeta, zeile);
    }

    private static Control? NaheQuelle(Tipp t) => t.Quelle is { } q && IsInstanceValid(q) && q.HasMeta(NaheMeta)
        ? q.HasMeta(ZeileMeta) && q.GetMeta(ZeileMeta).As<Control>() is { } zeile && IsInstanceValid(zeile) ? zeile : q
        : null;

    /// <summary>Schließt die durch Verweilen gehefteten Tooltips (z. B. bevor ein Aufklappmenü aufgeht).</summary>
    public static void VerweilteSchliessen()
    {
        if (_instanz is null) return;
        foreach (var t in _instanz._tipps.Where(x => !x.Bewusst).ToArray()) _instanz.Entfernen(t, auchFeste: true);
    }

    private static Vector2 LageAmSteuerelement(Rect2 quelle, Vector2 anker, Vector2 groesse, Vector2 sichtbar, Rect2? zeiger)
    {
        var rechts = zeiger is { } z ? z.End.X + 6 : 14; // rechts von der Hand, damit sie den Text nicht verdeckt
        var x = Math.Clamp(anker.X + rechts, 4, Math.Max(4, sichtbar.X - groesse.X - 4));
        var unten = quelle.End.Y + 4;
        var y = unten + groesse.Y <= sichtbar.Y - 4 ? unten : Math.Max(4, quelle.Position.Y - 4 - groesse.Y);
        // Am rechten Rand wird der Tooltip nach links geschoben und läge unter der Hand: dann über den Regler (die Hand reicht nach unten)
        if (zeiger is { } h && new Rect2(x, y, groesse).Intersects(new Rect2(anker + h.Position, h.Size)))
            y = Math.Max(4, quelle.Position.Y - 4 - groesse.Y);
        return new Vector2(x, y);
    }

    private static bool OhneFesthalten(Tipp t) => t.Quelle is { } q && IsInstanceValid(q) && q.HasMeta(NichtFesthalten);

    private bool Aktiv(Tipp t, Vector2 maus) =>
        t.Tafel.GetGlobalRect().HasPoint(maus) || QuelleGehalten(t) || t.Kinder.Any(k => Aktiv(k, maus));

    private bool QuelleGehalten(Tipp t) =>
        t.Eltern is null
            ? t.Quelle is not null && t.Quelle == _quelle
            : t.Kennung is not null && t.Eltern.VerweisUnterMaus == t.Kennung;

    /// <summary>Kommt für diese Quelle gerade kein Tooltip, weil ein Klick ihn weggenommen hat? Ein offener, auch festgehefteter, zählt. (Fragezeichen am Mauszeiger.)</summary>
    public static bool Unterdrueckt(Control? quelle) => _instanz is { } t && t._quelle == quelle
        && !ZeigerRegel.HinweisDa(t._unterdrueckt, t._tipps.Any(x => x.Quelle == quelle && x.Eltern is null));

    /// <summary>Hat der letzte Klick die Tooltips weggenommen? Dann wird kein Fragezeichen nachgehalten.</summary>
    public static bool Gedrueckt => _instanz?._unterdrueckt == true;

    /// <summary>Findet das Steuerelement unter der Maus, das einen Tooltip hat (wie der eingebaute: nach oben, bis eins die Maus beansprucht); Text leer, wenn keins.</summary>
    public static (Control? Quelle, string Text) QuelleFinden(Control? unter)
    {
        for (var c = unter; c is not null; c = c.GetParentOrNull<Control>())
        {
            var t = c.GetTooltip(c.GetLocalMousePosition());
            if (!string.IsNullOrEmpty(t)) return (c, t);
            if (c.MouseFilter == Control.MouseFilterEnum.Stop || c.TopLevel) break;
        }
        return (null, "");
    }

    /// <summary>Setzt den Text eines offenen Tooltips neu (gleiche Aufbereitung wie beim Öffnen); Breite und Höhe passen sich an.</summary>
    private void Auffrischen(Tipp t, string roh)
    {
        t.Roh = roh;
        if (VerweiseErgaenzen is { } ergaenzen) roh = ergaenzen(roh, t.Kennung);
        var bbcode = Aufbereiten(roh, out var schlicht);
        var breite = Schriften.Text.GetMultilineStringSize(schlicht, HorizontalAlignment.Left, MaxBreite, Schriftgroesse).X;
        t.Text.CustomMinimumSize = new Vector2(Math.Min(MaxBreite, MathF.Ceiling(breite) + 6), 0);
        t.Text.Text = bbcode;
        t.Tafel.ResetSize();
    }

    /// <summary>
    /// Für Tafeln, die sich neu aufbauen: der Weg (Kindnummern) von <paramref name="wurzel"/> zum Steuerelement, dessen Tooltip gerade offen ist, sonst null.
    /// Nach dem Neuaufbau gibt <see cref="QuelleWiederfinden"/> dem Tooltip das neue Steuerelement an derselben Stelle – er bleibt offen und frischt sich auf.
    /// </summary>
    public static int[]? QuellePfad(Node wurzel)
    {
        if (_instanz?._quelle is not { } quelle || !IsInstanceValid(quelle) || !wurzel.IsAncestorOf(quelle)) return null;
        var pfad = new List<int>();
        for (Node n = quelle; n != wurzel; n = n.GetParent()) pfad.Add(n.GetIndex());
        pfad.Reverse();
        return pfad.ToArray();
    }

    public static void QuelleWiederfinden(Node wurzel, int[]? pfad)
    {
        if (pfad is null || _instanz is not { } t || t._quelle is not { } alt) return;
        Node? n = wurzel;
        foreach (var i in pfad)
        {
            if (n is null || i >= n.GetChildCount()) return;
            n = n.GetChild(i);
        }
        if (n is not Control neu || neu == alt) return;
        foreach (var tipp in t._tipps.Where(x => x.Quelle == alt)) tipp.Quelle = neu;
        t._quelle = neu;
    }

    private void QuelleAktualisieren(Control? unter, double delta)
    {
        if (unter is not null && _ebene.IsAncestorOf(unter)) return; // über einem eigenen Tooltip: Quelle bleibt
        var (quelle, text) = QuelleFinden(unter);
        if (quelle != _quelle)
        {
            _quelle = quelle;
            _quelleSeit = 0;
            _unterdrueckt = false;
        }
        else _quelleSeit += delta;
        _quelleText = text;
    }

    // ── Aufbau ──────────────────────────────────────────────────────────────

    private void BegriffOeffnen(Tipp eltern, string kennung, Vector2 maus, bool fest)
    {
        var bestehend = eltern.Kinder.FirstOrDefault(k => k.Kennung == kennung);
        if (bestehend is not null)
        {
            if (fest && !bestehend.Fest) Festmachen(bestehend, bewusst: true);
            return;
        }
        if (Suchen(kennung) is not { } begriff) return;
        var neu = Neu(begriff.Titel, begriff.Text, eltern, kennung, null, maus);
        if (fest) Festmachen(neu, bewusst: true);
    }

    private static (string Titel, string Text)? Suchen(string kennung)
    {
        if (BegriffSuchen?.Invoke(kennung) is { } treffer) return treffer;
        return Testbegriffe.TryGetValue(kennung, out var test) && OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--tiptest")) ? test : null;
    }

    /// <summary>Die Tafel des Hinweises: eckig, dunkler Grund, dünne Kante (grau, bei Waren in der Farbe der Wertigkeit) – alles aus dem Thema.</summary>
    private static void TafelZeichnen(Tipp t)
    {
        var flaeche = new Rect2(Vector2.Zero, t.Tafel.Size);
        if (Thema.HasIcon("grund", "TooltipTafel"))
            LadeZeichner.Grund(t.Tafel, Thema.GetIcon("grund", "TooltipTafel"), flaeche, Thema.GetConstant("grund_kachel", "TooltipTafel"), Vector2.Zero);
        t.Tafel.DrawRect(flaeche, Thema.GetColor("schleier", "TooltipTafel"));
        var breite = Thema.GetConstant("kante_breite", "TooltipTafel");
        if (breite <= 0) return;
        Color Kante(string seite) => t.Farbe ?? Thema.GetColor(t.Fest ? "kante_fest" : seite, "TooltipTafel");
        LadeZeichner.Kante(t.Tafel, flaeche, breite, Kante("kante_oben"), Kante("kante_rechts"), Kante("kante_unten"), Kante("kante_links"), LadeFlaeche.Seiten.Alle);
    }

    private Tipp Neu(string? titel, string roh, Tipp? eltern, string? kennung, Control? quelle, Vector2 maus)
    {
        var t = new Tipp { Eltern = eltern, Kennung = kennung, Quelle = quelle, Anker = maus, Zeiger = Mauszeiger.ZeigerBereich() };
        eltern?.Kinder.Add(t);
        if (quelle is not null && quelle.HasMeta(MerkTitel)) titel = quelle.GetMeta(MerkTitel).AsString();
        t.Farbe = GemerkteFarbe(quelle);
        t.Fenster = quelle is null ? eltern?.Fenster : FensterVon(quelle);

        t.Tafel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, Modulate = new Color(1, 1, 1, 0) };
        t.Tafel.AddThemeStyleboxOverride("panel", Thema.GetStylebox("lose", "TooltipTafel"));
        t.Tafel.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        t.Tafel.Draw += () => TafelZeichnen(t);
        t.Tafel.Resized += t.Tafel.QueueRedraw;
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 8);
        t.Tafel.AddChild(zeile);
        t.Spalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        t.Spalte.AddThemeConstantOverride("separation", 4);
        zeile.AddChild(t.Spalte);
        if (!string.IsNullOrEmpty(titel))
        {
            var kopf = new Label { Text = titel };
            kopf.AddThemeFontSizeOverride("font_size", Thema.GetConstant("titel", "TooltipMasse")); // ab 20 nimmt Schriften.cs die Überschriftschrift
            kopf.AddThemeColorOverride("font_color", t.Farbe ?? Gold);
            t.Spalte.AddChild(kopf);
            t.Kopf = kopf;
        }

        t.Roh = roh; // der Text, wie ihn die Quelle liefert (zum Vergleichen beim Auffrischen)
        if (VerweiseErgaenzen is { } ergaenzen) roh = ergaenzen(roh, kennung);
        var bbcode = Aufbereiten(roh, out var schlicht);
        t.Text = new RichTextLabel
        {
            BbcodeEnabled = true, FitContent = true, ScrollActive = false, SelectionEnabled = false, ContextMenuEnabled = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Pass,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        t.Text.AddThemeFontOverride("normal_font", Schriften.Text);
        t.Text.AddThemeFontSizeOverride("normal_font_size", Schriftgroesse);
        t.Text.AddThemeColorOverride("default_color", Hell);
        var breite = Schriften.Text.GetMultilineStringSize(schlicht, HorizontalAlignment.Left, MaxBreite, Schriftgroesse).X;
        t.Text.CustomMinimumSize = new Vector2(Math.Min(MaxBreite, MathF.Ceiling(breite) + 6), 0);
        t.Text.Text = bbcode;
        t.Text.MetaHoverStarted += meta => { t.VerweisUnterMaus = meta.AsString(); t.VerweisSeit = 0; };
        t.Text.MetaHoverEnded += _ => t.VerweisUnterMaus = null;
        t.Text.MetaClicked += meta => BegriffOeffnen(t, meta.AsString(), GetViewport().GetMousePosition(), fest: true);
        t.Spalte.AddChild(t.Text);

        // Rechts oben: der Füllkreis, nach dem Festheften das ✕
        t.Rechts = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        zeile.AddChild(t.Rechts);
        t.Kreis = new Control { CustomMinimumSize = new Vector2(18, 18), MouseFilter = Control.MouseFilterEnum.Ignore };
        t.Kreis.Draw += () => KreisZeichnen(t);
        t.Rechts.AddChild(t.Kreis);
        t.Kreis.Visible = !Fenster.TooltipNurMitTaste;
        if (Fenster.TooltipNurMitTaste) t.Rechts.CustomMinimumSize = new Vector2(0, 0);

        t.Tafel.GuiInput += e => ZiehenBeginnen(t, e);
        t.Text.GuiInput += e => ZiehenBeginnen(t, e);
        _ebene.AddChild(t.Tafel);
        _tipps.Add(t);
        return t;
    }

    private void KreisZeichnen(Tipp t)
    {
        var mitte = t.Kreis.Size / 2;
        var radius = Math.Min(mitte.X, mitte.Y) - 2;
        var anteil = Math.Clamp(t.Fuellung / Fenster.TooltipFestZeit, 0, 1);
        if (anteil > 0)
        {
            var punkte = new List<Vector2> { mitte };
            var schritte = Math.Max(2, (int)(32 * anteil));
            for (var i = 0; i <= schritte; i++)
            {
                var winkel = -Mathf.Pi / 2 + (float)anteil * Mathf.Tau * i / schritte;
                punkte.Add(mitte + new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * radius);
            }
            t.Kreis.DrawColoredPolygon(punkte.ToArray(), new Color(Gold, 0.85f));
        }
        t.Kreis.DrawArc(mitte, radius, 0, Mathf.Tau, 28, new Color(Gold, 0.9f), 1.5f, true);
    }

    private void Festmachen(Tipp t, bool bewusst = false)
    {
        if (t.Fest) return;
        t.Fest = true;
        t.Bewusst = bewusst;
        t.MenuesDamals = OffeneMenues().ToHashSet();
        t.FensterDamals = Fensterrahmen.Offene().ToHashSet();
        if (t.Fenster is { } eigen && IsInstanceValid(eigen)) t.DarueberDamals = Fensterrahmen.Ueber(eigen).ToHashSet();
        t.Tafel.AddThemeStyleboxOverride("panel", Thema.GetStylebox("fest", "TooltipTafel"));
        t.Tafel.QueueRedraw();
        t.Kreis.QueueFree();
        t.Rechts.CustomMinimumSize = Vector2.Zero;
        var zu = Kreuz.Knopf(Kreuz.Art.Kreuz, "Schließen (Esc)");
        zu.Pressed += () => Entfernen(t, auchFeste: true);
        t.Rechts.AddChild(zu);
        if (t.Eltern is null) _unterdrueckt = true; // sonst käme für dieselbe Quelle gleich der nächste lose Tooltip
        if (t.Kennung is { } kennung && LexikonOeffnen is { } oeffnen)
        {
            var lexikon = new Button { Text = "Im Lexikon", FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
            lexikon.AddThemeFontSizeOverride("font_size", 14);
            lexikon.Pressed += () => oeffnen(kennung);
            t.Spalte.AddChild(lexikon);
        }
        _ebene.MoveChild(t.Tafel, -1);
    }

    private void ZiehenBeginnen(Tipp t, InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) return;
        _ebene.MoveChild(t.Tafel, -1);
        if (!t.Fest) return;
        t.Gezogen = true;
        t.Griff = GetViewport().GetMousePosition() - t.Tafel.GlobalPosition;
    }

    private void Entfernen(Tipp t, bool auchFeste = false)
    {
        if (!_tipps.Remove(t)) return;
        foreach (var kind in t.Kinder.ToArray())
        {
            if (kind.Fest && !auchFeste) kind.Eltern = null; // ein festes Fenster bleibt, auch wenn sein Ursprung verschwindet
            else Entfernen(kind, auchFeste);
        }
        t.Eltern?.Kinder.Remove(t);
        if (IsInstanceValid(t.Tafel)) t.Tafel.QueueFree();
    }

    // ── Hilfen ──────────────────────────────────────────────────────────────

    /// <summary>Neben der Maus, nie auf dem Mauszeiger (<see cref="TooltipLage"/>); passt es nicht ins Bild, wechselt die Seite.</summary>
    internal static Vector2 Lage(Vector2 anker, Vector2 groesse, Vector2 sichtbar) => Lage(anker, groesse, sichtbar, Mauszeiger.ZeigerBereich());

    /// <summary>
    /// Wie oben, aber mit dem Bild des Zeigers, das beim Öffnen galt (<see cref="Mauszeiger.ZeigerBereich"/> damals aufgehoben). Wer die Lage jedes Bild neu rechnet,
    /// muss diese Fassung nehmen: Das Bild der Hand ändert sich mit Neigung und Haltung, und der Tooltip wanderte sonst leicht mit der Maus mit.
    /// </summary>
    internal static Vector2 Lage(Vector2 anker, Vector2 groesse, Vector2 sichtbar, Rect2? zeiger)
    {
        Rechteck? hand = null;
        if (zeiger is { } z) hand = new Rechteck(anker.X + z.Position.X, anker.Y + z.Position.Y, z.Size.X, z.Size.Y); // der Zeiger stand beim Öffnen am Anker
        var (x, y) = TooltipLage.Berechnen(anker.X, anker.Y, groesse.X, groesse.Y, sichtbar.X, sichtbar.Y, hand);
        return new Vector2((float)x, (float)y);
    }

    /// <summary>
    /// Wie <see cref="Lage"/>, aber ohne den Eltern-Tooltip zu verdecken: Kommt die Stelle neben der Maus mit ihm in Konflikt, steht der neue rechts oder links
    /// daneben (in Höhe der Maus), sonst unter ihm.
    /// </summary>
    private static Vector2 LageNebenEltern(Vector2 anker, Vector2 groesse, Vector2 sichtbar, Rect2 eltern, Rect2? zeiger)
    {
        var p = Lage(anker, groesse, sichtbar, zeiger);
        if (!new Rect2(p, groesse).Intersects(eltern.Grow(-1))) return p;
        var hoehe = Math.Clamp(anker.Y - 14, 4, Math.Max(4, sichtbar.Y - groesse.Y - 4));
        if (eltern.End.X + 6 + groesse.X <= sichtbar.X - 4) return new Vector2(eltern.End.X + 6, hoehe);
        if (eltern.Position.X - 6 - groesse.X >= 4) return new Vector2(eltern.Position.X - 6 - groesse.X, hoehe);
        var unten = eltern.End.Y + 6;
        return unten + groesse.Y <= sichtbar.Y - 4 ? new Vector2(Math.Clamp(anker.X, 4, Math.Max(4, sichtbar.X - groesse.X - 4)), unten) : p;
    }

    private static Vector2 Klemmen(Vector2 p, Vector2 groesse, Vector2 sichtbar) =>
        new(Math.Clamp(p.X, 0, Math.Max(0, sichtbar.X - groesse.X)), Math.Clamp(p.Y, 0, Math.Max(0, sichtbar.Y - groesse.Y)));

    /// <summary>
    /// Wandelt den Text in BBCode: <c>{{Wert}}</c> wird in der Wertfarbe des Themas gesetzt (z. B. <c>{{+12 %}}</c>), <c>[[kennung|Text]]</c> ein unterstrichener
    /// Verweis (nur wenn das Lexikon die Kennung kennt); alle anderen eckigen Klammern werden entschärft, fremdes BBCode wirkt also nicht.
    /// <paramref name="schlicht"/> ist der Text ohne Auszeichnung (zum Messen der Breite).
    /// </summary>
    internal static string Aufbereiten(string roh, out string schlicht)
    {
        var bb = new StringBuilder();
        var pl = new StringBuilder();
        var farbe = Thema.GetColor("wert", "TooltipFarben").ToHtml(false);
        var i = 0;
        while (i < roh.Length)
        {
            var anfang = roh.IndexOf("{{", i, StringComparison.Ordinal);
            var ende = anfang < 0 ? -1 : roh.IndexOf("}}", anfang + 2, StringComparison.Ordinal);
            if (anfang < 0 || ende < 0) { bb.Append(Verweise(roh[i..], out var rest)); pl.Append(rest); break; }
            bb.Append(Verweise(roh[i..anfang], out var vor)); pl.Append(vor);
            var wert = roh[(anfang + 2)..ende];
            bb.Append("[color=#").Append(farbe).Append(']').Append(Entschaerfen(wert)).Append("[/color]");
            pl.Append(wert);
            i = ende + 2;
        }
        schlicht = pl.ToString();
        return bb.ToString();
    }

    private static string Verweise(string roh, out string schlicht)
    {
        var bb = new StringBuilder();
        var pl = new StringBuilder();
        var i = 0;
        while (i < roh.Length)
        {
            var anfang = roh.IndexOf("[[", i, StringComparison.Ordinal);
            var ende = anfang < 0 ? -1 : roh.IndexOf("]]", anfang + 2, StringComparison.Ordinal);
            if (anfang < 0 || ende < 0)
            {
                Anhaengen(bb, pl, roh[i..]);
                break;
            }
            Anhaengen(bb, pl, roh[i..anfang]);
            var inhalt = roh[(anfang + 2)..ende];
            var trenner = inhalt.IndexOf('|');
            var kennung = (trenner < 0 ? inhalt : inhalt[..trenner]).Trim();
            var anzeige = trenner < 0 ? kennung : inhalt[(trenner + 1)..];
            if (kennung != "" && !kennung.Contains('[') && !kennung.Contains(']') && Suchen(kennung) is not null)
            {
                bb.Append("[color=#").Append(Thema.GetColor("verweis", "TooltipFarben").ToHtml(false)).Append("][url=").Append(kennung).Append(']').Append(Entschaerfen(anzeige)).Append("[/url][/color]");
                pl.Append(anzeige);
            }
            else Anhaengen(bb, pl, anzeige);
            i = ende + 2;
        }
        schlicht = pl.ToString();
        return bb.ToString();
    }

    private static void Anhaengen(StringBuilder bb, StringBuilder pl, string text)
    {
        bb.Append(Entschaerfen(text));
        pl.Append(text);
    }

    private static string Entschaerfen(string text) => text.Replace("[", "[lb]");
}
