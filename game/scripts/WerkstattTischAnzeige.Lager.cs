using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class WerkstattTischAnzeige
{
    /// <summary>Eine Ware im Lager unter den Kästen: Zutat oder was sonst da liegt.</summary>
    private sealed record Kachel(string Ware, Label Bestand, Button? Schloss);

    private readonly List<Kachel> _kacheln = new();
    private Button _regale = null!;
    private Label _regalePreis = null!;
    private Label? _meldungsFeld;
    private ScrollContainer _kachelRolle = null!;

    /// <summary>Die Lagerleiste; <paramref name="flach"/>: Bild neben der Zahl, für sehr niedrige Fenster (sonst reicht den Kästen die Höhe nicht).</summary>
    private Control LagerBauen(Stadtwirtschaft w, IReadOnlyList<string> zutaten, IReadOnlyList<string> sonst, bool hoch, bool verwalter, float innen, bool flach)
    {
        _kacheln.Clear();
        var fassung = hoch ? "" : "_eng";
        var tafel = new PanelContainer
        {
            ThemeTypeVariation = flach ? "WerkstattLagerFlach" : "WerkstattLager", CustomMinimumSize = new Vector2(0, WMass(flach ? "leiste_flach" : "leiste" + fassung)),
        };
        tafel.SetMeta(FensterStil.Stoff, FensterStil.Dunkel);
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        tafel.AddChild(zeile);
        var wort = new Label { Text = "Lager", ThemeTypeVariation = "TischDunkelLeise", VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Pass };
        wort.TooltipText = "Im Lager / Platz je Ware";
        zeile.AddChild(wort);
        var rolle = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        zeile.AddChild(rolle);
        var kacheln = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        kacheln.AddThemeConstantOverride("separation", 8);
        rolle.AddChild(kacheln);

        (_kachelRolle, _meldungsFeld) = (rolle, Meldungsfeld());
        _meldungsFeld.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zeile.AddChild(_meldungsFeld);
        LagerMeldung(); // ein Neuaufbau behält die letzte Ablehnung

        _regale = Tisch.NurTastenfokus(Tisch.Knopf(""));
        _regale.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _regale.Visible = false; // Aktualisieren zeigt den Knopf, solange Regale zu kaufen sind
        _regale.CustomMinimumSize = new Vector2(WMass("regale_breite" + fassung), WMass(flach ? "regale_hoehe_flach" : "regale_hoehe" + fassung));
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        inhalt.AddChild(new Label { Text = "Regale", ThemeTypeVariation = "TischDunkelText", MouseFilter = MouseFilterEnum.Ignore });
        _regalePreis = new Label { ThemeTypeVariation = "TischBetrag", MouseFilter = MouseFilterEnum.Ignore };
        inhalt.AddChild(_regalePreis);
        inhalt.AddChild(Tisch.Muenze());
        _regale.AddChild(inhalt);
        _regale.Pressed += () =>
        {
            if (_betrieb is { } b) Befehlen(new EinrichtungKaufen(b.Name, "Regale"));
        };
        zeile.AddChild(_regale);

        // Reicht die Breite nicht für alle Kacheln, rollt die Reihe; der Rollbalken braucht dann seine Höhe von den Bildern
        var seite = WMass(flach ? "leiste_bild_flach" : "leiste_bild" + fassung);
        var waren = zutaten.Concat(sonst).ToList();
        var platz = innen - 24 - wort.GetCombinedMinimumSize().X - _regale.CustomMinimumSize.X - 2 * 10;
        if (!flach && waren.Count * (Math.Max(seite, 46) + 8) > platz) seite -= 10;
        foreach (var ware in waren) kacheln.AddChild(KachelBauen(w, ware, seite, hoch && !flach, verwalter, flach));
        return tafel;
    }

    /// <summary>
    /// Die letzte Ablehnung steht einige Sekunden anstelle der Kacheln (kürzer, wenn vorher ein Befehl gelingt): So ist sie auf jedem Bild ganz lesbar.
    /// </summary>
    private void LagerMeldung()
    {
        MeldungSetzen(_meldungsFeld, _meldung);
        if (IsInstanceValid(_kachelRolle)) _kachelRolle.Visible = _meldung.Length == 0;
    }

    private Control KachelBauen(Stadtwirtschaft w, string ware, int seite, bool hoch, bool verwalter, bool flach)
    {
        BoxContainer kachel = flach ? new HBoxContainer { MouseFilter = MouseFilterEnum.Pass } : new VBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        kachel.AddThemeConstantOverride("separation", flach ? 2 : 0);
        var halter = new Control
        {
            CustomMinimumSize = new Vector2(seite, seite), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Pass,
        };
        kachel.AddChild(halter);
        var bild = new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Tipp = () => Tooltip(ware) };
        bild.Seite = seite;
        bild.Size = new Vector2(seite, seite);
        halter.AddChild(bild);
        Button? schloss = null;
        if (verwalter)
        {
            var klein = Math.Max(flach ? 14 : 18, seite / 2);
            schloss = Schloss(ware, klein);
            schloss.Position = new Vector2(seite - klein * 0.75f, -klein * 0.2f);
            schloss.Size = new Vector2(klein, klein);
            halter.AddChild(schloss);
        }
        var bestand = new Label
        {
            ThemeTypeVariation = hoch ? "WerkbankZahl" : "WerkbankZahlEng", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Pass,
        };
        bestand.TooltipText = "Im Lager / Platz je Ware";
        kachel.AddChild(bestand);
        _kacheln.Add(new Kachel(ware, bestand, schloss));
        return kachel;
    }

    private void LagerAktualisieren(Stadtwirtschaft w, Betrieb b, IReadOnlyList<Werkstattrechnung.Warenstand> stand)
    {
        var grenze = b.LagerKapazitaetJeWare;
        var eng = _groesse.Y >= WMass("eng_hoehe") ? "" : "Eng";
        foreach (var kachel in _kacheln)
        {
            var menge = b.ImLager(kachel.Ware);
            Setzen(kachel.Bestand, $"{Zahlenformat.Ganz(menge)}/{Zahlenformat.Ganz(grenze)}");
            // Rot, wenn eine Ware mit Arbeitern auf diese Zutat wartet – dann steht es auch an ihrem Kasten
            var wartet = stand.Any(s => s.Arbeiter > 0 && w.Daten.Waren[s.Ware].Zutaten.TryGetValue(kachel.Ware, out var noetig) && menge < noetig);
            Art(kachel.Bestand, (wartet ? "WerkbankZahlVoll" : menge == 0 ? "WerkbankZahlLeise" : "WerkbankZahl") + eng);
            if (kachel.Schloss is { } schloss) SchlossZeigen(schloss, kachel.Ware, b.HaeltZurueck(kachel.Ware));
        }
        var regale = Marktrechnung.RegaleZuKaufen(w, b);
        _regale.Visible = regale is not null;
        if (regale is null) return;
        Setzen(_regalePreis, Zahlenformat.Ganz(regale.Preis));
        _regale.Disabled = regale.Verboten is not null;
        var hinweis = regale.Verboten is { } grund ? $"Gesperrt: {grund}" : $"{regale.Name}: {regale.Wirkung}";
        if (_regale.TooltipText != hinweis) _regale.TooltipText = hinweis;
    }
}
