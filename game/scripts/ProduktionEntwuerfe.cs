using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// ENTWÜRFE, nicht verdrahtet: drei Grundideen für das Produktionsfenster. Gemeinsam: Zuteilen wie in „Die Gilde“ (erst Arbeiter wählen, dann die
/// Ware anklicken), Hauptware per Stern, eine einzige Warnung mit Knopf, Gewinn je Stück. Gezeichnetes (Werkbank, Regal, Pfeile) ist Platzhalter.
/// </summary>
public abstract partial class ProduktionEntwurf : TischFenster
{
    protected Simulation Sim = null!;
    protected Konto Spieler = null!;
    protected Betrieb Haus = null!;
    protected readonly HashSet<int> Gewaehlt = new();
    protected string? Ware;
    private bool _gebaut;
    private string _stand = "";
    private double _seit;
    protected VBoxContainer Spalte = null!;

    protected override string Schluessel => "Produktion";
    protected override bool Gebaut => _gebaut;
    protected override void FassungSetzen(bool eng, bool schmal, float hoehe) { }

    public void Oeffnen(Simulation sim, Konto spieler, Betrieb b, int? vorwahl = null)
    {
        (Sim, Spieler, Haus, _gebaut) = (sim, spieler, b, true);
        if (vorwahl is { } n) Gewaehlt.Add(n);
        Ware = b.Produkt;
        Bauen();
        Show();
        Anpassen();
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        _seit += delta;
        if (_seit < 0.25) return;
        _seit = 0;
        if (Stand() != _stand) Bauen();
    }

    protected Stadtwirtschaft W => Sim.Wirtschaft!;
    protected List<ArbeiterZeile> Leute => W.Werkstaetten.Arbeiterliste(Haus).ToList();
    protected List<string> Waren => Haus.Artdaten.Produkte.ToList();

    private string Stand() => $"{Haus.Produkt}|{Ware}|{string.Join(",", Gewaehlt)}|" + string.Join(";", Leute.Select(z => $"{z.Nummer}:{z.Ware}"))
        + "|" + string.Join(";", Haus.Lager.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key}:{x.Value}"))
        + "|" + string.Join(";", W.Werkstaetten.WarenInArbeit(Haus).Select(x => $"{x.Ware}:{Math.Round(x.Fortschritt * 50)}"));

    protected void Bauen()
    {
        UiHilfe.KinderEntfernen(Rahmen);
        _stand = Stand();
        Spalte = new VBoxContainer();
        Rahmen.AddChild(Spalte);
        Kopfzeile();
        var inhalt = Inhalt();
        inhalt.SizeFlagsVertical = SizeFlags.ExpandFill;
        Spalte.AddChild(inhalt);
    }

    protected abstract Control Inhalt();

    // ── Gemeinsames ──────────────────────────────────────────────────────

    protected double Fortschritt(string ware) => W.Werkstaetten.WarenInArbeit(Haus).FirstOrDefault(x => x.Ware == ware)?.Fortschritt ?? 0;
    protected int Daran(string ware) => Leute.Count(z => z.Ware == ware);

    /// <summary>Warum diese Ware nicht weitergeht; null: sie läuft.</summary>
    protected string? Hindernis(string ware)
    {
        if (Haus.ImLager(ware) >= Haus.LagerKapazitaetJeWare) return "Lager voll";
        foreach (var (zutat, menge) in W.Daten.Waren[ware].Zutaten)
            if (Haus.ImLager(zutat) < menge) return $"Es fehlt {zutat}";
        return null;
    }

    /// <summary>Kopfzeile: Titel und Hilfetext (die Entwürfe D bis H ändern beides).</summary>
    protected virtual string Titel => "Produktion";
    protected virtual string Hilfetext => "Arbeiter wählen, dann die Ware anklicken. ★ Hauptware: daran arbeitet, wem nichts zugeteilt ist.";

    /// <summary>Weiteres in der Kopfzeile vor den Fensterknöpfen (Entwürfe E und G: „Karren schicken“).</summary>
    protected virtual void KopfZusatz(HBoxContainer kopf) { }

