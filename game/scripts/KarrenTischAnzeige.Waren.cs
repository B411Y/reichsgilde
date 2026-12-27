using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Die Warenplätze (auf dem Karren, im Lager, am Markt) und die rechte Seite.</summary>
public partial class KarrenTischAnzeige
{
    private ScrollContainer? _warenRolle;

    private static bool MarktOffen(Stadtwirtschaft w) =>
        w.Daten.Handel is not { } h || w.Uhr.UhrzeitInMinuten >= h.MarktVon * 60 && w.Uhr.UhrzeitInMinuten < h.MarktBis * 60;

    /// <summary>Ein Warenplatz im Raster: gemaltes Bild, Stückzahl, daneben (mit <paramref name="hoechst"/>) der Balken. Ware null: leer.</summary>
    private static Control Platz(Stadtwirtschaft w, string? ware, int menge, int hoechst, int seite, string leer = "", bool zahl = true)
    {
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        reihe.AddThemeConstantOverride("separation", KMass("balken_luecke"));
        var halter = new Control { CustomMinimumSize = new Vector2(seite, seite), MouseFilter = MouseFilterEnum.Pass, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        reihe.AddChild(halter);
        if (ware is null)
        {
            var frei = new PanelContainer { ThemeTypeVariation = "KarrenFrei", MouseFilter = MouseFilterEnum.Ignore };
            frei.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            if (leer.Length > 0)
            {
                var wort = Schrift(leer, "TischDunkelLeise", zentriert: true);
                wort.MouseFilter = MouseFilterEnum.Ignore;
                frei.AddChild(wort);
            }
            halter.AddChild(frei);
            reihe.AddChild(new Control { CustomMinimumSize = new Vector2(hoechst > 0 ? KMass("balken") : 0, 0), MouseFilter = MouseFilterEnum.Ignore });
            return reihe;
        }
        var bild = new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Seite = seite, MouseFilter = MouseFilterEnum.Pass };
        bild.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        halter.AddChild(bild);
        if (zahl)
        {
            var marke = new PanelContainer { ThemeTypeVariation = "KarrenZahl", MouseFilter = MouseFilterEnum.Ignore };
            marke.AddChild(new Label { Text = Zahlenformat.Ganz(menge), ThemeTypeVariation = "KarrenStueck", MouseFilter = MouseFilterEnum.Ignore });
            marke.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
            (marke.GrowHorizontal, marke.GrowVertical) = (GrowDirection.Begin, GrowDirection.Begin);
            halter.AddChild(marke);
        }
        if (hoechst > 0) reihe.AddChild(new Karrenbalken(menge, hoechst, KMass("balken"), seite));
        return reihe;
    }

    /// <summary>Eine Ladefläche im aufgeklappten Karren: ziehbar, Rechtsklick fragt die Menge.</summary>
    private Control KarrenPlatz(Stadtwirtschaft w, Karrenrechnung.Eintrag e, string? ware, int menge)
    {
        var platz = Platz(w, ware, menge, e.Karren.Daten.KapazitaetJeSorte, KMass("kachel"), "frei");
        if (ware is null) return platz;
        var quelle = e.Karren.Zustand == KarrenZustand.AmMarkt ? Quelle.KarrenAmMarkt : Quelle.Karren;
        var tun = quelle == Quelle.Karren ? "abladen" : "verkaufen";
        var ziehbar = !e.Karren.Unterwegs && w.KarrenBefehlVerboten(_spieler!, e.Heimat, e.Nr) is null;
        Kachel(platz, ware, ziehbar ? new Zug(quelle, ware, e.Karren, null, menge) : null,
            $"{Zahlenformat.Ganz(menge)} {ware} auf {e.Karren.Name}" + (ziehbar ? $"\nZiehen oder Rechtsklick: {tun}." : "\nNur ansehen: Der Karren ist unterwegs."));
        return platz;
    }

