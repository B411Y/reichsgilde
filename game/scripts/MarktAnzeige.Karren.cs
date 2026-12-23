using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Karren selbst fahren: Gehandelt wird nur hier im Marktmenü und nur mit einem eigenen Karren, der am Markt oder am Hafen steht
/// (<see cref="KarrenZustand.AmMarkt"/>). Der Spieler verkauft Waren aus der Ladung und kauft Waren in die Ladung
/// (<see cref="KarrenHandeln"/>; die Regeln und Gründe liefert <see cref="Stadtwirtschaft.KarrenHandelnVerboten"/>). Nichts wird vorher
/// festgelegt – Handelsauftrag, Vormerkung und „zurückhalten“ gibt es im Selbstfahren nicht (<see cref="Stadtwirtschaft.VerwalterhandelVerboten"/>).
/// </summary>
public partial class MarktAnzeige
{
    private sealed record AmMarktKarren(Betrieb Heimat, int Nr, Karren Karren)
    {
        public string Schluessel => $"{Heimat.Name}#{Nr}";
    }

    private VBoxContainer? _karrenInhalt;
    private Label? _karrenMeldung;
    private string? _selbstKarren;
    private string? _selbstKaufWare;
    private int _selbstVerkaufMenge = 10;
    private int _selbstKaufMenge = 10;
    private string _karrenStand = "";

    /// <summary>Öffnet den Markt mit diesem Karren (Schlüssel „Betrieb#Nummer“) vorgewählt – für den Knopf „Handeln …“ der Karrentafel.</summary>
    public void Oeffnen(Betrieb? betrieb, string? karrenSchluessel)
    {
        _selbstKarren = karrenSchluessel;
        Oeffnen(betrieb);
    }

    private List<AmMarktKarren> KarrenAmMarkt(Stadtwirtschaft w) =>
        w.Betriebe.Where(b => b.Konto == _spieler)
            .SelectMany(b => b.Karren.Select((k, i) => new AmMarktKarren(b, i, k)))
            .Where(e => e.Karren.Zustand == KarrenZustand.AmMarkt).ToList();

    private void KarrenAufbauen(Stadtwirtschaft w)
    {
        var rahmen = new PanelContainer { ThemeTypeVariation = "TafelHandelRahmen" };
        _inhalt.AddChild(rahmen);
        var box = new VBoxContainer { ThemeTypeVariation = "TafelSeite" };
        rahmen.AddChild(box);
        FensterStil.Text(box, "Handel mit dem Karren", "TafelGruppe");
        _karrenInhalt = new VBoxContainer { ThemeTypeVariation = "TafelSeite" };
        box.AddChild(_karrenInhalt);
        _karrenMeldung = FensterStil.Text(box, "", "TafelLeise");
        _karrenMeldung.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _karrenMeldung.CustomMinimumSize = new Vector2(MeldungBreite, 0);
        _karrenStand = "";
        KarrenAktualisieren(w);
    }