    /// <summary>Die eine Warnung des Fensters, die wichtigste zuerst, mit dem Knopf, der hilft.</summary>
    protected virtual (string Text, string Knopf)? Warnung()
    {
        if (Leute.Count == 0) return ("Niemand arbeitet hier", "Personalbuch");
        foreach (var ware in Waren.Where(x => Daran(x) > 0).OrderByDescending(x => x == Haus.Produkt))
            if (Hindernis(ware) is { } grund) return ($"{grund}: {ware}", "Karren schicken");
        return null;
    }

    private void Kopfzeile()
    {
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        Spalte.AddChild(kopf);
        kopf.AddChild(new Label { Text = Titel, ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        kopf.AddChild(new Label { Text = Haus.Name, ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true });
        if (Warnung() is { } w)
        {
            var reihe = new HBoxContainer { ThemeTypeVariation = "TischWarnReihe" };
            reihe.AddChild(Tisch.Siegel());
            reihe.AddChild(new Label { Text = w.Text, ThemeTypeVariation = "TischUhr" });
            var knopf = Tisch.Knopf(w.Knopf, haupt: true);
            knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            reihe.AddChild(knopf);
            kopf.AddChild(reihe);
        }
        KopfZusatz(kopf);
        KopfKnoepfe(kopf, Hilfetext, "produktion");
    }

    protected Warenbild Bild(string ware, int seite)
    {
        var bild = new Warenbild(ware, Warenwertigkeit.Stufe(W.Daten, ware), gross: seite > 60) { Tipp = () => InnenTafel.WarenTipp(W, Haus, ware) };
        bild.Seite = seite;
        return bild;
    }

    protected static Label Text(string t, string art, HorizontalAlignment lage = HorizontalAlignment.Left) =>
        new() { Text = t, ThemeTypeVariation = art, HorizontalAlignment = lage, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    protected Control Portraet(ArbeiterZeile z, int seite)
    {
        var bild = PortraetAnzeige.Neu(seite, lebendig: false);
        bild.MouseFilter = MouseFilterEnum.Ignore;
        bild.Ready += () => bild.Zeigen(z.Volk, z.Geschlecht, z.Aussehen, Aussehenspalette.AltersstufeAus(z.Menschenjahre), Kleidung.Schlicht, Standgruppe.Gemeiner);
        return bild;
    }

    protected static string Rufname(ArbeiterZeile z) => z.Name.Length > 0 ? z.Name.Split(' ')[0] : $"{z.Arbeitskraft} {z.Nummer}";

    /// <summary>Ein Arbeiter als anklickbares Bild mit Namen; gewählt mit Goldrand.</summary>
    protected Button Figur(ArbeiterZeile z, int seite)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: Gewaehlt.Contains(z.Nummer)));
        knopf.CustomMinimumSize = new Vector2(Math.Max(seite + 16, 100), seite + 30);
        knopf.TooltipText = $"{z.Name}, {z.Arbeitskraft}\nArbeitet an: {z.Ware}\nLaune {Zahlenformat.Ganz(z.Laune)} · Tempo {Zahlenformat.Ganz(z.TempoFaktor * 100)} %";
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        spalte.AddThemeConstantOverride("separation", 0);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.AddChild(Portraet(z, seite));
        spalte.AddChild(mitte);
        var name = Text(Rufname(z), "TischDunkelText", HorizontalAlignment.Center);
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        spalte.AddChild(name);
        knopf.AddChild(spalte);
        knopf.Pressed += () =>
        {
            if (!Gewaehlt.Remove(z.Nummer)) Gewaehlt.Add(z.Nummer);
        };
        return knopf;
    }

    /// <summary>Die gewählten Arbeiter an diese Ware setzen (Hauptware: ohne eigene Zuteilung).</summary>
    protected void Zuteilen(string ware)
    {
        foreach (var nr in Gewaehlt.ToList())
            UiHilfe.Befehlen(Sim, Spieler, new ArbeiterZuteilen(Haus.Name, nr, ware == Haus.Produkt ? null : ware), this, _ => { });
        Gewaehlt.Clear();
    }

