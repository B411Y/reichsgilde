using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Die Fahrtleiste: Ziel (Liste oder im Bild), Geleit, zurück zum Betrieb, losschicken – und die Ladung aus „Karren schicken“.</summary>
public partial class KarrenTischAnzeige
{
    private string? _ziel;
    private bool _hafen;
    private string? _eskorte;
    private bool _imBild;
    private readonly Frachtmerker _merker = new();
    private (Geleitwahl Liste, List<Karrenrechnung.Eintrag> Wahl, Label Umland)? _geleit;

    private (string Schluessel, string? Ware, int Menge)? _fracht { get => _merker.Fracht; set => _merker.Fracht = value; }
    private Karren? _frachtKarren; // für wen die Fracht gedacht ist – der Karren selbst, der Schlüssel im Merker veraltet beim Verkauf

    /// <summary>Die Wahl des Ziels im Bild beginnt (true) oder endet (false) – für die Stadtansicht.</summary>
    public event Action<bool>? ZielWahlImBild;

    /// <summary>Das Ziel der Fahrt kam aus dem Bild oder der Liste: Betriebsname, null = Markt; zweiter Wert: Hafen.</summary>
    public event Action<string?, bool>? ZielGewaehlt;

    /// <summary>Die Stadtansicht hat ein Gebäude angeklickt: Ziel setzen (null = Markt).</summary>
    public void ZielSetzen(string? betrieb, bool hafen = false)
    {
        ZielVorgeben(betrieb, hafen);
        ImBildBeenden();
        ZielGewaehlt?.Invoke(_ziel, _hafen);
    }

    /// <summary>Das Ziel aus der Wahl im Bild setzen, wenn das Fenster gerade zu ist (die Hauptszene öffnet es danach wieder).</summary>
    public void ZielVorgeben(string? betrieb, bool hafen = false)
    {
        (_ziel, _hafen) = (betrieb, hafen && betrieb is null);
        (_struktur, _sofort) = ("", true);
    }

    /// <summary>Die Wahl im Bild endete ohne Ziel (Esc, nicht möglich): der Knopf zeigt wieder „Ziel im Bild wählen“.</summary>
    public void ImBildAbgebrochen()
    {
        _imBild = false;
        (_struktur, _sofort) = ("", true);
    }

    /// <summary>
    /// „Karren schicken“ aus dem Werkstattfenster: Ziel Markt, dieser Karren angekreuzt. Bei voller Ware ist die Ladung vorgeschlagen (geladen wird
    /// erst beim Losschicken); ohne <paramref name="ware"/> fährt er, wie er ist. Ziel und Ladung bleiben änderbar.
    /// </summary>
    public void Vorbereiten(Betrieb b, int nr, string? ware = null, int menge = 0)
    {
        var schluessel = $"{b.Name}#{nr}";
        _frachtKarren = nr >= 0 && nr < b.Karren.Count ? b.Karren[nr] : null;
        if (_frachtKarren is { } karren) Vorwaehlen(karren);
        (_ziel, _hafen) = (null, false);
        _merker.Vorbereiten(schluessel, ware, menge);
    }

    /// <summary>Nach „Ziel im Bild wählen“ geht das Fenster drinnen gleich wieder auf: die vorgeschlagene Ladung bleibt.</summary>
    public void NachBildwahlOeffnen() => _merker.Behalten();

    private void ImBildBeenden()
    {
        if (!_imBild) return;
        _imBild = false;
        ZielWahlImBild?.Invoke(false);
    }

    /// <summary>Gemerktes Ziel auf den heutigen Stand: Gibt es den Betrieb nicht mehr, gilt „Markt“. (Die Karren merkt das Fenster selbst.)</summary>
    private void GemerktesNachfuehren(Stadtwirtschaft w)
    {
        _ziel = w.BetriebMitName(_ziel) is { InDerStadt: true } ziel && ziel.Konto == _spieler ? ziel.Name : null;
        if (_ziel is not null || !w.Schiffahrt.KarrenZumHafen) _hafen = false;
    }