    private void KarrenAktualisieren(Stadtwirtschaft w)
    {
        if (_karrenInhalt is null || _spieler is null) return;
        var am = KarrenAmMarkt(w);
        _selbstKarren = KarrenTafel.HeutigerSchluessel(w, _selbstKarren); // der Heimatbetrieb kann seit dem Ausbau anders heißen
        var gewaehlt = am.FirstOrDefault(e => e.Schluessel == _selbstKarren) ?? am.FirstOrDefault();
        var waren = w.Markt.Staende.Select(s => s.Ware).Where(x => w.Daten.Waren.ContainsKey(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var preise = gewaehlt is null ? "" : string.Join(",", gewaehlt.Karren.Ladung.Keys.Append(_selbstKaufWare ?? "").Distinct().Where(x => w.Daten.Waren.ContainsKey(x)).Select(x => (int)Math.Round(w.Markt[x].Preis * 10)));
        var stand = $"{string.Join(";", am.Select(x => $"{x.Schluessel}:{string.Join(",", x.Karren.Ladung.OrderBy(l => l.Key, StringComparer.Ordinal).Select(l => $"{l.Key}:{l.Value}"))}"))}|{gewaehlt?.Schluessel}|{preise}|{_selbstKaufWare}|{gewaehlt?.Karren.Handelsort}|{w.Uhr.UhrzeitInMinuten / 30}|{Math.Round(_spieler.Vermoegen)}";
        if (stand == _karrenStand) return;
        // Wer gerade in ein Zahlfeld tippt, wird nicht unterbrochen.
        if (_karrenInhalt.GetViewport()?.GuiGetFocusOwner() is LineEdit fokus && _karrenInhalt.IsAncestorOf(fokus)) return;
        _karrenStand = stand;
        UiHilfe.KinderEntfernen(_karrenInhalt);

        var waehrung = w.Daten.Allgemein.Waehrung;
        if (gewaehlt is null)
        {
            FensterStil.Text(_karrenInhalt, "Kein Karren am Markt oder Hafen – schicke einen Karren her, um zu handeln.", "TafelLeise", umbruchBreite: MeldungBreite);
            FensterStil.Text(_karrenInhalt, "Im Transportmenü des Betriebs (Karrenfahrt, Ziel Markt oder Hafen) schickst du ihn los; gehandelt wird erst, wenn er dort steht.", "TafelLeise", umbruchBreite: MeldungBreite);
            return;
        }
        _selbstKarren = gewaehlt.Schluessel;
        var k = gewaehlt.Karren;

        var kopf = new HBoxContainer { ThemeTypeVariation = "TafelKopfReihe" };
        _karrenInhalt.AddChild(kopf);
        FensterStil.Text(kopf, "Karren:", "TafelText");
        var liste = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = "Welcher der am Markt oder Hafen stehenden Karren handelt." };
        foreach (var x in am) liste.AddItem($"{x.Karren.Name} ({x.Heimat.Name}, {(x.Karren.ZielHafen ? "Hafen" : "Markt")})");
        liste.Select(am.IndexOf(gewaehlt));
        liste.ItemSelected += i => { _selbstKarren = am[(int)i].Schluessel; _karrenStand = ""; KarrenAktualisieren(w); };
        kopf.AddChild(liste);
        FensterStil.Text(kopf, $"Ladeflächen: {Zahlenformat.Ganz(k.BelegteFlaechen)} von {Zahlenformat.Ganz(k.Daten.Sorten)} " +
                              $"({Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)} Stück je Fläche) · Kasse: {Zahlenformat.Ganz(_spieler.Vermoegen)} {waehrung}", "TafelLeise");
        if (w.Daten.Handel is { } h)
            FensterStil.Text(_karrenInhalt, $"Der Markt hat von {h.MarktVon} bis {h.MarktBis} Uhr offen. Vom Erlös geht die Marktsteuer ab ({Zahlenformat.Kommazahl(w.SteuersatzMarkt(_spieler) * 100)} %).", "TafelLeise");

        // Verkaufen aus der Ladung
        FensterStil.Text(_karrenInhalt, "Verkaufen (aus der Ladung)", "TafelAkzent");
        if (k.Ladung.Count == 0) FensterStil.Text(_karrenInhalt, "Der Karren hat nichts geladen.", "TafelLeise");
        else
        {
            var menge = new HBoxContainer { ThemeTypeVariation = "TafelKopfReihe" };
            _karrenInhalt.AddChild(menge);
            FensterStil.Text(menge, "Menge:", "TafelText");
            ZahlAnlegen(menge, _selbstVerkaufMenge, v => _selbstVerkaufMenge = v, "So viele Stück werden mit „verkaufen“ abgegeben (höchstens so viele, wie geladen sind).");
            var raster = new GridContainer { Columns = 6, ThemeTypeVariation = "TafelRasterBreit" };
            _karrenInhalt.AddChild(raster);
            foreach (var kopfzeile in new[] { "", "Ware", "Karren", "Preis", "", "" }) FensterStil.Text(raster, kopfzeile, "TafelLeise");
            foreach (var (ware, anzahl) in k.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                raster.AddChild(WarenIcons.Bild(ware, 32));
                FensterStil.Text(raster, ware, "TafelText");
                FensterStil.Text(raster, Zahlenformat.Ganz(anzahl), "TafelText");
                FensterStil.Text(raster, w.Daten.Waren.ContainsKey(ware) ? $"{Zahlenformat.Kommazahl(w.Markt[ware].Preis)} {waehrung}" : "–", "TafelText");
                var einzeln = new Dictionary<string, int> { [ware] = Math.Min(_selbstVerkaufMenge, anzahl) };
                var alles = new Dictionary<string, int> { [ware] = anzahl };
                var leer = new Dictionary<string, int>();
                KarrenKnopf(raster, "verkaufen", $"Diese Menge zum Marktpreis verkaufen (mit Verhandeln, Steuer und Hafenaufschlag wie beim Verwalter): etwa {Zahlenformat.Ganz(w.Daten.Waren.ContainsKey(ware) ? w.KarrenErloes(k, ware, einzeln[ware]) : 0)} {waehrung} vor Steuer.",
                    () => new KarrenHandeln(gewaehlt.Heimat.Name, gewaehlt.Nr, new Dictionary<string, int> { [ware] = Math.Min(_selbstVerkaufMenge, anzahl) }, leer), w.KarrenHandelnVerboten(_spieler, gewaehlt.Heimat, gewaehlt.Nr, einzeln, leer));
                KarrenKnopf(raster, "alles", "Die ganze Menge dieser Ware verkaufen.",
                    () => new KarrenHandeln(gewaehlt.Heimat.Name, gewaehlt.Nr, alles, leer), w.KarrenHandelnVerboten(_spieler, gewaehlt.Heimat, gewaehlt.Nr, alles, leer));
            }
        }

        // Kaufen in die Ladung
        _karrenInhalt.AddChild(new HSeparator());
        FensterStil.Text(_karrenInhalt, "Kaufen (in die Ladung)", "TafelAkzent");
        FensterStil.Text(_karrenInhalt, $"Einkauf zum Marktpreis ohne Händlerspanne – so kauft auch der Verwalter am {k.Handelsort}.", "TafelLeise");
        var kauf = new HBoxContainer { ThemeTypeVariation = "TafelKopfReihe" };
        _karrenInhalt.AddChild(kauf);
        _selbstKaufWare = waren.Contains(_selbstKaufWare ?? "") ? _selbstKaufWare : waren.FirstOrDefault();
        var wahl = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = "Welche Ware auf den Karren gekauft wird." };
        foreach (var x in waren) wahl.AddItem(x);
        wahl.Select(Math.Max(0, waren.IndexOf(_selbstKaufWare ?? "")));
        wahl.ItemSelected += i => { _selbstKaufWare = waren[(int)i]; _karrenStand = ""; KarrenAktualisieren(w); };
        kauf.AddChild(wahl);
        ZahlAnlegen(kauf, _selbstKaufMenge, v => _selbstKaufMenge = v, "So viele Stück werden gekauft (je Ladefläche eine Ware, höchstens so viele wie auf die Fläche passen).");
        if (_selbstKaufWare is { } kw)
        {
            var kaufen = new Dictionary<string, int> { [kw] = _selbstKaufMenge };
            var leer = new Dictionary<string, int>();
            KarrenKnopf(kauf, "kaufen", $"{Zahlenformat.Ganz(_selbstKaufMenge)} {kw} in die Ladung kaufen: reiner Marktpreis ohne Händlerspanne (wie beim Verwalter), jedes Stück hebt den Preis.",
                () => new KarrenHandeln(gewaehlt.Heimat.Name, gewaehlt.Nr, leer, new Dictionary<string, int> { [kw] = _selbstKaufMenge }), w.KarrenHandelnVerboten(_spieler, gewaehlt.Heimat, gewaehlt.Nr, leer, kaufen));
            FensterStil.Text(kauf, $"etwa {Zahlenformat.Ganz(w.KarrenKaufpreis(kw, _selbstKaufMenge))} {waehrung}", "TafelLeise");
        }
    }