    protected Button Stern(string ware)
    {
        var an = Haus.Produkt == ware;
        var knopf = Tisch.NurTastenfokus(Tisch.QuadratKnopf("", an ? "Hauptware" : "Zur Hauptware machen"));
        var zeichen = new Control { MouseFilter = MouseFilterEnum.Ignore };
        zeichen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        zeichen.Draw += () =>
        {
            var m = zeichen.Size / 2;
            var r = Math.Min(m.X, m.Y) * 0.7f;
            var p = new Vector2[10];
            for (var i = 0; i < 10; i++)
            {
                var a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
                p[i] = m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * 0.45f);
            }
            if (an) zeichen.DrawColoredPolygon(p, FensterStil.Farbe("stern", "TischFenster"));
            else zeichen.DrawPolyline(p.Append(p[0]).ToArray(), new Color(0.75f, 0.68f, 0.55f), 2f, true);
        };
        knopf.AddChild(zeichen);
        knopf.Pressed += () => UiHilfe.Befehlen(Sim, Spieler, new ProduktWaehlen(Haus.Name, ware), this, _ => { });
        return knopf;
    }

    protected ProgressBar Balken(string ware, float breite = 0)
    {
        var steht = Daran(ware) > 0 && Hindernis(ware) is not null;
        return new ProgressBar
        {
            ThemeTypeVariation = steht ? "TischBalkenVoll" : "TischBalken", ShowPercentage = false, MaxValue = 1, Step = 0.001,
            Value = Fortschritt(ware), CustomMinimumSize = new Vector2(breite, Mass("balken")), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            SizeFlagsHorizontal = breite > 0 ? SizeFlags.ShrinkCenter : SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    protected Control Gewinn(string ware)
    {
        var betrag = Kalkulation.GewinnJeStueck(W, Haus, ware).Gewinn;
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, TooltipText = "Gewinn je Stück" };
        reihe.AddChild(Text((betrag >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(betrag)), betrag >= 0 ? "TischDunkelLageGut" : "TischDunkelLageSchlecht"));
        reihe.AddChild(Tisch.Muenze());
        return reihe;
    }

    /// <summary>Eine Fläche mit gemalter Textur und eigenem Rand – Platzhalter für die gemalten Hintergründe.</summary>
    protected static Control Flaeche(Action<Control> zeichnen)
    {
        var f = new Control { TextureRepeat = TextureRepeatEnum.Enabled, MouseFilter = MouseFilterEnum.Ignore };
        f.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        f.Draw += () => zeichnen(f);
        return f;
    }

    protected static Texture2D Eiche => GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/tisch/eiche.webp");

    protected static void Holz(Control f, Rect2 r, Color ton)
    {
        f.DrawTextureRect(Eiche, r, true, ton);
        f.DrawRect(r, new Color(0.08f, 0.05f, 0.03f), false, 3f);
        f.DrawLine(r.Position + new Vector2(3, 3), r.Position + new Vector2(r.Size.X - 3, 3), new Color(1, 0.9f, 0.7f, 0.25f), 2f);
    }
}

// ═══ Entwurf A: Werkstatt mit Werkbänken (nah an „Die Gilde“) ═══════════════
public partial class EntwurfWerkbaenke : ProduktionEntwurf
{
    protected override Control Inhalt()
    {
        var waren = Waren;
        var spalten = waren.Count <= 3 ? waren.Count : waren.Count <= 6 ? 3 : 4;
        var raster = new GridContainer { Columns = spalten };
        foreach (var ware in waren) raster.AddChild(Bank(ware, waren.Count > 3));
        return raster;
    }

