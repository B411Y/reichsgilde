using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// ENTWURF, noch nicht im Spiel verdrahtet: die Produktion im Stil von Markt und Lager. Links die herstellbaren Waren, rechts die gewählte Ware
/// mit Zutaten, Stück in Arbeit und den Arbeitern. Kann nur, was die heutige Tafel kann: Arbeiter zuteilen, Hauptware setzen.
/// </summary>
public partial class ProduktionTischAnzeige : TischFenster
{
    private sealed record Zeile(TischZeile Knopf, Warenbild Bild, Control Stern, Label Leute, ProgressBar Balken, Control Siegel);

    private readonly Dictionary<string, Zeile> _zeilen = new();
    private readonly HashSet<string> _zugeklappt = new();
    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private bool _gebaut, _eng;
    private float _hoehe;
    private string? _ware, _stand;
    private double _seit;

    private Label _ort = null!;
    private Control _warnung = null!;
    private Label _warnText = null!;
    private Control? _liste;
    private PergamentBlatt? _blatt;
    private Control _detail = null!;

    public Func<IReadOnlyCollection<int>>? Auswahl { get; set; }

    protected override string Schluessel => "Produktion";
    protected override bool Gebaut => _gebaut;

    public void Verbinden(Simulation simulation, Konto spieler) => (_simulation, _spieler) = (simulation, spieler);