    private void ZahlAnlegen(Container eltern, int wert, Action<int> geaendert, string tipp)
    {
        var feld = new Zahlfeld { MinValue = 1, MaxValue = 9999, Step = 1, Value = Math.Clamp(wert, 1, 9999), CustomMinimumSize = new Vector2(FensterStil.Mass("markt_zahlfeld"), 0), TooltipText = tipp };
        feld.ValueChanged += v => { geaendert((int)v); _karrenStand = ""; }; // beim nächsten Auffrischen neu aufbauen (Knopf-Sperren und Schätzungen)
        eltern.AddChild(feld);
    }

    private void KarrenKnopf(Container eltern, string text, string tipp, Func<Befehl> befehl, string? grund)
    {
        var knopf = Hauptmenue.Knopf(eltern, text, () => KarrenBefehl(befehl()));
        knopf.TooltipText = grund ?? tipp;
        knopf.Disabled = grund is not null;
    }

    private void KarrenBefehl(Befehl befehl)
    {
        UiHilfe.Befehlen(_simulation, _spieler, befehl, this, e =>
        {
            if (_karrenMeldung is null || _simulation?.Wirtschaft is not { } w) return;
            _karrenMeldung.Text = UiHilfe.MeldungText(e);
            _karrenMeldung.ThemeTypeVariation = e.Erfolg ? "TafelGut" : "TafelWarnung";
            Gemeldet?.Invoke(_karrenMeldung.Text);
            _karrenStand = "";
            KarrenAktualisieren(w);
        });
    }
}
