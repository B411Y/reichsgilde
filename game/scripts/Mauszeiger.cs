using Godot;

namespace Reichsgilde;

/// <summary>
/// Der eigene Mauszeiger: ein Lederhandschuh, dessen Stufe dem Stand des Hauses folgt (1 Gemeiner bis 6 Reichsgraf), dazu zwei Handschuhe
/// nur zur freien Wahl in den Einstellungen (7 Wache = Plattenhandschuh, 8 Dieb = schwarzes Leder). Die Bilder sind feine Pixel-Art aus gezeichneten
/// Vorlagen (<c>tools/oberflaeche/zeiger_aus_vorlage.py</c>) unter <c>assets/oberflaeche/zeiger/</c>. Drei Bilder:
/// <b>normal</b> (offene Hand, ohne hellen Rand), <b>klick</b> (über Anklickbarem: Gebäude, Figur, Bauplatz im Baumodus, Knöpfe der Oberfläche; derselbe Handschuh,
/// unverändert in den Lederfarben, mit weichem weißem Schein außen herum – beide Bilder gleich groß mit durchsichtigem Rand, daher gleicher Zeigerpunkt)
/// und das <b>Türschloss</b> (Bronze mit S-Griff, ebenfalls ohne hellen Rand und mit Außenschein, denn es erscheint nur über Anklickbarem) über einem Gebäude mit Innenraum, das ein Doppelklick öffnet.
/// Das Steuerknoten-Objekt hängt in der Hauptszene (liest die Stadt) und im Hauptmenü (nur Stufe 1, normal). Die Größe (48, 64 oder 80 Pixel)
/// folgt der Fensterhöhe und der Größe der Oberfläche. Dazu der <b>Hilfe-Zeiger</b> (Dreieck mit Fragezeichen aus Messing, <c>hilfe_&lt;px&gt;.png</c>, nach einer Vorlage des Nutzers) für <c>CursorShape.Help</c>. Ein-/Ausschalter: <see cref="Fenster.EigenerZeigerAn"/>. Ab 48 Pixel zeichnet statt der 2D-Bilder der 3D-Handschuh (<see cref="HandschuhZeiger"/>, Einstellung <see cref="Fenster.Handschuh3dAn"/>); der System-Zeiger wird dann unsichtbar, bei fehlender Datei oder Abschalten gilt wieder das Bild.
/// </summary>
public partial class Mauszeiger : Node
{
    /// <summary>Handstufen nach Stand des Hauses (1 Gemeiner bis 6 Reichsgraf).</summary>
    public const int Stufen = 6;

    /// <summary>Alle wählbaren Handschuhe: die sechs Stände, dazu 7 Wache und 8 Dieb (nur freie Wahl, nie nach Stand).</summary>
    public const int Haende = 8;

    /// <summary>Verschieben: eine Fläche, die sich mit gedrückter Taste verschieben lässt (Stammbaum; Form <c>Move</c> oder <c>Drag</c>): der 3D-Handschuh zeigt dort die Windrose, die 2D-Hand bleibt normal.</summary>
    public enum Art { Normal, Klick, Schloss, Verschieben }

    /// <summary>Handstufe fest nur für diesen Start (Startoption <c>--zeigerstufe</c> 1..8, schlägt die Wahl in den Einstellungen); 0 = die Wahl der Einstellungen
    /// (<see cref="Fenster.ZeigerStufe"/>), und deren 0 heißt: nach dem Stand des Hauses.</summary>
    public static int StufeFest { get; set; }

    private static readonly int[] Groessen = { 48, 64, 80 };

    /// <summary>Namen der acht Handschuhe (Index 0 = Stufe 1; 7 und 8 nur freie Wahl), für die Wahl in den Einstellungen.</summary>
    public static readonly string[] StufenNamen =
    {
        "Gemeiner – Arbeitsleder", "Bürger – helles Leder", "Patrizier – Braunleder mit Waldgrün",
        "Edler – schwarzes Leder", "Freiherr – Purpursamt", "Reichsgraf – Königsblau mit Hermelin",
        "Wache – Plattenhandschuh", "Dieb – schwarzes Leder",
    };