    private Control Bank(string ware, bool klein)
    {
        var bank = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop };
        bank.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var steht = Daran(ware) > 0 && Hindernis(ware) is not null;
        // Platte oben, zwei Beine: Die Arbeiter stehen davor
        bank.AddChild(Flaeche(f =>
        {
            var g = f.Size;
            Holz(f, new Rect2(4, 4, g.X - 8, g.Y * 0.60f), Daran(ware) > 0 ? new Color(1.25f, 1.15f, 1f) : new Color(0.85f, 0.82f, 0.8f));
            Holz(f, new Rect2(18, g.Y * 0.60f + 4, 16, g.Y * 0.40f - 8), new Color(0.7f, 0.65f, 0.6f));
            Holz(f, new Rect2(g.X - 34, g.Y * 0.60f + 4, 16, g.Y * 0.40f - 8), new Color(0.7f, 0.65f, 0.6f));
            if (steht) f.DrawRect(new Rect2(4, 4, g.X - 8, g.Y * 0.60f), new Color(0.75f, 0.15f, 0.1f), false, 4f);
            else if (Gewaehlt.Count > 0) f.DrawRect(new Rect2(4, 4, g.X - 8, g.Y * 0.60f), FensterStil.Farbe("stern", "TischFenster"), false, 3f);
        }));
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var s in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" }) rand.AddThemeConstantOverride(s, 12);
        bank.AddChild(rand);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rand.AddChild(spalte);
        var oben = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        spalte.AddChild(oben);
        oben.AddChild(Stern(ware));
        oben.AddChild(new Label { Text = ware, ThemeTypeVariation = "TischDunkelText", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        oben.AddChild(Gewinn(ware));
        var mitte = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(mitte);
        var zutaten = new GridContainer { Columns = W.Daten.Waren[ware].Zutaten.Count > 3 ? 2 : 1, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        foreach (var (zutat, n) in W.Daten.Waren[ware].Zutaten)
        {
            var z = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            z.AddChild(Bild(zutat, 30));
            z.AddChild(Text($"{Zahlenformat.Ganz(Haus.ImLager(zutat))}", Haus.ImLager(zutat) < n ? "TischDunkelLageSchlecht" : "TischDunkelText"));
            zutaten.AddChild(z);
        }
        if (W.Daten.Waren[ware].Zutaten.Count > 0) mitte.AddChild(zutaten);
        var bild = Bild(ware, klein ? 80 : 120);
        bild.MouseFilter = MouseFilterEnum.Pass;
        mitte.AddChild(bild);
        mitte.AddChild(Text($"{Zahlenformat.Ganz(Haus.ImLager(ware))}/{Zahlenformat.Ganz(Haus.LagerKapazitaetJeWare)}", Haus.ImLager(ware) >= Haus.LagerKapazitaetJeWare ? "TischDunkelLageSchlecht" : "TischDunkelText"));
        spalte.AddChild(Balken(ware));
        var unten = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        spalte.AddChild(unten);
        foreach (var z in Leute.Where(z => z.Ware == ware)) unten.AddChild(Figur(z, klein ? 48 : 72));
        bank.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && Gewaehlt.Count > 0) Zuteilen(ware);
        };
        bank.TooltipText = Gewaehlt.Count > 0 ? $"Gewählte an {ware} setzen." : "";
        return bank;
    }
}

// ═══ Entwurf B: Gesellentafel – ein Zettel je Arbeiter, die Waren im Regal darunter ═══
public partial class EntwurfGesellentafel : ProduktionEntwurf
{
    protected override Control Inhalt()
    {
        var spalte = new VBoxContainer();
        var wand = Tisch.Mulde();
        wand.ThemeTypeVariation = "TischMuldeHandel";
        wand.SizeFlagsVertical = SizeFlags.ExpandFill;
        spalte.AddChild(wand);
        var zettel = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        wand.AddChild(zettel);
        foreach (var z in Leute) zettel.AddChild(Zettel(z));
        for (var i = Leute.Count; i < Haus.Plaetze; i++) zettel.AddChild(Frei());

        var waren = Waren;
        var regal = new PanelContainer();
        regal.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        regal.AddChild(Flaeche(f =>
        {
            Holz(f, new Rect2(0, 0, f.Size.X, f.Size.Y), new Color(0.8f, 0.72f, 0.65f));
            Holz(f, new Rect2(0, f.Size.Y - 18, f.Size.X, 18), new Color(1.35f, 1.2f, 1f)); // das Brett
        }));
        var faecher = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        regal.AddChild(faecher);
        foreach (var ware in waren) faecher.AddChild(Fach(ware, waren.Count > 4));
        spalte.AddChild(regal);
        return spalte;
    }

