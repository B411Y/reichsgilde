using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Transportmenü („Karren selbst fahren“, Nutzer 23.11.2026): einen oder mehrere Karren des Hauses wählen, das Ziel aus der Liste wählen
/// (Markt oder eigener Betrieb in der Stadt) oder – später, Paket K3 – im Bild auf das Gebäude klicken, die Eskorte dieser Fahrt wählen und
/// losschicken oder heimschicken. Am Ziel steht der Karren, bis ihm ein Befehl gegeben wird; von hier führen Knöpfe zum Ladefenster
/// (<see cref="KarrenLadeAnzeige"/>) und zum Marktmenü (<see cref="MarktTischAnzeige"/>, Karren-Handel).
///
/// <b>Schnittstelle zur Stadtansicht (K3):</b> Drückt der Spieler „Ziel im Bild wählen“, meldet <see cref="ZielWahlImBild"/>(true); die Stadtansicht
/// nimmt dann den Klick auf ein Gebäude an und ruft <see cref="ZielSetzen"/> mit dem Betriebsnamen (null: Markt, oder mit hafen: der Hafen, K4). <see cref="ZielWahlImBild"/>(false)
/// heißt: die Wahl im Bild ist zu Ende (Abbruch, Tafel geschlossen oder Ziel gesetzt).
/// </summary>
public sealed class KarrenFahrtAnzeige : KarrenTafel
{
    private readonly HashSet<string> _gewaehlt = new();
    private string? _ziel; // Betriebsname; null = Markt (oder Hafen, wenn _hafen)
    private bool _hafen;   // Ziel ist der Hafen (K4)
    private string? _eskorte; // null: die Stufe des ersten gewählten Karrens
    private bool _imBild;
    private readonly Frachtmerker _merker = new(); // „Karren schicken“: vorgeschlagene Ladung, wird beim Losschicken geladen
    private (string Schluessel, string? Ware, int Menge)? _fracht { get => _merker.Fracht; set => _merker.Fracht = value; }
    private (Geleitwahl Liste, List<Eintrag> Wahl)? _geleit;

    /// <summary>Die Wahl des Ziels im Bild beginnt (true) oder endet (false) – für die Stadtansicht.</summary>
    public event Action<bool>? ZielWahlImBild;

    /// <summary>Das Ziel der Fahrt kam aus dem Bild (Klick aufs Gebäude) oder der Liste: Betriebsname, null = Markt; zweiter Wert: Hafen (K4).</summary>
    public event Action<string?, bool>? ZielGewaehlt;

    /// <summary>Die Stadtansicht hat ein Gebäude angeklickt: Ziel setzen (Betriebsname eines eigenen Betriebs in der Stadt; null = Markt).</summary>
    public void ZielSetzen(string? betrieb, bool hafen = false)
    {
        (_ziel, _hafen) = (betrieb, hafen && betrieb is null);
        ImBildBeenden();
        ZielGewaehlt?.Invoke(_ziel, _hafen);
    }

    /// <summary>Das Ziel aus der Wahl im Bild setzen, wenn die Tafel gerade zu ist (die Hauptszene öffnet sie danach wieder).</summary>
    public void ZielVorgeben(string? betrieb, bool hafen = false) => (_ziel, _hafen) = (betrieb, hafen && betrieb is null);

    /// <summary>Die Wahl im Bild endete ohne Ziel (Esc, nicht möglich): der Knopf zeigt wieder „Ziel im Bild wählen“.</summary>
    public void ImBildAbgebrochen() => _imBild = false;

    /// <summary>
    /// „Karren schicken“ aus dem Werkstattfenster: Ziel Markt, dieser Karren angekreuzt. Bei voller Ware ist die Ladung vorgeschlagen (geladen wird
    /// erst beim Losschicken); ohne <paramref name="ware"/> fährt er, wie er ist, um Fehlendes einzukaufen. Ziel und Ladung bleiben änderbar.
    /// </summary>
    public void Vorbereiten(Betrieb b, int nr, string? ware = null, int menge = 0)
    {
        var schluessel = $"{b.Name}#{nr}";
        _gewaehlt.Clear();
        _gewaehlt.Add(schluessel);
        (_ziel, _hafen) = (null, false);
        _merker.Vorbereiten(schluessel, ware, menge);
    }

