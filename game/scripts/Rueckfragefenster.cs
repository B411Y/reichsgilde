using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Warum ein Vorgang nicht (mehr) geht: Überschrift und Zeilen des Abbruchfensters.</summary>
public sealed record Grund(string Titel, params string[] Zeilen)
{
    public static Grund Abgebrochen(params string[] zeilen) => new("Abgebrochen", zeilen);
}

/// <summary>
/// Die kleinen Fenster über Karren- und Marktfenster: ein Schleier und darauf ein Blatt. Hier liegt die eine Rückfrage bei Kauf und Verkauf
/// und die Meldung, warum etwas abgebrochen wurde. Solange ein Fenster offen ist, prüft es jedes Bild gegen den jetzigen Stand
/// (<see cref="Pruefen"/>). Liest den Kern nur; Maße und Farben kommen aus dem Thema („KarrenFenster“).
/// </summary>
public partial class Rueckfragefenster : Control
{
    private readonly PergamentBlatt _blatt = new();
    private static readonly NurEine<Rueckfragefenster> Fragen = new(); // nur eine offene Rückfrage zur Zeit
    private const ulong DoppelklickMs = 400; // so lange bestätigt ein zweiter Klick nichts
    private ulong _seit;
    private Control? _vorher;  // hatte vor dem Öffnen den Tastaturfokus
    private bool _wegwerfen;   // eigenes Blatt über allem (<see cref="Frei"/>)
    private Control? _start;    // hier beginnt die Tastatur: „Abbrechen“ bzw. „Schließen“
    private bool _verdeckt;     // etwas liegt über dem Blatt: keine Taste

    /// <summary>Der Karren, um den die offene Rückfrage geht.</summary>
    public Karren? Gegenstand { get; private set; }

    /// <summary>Läuft jedes Bild, solange das Fenster offen ist.</summary>
    public Action? Auffrischen { get; set; }

    /// <summary>Der Grund im offenen Abbruchfenster – geht das Fenster darunter gleich zu, steht er in der Meldungsecke.</summary>
    public string? LetzterGrund { get; private set; }

    /// <summary>Ein Abbruch, während das Fenster darunter nicht zu sehen ist.</summary>
    public event Action<string>? Gemeldet;

    public bool Offen => Visible;

    private static int Mass(string name) => FensterStil.Mass(name, "KarrenFenster");