    private Control Zettel(ArbeiterZeile z)
    {
        var gewaehlt = Gewaehlt.Contains(z.Nummer);
        var blatt = new PergamentBlatt { CustomMinimumSize = new Vector2(250, 0), MouseFilter = MouseFilterEnum.Stop };
        var steht = Hindernis(z.Ware);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        blatt.AddChild(spalte);
        var zwecke = new Control { CustomMinimumSize = new Vector2(0, 18), MouseFilter = MouseFilterEnum.Ignore };
        zwecke.Draw += () =>
        {
            zwecke.DrawCircle(new Vector2(zwecke.Size.X / 2, 8), 9, new Color(0.45f, 0.12f, 0.08f));
            zwecke.DrawCircle(new Vector2(zwecke.Size.X / 2 - 3, 5), 3, new Color(0.85f, 0.45f, 0.35f));
        };
        spalte.AddChild(zwecke);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.AddChild(Portraet(z, 80));
        spalte.AddChild(mitte);
        spalte.AddChild(Text(Rufname(z), "TischName", HorizontalAlignment.Center));
        var ware = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        ware.AddChild(Bild(z.Ware, 48));
        ware.AddChild(Text(z.Ware, "TischZahl"));
        spalte.AddChild(ware);
        spalte.AddChild(Balken(z.Ware));
        spalte.AddChild(Text(steht is null ? $"{Zahlenformat.Ganz(Fortschritt(z.Ware) * 100)} %" : "steht", "TischSpalte", HorizontalAlignment.Center)); // den Grund nennt nur die Warnung oben
        // Auswahlrand, gezeichnet
        blatt.Draw += () =>
        {
            if (gewaehlt) blatt.DrawRect(new Rect2(2, 2, blatt.Size.X - 4, blatt.Size.Y - 4), FensterStil.Farbe("stern", "TischFenster"), false, 5f);
        };
        blatt.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && !Gewaehlt.Remove(z.Nummer)) Gewaehlt.Add(z.Nummer);
        };
        return blatt;
    }

    private Control Frei()
    {
        var f = new Control { CustomMinimumSize = new Vector2(250, 0) };
        f.Draw += () =>
        {
            f.DrawRect(new Rect2(8, 24, f.Size.X - 16, f.Size.Y - 48), new Color(1, 0.9f, 0.7f, 0.18f), false, 2f);
            f.DrawCircle(new Vector2(f.Size.X / 2, 36), 6, new Color(0.45f, 0.12f, 0.08f));
        };
        var t = Text("freier Platz", "TischDunkelLeise", HorizontalAlignment.Center);
        t.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        f.AddChild(t);
        return f;
    }

    private Control Fach(string ware, bool klein)
    {
        var knopf = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop };
        knopf.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginTop = 8, ContentMarginBottom = 22 });
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        knopf.AddChild(spalte);
        var oben = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        oben.AddChild(Stern(ware));
        var bild = Bild(ware, klein ? 72 : 100);
        bild.MouseFilter = MouseFilterEnum.Pass;
        oben.AddChild(bild);
        oben.AddChild(Text($"{Zahlenformat.Ganz(Haus.ImLager(ware))}", Haus.ImLager(ware) >= Haus.LagerKapazitaetJeWare ? "TischDunkelLageSchlecht" : "TischDunkelName"));
        spalte.AddChild(oben);
        spalte.AddChild(Text(ware, "TischDunkelText", HorizontalAlignment.Center));
        var zutaten = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        foreach (var (zutat, n) in W.Daten.Waren[ware].Zutaten)
        {
            zutaten.AddChild(Bild(zutat, W.Daten.Waren[ware].Zutaten.Count > 3 ? 22 : 28));
            zutaten.AddChild(Text($"{Zahlenformat.Ganz(Haus.ImLager(zutat))}", Haus.ImLager(zutat) < n ? "TischDunkelLageSchlecht" : "TischDunkelLeise"));
        }
        spalte.AddChild(zutaten);
        var g = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        g.AddChild(Gewinn(ware));
        spalte.AddChild(g);
        if (Gewaehlt.Count > 0)
            knopf.Draw += () => knopf.DrawRect(new Rect2(2, 2, knopf.Size.X - 4, knopf.Size.Y - 22), FensterStil.Farbe("stern", "TischFenster"), false, 3f);
        knopf.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && Gewaehlt.Count > 0) Zuteilen(ware);
        };
        return knopf;
    }
}

// ═══ Entwurf C: Fertigungsweg – Vorrat → Werkbank → Regal, eine Ware groß ═══
public partial class EntwurfFertigungsweg : ProduktionEntwurf
{
    protected override Control Inhalt()
    {
        var spalte = new VBoxContainer();
        var wahl = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(wahl);
        foreach (var x in Waren) wahl.AddChild(Reiter(x));
        var ware = Ware ?? Haus.Produkt;
        var weg = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(weg);
        weg.AddChild(Vorrat(ware));
        weg.AddChild(Pfeil(Hindernis(ware) is { } h && h != "Lager voll"));
        weg.AddChild(Werktisch(ware));
        weg.AddChild(Pfeil(Hindernis(ware) == "Lager voll"));
        weg.AddChild(Regal(ware));
        return spalte;
    }

