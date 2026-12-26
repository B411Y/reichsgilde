using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Reiter „Karrenhof“: die Karren dieses Betriebs (Geleit und Nachtfahrt im Umland, verkaufen) und neue Karren kaufen.</summary>
public partial class KarrenTischAnzeige
{
    private ScrollContainer? _hofRolle;
    private int _hofStand;

    private void HofBauen(Stadtwirtschaft w, Betrieb b)
    {
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        _leib.AddChild(rolle);
        _hofRolle = rolle;
        rolle.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, _hofStand); // ein Kauf baut neu, die Ansicht bleibt stehen
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        spalte.AddThemeConstantOverride("separation", KMass("warenluecke"));
        rolle.AddChild(spalte);

        // Wache und Geldleihe haben nichts zu fahren
        var ohneKarren = (w.Wache.IstWachbetrieb(b) || w.Bank.IstBankbetrieb(b)) && b.Karren.Count == 0;
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", KMass("warenluecke"));
        spalte.AddChild(kopf);
        kopf.AddChild(Schrift("Karren dieses Betriebs", "KarrenName"));
        var hoechst = w.Daten.Logistik.HoechstKarren(b.Ort);
        kopf.AddChild(Schrift(hoechst is { } n ? $"{Zahlenformat.Ganz(b.Karren.Count)} von {Zahlenformat.Ganz(n)}" : Zahlenformat.Ganz(b.Karren.Count), "TischDunkelLeise"));
        kopf.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        // Karren, die von selbst fahren: der Handelsauftrag steht im Marktfenster
        if (w.Daten.Handel is not null && b.Karren.Count > 0 && w.VerwalterhandelVerboten(_spieler!) is null)
        {
            var handel = Tisch.NurTastenfokus(Tisch.Knopf("Handel am Markt …"));
            handel.Pressed += () => HandelGewuenscht?.Invoke(b, null);
            kopf.AddChild(handel);
        }
        if (ohneKarren)
        {
            var kein = Schrift("Keine Karren", "KarrenGross", zentriert: true);
            kein.TooltipText = "Die Wache hat ihren Wachplan, die Geldleihe fährt nicht.";
            spalte.AddChild(kein);
            return;
        }
        var karren = new GridContainer { Columns = Math.Max(1, (int)(Rahmen.CustomMinimumSize.X / (KMass("hof_spalte") + KMass("warenluecke")))) };
        karren.AddThemeConstantOverride("h_separation", KMass("luecke"));
        karren.AddThemeConstantOverride("v_separation", KMass("luecke"));
        spalte.AddChild(karren);
        for (var i = 0; i < b.Karren.Count; i++) karren.AddChild(Hofkarte(w, b, i));
        if (b.Karren.Count == 0) spalte.AddChild(Schrift("Noch kein Karren.", "TischDunkelLeise"));

