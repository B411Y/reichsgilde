using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class MarktTischAnzeige
{
    private sealed record Zeile(TischZeile Knopf, Warenbild Bild, TischLage Lage, Control PreisFeld, Label Preis, Label Lager);

    private readonly Dictionary<string, Zeile> _zeilen = new();
    /// <summary>Zugeklappte Warengruppen: nur Anzeige, gilt solange die Partie läuft.</summary>
    private readonly HashSet<string> _zugeklappt = new();
    private Control _liste = null!;
    private PergamentBlatt _blatt = null!;
    private readonly List<(Control Feld, string Mass)> _spalten = new();
    private string? _ware;
    private (string Ware, ulong Zeit, string Text) _tipp;

    private Control ListeBauen(Stadtwirtschaft w)
    {
        _zeilen.Clear();
        _spalten.Clear();
        var blatt = new PergamentBlatt { SizeFlagsVertical = SizeFlags.ExpandFill };
        _liste = blatt;
        var spalte = new VBoxContainer();
        _blatt = blatt;
        blatt.AddChild(spalte);

        // Spaltenköpfe über den Zahlen, außerhalb des Rollbereichs
        var kopf = new HBoxContainer();
        spalte.AddChild(kopf);
        var bildSpalte = new Control { CustomMinimumSize = new Vector2(FensterStil.Mass("klein", "Warenbild") + Mass("zeile_rand"), 0) };
        kopf.AddChild(bildSpalte);
        kopf.AddChild(new Label { Text = "Ware", ThemeTypeVariation = "TischSpalte", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        kopf.AddChild(Spalte("TischSpalte", "Preis", "spalte_preis"));
        kopf.AddChild(Spalte("TischSpalte", "Lager", "spalte_lager"));
        kopf.AddChild(new Control { CustomMinimumSize = new Vector2(Mass("rollbalken"), 0) });

        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, SizeFlagsVertical = SizeFlags.ExpandFill };
        var feld = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true };
        spalte.AddChild(feld);
        rolle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        feld.AddChild(rolle);
        var auslauf = new PergamentAuslauf(blatt);
        feld.AddChild(auslauf); // unten läuft die Liste weich ins Pergament aus, statt eine Zeile hart zu schneiden
        var zeilen = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        zeilen.AddThemeConstantOverride("separation", 0);
        rolle.AddChild(zeilen);

        // Die Zwischenzeilen rollen mit; ein Klick klappt ihre Gruppe zu und auf
        foreach (var (gruppe, waren) in Marktrechnung.Liste(w.Daten))
        {
            var kopfzeile = Tisch.NurTastenfokus(new Button { ThemeTypeVariation = "TischGruppenZeile", Alignment = HorizontalAlignment.Left });
            kopfzeile.AddToGroup("rg_pfeiltasten");
            zeilen.AddChild(kopfzeile);
            var inhalt = new VBoxContainer();
            inhalt.AddThemeConstantOverride("separation", 0);
            zeilen.AddChild(inhalt);
            void Zeigen()
            {
                var zu = _zugeklappt.Contains(gruppe);
                inhalt.Visible = !zu;
                kopfzeile.Text = $"{(zu ? "▶" : "▼")}  {gruppe.ToUpperInvariant()}";
            }
            kopfzeile.Pressed += () =>
            {
                if (!_zugeklappt.Remove(gruppe)) _zugeklappt.Add(gruppe);
                Zeigen();
            };
            Zeigen();
            foreach (var ware in waren) inhalt.AddChild(WarenZeile(w, ware));
        }
        // Am Ende der Liste steht die letzte Zeile frei über dem Auslauf
        zeilen.AddChild(new Control { CustomMinimumSize = new Vector2(0, auslauf.Hoehe), MouseFilter = MouseFilterEnum.Ignore });
        return blatt;
    }

    /// <summary>Eine Zelle, deren Breite in der engen Fassung eine andere ist (Maß „…_eng“).</summary>
    private Label Spalte(string typ, string text, string mass)
    {
        var zelle = Zelle(typ, text, mass);
        _spalten.Add((zelle, mass));
        return zelle;
    }

    private void ListeFassung(bool eng)
    {
        var zusatz = eng ? "_eng" : "";
        _liste.CustomMinimumSize = new Vector2(Mass("liste" + zusatz), 0);
        _blatt.SeitenAbstand(FensterStil.Mass("abstand_seite" + zusatz, "TischBlatt"));
        foreach (var (feld, mass) in _spalten) feld.CustomMinimumSize = new Vector2(Mass(mass + zusatz), 0);
        foreach (var zeile in _zeilen.Values)
        {
            zeile.Knopf.CustomMinimumSize = new Vector2(0, Mass("zeile" + zusatz));
            zeile.Bild.Seite = FensterStil.Mass("klein" + zusatz, "Warenbild");
        }
    }

    private static Label Zelle(string typ, string text, string breite) => new()
    {
        Text = text, ThemeTypeVariation = typ, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
        CustomMinimumSize = new Vector2(Mass(breite), 0),
    };

    private TischZeile WarenZeile(Stadtwirtschaft w, string ware)
    {
        var stufe = Warenwertigkeit.Stufe(w.Daten, ware);
        var knopf = new TischZeile { Tipp = () => Tooltip(ware), ThemeTypeVariation = "TischZeile", CustomMinimumSize = new Vector2(0, Mass("zeile")), TooltipText = ware };
        Tooltips.Merken(knopf, ware, Warenbild.Farbe(stufe));
        knopf.AddToGroup("rg_pfeiltasten"); // die Pfeile wählen die Ware und schieben nicht die Kamera
        // Der Fokus bleibt nach einem Klick in der Liste, damit Pfeil auf und ab die Ware wählt (die Leertaste gibt ihn frei, _Input)
        knopf.Pressed += () => Waehlen(ware);
        knopf.FocusEntered += () => Waehlen(ware);
        var zeile = knopf.Inhalt();
        var bild = new Warenbild(ware, stufe, gross: false) { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddChild(bild);
        zeile.AddChild(new Label
        {
            Text = ware, ThemeTypeVariation = "TischName", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, VerticalAlignment = VerticalAlignment.Center,
        });
        var lage = new TischLage("TischLage") { CustomMinimumSize = new Vector2(Mass("spalte_lage"), 0), Alignment = BoxContainer.AlignmentMode.End };
        _spalten.Add((lage, "spalte_lage"));
        zeile.AddChild(lage);
        var preisFeld = new HBoxContainer { CustomMinimumSize = new Vector2(Mass("spalte_preis"), 0), Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddChild(preisFeld);
        _spalten.Add((preisFeld, "spalte_preis"));
        var preis = new Label { ThemeTypeVariation = "TischZahl", VerticalAlignment = VerticalAlignment.Center };
        preisFeld.AddChild(preis);
        var muenze = Tisch.Muenze();
        muenze.MouseFilter = MouseFilterEnum.Ignore;
        preisFeld.AddChild(muenze);
        var lager = Spalte("TischZahlLeise", "", "spalte_lager");
        zeile.AddChild(lager);
        _zeilen[ware] = new Zeile(knopf, bild, lage, preisFeld, preis, lager);
        return knopf;
    }

    private void Waehlen(string ware)
    {
        if (!_zeilen.TryGetValue(ware, out var neu)) return;
        if (_ware is not null && _zeilen.TryGetValue(_ware, out var alt)) alt.Knopf.ThemeTypeVariation = "TischZeile";
        _ware = ware;
        neu.Knopf.ThemeTypeVariation = "TischZeileWahl";
        Aktualisieren();
    }

    private int ImLager(Stadtwirtschaft w, string ware) => w.Betriebe.Where(b => b.Konto == _spieler).Sum(b => b.ImLager(ware));

    private void ListeAktualisieren(Stadtwirtschaft w)
    {
        foreach (var (ware, zeile) in _zeilen)
        {
            var stand = w.Markt[ware];
            Setzen(zeile.Preis, Zahlenformat.Kommazahl(stand.Preis));
            zeile.Lage.Setzen(stand.Preis, stand.Grundpreis);
            Setzen(zeile.Lager, Zahlenformat.Ganz(ImLager(w, ware)));
        }
    }

    /// <summary>Name und Wertigkeit stehen im Kopf des Tooltips; hier folgen die Zahlen, unter dem Strich der Rest.</summary>
    private string Tooltip(string ware)
    {
        // Ein offener Tooltip fragt jedes Bild: höchstens viermal je Sekunde neu rechnen
        var jetzt = Time.GetTicksMsec();
        if (_tipp.Ware != ware || jetzt - _tipp.Zeit >= 250) _tipp = (ware, jetzt, TooltipBauen(ware));
        return _tipp.Text;
    }

    private string TooltipBauen(string ware)
    {
        if (_simulation?.Wirtschaft is not { } w || _spieler is null) return ware;
        var d = w.Daten;
        var stand = w.Markt[ware];
        var daten = d.Waren[ware];
        var geld = d.Allgemein.Waehrung;
        var herkunft = Marktrechnung.Herkunft(d, ware);
        var zeilen = new List<string>
        {
            Warenwertigkeit.Wort(Warenwertigkeit.Stufe(d, ware)),
            $"Preis {Zahlenformat.Kommazahl(stand.Preis)} {geld}  {Marktrechnung.Lage(stand.Preis, stand.Grundpreis)}",
        };
        if (Gewaehlt(w) is { } karren)
        {
            zeilen.Add($"Kauf je Stück {Zahlenformat.Kommazahl(w.KarrenKaufpreis(ware, 1))}");
            zeilen.Add($"Verkauf je Stück {Zahlenformat.Kommazahl(w.KarrenHandelBarerloes(karren.Karren, ware, 1))}");
        }
        zeilen.Add($"Lager {Zahlenformat.Ganz(ImLager(w, ware))}");
        if (Gewaehlt(w) is { } x) zeilen.Add($"Karren {Zahlenformat.Ganz(x.Karren.Ladung.GetValueOrDefault(ware))}");
        zeilen.Add($"Nachfrage {Zahlenformat.Ganz(stand.Nachfrage)} im Jahr");
        if (daten.Zutaten.Count > 0) zeilen.Add($"Zutaten: {string.Join(", ", daten.Zutaten.Select(z => $"{z.Value} {z.Key}"))}");
        zeilen.Add(herkunft.Text);

        zeilen.Add("──────────");
        zeilen.Add($"Grundpreis {Zahlenformat.Ganz(stand.Grundpreis)} · Händler decken {Zahlenformat.Ganz(daten.NpcAnteil * 100)} %");
        if (Warenkorb(w, ware) is { } korb) zeilen.Add(korb);
        zeilen.Add($"Von den Häusern verkauft im letzten Jahr: {Zahlenformat.Ganz(stand.SpielerAngebotImJahr)}");
        if (daten.Zutaten.Count > 0) zeilen.Add($"Gewinn je Arbeitsminute {Zahlenformat.Kommazahl(Kalkulation.GewinnJeArbeitsminute(w, ware))} {geld}");
        if (w.Gastwirtschaft.IstAktiv && w.Gastwirtschaft.Daten.Ausschank.Contains(ware))
            zeilen.Add($"Ausschank: {Zahlenformat.Kommazahl(w.Gastwirtschaft.Ausschankpreis(ware))} {geld} je Gast");
        if (w.Ernte.Waren.Contains(ware) && w.Ernte.Jetzt is { } j)
            zeilen.Add($"Ernte {j.Erntejahr}: {Erntewesen.Text(j.Guete)} – Menge ×{Zahlenformat.Kommazahl(w.Ernte.Faktor(ware, j.Guete))}");
        zeilen.AddRange(LagenTexte.Tipp(w, ware));
        if (w.Befugnisse.Marktvorschau(_spieler).FirstOrDefault(v => v.Ware == ware) is { } naechste)
            zeilen.Add($"Marktmeister: in einer Stunde {Zahlenformat.Kommazahl(naechste.PreisNaechsteStunde)} {geld}");
        return string.Join("\n", zeilen);
    }

    /// <summary>Zeile zum Warenkorb der Einwohner, null wenn die Ware in keinem liegt.</summary>
    private static string? Warenkorb(Stadtwirtschaft w, string ware)
    {
        var e = w.Einwohnerschaft;
        if (e.Warengruppe(ware) is not { } gruppe) return null;
        var wirkung = e.Daten.Kopplung.Markt * (e.Warenkorbfaktor(ware) - 1);
        var prozent = Zahlenformat.Ganz(Math.Abs(wirkung) * 100);
        var text = prozent == "0" ? "wie üblich" : $"{prozent} % {(wirkung > 0 ? "mehr" : "weniger")}";
        return $"{gruppe}: Die Einwohner fragen {text} nach";
    }
}