    /// <summary>Nach „Ziel im Bild wählen“ geht die Tafel drinnen gleich wieder auf: die vorgeschlagene Ladung bleibt.</summary>
    public void NachBildwahlOeffnen() => _merker.Behalten();

    public override void Oeffnen(Betrieb betrieb)
    {
        _merker.Oeffnen(); // ohne „Karren schicken“ gilt keine alte Ladung (beim Schließen bleibt sie, sonst verlöre die Bildwahl sie)
        base.Oeffnen(betrieb);
    }

    public override void Hide()
    {
        ImBildBeenden();
        base.Hide();
    }

    private void ImBildBeenden()
    {
        if (!_imBild) return;
        _imBild = false;
        ZielWahlImBild?.Invoke(false);
    }

    private List<Eintrag> Karren(Stadtwirtschaft w, Betrieb b) =>
        MeineKarren(w).OrderBy(e => e.Karren.StandortVon(w) == b ? 0 : e.Heimat == b ? 1 : 2).ThenBy(e => e.Heimat.Name, StringComparer.Ordinal).ThenBy(e => e.Nr).ToList();

    /// <summary>
    /// Gemerktes Ziel und gewählte Karren auf den heutigen Stand: Ein ausgebauter Betrieb heißt anders; gibt es das Ziel nicht mehr (verkauft, kein
    /// Hafen), gilt „Markt“ – sonst zeigte die Liste ein anderes Ziel, als der Befehl nennt.
    /// </summary>
    private void GemerktesNachfuehren(Stadtwirtschaft w)
    {
        _ziel = w.BetriebMitName(_ziel) is { InDerStadt: true } ziel && ziel.Konto == Spieler ? ziel.Name : null;
        if (_ziel is not null || !w.Schiffahrt.KarrenZumHafen) _hafen = false;

        Vorwahl = HeutigerSchluessel(w, Vorwahl);
        if (_fracht is { } f) _fracht = (HeutigerSchluessel(w, f.Schluessel)!, f.Ware, f.Menge);
        var karren = _gewaehlt.Select(k => HeutigerSchluessel(w, k)!).ToList();
        _gewaehlt.Clear();
        _gewaehlt.UnionWith(karren);
    }

    protected override string Stand(Stadtwirtschaft w, Betrieb b)
    {
        var karren = Karren(w, b);
        var ziele = string.Join(",", w.Betriebe.Where(x => x.Konto == Spieler && x.InDerStadt).Select(x => x.Name));
        return $"{string.Join(";", karren.Select(e => $"{e.Schluessel}:{e.Karren.ZustandText(Sim!.Zeit)}:{LadungStand(e.Karren)}:{e.Karren.Eskorte}:{w.Marktbuchungen.FreieHalte(e.Karren)}"))}|{ziele}|{string.Join(",", _gewaehlt.OrderBy(x => x))}|{_ziel}|{_hafen}|{w.Schiffahrt.KarrenZumHafen}|{w.Schiffahrt.HafenOffen}|{_eskorte}|{_imBild}|{FrachtStand(w, karren)}|{w.HausFaehrtAutomatisch(Spieler!)}|{string.Join(",", w.Daten.Logistik.Eskorten.Keys.Where(w.Wache.EskorteVerfuegbar))}";
    }

