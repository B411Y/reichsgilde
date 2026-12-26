using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Waren ziehen: Quellen, Ziele und was beim Loslassen geschieht. Die Zeit läuft dabei weiter – darum wird jedes Mal gegen den jetzigen Stand
/// geprüft, und ein Ziehen, dessen Voraussetzung wegfällt, bricht sofort mit Grund ab.
/// </summary>
public partial class KarrenTischAnzeige
{
    private enum Quelle { Lager, Karren, KarrenAmMarkt, Markt }

    private enum Art { Laden, Abladen, Kaufen, Verkaufen }

    /// <summary>Was angefasst wurde. <see cref="Menge"/>: Bestand des angefassten Platzes (beim Markt 0).</summary>
    private sealed record Zug(Quelle Quelle, string Ware, Karren? Karren, Betrieb? Lager, int Menge);

    private sealed record Vorgang(Art Art, Karren Karren, string Ware, Betrieb? Lager, int Gewaehlt);

    private sealed record Grund(string Titel, params string[] Zeilen);

    private Zug? _zug;
    private Label? _zugText;
    private readonly List<(Control Flaeche, Func<Zug, Vorgang?> Ziel, Karren? Karren)> _zielflaechen = new();
    private readonly Dictionary<Control, Color> _marken = new();
    private readonly HashSet<Control> _mitRahmen = new();

    private void Ziehbar(Control quelle, Zug zug) =>
        quelle.SetDragForwarding(Callable.From((Vector2 _) => Nehmen(quelle, zug)), new Callable(), new Callable());

    private Variant Nehmen(Control quelle, Zug zug)
    {
        if (_simulation?.Wirtschaft is not { } w) return default;
        if (Quellenfehler(w, zug) is { } grund)
        {
            Abbruch(grund);
            return default;
        }
        _zug = zug;
        Tooltips.SchliessenAus(this); // auch festgeheftete: Sie lägen über den Zielen
        Tooltips.ZiehenOhneHinweise = true;
        quelle.SetDragPreview(Mitgezogen(w, zug));
        Markieren();
        return 1;
    }

    /// <summary>Das Bild unter dem Zeiger mit einer Zeile, was beim Loslassen auf den gewählten Karren bzw. das Lager geschähe.</summary>
    private Control Mitgezogen(Stadtwirtschaft w, Zug zug)
    {
        var halter = new Control { Theme = FensterStil.Thema, MouseFilter = MouseFilterEnum.Ignore };
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        halter.AddChild(reihe);
        var seite = KMass("ziehbild");
        reihe.Position = new Vector2(-seite / 2f, -seite / 2f);
        reihe.AddChild(new Warenbild(zug.Ware, Warenwertigkeit.Stufe(w.Daten, zug.Ware), gross: false) { Seite = seite, MouseFilter = MouseFilterEnum.Ignore });
        var tafel = new PanelContainer { ThemeTypeVariation = "TischAufklapp", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkEnd };
        tafel.SetMeta(FensterStil.Stoff, FensterStil.Pergament);
        _zugText = new Label { ThemeTypeVariation = "KarrenBlattFett", MouseFilter = MouseFilterEnum.Ignore };
        tafel.AddChild(_zugText);
        reihe.AddChild(tafel);
        ZugTextSetzen(w);
        return halter;
    }

    private void ZugTextSetzen(Stadtwirtschaft w)
    {
        if (_zug is not { } zug || _zugText is null || !IsInstanceValid(_zugText)) return;
        // Vorschau nach dem Ziel unter der Maus (auch ein anderer als der gewählte Karren); über keinem Ziel steht nur die Ware
        var vorgang = VorgangUnterMaus(zug);
        var text = zug.Ware;
        if (vorgang is not null && Pruefen(w, vorgang, null, geld: false, out var menge) is null)
        {
            var was = $"{Zahlenformat.Ganz(menge)} {zug.Ware}";
            var geld = w.Daten.Allgemein.Waehrung;
            text = vorgang.Art switch
            {
                Art.Laden => $"{was} aufladen\n{Zahlenformat.Ganz(zug.Lager!.ImLager(zug.Ware) - menge)} bleiben im Lager",
                Art.Abladen => $"{was} abladen\n{Zahlenformat.Ganz(vorgang.Karren.Ladung.GetValueOrDefault(zug.Ware) - menge)} bleiben auf dem Karren",
                Art.Kaufen => $"{was} kaufen\nfür {Zahlenformat.Kommazahl(w.KarrenKaufpreis(zug.Ware, menge))} {geld}",
                _ => $"{was} verkaufen\nfür {Zahlenformat.Kommazahl(w.KarrenHandelBarerloes(vorgang.Karren, zug.Ware, menge))} {geld}",
            };
        }
        Setzen(_zugText, text);
    }

