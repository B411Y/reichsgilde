using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Wirtschaft;
using Zuordnung = Reichsgilde.Werkstattrechnung;

namespace Reichsgilde;

public partial class WerkstattTischAnzeige
{
    /// <summary>Die Teile eines Kastens samt Arbeitern, die nachgezogen werden.</summary>
    private sealed class Werkbank
    {
        public required string Ware { get; init; }
        public required Button Knopf { get; init; }
        public required bool Breit { get; init; }
        public Control Platte = null!;
        public Button Stern = null!;
        public Button? Schloss;
        public Label Bestand = null!, Gewinn = null!;
        public ProgressBar Balken = null!;
        public readonly List<(string Zutat, int Menge, Label Zahl)> Zutaten = new();
        public readonly List<(int Nummer, Button Knopf, Control Rahmen)> Figuren = new();
        public bool Besetzt, Steht, Hauptware;
    }

    private readonly List<Werkbank> _baenke = new();
    private Werkbank? _ziel; // Kasten unter der Maus, während Arbeiter gewählt sind

    private static Texture2D Eiche => GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/tisch/eiche.webp");
    private static Texture2D Schlossbild => GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/symbole/schloss.svg");

    /// <summary>Baut die Kästen und die Lagerleiste für die jetzige Fenstergröße neu.</summary>
    private void LeibBauen(Stadtwirtschaft w, Betrieb b, IReadOnlyList<ArbeiterZeile> arbeiter, IReadOnlyList<string> zutaten, IReadOnlyList<string> sonst,
        bool verwalter)
    {
        if (_leib is not null)
        {
            Tooltips.SchliessenAus(_leib); // Hinweise der alten Kästen
            _spalte.RemoveChild(_leib);
            _leib.QueueFree();
        }
        _baenke.Clear();
        _ziel = null;
        var produkte = b.Artdaten.Produkte.ToList();
        var hoch = _groesse.Y >= WMass("eng_hoehe");
        var kopf = hoch ? Mass("kopf") : WMass("kopf_eng");
        _kopf.CustomMinimumSize = new Vector2(0, kopf);
        var luecke = WMass("luecke");
        var rand = FensterStil.Mass("breite", "TischRahmen") + FensterStil.Mass("abstand", "TischRahmen");
        var leib = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        leib.AddThemeConstantOverride("separation", luecke);
        _spalte.AddChild(leib);
        _leib = leib;
        // Erst die Lagerleiste: Die Kästen bekommen, was Kopfzeile und Leiste wirklich übrig lassen (sonst rollt das Fenster)
        var bereichBreite = _groesse.X - 2 * rand;
        var rezepte = produkte.Max(ware => w.Daten.Waren[ware].Zutaten.Count);
        (float Breite, float Hoehe, Zuordnung.Bankmasse Masse) Banken(Control lager)
        {
            var bereich = Zuordnung.Bankbereich(_groesse.X, _groesse.Y, rand, MathF.Max(kopf, _kopf.GetCombinedMinimumSize().Y),
                MathF.Max(lager.GetCombinedMinimumSize().Y, lager.CustomMinimumSize.Y), luecke);
            var (breite, hoehe) = Zuordnung.Bankgroesse(bereich.Breite, bereich.Hoehe, produkte.Count, luecke);
            hoehe = MathF.Min(hoehe, Zuordnung.BankHoechstens);
            return (breite, hoehe, Zuordnung.Masse(breite, hoehe, rezepte));
        }
        var lager = LagerBauen(w, zutaten, sonst, hoch, verwalter, bereichBreite, flach: false);
        leib.AddChild(lager);
        var (bankBreite, bankHoehe, masse) = Banken(lager);
        if (Zuordnung.Bedarf(masse, rezepte) > bankHoehe) // sehr niedrig (1366×768 bei 200 %): flache Lagerleiste, sonst ragt der Balken heraus
        {
            leib.RemoveChild(lager);
            lager.QueueFree();
            lager = LagerBauen(w, zutaten, sonst, hoch, verwalter, bereichBreite, flach: true);
            leib.AddChild(lager);
            (bankBreite, bankHoehe, masse) = Banken(lager);
        }

        var raster = new GridContainer
        {
            Columns = Zuordnung.Spalten(produkte.Count), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkCenter,
        };
        raster.AddThemeConstantOverride("h_separation", luecke);
        raster.AddThemeConstantOverride("v_separation", luecke);
        foreach (var ware in produkte) raster.AddChild(BankBauen(w, b, ware, arbeiter, masse, new Vector2(bankBreite, bankHoehe), verwalter));
        leib.AddChild(raster);
        leib.MoveChild(raster, 0);
    }