    protected override void Aufbauen(Stadtwirtschaft w, Betrieb b)
    {
        GemerktesNachfuehren(w); // hier und nicht in Stand: Bis zum Neuaufbau nennt der Befehl, was die Liste noch zeigt
        var karren = Karren(w, b);
        Titel("Karrenfahrt", b, "Am Ziel wartet der Karren auf den nächsten Befehl.");
        if (w.HausFaehrtAutomatisch(Spieler!))
        {
            Hauptmenue.Text(Inhalt, "Die Karren fahren von selbst.", Masz("schrift"), Leise, umbruchBreite: Masz("breite") - 60);
            return;
        }
        if (karren.Count == 0)
        {
            Hauptmenue.Text(Inhalt, "Kein Karren. Kaufen im Karrenhof.", Masz("schrift"), Leise);
            return;
        }
        _gewaehlt.RemoveWhere(k => karren.All(e => e.Schluessel != k || e.Karren.Unterwegs));
        if (Vorwahl is { } vor && karren.Any(e => e.Schluessel == vor && !e.Karren.Unterwegs)) { _gewaehlt.Add(vor); }
        Vorwahl = null;

        var raster = Raster(5, 12, true);
        foreach (var kopf in new[] { "", "Karren", "Zustand", "Ladung", "" }) Zeile(raster, kopf, Leise);
        foreach (var e in karren)
        {
            var k = e.Karren;
            var grund = w.KarrenBefehlVerboten(Spieler!, e.Heimat, e.Nr);
            var an = new CheckBox { FocusMode = Control.FocusModeEnum.None, ButtonPressed = _gewaehlt.Contains(e.Schluessel), Disabled = grund is not null, TooltipText = grund ?? "" };
            an.Toggled += gedrueckt => { if (gedrueckt) _gewaehlt.Add(e.Schluessel); else _gewaehlt.Remove(e.Schluessel); };
            raster.AddChild(an);
            var ab = raster.GetChildCount();
            Zeile(raster, e.Heimat == b ? k.Name : $"{k.Name} ({e.Heimat.Name})", Schrift, Masz("spalte_name"));
            Zeile(raster, k.ZustandText(Sim!.Zeit), k.Unterwegs ? Akzent : Schrift, Masz("spalte_zustand")).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            Zeile(raster, LadungText(k), Leise, Masz("spalte_ladung")).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (k.Zustand == KarrenZustand.AmMarkt)
                Knopf(raster, "Handeln …", "", () => Weiter("handel", b, e.Schluessel), grund);
            else if (k.Zustand == KarrenZustand.AmBetrieb)
                Knopf(raster, "Beladen …", "", () => Weiter("laden", k.StandortVon(w) ?? e.Heimat, e.Schluessel), grund);
            else raster.AddChild(new Control());
            ZeileTipp(raster, ab, $"{k.Name}: {k.Typ}, {UiHilfe.Anzahl(k.Daten.Sorten, "Ladefläche", "Ladeflächen")} zu je {Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)} Stück.");
        }

        Inhalt.AddChild(new HSeparator());
        var wahl = _gewaehlt.Select(s => karren.First(e => e.Schluessel == s)).ToList();
        ZielZeile(w, b);
        FrachtZeile(w, wahl);
        EskorteZeile(w, wahl);
        Knoepfe(w, wahl);
    }