        spalte.AddChild(Schrift("Neuen Karren kaufen", "KarrenName"));
        var kauf = new HBoxContainer();
        kauf.AddThemeConstantOverride("separation", KMass("luecke"));
        spalte.AddChild(kauf);
        foreach (var (typ, daten) in w.Daten.Logistik.Karren.OrderBy(k => k.Value.Preis)) kauf.AddChild(Kaufkarte(w, b, typ, daten));
    }

    private Control Hofkarte(Stadtwirtschaft w, Betrieb b, int nummer)
    {
        var karren = b.Karren[nummer];
        var karte = Tisch.Mulde();
        karte.CustomMinimumSize = new Vector2(KMass("hof_spalte"), 0);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", KMass("luecke"));
        karte.AddChild(spalte);
        var name = Schrift(karren.Name, "KarrenName", zentriert: true);
        name.ClipText = true;
        name.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
        name.TooltipText = $"{karren.Name}: einer der Karren dieses Betriebs.";
        spalte.AddChild(name);
        var bildreihe = new HBoxContainer();
        spalte.AddChild(bildreihe);
        bildreihe.AddChild(KarrenBildchen(karren, KMass("hof_bild")));
        var zustand = Schrift(karren.ZustandText(_simulation!.Zeit), karren.Unterwegs ? "KarrenHinweis" : "TischDunkelText");
        zustand.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        zustand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zustand.CustomMinimumSize = new Vector2(KMass("zustand_breite"), 0);
        zustand.TooltipText = "Zustand des Karrens: wartet, ist unterwegs oder auf dem Rückweg.";
        bildreihe.AddChild(zustand);
        _zeitlich.Add(() => Setzen(zustand, karren.ZustandText(_simulation!.Zeit)));

        if (b.Ort == Arbeitsort.Umland)
        {
            var zeile = new HBoxContainer();
            spalte.AddChild(zeile);
            zeile.AddChild(Schrift("Geleit", "TischDunkelLeise"));
            var verdeckt = new VBoxContainer { Visible = false };
            spalte.AddChild(verdeckt);
            var geleit = new Geleitwahl(zeile, verdeckt, w, stufe => Umstellen(b, karren, nr => new EskorteWaehlen(b.Name, nr, stufe)));
            geleit.Liste.FitToLongestItem = false;
            geleit.Liste.ClipText = true;
            geleit.Anzeigen(w, Geleitvorschau.Lesen(w, b.Konto, Geleitladung.Betriebsfahrt(w, karren)), karren.Eskorte);
            var nachts = new CheckBox { ThemeTypeVariation = "KarrenHaken", Text = "nachts fahren", FocusMode = FocusModeEnum.None, ButtonPressed = karren.NachtsFahren };
            nachts.Toggled += an => Umstellen(b, karren, nr => new NachtfahrtErlauben(b.Name, nr, an));
            nachts.TooltipText = "Auch in der Dunklen Nacht ins Umland fahren (doppeltes Überfallrisiko)" + (w.Daten.Logistik.Tore is { } tore
                ? $". {Zahlenformat.Ganz(tore.Torgeld)} {w.Daten.Allgemein.Waehrung} Torgeld je Durchfahrt nach Torschluss ({tore.SchliessenUm} Uhr). Ohne Erlaubnis wartet der Karren bis zum Morgen vor dem Tor."
                : "");
            spalte.AddChild(nachts);
            if (karren.Unterwegs)
            {
                geleit.Liste.Disabled = nachts.Disabled = true;
                geleit.Liste.TooltipText = nachts.TooltipText = $"{karren.Name} ist unterwegs: Geleit und Nachtfahrt lassen sich erst am Ziel ändern.";
            }
        }
        else name.TooltipText += "\n" + Geleitvorschau.Stadt;

        var erloes = Zahlenformat.Ganz(w.KarrenErloes(karren));
        var waehrung = w.Daten.Allgemein.Waehrung;
        var grund = w.KarrenVerkaufVerboten(_spieler!, b, nummer);
        // Mit Ladung, die nicht ins Lager passt, gäbe es Überbestand: gesperrt, bis Platz ist
        var lager = karren.StandortVon(w) ?? b;
        if (grund is null && Karrenrechnung.OhnePlatz(lager, karren) is { Count: > 0 } rest)
            grund = $"Erst Platz im Lager von {lager.Name} schaffen: {Posten(rest)} passen nicht hinein.";
        var tipp = grund ?? (karren.Startkarren
                       ? $"{karren.Name} abgeben: Startausstattung, bringt nichts. Geht nur, solange der Karren am Betrieb steht."
                       : $"{erloes} {waehrung} ({Zahlenformat.Ganz(w.Daten.Logistik.KarrenVerkaufAnteil * 100)} % des Kaufpreises). Geht nur, solange der Karren am Betrieb steht.") +
                   (karren.Vormerkung is not null ? " Der vorgemerkte Auftrag verfällt." : "");
        var verkaufen = Geldknopf(karren.Startkarren ? "Abgeben" : $"Verkaufen {erloes}", !karren.Startkarren, haupt: false);
        verkaufen.Disabled = grund is not null || _wartetVerkauf.Contains(karren);
        verkaufen.TooltipText = tipp;
        verkaufen.Pressed += () =>
        {
            // Ein zweiter Klick vor der Antwort verkauft nichts
            var nr = Nummer(b, karren);
            if (nr < 0 || !_wartetVerkauf.Add(karren)) return;
            verkaufen.Disabled = true;
            Befehlen(new KarrenVerkaufen(b.Name, nr), beantwortet: () => _wartetVerkauf.Remove(karren));
        };
        spalte.AddChild(verkaufen);
        return karte;
    }

    private readonly HashSet<Karren> _wartetVerkauf = new(); // Verkauf gesendet, Antwort steht aus

    private static int Nummer(Betrieb b, Karren karren)
    {
        for (var i = 0; i < b.Karren.Count; i++)
            if (b.Karren[i] == karren) return i;
        return -1;
    }

    /// <summary>Geleit und Nachtfahrt nur am stehenden Karren; die Nummer und der Zustand werden beim Senden geprüft.</summary>
    private void Umstellen(Betrieb b, Karren karren, Func<int, Befehl> befehl)
    {
        var nr = Nummer(b, karren);
        if (nr < 0) return;
        if (karren.Unterwegs) { Abbruch($"{karren.Name} ist losgefahren."); (_struktur, _sofort) = ("", true); }
        else Befehlen(befehl(nr));
    }

    private Control Kaufkarte(Stadtwirtschaft w, Betrieb b, string typ, KarrenDaten daten)
    {
        var karte = Tisch.Mulde();
        karte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", KMass("warenluecke"));
        karte.AddChild(reihe);
        reihe.AddChild(new TextureRect
        {
            Texture = FensterStil.Thema.GetIcon(daten.Sorten > 1 ? "pferdekarren" : "handkarren", "TischBild"),
            CustomMinimumSize = new Vector2(KMass("hof_bild"), KMass("hof_bild")), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        reihe.AddChild(spalte);
        var name = Schrift(typ, "KarrenName");
        name.ClipText = true;
        name.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
        spalte.AddChild(name);
        var flaechen = Schrift($"{UiHilfe.Anzahl(daten.Sorten, "Ladefläche", "Ladeflächen")} zu {Zahlenformat.Ganz(daten.KapazitaetJeSorte)} Stück", "TischDunkelLeise");
        flaechen.ClipText = true;
        flaechen.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
        spalte.AddChild(flaechen);
        // Höchstzahl aus dem Kern; fehlt Geld, ist gesperrt und der Fehlbetrag steht im Hinweis (wie in der früheren Tafel)
        var grenze = w.KarrenKaufVerboten(b);
        var fehlt = daten.Preis - _spieler!.Vermoegen;
        var kaufen = Geldknopf($"Kaufen {Zahlenformat.Ganz(daten.Preis)}", true, haupt: true);
        kaufen.Disabled = grenze is not null || fehlt > 0;
        kaufen.TooltipText = grenze ?? (fehlt > 0 ? $"Dafür fehlen {Zahlenformat.Ganz(Math.Ceiling(fehlt))} {w.Daten.Allgemein.Waehrung}." : "");
        kaufen.Pressed += () => Befehlen(new KarrenKaufen(b.Name, typ));
        spalte.AddChild(kaufen);
        return karte;
    }

    /// <summary>Knopf mit Beschriftung und Münze dahinter.</summary>
    private Button Geldknopf(string text, bool muenze, bool haupt)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt));
        knopf.CustomMinimumSize = new Vector2(0, KMass("quadrat"));
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        inhalt.AddChild(new Label { Text = text, ThemeTypeVariation = "TischDunkelText", MouseFilter = MouseFilterEnum.Ignore });
        if (muenze)
        {
            var m = Tisch.Muenze();
            m.MouseFilter = MouseFilterEnum.Ignore;
            inhalt.AddChild(m);
        }
        knopf.AddChild(inhalt);
        return knopf;
    }
}