    /// <summary>Zeigerpunkt der Hand (Fingerspitze) je Größe 48, 64, 80 (Ausgabe von <c>zeiger_aus_vorlage.py</c>, <c>hotspots.txt</c>; für alle acht Hände gleich).</summary>
    private static readonly Vector2I[] HandPunkte = { new(8, 7), new(11, 9), new(13, 11) };

    /// <summary>Durchsichtiger Rand rundum je Größe 48, 64, 80 für den Außenschein (<c>SCHEINRAND</c> in <c>zeiger_aus_vorlage.py</c>); der Zeigerpunkt der Hand liegt um diesen Rand nach innen versetzt.</summary>
    private static readonly int[] Scheinrand = { 6, 8, 10 };

    /// <summary>Zeigerpunkt (Mitte des Schlüssellochs, samt Scheinrand 6/8/10) des Türschlosses je Größe 48, 64, 80.</summary>
    private static readonly Vector2[] SchlossPunkte = { new(21, 31), new(27, 41), new(34, 52) };

    /// <summary>Das Bild eines Handschuhs (normal, 48 Pixel, ohne den durchsichtigen Rand für den Schein) für die Vorschau in den Einstellungen.</summary>
    public static Texture2D? Vorschau(int stufe) =>
        Bild(stufe, Art.Normal, 48) is { } bild ? new AtlasTexture { Atlas = bild, Region = new Rect2(Scheinrand[0], Scheinrand[0], 48, 48) } : null;

    private static Mauszeiger? _aktiv;
    private static (int Stufe, Art Art, int Groesse, bool An, bool Hilfe, bool Drei, bool Gesperrt)? _gesetzt;
    private HandschuhZeiger? _handschuh;

    /// <summary>Stand des Hauses (0 = Gemeiner) oder null (kein Spiel, zum Beispiel im Hauptmenü).</summary>
    public Func<int?>? StandAbfrage { get; set; }

    /// <summary>Die Stadt, wenn eine da ist (Hauptszene); ohne sie nur Stufe und „klick“ auf Knöpfen.</summary>
    public Stadtansicht? Stadt { get; set; }

    public override void _Ready()
    {
        _aktiv = this;
        ProcessMode = ProcessModeEnum.Always;
        // Auswahllisten (OptionButton) sind Popup-Fenster, die der Zeiger sonst nicht als anklickbar kennt. Der Handler ist statisch und darf nur einmal am Baum
        // hängen, auch wenn Hauptmenü und Hauptszene je einen Zeiger bauen (sonst: „Signal 'node_added' is already connected“).
        if (_popupZaehler++ == 0) GetTree().NodeAdded += PopupMerken;
        AddChild(_handschuh = new HandschuhZeiger()); // 3D-Handschuh obenauf (HandschuhZeiger.cs), zeichnet nur, wenn er gilt
        if (OS.GetCmdlineUserArgs().Contains("--klinketest=1")) _handschuh.KlinkeTestStarten(); // Hover über einer Tür und Klinke-Folge vortäuschen, Log [klinketest]
    }

    private static int _popupZaehler;

    public override void _ExitTree()
    {
        if (--_popupZaehler == 0 && GetTree() is { } baum) baum.NodeAdded -= PopupMerken;
        if (_aktiv == this) _aktiv = null;
    }

    /// <summary>Ist das Baumenü offen (samt Reiter „Wege“, nicht drinnen)? Dann hält die Hand den Bauhammer.</summary>
    public Func<bool>? Baumenue { get; set; }

    private readonly FragezeichenNachlauf _nachlauf = new();
    private double _dt;

    public override void _Process(double delta)
    {
        _dt = delta;
        Anwenden();
        _dt = 0;
    }

