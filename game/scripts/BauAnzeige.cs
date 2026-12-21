using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Der Baumodus: Tafel rechts mit der Auswahl des Gebäudes (Wohnhaus-Stufen, Werkstatt-Berufe) und – sobald eines gewählt ist –
/// dem Stand der Platzwahl. Die Bauzonen der Karte erscheinen dabei in der Stadt (<see cref="Stadtansicht.Baumodus"/>),
/// und ein Umriss folgt der Maus (<see cref="Stadtansicht.BauPlatzieren"/>): grün = hier erlaubt, rot = nicht (mit Grund),
/// R dreht, Klick setzt. Danach fragt <see cref="BauRueckfrage"/> mit Preis und Bauzeit nach.
///
/// Die Tafel rechnet nichts selbst: Preise und Bauzeit kommen aus <see cref="Bauwesen.Vorschau"/>, was ein Haus nicht darf
/// (Stand, Handwerk, Geld) aus <see cref="Bauwesen.BauherrVerboten"/> – solche Gebäude sind ausgegraut und nennen den Grund.
///
/// <b>Platzwahl am Start</b> („nur noch Bauzonen“, 15.11.2026): Solange der Kern für den Spieler eine offene Startwahl meldet
/// (<see cref="Bauwesen.StartwahlVon"/>), zeigt die Tafel statt der Liste gleich die Platzwahl – erst für das Wohnhaus, dann für die
/// Werkstatt (<see cref="StartwahlWaehlen"/>). Zurück und Wege-Modus gibt es dabei nicht; die Hauptszene hält die Zeit an und öffnet die
/// Tafel wieder, bis beides steht (Hauptszene.Startwahl.cs).
/// </summary>
public partial class BauAnzeige : PanelContainer
{
    private static readonly Color Gold = new(0.95f, 0.82f, 0.45f);
    private static readonly Color Grau = new(0.72f, 0.72f, 0.72f);
    private static readonly Color Gruen = new(0.55f, 0.85f, 0.5f);
    private static readonly Color Rot = new(0.95f, 0.45f, 0.4f);
    private static readonly Color Hell = new(0.92f, 0.88f, 0.80f);
    private const int Breite = 380;

    private Simulation? _simulation;
    private Konto? _spieler;
    private Stadtansicht? _stadt;
    private VBoxContainer _inhalt = null!;
    private string _bauplan = "";
    private double _seitAktualisierung;

    /// <summary>Das Gebäude, dessen Platz gerade gewählt wird (null: die Liste ist offen).</summary>
    private (string Name, Func<double, double, int, BauBefehl> Erzeuger, BauBefehl Beispiel)? _gewaehlt;

    /// <summary>
    /// Wege-Modus: Statt der Gebäude zeigt die Tafel die Belagfarben, alle Wege leuchten und lassen sich anklicken (Stadtansicht.Wegemodus.cs); die Bauzonen
    /// sind dann aus. Beim Öffnen und Schließen des Baumenüs ist er immer aus.
    /// </summary>
    public bool WegeModus
    {
        get => _wege;
        set
        {
            if (_wege == value || _stadt is null || value && Startwahl) return; // am Start erst der Platz, dann die Wege
            _wege = value;
            if (value) { _gewaehlt = null; _stadt.BauPlatzieren(null); }
            _stadt.Baumodus = !value;
            _stadt.WegeModus = value;
            Aufbauen(erzwingen: true);
        }
    }

    private bool _wege;

    /// <summary>Der Baumodus wurde geschlossen (Knopf, Esc) – die Hauptszene stellt die Stadt wieder normal.</summary>
    public event Action? Geschlossen;

