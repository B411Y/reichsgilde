using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Familientafel: Oberhaupt, Ehepartner, Kinder und Ahnen, die Erbfolge mit Testament –
/// und für ein lediges Oberhaupt die Brautschau mit Geschenken und Heirat.
///
/// Wie alle Bedienfelder ändert sie nichts selbst, sondern schickt Befehle an die Stadtwirtschaft.
/// </summary>
public partial class FamilienAnzeige : PanelContainer
{
    // Farben, Schriften, Abstände und Maße der Tafel stehen im Thema der Fenster (fenster_thema.tres, Typen „Tafel…“ und FensterMasse „familie_…“)
    private static int Breite => FensterStil.Mass("familie_breite");

    private Simulation? _simulation;
    private Konto? _spieler;
    private VBoxContainer _inhalt = null!;
    /// <summary>
    /// Nur der Betrag wird gemerkt – das Zahlenfeld entsteht bei jedem Aufbau neu.
    /// Früher wurde EIN Feld umgehängt. War der Spieler verheiratet, blieb es in einer alten Zeile stecken,
    /// wurde mit ihr gelöscht, und nach dem Tod des Ehepartners griff die Brautschau ins Leere (Absturz).
    /// </summary>
    private double _geschenkBetrag = 200;
    private Label _meldung = null!;

    // ── Reiter: Familie (das bisherige Buch) · Stammbaum · Chronik (PR Stammbaum) ──
    public enum Reiter { Familie, Stammbaum, Chronik }
    private Reiter _reiter = Reiter.Familie;

    /// <summary>Der gezeigte Reiter (das 3D-Familienbuch blättert um, wenn er wechselt – Hauptszene.Buecher.cs).</summary>
    public Reiter ReiterJetzt => _reiter;
    private Konto? _ansicht; // das Haus, dessen Stammbaum und Chronik gezeigt werden (null: das eigene)
    private readonly List<Button> _reiterKnoepfe = new();
    private HBoxContainer _haeuser = null!;
    private StammbaumAnzeige _stammbaum = null!;
    private VBoxContainer _chronik = null!;
    private int _chronikSeite = 1;
    private const int ChronikProSeite = 25;

    /// <summary>Ergebnis eines Befehls – für das Protokoll.</summary>
    public event Action<string>? Gemeldet;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(FensterStil.Mass("familie_fenster_breite"), 0); // vorher 900 samt 2 px Rand des dunklen Kastens je Seite: innen 896
        var rand = new MarginContainer { ThemeTypeVariation = "TafelRandWeit" };
        AddChild(rand);
        var spalte = new VBoxContainer { ThemeTypeVariation = "TafelSpalte" };
        rand.AddChild(spalte);

        var reiter = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng", Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(reiter);
        var gruppe = new ButtonGroup();
        foreach (var r in Enum.GetValues<Reiter>())
        {
            var ziel = r;
            var knopf = new Button
            {
                ThemeTypeVariation = "TafelKnopfGross", Text = r.ToString(), ToggleMode = true, ButtonGroup = gruppe, FocusMode = FocusModeEnum.None, ButtonPressed = r == _reiter,
                CustomMinimumSize = new Vector2(FensterStil.Mass("familie_reiter_breite"), FensterStil.Mass("familie_reiter_hoehe")),
                TooltipText = r switch
                {
                    Reiter.Familie => "Euer Haus: Oberhaupt, Ehe, Kinder, Gesundheit und Brautschau.",
                    Reiter.Stammbaum => "Der Stammbaum eines Hauses – auch der Häuser der anderen.",
                    _ => "Die Hauschronik: Geburten, Hochzeiten, Todesfälle, Erbfolgen, Ämter.",
                },
            };
            knopf.Pressed += () => ReiterWaehlen(ziel);
            reiter.AddChild(knopf);
            _reiterKnoepfe.Add(knopf);
        }
        _haeuser = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng", Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(_haeuser);

        _inhalt = new VBoxContainer { ThemeTypeVariation = "TafelSeite" };
        spalte.AddChild(_inhalt);
        _stammbaum = new StammbaumAnzeige();
        spalte.AddChild(_stammbaum);
        _chronik = new VBoxContainer { ThemeTypeVariation = "TafelSeite" };
        _chronik.CustomMinimumSize = new Vector2(0, FensterStil.Mass("familie_hoehe")); // gleiche Höhe wie der Stammbaum, damit das Fenster beim Reiterwechsel nicht springt
        spalte.AddChild(_chronik);