    /// <summary>
    /// Wie deutlich der Zeiger zu sehen ist, 0 bis 1: In der Schwarzblende vom Würfeltisch in die Stadt geht er mit dem Bild unter und kommt mit ihm wieder. Der 3D-Handschuh
    /// blendet weich; der 2D-Zeiger gehört dem System und kann nur da sein oder nicht. Wer ihn ausblendet, holt ihn auch wieder.
    /// </summary>
    public static void Deckkraft(float wie)
    {
        HandschuhZeiger.Deckkraft = wie;
        if (HandschuhZeiger.BildRelativ is null && Input.MouseMode is Input.MouseModeEnum.Visible or Input.MouseModeEnum.Hidden)
            Input.MouseMode = wie < 0.5f ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
    }

    /// <summary>Der Bau ist bestätigt: der Bauhammer schlägt und der Bauton erklingt beim Aufschlag (ohne Hammer sofort).</summary>
    public static void BauSchlag()
    {
        static void Ton() => KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.Bauen);
        if (_aktiv?._handschuh is { } handschuh) handschuh.HammerSchlag(Ton);
        else Ton();
    }

    /// <summary>Der gewählte Bauplatz passt nicht: Hammer und Hand wackeln.</summary>
    public static void BauPasstNicht() => _aktiv?._handschuh?.HammerAblehnen();

    /// <summary>Beim Ein- und Ausschalten sofort neu setzen (Einstellungen).</summary>
    public static void Auffrischen()
    {
        _gesetzt = null;
        _aktiv?.Anwenden();
        if (_aktiv is null && !Fenster.EigenerZeigerAn) ZeigerEntfernen();
    }

    private void Anwenden()
    {
        var an = Fenster.EigenerZeigerAn;
        var stufe = StufeFest > 0 ? Math.Clamp(StufeFest, 1, Haende) : Fenster.ZeigerStufe > 0 ? Math.Clamp(Fenster.ZeigerStufe, 1, Haende) : Math.Clamp((StandAbfrage?.Invoke() ?? 0) + 1, 1, Stufen);
        var art = an ? ArtErmitteln() : Art.Normal;
        var ziel = ZeigerZiel.Nichts;
        var frage = false;
        var mitTooltip = false;
        if (an)
        {
            var unter = GetViewport().GuiGetHoveredControl();
            var (quelle, tipp) = Tooltips.QuelleFinden(unter);
            var liste = PopupUnterMaus();
            var popup = liste is not null;
            if (liste is not null) tipp = Tooltips.ListenHinweis(liste, liste.IsEmbedded() ? GetViewport().GetMousePosition() : (Vector2)DisplayServer.MouseGetPosition()); // Einträge offener Auswahllisten sind keine Steuerelemente
            var (_, gesperrt) = popup ? (true, false) : Bedienbar(unter);
            ziel = ZeigerRegel.Ziel(art is Art.Klick or Art.Schloss, gesperrt, tipp != "");
            mitTooltip = tipp != "";
            // in der Liste zählt der Klick nicht, der sie geöffnet hat
            frage = ZeigerRegel.Fragezeichen(ziel, tipp != "" && (popup || !Tooltips.Unterdrueckt(quelle)));
            // Zeigefinger auch dort, wo es nur etwas zu lesen gibt: Art Klick (3D: Haltung Zeigen, 2D: das Zeigefinger-Bild)
            if (art == Art.Normal && ZeigerRegel.Finger(ziel, tipp != "")) art = Art.Klick;
        }
        var groesse = an ? GroesseWaehlen() : 0;
        // Die Regel fürs Fragezeichen steht in ZeigerRegel; ohne „?“ trägt der Hilfe-Platz das Bild des Pfeils.
        var hilfeAn = _nachlauf.Schritt(_dt, frage, ZeigerRegel.FrageSofortAus(ziel, mitTooltip) || Tooltips.Gedrueckt);
        // 3D-Handschuh (ab 48 Pixel, Einstellung, Datei da): die Bühne zeichnet ihn, der System-Zeiger wird unsichtbar; sonst wie bisher der 2D-Zeiger.
        var drei = an && HandschuhZeiger.Wirksam(groesse);
        Stadt?.InnenSchweben(an && art == Art.Schloss ? Stadt.KennungUnterDerMaus : null); // Vorladen des Raums unter der Maus (Stadtansicht.Uebergang.cs)
        _handschuh?.Setze(drei, groesse, art != Art.Normal, hilfeAn, an && TextUnterMaus(), art == Art.Schloss, Stadt?.RahmenZieht ?? false, GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit, art == Art.Verschieben, ziel == ZeigerZiel.Gesperrt, Baumenue?.Invoke() ?? false);
        if (_gesetzt == (stufe, art, groesse, an, hilfeAn, drei, ziel == ZeigerZiel.Gesperrt)) return;
        _gesetzt = (stufe, art, groesse, an, hilfeAn, drei, ziel == ZeigerZiel.Gesperrt);
        if (!an)
        {
            ZeigerEntfernen();
            return;
        }
        if (drei)
        {
            UnsichtbarSetzen();
            GD.Print($"[zeiger] 3D-Handschuh {groesse}px über {Beschreibung()}, {ziel}{(hilfeAn ? " ?" : "")}");
            return;
        }
        var bild = Bild(stufe, art, groesse);
        if (bild is null) return;
        var nr = Array.IndexOf(Groessen, groesse);
        var hotspot = art == Art.Schloss ? SchlossPunkte[nr] : new Vector2(HandPunkte[nr].X, HandPunkte[nr].Y);
        // Godot macht beim Setzen eines Bildes die zuletzt bzw. mittig gesetzte Form (früher: Hilfe) zur aktuellen, bis sich die Maus bewegt – das Fragezeichen blitzte so auf Knopfrändern auf.
        // Darum die Form von vorher danach wieder herstellen.
        var vorher = Input.GetCurrentCursorShape();
        var hilfe = hilfeAn ? HilfeBild(groesse) : null;
        if (hilfe is not null) Input.SetCustomMouseCursor(hilfe, Input.CursorShape.Help, HilfePunkte[nr]);
        else Input.SetCustomMouseCursor(bild, Input.CursorShape.Help, hotspot);
        // „Zeigefinger“ (Knöpfe mit Handform) immer klick.
        var klick = art is Art.Normal or Art.Verschieben && ziel != ZeigerZiel.Gesperrt ? Bild(stufe, Art.Klick, groesse) : bild;
        if (klick is not null) Input.SetCustomMouseCursor(klick, Input.CursorShape.PointingHand, hotspot);
        // Pfeil = der gewählte Zustand.
        Input.SetCustomMouseCursor(bild, Input.CursorShape.Arrow, hotspot);
        Input.SetCustomMouseCursor(null, Input.CursorShape.Move); // 2D: das Verschieben-Zeichen des Systems (mit dem 3D-Handschuh waren diese Formen unsichtbar)
        Input.SetCustomMouseCursor(null, Input.CursorShape.Drag);
        if (Input.GetCurrentCursorShape() != vorher) DisplayServer.CursorSetShape((DisplayServer.CursorShape)(int)vorher);
        GD.Print($"[zeiger] Stufe {stufe} {art.ToString().ToLowerInvariant()} {groesse}px bei {GetViewport().GetMousePosition()} über {Beschreibung()}");
    }

    /// <summary>Steht die Maus über einem Textfeld (der Zeiger dort wäre der I-Strich)? Dann weicht der 3D-Handschuh dem Messing-I (<see cref="SymbolWechsel"/>).</summary>
    private bool TextUnterMaus() =>
        GetViewport().GuiGetHoveredControl() is { } steuerung && steuerung.GetCursorShape(steuerung.GetLocalMousePosition()) == Control.CursorShape.Ibeam;

    /// <summary>Wofür der Zustand gilt, fürs Log (Klicktest): Knopf/Tafel, Kennung des Gebäudes oder „Boden“.</summary>
    private string Beschreibung() =>
        GetViewport().GuiGetHoveredControl() is { } steuerung ? $"Steuerelement {steuerung.GetType().Name}" : Stadt?.KennungUnterDerMaus is { } kennung ? $"Kennung {kennung}" : "freiem Boden";

    /// <summary>Für den 3D-Handschuh: Pfeil, Hand und Hilfe des Systems werden ein durchsichtiges Pünktchen (Zeiger bleibt für Godot „da“, die Form wechselt weiter).</summary>
    private static void UnsichtbarSetzen()
    {
        _leer ??= ImageTexture.CreateFromImage(Image.CreateEmpty(2, 2, false, Image.Format.Rgba8));
        var vorher = Input.GetCurrentCursorShape();
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.Help);
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.Ibeam); // der I-Strich des Systems fällt weg: über Textfeldern zeichnet die Bühne das Messing-I
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.Move); // verschiebbare Fläche (Stammbaum): die Bühne zeigt Zeigehand und Windrose
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.Drag);
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.PointingHand);
        Input.SetCustomMouseCursor(_leer, Input.CursorShape.Arrow);
        if (Input.GetCurrentCursorShape() != vorher) DisplayServer.CursorSetShape((DisplayServer.CursorShape)(int)vorher);
    }

    private static ImageTexture? _leer;

    private static void ZeigerEntfernen()
    {
        Input.SetCustomMouseCursor(null, Input.CursorShape.Arrow);
        Input.SetCustomMouseCursor(null, Input.CursorShape.PointingHand);
        Input.SetCustomMouseCursor(null, Input.CursorShape.Help);
        Input.SetCustomMouseCursor(null, Input.CursorShape.Ibeam);
        Input.SetCustomMouseCursor(null, Input.CursorShape.Move);
        Input.SetCustomMouseCursor(null, Input.CursorShape.Drag);
    }

    private static Texture2D? HilfeBild(int groesse)
    {
        var name = $"hilfe_{groesse}";
        if (Vorrat.TryGetValue(name, out var bild)) return bild;
        var pfad = $"res://assets/oberflaeche/zeiger/{name}.png";
        bild = ResourceLoader.Exists(pfad) ? GD.Load<Texture2D>(pfad) : null;
        if (bild is null) GD.PushWarning($"[zeiger] Bild fehlt: {pfad}");
        Vorrat[name] = bild;
        return bild;
    }

    private static readonly List<PopupMenu> Popups = new();

    /// <summary>Alle Auswahllisten im Baum (auch geschlossene).</summary>
    internal static IReadOnlyList<PopupMenu> Listen => Popups;

    private static void PopupMerken(Node knoten)
    {
        if (knoten is not PopupMenu popup || Popups.Contains(popup)) return;
        Popups.Add(popup);
        popup.TreeExited += () => Popups.Remove(popup);
    }

    /// <summary>Steht die Maus auf einer offenen Auswahlliste (PopupMenu, z. B. der Produktauswahl)? Ihre Einträge sind keine Steuerelemente, die Maus liegt aber auf etwas Anklickbarem.</summary>
    private PopupMenu? PopupUnterMaus()
    {
        foreach (var popup in Popups)
        {
            if (!IsInstanceValid(popup) || !popup.Visible) continue;
            var maus = popup.IsEmbedded() ? GetViewport().GetMousePosition() : (Vector2)DisplayServer.MouseGetPosition();
            if (new Rect2(popup.Position, popup.Size).HasPoint(maus)) return popup;
        }
        return null;
    }

    /// <summary>Was liegt unter der Maus? Tafeln und Knöpfe zuerst, dann die Stadt.</summary>
    private Art ArtErmitteln()
    {
        // gesperrte Einträge und Trennzeilen hebt die Liste nicht hervor: dort kein Finger
        if (PopupUnterMaus() is { } liste) return liste.GetFocusedItem() >= 0 ? Art.Klick : Art.Normal;
        var steuerung = GetViewport().GuiGetHoveredControl();
        if (steuerung is not null)
        {
            return Bedienbar(steuerung).Klickbar ? Art.Klick : FormUnterMaus(steuerung) is Control.CursorShape.Move or Control.CursorShape.Drag ? Art.Verschieben : Art.Normal;
        }
        if (Stadt is null) return Art.Normal;
        if (Stadt.KennungUnterDerMaus is { } kennung)
            return (Stadt.RaumKennung is null && Stadt.HatInnenansicht(kennung)) || Stadt.IstAusgangstuer(kennung) ? Art.Schloss : Art.Klick; // auch die Haustür von innen (Stadtansicht.Neubau.cs)
        return Stadt.Baumodus ? Art.Klick : Art.Normal;
    }
    /// <summary>Wo der Zeiger gerade liegt, relativ zur Mausposition (für die Lage der Tooltips, <see cref="TooltipLage"/>): das Bild des 3D-Handschuhs, sonst das Bild des 2D-Zeigers ab seinem Zeigerpunkt; null ohne eigenen Zeiger.</summary>
    public static Rect2? ZeigerBereich() =>
        _gesetzt is not { An: true } g ? null
        : g.Drei && HandschuhZeiger.BildRelativ is { } hand ? hand
        : new Rect2(-4, -4, g.Groesse, g.Groesse);


    /// <summary>
    /// Die Zeigerform, die Godot für dieses Steuerelement zeigen würde: wie im Viewport von unten nach oben, solange die Form der Pfeil ist und das Element
    /// die Maus durchreicht (die Zeichnung des Stammbaums reicht durch, die Fläche darüber trägt <c>Drag</c> bzw. <c>Move</c>).
    /// </summary>
    private static Control.CursorShape FormUnterMaus(Control steuerung)
    {
        for (Control? c = steuerung; c is not null; c = c.GetParentControl())
        {
            var form = c.GetCursorShape(c.GetLocalMousePosition());
            if (form != Control.CursorShape.Arrow || c.MouseFilter == Control.MouseFilterEnum.Stop) return form;
        }
        return Control.CursorShape.Arrow;
    }

    /// <summary>48, 64 oder 80 Pixel: Fensterhöhe (1080 = 1) mal Größe der Oberfläche; Standard 64 bei 1080p (Nutzerwunsch 11.11.2026; 48 nur noch bei kleinem Fenster oder kleiner Oberfläche).</summary>
    private static int GroesseWaehlen()
    {
        var mass = DisplayServer.WindowGetSize().Y / 1080f * Fenster.Oberflaechengroesse / 100f;
        return mass < 0.75f ? Groessen[0] : mass < 1.35f ? Groessen[1] : Groessen[2];
    }

    /// <summary>Zeigerpunkt des Hilfe-Zeigers (Spitze des Dreiecks) je Größe 48, 64, 80 (Ausgabe von <c>zeiger_hilfe.py</c>, <c>hotspots.txt</c>).</summary>
    private static readonly Vector2[] HilfePunkte = { new(0, 0), new(0, 0), new(0, 0) };

    private static readonly Dictionary<string, Texture2D?> Vorrat = new();

    private static Texture2D? Bild(int stufe, Art art, int groesse)
    {
        var hand = stufe switch { 7 => "wache", 8 => "dieb", _ => stufe.ToString() };
        var name = art == Art.Schloss ? $"tuer_schloss_{groesse}" : $"hand_{hand}_{(art == Art.Klick ? "klick" : "normal")}_{groesse}";
        if (Vorrat.TryGetValue(name, out var bild)) return bild;
        var pfad = $"res://assets/oberflaeche/zeiger/{name}.png";
        bild = ResourceLoader.Exists(pfad) ? GD.Load<Texture2D>(pfad) : null;
        if (bild is null) GD.PushWarning($"[zeiger] Bild fehlt: {pfad}");
        Vorrat[name] = bild;
        return bild;
    }
}
