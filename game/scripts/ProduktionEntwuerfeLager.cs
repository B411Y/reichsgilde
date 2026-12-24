using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// ENTWÜRFE, nicht verdrahtet: Produktion und Lager in einem Fenster (D bis H, je eine Grundidee, siehe die Dateien
/// <c>ProduktionEntwuerfeLager.*.cs</c>). Gemeinsam: Zuteilen wie in „Die Gilde“ (Arbeiter anklicken, dann die Ware), eine Warnung mit Knopf,
/// Bestand und Platz je Ware. Feste Plätze auf einer Fläche statt Behälter: So bleibt alles an seinem Ort. Gezeichnetes (Haus, Seile, Schrank,
/// Tafeln) ist Platzhalter für gemalte Bilder; die Farben wandern beim Einbau ins Thema.
/// </summary>
public abstract partial class LagerEntwurf : ProduktionEntwurf
{
    private const int KopfAbstand = 6;

    private float _hoehe = 640;

    /// <summary>Weniger Höhe (große Oberfläche): kleinere Bilder.</summary>
    protected bool Eng { get; private set; }

    protected override string Titel => "Werkstatt";

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        if (eng == Eng && Mathf.IsEqualApprox(hoehe, _hoehe)) return;
        (Eng, _hoehe) = (eng, hoehe);
        Bauen();
    }

    /// <summary>Freie Fläche unter der Kopfzeile, ohne Steinrahmen und Abstände.</summary>
    private Vector2 Innen
    {
        get
        {
            var rand = FensterStil.Mass("breite", "TischRahmen") + FensterStil.Mass("abstand", "TischRahmen");
            var breite = Rahmen.CustomMinimumSize.X > 0 ? Rahmen.CustomMinimumSize.X : Mass("breite");
            return new Vector2(breite - 2 * rand, _hoehe - 2 * rand - Mass("kopf") - KopfAbstand);
        }
    }

    protected sealed override Control Inhalt()
    {
        Spalte.AddThemeConstantOverride("separation", KopfAbstand);
        var innen = Innen;
        var flaeche = new Control
        {
            CustomMinimumSize = innen, TextureRepeat = TextureRepeatEnum.Enabled, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Pass,
        };
        Zeichnen(flaeche, innen.X, innen.Y);
        return flaeche;
    }

    protected abstract void Zeichnen(Control f, float b, float h);

    protected override (string Text, string Knopf)? Warnung()
    {
        if (Leute.Count == 0) return ("Niemand arbeitet hier", "Personalbuch");
        // Fährt ein Verwalter, holt er volle Ware selbst ab (wie im Lagerfenster)
        var selbst = W.VerwalterhandelVerboten(Spieler) is not null;
        foreach (var ware in Waren.Where(x => Daran(x) > 0).OrderByDescending(x => x == Haus.Produkt))
            if (Hindernis(ware) is { } grund && (selbst || grund != "Lager voll")) return ($"{grund}: {ware}", "Karren schicken");
        if (selbst && Waren.FirstOrDefault(Voll) is { } volle) return ($"Lager voll: {volle}", "Karren schicken");
        return null;
    }

    // ── Rechnen ─────────────────────────────────────────────────────────────

    protected int Grenze => Haus.LagerKapazitaetJeWare;
    protected int Menge(string ware) => Haus.ImLager(ware);
    protected bool Voll(string ware) => Menge(ware) >= Grenze;
    protected IReadOnlyDictionary<string, int> Rezept(string ware) => W.Daten.Waren[ware].Zutaten;

    /// <summary>Alle Zutaten aller Waren dieses Betriebs, auch eigene Waren (Beschlag, Weingeist), in der Reihenfolge ihres ersten Vorkommens.</summary>
    protected List<string> Zutaten => Waren.SelectMany(w => Rezept(w).Keys).Distinct().ToList();

    /// <summary>Zutaten, die der Betrieb nicht selbst herstellt (die eigenen stehen schon bei den Waren).</summary>
    protected List<string> Rohstoffe => Zutaten.Where(z => !Waren.Contains(z)).ToList();

    /// <summary>Was sonst im Lager liegt (weder Ware noch Zutat).</summary>
    protected List<string> Sonst
    {
        get
        {
            var bekannt = Waren.Concat(Zutaten).ToHashSet();
            return Haus.Lager.Where(x => x.Value > 0 && !bekannt.Contains(x.Key)).Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        }
    }

    /// <summary>Wartet gerade jemand auf diese Zutat?</summary>
    protected bool Gebraucht(string zutat) => Waren.Any(w => Daran(w) > 0 && Rezept(w).TryGetValue(zutat, out var n) && Menge(zutat) < n);

    /// <summary>Reicht der Vorrat für keine Ware, die sie braucht?</summary>
    protected bool Knapp(string zutat) => Waren.Any(w => Rezept(w).TryGetValue(zutat, out var n) && Menge(zutat) < n);

    protected bool Steht(string ware) => Daran(ware) > 0 && Hindernis(ware) is not null;

    protected string? FehlendeZutat(string ware) => Rezept(ware).Where(x => Menge(x.Key) < x.Value).Select(x => x.Key).FirstOrDefault();

    protected double GewinnBetrag(string ware) => Kalkulation.GewinnJeStueck(W, Haus, ware).Gewinn;

    protected static string Zahl(double wert) => Zahlenformat.Ganz(wert);

    protected ArbeiterZeile? ErsterGewaehlte => Leute.FirstOrDefault(z => Gewaehlt.Contains(z.Nummer));

    /// <summary>Die Ware, deren Zutaten hervorgehoben werden: die des gewählten Arbeiters, sonst die angeklickte.</summary>
    protected string Gezeigt => ErsterGewaehlte?.Ware ?? Ware ?? Haus.Produkt;

    protected bool FaehrtAuto => W.VerwalterhandelVerboten(Spieler) is null;

    // ── Farben (beim Einbau ins Thema) ──────────────────────────────────────

    protected static readonly Color Umriss = new(0.09f, 0.055f, 0.03f);
    protected static readonly Color Rot = new(0.72f, 0.16f, 0.11f);
    protected static readonly Color HellRot = new(0.93f, 0.36f, 0.26f);
    protected static readonly Color Messing = new(0.86f, 0.66f, 0.27f);
    protected static readonly Color Linien = new(0.36f, 0.24f, 0.13f);
    protected static readonly Color Gruen = new(0.33f, 0.5f, 0.2f);
    protected static Color Gold => FensterStil.Farbe("stern", "TischFenster");

    protected static Texture2D Pergament => GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/tisch/pergament_mitte.webp");
    protected static Texture2D Steine => GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/tisch/stein_kante_o.webp");

    // ── Zeichnen ────────────────────────────────────────────────────────────

    /// <summary>Ein Vieleck mit Holz- oder Pergamentmaserung, getönt, auf Wunsch mit dunklem Umriss.</summary>
    protected static void Vieleck(CanvasItem c, Vector2[] ecken, Color ton, Texture2D? textur = null, float umriss = 2f, float kachel = 1f)
    {
        textur ??= Eiche;
        var groesse = textur.GetSize() * kachel;
        c.DrawPolygon(ecken, Enumerable.Repeat(ton, ecken.Length).ToArray(), ecken.Select(p => p / groesse).ToArray(), textur);
        if (umriss > 0) c.DrawPolyline(ecken.Append(ecken[0]).ToArray(), Umriss, umriss, true);
    }

    protected static Vector2[] Ecken(Rect2 r) => new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) };

    /// <summary>Holzbrett oder Balken: Maserung, Umriss, oben eine helle Kante, unten Schatten.</summary>
    protected static void Brett(CanvasItem c, Rect2 r, Color ton, float umriss = 2f)
    {
        Vieleck(c, Ecken(r), ton, Eiche, umriss);
        c.DrawLine(r.Position + new Vector2(2, 2), new Vector2(r.End.X - 2, r.Position.Y + 2), new Color(1, 0.88f, 0.66f, 0.28f), 2f);
        c.DrawLine(new Vector2(r.Position.X + 2, r.End.Y - 3), r.End - new Vector2(2, 3), new Color(0, 0, 0, 0.3f), 3f);
    }

    /// <summary>Schraffur wie im Holzschnitt: schräge Striche im Schatten.</summary>
    protected static void Schraffur(CanvasItem c, Rect2 r, float abstand = 7f, float alpha = 0.28f)
    {
        for (var x = -r.Size.Y; x < r.Size.X; x += abstand)
        {
            var a = new Vector2(r.Position.X + Math.Max(x, 0), r.Position.Y + Math.Max(-x, 0));
            var ende = Math.Min(x + r.Size.Y, r.Size.X);
            var b = new Vector2(r.Position.X + ende, r.Position.Y + (ende - x));
            c.DrawLine(a, b, new Color(Umriss, alpha), 1.3f, true);
        }
    }

    /// <summary>Fläche aus Pergament (Putz, Karte, Tuch).</summary>
    protected static void Blatt(CanvasItem c, Rect2 r, Color ton, float umriss = 2f) => Vieleck(c, Ecken(r), ton, Pergament, umriss);

    protected static void Rahmenlinie(CanvasItem c, Rect2 r, Color farbe, float dicke)
    {
        c.DrawRect(r, Umriss, false, dicke + 3f);
        c.DrawRect(r, farbe, false, dicke);
    }

    /// <summary>Ein gezeichnetes rotes Kreuz über einem Bild (fehlt).</summary>
    protected static void Kreuz(CanvasItem c, Vector2 mitte, float r)
    {
        foreach (var (a, b) in new[] { (new Vector2(-r, -r), new Vector2(r, r)), (new Vector2(r, -r), new Vector2(-r, r)) })
        {
            c.DrawLine(mitte + a, mitte + b, Umriss, 6f, true);
            c.DrawLine(mitte + a, mitte + b, HellRot, 3f, true);
        }
    }

    // ── Bausteine ───────────────────────────────────────────────────────────

    /// <summary>Ein Kind an feste Stelle setzen.</summary>
    protected static T Setzen<T>(Control eltern, T kind, Rect2 r) where T : Control
    {
        kind.Position = r.Position;
        kind.Size = r.Size;
        eltern.AddChild(kind);
        return kind;
    }

    /// <summary>Eine gezeichnete Teilfläche, ohne Maus.</summary>
    protected static Control Zeichenfeld(Control eltern, Rect2 r, Action<Control> zeichnen)
    {
        var f = new Control { MouseFilter = MouseFilterEnum.Ignore, TextureRepeat = TextureRepeatEnum.Enabled, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        f.Draw += () => zeichnen(f);
        return Setzen(eltern, f, r);
    }

    /// <summary>Die kleinste verlangbare Größe: Die Textschrift wird einen Punkt größer gezeigt und erreicht so die Mindestgröße.</summary>
    protected const int Kleinste = Schriften.MindestGroesse - Schriften.TextZuschlag;

    /// <summary>
    /// Schrift und Größe, wie das Spiel eine feste Größe zeigt (<see cref="Schriften.Einrichten"/>): ab 20 die Überschriftschrift, darunter die
    /// Textschrift einen Punkt größer. Hier selbst gesetzt, damit das Messen zur Anzeige passt.
    /// </summary>
    private static (Font Schrift, int Groesse) Anzeigeschrift(int groesse) => groesse >= Schriften.UeberschriftAb
        ? (Schriften.Ueberschrift, groesse) : (Schriften.Text, Math.Max(groesse + Schriften.TextZuschlag, Schriften.MindestGroesse));

    /// <summary>Passt der Text in dieser Größe (mit etwas Luft) in die Breite?</summary>
    protected static bool Passt(string text, float breite, int groesse)
    {
        var (schrift, anzeige) = Anzeigeschrift(groesse);
        return schrift.GetStringSize(text, HorizontalAlignment.Left, -1, anzeige).X <= breite - 4;
    }

    /// <summary>
    /// Schrift an fester Stelle. Passt sie nicht in die Breite, wird sie bis zur Mindestgröße kleiner, danach mit „…“ gekürzt.
    /// <paramref name="umbruch"/>: auf zwei Zeilen (lange Namen wie „Blume der Zwietracht“ in schmalen Fächern).
    /// </summary>
    protected static Label Schild(Control eltern, string text, string art, Rect2 r, HorizontalAlignment lage = HorizontalAlignment.Left, int groesse = 0, Color? farbe = null, bool umbruch = false)
    {
        var thema = FensterStil.Thema;
        var soll = groesse > 0 ? groesse : thema.HasFontSize("font_size", art) ? thema.GetFontSize("font_size", art) : 18;
        var ist = soll;
        while (!umbruch && ist > Kleinste && !Passt(text, r.Size.X, ist)) ist--;
        var label = new Label
        {
            Text = text, ThemeTypeVariation = art, HorizontalAlignment = lage, VerticalAlignment = VerticalAlignment.Center, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = umbruch ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        if (umbruch) label.AddThemeConstantOverride("line_spacing", -3);
        var (schrift, anzeige) = Anzeigeschrift(ist);
        label.AddThemeFontOverride("font", schrift);
        label.AddThemeFontSizeOverride("font_size", anzeige);
        if (farbe is { } fa) label.AddThemeColorOverride("font_color", fa);
        return Setzen(eltern, label, r);
    }

    protected Warenbild Warenplatz(Control eltern, string ware, Vector2 ort, int seite)
    {
        var bild = Bild(ware, seite);
        return Setzen(eltern, bild, new Rect2(ort, new Vector2(seite, seite)));
    }

    /// <summary>Die fehlende Zutat als Bild mit kleinem rotem Kreuz unten rechts.</summary>
    protected void Fehlzutat(Control eltern, string zutat, Vector2 ort, int seite)
    {
        Warenplatz(eltern, zutat, ort, seite);
        var eck = seite * 0.62f;
        Zeichenfeld(eltern, new Rect2(ort + new Vector2(seite - eck * 0.6f, seite - eck * 0.6f), new Vector2(eck, eck)), c => Kreuz(c, c.Size / 2, c.Size.X * 0.3f));
    }

    protected static void Siegel(Control eltern, Vector2 ort, int seite = 34)
    {
        var siegel = Tisch.Siegel();
        siegel.CustomMinimumSize = new Vector2(seite, seite);
        Setzen(eltern, siegel, new Rect2(ort, new Vector2(seite, seite)));
    }

    protected ProgressBar Vorratsbalken(Control eltern, string ware, Rect2 r) => Setzen(eltern, new ProgressBar
    {
        ThemeTypeVariation = Voll(ware) ? "TischBalkenVoll" : "TischBalken", ShowPercentage = false, MaxValue = Grenze, Value = Math.Min(Menge(ware), Grenze),
        MouseFilter = MouseFilterEnum.Ignore,
    }, r);

    /// <summary>Fortschritt am angefangenen Stück; rot, wenn die Arbeit ruht.</summary>
    protected ProgressBar Stueckbalken(Control eltern, string ware, Rect2 r) => Setzen(eltern, new ProgressBar
    {
        ThemeTypeVariation = Steht(ware) ? "TischBalkenVoll" : "TischBalken", ShowPercentage = false, MaxValue = 1, Step = 0.001,
        Value = Steht(ware) ? 1 : Fortschritt(ware), MouseFilter = MouseFilterEnum.Ignore, TooltipText = "Stück in Arbeit",
    }, r);

    /// <summary>Gewinn je Stück mit Münze, rechtsbündig in <paramref name="r"/>; <paramref name="hell"/>: auf Pergament.</summary>
    protected void Gewinnschild(Control eltern, string ware, Rect2 r, bool hell = false, HorizontalAlignment lage = HorizontalAlignment.Right, int groesse = 0)
    {
        var betrag = GewinnBetrag(ware);
        var reihe = new HBoxContainer
        {
            MouseFilter = MouseFilterEnum.Pass, TooltipText = "Gewinn je Stück",
            Alignment = lage == HorizontalAlignment.Right ? BoxContainer.AlignmentMode.End : lage == HorizontalAlignment.Center ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin,
        };
        reihe.AddThemeConstantOverride("separation", 3);
        var art = hell ? betrag >= 0 ? "TischLageGut" : "TischLageSchlecht" : betrag >= 0 ? "TischDunkelLageGut" : "TischDunkelLageSchlecht";
        var zahl = new Label { Text = (betrag >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(betrag)), ThemeTypeVariation = art, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        if (hell || groesse > 0) zahl.AddThemeFontSizeOverride("font_size", groesse > 0 ? groesse : 18);
        reihe.AddChild(zahl);
        reihe.AddChild(Tisch.Muenze());
        Setzen(eltern, reihe, r);
    }

    /// <summary>Ein Stern zum Wählen der Hauptware, in gewünschter Größe.</summary>
    protected Button Hauptstern(Control eltern, string ware, Vector2 ort, int seite)
    {
        var stern = Stern(ware);
        stern.CustomMinimumSize = new Vector2(seite, seite);
        return Setzen(eltern, stern, new Rect2(ort, new Vector2(seite, seite)));
    }

    /// <summary>Ein Arbeiter als anklickbares Porträt; gewählt mit Goldrand, verletzt grau.</summary>
    protected Button Arbeiterkopf(Control eltern, ArbeiterZeile z, Vector2 ort, int seite)
    {
        var gewaehlt = Gewaehlt.Contains(z.Nummer);
        var knopf = Tisch.NurTastenfokus(new Button { FocusMode = FocusModeEnum.All });
        foreach (var zustand in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
            knopf.AddThemeStyleboxOverride(zustand, new StyleBoxEmpty());
        var verletzt = z.FaelltAusBis is not null;
        knopf.TooltipText = $"{z.Name}, {z.Arbeitskraft}\nArbeitet an: {z.Ware}\nLaune {Zahl(z.Laune)} · Tempo {Zahl(z.TempoFaktor * 100)} %" + (verletzt ? "\nVerletzt: fehlt heute." : "");
        knopf.Draw += () =>
        {
            var r = new Rect2(Vector2.Zero, knopf.Size);
            knopf.DrawRect(r, Umriss);
            knopf.DrawRect(r.Grow(-1.5f), gewaehlt ? Gold : new Color(0.55f, 0.4f, 0.22f), false, gewaehlt ? 3f : 2f);
        };
        var bild = Portraet(z, seite);
        bild.Position = new Vector2(3, 3);
        bild.Size = new Vector2(seite, seite);
        if (verletzt) bild.Modulate = new Color(0.45f, 0.45f, 0.45f);
        knopf.AddChild(bild);
        knopf.Pressed += () => { if (!Gewaehlt.Remove(z.Nummer)) Gewaehlt.Add(z.Nummer); };
        return Setzen(eltern, knopf, new Rect2(ort, new Vector2(seite + 6, seite + 6)));
    }

    /// <summary>Anklickbares Feld einer Ware: gewählte Arbeiter hierher setzen, sonst die Ware ansehen.</summary>
    protected Control Zielfeld(Control eltern, string ware, Rect2 r, Action<Control>? zeichnen = null)
    {
        var z = new Control { MouseFilter = MouseFilterEnum.Stop, TextureRepeat = TextureRepeatEnum.Enabled, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        if (zeichnen is not null) z.Draw += () => zeichnen(z);
        z.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            if (Gewaehlt.Count > 0) Zuteilen(ware); else Ware = ware;
        };
        z.TooltipText = Gewaehlt.Count > 0 ? $"Gewählte an {ware} setzen." : "";
        return Setzen(eltern, z, r);
    }

    /// <summary>
    /// „Karren schicken“ wie in Markt und Lager: Ein freier Karren am Haus fährt zum Markt, mit voller Ware zum Verkaufen oder leer zum
    /// Einkaufen fehlender Zutaten. Hervorgehoben, wenn gerade eines davon ansteht.
    /// </summary>
    protected Button KarrenKnopf(Control eltern, Rect2 r) => Setzen(eltern, KarrenKnopfNeu(), r);

    private Button KarrenKnopfNeu()
    {
        var frei = Enumerable.Range(0, Haus.Karren.Count).Any(i => Haus.Karren[i].Zustand == KarrenZustand.AmBetrieb
            && Haus.Karren[i].StandortVon(W) == Haus && W.KarrenBefehlVerboten(Spieler, Haus, i) is null);
        var anlass = Waren.Any(Voll) || Zutaten.Any(Gebraucht);
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("Karren schicken", haupt: frei && anlass && Warnung()?.Knopf != "Karren schicken"));
        knopf.Disabled = !frei;
        knopf.TooltipText = frei ? "Karrenfahrt zum Markt vorbereiten." : "Kein freier Karren dieses Betriebs steht hier bereit.";
        return knopf;
    }

    /// <summary>Für Entwürfe ohne Karrenplatz: ein schlichter Knopf im Kopf, solange die Warnung ihn nicht schon bringt.</summary>
    protected void KarrenImKopf(HBoxContainer kopf)
    {
        if (Warnung()?.Knopf == "Karren schicken") return;
        var knopf = KarrenKnopfNeu();
        knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        kopf.AddChild(knopf);
    }

    /// <summary>„Regale“: was sie bringen und kosten; gekauft: nur noch der Hinweis.</summary>
    protected void Regale(Control eltern, Rect2 r, bool mitBild = true, bool kurz = false)
    {
        var stueck = W.Werkstaetten.Baum(Haus).Stuecke.FirstOrDefault(e => e.Kennung == "Regale");
        if (stueck is null) return;
        var plus = W.Werkstaetten.Daten?.Stueck(Haus.Artdaten.Beruf, "Regale")?.Wirkung.LagerPlus ?? 0;
        if (stueck.Zustand == Baumzustand.Gekauft)
        {
            Schild(eltern, $"Regale: +{Zahl(plus)}", "TischDunkelLeise", r, HorizontalAlignment.Center);
            return;
        }
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: false));
        knopf.Disabled = stueck.Verboten is not null;
        knopf.TooltipText = stueck.Verboten is { } grund ? $"Gesperrt: {grund}" : $"{stueck.Name}: {stueck.Wirkung}";
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        reihe.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        reihe.AddThemeConstantOverride("separation", 6);
        if (mitBild)
        {
            var bild = new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://assets/oberflaeche/icons/einrichtung_regale.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(30, 30), TextureFilter = TextureFilterEnum.LinearWithMipmaps,
                SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
            };
            reihe.AddChild(bild);
        }
        reihe.AddChild(Text(kurz ? $"+{Zahl(plus)}" : $"Regale +{Zahl(plus)}", "TischDunkelText"));
        reihe.AddChild(Text(Zahl(stueck.Preis), "TischBetrag"));
        reihe.AddChild(Tisch.Muenze());
        knopf.AddChild(reihe);
        knopf.Pressed += () => UiHilfe.Befehlen(Sim, Spieler, new EinrichtungKaufen(Haus.Name, "Regale"), this, _ => { });
        Setzen(eltern, knopf, r);
    }

    /// <summary>Platz je Ware als Steinplakette.</summary>
    protected void Platzschild(Control eltern, Vector2 ort)
    {
        var p = Tisch.Plakette("Je Ware", Zahl(Grenze));
        p.TooltipText = "So viele Stück jeder Ware passen ins Lager. Ist es voll, ruht die Arbeit an der Ware.";
        p.Position = ort;
        eltern.AddChild(p);
    }
}