    public bool Aktiv => Visible;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.16f, 0.15f, 0.13f, 0.97f),
            CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
        });
        var rand = new MarginContainer();
        foreach (var seite in new[] { "left", "right", "top", "bottom" })
            rand.AddThemeConstantOverride($"margin_{seite}", 16);
        AddChild(rand);
        _inhalt = new VBoxContainer { CustomMinimumSize = new Vector2(Breite, 0) };
        _inhalt.AddThemeConstantOverride("separation", 6);
        rand.AddChild(_inhalt);
        Rollbereich.Einhuellen(this);
        Fensterrahmen.Anmelden(this, "Bau", schliessbar: false).Mittig = false; // Ausnahme: bleibt rechts, die Karte muss frei bleiben; nur ziehbar: Esc und die eigenen Knöpfe gehen die Schritte zurück
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler, Stadtansicht stadt)
    {
        _simulation = simulation;
        _spieler = spieler;
        _stadt = stadt;
    }

    /// <summary>Öffnet den Baumodus mit der Liste der Gebäude.</summary>
    public void Oeffnen()
    {
        if (_stadt is null) return;
        _wege = false;
        _stadt.WegeModus = false;
        _stadt.Baumodus = true;
        _gewaehlt = null;
        Aufbauen(erzwingen: true);
        Show();
        Rollbereich.RechtsAnheften(this); // rechts unter dem Zeitstrahl, über der Betriebsleiste
        // Auch nach dem Ziehen öffnet sie wieder rechts (wie die Auswahl): Der Rahmen setzt jedes Bild die Lage, bis der Spieler sie zieht
        Fensterrahmen.Von(this)?.PlatzSetzen((groesse, sichtbar) => new Vector2(sichtbar.X - groesse.X - 16 - Fenster.Randabstand, Rollbereich.KopfHoehe));
        StartwahlWaehlen(); // Platzwahl am Start: gleich der Umriss statt der Liste
    }

    /// <summary>Wählt der Spieler gerade den Platz von Wohnhaus oder Werkstatt für den Start (<see cref="Bauwesen.StartwahlVon"/>)?</summary>
    public bool Startwahl => _spieler is not null && _simulation?.Wirtschaft?.Bauen.StartwahlVon(_spieler) is not null;

    /// <summary>Welcher Schritt der Platzwahl am Start gerade gezeigt wird: 0 keiner, 1 Wohnhaus, 2 Werkstatt.</summary>
    private int _startSchritt;

    /// <summary>Der Schritt, den der Kern jetzt verlangt (0: keine offene Startwahl).</summary>
    private int StartSchritt => _spieler is not null && _simulation?.Wirtschaft?.Bauen.StartwahlVon(_spieler) is { } wahl ? wahl.WohnhausOffen ? 1 : 2 : 0;

    /// <summary>
    /// Platzwahl am Start: wählt gleich das Gebäude, das jetzt dran ist (erst das Wohnhaus, dann die Werkstatt des Berufs) – die Liste
    /// erscheint nicht. Ohne offene Startwahl geschieht nichts.
    /// </summary>
    private void StartwahlWaehlen()
    {
        _startSchritt = StartSchritt;
        if (_spieler is not { } spieler || _simulation?.Wirtschaft is not { } w || w.Bauen.StartwahlVon(spieler) is not { } wahl) return;
        var stufe = spieler.WohnhausStufe;
        var art = wahl.Werkstatt;
        Func<double, double, int, BauBefehl> erzeuger = wahl.WohnhausOffen
            ? (x, z, d) => new WohnhausBauen(stufe, x, z, d)
            : (x, z, d) => new WerkstattBauen(art, x, z, d);
        Waehlen(w.Bauen.Vorschau(spieler, wahl.Vorlage).Gebaeude, erzeuger);
    }

    /// <summary>Schließt den Baumodus ganz: Bauzonen und Umriss verschwinden.</summary>
    public void Schliessen()
    {
        if (_stadt is not null)
        {
            _stadt.WegeModus = false;
            _stadt.Baumodus = false;
        }
        _wege = false;
        _gewaehlt = null;
        Hide();
        Geschlossen?.Invoke();
    }

    /// <summary>Ein Schritt zurück (Esc, Rechtsklick): von der Platzwahl zur Liste, von der Liste ganz hinaus.</summary>
    public void Zurueck()
    {
        if (Startwahl && _gewaehlt is not null) return; // am Start gibt es keine Liste, zu der es zurückginge
        if (_gewaehlt is null) { Schliessen(); return; }
        _gewaehlt = null;
        _stadt?.BauPlatzieren(null);
        Aufbauen(erzwingen: true);
    }

    /// <summary>Wählt ein Gebäude (auch für die Startoption <c>--bauen=wohnhaus:1</c>) – der Umriss folgt ab jetzt der Maus.</summary>
    public void Waehlen(string name, Func<double, double, int, BauBefehl> erzeuger)
    {
        if (_stadt is null) return;
        var beispiel = erzeuger(0, 0, 0);
        // Ein Rohname wie „wohnhaus:1“ (Startoption --bauen) zeigt die Tafel nie: sie nennt das Gebäude beim Namen
        if (name.Contains(':') && _spieler is not null && _simulation?.Wirtschaft is { } w && OhneOrt(w, beispiel).Gebaeude is { Length: > 0 } lesbar) name = lesbar;
        _gewaehlt = (name, erzeuger, beispiel);
        _stadt.BauPlatzieren(erzeuger);
        Aufbauen(erzwingen: true);
    }

    public override void _Process(double delta)
    {
        WerkstattTippAktualisieren();
        if (!Visible) return;
        if (StartSchritt != _startSchritt) StartwahlWaehlen(); // Platzwahl am Start: nach dem Wohnhaus gleich die Werkstatt
        _seitAktualisierung += delta;
        if (_seitAktualisierung < 0.25) return;
        _seitAktualisierung = 0;
        var uhr = Ladezeit.Uhr();
        Aufbauen(erzwingen: false);
        Ladezeit.Dazu("Bautafel neu aufbauen", uhr);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Aufbau
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Baut die Tafel neu – aber nur, wenn sich etwas Sichtbares geändert hat (sonst springen die Knöpfe unter der Maus weg).</summary>
    private void Aufbauen(bool erzwingen)
    {
        if (_simulation?.Wirtschaft is not { } w || _spieler is null || _stadt is null || !w.Bauen.IstAktiv) return;
        var plan = _wege ? "Wege" : _gewaehlt is { } g ? PlatzwahlPlan(w, g) : ListenPlan(w);
        if (!erzwingen && plan == _bauplan) return;
        _bauplan = plan;
        UiHilfe.KinderEntfernen(_inhalt);
        if (_wege) WegeZeigen();
        else if (_gewaehlt is { } gewaehlt) PlatzwahlZeigen(w, gewaehlt);
        else ListeZeigen(w);
    }

    private string ListenPlan(Stadtwirtschaft w) =>
        "Liste|" + Zahlenformat.Ganz(_spieler!.Vermoegen) + "|" + string.Join("|", Gebaeude(w).Select(x => x.Verboten + Zahlenformat.Ganz(x.Vorschau.Kosten)));

    private string PlatzwahlPlan(Stadtwirtschaft w, (string Name, Func<double, double, int, BauBefehl> Erzeuger, BauBefehl Beispiel) g) =>
        $"Platz|{Startwahl}|{g.Name}|{_stadt!.BauGrund}|{_stadt.BauAuftrag is not null}|{_stadt.BauDrehung}|{Zahlenformat.Ganz(_spieler!.Vermoegen)}|" +
        (_stadt.FahrwegSchilder.FirstOrDefault(s => s.Bester) is { } f ? $"{f.Hin}/{f.Zurueck}/{f.Markt}/{_stadt.FahrwegSchilder.Count}" : "") +
        $"|{_stadt.FahrwegAmpeln.Count > 0}|{_stadt.BauzoneUnterMaus?.NurWerkstaetten == true}|{_stadt.BauAuftrag?.Front is not null}|{Zahlenformat.Ganz(_stadt.BauAbriss.Geld)}|{_stadt.BauAbriss.Weichen.Count}";

    /// <summary>Was gebaut werden kann: Wohnhaus-Stufen und Werkstätten der Stadt (Stufe 1), mit Vorschau und dem Grund, warum es nicht geht.</summary>
    private List<(string Gruppe, string Name, string Beruf, Func<double, double, int, BauBefehl> Erzeuger, Bauvorschau Vorschau, string? Verboten)> Gebaeude(Stadtwirtschaft w)
    {
        var liste = new List<(string, string, string, Func<double, double, int, BauBefehl>, Bauvorschau, string?)>();
        var stufen = w.Wohnen.Daten?.Stufen ?? new();
        for (var i = 0; i < stufen.Count; i++)
        {
            var stufe = i;
            BauBefehl Erzeuger(double x, double z, int d) => new WohnhausBauen(stufe, x, z, d);
            liste.Add(("Wohnhaus", stufen[i].Name, "", Erzeuger, OhneOrt(w, Erzeuger(0, 0, 0)), w.Bauen.BauherrVerboten(_spieler!, Erzeuger(0, 0, 0))));
        }
        foreach (var art in Enum.GetValues<Betriebsart>())
        {
            if (!w.Daten.KenntArt(art) || w.Daten.Art(art) is not { InDerStadt: true, Stufe: 1 } daten) continue;
            var a = art;
            BauBefehl Erzeuger(double x, double z, int d) => new WerkstattBauen(a, x, z, d);
            liste.Add(("Werkstatt", daten.Name, daten.Beruf, Erzeuger, OhneOrt(w, Erzeuger(0, 0, 0)), w.Bauen.BauherrVerboten(_spieler!, Erzeuger(0, 0, 0))));
        }
        return liste;
    }

    /// <summary>Vorschau eines Gebäudes ohne Ort (Liste, Platzwahl): Abriss-Geld und Abrisszeit hängen am Ort, die Vorlage steht nur im Ursprung.</summary>
    private Bauvorschau OhneOrt(Stadtwirtschaft w, BauBefehl vorlage)
    {
        var v = w.Bauen.Vorschau(_spieler!, vorlage);
        var abrissZeit = v.Weichen.Count > 0 ? w.Bauen.Zeilendaten?.Abriss.Minuten ?? 0 : 0;
        return v with { Kosten = v.Kosten - v.Abriss, BauzeitMinuten = v.BauzeitMinuten - abrissZeit, Abriss = 0, Weichen = Array.Empty<Zeilenplatz>() };
    }

    private void ListeZeigen(Stadtwirtschaft w)
    {
        var waehrung = w.Daten.Allgemein.Waehrung;
        Hauptmenue.Text(_inhalt, "Bauen", 22, Gold, zentriert: true);
        Umschalter();
        Hauptmenue.Text(_inhalt, $"Vermögen: {Zahlenformat.Ganz(_spieler!.Vermoegen)} {waehrung}", 15, Hell).TooltipText = "Euer Bargeld: Bauen kostet sofort, die Baustelle braucht dann Zeit.";
        Hauptmenue.Text(_inhalt, "Wählt ein Gebäude, dann zeigt ein Umriss an der Maus, wo es steht. " + (w.Bauen.ZeilenAktiv
                ? "Gebaut wird nur in den farbigen Bauzonen, in einer Häuserzeile an der Front einer Straße; fern einer Front ist kein Bau möglich."
                : "Gebaut wird nur in den farbigen Bauzonen und auf Bauplätzen – am Raster von 2 m (V blendet die Rasterlinien ein und aus), mit der Vorderseite an einer Straße."),
            13, Grau, umbruchBreite: Breite);

        LagenLegende(w);

        string? gruppe = null;
        foreach (var (g, name, beruf, erzeuger, vorschau, verboten) in Gebaeude(w))
        {
            if (g != gruppe)
            {
                gruppe = g;
                Hauptmenue.Text(_inhalt, g == "Wohnhaus" ? "Wohnhaus (das alte wird angerechnet)" : "Werkstatt (Stufe 1)", 16, Gold);
            }
            var kosten = $"{Zahlenformat.Ganz(vorschau.Kosten)} {waehrung}";
            var mass = $"{Zahlenformat.Ganz(vorschau.Grundriss.Breite)} × {Zahlenformat.Ganz(vorschau.Grundriss.Tiefe)} m";
            var knopf = new Button
            {
                Text = $"{name}{(beruf != "" ? $" ({beruf})" : "")}\n{kosten} · {mass} · {BauzeitText(vorschau.BauzeitMinuten)}",
                FocusMode = FocusModeEnum.None,
                Disabled = verboten is not null,
                TooltipText = verboten ?? "",
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            knopf.AddThemeFontSizeOverride("font_size", 14);
            knopf.Pressed += () => Waehlen($"{name}{(beruf != "" ? $" ({beruf})" : "")}", erzeuger);
            _inhalt.AddChild(knopf);
            if (verboten is not null)
                Hauptmenue.Text(_inhalt, "✗ " + verboten, 12, Rot, umbruchBreite: Breite);
        }
        Hauptmenue.Knopf(_inhalt, "Schließen (Esc)", Schliessen).SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    /// <summary>Der Umschalter „Gebäude | Wege“ oben in der Liste (Taste G schaltet ebenfalls um).</summary>
    private void Umschalter()
    {
        var zeile = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        zeile.AddThemeConstantOverride("separation", 6);
        _inhalt.AddChild(zeile);
        foreach (var (name, wege, tipp) in new[] { ("Gebäude", false, "Neue Häuser und Werkstätten bauen."), ("Wege (G)", true, "Wege anklicken und ausbauen: Kies, Pflaster, Antrag im Rat.") })
        {
            var knopf = new Button
            {
                Text = name, ToggleMode = true, ButtonPressed = _wege == wege, FocusMode = FocusModeEnum.None, TooltipText = tipp,
                CustomMinimumSize = new Vector2(150, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            var ziel = wege;
            knopf.Pressed += () => WegeModus = ziel;
            zeile.AddChild(knopf);
        }
    }

    /// <summary>Wege-Modus: Legende der Belagfarben und ein Hinweis; die Wege selbst leuchten in der Stadt.</summary>
    private void WegeZeigen()
    {
        Hauptmenue.Text(_inhalt, "Wege", 22, Gold, zentriert: true);
        Umschalter();
        Hauptmenue.Text(_inhalt, "Alle Wege der Stadt leuchten in der Farbe ihres Belags. Fahrt mit der Maus über einen Weg, um Belag, nächste Stufe, Kosten und Bauzeit zu sehen; ein Klick öffnet die Wegtafel zum Ausbauen.",
            13, Grau, umbruchBreite: Breite);
        foreach (var (name, stufe, baustelle, tipp) in new[]
        {
            ("Trampelpfad", Belagstufe.Trampelpfad, false, "Ausgetretene Erde: Karren fahren hier am langsamsten."),
            ("Fahrweg", Belagstufe.Fahrweg, false, "Von Rädern ausgefahrene Erde mit Spurrillen."),
            ("Kies", Belagstufe.Kies, false, "Mit Kies geschotterte Straße (Bauauftrag)."),
            ("Pflaster", Belagstufe.Pflaster, false, "Gepflasterte Straße: schnell und sicher, aber teuer."),
            ("Baustelle", Belagstufe.Kies, true, "Hier wird gerade gebaut."),
        })
        {
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 10);
            zeile.TooltipText = tipp;
            _inhalt.AddChild(zeile);
            zeile.AddChild(new ColorRect { Color = Stadtansicht.WegeFarbe(stufe, baustelle), CustomMinimumSize = new Vector2(28, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Pass, TooltipText = tipp });
            Hauptmenue.Text(zeile, name, 14, Hell).TooltipText = tipp;
        }
        Hauptmenue.Knopf(_inhalt, "Schließen (Esc)", Schliessen).SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    /// <summary>
    /// Legende: die Farben der Bauzonen in der Stadt (die Zeile „FahrwegAmpeln.Count == 0 → return“ aus #282 gehörte nur in FahrwegZeigen:
    /// bei offener Liste gibt es nie Ampeln, die ganze Liste fehlte). Steht in der Liste und in der Platzwahl am Start.
    /// </summary>
    private void LagenLegende(Stadtwirtschaft w)
    {
        var legende = new HBoxContainer();
        legende.AddThemeConstantOverride("separation", 14);
        _inhalt.AddChild(legende);
        foreach (var lage in new[] { Lage.Kern, Lage.Mauerring, Lage.Vorstadt })
        {
            var punkt = new ColorRect { Color = Stadtansicht.LageFarbe(lage), CustomMinimumSize = new Vector2(14, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            legende.AddChild(punkt);
            var lageTipp = $"Bauzone {Stadtansicht.LageName(lage)}: In dieser Farbe sind Bauplätze auf der Karte markiert; die Lage bestimmt Preis und Kundschaft.";
            punkt.TooltipText = lageTipp;
            punkt.MouseFilter = MouseFilterEnum.Pass;
            Hauptmenue.Text(legende, Stadtansicht.LageName(lage), 13, Hell).TooltipText = lageTipp;
        }
        if (w.Karte?.Bauzonen.Any(z => z.NurWerkstaetten) == true) WerkstattplatzLegende();
    }

    private void PlatzwahlZeigen(Stadtwirtschaft w, (string Name, Func<double, double, int, BauBefehl> Erzeuger, BauBefehl Beispiel) g)
    {
        if (w.Bauen.StartwahlVon(_spieler!) is { } wahl) { StartwahlZeigen(w, wahl, g); return; }
        var vorschau = OhneOrt(w, g.Beispiel);
        var waehrung = w.Daten.Allgemein.Waehrung;
        Hauptmenue.Text(_inhalt, "Platz wählen", 22, Gold, zentriert: true);
        Hauptmenue.Text(_inhalt, g.Name, 17, Hell, zentriert: true);
        Hauptmenue.Text(_inhalt,
            $"Fläche {Zahlenformat.Ganz(vorschau.Grundriss.Breite)} × {Zahlenformat.Ganz(vorschau.Grundriss.Tiefe)} m (mit 2 m Vorplatz; auf einem Wohnhausplatz passt sich ein Wohnhaus ein) · Bauzeit {BauzeitText(vorschau.BauzeitMinuten)} · " +
            $"Kosten {Zahlenformat.Ganz(vorschau.Kosten)} {waehrung}", 14, Grau, umbruchBreite: Breite);

        // Zustand des Umrisses: grün oder rot mit Grund
        if (_stadt!.BauAuftrag is null)
            Hauptmenue.Text(_inhalt, "Bewegt die Maus über die Stadt.", 15, Grau, umbruchBreite: Breite);
        else if (_stadt.BauGrund is { } grund)
            Hauptmenue.Text(_inhalt, "✗ " + grund, 15, Rot, umbruchBreite: Breite);
        else
            Hauptmenue.Text(_inhalt, "✔ Hier kann gebaut werden – Klick setzt das Gebäude.", 15, Gruen, umbruchBreite: Breite);
        if (_stadt.BauAuftrag?.Front is not null)
            Hauptmenue.Text(_inhalt, "An der Front der Zeile: Das Gebäude rastet bündig ein, die Straße bestimmt seine Drehung.", 13, Grau, umbruchBreite: Breite);
        if (_stadt.BauAuftrag is { } auftrag && w.Bauen.Vorschau(_spieler!, auftrag) is { Weichen.Count: > 0 } hier)
            AbrissZeigen(w, hier);
        if (_stadt.BauGrund is null && _stadt.BauzoneUnterMaus is { NurWerkstaetten: true }) // rot nennt der Grund es schon
            Hauptmenue.Text(_inhalt, "Werkstatt-Bauplatz: Hier dürfen nur Werkstätten stehen.", 13, Grau, umbruchBreite: Breite).TooltipText = WerkstattTippText;
        FahrwegZeigen(g.Beispiel);
        Hauptmenue.Text(_inhalt, "R dreht das Gebäude (nur ohne Zeile – an der Front stellt die Straße es) · Q/E drehen die Kamera · Rechtsklick oder Esc: zurück zur Auswahl",
            13, Grau, umbruchBreite: Breite);

        var knoepfe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        knoepfe.AddThemeConstantOverride("separation", 10);
        _inhalt.AddChild(knoepfe);
        var drehen = Hauptmenue.Knopf(knoepfe, "Drehen (R)", () => _stadt.BauDrehung = (_stadt.BauDrehung + 1) % 4);
        drehen.CustomMinimumSize = new Vector2(120, 36);
        var zurueck = Hauptmenue.Knopf(knoepfe, "Zurück", Zurueck);
        zurueck.CustomMinimumSize = new Vector2(120, 36);
    }

    /// <summary>
    /// Häuserzeilen: Was an der Stelle weicht (orange Marken in der Stadt), das Abriss-Geld, und ob das Geld für Bau und Abriss reicht. Der Kern
    /// sagt es auch als Grund (rot); hier steht die Rechnung.
    /// </summary>
    private void AbrissZeigen(Stadtwirtschaft w, Bauvorschau hier)
    {
        var waehrung = w.Daten.Allgemein.Waehrung;
        var gesamt = hier.Kosten; // Bau und Abriss-Geld an dieser Stelle
        var reicht = _spieler!.Vermoegen + 0.5 >= gesamt;
        Hauptmenue.Text(_inhalt, $"Hier weichen: {Stadtansicht.AbrissText(hier.Weichen)}", 14, Gold, umbruchBreite: Breite);
        Hauptmenue.Text(_inhalt,
            $"Abriss-Geld {Zahlenformat.Ganz(hier.Abriss)} {waehrung}, mit dem Bau {Zahlenformat.Ganz(gesamt)} {waehrung} – " +
            (reicht ? "euer Geld reicht." : $"euer Geld reicht nicht, es fehlen {Zahlenformat.Ganz(gesamt - _spieler.Vermoegen)} {waehrung}."),
            14, reicht ? Gruen : Rot, umbruchBreite: Breite);
    }

    /// <summary>
    /// Die Platzwahl am Start (<see cref="Bauwesen.StartwahlVon"/>): Schritt 1 das Wohnhaus, Schritt 2 die Werkstatt des Berufs. Kein Preis,
    /// keine Bauzeit (die Startform steht sofort und kostet nichts) und kein „Zurück“ – sonst wie die Platzwahl eines Neubaus.
    /// </summary>
    private void StartwahlZeigen(Stadtwirtschaft w, Startwahl wahl, (string Name, Func<double, double, int, BauBefehl> Erzeuger, BauBefehl Beispiel) g)
    {
        var vorschau = w.Bauen.Vorschau(_spieler!, g.Beispiel);
        Hauptmenue.Text(_inhalt, "Euer Platz in der Stadt", 22, Gold, zentriert: true);
        Hauptmenue.Text(_inhalt, wahl.WohnhausOffen ? $"Schritt 1 von 2: Wohnhaus ({g.Name})" : $"Schritt 2 von 2: Werkstatt ({g.Name})", 17, Hell, zentriert: true);
        Hauptmenue.Text(_inhalt,
            "Ihr wählt selbst, wo Euer Haus beginnt: erst den Platz des Wohnhauses, dann den der Werkstatt. " +
            (w.Bauen.ZeilenAktiv
                ? "Das Haus kommt in eine Häuserzeile an der Front einer Straße in den farbigen Bauzonen; fern einer Front ist kein Bau möglich. "
                : "Erlaubt ist jede freie Stelle in den farbigen Bauzonen – am Raster von 2 m (V blendet die Rasterlinien ein und aus), mit der Vorderseite an einer Straße. ") +
            "Beides kostet nichts und steht sofort.",
            13, Grau, umbruchBreite: Breite);
        Hauptmenue.Text(_inhalt, $"Fläche {Zahlenformat.Ganz(vorschau.Grundriss.Breite)} × {Zahlenformat.Ganz(vorschau.Grundriss.Tiefe)} m (mit 2 m Vorplatz)", 14, Grau, umbruchBreite: Breite);
        LagenLegende(w);

        // Zustand des Umrisses: grün oder rot mit Grund
        if (_stadt!.BauAuftrag is null)
            Hauptmenue.Text(_inhalt, "Bewegt die Maus über die Stadt.", 15, Grau, umbruchBreite: Breite);
        else if (_stadt.BauGrund is { } grund)
            Hauptmenue.Text(_inhalt, "✗ " + grund, 15, Rot, umbruchBreite: Breite);
        else
            Hauptmenue.Text(_inhalt, wahl.WohnhausOffen ? "✔ Hier kann das Wohnhaus stehen – Klick wählt den Platz." : "✔ Hier kann die Werkstatt stehen – Klick wählt den Platz.", 15, Gruen, umbruchBreite: Breite);
        if (_stadt.BauGrund is null && _stadt.BauzoneUnterMaus is { NurWerkstaetten: true }) // rot nennt der Grund es schon
            Hauptmenue.Text(_inhalt, "Werkstatt-Bauplatz: Hier dürfen nur Werkstätten stehen.", 13, Grau, umbruchBreite: Breite).TooltipText = WerkstattTippText;
        FahrwegZeigen(g.Beispiel);
        Hauptmenue.Text(_inhalt, "R dreht das Gebäude (nur ohne Zeile – an der Front stellt die Straße es) · Q/E drehen die Kamera", 13, Grau, umbruchBreite: Breite);

        var knoepfe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _inhalt.AddChild(knoepfe);
        var drehen = Hauptmenue.Knopf(knoepfe, "Drehen (R)", () => _stadt.BauDrehung = (_stadt.BauDrehung + 1) % 4);
        drehen.CustomMinimumSize = new Vector2(120, 36);
    }

    /// <summary>
    /// Bei einer Werkstatt: die Zeile „Fahrt zum Markt: … min“ (Farbe der Stufe, Tooltip mit Rückfahrt und schnellstem Karren) und eine kurze
    /// Legende der Ampeln. Die Zahlen kommen aus dem Kern über die Stadtansicht (<see cref="Stadtansicht.FahrwegSchilder"/>).
    /// </summary>
    private void FahrwegZeigen(BauBefehl beispiel)
    {
        if (beispiel is not WerkstattBauen) return;
        if (_stadt!.FahrwegSchilder.FirstOrDefault(s => s.Bester) is { } f)
        {
            var zeile = new HBoxContainer { TooltipText = FahrwegAnzeige.Tipp(f, _stadt.FahrwegSchilder.Count), MouseFilter = MouseFilterEnum.Stop };
            zeile.AddThemeConstantOverride("separation", 8);
            _inhalt.AddChild(zeile);
            Hauptmenue.Text(zeile, "Fahrt zum Markt:", 15, Hell).MouseFilter = MouseFilterEnum.Pass;
            Hauptmenue.Text(zeile, FahrwegAnzeige.Kurz(f), 15, Schriften.LesbareFarbe(Fahrzeitstufen.Stufe(f.Hin))).MouseFilter = MouseFilterEnum.Pass;
        }
        if (_stadt.FahrwegAmpeln.Count == 0) return;
        var legende = new HBoxContainer { TooltipText = "Die Marken auf den freien Bauorten zeigen, wie lange der Startkarren von dort zum nächsten Marktplatz fährt (hin).", MouseFilter = MouseFilterEnum.Stop };
        legende.AddThemeConstantOverride("separation", 6);
        _inhalt.AddChild(legende);
        foreach (var (farbe, text) in new[] { (Fahrzeitstufen.Gruen, $"bis {Fahrzeitstufen.GruenBis} min"), (Fahrzeitstufen.Gelb, $"bis {Fahrzeitstufen.GelbBis} min"), (Fahrzeitstufen.Rot, "weiter") })
        {
            legende.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Pass });
            Hauptmenue.Text(legende, text, 13, Grau).MouseFilter = MouseFilterEnum.Pass;
        }
    }

    /// <summary>Was der Tooltip über einem Werkstatt-Bauplatz sagt (einfache Sprache).</summary>
    private const string WerkstattTippText = "Nur Werkstätten: Dieser Bauplatz liegt nah am Markt und ist für Werkstätten freigehalten. Ein Wohnhaus darf hier nicht stehen.";

    /// <summary>Zeile der Legende: der gestrichelte Rand mit Amboss bedeutet „nur Werkstätten“.</summary>
    private void WerkstattplatzLegende()
    {
        var zeile = new HBoxContainer { TooltipText = WerkstattTippText, MouseFilter = MouseFilterEnum.Stop };
        zeile.AddThemeConstantOverride("separation", 4);
        _inhalt.AddChild(zeile);
        foreach (var farbe in new[] { Stadtansicht.WerkstattplatzEisen, Stadtansicht.WerkstattplatzHell, Stadtansicht.WerkstattplatzEisen })
            zeile.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Pass });
        Hauptmenue.Text(zeile, "  Rand mit Amboss: nur Werkstätten", 13, Hell).MouseFilter = MouseFilterEnum.Pass;
    }

    private PanelContainer? _werkstattTipp;

    /// <summary>
    /// Ein kleiner Tooltip an der Maus, solange sie im Baumodus über einem Werkstatt-Bauplatz steht (die Stadt ist kein Steuerelement, ein
    /// gewöhnlicher Tooltip ginge dort nicht). Er hängt als „oberste Ebene“ an der Tafel – kein Container verschiebt ihn.
    /// </summary>
    private void WerkstattTippAktualisieren()
    {
        var zeigen = Visible && !_wege && _stadt is { BauFest: false, HatWerkstattplaetze: true } && _stadt.BauzoneUnterMaus is { NurWerkstaetten: true } && GetViewport().GuiGetHoveredControl() is null;
        if (!zeigen)
        {
            if (_werkstattTipp is { Visible: true }) _werkstattTipp.Hide();
            return;
        }
        if (_werkstattTipp is null)
        {
            _werkstattTipp = new PanelContainer { TopLevel = true, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100 };
            _werkstattTipp.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color(0.12f, 0.11f, 0.09f, 0.96f), BorderColor = new Color(0.95f, 0.82f, 0.45f, 0.8f),
                BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
                ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 6, ContentMarginBottom = 6,
            });
            var text = new Label { Text = "Nur Werkstätten\nDieser Bauplatz ist für Werkstätten freigehalten –\nein Wohnhaus darf hier nicht stehen.", MouseFilter = MouseFilterEnum.Ignore };
            text.AddThemeFontSizeOverride("font_size", 14);
            _werkstattTipp.AddChild(text);
            AddChild(_werkstattTipp);
        }
        _werkstattTipp.Show();
        var maus = GetViewport().GetMousePosition();
        _werkstattTipp.GlobalPosition = Tooltips.Lage(maus, _werkstattTipp.GetCombinedMinimumSize(), GetViewport().GetVisibleRect().Size);
    }

    /// <summary>„4 Stunden", „1 Spieljahr", „2 Spieljahre" – ein Spieljahr hat 1.020 Spielminuten.</summary>
    public static string BauzeitText(int minuten)
    {
        if (minuten >= Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag)
        {
            var jahre = minuten / (double)Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag;
            return jahre == 1 ? "1 Spieljahr" : $"{jahre:0.#} Spieljahre";
        }
        return minuten % 60 == 0 ? $"{minuten / 60} Stunden" : $"{minuten} Minuten";
    }
}
