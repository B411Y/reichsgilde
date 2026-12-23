using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Marktfenster „Verkaufstisch“: links alle Waren als Liste auf Pergament, rechts die gewählte Ware mit dem Karren, der am Markt oder Hafen
/// steht. Gehandelt wird nur mit diesem Karren; ob ein Handel erlaubt ist und was er bringt, sagt der Kern.
///
/// Das Fenster wird je Partie einmal gebaut. Danach wechseln nur Texte, Farben, Bilder und Sichtbarkeit – so bleiben Rollstelle, Schreibmarke
/// und gedrückte Knöpfe stehen. Maße, Farben und Schriften stehen im Fenster-Thema (Typen „Tisch…“).
/// Teile: Liste (MarktTischAnzeige.Liste.cs), gewählte Ware und Handel (.Handel.cs), Karrenwahl und Ladung (.Karren.cs).
/// </summary>
public partial class MarktTischAnzeige : PanelContainer
{
    private Simulation? _simulation;
    private Konto? _spieler;
    private SteinRahmen _rahmen = null!;
    private Fensterrahmen _fenster = null!;
    private bool _gebaut;
    private double _seit;

    private Control _ernte = null!, _marktmeister = null!, _keinKarren = null!;
    private Button _schicken = null!, _nadel = null!;
    private Label _warnText = null!;
    private Label _uhr = null!, _kasse = null!;

    /// <summary>Ein Handel ging an den Kern (für das Protokoll).</summary>
    public event Action<string>? Gemeldet;

    /// <summary>„Karren schicken“: das Transportmenü dieses Betriebs mit dem Ziel Markt öffnen.</summary>
    public event Action<Betrieb>? KarrenSchickenGewuenscht;

    private static int Mass(string name) => FensterStil.Mass(name, "TischFenster");

    public override void _Ready()
    {
        Theme = FensterStil.Thema;
        ThemeTypeVariation = "TischTafel";
        _rahmen = new SteinRahmen();
        AddChild(_rahmen);
        Rollbereich.Einhuellen(this);
        _fenster = Fensterrahmen.Anmelden(this, "Markt", festhaltbar: true, eigenesKleid: true);
        _fenster.GriffOben = Mass("kopf") + Mass("rand");
        VisibilityChanged += () => { if (!Visible) MenueSchliessen(); };
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        _simulation = simulation;
        _spieler = spieler;
        Callable.From(Vorbauen).CallDeferred(); // noch unter dem Ladebildschirm, damit das erste Öffnen nicht ruckelt
        // Die Warenbilder schon beim Partiestart im Hintergrund laden, damit das erste Öffnen nicht ruckelt
        if (simulation.Wirtschaft is { } w) Vorladen.Anfordern(w.Daten.Waren.Keys.Select(Warenbild.Pfad));
        _karren = _gezeigt = _fort = null;
        _wunsch = null;
        if (!_gebaut) return;
        MenueSchliessen();
        UiHilfe.KinderEntfernen(_rahmen);
        _gebaut = false;
        _ware = null;
        _zugeklappt.Clear();
        if (Visible) Oeffnen();
    }

    private void Vorbauen()
    {
        if (!_gebaut && IsInsideTree() && _simulation?.Wirtschaft is { } w) Bauen(w);
    }

    public void Oeffnen() => Oeffnen(null, null);

    /// <summary>Öffnet den Markt – steht ein Karren dieses Betriebs am Markt, ist er vorgewählt.</summary>
    public void Oeffnen(Betrieb? betrieb) => Oeffnen(betrieb, null);

