using Godot;

namespace Reichsgilde;

/// <summary>
/// Hält eine Tafel innerhalb des Fensters: Ist ihr Inhalt höher (oder breiter) als das Fenster, wird er
/// gerollt statt abgeschnitten. Passt der Inhalt, ist die Tafel genau so groß wie vorher und ohne Balken.
///
/// Warum ein eigenes Steuerelement? Ein ScrollContainer hat in Godot keine „natürliche" Größe: Er ist so
/// klein, wie man ihn macht. Ohne Hilfe wäre jede Tafel entweder winzig oder immer gleich hoch. Der
/// Rollbereich misst deshalb jedes Bild seinen Inhalt und setzt seine Mindestgröße auf
/// min(Inhalt, Platz im Fenster). Das ist billig – es sind nur ein paar Zahlen.
///
/// Benutzung: <see cref="Einhuellen"/> am Ende des Aufbaus einer Tafel aufrufen.
/// </summary>
public partial class Rollbereich : ScrollContainer
{
    private PanelContainer _tafel = null!;
    private Control _inhalt = null!;
    private Vector2 _gemessen; // die Größe, die das vorige Bild gemessen hat

    /// <summary>Luft zwischen Tafel und Fensterrand (je Seite) – wie der Abstand der Ecktafeln.</summary>
    public float Abstand { get; set; } = StandardAbstand;
    internal const float StandardAbstand = 16;

    /// <summary>Zusätzlich frei zu haltender Platz oben und unten (Kopfzeile mit Zeitstrahl, Betriebsleiste) – für die Tafeln rechts.</summary>
    public float ObenFrei { get; set; }
    public float UntenFrei { get; set; }

    /// <summary>Höhe, die oben für die Zeitleiste frei bleibt (Einheiten der Oberfläche; aus dem Thema der Lade).</summary>
    public static float KopfHoehe => LadeStil.Mass("kopf_hoehe");

    /// <summary>Höhe, die unten für die Lade frei bleibt (Einheiten der Oberfläche; aus dem Thema der Lade).</summary>
    public static float LeistenHoehe => LadeStil.Mass("leisten_hoehe");

    /// <summary>Höhe der Siegel-Ecke unten rechts (0: keine Siegel). Die Tafeln rechts lassen den Platz frei, statt die Siegel zu verdecken (Benachrichtigungen).</summary>
    public static float EckeHoehe { get; set; }

    private const string RechtsMerker = "rg_rechts";
    private const string VersatzMerker = "rg_versatz"; // so viele Pixel weiter links, weil rechts schon eine Tafel steht