    private Vorgang? VorgangUnterMaus(Zug zug)
    {
        foreach (var (flaeche, ziel, _) in _zielflaechen)
            if (IsInstanceValid(flaeche) && flaeche.IsVisibleInTree() && UnterMaus(flaeche) && ziel(zug) is { } vorgang)
                return vorgang;
        return null;
    }

    /// <summary>Liegt die Maus auf diesem Stück – und nicht nur auf dem weggerollten Teil einer Liste?</summary>
    private static bool UnterMaus(Control flaeche)
    {
        var maus = flaeche.GetGlobalMousePosition();
        for (Node? n = flaeche; n is Control c; n = n.GetParent())
            if ((c == flaeche || c is ScrollContainer) && !c.GetGlobalRect().HasPoint(maus)) return false;
        return true;
    }

    private void Ablegeziel(Control flaeche, Func<Zug, Vorgang?> ziel, Karren? karren)
    {
        _zielflaechen.Add((flaeche, ziel, karren));
        flaeche.SetDragForwarding(
            new Callable(),
            Callable.From((Vector2 _, Variant _) => _zug is { } z && ziel(z) is not null),
            Callable.From((Vector2 _, Variant _) => Abgelegt(ziel)));
        if (_mitRahmen.Add(flaeche))
        {
            flaeche.Draw += () =>
            {
                if (_marken.TryGetValue(flaeche, out var farbe)) flaeche.DrawRect(new Rect2(Vector2.Zero, flaeche.Size).Grow(-1), farbe, false, 2);
            };
            flaeche.TreeExited += () => { _mitRahmen.Remove(flaeche); _marken.Remove(flaeche); };
        }
    }

    private Vorgang? ZielKarren(Stadtwirtschaft w, Zug z, Karrenrechnung.Eintrag e) => z.Quelle switch
    {
        Quelle.Lager when !e.Karren.Unterwegs && e.Karren.Zustand == KarrenZustand.AmBetrieb && e.Karren.StandortVon(w) == z.Lager =>
            new Vorgang(Art.Laden, e.Karren, z.Ware, z.Lager, 0),
        Quelle.Markt when e.Karren.Zustand == KarrenZustand.AmMarkt && e.Karren.ZielHafen == (_karren?.ZielHafen ?? false) =>
            new Vorgang(Art.Kaufen, e.Karren, z.Ware, null, 0),
        _ => null,
    };

    private static Vorgang? ZielLager(Stadtwirtschaft w, Zug z, Betrieb lager) =>
        z.Quelle == Quelle.Karren && z.Karren!.StandortVon(w) == lager ? new Vorgang(Art.Abladen, z.Karren, z.Ware, lager, z.Menge) : null;

    private static Vorgang? ZielMarkt(Stadtwirtschaft w, Zug z) =>
        z.Quelle == Quelle.KarrenAmMarkt ? new Vorgang(Art.Verkaufen, z.Karren!, z.Ware, null, z.Menge) : null;

    private void Markieren()
    {
        _marken.Clear();
        foreach (var (flaeche, ziel, karren) in _zielflaechen)
        {
            if (!IsInstanceValid(flaeche) || _zug is not { } z) continue;
            var passt = ziel(z) is not null;
            if (passt) _marken[flaeche] = KFarbe(karren == _karren && karren is not null ? "ziel_wahl" : "ziel");
            // Der Karren, von dem gezogen wird, bleibt hell; alle anderen, auf die nichts gezogen werden kann, werden gedämpft
            else if (karren is not null && karren != z.Karren && karren != _karren) flaeche.Modulate = KFarbe("gedaempft");
            flaeche.QueueRedraw();
        }
    }

    private void Entmarkieren()
    {
        _marken.Clear();
        foreach (var (flaeche, _, _) in _zielflaechen)
            if (IsInstanceValid(flaeche))
            {
                flaeche.Modulate = Colors.White;
                flaeche.QueueRedraw();
            }
    }