    private Control BankBauen(Stadtwirtschaft w, Betrieb b, string ware, IReadOnlyList<ArbeiterZeile> arbeiter, Zuordnung.Bankmasse m, Vector2 groesse,
        bool verwalter)
    {
        var knopf = Tisch.NurTastenfokus(new Button { ThemeTypeVariation = "WerkbankKnopf", CustomMinimumSize = groesse });
        var bank = new Werkbank { Ware = ware, Knopf = knopf, Breit = m.Breit };
        _baenke.Add(bank);
        knopf.Pressed += () => Zuteilen(ware);
        var besetzt = arbeiter.Where(z => z.Ware == ware).ToList();
        var (gesicht, mitName) = Zuordnung.Figuren(m, groesse.X, besetzt.Count);
        var platte = groesse.Y - Zuordnung.Reihenhoehe(m) - Zuordnung.Spalt; // auf allen Bänken gleich hoch
        bank.Platte = BankPlatte(bank, platte);
        knopf.AddChild(bank.Platte);

        var inhalt = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var seite in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" }) inhalt.AddThemeConstantOverride(seite, m.Rand);
        inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        inhalt.OffsetBottom = platte;
        knopf.AddChild(inhalt);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        spalte.AddThemeConstantOverride("separation", m.Abstand);
        inhalt.AddChild(spalte);
        var breite = groesse.X - 2 * m.Rand;

        bank.Stern = Stern(bank, m.Breit ? m.Kopf : WMass("schloss"));
        bank.Gewinn = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        var gewinn = new TippReihe { Tipp = () => Tooltip(ware), MouseFilter = MouseFilterEnum.Pass, Alignment = BoxContainer.AlignmentMode.Center };
        gewinn.AddThemeConstantOverride("separation", 2);
        Tooltips.Merken(gewinn, "Gewinn je Stück");
        gewinn.AddChild(bank.Gewinn);
        var muenze = Tisch.Muenze();
        if (!m.Breit) muenze.CustomMinimumSize = new Vector2(16, 16);
        gewinn.AddChild(muenze);
        if (verwalter) bank.Schloss = Schloss(ware, m.Breit ? m.Kopf : WMass("schloss"));
        bank.Bestand = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Pass };
        bank.Bestand.TooltipText = "Im Lager / Platz je Ware. Ist er voll, ruht die Arbeit an der Ware.";
        var bild = new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: m.Bild > 60) { Tipp = () => Tooltip(ware) };
        bild.Seite = m.Bild;

        if (m.Breit)
        {
            var kopfZeile = Reihe(spalte, m.Abstand);
            kopfZeile.AddChild(bank.Stern);
            kopfZeile.AddChild(NameFeld(ware, breite - m.Kopf - 80 - 2 * m.Abstand, expand: true));
            kopfZeile.AddChild(gewinn);
            var mitte = Reihe(spalte, 6, mitte: true);
            mitte.SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkCenter; // übrige Höhe: die Mitte bleibt in der Mitte
            if (w.Daten.Waren[ware].Zutaten.Count > 0) mitte.AddChild(Zutatenraster(w, bank, ware, m));
            mitte.AddChild(bild);
            mitte.AddChild(bank.Bestand);
            if (bank.Schloss is not null) mitte.AddChild(bank.Schloss); // neben dem Bestand: In der Namenszeile bliebe dem Namen kein Platz
        }
        else
        {
            spalte.AddChild(NameFeld(ware, breite, expand: false, klein: m.Kopf < 26));
            var block = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkCenter };
            block.AddThemeConstantOverride("separation", m.Abstand);
            spalte.AddChild(block);
            var mitte = Reihe(block, 4, mitte: true);
            mitte.AddChild(bank.Stern);
            mitte.AddChild(bild);
            var zahlen = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            zahlen.AddThemeConstantOverride("separation", 0);
            zahlen.AddChild(bank.Bestand);
            zahlen.AddChild(gewinn);
            mitte.AddChild(zahlen);
            if (bank.Schloss is not null) mitte.AddChild(bank.Schloss);
            var zutatenZeile = Reihe(block, 6, mitte: true);
            foreach (var (zutat, menge) in w.Daten.Waren[ware].Zutaten) zutatenZeile.AddChild(Zutat(w, bank, zutat, menge, m.Zutat));
        }
        bank.Balken = new ProgressBar
        {
            ShowPercentage = false, MaxValue = 1, Step = 0.001, CustomMinimumSize = new Vector2(0, m.Balken), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore, ThemeTypeVariation = "TischBalken",
        };
        spalte.AddChild(bank.Balken);

        var figuren = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        figuren.AddThemeConstantOverride("separation", Zuordnung.FigurAbstand);
        figuren.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        figuren.OffsetTop = -(groesse.Y - platte);
        knopf.AddChild(figuren);
        foreach (var z in besetzt)
        {
            var figur = Figur(z, gesicht, mitName);
            figuren.AddChild(figur.Knopf);
            bank.Figuren.Add((z.Nummer, figur.Knopf, figur.Rahmen));
        }
        return knopf;
    }

    /// <summary>Der Kasten der Ware; die Arbeiter sitzen darunter. Rot gerahmt, wenn die Arbeit steht; hell, wohin die Gewählten kommen.</summary>
    private Control BankPlatte(Werkbank bank, float hoehe)
    {
        var f = new Control { TextureRepeat = TextureRepeatEnum.Enabled, TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore };
        f.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        f.Draw += () =>
        {
            var platte = new Rect2(0, 0, f.Size.X, hoehe);
            Holz(f, platte, WFarbe(bank.Besetzt ? "holz_hell" : "holz_dunkel"));
            if (bank.Steht) f.DrawRect(platte.Grow(-2), WFarbe("steht"), false, 4);
            else if (_ziel == bank) f.DrawRect(platte.Grow(-1.5f), WFarbe("ziel"), false, 3);
        };
        return f;
    }

    private static void Holz(Control f, Rect2 r, Color ton)
    {
        f.DrawTextureRect(Eiche, r, true, ton);
        f.DrawRect(r, WFarbe("kante"), false, 2);
        f.DrawLine(r.Position + new Vector2(2, 2), r.Position + new Vector2(r.Size.X - 2, 2), WFarbe("glanz"), 2);
    }

    private static HBoxContainer Reihe(Container eltern, int abstand, bool mitte = false)
    {
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = mitte ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin };
        reihe.AddThemeConstantOverride("separation", abstand);
        eltern.AddChild(reihe);
        return reihe;
    }

    /// <summary>
    /// Der Warenname; passt er nicht, erst kleiner, dann noch eine Stufe kleiner, erst zuletzt mit „…“. Nach dem Aufbau zählt die wirklich freie
    /// Breite (<paramref name="platz"/> ist nur die Schätzung davor).
    /// </summary>
    private static Label NameFeld(string ware, float platz, bool expand, bool klein = false)
    {
        var name = new Label
        {
            Text = ware, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        float Breite(string typ, int groesse) => FensterStil.Thema.GetFont("font", typ).GetStringSize(ware, HorizontalAlignment.Left, -1, groesse).X;
        void Einpassen(float frei)
        {
            var art = klein || Breite("WerkbankName", FensterStil.Thema.GetFontSize("font_size", "WerkbankName")) > frei ? "WerkbankNameEng" : "WerkbankName";
            var groesse = FensterStil.Thema.GetFontSize("font_size", art);
            if (Breite(art, groesse) > frei) groesse = Math.Max(Schriften.MindestGroesse, groesse - 1);
            if (name.ThemeTypeVariation != art) name.ThemeTypeVariation = art;
            if (!name.HasThemeFontSizeOverride("font_size") || name.GetThemeFontSize("font_size") != groesse) name.AddThemeFontSizeOverride("font_size", groesse);
        }
        Einpassen(platz);
        name.Resized += () => Einpassen(name.Size.X);
        if (!expand) name.CustomMinimumSize = new Vector2(platz, 0);
        return name;
    }

    /// <summary>Die Zutaten links neben dem Bild: untereinander, wenn die Spalte neben das Bild passt, sonst zu zweit.</summary>
    private Control Zutatenraster(Stadtwirtschaft w, Werkbank bank, string ware, Zuordnung.Bankmasse m)
    {
        var zutaten = w.Daten.Waren[ware].Zutaten;
        var raster = new GridContainer { Columns = Zuordnung.Zutatenspalten(zutaten.Count, m.Zutat, m.Bild), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        raster.AddThemeConstantOverride("v_separation", 0);
        raster.AddThemeConstantOverride("h_separation", 6);
        foreach (var (zutat, menge) in zutaten) raster.AddChild(Zutat(w, bank, zutat, menge, m.Zutat));
        return raster;
    }

    private Control Zutat(Stadtwirtschaft w, Werkbank bank, string zutat, int menge, int seite)
    {
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddThemeConstantOverride("separation", 2);
        var bild = new Warenbild(zutat, Warenwertigkeit.Stufe(w.Daten, zutat), gross: false) { Tipp = () => $"{menge} je Stück\n{Tooltip(zutat)}" };
        bild.Seite = seite;
        reihe.AddChild(bild);
        var zahl = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddChild(zahl);
        bank.Zutaten.Add((zutat, menge, zahl));
        return reihe;
    }

    /// <summary>Gefüllt: die Hauptware. Ein Klick macht diese Ware zur Hauptware (alle arbeiten dann daran).</summary>
    private Button Stern(Werkbank bank, int seite)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.QuadratKnopf("", " "));
        knopf.CustomMinimumSize = new Vector2(seite, seite);
        var zeichen = new Control { MouseFilter = MouseFilterEnum.Ignore };
        zeichen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        zeichen.Draw += () =>
        {
            var mitte = zeichen.Size / 2;
            var aussen = Mathf.Min(mitte.X, mitte.Y) * 0.7f;
            var punkte = Enumerable.Range(0, 10).Select(i =>
            {
                var winkel = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
                return mitte + new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * (i % 2 == 0 ? aussen : aussen * 0.45f);
            }).ToArray();
            if (bank.Hauptware) zeichen.DrawColoredPolygon(punkte, FensterStil.Farbe("stern", "TischFenster"));
            else zeichen.DrawPolyline(punkte.Append(punkte[0]).ToArray(), WFarbe("stern_leer"), 2, true);
        };
        knopf.AddChild(zeichen);
        knopf.Pressed += () =>
        {
            if (_betrieb is { } b) Befehlen(new ProduktWaehlen(b.Name, bank.Ware));
        };
        return knopf;
    }

    /// <summary>Kleines Schloss (nur mit Verwalter): Zurückgehaltene Ware verkauft der Karren nicht von selbst.</summary>
    private Button Schloss(string ware, int seite)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.QuadratKnopf("", " "));
        knopf.ToggleMode = true;
        knopf.CustomMinimumSize = new Vector2(seite, seite);
        var bild = new TextureRect
        {
            Texture = Schlossbild, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore, Name = "Schloss",
        };
        bild.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var rand = seite / 6f;
        (bild.OffsetLeft, bild.OffsetTop, bild.OffsetRight, bild.OffsetBottom) = (rand, rand, -rand, -rand);
        knopf.AddChild(bild);
        knopf.Toggled += an =>
        {
            if (_betrieb is { } b) Befehlen(new WareZurueckhalten(b.Name, ware, an));
        };
        return knopf;
    }

    private static void SchlossZeigen(Button knopf, string ware, bool zu)
    {
        knopf.SetPressedNoSignal(zu);
        knopf.GetNode<TextureRect>("Schloss").SelfModulate = WFarbe(zu ? "schloss_zu" : "schloss_auf");
        var hinweis = zu ? $"Zurückgehalten: Der Karren verkauft {ware} nicht. Klick: freigeben." : $"Zurückhalten: Der Karren verkauft {ware} dann nicht von selbst.";
        if (knopf.TooltipText != hinweis) knopf.TooltipText = hinweis;
    }

    /// <summary>Ein Arbeiter als anklickbares Gesicht, mit Namen, wenn Platz ist; gewählt mit hellem Rahmen.</summary>
    private (Button Knopf, Control Rahmen) Figur(ArbeiterZeile z, int gesicht, bool mitName)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf(""));
        knopf.ToggleMode = true;
        knopf.SizeFlagsVertical = SizeFlags.ShrinkBegin; // direkt unter der Platte
        knopf.SetPressedNoSignal(_gewaehlt.Contains(z.Nummer));
        knopf.CustomMinimumSize = new Vector2(mitName ? Zuordnung.BreiteMitName : gesicht + Zuordnung.FigurRand,
            gesicht + Zuordnung.FigurRand + (mitName ? Zuordnung.NameHoehe : 0));
        knopf.TooltipText = Zuordnung.FigurHinweis(z);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddThemeConstantOverride("separation", 0);
        spalte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        var bild = PortraetAnzeige.Neu(gesicht, lebendig: false);
        bild.MouseFilter = MouseFilterEnum.Ignore;
        bild.Ready += () => bild.Zeigen(z.Volk, z.Geschlecht, z.Aussehen, Aussehenspalette.AltersstufeAus(z.Menschenjahre), Kleidung.Schlicht, Standgruppe.Gemeiner);
        mitte.AddChild(bild);
        spalte.AddChild(mitte);
        if (mitName)
            spalte.AddChild(new Label
            {
                Text = z.Name.Length > 0 ? z.Name.Split(' ')[0] : $"{z.Arbeitskraft} {z.Nummer}", ThemeTypeVariation = "WerkbankFigur", ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(0, Zuordnung.NameHoehe),
            });
        knopf.AddChild(spalte);
        var rahmen = new Control { MouseFilter = MouseFilterEnum.Ignore };
        rahmen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        rahmen.Draw += () =>
        {
            if (knopf.ButtonPressed) rahmen.DrawRect(new Rect2(Vector2.Zero, rahmen.Size).Grow(-1.5f), WFarbe("wahl"), false, 3);
        };
        knopf.AddChild(rahmen);
        knopf.Toggled += an =>
        {
            if (an) _gewaehlt.Add(z.Nummer);
            else _gewaehlt.Remove(z.Nummer);
            rahmen.QueueRedraw();
            _sofort = true;
        };
        return (knopf, rahmen);
    }

    /// <summary>Die gewählten Arbeiter an diese Ware setzen (Hauptware: ohne eigene Zuteilung).</summary>
    private void Zuteilen(string ware)
    {
        if (_gewaehlt.Count == 0 || _betrieb is not { } b || _simulation?.Wirtschaft is not { } w) return;
        foreach (var z in w.Werkstaetten.Arbeiterliste(b).Where(z => _gewaehlt.Contains(z.Nummer) && z.Ware != ware))
            Befehlen(new ArbeiterZuteilen(b.Name, z.Nummer, ware == b.Produkt ? null : ware));
        _gewaehlt.Clear();
        if (_leib is not null) Tooltips.SchliessenAus(_leib); // „Gewählte an … setzen“ gilt nicht mehr
        _sofort = true;
    }

    /// <summary>Den Kasten unter der Maus hervorheben, solange Arbeiter gewählt sind.</summary>
    private void ZielNachziehen()
    {
        var neu = _gewaehlt.Count > 0 ? _baenke.FirstOrDefault(x => x.Knopf.GetGlobalRect().HasPoint(GetGlobalMousePosition())) : null;
        if (neu == _ziel) return;
        _ziel?.Platte.QueueRedraw();
        neu?.Platte.QueueRedraw();
        _ziel = neu;
    }

    private void BaenkeAktualisieren(Stadtwirtschaft w, Betrieb b, IReadOnlyList<ArbeiterZeile> arbeiter, IReadOnlyList<Zuordnung.Warenstand> stand)
    {
        var inArbeit = w.Werkstaetten.WarenInArbeit(b);
        var grenze = b.LagerKapazitaetJeWare;
        foreach (var bank in _baenke)
        {
            var s = stand.First(x => x.Ware == bank.Ware);
            var arbeit = inArbeit.FirstOrDefault(x => x.Ware == bank.Ware);
            var besetzt = s.Arbeiter > 0;
            var steht = besetzt && arbeit?.Stillstand is not null;
            if (besetzt != bank.Besetzt || steht != bank.Steht)
            {
                (bank.Besetzt, bank.Steht) = (besetzt, steht);
                bank.Platte.QueueRedraw();
            }
            bank.Balken.Value = Zuordnung.Balkenstand(b.FortschrittVon(bank.Ware), b.MinutenJeStueck(bank.Ware));
            Art(bank.Balken, steht ? "TischBalkenVoll" : "TischBalken");
            var eng = bank.Breit ? "" : "Eng";
            Setzen(bank.Bestand, $"{Zahlenformat.Ganz(b.ImLager(bank.Ware))}/{Zahlenformat.Ganz(grenze)}");
            Art(bank.Bestand, (s.Voll ? "WerkbankZahlVoll" : "WerkbankZahl") + eng);
            var gewinn = Kalkulation.GewinnJeStueck(w, b, bank.Ware).Gewinn;
            Setzen(bank.Gewinn, (gewinn >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(gewinn)));
            Art(bank.Gewinn, (gewinn >= 0 ? "WerkbankGewinnGut" : "WerkbankGewinnSchlecht") + eng);
            foreach (var (zutat, menge, zahl) in bank.Zutaten)
            {
                var da = b.ImLager(zutat);
                Setzen(zahl, Zahlenformat.Ganz(da));
                // Rot nur, wo jemand darauf wartet; sonst fehlt sie leise (sonst färbt eine Zutat das halbe Fenster)
                Art(zahl, (da >= menge ? "WerkbankZahl" : besetzt ? "WerkbankZahlVoll" : "WerkbankZahlLeise") + eng);
            }
            var haupt = b.Produkt == bank.Ware;
            if (haupt != bank.Hauptware)
            {
                bank.Hauptware = haupt;
                bank.Stern.GetChild<Control>(0).QueueRedraw();
            }
            var sternHinweis = haupt ? "Hauptware: Daran arbeitet, wem nichts zugeteilt ist. Klick: alle daran." : "Zur Hauptware machen. Dann arbeiten alle daran.";
            if (bank.Stern.TooltipText != sternHinweis) bank.Stern.TooltipText = sternHinweis;
            if (bank.Schloss is { } schloss) SchlossZeigen(schloss, bank.Ware, b.HaeltZurueck(bank.Ware));
            var hinweis = _gewaehlt.Count > 0 ? $"Gewählte an {bank.Ware} setzen." : "";
            if (bank.Knopf.TooltipText != hinweis) bank.Knopf.TooltipText = hinweis;
            if (_gewaehlt.Count > 0) bank.Knopf.RemoveMeta(Mauszeiger.NurLesen);
            else bank.Knopf.SetMeta(Mauszeiger.NurLesen, true);
            foreach (var (nummer, figur, rahmen) in bank.Figuren)
            {
                // Laune, Tempo und „Fällt aus“ ändern sich, ohne dass neu gebaut wird
                if (arbeiter.FirstOrDefault(a => a.Nummer == nummer) is { } z && Zuordnung.FigurHinweis(z) is var text && figur.TooltipText != text) figur.TooltipText = text;
                if (figur.ButtonPressed == _gewaehlt.Contains(nummer)) continue;
                figur.SetPressedNoSignal(!figur.ButtonPressed);
                rahmen.QueueRedraw();
            }
        }
    }
}

/// <summary>Eine Zeile mit Tooltip, der erst beim Zeigen gebaut wird.</summary>
public partial class TippReihe : HBoxContainer
{
    public Func<string>? Tipp { get; init; }

    public TippReihe() => TooltipText = " ";

    public override string _GetTooltip(Vector2 atPosition) => Tipp?.Invoke() ?? "";
}