    /// <summary>
    /// Heftet eine Tafel rechts an den Rand, unter Kopfzeile und Zeitstrahl und über der Betriebsleiste (PR #197): Dort stehen die Tafeln, die
    /// ein Klick öffnet (Auswahl, Wohnhaus, Bericht, Bauen, Weg). Die Tafel muss schon eingehüllt sein (<see cref="Einhuellen"/>).
    /// <paramref name="versatz"/>: Platz für eine Tafel, die schon rechts steht (Wegtafel neben der Bautafel).
    /// </summary>
    public static void RechtsAnheften(PanelContainer tafel, float versatz = 0)
    {
        tafel.SetMeta(VersatzMerker, versatz);
        tafel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, 16 + Fenster.Randabstand); // Randabstand: Einstellung für breite Bilder
        tafel.SetMeta(RechtsMerker, true); // der Rollbereich hält den Abstand nach, wenn die Einstellung sich ändert
        tafel.GrowHorizontal = Control.GrowDirection.Begin; // wächst nach links ins Bild
        tafel.GrowVertical = Control.GrowDirection.End;
        tafel.Position = new Vector2(tafel.Position.X, KopfHoehe);
        if (tafel.GetNodeOrNull<Rollbereich>("Rollbereich") is { } rolle)
        {
            rolle.ObenFrei = KopfHoehe - rolle.Abstand;
            rolle.UntenFrei = LeistenHoehe - rolle.Abstand;
        }
        tafel.OffsetLeft -= versatz;
        tafel.OffsetRight -= versatz;
    }

    /// <summary>
    /// Legt einen Rollbereich zwischen die Tafel und ihren Inhalt (das einzige Kind, meist ein MarginContainer).
    /// Eine feste Breite der Tafel wandert auf den Inhalt – sonst könnte die Tafel nie schmaler als das Fenster werden.
    /// </summary>
    public static Rollbereich Einhuellen(PanelContainer tafel, float abstand = StandardAbstand)
    {
        var inhalt = tafel.GetChild<Control>(0);
        var rolle = new Rollbereich { _tafel = tafel, _inhalt = inhalt, Abstand = abstand, Name = "Rollbereich" };
        var breite = tafel.CustomMinimumSize.X;
        if (breite > 0)
        {
            var rahmen = tafel.GetThemeStylebox("panel").GetMinimumSize().X;
            inhalt.CustomMinimumSize = new Vector2(Mathf.Max(inhalt.CustomMinimumSize.X, breite - rahmen), inhalt.CustomMinimumSize.Y);
            tafel.CustomMinimumSize = new Vector2(0, tafel.CustomMinimumSize.Y);
        }
        tafel.AddChild(rolle);
        inhalt.Reparent(rolle, false); // Reparent behält den Besitzer – %Namen aus der Szene finden ihn weiter
        return rolle;
    }

    public override void _Ready()
    {
        HorizontalScrollMode = ScrollMode.Auto;
        VerticalScrollMode = ScrollMode.Auto;
        // Mausrad über einer Tafel rollt die Tafel – und nie die Kamera dahinter. Container lassen Mausereignisse
        // sonst durch (MouseFilter Pass): Was die Tafel nicht verbraucht (Rad am Ende der Liste, Klick auf
        // leere Fläche), landete in _UnhandledInput der Stadtansicht und zoomte oder wählte ein Gebäude.
        MouseFilter = MouseFilterEnum.Stop;
        _tafel.MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Process(double delta)
    {
        if (!_tafel.IsVisibleInTree()) return;

        var fenster = GetViewportRect().Size;
        var rahmen = _tafel.GetThemeStylebox("panel").GetMinimumSize();
        var platz = fenster - rahmen - new Vector2(2 * Abstand, 2 * Abstand + ObenFrei + UntenFrei + (UntenFrei > 0 ? EckeHoehe : 0));
        var versatz = !_tafel.TopLevel && _tafel.HasMeta(VersatzMerker) ? (float)_tafel.GetMeta(VersatzMerker) : 0f;
        platz.X -= versatz; // neben einer anderen Tafel wird es enger: dann rollt diese waagrecht, statt aus dem Bild zu ragen
        var inhalt = _inhalt.GetCombinedMinimumSize();
        var balkenBreite = GetVScrollBar().GetCombinedMinimumSize().X;
        var balkenHoehe = GetHScrollBar().GetCombinedMinimumSize().Y;

        // Braucht es einen senkrechten Balken? Dann wird es auch einen Balken breiter – und umgekehrt.
        var senkrecht = inhalt.Y > platz.Y;
        var waagrecht = inhalt.X + (senkrecht ? balkenBreite : 0) > platz.X;
        if (waagrecht && !senkrecht) senkrecht = inhalt.Y + balkenHoehe > platz.Y;

        var groesse = new Vector2(
            Mathf.Max(60, Mathf.Min(inhalt.X + (senkrecht ? balkenBreite : 0), platz.X)),
            Mathf.Max(60, Mathf.Min(inhalt.Y + (waagrecht ? balkenHoehe : 0), platz.Y)));
        // Eine neue Größe gilt erst, wenn sie zwei Bilder hintereinander gemessen wurde (oder beim ersten Messen): Baut eine Tafel ihren Inhalt neu, misst ein
        // Text mit Zeilenumbruch im neuen Knoten ein Bild lang mit Breite 0 – der Inhalt schien dann bis zu dreimal so hoch, die Tafel sprang groß und
        // wieder klein und das Fenster mit ihr (Flackern). Ein Ausreißer von einem Bild verändert die Tafel jetzt nicht mehr.
        if (!groesse.IsEqualApprox(CustomMinimumSize) && (CustomMinimumSize == Vector2.Zero || groesse.IsEqualApprox(_gemessen)))
            CustomMinimumSize = groesse;
        _gemessen = groesse;

        TafelAnpassen();
        // Tafel am rechten Rand: Der Abstand zur Kante folgt der Einstellung „Randabstand rechts“ (nicht mehr, sobald der Spieler sie verschoben hat)
        if (_tafel.TopLevel || !_tafel.HasMeta(RechtsMerker)) return;
        var rechts = -(16f + Fenster.Randabstand + versatz);
        if (Mathf.IsEqualApprox(_tafel.OffsetRight, rechts)) return;
        var breite = _tafel.Size.X;
        _tafel.OffsetRight = rechts;
        _tafel.OffsetLeft = rechts - breite;
    }

    /// <summary>
    /// Ecktafeln (Kontor, Auswahl) hängen an Ankern statt in einem Container. Godot lässt solche Tafeln
    /// wachsen, aber nie schrumpfen – nach einem kleineren Fenster bliebe die Tafel groß und der Balken
    /// erschiene nie. Deshalb setzen wir die Größe selbst und halten dabei die angeheftete Ecke fest.
    /// </summary>
    private void TafelAnpassen()
    {
        if (_tafel.GetParent() is Container && !_tafel.TopLevel) return; // Container (z. B. die Mitte) erledigen das selbst – außer für ein verschobenes Fenster (Fensterrahmen)
        var soll = _tafel.GetCombinedMinimumSize();
        var ist = _tafel.Size;
        if (soll.IsEqualApprox(ist)) return;
        var ort = _tafel.Position;
        if (_tafel.TopLevel) { _tafel.Size = soll; return; } // verschoben: der Fensterrahmen setzt die Lage
        if (_tafel.GrowHorizontal == GrowDirection.Begin) ort.X += ist.X - soll.X;
        if (_tafel.GrowVertical == GrowDirection.Begin) ort.Y += ist.Y - soll.Y;
        _tafel.Size = soll;
        _tafel.Position = ort;
    }
}