    public Rueckfragefenster()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        Draw += () => DrawRect(new Rect2(Vector2.Zero, Size), FensterStil.Farbe("schleier", "KarrenFenster"));
        Resized += QueueRedraw;
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        _blatt.CustomMinimumSize = new Vector2(Mass("blatt_breite"), 0);
        mitte.AddChild(_blatt);
    }

    /// <summary>Ein eigenes Blatt über der ganzen Oberfläche, unabhängig von dem Fenster darunter; beim Schließen ist es weg.</summary>
    public static Rueckfragefenster Frei(Node herkunft)
    {
        var ebene = herkunft;
        while (ebene is not CanvasLayer && ebene.GetParent() is { } eltern) ebene = eltern;
        var blatt = new Rueckfragefenster { Theme = FensterStil.Thema, _wegwerfen = true };
        ebene.AddChild(blatt);
        blatt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return blatt;
    }

    /// <summary>Neue Partie: Eine Frage aus der alten gilt nicht mehr, gleich in welchem Fenster.</summary>
    public static void OffeneSchliessen()
    {
        if (Fragen.Offen is { } f && IsInstanceValid(f)) f.Schliessen();
    }

    public void Schliessen()
    {
        var war = Visible;
        Leeren();
        Fragen.Freigeben(this);
        if (war && _vorher is { } v && IsInstanceValid(v) && v.IsInsideTree() && v.IsVisibleInTree()) v.GrabFocus();
        _vorher = null;
        if (_wegwerfen) QueueFree();
    }

    private void Leeren()
    {
        Auffrischen = null;
        LetzterGrund = null;
        Gegenstand = null;
        (_start, _verdeckt) = (null, false);
        if (IsInsideTree() && GetViewport().GuiGetFocusOwner() is { } fokus && IsAncestorOf(fokus)) fokus.ReleaseFocus();
        Visible = false;
        UiHilfe.KinderEntfernen(_blatt);
    }

    public override void _ExitTree() => Fragen.Freigeben(this);

    public override void _Process(double delta)
    {
        if (!Offen) return;
        if (Abdeckung()) return;
        if (_wegwerfen) Pruefen(); // die Blätter in den Fenstern prüft das Fenster selbst
    }

    /// <summary>
    /// Liegt etwas über dem Blatt (Hilfe, Menü, Lexikon, Brief …)? Dann verliert es den Fokus, sonst träfe Enter den verdeckten Knopf;
    /// ist es wieder frei, beginnt die Tastatur bei „Abbrechen“.
    /// </summary>
    private bool Abdeckung()
    {
        var verdeckt = Verdeckt();
        if (verdeckt && GetViewport().GuiGetFocusOwner() is { } f && IsAncestorOf(f)) f.ReleaseFocus();
        if (!verdeckt && _verdeckt && _start is { } s) SpaeterFokus(s);
        return _verdeckt = verdeckt;
    }

    /// <summary>Ist ein Menü offen, oder liegt etwas später Gezeichnetes, das Klicks fängt, über diesem Blatt?</summary>
    private bool Verdeckt()
    {
        Node ebene = this;
        while (ebene is not CanvasLayer && ebene.GetParent() is { } eltern) ebene = eltern;
        var meine = ebene is CanvasLayer l ? l.Layer : 0;
        var blatt = _blatt.GetGlobalRect();
        var danach = false;
        if (Darueber(ebene, meine, meine, blatt, ref danach)) return true;
        foreach (var kind in GetTree().CurrentScene?.GetChildren() ?? new Godot.Collections.Array<Node>())
            if (kind != ebene && kind is CanvasLayer hoeher && hoeher.Layer > meine && Darueber(hoeher, hoeher.Layer, meine, blatt, ref danach)) return true;
        return false;
    }

    private bool Darueber(Node knoten, int ebene, int meine, Rect2 blatt, ref bool danach)
    {
        if (knoten == this) { danach = true; return false; }
        if (knoten is Window || knoten is CanvasItem { Visible: false } || knoten is CanvasLayer { Visible: false }) return false;
        // Hilfe, Menü, Lexikon und Briefe zählen immer, auch wenn ein breites Fenster sie halb verdeckt; sonst, was darüber Klicks fängt
        if (knoten is Control c && (c.IsInGroup(Tooltips.MenueGruppe) || c is LexikonAnzeige or BriefAnzeige or EntscheidungsbriefAnzeige ||
            (ebene > meine || danach) && c.MouseFilter == MouseFilterEnum.Stop && c.GetGlobalRect().Intersects(blatt))) return true;
        foreach (var kind in knoten.GetChildren())
            if (Darueber(kind, ebene, meine, blatt, ref danach)) return true;
        return false;
    }

    /// <summary>Die Tastatur bleibt im Blatt; Esc schließt nur, was oben liegt. Die Leertaste bleibt die Pause.</summary>
    public override void _Input(InputEvent eingabe)
    {
        if (!Offen || !IsVisibleInTree() || eingabe is not InputEventKey { Pressed: true } taste) return;
        if (GetParent() is PanelContainer tafel && !Fensterrahmen.IstOberste(tafel)) return;
        if (Abdeckung()) return; // was darüber liegt, bekommt die Tasten
        var fokus = GetViewport().GuiGetFocusOwner();
        var innen = fokus is not null && IsAncestorOf(fokus);
        var pfeil = taste.Keycode is Key.Left or Key.Right or Key.Up or Key.Down;
        if (taste.Keycode == Key.Escape)
        {
            if (!taste.Echo) Schliessen();
        }
        else if (taste.Keycode == Key.Tab) Reihum(fokus, taste.ShiftPressed);
        else if (pfeil && (!innen || fokus is BaseButton)) Reihum(fokus, taste.Keycode is Key.Left or Key.Up);
        else
        {
            if (taste.Keycode == Key.Space && innen && fokus is BaseButton) fokus!.ReleaseFocus();
            // Enter wirkt nie auf einen Knopf hinter dem Schleier
            if (taste.Keycode is Key.Enter or Key.KpEnter && fokus is not null && !innen) GetViewport().SetInputAsHandled();
            return;
        }
        GetViewport().SetInputAsHandled();
    }

    private void Reihum(Control? fokus, bool zurueck)
    {
        var ziele = new List<Control>();
        Sammeln(_blatt, ziele);
        if (ziele.Count == 0) return;
        var i = fokus is null ? -1 : ziele.IndexOf(fokus);
        i = i < 0 ? (zurueck ? ziele.Count - 1 : 0) : (i + (zurueck ? ziele.Count - 1 : 1)) % ziele.Count;
        ziele[i].GrabFocus();
    }

    private static void Sammeln(Node knoten, List<Control> ziele)
    {
        foreach (var kind in knoten.GetChildren(true))
        {
            if (kind is Control { FocusMode: FocusModeEnum.All } c && c.IsVisibleInTree() && c is BaseButton { Disabled: false } or LineEdit) ziele.Add(c);
            Sammeln(kind, ziele);
        }
    }

    /// <summary>Tastaturfokus auf diesen Knopf, sobald er im Baum steht; nach einer Abdeckung wieder.</summary>
    public void Fokus(Control knopf)
    {
        _start = knopf;
        SpaeterFokus(knopf);
    }

    private static void SpaeterFokus(Control knopf) => Callable.From(() =>
    {
        if (IsInstanceValid(knopf) && knopf.IsInsideTree() && knopf.IsVisibleInTree()) knopf.GrabFocus();
    }).CallDeferred();

    public void Pruefen() => Auffrischen?.Invoke();

    /// <summary>Ein leeres Blatt mit Überschrift; darunter hängt der Aufrufer Zeilen und Knöpfe.</summary>
    public (VBoxContainer Spalte, Label Titel) Blatt(string titel)
    {
        if (Fragen.Nehmen(this) is { } andere && IsInstanceValid(andere)) andere.Schliessen();
        var vorher = Visible ? _vorher : GetViewport().GuiGetFocusOwner();
        Leeren();
        _vorher = vorher;
        _seit = Time.GetTicksMsec();
        Visible = true;
        Callable.From(HinweiseRaeumen).CallDeferred();
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", Mass("warenluecke"));
        _blatt.AddChild(spalte);
        var kopf = Schrift(titel, "KarrenBlattTitel", zentriert: true);
        kopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        kopf.CustomMinimumSize = new Vector2(Mass("mindestbreite"), 0);
        spalte.AddChild(kopf);
        return (spalte, kopf);
    }

    /// <summary>Nach dem Ablegen steht die Maus still über einer Zeile: Deren Hinweis deckte sonst die Knöpfe der kleinen Fenster zu.</summary>
    private void HinweiseRaeumen()
    {
        if (!IsInsideTree() || !Offen) return;
        if (GetParent() is Control darunter) Tooltips.SchliessenAus(darunter); // nur die Hinweise des Fensters darunter
        // Die Maus neu melden, damit Godot den Schleier als das Ding unter ihr kennt
        var ort = GetViewport().GetMousePosition();
        GetViewport().PushInput(new InputEventMouseMotion { Position = ort, GlobalPosition = ort }, inLocalCoords: true);
    }

    public static List<Label> Zeilen(VBoxContainer spalte, string? ware, Stadtwirtschaft w, params string[] zeilen)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", Mass("warenluecke"));
        spalte.AddChild(reihe);
        if (ware is not null) reihe.AddChild(new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Seite = Mass("blatt_bild") });
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        reihe.AddChild(text);
        var liste = new List<Label>();
        for (var i = 0; i < zeilen.Length; i++)
        {
            var label = Schrift(zeilen[i], i == 0 ? "KarrenBlattFett" : "KarrenBlattText", zentriert: ware is null);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(Mass("mindestbreite"), 0);
            text.AddChild(label);
            liste.Add(label);
        }
        return liste;
    }

    public static HBoxContainer Knopfreihe(VBoxContainer spalte)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", Mass("warenluecke"));
        spalte.AddChild(reihe);
        return reihe;
    }

    public static Button Antwort(HBoxContainer reihe, string text, bool haupt, Action aktion)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf(text, haupt));
        knopf.CustomMinimumSize = new Vector2(Mass("menge") * 2, Mass("quadrat"));
        knopf.Pressed += aktion;
        reihe.AddChild(knopf);
        return knopf;
    }

    public void Abbruch(Stadtwirtschaft? w, Grund grund)
    {
        if (w is null || GetParent() is Control { Visible: false }) { Schliessen(); Gemeldet?.Invoke("✗ " + string.Join(" ", grund.Zeilen)); return; }
        var (spalte, _) = Blatt(grund.Titel);
        LetzterGrund = string.Join(" ", grund.Zeilen);
        Zeilen(spalte, null, w, grund.Zeilen);
        Fokus(Antwort(Knopfreihe(spalte), "Schließen", haupt: true, Schliessen));
    }

    /// <summary>
    /// Kauf oder Verkauf am Markt: erst fragen, mit dem Preis, der in diesem Augenblick gilt. Ändert sich etwas, das den Handel verhindert,
    /// bricht die Frage mit einer Meldung ab; bestätigt wird nur nach nochmaliger Prüfung.
    /// </summary>
    public void Handel(Simulation simulation, Konto spieler, Karren karren, string ware, bool kauf, int menge, Action<KarrenHandeln> senden)
    {
        if (simulation.Wirtschaft is not { } w) return;
        var (spalte, titel) = Blatt("");
        Gegenstand = karren;
        var zeilen = Zeilen(spalte, ware, w, $"{(kauf ? "Auf" : "Von")} {karren.Name} ({karren.Heimat.Name})", "");
        var hinweis = Hinweiszeile(spalte);
        var angebot = new Angebot();
        var gehalten = false; // solange der Knopf gedrückt ist, bleibt stehen, was man bestätigt

        double Betrag(Stadtwirtschaft jetzt) => kauf ? jetzt.KarrenKaufpreis(ware, menge) : jetzt.KarrenHandelBarerloes(karren, ware, menge);

        string Frage(Stadtwirtschaft jetzt)
        {
            var betrag = Betrag(jetzt);
            return $"{Zahlenformat.Ganz(menge)} {ware} für {Zahlenformat.Kommazahl(betrag)} {jetzt.Daten.Allgemein.Waehrung} {(kauf ? "kaufen" : "verkaufen")}?";
        }

        Grund? Stand(Stadtwirtschaft jetzt, out Karrenrechnung.Eintrag? e)
        {
            e = Karrenrechnung.Meine(jetzt, spieler).FirstOrDefault(x => x.Karren == karren);
            if (e is null) return Grund.Abgebrochen("Der Karren ist nicht mehr da.");
            if (jetzt.KarrenBefehlVerboten(spieler, e.Heimat, e.Nr) is { } gesperrt) return Grund.Abgebrochen(gesperrt);
            return HandelPruefen(jetzt, spieler, e, ware, kauf, menge, menge, geld: true, out _);
        }

        var reihe = Knopfreihe(spalte);
        var ja = Antwort(reihe, kauf ? "Kaufen" : "Verkaufen", haupt: true, () =>
        {
            if (ZuFrueh || simulation.Wirtschaft is not { } jetzt) return;
            if (Stand(jetzt, out var e) is { } nein) { Abbruch(jetzt, nein); return; }
            if (!angebot.Bestaetigen(Frage(jetzt))) { angebot.Betrag = Betrag(jetzt); NeuFragen(titel, hinweis, angebot); return; }
            Schliessen();
            var waren = new Dictionary<string, int> { [ware] = menge };
            var leer = new Dictionary<string, int>();
            senden(new KarrenHandeln(e!.Heimat.Name, e.Nr, kauf ? leer : waren, kauf ? waren : leer, e.Karren.Kennung,
                Mindesterloes: kauf ? null : angebot.Betrag, Hoechstkosten: kauf ? angebot.Betrag : null));
        });
        ja.ButtonDown += () => gehalten = true;
        ja.ButtonUp += () => gehalten = false;
        Fokus(Antwort(reihe, "Abbrechen", haupt: false, Schliessen));

        void Zeigen()
        {
            if (simulation.Wirtschaft is not { } jetzt) return;
            if (Stand(jetzt, out _) is { } nein) { Abbruch(jetzt, nein); return; }
            if (!gehalten)
            {
                angebot.Betrag = Betrag(jetzt);
                Setzen(titel, angebot.Gezeigt = Frage(jetzt));
            }
            var geld = jetzt.Daten.Allgemein.Waehrung;
            Setzen(zeilen[1], $"In der Kasse: {Zahlenformat.Ganz(spieler.Vermoegen)} {geld}" + (kauf ? "" : " · Erlös nach Steuer"));
        }
        Auffrischen = Zeigen;
        Zeigen();
    }

    private bool ZuFrueh => Time.GetTicksMsec() - _seit < DoppelklickMs;

    private static Label Hinweiszeile(VBoxContainer spalte)
    {
        var label = Schrift("", "KarrenBlattWarnung", zentriert: true);
        label.Visible = false;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(Mass("mindestbreite"), 0);
        spalte.AddChild(label);
        return label;
    }

    private void NeuFragen(Label titel, Label hinweis, Angebot angebot)
    {
        Setzen(titel, angebot.Gezeigt);
        Setzen(hinweis, "Der Betrag hat sich geändert – bitte erneut bestätigen.");
        hinweis.Visible = true;
        _seit = Time.GetTicksMsec();
    }

    /// <summary>
    /// Rückfrage vor dem Verkaufen oder Abgeben eines Karrens (Karrenhof und „Umland → Mehr“): Karren, Betrieb, Erlös und Ladung.
    /// Beim Bestätigen wird alles neu geprüft, auch der Lagerplatz; die Nummer des Karrens wird erst dann bestimmt.
    /// </summary>
    public void Verkauf(Simulation simulation, Konto spieler, Betrieb b, Karren karren, Action<KarrenVerkaufen> senden)
    {
        if (simulation.Wirtschaft is not { } w) return;
        if (Karrenrechnung.VerkaufGrund(w, spieler, b, karren) is { } schon) { Abbruch(w, Grund.Abgebrochen(schon)); return; }
        var (spalte, titel) = Blatt("");
        Gegenstand = karren;
        var zeilen = Zeilen(spalte, null, w, $"Betrieb: {b.Name}", "", "");
        var hinweis = Hinweiszeile(spalte);
        var angebot = new Angebot();
        var gehalten = false;

        string Frage(Stadtwirtschaft jetzt) => karren.Startkarren
            ? $"{karren.Name} abgeben?"
            : $"{karren.Name} für {Zahlenformat.Ganz(jetzt.KarrenErloes(karren))} {jetzt.Daten.Allgemein.Waehrung} verkaufen?";

        var reihe = Knopfreihe(spalte);
        var ja = Antwort(reihe, karren.Startkarren ? "Abgeben" : "Verkaufen", haupt: true, () =>
        {
            if (ZuFrueh || simulation.Wirtschaft is not { } jetzt) return;
            if (Karrenrechnung.VerkaufGrund(jetzt, spieler, b, karren) is { } nein) { Abbruch(jetzt, Grund.Abgebrochen(nein)); return; }
            if (!angebot.Bestaetigen(Frage(jetzt))) { angebot.Betrag = jetzt.KarrenErloes(karren); NeuFragen(titel, hinweis, angebot); return; }
            var nr = Karrenrechnung.Nummer(b, karren);
            Schliessen();
            senden(new KarrenVerkaufen(b.Name, nr, karren.Kennung, angebot.Betrag));
        });
        ja.ButtonDown += () => gehalten = true;
        ja.ButtonUp += () => gehalten = false;
        Fokus(Antwort(reihe, "Abbrechen", haupt: false, Schliessen));

        void Zeigen()
        {
            if (simulation.Wirtschaft is not { } jetzt) return;
            if (Karrenrechnung.VerkaufGrund(jetzt, spieler, b, karren) is { } nein) { Abbruch(jetzt, Grund.Abgebrochen(nein)); return; }
            if (!gehalten)
            {
                angebot.Betrag = jetzt.KarrenErloes(karren);
                Setzen(titel, angebot.Gezeigt = Frage(jetzt));
            }
            var lager = karren.StandortVon(jetzt) ?? b;
            var ladung = karren.Ladung.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => (x.Key, x.Value)).ToList();
            Setzen(zeilen[1], ladung.Count == 0 ? "Ladung: keine" : $"Ladung ins Lager von {lager.Name}: {Karrenrechnung.Posten(ladung)}");
            Setzen(zeilen[2], (karren.Startkarren ? "Startausstattung: bringt nichts." : "") + (karren.Vormerkung is not null ? " Der vorgemerkte Auftrag verfällt." : ""));
            zeilen[2].Visible = zeilen[2].Text.Length > 0;
        }
        Auffrischen = Zeigen;
        Zeigen();
    }

    /// <summary>
    /// Geht dieser Handel jetzt? Null: ja, <paramref name="menge"/> ist dann die Stückzahl (<paramref name="wunsch"/>, ohne ihn so viel, wie
    /// passt bzw. höchstens <paramref name="gewaehlt"/>). <paramref name="geld"/>: beim Kauf auch die Kasse prüfen.
    /// </summary>
    public static Grund? HandelPruefen(Stadtwirtschaft w, Konto spieler, Karrenrechnung.Eintrag e, string ware, bool kauf, int? wunsch, int gewaehlt,
        bool geld, out int menge)
    {
        menge = 0;
        var k = e.Karren;
        var passend = kauf ? Marktrechnung.Platz(k, ware) : Math.Min(gewaehlt, k.Ladung.GetValueOrDefault(ware));
        if (passend <= 0 && !kauf) return Grund.Abgebrochen($"{k.Name} hat keine Ware „{ware}“ mehr geladen.");
        var probe = new Dictionary<string, int> { [ware] = Math.Max(1, wunsch ?? passend) };
        var leer = new Dictionary<string, int>();
        var verboten = w.KarrenHandelnVerboten(spieler, e.Heimat, e.Nr, kauf ? leer : probe, kauf ? probe : leer);
        var stueck = wunsch ?? passend;
        var zuTeuer = kauf && stueck > 0 && w.KarrenKaufpreis(ware, stueck) > spieler.Vermoegen;
        if (geld && zuTeuer)
            return new Grund("Nicht genug Geld", $"{Zahlenformat.Ganz(stueck)} {ware} kosten {Zahlenformat.Kommazahl(w.KarrenKaufpreis(ware, stueck))} {w.Daten.Allgemein.Waehrung}.",
                $"In der Kasse: {Zahlenformat.Kommazahl(spieler.Vermoegen)} {w.Daten.Allgemein.Waehrung}.", "Es wurde nichts gekauft.");
        // Die Geldmeldung des Kerns gilt hier nicht, solange nur die Menge gefragt wird
        if (verboten is not null && !zuTeuer) return Grund.Abgebrochen(verboten);
        if (passend <= 0) return Grund.Abgebrochen($"Auf {k.Name} passt nichts mehr.");
        if (wunsch is { } n && n > passend) return Grund.Abgebrochen($"Jetzt gehen nur noch {Zahlenformat.Ganz(passend)} {ware}.");
        menge = wunsch ?? passend;
        return null;
    }

    private static Label Schrift(string text, string typ, bool zentriert = false) => new()
    {
        Text = text, ThemeTypeVariation = typ, VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = zentriert ? HorizontalAlignment.Center : HorizontalAlignment.Left, MouseFilter = MouseFilterEnum.Pass,
    };

    private static void Setzen(Label label, string text)
    {
        if (label.Text != text) label.Text = text;
    }
}