    /// <summary>Öffnet den Markt mit diesem Karren (Schlüssel „Betrieb#Nummer“) vorgewählt.</summary>
    public void Oeffnen(Betrieb? betrieb, string? karrenSchluessel)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        if (!_gebaut) Bauen(w);
        // Neu geöffnet oder mit Ziel gerufen heißt: Der Spieler wählt neu. Ein bloßes Auffrischen (offenes Fenster) hebt die Sperre nicht auf.
        if (!Visible || betrieb is not null || karrenSchluessel is not null)
        {
            _gezeigt = _fort = null;
            _wunsch = betrieb;
        }
        var am = KarrenAmMarkt(w);
        var vorwahl = karrenSchluessel is not null ? am.FirstOrDefault(x => x.Schluessel == karrenSchluessel)
            : betrieb is not null ? am.FirstOrDefault(x => x.Heimat == betrieb) : null;
        if (vorwahl is not null) _karren = vorwahl.Karren;
        Show();
        Anpassen();
        Aktualisieren();
    }

    private void Bauen(Stadtwirtschaft w)
    {
        _gebaut = true;
        _hoehe = 0; // die neue Liste bekommt ihre Breite gleich
        _tipp = default;
        var spalte = new VBoxContainer();
        _rahmen.AddChild(spalte);
        spalte.AddChild(Kopfzeile());
        var leib = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(leib);
        leib.AddChild(ListeBauen(w));
        leib.AddChild(HandelBauen(w));
        Waehlen(_ware ?? _zeilen.Keys.First());
    }

    private Control Kopfzeile()
    {
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        kopf.AddChild(new Label { Text = "Markt", ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        _ernte = Zeichen(kopf, "aehre", "Ernte und Lagen", ErnteText);
        _marktmeister = Zeichen(kopf, "waage", "Marktmeister", MarktmeisterText);

        const string warum = "Gehandelt wird nur mit einem eigenen Karren, der am Markt oder Hafen steht.";
        var warnung = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, TooltipText = "Kein Karren am Markt.\n" + warum, ThemeTypeVariation = "TischWarnReihe" };
        _keinKarren = warnung;
        kopf.AddChild(warnung);
        warnung.AddChild(Tisch.Siegel());
        _warnText = new Label { Text = "Kein Karren am Markt", ThemeTypeVariation = "TischWarnung" };
        warnung.AddChild(_warnText);
        warnung.AddChild(Luecke("knopf_luecke"));
        _schicken = Tisch.NurTastenfokus(Tisch.Knopf("Karren schicken", haupt: true));
        _schicken.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _schicken.Pressed += () => { if (BetriebMitKarren() is { } b) KarrenSchickenGewuenscht?.Invoke(b); };
        warnung.AddChild(_schicken);

        kopf.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _uhr = new Label { ThemeTypeVariation = "TischUhr", MouseFilter = MouseFilterEnum.Pass };
        kopf.AddChild(_uhr);
        var mulde = Tisch.Mulde();
        mulde.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        mulde.TooltipText = "Kasse";
        kopf.AddChild(mulde);
        var geld = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        mulde.AddChild(geld);
        geld.AddChild(Tisch.Muenze());
        _kasse = new Label { ThemeTypeVariation = "TischGeld" };
        geld.AddChild(_kasse);

        _nadel = Tisch.NurTastenfokus(Tisch.NadelKnopf("Festhalten: Das Fenster bleibt offen, wenn eine andere Tafel geöffnet wird."));
        _nadel.Toggled += _fenster.Festhalten;
        kopf.AddChild(_nadel);
        var hilfe = Tisch.NurTastenfokus(Tisch.QuadratKnopf("?",
            "Die Preise folgen Nachfrage und Angebot. ▲ über dem Grundpreis: gut zum Verkaufen. ▼ darunter: gut zum Kaufen.\nKlick: Lexikon"));
        hilfe.Pressed += () => Lexikon.Oeffnen("markt");
        kopf.AddChild(hilfe);
        var zu = Tisch.NurTastenfokus(Tisch.QuadratKnopf("×", ""));
        zu.Pressed += Hide;
        kopf.AddChild(zu);
        foreach (var knopf in new Control[] { _nadel, hilfe }) Tooltips.Unter(knopf, kopf); // der Hinweis verdeckt die Nachbarn nicht
        Tooltips.Unter(_ernte, kopf);
        Tooltips.Unter(_marktmeister, kopf);
        return kopf;
    }

    private static Control Luecke(string mass) => new() { CustomMinimumSize = new Vector2(Mass(mass), 0), MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Ein rundes Zeichen in der Kopfzeile, dessen ganzer Inhalt im Tooltip steht.</summary>
    private Control Zeichen(Container eltern, string bild, string titel, Func<string> tipp)
    {
        var zeichen = new TippBild { Tipp = tipp, Texture = FensterStil.Thema.GetIcon(bild, "TischBild") };
        float seite = Mass("zeichen");
        zeichen.CustomMinimumSize = new Vector2(seite, seite);
        Tooltips.Merken(zeichen, titel);
        eltern.AddChild(zeichen);
        return zeichen;
    }

    /// <summary>Der Betrieb, dessen Transportmenü „Karren schicken“ öffnet (es zeigt ohnehin alle Karren des Hauses).</summary>
    private Betrieb? BetriebMitKarren() => _simulation?.Wirtschaft?.Betriebe.FirstOrDefault(b => b.Konto == _spieler && b.Karren.Count > 0);

    private string ErnteText()
    {
        if (_simulation?.Wirtschaft is not { } w) return "";
        var zeilen = new List<string>();
        if (w.Ernte.IstAktiv && w.Ernte.Jetzt is { } jetzt)
            zeilen.Add($"Ernte {jetzt.Erntejahr}: {Erntewesen.Text(jetzt.Guete)} – gilt bis zum Herbst {jetzt.LetztesJahr + 1}");
        zeilen.AddRange(LagenTexte.Uebersicht(w));
        return string.Join("\n", zeilen);
    }

    private string MarktmeisterText()
    {
        if (_simulation?.Wirtschaft is not { } w || _spieler is null) return "";
        var groesste = w.Befugnisse.Marktvorschau(_spieler)
            .Where(v => v.PreisJetzt > 0 && Math.Abs(v.PreisNaechsteStunde / v.PreisJetzt - 1) >= 0.001)
            .OrderByDescending(v => Math.Abs(v.PreisNaechsteStunde / v.PreisJetzt - 1)).Take(8)
            .Select(v => $"{v.Ware}: {Zahlenformat.Kommazahl(v.PreisJetzt)} → {Zahlenformat.Kommazahl(v.PreisNaechsteStunde)}")
            .ToList();
        groesste.Insert(0, groesste.Count == 0 ? "In der nächsten Stunde bleiben die Preise gleich." : "Preise der nächsten Stunde:");
        groesste.Add($"Steuer auf eigene Verkäufe: {Zahlenformat.Knapp(w.SteuersatzMarkt(_spieler) * 100)} %");
        return string.Join("\n", groesste);
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        WegfahrtPruefen();
        _seit += delta;
        if (_seit >= 0.25) Aktualisieren();
    }

    /// <summary>
    /// Die Größe: fest, damit nichts springt (<see cref="Marktrechnung.Groesse"/>). Bei großer Oberfläche legt sich das Fenster über die
    /// Zeitleiste und die untere Leiste, bekommt kleine Bilder und rollt zuletzt rechts oben; Menge und Handelsknöpfe bleiben stehen.
    /// </summary>
    private void Anpassen()
    {
        var bild = GetViewportRect().Size;
        var leisten = Rollbereich.KopfHoehe + Rollbereich.LeistenHoehe + Rollbereich.EckeHoehe;
        var f = Marktrechnung.Groesse(bild.X, bild.Y, leisten, Rollbereich.KopfHoehe, Mass("breite"), Mass("hoehe"), Mass("hoehe_min"), Mass("rand"), Mass("rand_eng"),
            Mass("eng_hoehe_unter"), Mass("eng_breite_unter"));
        var rolle = GetNode<Rollbereich>("Rollbereich");
        rolle.Abstand = f.UeberLeisten ? Mass("rand_eng") / 2f : Mass("rand") / 2f;
        rolle.ObenFrei = f.UeberKopf ? 0 : Rollbereich.KopfHoehe - rolle.Abstand;
        rolle.UntenFrei = f.UeberLeisten ? 0 : Rollbereich.LeistenHoehe - rolle.Abstand;
        var groesse = new Vector2(f.Breite, f.Hoehe);
        if (_rahmen.CustomMinimumSize != groesse) _rahmen.CustomMinimumSize = groesse;
        if (_gebaut) FassungSetzen(f.Eng, bild.X < Mass("eng_breite_unter"), f.Hoehe);
    }

    /// <summary>Alle Zahlen, Sperren und Sichtbarkeiten angleichen. Nichts wird neu gebaut.</summary>
    private void Aktualisieren()
    {
        _seit = 0;
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _spieler is null) return;
        _ernte.Visible = ErnteText() != ""; // nur, wenn es etwas zu sagen gibt
        _marktmeister.Visible = w.Befugnisse.MarktvorschauVerboten(_spieler) is null;
        Setzen(_uhr, $"{w.Uhr.UhrzeitInMinuten / 60} Uhr");
        _uhr.ThemeTypeVariation = MarktZu(w) ? "TischUhrZu" : "TischUhr";
        _uhr.TooltipText = w.Daten.Handel is { } h ? $"Der Markt hat von {h.MarktVon} bis {h.MarktBis} Uhr offen." : "";
        Setzen(_kasse, Zahlenformat.Ganz(_spieler.Vermoegen));
        _nadel.SetPressedNoSignal(_fenster.Festgehalten);
        ListeAktualisieren(w);
        HandelAktualisieren(w);
        var ohne = Gewaehlt(w) is null;
        _keinKarren.Visible = ohne;
        var kein = BetriebMitKarren() is null;
        _schicken.Disabled = kein;
        _schicken.TooltipText = kein ? "Kein eigener Karren vorhanden." : "";
    }

    private bool MarktZu(Stadtwirtschaft w) =>
        w.Daten.Handel is { } h && (w.Uhr.UhrzeitInMinuten < h.MarktVon * 60 || w.Uhr.UhrzeitInMinuten >= h.MarktBis * 60);

    private static void Setzen(Label feld, string text)
    {
        if (feld.Text != text) feld.Text = text;
    }

    public override void _Input(InputEvent eingabe)
    {
        if (!Visible) return;
        // Ein Klick neben das Karrenmenü schließt es (der Name-Knopf klappt es selbst zu)
        if (_menue is not null && eingabe is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right })
        {
            var maus = GetViewport().GetMousePosition();
            if (!_menue.GetGlobalRect().HasPoint(maus) && !_karrenName.GetGlobalRect().HasPoint(maus)) MenueSchliessen();
        }
        if (eingabe is not InputEventKey { Pressed: true } taste) return;
        if (taste.Keycode == Key.Escape && MenueOffen)
        {
            MenueSchliessen();
            GetViewport().SetInputAsHandled();
        }
        // Die Leertaste bleibt die Pause, auch wenn der Fokus auf einem Knopf des Fensters liegt
        else if (taste.Keycode == Key.Space && GetViewport().GuiGetFocusOwner() is BaseButton knopf && IsAncestorOf(knopf))
            knopf.ReleaseFocus();
    }
}

/// <summary>Ein Bild, dessen Tooltip erst beim Zeigen gebaut wird.</summary>
public partial class TippBild : TextureRect
{
    public Func<string>? Tipp { get; init; }

    public TippBild()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCentered;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        TooltipText = " ";
    }

    public override string _GetTooltip(Vector2 atPosition) => Tipp?.Invoke() ?? "";
}

/// <summary>Eine wählbare Zeile (Warenliste, Karrenmenü) mit Tooltip, der erst beim Zeigen gebaut wird.</summary>
public partial class TischZeile : Button
{
    public Func<string>? Tipp { get; init; }

    public override string _GetTooltip(Vector2 atPosition) => Tipp?.Invoke() ?? TooltipText;

    /// <summary>Der Inhalt liegt über dem Knopf und nimmt keine Maus an.</summary>
    public HBoxContainer Inhalt()
    {
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var rand = FensterStil.Mass("zeile_rand", "TischFenster");
        zeile.OffsetLeft = rand;
        zeile.OffsetRight = -rand;
        AddChild(zeile);
        return zeile;
    }
}