    private Control Reiter(string ware)
    {
        var an = ware == (Ware ?? Haus.Produkt);
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: an));
        knopf.CustomMinimumSize = new Vector2(112, 76);
        knopf.TooltipText = ware;
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        reihe.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bild = Bild(ware, 56);
        bild.MouseFilter = MouseFilterEnum.Ignore;
        reihe.AddChild(bild);
        var zahl = Daran(ware);
        if (ware == Haus.Produkt)
        {
            var stern = new Control { CustomMinimumSize = new Vector2(18, 18), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            stern.Draw += () =>
            {
                var p = new Vector2[10];
                for (var i = 0; i < 10; i++)
                {
                    var a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
                    p[i] = stern.Size / 2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 9 : 4);
                }
                stern.DrawColoredPolygon(p, FensterStil.Farbe("stern", "TischFenster"));
            };
            reihe.AddChild(stern);
        }
        reihe.AddChild(Text(zahl > 0 ? Zahlenformat.Ganz(zahl) : "", "TischDunkelText"));
        knopf.AddChild(reihe);
        knopf.Pressed += () => { Ware = ware; };
        return knopf;
    }

    private Control Vorrat(string ware)
    {
        var mulde = Tisch.Mulde();
        mulde.ThemeTypeVariation = "TischMuldeHandel";
        mulde.CustomMinimumSize = new Vector2(280, 0);
        var spalte = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        mulde.AddChild(spalte);
        spalte.AddChild(Text("Vorrat", "TischDunkelLeise", HorizontalAlignment.Center));
        var zutaten = W.Daten.Waren[ware].Zutaten;
        if (zutaten.Count == 0) spalte.AddChild(Text("braucht nichts", "TischDunkelText", HorizontalAlignment.Center));
        foreach (var (zutat, n) in zutaten)
        {
            var fehlt = Haus.ImLager(zutat) < n;
            var kiste = new PanelContainer();
            kiste.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginTop = 6, ContentMarginBottom = 6, ContentMarginLeft = 10, ContentMarginRight = 10 });
            kiste.AddChild(Flaeche(f =>
            {
                Holz(f, new Rect2(Vector2.Zero, f.Size), new Color(1.2f, 1.05f, 0.9f));
                f.DrawLine(new Vector2(0, f.Size.Y * 0.3f), new Vector2(f.Size.X, f.Size.Y * 0.3f), new Color(0.08f, 0.05f, 0.03f, 0.8f), 2f);
                if (fehlt) f.DrawRect(new Rect2(Vector2.Zero, f.Size), new Color(0.75f, 0.15f, 0.1f), false, 5f);
            }));
            var reihe = new HBoxContainer();
            kiste.AddChild(reihe);
            reihe.AddChild(Bild(zutat, 56));
            var zahlen = new VBoxContainer();
            zahlen.AddChild(Text($"{Zahlenformat.Ganz(Haus.ImLager(zutat))} da", fehlt ? "TischDunkelLageSchlecht" : "TischDunkelName"));
            zahlen.AddChild(Text($"{Zahlenformat.Ganz(n)} je Stück", "TischDunkelText"));
            reihe.AddChild(zahlen);
            spalte.AddChild(kiste);
        }
        return mulde;
    }

    private static Control Pfeil(bool stockt)
    {
        var p = new Control { CustomMinimumSize = new Vector2(44, 0) };
        p.Draw += () =>
        {
            var y = p.Size.Y / 2;
            var farbe = stockt ? new Color(0.75f, 0.15f, 0.1f) : new Color(0.93f, 0.76f, 0.34f);
            p.DrawRect(new Rect2(2, y - 8, 22, 16), farbe);
            p.DrawColoredPolygon(new[] { new Vector2(24, y - 22), new Vector2(42, y), new Vector2(24, y + 22) }, farbe);
            if (stockt)
            {
                p.DrawLine(new Vector2(8, y - 30), new Vector2(34, y + 30), new Color(0.09f, 0.05f, 0.03f), 8f);
                p.DrawLine(new Vector2(8, y - 30), new Vector2(34, y + 30), farbe, 4f);
            }
        };
        return p;
    }

    private Control Werktisch(string ware)
    {
        var tisch = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop };
        tisch.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginTop = 10, ContentMarginBottom = 10, ContentMarginLeft = 10, ContentMarginRight = 10 });
        tisch.AddChild(Flaeche(f => Holz(f, new Rect2(0, 0, f.Size.X, f.Size.Y), new Color(1.3f, 1.15f, 1f))));
        var spalte = new VBoxContainer();
        tisch.AddChild(spalte);
        spalte.AddChild(Text(ware, "TischDunkelName", HorizontalAlignment.Center));
        // Fortschritt als Ring um die Ware
        var ring = new CenterContainer { CustomMinimumSize = new Vector2(0, 200), SizeFlagsVertical = SizeFlags.ExpandFill };
        var anteil = (float)Fortschritt(ware);
        var steht = Daran(ware) > 0 && Hindernis(ware) is not null;
        ring.Draw += () =>
        {
            var m = ring.Size / 2;
            ring.DrawArc(m, 96, 0, Mathf.Tau, 72, new Color(0.08f, 0.05f, 0.03f), 14f, true);
            ring.DrawArc(m, 96, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * anteil, 72, steht ? new Color(0.75f, 0.15f, 0.1f) : new Color(0.93f, 0.66f, 0.23f), 10f, true);
        };
        var bild = Bild(ware, 128);
        ring.AddChild(bild);
        spalte.AddChild(ring);
        var hier = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(hier);
        foreach (var z in Leute.Where(z => z.Ware == ware)) hier.AddChild(Figur(z, 64));
        if (Daran(ware) == 0) hier.AddChild(Text("niemand", "TischDunkelLageSchlecht"));
        var andere = Leute.Where(z => z.Ware != ware).ToList();
        if (andere.Count > 0)
        {
            var bankReihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Modulate = new Color(1, 1, 1, 0.75f) };
            bankReihe.AddChild(Text("anderswo", "TischDunkelLeise"));
            foreach (var z in andere) bankReihe.AddChild(Figur(z, 40));
            spalte.AddChild(bankReihe);
        }
        tisch.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && Gewaehlt.Count > 0) Zuteilen(ware);
        };
        return tisch;
    }

    private Control Regal(string ware)
    {
        var blatt = new PergamentBlatt { CustomMinimumSize = new Vector2(270, 0) };
        var spalte = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        blatt.AddChild(spalte);
        spalte.AddChild(Text("Regal", "TischSpalte", HorizontalAlignment.Center));
        var menge = Haus.ImLager(ware);
        var grenze = Haus.LagerKapazitaetJeWare;
        // Zehn Plätze im Regal, gefüllt nach Bestand (gezeichnet)
        var bretter = new Control { CustomMinimumSize = new Vector2(0, 130) };
        var voll = (int)Math.Ceiling(10.0 * Math.Min(menge, grenze) / Math.Max(1, grenze));
        bretter.Draw += () =>
        {
            var breite = (bretter.Size.X - 10) / 5;
            for (var i = 0; i < 10; i++)
            {
                var r = new Rect2(5 + i % 5 * breite + 4, 8 + i / 5 * 62, breite - 8, 46);
                bretter.DrawRect(r, i < voll ? menge >= grenze ? new Color(0.69f, 0.2f, 0.14f) : new Color(0.62f, 0.42f, 0.18f) : new Color(0.3f, 0.2f, 0.1f, 0.18f));
                bretter.DrawRect(r, new Color(0.14f, 0.09f, 0.05f), false, 2f);
            }
            for (var z = 0; z < 2; z++) bretter.DrawRect(new Rect2(0, 56 + z * 62, bretter.Size.X, 7), new Color(0.3f, 0.19f, 0.1f));
        };
        spalte.AddChild(bretter);
        spalte.AddChild(Text($"{Zahlenformat.Ganz(menge)} / {Zahlenformat.Ganz(grenze)}", "TischName", HorizontalAlignment.Center));
        var preis = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, TooltipText = "Gewinn je Stück" };
        var betrag = Kalkulation.GewinnJeStueck(W, Haus, ware).Gewinn;
        preis.AddChild(Text((betrag >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(betrag)), "TischName"));
        preis.AddChild(Tisch.Muenze());
        preis.AddChild(Text("je Stück", "TischSpalte"));
        spalte.AddChild(preis);
        var unten = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        unten.AddChild(Stern(ware));
        unten.AddChild(Text(Haus.Produkt == ware ? "Hauptware" : "zur Hauptware", "TischZahl"));
        spalte.AddChild(unten);
        return blatt;
    }
}