    private static Control KleinerPlatz(Stadtwirtschaft w, string? ware, int menge, int hoechst)
    {
        var seite = KMass("klein");
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddThemeConstantOverride("separation", KMass("eng"));
        var halter = new Control { CustomMinimumSize = new Vector2(seite, seite), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        reihe.AddChild(halter);
        Control inhalt = ware is null
            ? new PanelContainer { ThemeTypeVariation = "KarrenFrei" }
            : new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Seite = seite };
        inhalt.MouseFilter = MouseFilterEnum.Ignore;
        inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        halter.AddChild(inhalt);
        if (ware is not null) reihe.AddChild(new Karrenbalken(menge, hoechst, KMass("klein_balken"), seite) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        else reihe.AddChild(new Control { CustomMinimumSize = new Vector2(KMass("klein_balken"), 0), MouseFilter = MouseFilterEnum.Ignore });
        return reihe;
    }

    /// <summary>Tooltip, Ziehen und Rechtsklick auf das Bild eines Warenplatzes.</summary>
    private void Kachel(Control platz, string ware, Zug? zug, string tipp)
    {
        var bild = platz.GetChild<Control>(0).GetChildren().OfType<Warenbild>().First();
        bild.TooltipText = tipp;
        if (zug is null) return;
        Ziehbar(bild, zug);
        bild.GuiInput += ereignis =>
        {
            if (ereignis is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                MengeFragen(zug);
                bild.AcceptEvent();
            }
        };
    }

    private Control RechtsBauen(Stadtwirtschaft w)
    {
        var mulde = Tisch.Mulde();
        mulde.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        spalte.AddThemeConstantOverride("separation", KMass("luecke"));
        mulde.AddChild(spalte);
        var e = Karrenrechnung.Meine(w, _spieler!).FirstOrDefault(x => x.Karren == _karren);
        if (e is null) KeinKarren(spalte);
        else if (e.Karren.Unterwegs) FahrtZeigen(spalte, e);
        else if (e.Karren.Zustand == KarrenZustand.AmMarkt)
        {
            MarktZeigen(w, spalte, e);
            Ablegeziel(mulde, z => ZielMarkt(w, z), null);
        }
        else if (e.Karren.StandortVon(w) is { } lager)
        {
            LagerZeigen(w, spalte, lager);
            Ablegeziel(mulde, z => ZielLager(w, z, lager), null);
        }
        return mulde;
    }

    private void KeinKarren(VBoxContainer spalte)
    {
        var mitte = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(mitte);
        mitte.AddChild(Schrift("Kein Karren", "KarrenGross", zentriert: true));
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("Karrenhof", haupt: true));
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        knopf.Pressed += () => { Tooltips.SchliessenAus(this); (_reiter, _struktur, _sofort) = (Hof, "", true); };
        mitte.AddChild(knopf);
    }

    private void FahrtZeigen(VBoxContainer spalte, Karrenrechnung.Eintrag e)
    {
        var mitte = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        mitte.AddThemeConstantOverride("separation", KMass("warenluecke"));
        spalte.AddChild(mitte);
        var bild = KarrenBildchen(e.Karren, KMass("unterwegs_bild"));
        bild.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        mitte.AddChild(bild);
        var stand = e.Karren.ZustandText(_simulation!.Zeit);
        var gross = Schrift(char.ToUpperInvariant(stand[0]) + stand[1..], "KarrenGross", zentriert: true);
        gross.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        mitte.AddChild(gross);
        _zeitlich.Add(() =>
        {
            var neu = e.Karren.ZustandText(_simulation!.Zeit);
            Setzen(gross, char.ToUpperInvariant(neu[0]) + neu[1..]);
        });
        mitte.AddChild(Schrift($"{e.Karren.Name} ist unterwegs –\nBefehle erst, wenn er am Ziel steht.", "TischDunkelText", zentriert: true));
        mitte.AddChild(Schrift("Hier gibt es solange kein Lager: nur ansehen.", "TischDunkelLeise", zentriert: true));
    }

    private void RechtsKopf(VBoxContainer spalte, string titel, string angabe)
    {
        var kopf = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        spalte.AddChild(kopf);
        var name = Schrift(titel, "KarrenName");
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        kopf.AddChild(name);
        kopf.AddChild(Schrift(angabe, "TischDunkelLeise"));
    }

