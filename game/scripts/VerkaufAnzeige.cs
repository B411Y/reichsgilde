using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Rückfrage vor dem Verkauf eines Betriebs (bzw. vor der Kündigung einer Umlandpacht).
///
/// Das Fenster rechnet selbst nichts: Alle Zahlen kommen aus <see cref="Stadtwirtschaft.VerkaufVorschau"/> –
/// dieselbe Rechnung, nach der der Kern beim Verkauf bucht. Erst „Verkaufen“ schickt den Befehl
/// <see cref="BetriebVerkaufen"/>. Liegt noch Ware im Lager, steht oben eine Warnung: Sie geht mit Abschlag weg.
///
/// Solange das Fenster offen ist, läuft die Zeit weiter (Löhne bis heute, Marktpreise) – darum wird die
/// Vorschau zweimal je Sekunde neu geholt. Nur wenn sich eine angezeigte Zahl ändert, wird der Inhalt neu gebaut.
/// </summary>
public partial class VerkaufAnzeige : PanelContainer
{
    private static int Breite => FensterStil.Mass("verkauf_breite");

    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private VBoxContainer _inhalt = null!;
    private Button _verkaufKnopf = null!;
    private string _bauplan = "";
    private double _seitAktualisierung;

    /// <summary>Ergebnis des Verkaufs (Erfolg oder Ablehnung) – für das Protokoll.</summary>
    public event Action<string>? Gemeldet;

    /// <summary>Für welchen Betrieb das Fenster gerade offen ist (sonst null).</summary>
    public Betrieb? Betrieb => Visible ? _betrieb : null;