    private void ZielZeile(Stadtwirtschaft w, Betrieb b)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(zeile);
        Zeile(zeile, "Ziel:", Schrift);
        var liste = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(Masz("auswahl"), 0) };
        var namen = new List<(string? Betrieb, bool Hafen)> { (null, false) };
        liste.AddItem("Markt");
        if (w.Schiffahrt.KarrenZumHafen)
        {
            namen.Add((null, true));
            liste.AddItem(w.Schiffahrt.HafenOffen ? "Hafen" : "Hafen (geschlossen)");
            if (!w.Schiffahrt.HafenOffen) liste.SetItemTooltip(1, "⚠ Hafen zu (Winter oder Eis). Karren fahren erst wieder hin, wenn der Hafen offen ist.");
        }
        foreach (var x in w.Betriebe.Where(x => x.Konto == Spieler && x.InDerStadt).OrderBy(x => x == b ? 0 : 1).ThenBy(x => x.Name, StringComparer.Ordinal))
        {
            namen.Add((x.Name, false));
            liste.AddItem(x.Name + (x == b ? " (hier)" : ""));
        }
        liste.Select(Math.Max(0, namen.IndexOf((_ziel, _hafen)))); // immer dabei: GemerktesNachfuehren
        liste.ItemSelected += i => { (_ziel, _hafen) = namen[(int)i]; ZielGewaehlt?.Invoke(_ziel, _hafen); };
        zeile.AddChild(liste);
        var bild = Hauptmenue.Knopf(zeile, _imBild ? "Gebäude anklicken … (Abbrechen)" : "Ziel im Bild wählen", () =>
        {
            _imBild = !_imBild;
            ZielWahlImBild?.Invoke(_imBild);
        });
    }

    /// <summary>Der angekreuzte Karren, für den die Fracht gedacht ist, mit dem Lager, an dem er steht – oder null.</summary>
    private (Eintrag Karren, Betrieb Lager)? FrachtKarren(Stadtwirtschaft w, List<Eintrag> karren) =>
        _fracht is { } f && _gewaehlt.Contains(f.Schluessel) && karren.FirstOrDefault(e => e.Schluessel == f.Schluessel) is { Karren.Zustand: KarrenZustand.AmBetrieb } e
        && e.Karren.StandortVon(w) is { } lager ? (e, lager) : null;

    private string FrachtStand(Stadtwirtschaft w, List<Eintrag> karren) =>
        FrachtKarren(w, karren) is { } f ? $"{_fracht!.Value.Ware}:{_fracht.Value.Menge}:{string.Join(",", f.Lager.Lager.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key}={x.Value}"))}" : "";

    /// <summary>Wie viel von der vorgeschlagenen Ware jetzt wirklich geladen würde: nicht mehr als im Lager liegt und auf den Karren passt.</summary>
    private int FrachtMenge((Eintrag Karren, Betrieb Lager) f) =>
        _fracht is { Ware: { } ware, Menge: var menge } ? Math.Max(0, Math.Min(menge, Math.Min(f.Lager.ImLager(ware), Marktrechnung.Platz(f.Karren.Karren, ware)))) : 0;

    private void FrachtZeile(Stadtwirtschaft w, List<Eintrag> wahl)
    {
        if (FrachtKarren(w, wahl) is not { } f) return;
        var (schluessel, ware, _) = _fracht!.Value;
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(zeile);
        Zeile(zeile, "Laden:", Schrift);
        var liste = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(Masz("auswahl"), 0) };
        var waren = f.Lager.Lager.Where(x => x.Value > 0).Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        liste.AddItem("nichts");
        foreach (var x in waren) liste.AddItem(x);
        liste.Select(ware is null ? 0 : waren.IndexOf(ware) + 1);
        liste.ItemSelected += i =>
        {
            var neu = i == 0 ? null : waren[(int)i - 1];
            _fracht = (schluessel, neu, neu is null ? 0 : Math.Min(f.Lager.ImLager(neu), Marktrechnung.Platz(f.Karren.Karren, neu)));
        };
        zeile.AddChild(liste);
        if (ware is null) return;
        var menge = FrachtMenge(f);
        var weniger = Hauptmenue.Knopf(zeile, "−", () => _fracht = (schluessel, ware, Math.Max(1, FrachtMenge(f) - 1)));
        weniger.Disabled = menge <= 1;
        Zeile(zeile, $"{Zahlenformat.Ganz(menge)} Stück", Schrift);
        var mehr = Hauptmenue.Knopf(zeile, "+", () => _fracht = (schluessel, ware, FrachtMenge(f) + 1));
        mehr.Disabled = menge >= Math.Min(f.Lager.ImLager(ware), Marktrechnung.Platz(f.Karren.Karren, ware));
        foreach (var knopf in new[] { weniger, mehr }) knopf.CustomMinimumSize = new Vector2(Masz("schritt"), knopf.CustomMinimumSize.Y);
    }

    private void EskorteZeile(Stadtwirtschaft w, List<Eintrag> wahl)
    {
        var zeile = new HBoxContainer();
        Inhalt.AddChild(zeile);
        FensterStil.Text(zeile, "Geleit:", "TafelText");
        _geleit = (new Geleitwahl(zeile, Inhalt, w, name => _eskorte = name), wahl);
    }

    protected override void Leeren()
    {
        _geleit = null;
        base.Leeren();
    }

    // Preise, Tagesphase und Wache können wechseln, während die Tafel offen ist.
    // Die Auswahl stammt aus demselben Aufbau wie die Knöpfe zum Losschicken.
    public override void Aktualisieren(double delta)
    {
        base.Aktualisieren(delta);
        if (!Visible || _geleit is not { } geleit || Sim?.Wirtschaft is not { } w) return;
        var ziel = _ziel is null ? null : w.BetriebMitName(_ziel);
        var ladung = new Geleitladung();
        foreach (var e in geleit.Wahl)
            ladung = ladung.Dazu(w, e.Karren, ziel?.Ort == Arbeitsort.Umland || e.Karren.StandortVon(w)?.Ort == Arbeitsort.Umland);
        geleit.Liste.Anzeigen(w, Geleitvorschau.Lesen(w, Spieler!, ladung), EskorteWahl(w, geleit.Wahl), geleit.Wahl.Count > 0);
    }

    private string? EskorteWahl(Stadtwirtschaft w, List<Eintrag> wahl) => _eskorte ?? wahl.FirstOrDefault()?.Karren.Eskorte;

    private void Knoepfe(Stadtwirtschaft w, List<Eintrag> wahl)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(zeile);
        var gruppen = wahl.GroupBy(e => e.Heimat).ToList();
        var eskorte = EskorteWahl(w, wahl);
        string? Grund(Func<IGrouping<Betrieb, Eintrag>, string?> pruefung) =>
            wahl.Count == 0 ? "Erst Karren ankreuzen." : gruppen.Select(pruefung).FirstOrDefault(g => g is not null);

        var losGrund = Grund(g => w.KarrenLosschickenVerboten(Spieler!, g.Key, g.Select(e => e.Nr).ToList(), _ziel, eskorte, _hafen));
        var ziel = _ziel is null ? (_hafen ? "zum Hafen" : "zum Markt") : $"zu {_ziel}";
        Knopf(zeile, "Losschicken", "", () =>
        {
            var fahrten = gruppen.Select(g => new KarrenLosschicken(g.Key.Name, g.Select(e => e.Nr).ToList(), _ziel, eskorte, _hafen)).ToList();
            void Los() { foreach (var fahrt in fahrten) Befehlen(fahrt); }
            // Erst laden, dann losfahren; wird das Laden abgelehnt, bleibt der Karren stehen
            if (FrachtKarren(w, wahl) is { } f && FrachtMenge(f) is > 0 and var menge)
                UiHilfe.Befehlen(Sim, Spieler, new KarrenBeladen(f.Karren.Heimat.Name, f.Karren.Nr, new Dictionary<string, int> { [_fracht!.Value.Ware!] = menge }), Tafel, e =>
                {
                    Melden(UiHilfe.MeldungText(e));
                    if (e.Erfolg) Los();
                });
            else Los();
            _gewaehlt.Clear();
        }, losGrund);
        var zurueckGrund = Grund(g => w.KarrenLosschickenVerboten(Spieler!, g.Key, g.Select(e => e.Nr).ToList(), g.Key.Name, eskorte));
        Knopf(zeile, "Zurück zum Betrieb", "", () =>
        {
            foreach (var g in gruppen) Befehlen(new KarrenZurueck(g.Key.Name, g.Select(e => e.Nr).ToList(), eskorte));
            _gewaehlt.Clear();
        }, zurueckGrund);
    }
}