        _meldung = FensterStil.Text(spalte, "", "TafelLeise", umbruchBreite: Breite - 50);
        var schliessen = Hauptmenue.Knopf(spalte, "Schließen", Hide);
        schliessen.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Rollbereich.Einhuellen(this);
        Fensterrahmen.Anmelden(this, "Familie", festhaltbar: true, titel: "Familie");
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        _simulation = simulation;
        _spieler = spieler;
        _ansicht = null;
        if (_simulation?.Wirtschaft is { } w) _stammbaum.Verbinden(w, spieler);
    }

    /// <summary>Öffnet das Familienbuch auf diesem Reiter (Startoption <c>--stammbaum=</c>), optional für ein anderes Haus.</summary>
    public void Oeffnen(Reiter reiter, Konto? haus = null)
    {
        _ansicht = haus;
        _reiter = reiter;
        Oeffnen();
    }

    private void ReiterWaehlen(Reiter r)
    {
        _reiter = r;
        _chronikSeite = 1;
        Aufbauen();
    }

    /// <summary>Das Haus, das Stammbaum und Chronik zeigen.</summary>
    private Konto Ansicht => _ansicht ?? _spieler!;

    private void HaeuserAufbauen(Stadtwirtschaft w)
    {
        UiHilfe.KinderEntfernen(_haeuser);
        _haeuser.Visible = _reiter != Reiter.Familie;
        if (!_haeuser.Visible) return;
        var buch = w.Familien;
        foreach (var konto in w.Konten.Where(k => buch.Von(k) is not null))
        {
            var familie = buch.Von(konto)!;
            var knopf = new Button
            {
                ToggleMode = true, ButtonPressed = konto == Ansicht, FocusMode = FocusModeEnum.None,
                TooltipText = $"Haus {familie.Nachname}{(konto.IstErloschen ? " (erloschen)" : "")} ansehen",
            };
            var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReiheNah", MouseFilter = MouseFilterEnum.Ignore };
            var wappen = WappenBild.Neu(konto.Wappen, 20);
            wappen.MouseFilter = MouseFilterEnum.Ignore;
            zeile.AddChild(wappen);
            var name = FensterStil.Text(zeile, familie.Nachname + (konto == _spieler ? " (Ihr)" : ""), konto.IstErloschen ? "TafelLeise" : "TafelText");
            name.MouseFilter = MouseFilterEnum.Ignore;
            knopf.AddChild(zeile);
            knopf.CustomMinimumSize = new Vector2(zeile.GetCombinedMinimumSize().X + FensterStil.Mass("familie_haus_zuschlag"), FensterStil.Mass("familie_haus_hoehe"));
            var ziel = konto;
            knopf.Pressed += () => { _ansicht = ziel; _chronikSeite = 1; Aufbauen(); };
            _haeuser.AddChild(knopf);
        }
    }

    /// <summary>Die Hauschronik: die Einträge des Kerns mit Jahr, Art und Porträt, 25 auf einer Seite, die neuesten zuerst.</summary>
    private void ChronikAufbauen(Stadtwirtschaft w)
    {
        UiHilfe.KinderEntfernen(_chronik);
        var buch = w.Familien;
        if (buch.Von(Ansicht) is not { } f) { Text(_chronik, "Dieses Haus hat keine Familie.", "TafelLeiseGross"); return; }
        FensterStil.Text(_chronik, $"Chronik des Hauses {f.Nachname}", "TafelTitelGross", zentriert: true);
        var eintraege = buch.Chronik(f, _spieler!);
        FensterStil.Text(_chronik, $"{eintraege.Count} Einträge – nur das Wichtigste, für immer: Geburten, Todesfälle, Erbfolgen, Hochzeiten, Ämter und Stand, Geheimnisse, Brände und Entscheidungen mit Folgen.", "TafelLeise", zentriert: true, umbruchBreite: Breite - 60);
        var zeigen = Math.Min(eintraege.Count, _chronikSeite * ChronikProSeite);
        var jahrDavor = int.MinValue;
        for (var i = 0; i < zeigen; i++)
        {
            var e = eintraege[i];
            if (e.Jahr != jahrDavor)
            {
                jahrDavor = e.Jahr;
                _chronik.AddChild(new HSeparator());
                Text(_chronik, $"Anno {e.Jahr}", "TafelAkzentGross");
            }
            var zeile = new HBoxContainer { ThemeTypeVariation = "TafelKopfReihe" };
            _chronik.AddChild(zeile);
            if (e.Person is int nr && buch.PersonNummer(nr) is { } person)
            {
                var bild = PortraetAnzeige.Neu(44, lebendig: false);
                bild.Zeigen(buch, person);
                bild.TooltipText = person.Name;
                zeile.AddChild(bild);
            }
            else zeile.AddChild(new Control { CustomMinimumSize = new Vector2(FensterStil.Mass("familie_chronik_bild"), FensterStil.Mass("familie_chronik_bild")) });
            var art = FensterStil.Text(zeile, ChronikName(e.Art), ChronikTyp(e.Art));
            art.CustomMinimumSize = new Vector2(FensterStil.Mass("familie_chronik_art"), 0);
            art.VerticalAlignment = VerticalAlignment.Center;
            var text = FensterStil.Text(zeile, e.Text, "TafelText", umbruchBreite: Breite - 220);
            text.VerticalAlignment = VerticalAlignment.Center;
        }
        if (zeigen < eintraege.Count)
        {
            var mehr = new Button { Text = $"Ältere Einträge ({eintraege.Count - zeigen})", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            mehr.Pressed += () => { _chronikSeite++; Aufbauen(); };
            _chronik.AddChild(mehr);
        }
    }

    private static string ChronikName(Chronikart a) => a switch
    {
        Chronikart.Gruendung => "Gründung", Chronikart.Geburt => "Geburt", Chronikart.Heirat => "Hochzeit", Chronikart.Tod => "Tod",
        Chronikart.Erbe => "Erbfolge", Chronikart.Amt => "Amt, Stand", Chronikart.Geheimnis => "Geheimnis", Chronikart.Entscheidung => "Entscheidung", Chronikart.Brand => "Brand", _ => "Ereignis",
    };

    /// <summary>Die Beschriftung der Art eines Eintrags: ihre Farbe steht im Thema (Typ „TafelChronik…“).</summary>
    private static string ChronikTyp(Chronikart a) => a switch
    {
        Chronikart.Geburt => "TafelGut", Chronikart.Tod => "TafelLeise", Chronikart.Erbe or Chronikart.Gruendung => "TafelAkzent", Chronikart.Heirat => "TafelWarnung",
        Chronikart.Geheimnis => "TafelWarnung", Chronikart.Amt => "TafelChronikAmt", Chronikart.Entscheidung => "TafelChronikEntscheidung",
        Chronikart.Brand => "TafelAkzent", _ => "TafelLeise",
    };

    public void Oeffnen()
    {
        _meldung.Text = "";
        if (_simulation?.Wirtschaft is { } w0 && (_ansicht is null || w0.Familien.Von(_ansicht) is null)) _ansicht = null;
        Aufbauen();
        Show();
    }

    private void Befehlen(Befehl befehl)
    {
        UiHilfe.Befehlen(_simulation, _spieler, befehl, this, ergebnis =>
        {
            _meldung.Text = UiHilfe.MeldungText(ergebnis);
            _meldung.ThemeTypeVariation = ergebnis.Erfolg ? "TafelGut" : "TafelWarnung";
            Gemeldet?.Invoke(_meldung.Text);
            Aufbauen();
        });
    }

    private Label Text(Container eltern, string text, string typ, bool umbrechen = false)
    {
        var label = FensterStil.Text(eltern, text, typ, umbrechen ? Breite - 50 : 0);
        if (label.TooltipText == "") label.TooltipText = Erklaerung(text);
        return label;
    }

    /// <summary>Kurze Erklärung zu einer Zeile der Familientafel, nach ihrem Anfang gewählt (Tooltip).</summary>
    private static string Erklaerung(string t) =>
        t.StartsWith("Chance auf ein Kind") ? "Die Chance hängt von Alter und Gesundheit der Eltern ab; am Jahresende wird gewürfelt."
        : t.StartsWith("Haushalt und Unterhalt") ? "Kosten für Familie, Gesinde und Haushalt; sie werden am Jahresende abgerechnet."
        : t.StartsWith("Kinder") ? "Die Kinder des Hauses: Alter, Ausbildung und Stärken; eines wird Erbe."
        : t.StartsWith("Ahnen") ? "Frühere Oberhäupter des Hauses."
        : t.StartsWith("Familienchronik") || t.StartsWith("• ") ? "Was in der Familie geschah, nach Jahren geordnet."
        : t.StartsWith("Gesundheit") ? "Krankheiten im Haus; in Pestjahren droht der Tod. Hausapotheke und Kräuterschnaps helfen."
        : t.StartsWith("Hausapotheke") ? "Vorrat an Heilmitteln im Haus; jede Behandlung verbraucht einen."
        : t.StartsWith("Alle im Haus sind gesund") ? "Niemand ist krank."
        : t.StartsWith("Üben") ? "Üben bringt einem Familienmitglied Sterne in einem Talent, kostet aber Aktionspunkte."
        : t.StartsWith("Lehrschrift") ? "Eine Lehrschrift aus der Stadt bringt einen halben Stern im Talent."
        : t.StartsWith("· wirkt bis") ? "Wirkt bis zum angegebenen Jahresende."
        : t.StartsWith("Geschenk je Klick") ? "Betrag, den ein Geschenk an Kandidat oder Familie kostet."
        : t.StartsWith("Brautschau") ? "Heiratskandidaten der Stadt: Werbung kostet Geld und Aktionspunkte, Zuneigung wächst mit Geschenken."
        : t.StartsWith("Talente") ? "Talente beeinflussen Führung, Handel, Handwerk und mehr."
        : t.StartsWith("Ledig") ? "Ohne Ehepartner gibt es keine Kinder; die Brautschau unten hilft."
        : t.Contains(" Jahre") && t.Contains(" – ") ? "Name, Volk, Alter und Verfassung der Person."
        : "";

    /// <summary>Baut den Inhalt neu auf – beim Öffnen, nach jedem Befehl und zum Jahreswechsel.</summary>
    public void Aufbauen()
    {
        if (_simulation?.Wirtschaft is not { } w || _spieler is null) return;
        var buch = w.Familien;
        for (var i = 0; i < _reiterKnoepfe.Count; i++) _reiterKnoepfe[i].SetPressedNoSignal(i == (int)_reiter);
        _inhalt.Visible = _reiter == Reiter.Familie;
        _stammbaum.Visible = _reiter == Reiter.Stammbaum;
        _chronik.Visible = _reiter == Reiter.Chronik;
        HaeuserAufbauen(w);
        if (_reiter == Reiter.Stammbaum) { _stammbaum.Aufbauen(Ansicht); return; }
        if (_reiter == Reiter.Chronik) { ChronikAufbauen(w); return; }
        UiHilfe.KinderEntfernen(_inhalt);
        if (buch.Von(_spieler) is not { } f)
        {
            Text(_inhalt, "Euer Haus hat keine Familie (Spielstand von vor der Dynastie).", "TafelLeiseGross");
            return;
        }
        var waehrung = w.Daten.Allgemein.Waehrung;
        var jahr = buch.Jahr;
        var o = f.Oberhaupt;

        FensterStil.Text(_inhalt, $"Haus {f.Nachname}", "TafelTitelHaupt", zentriert: true);
        FensterStil.Text(_inhalt, $"{f.Volk.Mehrzahl()}{(w.Glaube.IstAktiv ? $" · {o.Glaube.Name()}" : "")} · {w.StandVon(_spieler).Name} · im Jahr {jahr}", "TafelLeise", zentriert: true);
        if (_spieler.IstErloschen)
            FensterStil.Text(_inhalt, "Das Haus ist erloschen.", "TafelWarnungName", zentriert: true);

        // ── Familienbild: Oberhaupt und Ehepartner als Porträt (PR #211) ──
        if (!_spieler.IstErloschen)
        {
            var bilder = new HBoxContainer { ThemeTypeVariation = "TafelReiheBild", Alignment = BoxContainer.AlignmentMode.Center };
            _inhalt.AddChild(bilder);
            bilder.AddChild(PortraetSpalte(buch, o, PortraetAnzeige.Mittel, o.OberhauptTitel));
            if (f.Ehepartner is { } partner)
                bilder.AddChild(PortraetSpalte(buch, partner, PortraetAnzeige.Mittel, partner.Ehepartnertitel));
        }

        // ── Oberhaupt und Ehe ──
        Text(_inhalt, $"{o.OberhauptTitel}: {o.Name}, {o.Volk.Einzahl()}, {o.Alter(jahr)} Jahre – {buch.Verfassung(o)}" +
                      (o.Krankheit is { } krank ? $" · krank ({krank.Name})" : ""), "TafelTextGruppe");
        if (buch.HatTalente)
        {
            var talente = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng" };
            _inhalt.AddChild(talente);
            var talenteKopf = Text(talente, "Talente:", "TafelAkzent");
            talenteKopf.TooltipText = Talentwirkung(w, buch);
            talenteKopf.MouseFilter = MouseFilterEnum.Stop;
            // Jedes Talent ein eigenes Feld mit eigenem Tooltip: Satz, Wirkung je Stern und jetzt (aus dem Kern gelesen).
            foreach (var t in TalentTexte.Alle)
            {
                var feld = Text(talente, $"{t.Kurz()} {TalentTexte.Sterne(o.Talent(t))}" + (t == TalentTexte.Alle[^1] ? "" : " ·"), "TafelAkzent");
                feld.TooltipText = TalentTipp.Text(w, o, t);
                feld.MouseFilter = MouseFilterEnum.Stop;
            }
            if (w.HatAktionspunkte && !_spieler!.IstErloschen)
            {
                UebenZeile(w, buch);
                LesenZeile(w);
                HeiligenduftZeile(w);
            }
        }
        if (w.Glaube.IstAktiv && w.HatAktionspunkte && !_spieler!.IstErloschen)
            GlaubeZeile(w, o);
        if (f.Ehepartner is { } e)
        {
            Text(_inhalt, $"{e.Ehepartnertitel}: {e.NameMitHerkunft}, {e.Volk.Einzahl()}, {e.Alter(jahr)} Jahre – {buch.Verfassung(e)}" +
                          (w.Glaube.IstAktiv && e.Herkunftsglaube != e.Glaube ? $" · übergetreten (früher {e.Herkunftsglaube.Name()})" : ""), "TafelTextGross");
            if (w.Diebe.IstGeisel(e))
                Text(_inhalt, $"{e.Vorname} ist als Geisel verschleppt – Lösegeld im Hinterzimmer.", "TafelWarnung");
            if (buch.HatTalente)
                Text(_inhalt, $"Talente: {TalentText(e)} – zählen erst, wenn {(e.Geschlecht == Geschlecht.Frau ? "sie" : "er")} das Haus führt; die Kinder erben davon.", "TafelLeise", umbrechen: true);
            var chance = buch.Geburtschance(f);
            Text(_inhalt, chance > 0 ? $"Chance auf ein Kind in diesem Jahr: {Zahlenformat.Ganz(chance * 100)} %"
                : "In diesem Alter sind keine Kinder mehr zu erwarten.", "TafelLeise");
        }
        else
            Text(_inhalt, f.Ahnen.Count > 0 || f.Mitglieder.Any(p => !p.Lebt && p != o) ? "Ledig oder verwitwet – unten in der Brautschau findet sich eine Partie." : "Noch ledig – unten in der Brautschau findet sich eine Partie.", "TafelLeise");
        var ausbildung = buch.Ausbildungskosten(f);
        Text(_inhalt, $"Haushalt und Unterhalt: {Zahlenformat.Ganz(buch.Haushaltskosten(f))} {waehrung} im Jahr" +
                      (ausbildung > 0 ? $" · Ausbildung: {Zahlenformat.Ganz(ausbildung)} {waehrung}" : ""), "TafelLeise");
        GesundheitAbschnitt(w, f, waehrung);

        // ── Kinder ──
        var kinder = f.Kinder.ToList();
        if (kinder.Count > 0)
        {
            _inhalt.AddChild(new HSeparator());
            Text(_inhalt, "Kinder", "TafelTextGruppe");
            var raster = new GridContainer { Columns = buch.HatTalente ? 7 : 5, ThemeTypeVariation = "TafelRasterKinder" };
            _inhalt.AddChild(raster);
            foreach (var k in kinder)
            {
                var istErbe = f.Testament == k;
                var farbe = !k.Lebt ? "TafelLeise" : istErbe ? "TafelAkzent" : (string?)null;
                PortraetZelle(raster, buch, k, PortraetAnzeige.Klein);
                Text(raster, $"{k.Vorname} ({k.SohnOderTochter})", farbe ?? "TafelText");
                Text(raster, k.Lebt ? $"{k.Alter(jahr)} Jahre" : $"† {k.Todesjahr} mit {k.Alter(jahr)}", farbe ?? "TafelText");
                Text(raster, !k.Lebt ? (k.Todesursache == "in die Fremde verschleppt" ? "verschleppt" : "")
                    : w.Diebe.IstGeisel(k) ? "Geisel!" : buch.IstVolljaehrig(k) ? "volljährig" : $"mündig mit {buch.VolkDaten(k.Volk).Volljaehrig}", k.Lebt && w.Diebe.IstGeisel(k) ? "TafelWarnung" : farbe ?? "TafelLeise");
                if (buch.HatTalente)
                {
                    var staerken = Text(raster, k.Lebt ? StaerkenText(k) : "", farbe ?? "TafelLeise");
                    staerken.TooltipText = k.Lebt ? TalentText(k) : "";
                    staerken.MouseFilter = MouseFilterEnum.Stop;
                    AusbildungZelle(raster, w, buch, k, farbe);
                }
                if (k.Lebt && !istErbe && !_spieler.IstErloschen)
                {
                    var knopf = new Button { Text = "Als Erben einsetzen", FocusMode = FocusModeEnum.None };
                    knopf.Pressed += () => Befehlen(new ErbenBestimmen(k.Nummer));
                    raster.AddChild(knopf);
                }
                else
                    Text(raster, istErbe ? "Erbe laut Testament" : "", "TafelAkzent");
            }
        }

        // ── Erbfolge ──
        if (!_spieler.IstErloschen)
        {
            var erbe = buch.Erbe(f);
            Text(_inhalt, erbe is null
                    ? $"Stürbe {o.Vorname} heute, erlösche das Haus – es gibt keinen volljährigen Erben{(buch.Daten.Witwenrecht ? " und keinen Ehepartner" : "")}!"
                    : erbe == f.Ehepartner ? $"Stürbe {o.Vorname} heute, führte {erbe.Vorname} das Haus nach dem Witwenrecht weiter."
                    : $"Stürbe {o.Vorname} heute, erbte {erbe.Vorname}.", erbe is null ? "TafelWarnung" : "TafelLeise", umbrechen: true);
        }
        if (f.Ahnen.Count > 0)
            Text(_inhalt, "Ahnen: " + string.Join(" → ", f.Ahnen.Select(a => $"{a.Vorname} († {a.Todesjahr}, {a.Alter(jahr)} J.)")), "TafelLeise", umbrechen: true);

        if (f.Ehepartner is null && !_spieler.IstErloschen)
            BrautschauAufbauen(w, buch, f);

        // ── Chronik ──
        var chronik = buch.DiesesJahr.Concat(buch.LetztesJahr).Where(x => x.Konto == _spieler).Select(x => x.Text).ToList();
        if (chronik.Count > 0)
        {
            _inhalt.AddChild(new HSeparator());
            Text(_inhalt, "Familienchronik", "TafelTextGruppe");
            foreach (var eintrag in chronik.Take(6))
                Text(_inhalt, "• " + eintrag, "TafelText", umbrechen: true);
        }
    }

    /// <summary>Ein Porträt mit Name und Titel darunter (Familienbild).</summary>
    private static Control PortraetSpalte(Familienbuch buch, Person p, int groesse, string titel)
    {
        var spalte = new VBoxContainer { ThemeTypeVariation = "TafelSpalteEng" };
        var bild = PortraetAnzeige.Neu(groesse);
        bild.Zeigen(buch, p);
        bild.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        spalte.AddChild(bild);
        var name = FensterStil.Text(spalte, p.Vorname, "TafelAkzent", zentriert: true);
        name.CustomMinimumSize = new Vector2(groesse, 0);
        FensterStil.Text(spalte, titel, "TafelLeise", zentriert: true);
        return spalte;
    }

    /// <summary>Eine Tabellenzelle mit kleinem Porträt; für Verstorbene bleibt sie leer (gleich breit, damit die Spalten stehen).</summary>
    private static void PortraetZelle(Container raster, Familienbuch buch, Person p, int groesse)
    {
        if (!p.Lebt)
        {
            raster.AddChild(new Control { CustomMinimumSize = new Vector2(groesse, groesse) });
            return;
        }
        var bild = PortraetAnzeige.Neu(groesse);
        bild.Zeigen(buch, p);
        raster.AddChild(bild);
    }

    /// <summary>Hausapotheke und alle Kranken im Haus – mit Medicus und Kräuterschnaps.</summary>
    private void GesundheitAbschnitt(Stadtwirtschaft w, Familie f, string waehrung)
    {
        var g = w.Gesundheit;
        if (!g.IstAktiv || _spieler!.IstErloschen) return;
        _inhalt.AddChild(new HSeparator());
        Text(_inhalt, g.IstPestjahr ? "Gesundheit – die Pest ist in der Stadt!" : "Gesundheit", g.IstPestjahr ? "TafelWarnungGruppe" : "TafelTextGruppe");

        var schnaps = g.Daten.Schnaps;
        var apotheke = new HBoxContainer { ThemeTypeVariation = "TafelReihe" };
        _inhalt.AddChild(apotheke);
        Text(apotheke, $"Hausapotheke: {g.Apotheke(_spieler)} × {schnaps}", "TafelText");
        foreach (var stueck in new[] { 1, 3 })
        {
            var anzahl = stueck;
            var kaufen = new Button { Text = $"{anzahl} kaufen ({Zahlenformat.Ganz(g.SchnapsPreis * anzahl)} {waehrung})", FocusMode = FocusModeEnum.None };
            kaufen.TooltipText = $"{schnaps} vom Markt: heilt leichte Krankheiten (Husten, Angst im Dunkeln, Lachanfälle) und senkt bei der Pest das Sterberisiko.";
            kaufen.Pressed += () => Befehlen(new SchnapsKaufen(anzahl));
            apotheke.AddChild(kaufen);
        }

        var kranke = f.Lebende.Where(p => p.Krankheit is not null).ToList();
        if (kranke.Count == 0)
        {
            Text(_inhalt, "Alle im Haus sind gesund.", "TafelLeise");
            return;
        }
        foreach (var p in kranke)
        {
            var k = p.Krankheit!;
            var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReihe" };
            _inhalt.AddChild(zeile);
            var risiko = g.Sterberisiko(k);
            var bis = k.Bis <= w.Familien.Jahr ? "bis Jahresende" : $"bis Ende {k.Bis}";
            Text(zeile, $"{p.Vorname}: {k.Beschreibung} – {bis}{(risiko > 0 ? $" · {Zahlenformat.Ganz(risiko * 100)} % tödlich" : "")}", risiko > 0 ? "TafelWarnung" : "TafelText");

            var person = p.Nummer;
            if (k.NurGegengift)
            {
                // Gift: Weder Medicus noch Kräuterschnaps helfen – nur Gegengift.
                var preis = g.GegengiftPreis(_spieler!);
                var gegengift = new Button
                {
                    Text = $"{g.Daten.Gegengift} ({(preis > 0 ? $"{Zahlenformat.Ganz(preis)} {waehrung}" : "aus dem Lager")})",
                    FocusMode = FocusModeEnum.None, Disabled = _spieler!.Vermoegen < preis,
                    TooltipText = "Heilt die Vergiftung sofort. Medicus und Kräuterschnaps helfen gegen Gift nicht.",
                };
                gegengift.Pressed += () => Befehlen(new GegengiftGeben(person));
                zeile.AddChild(gegengift);
                continue;
            }
            var medicus = new Button { Text = $"Medicus ({Zahlenformat.Ganz(g.MedicusKosten(k))} {waehrung})", FocusMode = FocusModeEnum.None };
            medicus.Disabled = k.IstPest && k.Medicus;
            medicus.TooltipText = medicus.Disabled ? "Der Medicus pflegt schon." :
                k.IstPest ? "Halbiert das Sterberisiko an der Pest." : "Heilt die Krankheit sofort." + MedicusVerhindert(w, p);
            medicus.Pressed += () => Befehlen(new MedicusRufen(person));
            zeile.AddChild(medicus);

            var geben = new Button { Text = schnaps, FocusMode = FocusModeEnum.None };
            string? gesperrt = g.Apotheke(_spieler) <= 0 ? "Die Hausapotheke ist leer."
                : k.IstPest ? (k.Schnaps ? "Hat schon Kräuterschnaps bekommen." : null)
                : !k.Schnapsheilbar ? $"Gegen {k.Name} hilft nur der Medicus." : null;
            geben.Disabled = gesperrt is not null;
            geben.TooltipText = gesperrt ?? (k.IstPest ? "Senkt das Sterberisiko an der Pest etwas." : "Heilt die Krankheit sofort.");
            geben.Pressed += () => Befehlen(new SchnapsGeben(person));
            zeile.AddChild(geben);
        }
    }

    /// <summary>
    /// Beim Knochenbruch: Heilt ihn der Medicus, bleibt kein Lahm zurück – mit der persönlichen Chance aus dem Kern (Stark halbiert sie;
    /// wer schon lahm ist, bekommt keinen Hinweis).
    /// </summary>
    private static string MedicusVerhindert(Stadtwirtschaft w, Person p)
    {
        if (p.Krankheit?.Name != Familienbuch.BruchKrankheit) return "";
        var teile = w.Familien.AnlassRisiken(p, Familienbuch.AnlassBruchVerheilt).Where(r => r.Chance > 0)
            .Select(r => $"„{r.Zug.Name}“ (sonst {Zahlenformat.Knapp(r.Chance * 100)} % Gefahr)").ToList();
        return teile.Count == 0 ? "" : $" Verhindert {string.Join(", ", teile)}.";
    }

    /// <summary>Je Talent ein Knopf „üben" – ½ Stern für Aktionspunkte, einmal je Talent und Jahr.</summary>
    private void UebenZeile(Stadtwirtschaft w, Familienbuch buch)
    {
        var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng" };
        _inhalt.AddChild(zeile);
        var schritt = TalentTexte.Sterne(w.Daten.Aktionspunkte?.TrainingSchritt ?? 0.5);
        Text(zeile, $"Üben (+{schritt} Stern):", "TafelLeise");
        foreach (var t in TalentTexte.Alle)
        {
            var talent = t;
            var knopf = new Button { ThemeTypeVariation = "TafelKnopf", Text = t.Kurz(), FocusMode = FocusModeEnum.None };
            if (buch.TrainingVerboten(_spieler!, t) is { } grund)
            {
                knopf.Disabled = true;
                knopf.TooltipText = grund;
            }
            else
                knopf.TooltipText = $"{t.Name()} üben: +{schritt} Stern (einmal im Jahr je Talent). Je höher das Talent, desto mehr Aktionspunkte kostet es.";
            knopf.Pressed += () => Befehlen(new TalentTrainieren(talent));
            UiHilfe.ApKosten(knopf, w, _spieler!, new TalentTrainieren(t));
            zeile.AddChild(knopf);
        }
    }

    /// <summary>Je Talent ein Knopf „Lehrschrift lesen" – ½ Stern bis 3 Sterne, einmal im Jahr (aus dem Lager oder vom Markt).</summary>
    private void LesenZeile(Stadtwirtschaft w)
    {
        var kw = w.Kirchenwesen;
        if (!kw.IstAktiv) return;
        var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng" };
        _inhalt.AddChild(zeile);
        var preis = kw.Schriftpreis(_spieler!, kw.Daten.Lehrschrift);
        var herkunft = preis > 0 ? $"{Zahlenformat.Ganz(preis)} {w.Daten.Allgemein.Waehrung} am Markt" : "aus dem Lager";
        Text(zeile, $"Lehrschrift ({herkunft}):", "TafelLeise");
        foreach (var t in TalentTexte.Alle)
        {
            var talent = t;
            var knopf = new Button { ThemeTypeVariation = "TafelKnopf", Text = t.Kurz(), FocusMode = FocusModeEnum.None };
            if (kw.LesenVerboten(_spieler!, t) is { } grund)
            {
                knopf.Disabled = true;
                knopf.TooltipText = grund;
            }
            else
                knopf.TooltipText = $"Eine Lehrschrift über {t.Name()} lesen: +½ Stern, aber nur bis {TalentTexte.Sterne(kw.Daten.LehrschriftBis)} Sterne. Einmal im Jahr.";
            knopf.Pressed += () => Befehlen(new LehrschriftLesen(talent));
            UiHilfe.ApKosten(knopf, w, _spieler!, new LehrschriftLesen(t));
            zeile.AddChild(knopf);
        }
    }

    /// <summary>Heiligenduft in der Kirche stiften – mehr Ansehen bis Ende des nächsten Jahres.</summary>
    private void HeiligenduftZeile(Stadtwirtschaft w)
    {
        var duft = w.Duft;
        if (!duft.IstAktiv) return;
        var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng" };
        _inhalt.AddChild(zeile);
        var d = duft.Daten.Heiligenduft;
        var preis = duft.Preis(_spieler!, d.Ware);
        Text(zeile, $"{d.Ware} ({(preis > 0 ? $"{Zahlenformat.Ganz(preis)} {w.Daten.Allgemein.Waehrung} am Markt" : "aus dem Lager")}):", "TafelLeise");
        var knopf = new Button { ThemeTypeVariation = "TafelKnopf", Text = "in der Kirche stiften", FocusMode = FocusModeEnum.None };
        var grund = duft.HeiligenduftVerboten(_spieler!);
        knopf.Disabled = grund is not null;
        knopf.TooltipText = grund ?? $"+{Zahlenformat.Ganz(d.Ansehen)} Ansehen bis Ende des nächsten Jahres (Wahl, Brautschau, Kirche).";
        knopf.Pressed += () => Befehlen(new HeiligenduftStiften());
        UiHilfe.ApKosten(knopf, w, _spieler!, new HeiligenduftStiften());
        zeile.AddChild(knopf);
        if (duft.HeiligBis(_spieler!) is int bis)
            Text(zeile, $"· wirkt bis Ende {bis} (+{Zahlenformat.Ganz(d.Ansehen)} Ansehen)", "TafelAkzent");
    }

    /// <summary>Glaube des Hauses: Konfession wechseln (Heiden: Taufe), Glaubenszins und Ansehen nach dem Wechsel.</summary>
    private void GlaubeZeile(Stadtwirtschaft w, Person o)
    {
        var gw = w.Glaube;
        var d = gw.Daten;
        var zeile = new HBoxContainer { ThemeTypeVariation = "TafelReiheEng" };
        _inhalt.AddChild(zeile);
        var info = Text(zeile, $"Glaube: {o.Glaube.Name()}   ⓘ", "TafelAkzent");
        info.MouseFilter = MouseFilterEnum.Stop;
        info.TooltipText = $"Im Rat: Ratsherren gleichen Glaubens +{Zahlenformat.Ganz(d.Gunst.Gleich)} Punkte, andere Konfession {Zahlenformat.Ganz(d.Gunst.Anders)}, " +
                           $"Heiden {Zahlenformat.Ganz(d.Gunst.Heide)}. Ein übergetretener Ehepartner: {Zahlenformat.Ganz(d.Gunst.Mischehe)} bei den Ratsherren seines alten Glaubens.\n" +
                           $"Stadtglaube: {KonfessionTexte.StadtglaubeText(gw.Stadtglaube)}" +
                           (gw.Stadtglaube is null ? "." : $" – Andersgläubige zahlen {Zahlenformat.Ganz(d.Stadtglaube.Abgabe)} {w.Daten.Allgemein.Waehrung} Glaubenszins im Jahr.");
        foreach (var ziel in KonfessionTexte.Kirchliche.Where(k => k != o.Glaube))
        {
            var konfession = ziel;
            var knopf = new Button { ThemeTypeVariation = "TafelKnopf", Text = o.Glaube.IstKirchlich() ? $"{ziel.Name()} werden" : $"{ziel.Name()} taufen lassen", FocusMode = FocusModeEnum.None };
            var grund = gw.KonvertierenVerboten(_spieler!, ziel);
            knopf.Disabled = grund is not null;
            knopf.TooltipText = grund ?? $"Das ganze Haus wechselt zum {ziel.Glaube()}: {Zahlenformat.Ganz(d.Konvertieren.Gebuehr)} {w.Daten.Allgemein.Waehrung}, " +
                                         $"−{Zahlenformat.Ganz(d.Konvertieren.Ansehen)} Ansehen bis Ende des nächsten Jahres.";
            knopf.Pressed += () => Befehlen(new Konvertieren(konfession));
            UiHilfe.ApKosten(knopf, w, _spieler!, new Konvertieren(ziel));
            zeile.AddChild(knopf);
        }
        if (gw.KonvertiertBis(_spieler!) is int bis)
            Text(zeile, $"· Wendehals bis Ende {bis} (−{Zahlenformat.Ganz(d.Konvertieren.Ansehen)} Ansehen)", "TafelWarnung");
        if (gw.IstAndersglaeubig(_spieler!))
            Text(zeile, $"· Glaubenszins {Zahlenformat.Ganz(d.Stadtglaube.Abgabe)} {w.Daten.Allgemein.Waehrung} im Jahr", "TafelWarnung");
    }

    /// <summary>„Verhandeln 2 · Handwerk 1½ · Nacht ½ · Kampf 1½ · Rhetorik 2"</summary>
    private static string TalentText(Person p) =>
        string.Join(" · ", TalentTexte.Alle.Select(t => $"{t.Kurz()} {TalentTexte.Sterne(p.Talent(t))}"));

    /// <summary>Die zwei besten Talente – für enge Spalten.</summary>
    private static string StaerkenText(Person p) =>
        string.Join(", ", p.Staerken.Take(2).Select(x => $"{x.Talent.Kurz()} {TalentTexte.Sterne(x.Wert)}"));

    private static string Talentwirkung(Stadtwirtschaft w, Familienbuch buch)
    {
        var m = buch.TalentDaten.Wirkung;
        string P(double x) => Zahlenformat.Kommazahl(x * 100);
        return "Es zählen die Talente des Oberhaupts – je Stern:\n" +
               $"• Verhandeln: +{P(m.Verhandeln)} % Erlös auf dem Markt\n" +
               $"• Handwerkskunst: +{P(m.Handwerk)} % Leistung aller Arbeitskräfte\n" +
               $"• Bei Nacht und Nebel: +{P(m.NachtErfolg)} Prozentpunkte Erfolg im Hinterzimmer, −{P(m.NachtZeugen)} % Zeugen\n" +
               $"• Kampf: +{P(m.KampfUeberfall)} Prozentpunkte Stärke angeheuerter Wegelagerer, +{P(m.KampfSchutz)} Prozentpunkte Schutz der eigenen Karren\n" +
               $"• Rhetorik: +{Zahlenformat.Kommazahl(m.RhetorikRat)} Punkte bei Ratswahlen, {Zahlenformat.Kommazahl(m.RhetorikGericht)} Punkt Plädoyer vor Gericht, +{P(m.RhetorikWerben)} % Wirkung der Brautgeschenke\n" +
               $"Höchstens {Zahlenformat.Kommazahl(buch.TalentDaten.Hoechstwert)} Sterne. Kinder erben die Hälfte vom Mittel der Eltern, den Rest vom Volk – und lernen in der Ausbildung dazu.";
    }

    /// <summary>
    /// Ausbildung eines Kindes: Auswahl für Unmündige, Abschluss für Volljährige.
    /// Die Liste zeigt alle Wege; verschlossene (Stand) sind ausgegraut.
    /// </summary>
    private void AusbildungZelle(GridContainer raster, Stadtwirtschaft w, Familienbuch buch, Person k, string? farbe)
    {
        if (!k.Lebt || buch.IstVolljaehrig(k) || _spieler!.IstErloschen)
        {
            Text(raster, k.Lebt && k.Abschluss is { } abschluss ? abschluss : "", farbe ?? "TafelLeise");
            return;
        }
        var waehrung = w.Daten.Allgemein.Waehrung;
        var auswahl = new OptionButton { FocusMode = FocusModeEnum.None };
        auswahl.AddItem("keine Ausbildung", 0);
        var wege = buch.TalentDaten.Ausbildungen.ToList();
        for (var i = 0; i < wege.Count; i++)
        {
            var (name, a) = wege[i];
            auswahl.AddItem($"{name} ({Zahlenformat.Ganz(a.Kosten)} {waehrung}/Jahr)", i + 1);
            var index = auswahl.ItemCount - 1;
            var zuwachs = string.Join(", ", a.Talente.Select(x => $"{x.Key.Kurz()} +{Zahlenformat.Kommazahl(x.Value * buch.Ausbildungsfaktor(k.Volk))}"));
            auswahl.SetItemTooltip(index, $"{a.Beschreibung}\nJe Jahr: {zuwachs}");
            if (buch.AusbildungVerboten(_spieler!, name) is { } grund)
            {
                auswahl.SetItemDisabled(index, true);
                auswahl.SetItemTooltip(index, grund);
            }
            if (k.Ausbildung == name) auswahl.Select(index);
        }
        if (k.Ausbildung is null) auswahl.Select(0);
        var ab = buch.AusbildungAb(k.Volk);
        auswahl.TooltipText = k.Alter(buch.Jahr) < ab ? $"Die Ausbildung beginnt mit {ab} Jahren – vorher kostet sie nichts." : "Läuft bis zur Volljährigkeit.";
        auswahl.ItemSelected += index =>
        {
            var id = auswahl.GetItemId((int)index);
            Befehlen(new AusbildungWaehlen(k.Nummer, id == 0 ? null : wege[id - 1].Key));
        };
        raster.AddChild(auswahl);
    }

    private void BrautschauAufbauen(Stadtwirtschaft w, Familienbuch buch, Familie f)
    {
        var waehrung = w.Daten.Allgemein.Waehrung;
        var d = buch.Daten;
        _inhalt.AddChild(new HSeparator());
        Text(_inhalt, "Brautschau", "TafelTextGruppe");

        var geschenkZeile = new HBoxContainer();
        _inhalt.AddChild(geschenkZeile);
        Text(geschenkZeile, "Geschenk je Klick:", "TafelText");
        var geschenk = new Zahlfeld { MinValue = 10, MaxValue = 5000, Step = 10, Value = _geschenkBetrag, Suffix = waehrung, CustomMinimumSize = new Vector2(FensterStil.Mass("familie_geschenk"), 0) };
        geschenkZeile.AddChild(geschenk);
        var jeZuneigung = buch.GuldenJeZuneigung(_spieler!);
        string Hinweis() => $"   (+{Zahlenformat.Ganz(_geschenkBetrag / jeZuneigung)} Zuneigung, höchstens {Zahlenformat.Ganz(d.ZuneigungJeJahr)} im Jahr)";
        var betragHinweis = Text(geschenkZeile, Hinweis(), "TafelLeise");
        geschenk.ValueChanged += wert => { _geschenkBetrag = wert; betragHinweis.Text = Hinweis(); };

        var mitTalenten = buch.HatTalente;
        var raster = new GridContainer { Columns = mitTalenten ? 9 : 8, ThemeTypeVariation = "TafelRasterBrautschau" };
        _inhalt.AddChild(raster);
        foreach (var kopf in mitTalenten
                     ? new[] { "", "Name", "Volk, Alter", "Stand", "Stärken", "Kinder ≈", "Hochzeit", "Bereit", "" }
                     : new[] { "", "Name", "Volk, Alter", "Stand", "Kinder ≈", "Hochzeit", "Bereit", "" })
            Text(raster, kopf, "TafelLeise").TooltipText = kopf switch
            {
                "Name" => "Heiratskandidat oder -kandidatin der Stadt.",
                "Volk, Alter" => "Volk und Alter; nicht jede Verbindung ist erlaubt oder erwünscht.",
                "Stand" => "Stand der Familie des Kandidaten; je höher, desto mehr Mitgift und Ansehen.",
                "Stärken" => "Talente, die ein Ehepartner in das Haus einbringt.",
                "Kinder ≈" => "Erwartete Zahl der Kinder aus dieser Verbindung.",
                "Hochzeit" => "Kosten von Brautwerbung und Hochzeit.",
                "Bereit" => "Ob die Person nach eurer Werbung zur Heirat bereit ist.",
                _ => "",
            };

        var passende = buch.Kandidaten.Where(k => k.Person.Geschlecht != f.Oberhaupt.Geschlecht)
            .OrderByDescending(k => buch.Zuneigung(_spieler!, k)).ThenBy(k => k.Stand).ThenBy(k => k.Person.Alter(buch.Jahr)).ToList();
        foreach (var k in passende)
        {
            var p = k.Person;
            var verboten = buch.WerbenVerboten(_spieler!, k);
            var bereit = buch.Bereitschaft(_spieler!, k);
            var schwelle = buch.Heiratsschwelle(k);
            var farbe = verboten is not null ? "TafelLeise" : bereit >= schwelle ? "TafelGut" : (string?)null;
            var rivalen = buch.Mitbewerber(_spieler!, k).Select(x => x.Inhaber).ToList();
            PortraetZelle(raster, buch, p, PortraetAnzeige.Klein);
            var name = Text(raster, p.Name + (rivalen.Count > 0 ? " ⚔" : ""), farbe ?? "TafelText");
            if (rivalen.Count > 0) { name.TooltipText = $"Auch {string.Join(", ", rivalen)} wirbt um {p.Vorname}."; name.MouseFilter = MouseFilterEnum.Stop; }
            var neuahtnisch = buch.HeiratMachtNeuahtnisch(f, p);
            var folge = neuahtnisch ? $"Folge der Hochzeit: Die Altahtnen nehmen keine Menschen auf – Paar und Kinder werden neuahtnisch." : "";
            var volkszeile = Text(raster, $"{p.Volk.Einzahl()}, {p.Alter(buch.Jahr)}" + (w.Glaube.IstAktiv ? $", {p.Glaube.Kurzname()}" : ""), farbe ?? "TafelText");
            if (neuahtnisch) { volkszeile.TooltipText = folge; volkszeile.MouseFilter = MouseFilterEnum.Stop; }
            Text(raster, w.Daten.Staende[k.Stand].Name, farbe ?? "TafelText");
            if (mitTalenten)
            {
                var staerken = Text(raster, StaerkenText(p), farbe ?? "TafelLeise");
                staerken.TooltipText = TalentText(p);
                staerken.MouseFilter = MouseFilterEnum.Stop;
            }
            Text(raster, Zahlenformat.Kommazahl(buch.ErwarteteKinder(f, p)), farbe ?? "TafelText");
            Text(raster, $"{Zahlenformat.Ganz(buch.Hochzeitskosten(k))}", farbe ?? "TafelText");
            // Abrunden: 29,6 darf nicht als „30 / 30" erscheinen, solange die Heirat noch nicht geht.
            Text(raster, $"{Math.Floor(bereit + 1e-9)} / {Zahlenformat.Ganz(schwelle)}", farbe ?? "TafelText");

            var knoepfe = new HBoxContainer { ThemeTypeVariation = "TafelReiheKnapp" };
            raster.AddChild(knoepfe);
            if (verboten is not null)
            {
                var hinweis = Text(knoepfe, neuahtnisch && verboten.Contains("neuahtnisch") ? "Kirche im Weg" : "nicht standesgemäß", "TafelLeise");
                hinweis.TooltipText = verboten;
                hinweis.MouseFilter = MouseFilterEnum.Stop;
                continue;
            }
            if (bereit >= schwelle)
            {
                var heiraten = new Button { Text = "Heiraten", FocusMode = FocusModeEnum.None, TooltipText = folge };
                heiraten.Pressed += () => Befehlen(new Heiraten(p.Nummer));
                UiHilfe.ApKosten(heiraten, w, _spieler!, new Heiraten(0));
                knoepfe.AddChild(heiraten);
            }
            else
            {
                var werben = new Button { Text = "Werben", FocusMode = FocusModeEnum.None, Disabled = buch.ZuneigungRest(_spieler!, k) <= 0.001 };
                werben.TooltipText = werben.Disabled ? $"{p.Vorname} braucht Zeit – im nächsten Jahr geht es weiter." : "";
                werben.Pressed += () => Befehlen(new Werben(p.Nummer, _geschenkBetrag));
                UiHilfe.ApKosten(werben, w, _spieler!, new Werben(0, 0));
                knoepfe.AddChild(werben);
                if (w.Duft.IstAktiv)
                {
                    var duft = w.Duft;
                    var moschus = new Button { Text = "Moschus", FocusMode = FocusModeEnum.None };
                    var grund = duft.MoschusVerboten(_spieler!, p.Nummer);
                    var preis = duft.Preis(_spieler!, duft.Daten.Moschus.Ware);
                    moschus.Disabled = grund is not null;
                    moschus.TooltipText = grund ?? $"{duft.Daten.Moschus.Ware} schenken ({(preis > 0 ? $"{Zahlenformat.Ganz(preis)} {w.Daten.Allgemein.Waehrung} am Markt" : "aus dem Lager")}): " +
                                                   $"+{Zahlenformat.Ganz(duft.Daten.Moschus.Zuneigung)} Zuneigung – zusätzlich zu den Geschenken des Jahres. Einmal im Jahr.";
                    moschus.Pressed += () => Befehlen(new MoschusSchenken(p.Nummer));
                    UiHilfe.ApKosten(moschus, w, _spieler!, new MoschusSchenken(0));
                    knoepfe.AddChild(moschus);
                }
            }
        }
        Text(_inhalt, $"„Bereit“ = Zuneigung + Ansehen eures Hauses ({Zahlenformat.Kommazahl(w.Rat.Ansehen(_spieler!))}, aus Stand und Vermögen). " +
                      $"Ab der Schwelle willigt die Person ein. Die Zuneigung verblasst um {Zahlenformat.Ganz(d.ZuneigungVerfall * 100)} % im Jahr, " +
                      $"und jedes Jahr heiraten manche anderweitig. Ehen zwischen Völkern sind erlaubt, bringen aber weniger Kinder; " +
                      "die Kinder gehören immer dem Volk eures Hauses an. ⚔ = ein anderes Haus wirbt mit." +
                      (w.Glaube.IstAktiv ? " Wer anderen Glaubens ist, tritt bei der Hochzeit zu eurem über – die Ratsherren seines alten Glaubens sehen das ungern. " +
                                          "Heiratet ein Mensch in ein altahtnisches Haus, werden Haus, Ehepartner und Kinder neuahtnisch." : ""), "TafelLeise", umbrechen: true);
    }
}