    private GridContainer Raster(VBoxContainer spalte)
    {
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        spalte.AddChild(rolle);
        _warenRolle = rolle;
        var raster = new GridContainer { Columns = KMass("spalten"), SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        raster.AddThemeConstantOverride("h_separation", KMass("warenluecke"));
        raster.AddThemeConstantOverride("v_separation", KMass("luecke"));
        rolle.AddChild(raster);
        return raster;
    }

    /// <summary>Leere Plätze nur in Reihen, die ganz zu sehen sind – keine angeschnittene Reihe ohne Waren (bei 1280).</summary>
    private void LeerplaetzeKappen(GridContainer raster, List<Control> leere, int belegt)
    {
        if (leere.Count == 0 || raster.GetParent() is not ScrollContainer rolle) return;
        void Kappen()
        {
            if (!IsInstanceValid(leere[0]) || rolle.Size.Y <= 0) return;
            var luecke = raster.GetThemeConstant("v_separation");
            var reihen = (int)((rolle.Size.Y + luecke) / (leere[0].GetCombinedMinimumSize().Y + luecke));
            for (var i = 0; i < leere.Count; i++) leere[i].Visible = belegt + i < reihen * raster.Columns;
        }
        rolle.Resized += Kappen;
        Callable.From(Kappen).CallDeferred();
    }

    private static VBoxContainer Ware(Control platz, string name, int seite)
    {
        // Expand: die Spalten teilen sich die Breite des Rasters, rechts bleibt keine Lücke
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ShrinkCenter | SizeFlags.Expand };
        spalte.AddThemeConstantOverride("separation", 0);
        spalte.AddChild(platz);
        var wort = Schrift(name, "KarrenStueck", zentriert: true);
        wort.ClipText = true;
        wort.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        wort.CustomMinimumSize = new Vector2(seite + KMass("balken"), 0);
        spalte.AddChild(wort);
        return spalte;
    }

    private static void Hinweis(VBoxContainer spalte, string text)
    {
        var hinweis = Schrift(text, "TischDunkelLeise");
        hinweis.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        hinweis.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
        spalte.AddChild(hinweis);
    }

    private void LagerZeigen(Stadtwirtschaft w, VBoxContainer spalte, Betrieb lager)
    {
        var waren = lager.Lager.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).ToList();
        RechtsKopf(spalte, $"Lager · {lager.Name}",
            $"{Zahlenformat.Ganz(waren.Sum(x => x.Value))} Stück · je Ware höchstens {Zahlenformat.Ganz(lager.LagerKapazitaetJeWare)}");
        var raster = Raster(spalte);
        var seite = KMass("kachel");
        foreach (var (ware, menge) in waren)
        {
            var platz = Platz(w, ware, menge, lager.LagerKapazitaetJeWare, seite);
            Kachel(platz, ware, new Zug(Quelle.Lager, ware, null, lager, menge), $"{ware}: {Zahlenformat.Ganz(menge)} im Lager\nZiehen oder Rechtsklick: aufladen.");
            raster.AddChild(Ware(platz, ware, seite));
        }
        var leere = new List<Control>();
        for (var i = waren.Count; i < KMass("plaetze"); i++)
        {
            var frei = Ware(Platz(w, null, 0, 1, seite), " ", seite);
            raster.AddChild(frei);
            leere.Add(frei);
        }
        LeerplaetzeKappen(raster, leere, waren.Count);
        Hinweis(spalte, "Ziehen: so viel, wie in den Karren passt. Zurückziehen lädt ab. Rechtsklick: Menge wählen.");
    }

    private void MarktZeigen(Stadtwirtschaft w, VBoxContainer spalte, Karrenrechnung.Eintrag e)
    {
        var offen = MarktOffen(w);
        var stunden = w.Daten.Handel is { } h ? $"{h.MarktVon} bis {h.MarktBis} Uhr" : "";
        RechtsKopf(spalte, e.Karren.ZielHafen ? "Hafenwaren" : "Marktwaren", stunden.Length == 0 ? "" : offen ? $"Markt offen {stunden}" : $"Markt geschlossen ({stunden})");
        var raster = Raster(spalte);
        var seite = KMass("kachel");
        var angeboten = w.Markt.Staende.Select(s => s.Ware).ToHashSet();
        foreach (var ware in Marktrechnung.Liste(w.Daten).SelectMany(g => g.Waren).Where(angeboten.Contains))
        {
            var platz = Platz(w, ware, 0, 0, seite, zahl: false);
            Kachel(platz, ware, new Zug(Quelle.Markt, ware, null, null, 0), $"{ware}\nZiehen oder Rechtsklick: auf den Karren kaufen (mit Rückfrage).");
            var block = Ware(platz, ware, seite);
            var preis = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            preis.AddThemeConstantOverride("separation", KMass("eng"));
            preis.AddChild(Schrift($"ab {Zahlenformat.Kommazahl(w.KarrenKaufpreis(ware, 1))}", "KarrenPreis"));
            preis.AddChild(Tisch.Muenze());
            block.AddChild(preis);
            raster.AddChild(block);
        }
        Hinweis(spalte, "Auf den Karren ziehen kauft, hierher ziehen verkauft – mit Rückfrage. Jedes gekaufte Stück treibt den Preis. Verkauf abzüglich Steuer.");
    }
}