    private void Abgelegt(Func<Zug, Vorgang?> ziel)
    {
        if (_zug is not { } z || _simulation?.Wirtschaft is not { } w || ziel(z) is not { } vorgang) return;
        _zug = null;
        if (Pruefen(w, vorgang, null, geld: true, out var menge) is { } grund) Abbruch(grund);
        else Ausfuehren(vorgang, menge);
    }

    /// <summary>Laden und Abladen sofort; Kauf und Verkauf am Markt erst nach Rückfrage.</summary>
    private void Ausfuehren(Vorgang v, int menge)
    {
        if (_simulation?.Wirtschaft is not { } w || Eintrag(w, v.Karren) is not { } e) return;
        var waren = new Dictionary<string, int> { [v.Ware] = menge };
        if (v.Art == Art.Laden) Befehlen(new KarrenBeladen(e.Heimat.Name, e.Nr, waren));
        else if (v.Art == Art.Abladen) Befehlen(new KarrenAbladen(e.Heimat.Name, e.Nr, waren));
        else Rueckfrage(v, menge);
    }

    private Karrenrechnung.Eintrag? Eintrag(Stadtwirtschaft w, Karren k) => Karrenrechnung.Meine(w, _spieler!).FirstOrDefault(e => e.Karren == k);

    private static Grund Abgebrochen(params string[] zeilen) => new("Abgebrochen", zeilen);

    /// <summary>
    /// Geht dieser Vorgang jetzt? Null: ja, <paramref name="menge"/> ist dann die Stückzahl (<paramref name="wunsch"/>, ohne ihn so viel, wie
    /// passt). <paramref name="geld"/>: beim Kauf auch die Kasse prüfen. Die Sperrgründe kommen aus dem Kern; das volle Lager prüft bisher nur
    /// das Fenster (der Kern lädt über die Höchstmenge ab, Entscheidung 26.12.).
    /// </summary>
    private Grund? Pruefen(Stadtwirtschaft w, Vorgang v, int? wunsch, bool geld, out int menge)
    {
        menge = 0;
        if (Eintrag(w, v.Karren) is not { } e) return Abgebrochen("Der Karren ist nicht mehr da.");
        var k = e.Karren;
        if (w.KarrenBefehlVerboten(_spieler!, e.Heimat, e.Nr) is { } gesperrt) return Abgebrochen(gesperrt);
        var passend = 0;
        switch (v.Art)
        {
            case Art.Laden:
            case Art.Abladen:
                if (v.Lager is not { } lager || k.Zustand != KarrenZustand.AmBetrieb || k.StandortVon(w) != lager)
                    return Abgebrochen($"{k.Name} steht nicht mehr an {v.Lager?.Name ?? "diesem Betrieb"}.");
                if (v.Art == Art.Laden)
                {
                    if (lager.ImLager(v.Ware) == 0) return Abgebrochen($"Im Lager von {lager.Name} liegt keine Ware „{v.Ware}“ mehr.");
                    passend = Karrenrechnung.Lademenge(lager, k, v.Ware);
                    if (passend == 0)
                        return Abgebrochen(w.KarrenBeladenVerboten(_spieler!, e.Heimat, e.Nr, new Dictionary<string, int> { [v.Ware] = 1 }) ?? $"Auf {k.Name} passt nichts mehr.");
                }
                else
                {
                    if (k.Ladung.GetValueOrDefault(v.Ware) == 0) return Abgebrochen($"{k.Name} hat keine Ware „{v.Ware}“ mehr geladen.");
                    passend = Karrenrechnung.Abladmenge(lager, k, v.Ware, v.Gewaehlt);
                    if (passend == 0)
                        return Abgebrochen($"Das Lager von {lager.Name} ist für „{v.Ware}“ voll: {Zahlenformat.Ganz(lager.ImLager(v.Ware))} von {Zahlenformat.Ganz(lager.LagerKapazitaetJeWare)}.");
                }
                break;
            case Art.Kaufen:
            case Art.Verkaufen:
                if (v.Art == Art.Kaufen) passend = Marktrechnung.Platz(k, v.Ware);
                else passend = Math.Min(v.Gewaehlt, k.Ladung.GetValueOrDefault(v.Ware));
                if (passend <= 0 && v.Art == Art.Verkaufen) return Abgebrochen($"{k.Name} hat keine Ware „{v.Ware}“ mehr geladen.");
                var probe = new Dictionary<string, int> { [v.Ware] = Math.Max(1, wunsch ?? passend) };
                var leer = new Dictionary<string, int>();
                var kauf = v.Art == Art.Kaufen;
                var verboten = w.KarrenHandelnVerboten(_spieler!, e.Heimat, e.Nr, kauf ? leer : probe, kauf ? probe : leer);
                var stueck = wunsch ?? passend;
                var zuTeuer = kauf && stueck > 0 && w.KarrenKaufpreis(v.Ware, stueck) > _spieler!.Vermoegen;
                if (geld && zuTeuer)
                    return new Grund("Nicht genug Geld", $"{Zahlenformat.Ganz(stueck)} {v.Ware} kosten {Zahlenformat.Kommazahl(w.KarrenKaufpreis(v.Ware, stueck))} {w.Daten.Allgemein.Waehrung}.",
                        $"In der Kasse: {Zahlenformat.Kommazahl(_spieler!.Vermoegen)} {w.Daten.Allgemein.Waehrung}.", "Es wurde nichts gekauft.");
                // Die Geldmeldung des Kerns gilt hier nicht, solange nur die Menge gefragt wird
                if (verboten is not null && !zuTeuer) return Abgebrochen(verboten);
                if (passend <= 0) return Abgebrochen($"Auf {k.Name} passt nichts mehr.");
                break;
        }
        if (wunsch is { } n)
        {
            if (n > passend) return Abgebrochen($"Jetzt gehen nur noch {Zahlenformat.Ganz(passend)} {v.Ware}.");
            menge = n;
        }
        else menge = passend;
        return null;
    }