    private void FahrenBauen(Stadtwirtschaft w, Betrieb b, (int Liste, int Waren) rollen)
    {
        var inhalt = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        inhalt.AddThemeConstantOverride("separation", KMass("warenluecke"));
        _leib.AddChild(inhalt);
        inhalt.AddChild(ListeBauen(w, b));
        inhalt.AddChild(RechtsBauen(w));
        _listenRolle!.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, rollen.Liste);
        _warenRolle?.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, rollen.Waren);
        GewaehltenZeigen();

        var alle = Karrenrechnung.Meine(w, _spieler!);
        var wahl = alle.Where(e => _gewaehlt.Contains(e.Karren)).ToList();
        FrachtZeile(w, wahl);
        var umland = Schrift("", "TischDunkelLeise");
        umland.ClipText = true;
        umland.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        umland.CustomMinimumSize = new Vector2(100, 0);
        umland.Visible = false;
        _leib.AddChild(umland);
        Leiste(w, b, wahl, umland);
    }

    private void Leiste(Stadtwirtschaft w, Betrieb b, List<Karrenrechnung.Eintrag> wahl, Label umland)
    {
        var mulde = Tisch.Mulde();
        mulde.CustomMinimumSize = new Vector2(0, KMass("fahrtleiste"));
        _leib.AddChild(mulde);
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", KMass("luecke"));
        mulde.AddChild(zeile);
        var anzahl = Schrift(wahl.Count == 0 ? "Keiner gewählt" : $"{Zahlenformat.Ganz(wahl.Count)} Karren gewählt", "TischDunkelText");
        anzahl.TooltipText = string.Join("\n", wahl.Select(e => $"{e.Karren.Name} ({e.Heimat.Name})"));
        zeile.AddChild(anzahl);
        zeile.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        zeile.AddChild(Schrift("Ziel", "TischDunkelLeise"));
        var ziele = new OptionButton
        {
            FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(KMass("ziel"), 0), FitToLongestItem = false, ClipText = true,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var namen = new List<(string? Betrieb, bool Hafen)> { (null, false) };
        ziele.AddItem("Markt");
        if (w.Schiffahrt.KarrenZumHafen)
        {
            namen.Add((null, true));
            ziele.AddItem(w.Schiffahrt.HafenOffen ? "Hafen" : "Hafen zu");
            if (!w.Schiffahrt.HafenOffen) ziele.SetItemTooltip(1, "Hafen zu (Winter oder Eis). Karren fahren erst wieder hin, wenn der Hafen offen ist.");
        }
        foreach (var x in w.Betriebe.Where(x => x.Konto == _spieler && x.InDerStadt).OrderBy(x => x == b ? 0 : 1).ThenBy(x => x.Name, StringComparer.Ordinal))
        {
            namen.Add((x.Name, false));
            ziele.AddItem(x.Name + (x == b ? " (hier)" : ""));
        }
        ziele.Select(Math.Max(0, namen.IndexOf((_ziel, _hafen))));
        ziele.TooltipText = ziele.GetItemText(ziele.Selected);
        ziele.ItemSelected += i =>
        {
            (_ziel, _hafen) = namen[(int)i];
            (_struktur, _sofort) = ("", true);
            ZielGewaehlt?.Invoke(_ziel, _hafen);
        };
        zeile.AddChild(ziele);
        var bild = Tisch.NurTastenfokus(Tisch.Knopf(_imBild ? "Abbrechen" : "Ziel im Bild wählen"));
        bild.TooltipText = _imBild ? "Gebäude anklicken …" : "Das Ziel in der Stadt anklicken: den Markt oder einen eigenen Betrieb.";
        bild.Pressed += () =>
        {
            _imBild = !_imBild;
            (_struktur, _sofort) = ("", true);
            ZielWahlImBild?.Invoke(_imBild);
        };
        zeile.AddChild(bild);

        zeile.AddChild(Schrift("Geleit", "TischDunkelLeise"));
        var verdeckt = new VBoxContainer { Visible = false }; // der Hinweis der Geleitwahl steht im Tooltip der Liste
        mulde.AddChild(verdeckt);
        var geleit = new Geleitwahl(zeile, verdeckt, w, name => { _eskorte = name; (_struktur, _sofort) = ("", true); });
        geleit.Liste.SizeFlagsHorizontal = SizeFlags.Fill;
        geleit.Liste.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        geleit.Liste.CustomMinimumSize = new Vector2(KMass("geleit"), 0);
        geleit.Liste.FitToLongestItem = false;
        geleit.Liste.ClipText = true;
        _geleit = (geleit, wahl, umland);
        GeleitAnzeigen();
        _zeitlich.Add(GeleitAnzeigen);

        var gruppen = wahl.GroupBy(e => e.Heimat).ToList();
        var eskorte = EskorteWahl(w, wahl);
        string? Grund(Func<IGrouping<Betrieb, Karrenrechnung.Eintrag>, string?> pruefung) =>
            wahl.Count == 0 ? "Erst Karren ankreuzen." : gruppen.Select(pruefung).FirstOrDefault(g => g is not null);

        var zurueckGrund = Grund(g => w.KarrenLosschickenVerboten(_spieler!, g.Key, g.Select(e => e.Nr).ToList(), g.Key.Name, eskorte));
        var zurueck = Tisch.NurTastenfokus(Tisch.Knopf("Zurück zum Betrieb"));
        zurueck.Disabled = zurueckGrund is not null;
        zurueck.TooltipText = zurueckGrund ?? "Zurück zum Heimatbetrieb.";
        zurueck.Pressed += () =>
        {
            foreach (var g in JetztJeBetrieb(wahl.Select(e => e.Karren).ToList()))
                Befehlen(new KarrenZurueck(g.Key.Name, g.Select(e => e.Nr).ToList(), eskorte, g.Select(e => e.Karren.Kennung).ToList()));
            _gewaehlt.Clear();
            _karren = null; // der nächste Karren bekommt Rahmen und Häkchen
        };
        zeile.AddChild(zurueck);

        var losGrund = Grund(g => w.KarrenLosschickenVerboten(_spieler!, g.Key, g.Select(e => e.Nr).ToList(), _ziel, eskorte, _hafen));
        var los = Tisch.NurTastenfokus(Tisch.Knopf("Losschicken", haupt: true));
        los.Disabled = losGrund is not null;
        los.TooltipText = losGrund ?? "Am Ziel wartet der Karren auf den nächsten Befehl.";
        los.Pressed += () => Losschicken(wahl, eskorte);
        zeile.AddChild(los);
        // Sperren können sich auch ohne Neuaufbau ändern (Tageszeit, Tor, Wetter)
        _zeitlich.Add(() =>
        {
            if (_simulation?.Wirtschaft is not { } jetzt || !IsInstanceValid(los)) return;
            var da = Karrenrechnung.Von(jetzt, _spieler!, wahl.Select(e => e.Karren).ToList()).GroupBy(e => e.Heimat).ToList();
            void Sperre(Button knopf, string? ziel, bool hafen, string frei)
            {
                var grund = da.Count == 0 ? "Erst Karren ankreuzen."
                    : da.Select(g => jetzt.KarrenLosschickenVerboten(_spieler!, g.Key, g.Select(e => e.Nr).ToList(), ziel ?? (knopf == zurueck ? g.Key.Name : null), eskorte, hafen))
                        .FirstOrDefault(x => x is not null);
                knopf.Disabled = grund is not null;
                knopf.TooltipText = grund ?? frei;
            }
            Sperre(zurueck, null, false, "Zurück zum Heimatbetrieb.");
            Sperre(los, _ziel, _hafen, "Am Ziel wartet der Karren auf den nächsten Befehl.");
        });
    }

    private void Losschicken(List<Karrenrechnung.Eintrag> wahl, string? eskorte)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var (karren, ziel, hafen) = (wahl.Select(e => e.Karren).ToList(), _ziel, _hafen);
        // Die Nummern gelten erst beim Senden: nach dem Laden kann ein Karren verkauft sein
        void Los()
        {
            foreach (var g in JetztJeBetrieb(karren)) Befehlen(new KarrenLosschicken(g.Key.Name, g.Select(e => e.Nr).ToList(), ziel, eskorte, hafen, g.Select(e => e.Karren.Kennung).ToList()));
        }
        // Erst laden, dann losfahren; wird das Laden abgelehnt, bleibt der Karren stehen
        if (FrachtKarren(w, Karrenrechnung.Von(w, _spieler!, karren)) is { } f && FrachtMenge(f) is > 0 and var menge)
            Befehlen(new KarrenBeladen(f.Karren.Heimat.Name, f.Karren.Nr, new Dictionary<string, int> { [_fracht!.Value.Ware!] = menge }, f.Karren.Karren.Kennung), Los);
        else Los();
        _gewaehlt.Clear();
        _autoHaken = null;
        _karren = null; // der nächste Karren bekommt Rahmen und Häkchen
    }

    private List<IGrouping<Betrieb, Karrenrechnung.Eintrag>> JetztJeBetrieb(IReadOnlyCollection<Karren> karren) =>
        _simulation?.Wirtschaft is { } w ? Karrenrechnung.Von(w, _spieler!, karren).GroupBy(e => e.Heimat).ToList() : new();

    private string? EskorteWahl(Stadtwirtschaft w, List<Karrenrechnung.Eintrag> wahl) => _eskorte ?? wahl.FirstOrDefault()?.Karren.Eskorte;

    /// <summary>Viermal je Sekunde: Preise, Tagesphase und Wache können wechseln, während das Fenster offen ist.</summary>
    private void GeleitAnzeigen()
    {
        if (_geleit is not { } geleit || _simulation?.Wirtschaft is not { } w || _spieler is null || !IsInstanceValid(geleit.Umland)) return;
        var ziel = _ziel is null ? null : w.BetriebMitName(_ziel);
        var ladung = new Geleitladung();
        var fracht = FrachtKarren(w, geleit.Wahl);
        foreach (var e in geleit.Wahl)
        {
            var geplant = fracht is { } f && f.Karren.Karren == e.Karren ? FrachtMenge(f) : 0;
            ladung = ladung.Dazu(w, e.Karren, ziel?.Ort == Arbeitsort.Umland || e.Karren.StandortVon(w)?.Ort == Arbeitsort.Umland,
                geplant > 0 ? _fracht!.Value.Ware : null, geplant);
        }
        var stand = Geleitvorschau.Lesen(w, _spieler, ladung);
        var wahl = EskorteWahl(w, geleit.Wahl);
        geleit.Liste.Anzeigen(w, stand, wahl, geleit.Wahl.Count > 0);
        // Im schmalen Feld nur Name und Lohn; Risiko und Verlust stehen in der Liste und im Tooltip
        if (geleit.Wahl.Count > 0)
        {
            var (liste, stufe) = (geleit.Liste.Liste, geleit.Liste.Gewaehlt);
            liste.Text = stand.Kurz(w.Daten.Logistik, stufe, w.Daten.Allgemein.Waehrung);
            var (voll, tipp) = stand.Zeile(w.Daten.Logistik, stufe, w.Daten.Allgemein.Waehrung);
            liste.TooltipText = voll + "\n" + tipp;
        }
        // Ins Umland steht das Risiko lesbar über der Leiste, nicht nur in der schmalen Liste
        var umland = ladung.Umland && geleit.Wahl.Count > 0;
        geleit.Umland.Visible = umland;
        if (umland)
        {
            var name = wahl is not null && w.Daten.Logistik.Eskorten.ContainsKey(wahl) ? wahl : geleit.Liste.Liste.GetItemText(Math.Max(0, geleit.Liste.Liste.Selected));
            Setzen(geleit.Umland, "Geleit " + (w.Daten.Logistik.Eskorten.ContainsKey(name) ? stand.Zeile(w.Daten.Logistik, name, w.Daten.Allgemein.Waehrung).Text : name));
            geleit.Umland.TooltipText = stand.Hinweis();
        }
    }

    /// <summary>Der angekreuzte Karren, für den die Fracht gedacht ist, mit dem Lager, an dem er steht – oder null.</summary>
    private (Karrenrechnung.Eintrag Karren, Betrieb Lager)? FrachtKarren(Stadtwirtschaft w, List<Karrenrechnung.Eintrag> wahl) =>
        _fracht is not null && wahl.FirstOrDefault(e => e.Karren == _frachtKarren) is { Karren.Zustand: KarrenZustand.AmBetrieb } e
        && e.Karren.StandortVon(w) is { } lager ? (e, lager) : null;

    /// <summary>Wie viel von der vorgeschlagenen Ware jetzt wirklich geladen würde.</summary>
    private int FrachtMenge((Karrenrechnung.Eintrag Karren, Betrieb Lager) f) =>
        _fracht is { Ware: { } ware, Menge: var menge } ? Math.Min(menge, Karrenrechnung.Lademenge(f.Lager, f.Karren.Karren, ware)) : 0;

    private void FrachtZeile(Stadtwirtschaft w, List<Karrenrechnung.Eintrag> wahl)
    {
        if (FrachtKarren(w, wahl) is not { } f) return;
        var (schluessel, ware, _) = _fracht!.Value;
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", KMass("luecke"));
        _leib.AddChild(zeile);
        zeile.AddChild(Schrift($"Beim Losschicken auf {f.Karren.Karren.Name} laden:", "TischDunkelText"));
        var liste = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(KMass("ziel"), 0) };
        var waren = f.Lager.Lager.Where(x => x.Value > 0).Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        liste.AddItem("nichts");
        foreach (var x in waren) liste.AddItem(x);
        liste.Select(ware is null ? 0 : waren.IndexOf(ware) + 1);
        void Setze(string? neu, int menge)
        {
            _fracht = (schluessel, neu, menge);
            (_struktur, _sofort) = ("", true);
        }
        liste.ItemSelected += i =>
        {
            var neu = i == 0 ? null : waren[(int)i - 1];
            Setze(neu, neu is null ? 0 : Karrenrechnung.Lademenge(f.Lager, f.Karren.Karren, neu));
        };
        zeile.AddChild(liste);
        if (ware is null) return;
        var stueck = FrachtMenge(f);
        var weniger = Tisch.NurTastenfokus(Tisch.QuadratKnopf("−", ""));
        weniger.Disabled = stueck <= 1;
        weniger.Pressed += () => Setze(ware, Math.Max(1, stueck - 1));
        zeile.AddChild(weniger);
        zeile.AddChild(Schrift($"{Zahlenformat.Ganz(stueck)} Stück", "TischDunkelText"));
        var mehr = Tisch.NurTastenfokus(Tisch.QuadratKnopf("+", ""));
        mehr.Disabled = stueck >= Karrenrechnung.Lademenge(f.Lager, f.Karren.Karren, ware);
        mehr.Pressed += () => Setze(ware, stueck + 1);
        zeile.AddChild(mehr);
    }
}