    public override void _Ready()
    {
        var rand = new MarginContainer { ThemeTypeVariation = "TafelRandWeit" };
        AddChild(rand);
        var spalte = new VBoxContainer { ThemeTypeVariation = "TafelSpalteWeit", CustomMinimumSize = new Vector2(Breite, 0) };
        rand.AddChild(spalte);
        _inhalt = new VBoxContainer { ThemeTypeVariation = "TafelSpalte" };
        spalte.AddChild(_inhalt);

        // Die Knöpfe stehen außerhalb des Inhalts: Der wird neu gebaut, die Knöpfe bleiben unter der Maus.
        var knoepfe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, ThemeTypeVariation = "TafelReiheWeit" };
        spalte.AddChild(knoepfe);
        _verkaufKnopf = Hauptmenue.Knopf(knoepfe, "Verkaufen", Bestaetigen);
        Hauptmenue.Knopf(knoepfe, "Abbrechen", Hide);
        Rollbereich.Einhuellen(this);
        Fensterrahmen.Anmelden(this, "Verkauf");
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        _simulation = simulation;
        _spieler = spieler;
    }

    /// <summary>Öffnet die Rückfrage für diesen eigenen Betrieb.</summary>
    public void Oeffnen(Betrieb betrieb)
    {
        _betrieb = betrieb;
        _bauplan = ""; // erzwingt den Neubau
        Aufbauen();
        Show();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _seitAktualisierung += delta;
        if (_seitAktualisierung < 0.5) return;
        _seitAktualisierung = 0;
        Aufbauen();
    }

    private void Bestaetigen()
    {
        if (_simulation?.Wirtschaft is not { } w || _spieler is null || _betrieb is null) return;
        UiHilfe.Befehlen(_simulation, _spieler, new BetriebVerkaufen(_betrieb.Name), this, ergebnis =>
        {
            Gemeldet?.Invoke(UiHilfe.MeldungText(ergebnis));
            if (ergebnis.Erfolg) Hide();
            else Aufbauen();
        });
    }

    /// <summary>Holt die Vorschau aus dem Kern und baut den Inhalt neu – aber nur, wenn sich etwas Sichtbares geändert hat.</summary>
    private void Aufbauen()
    {
        if (_simulation?.Wirtschaft is not { } w || _betrieb is not { } b) return;
        if (!w.Betriebe.Contains(b)) { Hide(); return; } // inzwischen verkauft
        var v = w.VerkaufVorschau(b);
        var bauplan = string.Join("|", Zahlenformat.Ganz(v.Summe), Zahlenformat.Ganz(v.Abrechnung), Zahlenformat.Ganz(v.Warenerloes),
            Zahlenformat.Ganz(v.Kasse), v.Verboten, string.Join(",", v.Lagerware.Select(x => $"{x.Ware}:{x.Stueck}")),
            string.Join(",", v.Personal.Select(x => $"{x.Key}:{x.Value}")), v.Karren.Count, v.Waechter);
        if (bauplan == _bauplan) return;
        _bauplan = bauplan;

        UiHilfe.KinderEntfernen(_inhalt);
        var d = w.Daten.Verkauf;
        var waehrung = w.Daten.Allgemein.Waehrung;
        var abschlag = $"Marktwert −{Zahlenformat.Ganz(d.WarenAbschlag * 100)} %";

        FensterStil.Text(_inhalt, v.IstPacht ? $"Pacht kündigen: {v.Betrieb}" : $"{v.Betrieb} verkaufen", "TafelTitelGross", zentriert: true);
        var erklaerung = FensterStil.Text(_inhalt, v.IstPacht
            ? "Für den Betrieb gibt es nichts."
            : $"Stufe {v.Stufe}: {b.Artdaten.Name} · Wert {Zahlenformat.Ganz(v.Wert)} {waehrung} · ihr bekommt {Zahlenformat.Ganz(d.Anteil * 100)} %",
            "TafelLeise", Breite);
        erklaerung.TooltipText = v.IstPacht
            ? "Danach kann jedes Haus ihn wieder pachten."
            : "Voller Wert: Kaufpreis der Stufe 1 und alle Ausbauten. Danach steht das Haus mit seiner Stufe zum vollen Wert zum Verkauf.";
        erklaerung.MouseFilter = MouseFilterEnum.Pass;

        // Warnung: Ware im Lager geht mit Abschlag weg – gut sichtbar, denn das lässt sich oft besser am Markt verkaufen.
        if (v.Lagerware.Count > 0)
        {
            var (kasten, spalte) = Kasten();
            _inhalt.AddChild(kasten);
            var warnung = FensterStil.Text(spalte, $"⚠ Im Lager liegen noch Waren – sie werden zum {abschlag} mitverkauft:", "TafelAkzent", Breite - FensterStil.Mass("tafel_kasten_abzug"));
            var raster = Raster(spalte);
            foreach (var posten in v.Lagerware.OrderByDescending(x => x.Wert))
                Zeile(raster, $"{posten.Stueck} {posten.Ware}", $"{Zahlenformat.Ganz(posten.Wert)} {waehrung}", "TafelText");
            warnung.TooltipText = "Wer mehr will, verkauft die Ware vorher selbst am Markt.";
            warnung.MouseFilter = MouseFilterEnum.Pass;
        }

        // Die Rechnung
        var rechnung = Raster(_inhalt);
        if (!v.IstPacht)
            Zeile(rechnung, $"Erlös für das Haus ({Zahlenformat.Ganz(d.Anteil * 100)} % des Werts)", "+" + Zahlenformat.Ganz(v.Gebaeudeerloes));
        Zeile(rechnung, $"Lagerware ({abschlag})", v.Warenerloes > 0 ? "+" + Zahlenformat.Ganz(v.Warenerloes) : "0");
        Zeile(rechnung, v.IstPacht ? "Löhne und Pacht bis heute" : "Löhne und Unterhalt bis heute", v.Abrechnung > 0.5 ? "−" + Zahlenformat.Ganz(v.Abrechnung) : "0");
        Zeile(rechnung, "= Erlös", $"{Zahlenformat.MitVorzeichen(v.Summe)} {waehrung}", v.Summe >= 0 ? "TafelSummeGut" : "TafelSummeWarnung", "TafelSummeText",
            "Der Erlös zählt nicht zum Gewinn. Im Jahresbericht steht er unter „Außerdem“ als Verkäufe.");
        if (v.Kasse > 0.5)
            Zeile(rechnung, "Kasse der Geldleihe zurück ins Bargeld", $"+{Zahlenformat.Ganz(v.Kasse)} {waehrung}", "TafelText");

        // Was mit dem Betrieb weggeht
        var mit = new List<string>();
        if (v.Personal.Count > 0) mit.Add(string.Join(", ", v.Personal.Select(x => $"{x.Value}× {x.Key}")));
        if (v.Waechter) mit.Add("der Wächter");
        if (v.Karren.Count > 0) mit.Add(string.Join(", ", v.Karren));
        FensterStil.Text(_inhalt, mit.Count == 0 ? "Personal, Wächter oder Karren hat der Betrieb nicht."
            : $"Mit dem Betrieb gehen: {string.Join(" · ", mit)}.", "TafelText", Breite);

        if (v.Verboten is { } grund)
            FensterStil.Text(_inhalt, $"✗ {grund}", "TafelWarnung", Breite);

        var knopf = v.IstPacht ? "Pacht kündigen" : "Verkaufen";
        if (_verkaufKnopf.Text != knopf) _verkaufKnopf.Text = knopf;
        _verkaufKnopf.Disabled = v.Verboten is not null || _spieler?.IstAktiv != true;
        _verkaufKnopf.TooltipText = v.Verboten ?? "";
    }

    // ── Bausteine ───────────────────────────────────────────────────────────

    /// <summary>Ein Kasten mit farbigem Rand – für die Warnung zur Lagerware (Aussehen: Typ „TafelHinweis“ im Thema).</summary>
    private static (PanelContainer Kasten, VBoxContainer Spalte) Kasten()
    {
        var kasten = new PanelContainer { ThemeTypeVariation = "TafelHinweis" };
        var spalte = new VBoxContainer { ThemeTypeVariation = "TafelHinweisSpalte" };
        kasten.AddChild(spalte);
        return (kasten, spalte);
    }

    private static GridContainer Raster(Container eltern)
    {
        var raster = new GridContainer { Columns = 2, ThemeTypeVariation = "TafelRaster" };
        eltern.AddChild(raster);
        return raster;
    }

    /// <summary>Eine Zeile der Rechnung: Text links, Betrag rechtsbündig. Beide Texte tragen je einen Typ des Themas.</summary>
    private static void Zeile(GridContainer raster, string text, string betrag, string betragTyp = "TafelText", string textTyp = "TafelText", string zusatz = "")
    {
        var links = FensterStil.Text(raster, text, textTyp);
        links.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var rechts = FensterStil.Text(raster, betrag, betragTyp);
        links.TooltipText = rechts.TooltipText = $"{text}: {betrag}. Der Erlös geht ins Bargeld. Betrieb samt Lager, Karren und Personal wechselt den Besitzer." + (zusatz == "" ? "" : " " + zusatz);
        rechts.HorizontalAlignment = HorizontalAlignment.Right;
    }
}