    public void Oeffnen(Betrieb betrieb, string? ware = null)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        _betrieb = betrieb;
        _ware = ware;
        Bauen(w);
        Show();
        Anpassen();
        Aktualisieren();
    }

    private static string Name(Werkstattwesen s, ArbeiterZeile z) => z.Name.Length > 0 ? z.Name : $"{z.Arbeitskraft} {z.Nummer}";

    /// <summary>Stück im Jahr mit der heutigen Zuteilung, ohne Stillstand gerechnet.</summary>
    private static double JeJahr(Stadtwirtschaft w, Betrieb b, string ware)
    {
        var jetzt = w.Uhr.VergangeneMinuten;
        var anteil = b.Arbeiter.Where(a => b.WareVon(a) == ware && !a.FaelltAus(jetzt))
            .Sum(a => w.Daten.Arbeitskraefte[a.Arbeitskraft].TempoAm(b.Ort) * b.TempoFaktor(a)) * b.TempoBonus;
        var faktor = b.LeistungProMinute > 0 ? Kalkulation.Leistung(w, b) / b.LeistungProMinute : 0;
        return anteil * faktor * b.Arbeitsminuten / b.MinutenJeStueck(ware);
    }

    /// <summary>Warum die Arbeit an dieser Ware steht oder stehen wird; null: sie läuft.</summary>
    private static string? Hindernis(Stadtwirtschaft w, Betrieb b, string ware)
    {
        if (b.ImLager(ware) >= b.LagerKapazitaetJeWare) return "Lager voll";
        foreach (var (zutat, menge) in w.Daten.Waren[ware].Zutaten)
            if (b.ImLager(zutat) < menge) return $"Es fehlt {zutat}";
        return null;
    }

    private static int Leute(Betrieb b, string ware) => b.Arbeiter.Count(a => b.WareVon(a) == ware);

    private void Bauen(Stadtwirtschaft w)
    {
        UiHilfe.KinderEntfernen(Rahmen);
        _zeilen.Clear();
        _gebaut = true;
        _hoehe = 0;
        _liste = null;
        _blatt = null;
        var b = _betrieb!;
        var waren = b.IstWerkstatt ? b.Artdaten.Produkte.ToList() : new List<string>();
        var spalte = new VBoxContainer();
        Rahmen.AddChild(spalte);
        spalte.AddChild(Kopfzeile(w, waren));
        var leib = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(leib);
        if (waren.Count > 0)
        {
            leib.AddChild(ListeBauen(w, b, waren));
            if (_ware is null || !waren.Contains(_ware)) _ware = waren.Contains(b.Produkt) ? b.Produkt : waren[0];
        }
        var mulde = Tisch.Mulde();
        mulde.ThemeTypeVariation = "TischMuldeHandel";
        mulde.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        mulde.SizeFlagsVertical = SizeFlags.ExpandFill;
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        mulde.AddChild(rolle);
        _detail = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ThemeTypeVariation = "TischWarenText" };
        rolle.AddChild(_detail);
        leib.AddChild(mulde);
        _stand = null;
    }

    private Control Kopfzeile(Stadtwirtschaft w, List<string> waren)
    {
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        kopf.AddChild(new Label { Text = "Produktion", ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        _ort = new Label { ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        kopf.AddChild(_ort);
        var warnung = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, ThemeTypeVariation = "TischWarnReihe", Visible = false };
        _warnung = warnung;
        warnung.AddChild(Tisch.Siegel());
        _warnText = new Label { ThemeTypeVariation = "TischUhr" };
        warnung.AddChild(_warnText);
        kopf.AddChild(warnung);
        KopfKnoepfe(kopf, "Was diese Werkstatt herstellt und wer woran arbeitet. ★: Daran arbeitet, wem nichts zugeteilt ist.", "produktion");
        return kopf;
    }

    private Control ListeBauen(Stadtwirtschaft w, Betrieb b, List<string> waren)
    {
        var liste = TischListe.Neu();
        _blatt = liste.Blatt;
        _liste = liste.Blatt;
        liste.Kopf.AddChild(new Control { CustomMinimumSize = new Vector2(FensterStil.Mass("klein", "Warenbild") + Mass("zeile_rand"), 0) });
        liste.Kopf.AddChild(new Label { Text = "Ware", ThemeTypeVariation = "TischSpalte", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        liste.Kopf.AddChild(new Label { Text = "Leute", ThemeTypeVariation = "TischSpalte", HorizontalAlignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(Mass("spalte_lager"), 0) });
        liste.Kopf.AddChild(new Label { Text = "Stück", ThemeTypeVariation = "TischSpalte", HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(Mass("balken_breite"), 0) });
        liste.Kopf.AddChild(new Control { CustomMinimumSize = new Vector2(Mass("spalte_siegel") + Mass("rollbalken") + 8, 0) });
        var gruppe = TischListe.Gruppe(liste, "Herstellbar", _zugeklappt);
        foreach (var ware in waren) gruppe.AddChild(WarenZeile(w, b, ware));
        TischListe.Abschliessen(liste);
        return liste.Blatt;
    }

    private TischZeile WarenZeile(Stadtwirtschaft w, Betrieb b, string ware)
    {
        var knopf = new TischZeile { Tipp = () => InnenTafel.WarenTipp(w, b, ware), CustomMinimumSize = new Vector2(0, Mass("zeile")), ThemeTypeVariation = "TischZeile" };
        knopf.AddToGroup("rg_pfeiltasten");
        knopf.Pressed += () => Waehlen(ware);
        knopf.FocusEntered += () => Waehlen(ware);
        var reihe = knopf.Inhalt();
        var bild = new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddChild(bild);
        reihe.AddChild(new Label { Text = ware, ThemeTypeVariation = "TischName", VerticalAlignment = VerticalAlignment.Center });
        var stern = new Control { CustomMinimumSize = new Vector2(Mass("stern"), Mass("stern")), SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ShrinkBegin | SizeFlags.Expand, MouseFilter = MouseFilterEnum.Ignore };
        stern.Draw += () => SternZeichnen(stern);
        reihe.AddChild(stern);
        var leute = new Label { ThemeTypeVariation = "TischZahl", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(Mass("spalte_lager"), 0) };
        reihe.AddChild(leute);
        var balken = new ProgressBar { ThemeTypeVariation = "TischBalken", ShowPercentage = false, MaxValue = 1, Step = 0.001, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(Mass("balken_breite"), Mass("balken")), MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddChild(balken);
        var platz = new CenterContainer { CustomMinimumSize = new Vector2(Mass("spalte_siegel"), 0), MouseFilter = MouseFilterEnum.Ignore };
        var siegel = Tisch.Siegel();
        siegel.MouseFilter = MouseFilterEnum.Ignore;
        platz.AddChild(siegel);
        reihe.AddChild(platz);
        _zeilen[ware] = new Zeile(knopf, bild, stern, leute, balken, siegel);
        return knopf;
    }

    private static void SternZeichnen(Control feld)
    {
        var mitte = feld.Size / 2;
        var r = Math.Min(mitte.X, mitte.Y);
        var punkte = new Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var winkel = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            punkte[i] = mitte + new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * (i % 2 == 0 ? r : r * 0.45f);
        }
        feld.DrawColoredPolygon(punkte, FensterStil.Farbe("stern", "TischFenster"));
    }

    private void Waehlen(string ware)
    {
        if (_ware == ware) return;
        _ware = ware;
        Aktualisieren();
    }

    private void Befehlen(Befehl befehl) => UiHilfe.Befehlen(_simulation, _spieler, befehl, this, _ => Aktualisieren());

    /// <summary>Rechte Seite neu: nur, wenn sich Ware, Zuteilung, Bestand, Hindernis oder Fortschritt geändert haben.</summary>
    private void DetailBauen(Stadtwirtschaft w, Betrieb b, List<ArbeiterZeile> arbeiter, List<int> gewaehlt)
    {
        UiHilfe.KinderEntfernen(_detail);
        var s = w.Werkstaetten;
        var ware = b.IstWerkstatt ? _ware : null;
        if (ware is null)
        {
            _detail.AddChild(new Label { Text = "Hier wird nichts hergestellt.", ThemeTypeVariation = "TischDunkelName" });
            ArbeiterBauen(w, b, arbeiter, gewaehlt, null);
            return;
        }
        var daten = w.Daten.Waren[ware];
        var stufe = Warenwertigkeit.Stufe(w.Daten, ware);

        var oben = new HBoxContainer();
        _detail.AddChild(oben);
        var bild = new Warenbild(ware, stufe, gross: true) { Tipp = () => InnenTafel.WarenTipp(w, b, ware) };
        bild.Seite = Mass(_eng ? "bild_eng" : "bild_mit_karren");
        oben.AddChild(bild);
        var text = new VBoxContainer { ThemeTypeVariation = "TischWarenText", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        oben.AddChild(text);
        text.AddChild(new Label { Text = ware, ThemeTypeVariation = _eng ? "TischDunkelNameKlein" : "TischDunkelName" });
        var zahlen = new HFlowContainer();
        text.AddChild(zahlen);
        var zeit = Tisch.Plakette("Zeit", $"{Zahlenformat.Ganz(b.MinutenJeStueck(ware))} Min.");
        zeit.TooltipText = "Arbeitsminuten für ein Stück.";
        zahlen.AddChild(zeit);
        var jahr = JeJahr(w, b, ware);
        var menge = Tisch.Plakette("Im Jahr", jahr > 0 ? $"≈ {Zahlenformat.Ganz(jahr)}" : "0");
        menge.TooltipText = "Stück mit der heutigen Zuteilung, ohne Stillstand gerechnet.";
        zahlen.AddChild(menge);
        var gewinn = Kalkulation.GewinnJeStueck(w, b, ware).Gewinn;
        var verdienst = Tisch.Plakette("Gewinn", (gewinn >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(gewinn)));
        verdienst.TooltipText = InnenTafel.WarenTipp(w, b, ware);
        zahlen.AddChild(verdienst);
        var haupt = b.Produkt == ware;
        var stern = Tisch.NurTastenfokus(Tisch.Knopf(haupt ? "Ist Hauptware" : "Zur Hauptware", haupt: !haupt));
        stern.Disabled = haupt;
        stern.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        stern.TooltipText = haupt ? $"{ware} ist die Hauptware: Daran arbeitet, wem nichts zugeteilt ist." : "Daran arbeitet dann, wem nichts zugeteilt ist.";
        stern.Pressed += () => Befehlen(new ProduktWaehlen(b.Name, ware));
        text.AddChild(stern);

        if (daten.Zutaten.Count > 0)
        {
            var zutaten = new HBoxContainer();
            _detail.AddChild(zutaten);
            foreach (var (zutat, stueck) in daten.Zutaten)
            {
                zutaten.AddChild(new Warenbild(zutat, Warenwertigkeit.Stufe(w.Daten, zutat), gross: false));
                zutaten.AddChild(new Label
                {
                    Text = $"{Zahlenformat.Ganz(stueck)} · {Zahlenformat.Ganz(b.ImLager(zutat))} da   ",
                    ThemeTypeVariation = b.ImLager(zutat) < stueck ? "TischDunkelLageSchlecht" : "TischDunkelText", VerticalAlignment = VerticalAlignment.Center,
                });
            }
        }

        var arbeit = s.WarenInArbeit(b).FirstOrDefault(x => x.Ware == ware);
        var grund = Hindernis(w, b, ware) ?? (Leute(b, ware) == 0 ? "Niemand arbeitet daran" : null);
        var stand = new HBoxContainer();
        _detail.AddChild(stand);
        var balken = new ProgressBar { ThemeTypeVariation = grund is null ? "TischBalken" : "TischBalkenVoll", ShowPercentage = false, MaxValue = 1, Step = 0.001, Value = arbeit?.Fortschritt ?? 0, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, Mass("balken")) };
        stand.AddChild(balken);
        stand.AddChild(new Label { Text = grund ?? $"{Zahlenformat.Ganz((arbeit?.Fortschritt ?? 0) * 100)} %", ThemeTypeVariation = grund is null ? "TischDunkelText" : "TischDunkelLageSchlecht" });
        ArbeiterBauen(w, b, arbeiter, gewaehlt, ware);
    }

    private void ArbeiterBauen(Stadtwirtschaft w, Betrieb b, List<ArbeiterZeile> arbeiter, List<int> gewaehlt, string? ware)
    {
        _detail.AddChild(new HSeparator());
        if (arbeiter.Count == 0)
        {
            _detail.AddChild(new Label { Text = "Niemand arbeitet hier.", ThemeTypeVariation = "TischDunkelLageSchlecht" });
            return;
        }
        var reihe = new HFlowContainer();
        _detail.AddChild(reihe);
        foreach (var z in arbeiter)
        {
            var daran = ware is not null && z.Ware == ware;
            var kachel = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: daran));
            kachel.CustomMinimumSize = new Vector2(Mass("arbeiter_breite"), Mass("arbeiter_hoehe"));
            var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            kachel.AddChild(inhalt);
            if (ware is not null && z.Ware.Length > 0 && w.Daten.Waren.ContainsKey(z.Ware))
                inhalt.AddChild(new Warenbild(z.Ware, Warenwertigkeit.Stufe(w.Daten, z.Ware), gross: false) { MouseFilter = MouseFilterEnum.Ignore });
            inhalt.AddChild(new Label { Text = (gewaehlt.Contains(z.Nummer) ? "» " : "") + Name(w.Werkstaetten, z).Split(' ')[0], ThemeTypeVariation = "TischDunkelText", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(Mass("arbeiter_name"), 0), VerticalAlignment = VerticalAlignment.Center });
            kachel.TooltipText = $"{Name(w.Werkstaetten, z)}, {z.Arbeitskraft}\nArbeitet an: {(ware is null ? "–" : z.Ware)}{(z.Zugeteilt ? "" : " (Hauptware)")}\n"
                                 + $"Laune {Zahlenformat.Ganz(z.Laune)} · Tempo {Zahlenformat.Ganz(z.TempoFaktor * 100)} %"
                                 + (ware is null ? "" : daran ? "\nKlick: zurück an die Hauptware." : $"\nKlick: an {ware} setzen.");
            if (ware is not null) kachel.Pressed += () => Befehlen(new ArbeiterZuteilen(b.Name, z.Nummer, daran ? null : ware));
            reihe.AddChild(kachel);
        }
        if (ware is not null && gewaehlt.Count > 0)
        {
            var alle = Tisch.NurTastenfokus(Tisch.Knopf($"Gewählte zuteilen ({gewaehlt.Count})", haupt: true));
            alle.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            alle.Pressed += () => { foreach (var nr in gewaehlt) Befehlen(new ArbeiterZuteilen(b.Name, nr, ware)); };
            _detail.AddChild(alle);
        }
    }

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        if (eng == _eng && Mathf.IsEqualApprox(hoehe, _hoehe)) return;
        _eng = eng;
        _hoehe = hoehe;
        _warnText.Visible = !schmal;
        if (_liste is not null)
        {
            _liste.CustomMinimumSize = new Vector2(Mass(eng ? "liste_eng" : "liste"), 0);
            _blatt!.SeitenAbstand(FensterStil.Mass("abstand_seite" + (eng ? "_eng" : ""), "TischBlatt"));
            foreach (var z in _zeilen.Values)
            {
                z.Knopf.CustomMinimumSize = new Vector2(0, Mass(eng ? "zeile_eng" : "zeile"));
                z.Bild.Seite = FensterStil.Mass(eng ? "klein_eng" : "klein", "Warenbild");
                z.Balken.CustomMinimumSize = new Vector2(Mass(eng ? "balken_breite_eng" : "balken_breite"), Mass("balken"));
            }
        }
        _stand = null;
        Aktualisieren();
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        _seit += delta;
        if (_seit >= 0.25) Aktualisieren();
    }

    private void Aktualisieren()
    {
        _seit = 0;
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _betrieb is not { } b) return;
        NadelNachziehen();
        if (_ort.Text != b.Name) _ort.Text = b.Name;
        var arbeiter = w.Werkstaetten.Arbeiterliste(b).ToList();
        var gewaehlt = (Auswahl?.Invoke() ?? Array.Empty<int>()).OrderBy(x => x).ToList();
        string? warnung = arbeiter.Count == 0 ? "Niemand arbeitet" : null;
        foreach (var (name, z) in _zeilen)
        {
            var leute = Leute(b, name);
            var hindernis = leute > 0 ? Hindernis(w, b, name) : null;
            warnung ??= hindernis;
            var arbeit = w.Werkstaetten.WarenInArbeit(b).FirstOrDefault(x => x.Ware == name);
            var zahl = Zahlenformat.Ganz(leute);
            if (z.Leute.Text != zahl) z.Leute.Text = zahl;
            z.Balken.Value = arbeit?.Fortschritt ?? 0;
            z.Balken.ThemeTypeVariation = hindernis is null ? "TischBalken" : "TischBalkenVoll";
            z.Siegel.Visible = hindernis is not null;
            z.Stern.Modulate = b.Produkt == name ? Colors.White : Colors.Transparent;
            z.Knopf.ThemeTypeVariation = name == _ware ? "TischZeileWahl" : "TischZeile";
        }
        _warnung.Visible = warnung is not null;
        _warnung.TooltipText = warnung ?? "";
        if (_warnText.Text != (warnung ?? "")) _warnText.Text = warnung ?? "";

        var fortschritt = _ware is null ? 0 : w.Werkstaetten.WarenInArbeit(b).FirstOrDefault(x => x.Ware == _ware)?.Fortschritt ?? 0;
        var stand = $"{_ware}|{b.Produkt}|{_eng}|{Math.Round(fortschritt * 100)}|{string.Join(",", gewaehlt)}|"
                    + string.Join(";", arbeiter.Select(z => $"{z.Nummer}:{z.Ware}:{z.Zugeteilt}")) + "|" + string.Join(";", b.Lager.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key}:{x.Value}"));
        if (stand == _stand) return;
        _stand = stand;
        DetailBauen(w, b, arbeiter, gewaehlt);
    }
}