    /// <summary>Warum das laufende Ziehen nicht mehr gilt – oder null.</summary>
    private Grund? Quellenfehler(Stadtwirtschaft w, Zug z)
    {
        var karren = z.Karren ?? _karren;
        if (karren is null || Eintrag(w, karren) is null) return Abgebrochen("Der Karren ist nicht mehr da.");
        if (karren.Unterwegs) return Abgebrochen($"{karren.Name} ist losgefahren.");
        var amMarkt = z.Quelle is Quelle.Markt or Quelle.KarrenAmMarkt;
        if (amMarkt != (karren.Zustand == KarrenZustand.AmMarkt)) return Abgebrochen($"{karren.Name} steht nicht mehr dort.");
        if (amMarkt && !MarktOffen(w) && w.Daten.Handel is { } h) return Abgebrochen($"Der Markt hat geschlossen. Er hat von {h.MarktVon} bis {h.MarktBis} Uhr offen.");
        if (z.Quelle == Quelle.Lager)
        {
            if (karren.StandortVon(w) != z.Lager) return Abgebrochen($"{karren.Name} steht nicht mehr an {z.Lager!.Name}.");
            if (z.Lager!.ImLager(z.Ware) == 0) return Abgebrochen($"Im Lager von {z.Lager.Name} liegt keine Ware „{z.Ware}“ mehr.");
        }
        if (z.Quelle is Quelle.Karren or Quelle.KarrenAmMarkt && karren.Ladung.GetValueOrDefault(z.Ware) == 0)
            return Abgebrochen($"{karren.Name} hat keine Ware „{z.Ware}“ mehr geladen.");
        return null;
    }

    private void ZugPruefen()
    {
        if (_zug is not { } z || _simulation?.Wirtschaft is not { } w) return;
        if (!GetViewport().GuiIsDragging()) { ZugBeendet(); return; }
        if (Quellenfehler(w, z) is { } grund)
        {
            ZugAbbrechen(null);
            Abbruch(grund);
        }
        else ZugTextSetzen(w);
    }

    private void ZugAbbrechen(string? meldung)
    {
        _zug = null;
        Tooltips.ZiehenOhneHinweise = false;
        if (IsInsideTree() && GetViewport().GuiIsDragging()) GetViewport().GuiCancelDrag();
        Entmarkieren();
        if (meldung is not null) Gemeldet?.Invoke(meldung);
    }

    private void ZugBeendet()
    {
        if (_zug is null && _marken.Count == 0 && _zielflaechen.All(z => !IsInstanceValid(z.Flaeche) || z.Flaeche.Modulate == Colors.White)) return;
        _zug = null;
        Entmarkieren();
        _sofort = true;
    }
}
