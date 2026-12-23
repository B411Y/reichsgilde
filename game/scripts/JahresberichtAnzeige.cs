using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Der Jahresbericht in der Mitte des Bildschirms – nach jeder Jahresabrechnung und am Ende der Partie.
///
/// Zeigt: die Jahresrechnung des Spielers (Posten für Posten), sein Vermögen und etwaige Schulden,
/// den Fortschritt zum nächsten Stand und die Rangliste aller Häuser.
/// Reine Anzeige: Alle Zahlen stammen aus dem Simulationskern.
/// </summary>
public partial class JahresberichtAnzeige : PanelContainer
{
    private static readonly Color Grau = new(0.72f, 0.72f, 0.72f);
    private static readonly Color Gruen = new(0.55f, 0.85f, 0.5f);
    private static readonly Color Rot = new(0.95f, 0.45f, 0.4f);
    private static readonly Color Gold = new(0.95f, 0.82f, 0.45f);

    private VBoxContainer _inhalt = null!;
    private Button _weiter = null!;

    /// <summary>Der Spieler hat den Bericht geschlossen.</summary>
    public event Action? Geschlossen;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(560, 0);
        // Deckender Hintergrund: Das Standard-Panel ist halb durchsichtig, dann schimmern die Stadt
        // und ihre Beschriftungen durch den Bericht.
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.12f, 0.11f, 0.10f, 1f),
            BorderColor = Gold * new Color(1, 1, 1, 0.8f),
            BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ShadowColor = new Color(0, 0, 0, 0.5f), ShadowSize = 12,
        });
        var rand = new MarginContainer();
        foreach (var seite in new[] { "left", "right", "top", "bottom" })
            rand.AddThemeConstantOverride($"margin_{seite}", 24);
        AddChild(rand);

        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 10);
        rand.AddChild(spalte);

        _inhalt = new VBoxContainer();
        _inhalt.AddThemeConstantOverride("separation", 8);
        spalte.AddChild(_inhalt);

        _weiter = new Button { Text = "Weiter", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(160, 0), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        _weiter.Pressed += () => { Hide(); Geschlossen?.Invoke(); };
        spalte.AddChild(_weiter);
        Rollbereich.Einhuellen(this);
        FensterStil.Bekleiden(this);
        Hide();
    }

    /// <summary>Baut den Bericht für das abgeschlossene Jahr auf und zeigt ihn.</summary>
    /// <param name="endgrund">Gesetzt, wenn die Partie vorbei ist – dann wird es der Abschlussbericht.</param>
    public void Zeigen(Simulation simulation, Konto spieler, string? endgrund = null)
    {
        if (simulation.Wirtschaft is not { } w) return;
        UiHilfe.KinderEntfernen(_inhalt);
        _geheimnisTexte.Clear();
        foreach (var m in w.Meldungsverlauf)
            if (m.GeheimnisArt is { } geheimnisArt) _geheimnisTexte[m.Text] = geheimnisArt;
        var waehrung = w.Daten.Allgemein.Waehrung;
        var bilanz = spieler.Vorjahr;

        // ── Überschrift ──
        var titel = endgrund is null
            ? bilanz is null ? "Jahresrechnung" : $"Jahresrechnung {bilanz.Jahr}"
            : spieler.IstBankrott ? "Bankrott – die Partie ist verloren"
            : spieler.IstErloschen ? "Das Haus ist erloschen – die Partie ist verloren"
            : "Die Partie ist zu Ende";
        Text(titel, 24, endgrund is not null && !spieler.IstAktiv ? Rot : Gold, zentriert: true);
        if (endgrund is not null)
            Text(endgrund, 15, Grau, zentriert: true);
        Text($"{spieler.Inhaber} · {w.StandVon(spieler).Name}", 16, null, zentriert: true);
        if (simulation.MitEntwicklerhilfe)
            Text("Diese Partie lief mit Entwicklerhilfe: Werte wurden von Hand gesetzt.", 13, Grau, zentriert: true);

        // ── Jahresrechnung ──
        if (bilanz is not null)
        {
            _inhalt.AddChild(new HSeparator());
            var raster = Raster(2);
            Zeile(raster, "Umsatz", Zahlenformat.Ganz(bilanz.Umsatz));
            Zeile(raster, "− Zutaten", Zahlenformat.Ganz(bilanz.Zutaten));
            Zeile(raster, "− Löhne", Zahlenformat.Ganz(bilanz.Personal));
            if (bilanz.Handgeld > 0) Zeile(raster, "− Handgeld", Zahlenformat.Ganz(bilanz.Handgeld)); // für neu eingestellte Anfänger (Datenversion 73)
            Zeile(raster, "− Unterhalt und Pacht", Zahlenformat.Ganz(bilanz.Fixkosten));
            Zeile(raster, "− Steuern", Zahlenformat.Ganz(bilanz.Steuer));
            if (bilanz.Feuersteuer > 0) Zeile(raster, "   davon Feuersteuer", Zahlenformat.Ganz(bilanz.Feuersteuer), Grau, 13); // schon in den Steuern (Datenversion 96)
            if (bilanz.Transport > 0) Zeile(raster, "− Eskorten", Zahlenformat.Ganz(bilanz.Transport));
            if (bilanz.Schaden > 0) Zeile(raster, "− Schäden", Zahlenformat.Ganz(bilanz.Schaden));
            Zeile(raster, "= Gewinn", $"{Zahlenformat.MitVorzeichen(bilanz.Gewinn)} {waehrung}", bilanz.Gewinn >= 0 ? Gruen : Rot, 17);

            var nebenbei = new List<string>();
            if (bilanz.Investitionen > 0) nebenbei.Add($"Anschaffungen {Zahlenformat.Ganz(bilanz.Investitionen)}");
            if (bilanz.Verkaeufe > 0) nebenbei.Add($"Verkäufe +{Zahlenformat.Ganz(bilanz.Verkaeufe)}");
            if (bilanz.Standesgebuehren > 0) nebenbei.Add($"Standesgebühren {Zahlenformat.Ganz(bilanz.Standesgebuehren)}");
            if (bilanz.Amtseinkommen > 0) nebenbei.Add($"Amtseinkommen +{Zahlenformat.Ganz(bilanz.Amtseinkommen)}");
            if (bilanz.Domkollekte > 0) nebenbei.Add($"Domkollekte +{Zahlenformat.Ganz(bilanz.Domkollekte)}"); // als Domprediger, steuerfrei
            if (bilanz.Geschenke > 0) nebenbei.Add($"Geschenke an Ratsherren {Zahlenformat.Ganz(bilanz.Geschenke)}");
            if (bilanz.Familie > 0) nebenbei.Add($"Haushalt, Brautwerbung und Hochzeit {Zahlenformat.Ganz(bilanz.Familie)}");
            if (Math.Abs(bilanz.Gaunerei) > 0.5)
                nebenbei.Add(bilanz.Gaunerei > 0 ? $"Hinterzimmer {Zahlenformat.Ganz(bilanz.Gaunerei)}" : $"Hinterzimmer +{Zahlenformat.Ganz(-bilanz.Gaunerei)}");
            if (Math.Abs(bilanz.Gericht) > 0.5)
                nebenbei.Add(bilanz.Gericht > 0 ? $"Gericht und Spitzel {Zahlenformat.Ganz(bilanz.Gericht)}" : $"Entschädigung vom Gericht +{Zahlenformat.Ganz(-bilanz.Gericht)}");
            if (bilanz.Zinsen > 0) nebenbei.Add($"Kreditzinsen {Zahlenformat.Ganz(bilanz.Zinsen)}");
            if (bilanz.Raubwert > 0) nebenbei.Add($"von Banditen geraubt: Waren für {Zahlenformat.Ganz(bilanz.Raubwert)}");
            if (nebenbei.Count > 0) Text("Außerdem: " + string.Join(" · ", nebenbei), 13, Grau);
        }

        // ── Vermögen, Schulden, Stand ──
        _inhalt.AddChild(new HSeparator());
        var verliehen = Math.Abs(spieler.Forderungen) > 0.5 || Math.Abs(spieler.Schulden) > 0.5;
        Text($"Vermögen: {Zahlenformat.Ganz(spieler.Reinvermoegen)} {waehrung}"
             + (verliehen ? $" (bar {Zahlenformat.Ganz(spieler.Vermoegen)} + verliehen {Zahlenformat.Ganz(spieler.Forderungen)} − Schulden {Zahlenformat.Ganz(spieler.Schulden)})" : ""),
             18, spieler.Reinvermoegen >= 0 ? null : Rot);
        if (spieler.Schuldenjahre > 0 && !spieler.IstBankrott)
            {
            var rest = w.Daten.Schulden.JahreBisBankrott - spieler.Schuldenjahre;
            Text($"⚠ Ihr steht in der Kreide! Noch {rest} {(rest == 1 ? "Jahresabschluss" : "Jahresabschlüsse")} im Minus, dann droht der Bankrott.", 14, Rot);
        }

        if (w.NaechsterStand(spieler) is { } naechster)
        {
            var balken = new ProgressBar
            {
                MinValue = 0, MaxValue = naechster.Schwelle, Value = Math.Max(0, spieler.Reinvermoegen),
                ShowPercentage = false, CustomMinimumSize = new Vector2(0, 12),
            };
            Text($"Nächster Stand: {naechster.Name} ab {Zahlenformat.Ganz(naechster.Schwelle)} {waehrung}", 14);
            _inhalt.AddChild(balken);
            if (spieler.Reinvermoegen >= naechster.Schwelle)
                Text($"Ihr könnt im Rathaus aufsteigen (Gebühr {Zahlenformat.Ganz(naechster.Gebuehr)} {waehrung}).", 14, Gold);
        }

        // ── Familie: zuerst das eigene Haus, dann was man in der Stadt über die anderen hört ──
        var familie = w.Familien.LetztesJahr.OrderBy(e => e.Konto == spieler ? 0 : 1).Select(e => (e.Konto == spieler, e.Text)).ToList();
        if (familie.Count > 0)
        {
            _inhalt.AddChild(new HSeparator());
            Text("Familie", 16);
            foreach (var (eigenes, eintrag) in familie.Take(6))
                Text("• " + eintrag, 13, eigenes ? null : Grau);
        }

        // ── Nachtgeschehen: was die Stadt weiß, und was die eigenen Banden berichten ──
        if (w.Gauner.IstAktiv && w.Gauner.NachrichtenFuer(spieler, true).ToList() is { Count: > 0 } nacht)
        {
            _inhalt.AddChild(new HSeparator());
            Text("Nachtgeschehen", 16);
            foreach (var eintrag in nacht.TakeLast(6))
                Text("• " + eintrag, 13, eintrag.Contains(spieler.Inhaber) || w.Betriebe.Any(b => b.Konto == spieler && w.NamenVon(b).Any(eintrag.Contains)) ? null : Grau);
        }

        // ── Gericht ──
        if (w.Justiz.IstAktiv && w.Justiz.LetzterGerichtstag.Count > 0)
        {
            _inhalt.AddChild(new HSeparator());
            Text("Gerichtstag", 16);
            foreach (var eintrag in w.Justiz.LetzterGerichtstag.Take(6))
                Text("• " + eintrag, 13, eintrag.Contains(spieler.Inhaber) ? null : Grau);
        }

        // ── Ratssitzung ──
        if (w.Rat.LetzteSitzung.Count > 0 && endgrund is null)
        {
            _inhalt.AddChild(new HSeparator());
            Text("Ratssitzung", 16);
            foreach (var eintrag in w.Rat.LetzteSitzung)
                Text("• " + eintrag, 13);
        }

        // ── Lagen im Jahr (Gruben, Wälder …; die Ernte steht im Marktfenster) ──
        if (LagenTexte.Uebersicht(w) is { Count: > 0 } lagenZeilen)
        {
            _inhalt.AddChild(new HSeparator());
            Text("Lagen im Jahr", 16);
            foreach (var zeile in lagenZeilen)
                Text("• " + zeile, 13);
        }

        // ── Rangliste ──
        _inhalt.AddChild(new HSeparator());
        Text("Rangliste der Häuser", 16);
        var rang = Raster(4);
        var rangTipps = new[] { "Platz nach Reinvermögen; ausgeschiedene Häuser stehen ohne Rang.", "Das Haus mit seinem Wappen.", "Stand in der Stadt, vom Gemeinen bis zum Reichsgrafen.", "Reinvermögen: Bargeld, Verliehenes und Wert des Wohnhauses minus Schulden." };
        var rangNr = 0;
        foreach (var kopf in new[] { "Rang", "Haus", "Stand", "Vermögen" })
            Label(rang, kopf, 13, Grau).TooltipText = rangTipps[rangNr++];
        var platz = 1;
        foreach (var konto in w.Rangliste)
        {
            var farbe = konto == spieler ? Gold : (Color?)null;
            Label(rang, !konto.IstAktiv ? "–" : $"{platz++}.", 14, farbe);
            UiHilfe.MitWappen(rang, konto.Wappen, konto.Inhaber, 14, farbe);
            Label(rang, konto.IstBankrott ? "bankrott" : konto.IstErloschen ? "erloschen" : w.StandVon(konto).Name, 14, !konto.IstAktiv ? Rot : farbe);
            Label(rang, Zahlenformat.Ganz(konto.Reinvermoegen), 14, farbe);
        }

        _weiter.Text = endgrund is null ? "Weiter" : "Schließen";
        Show();

    }

    // ── Bausteine ───────────────────────────────────────────────────────────

    private GridContainer Raster(int spalten)
    {
        var raster = new GridContainer { Columns = spalten };
        raster.AddThemeConstantOverride("h_separation", 28);
        raster.AddThemeConstantOverride("v_separation", 3);
        _inhalt.AddChild(raster);
        return raster;
    }

    private static void Zeile(GridContainer raster, string posten, string betrag, Color? farbe = null, int groesse = 15)
    {
        var tipp = PostenTipp(posten);
        var links = Label(raster, posten, groesse, farbe);
        var rechts = Label(raster, betrag, groesse, farbe);
        if (tipp != "") links.TooltipText = rechts.TooltipText = tipp;
        rechts.HorizontalAlignment = HorizontalAlignment.Right;
        rechts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    /// <summary>Erklärung eines Postens der Jahresrechnung (Tooltip).</summary>
    private static string PostenTipp(string posten) => posten switch
    {
        "Umsatz" => "Alles, was eure Betriebe im Jahr am Markt und von Kunden eingenommen haben.",
        "− Zutaten" => "Was die Werkstätten an Rohstoffen und Vorprodukten verbraucht haben (Einkauf oder eigene Erzeugung zum Marktpreis).",
        "− Löhne" => "Lohn der Arbeitskräfte nach Lohnstufe; wird am Jahresende abgerechnet.",
        "− Unterhalt und Pacht" => "Festkosten der Gebäude und Pacht für gepachtete Betriebe.",
        "− Steuern" => "Abgaben an die Stadt nach dem Steuersatz des Rats.",
        "− Eskorten" => "Geleit der Wache für die Karren im Umland.",
        "− Schäden" => "Verluste durch Brand, Einbruch, Unfälle oder Überfälle.",
        "= Gewinn" => "Umsatz minus alle Kosten dieses Jahres. Anschaffungen, Gebühren und Geschenke stehen darunter und sind hier nicht abgezogen.",
        _ => "",
    };

    /// <summary>Meldungen des Kerns über ein Geheimnis nach ihrem Text (Anzeige, kein Spielstand): daran erkennt der Bericht Zeilen, die ein Siegel bekommen.</summary>
    private readonly Dictionary<string, Reichsgilde.Core.Geheimnisse.Geheimnisart> _geheimnisTexte = new();

    private void Text(string text, int groesse, Color? farbe = null, bool zentriert = false)
    {
        // Zeile über ein Geheimnis (Urteil, Spitzelbericht, Gerede): das kleine Siegel der Art steht vor dem Text; ohne Datei nur der Text
        if (text.StartsWith("• ", StringComparison.Ordinal) && _geheimnisTexte.TryGetValue(text[2..], out var art)
            && CharakterAnzeige.GeheimnisSiegelBild(art, 22, $"Ein Geheimnis – {art}") is { } siegel)
        {
            var reihe = new HBoxContainer();
            reihe.AddThemeConstantOverride("separation", 6);
            _inhalt.AddChild(reihe);
            siegel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            reihe.AddChild(siegel);
            var beschriftung = Label(reihe, text[2..], groesse, farbe);
            beschriftung.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            beschriftung.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return;
        }
        var label = Label(_inhalt, text, groesse, farbe);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (zentriert) label.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private static Label Label(Container eltern, string text, int groesse, Color? farbe = null)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", groesse);
        if (farbe is { } f) label.AddThemeColorOverride("font_color", f);
        label.MouseFilter = MouseFilterEnum.Pass; // für Tooltips
        eltern.AddChild(label);
        return label;
    }
}
