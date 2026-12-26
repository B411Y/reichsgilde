using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Die linke Seite: alle Karren des Hauses nach Standort; der gewählte klappt mit seinen Ladeflächen auf.</summary>
public partial class KarrenTischAnzeige
{
    private Karren? _karren; // der gewählte Karren (wird beladen) – als Objekt, die Nummer verschiebt sich beim Verkauf
    private readonly HashSet<Karren> _gewaehlt = new(); // Häkchen: wer losfährt – am Karren selbst, nicht an seiner Nummer
    private Karren? _autoHaken; // das Häkchen, das das Anklicken gesetzt hat – es wandert mit dem nächsten Klick
    private Karren? _vorwahl;
    private Karren? _gezeigt; // diesen Karren hat die Liste schon ins Bild gerollt
    private ScrollContainer? _listenRolle;

    /// <summary>Beim nächsten Aktualisieren diesen Karren wählen und ankreuzen.</summary>
    public void Vorwaehlen(Karren karren) => _vorwahl = karren;

    /// <summary>Gewählter Karren und Häkchen auf den heutigen Stand (verkauft, losgefahren, Betrieb ausgebaut).</summary>
    private bool _warUnterwegs; // der markierte Karren fuhr beim letzten Blick noch

    private void Waehlen(Stadtwirtschaft w, Betrieb b)
    {
        GemerktesNachfuehren(w);
        var alle = Karrenrechnung.Meine(w, _spieler!);
        if (_vorwahl is { } vor && alle.FirstOrDefault(e => e.Karren == vor) is { } gewuenscht)
        {
            _karren = gewuenscht.Karren;
            _gewaehlt.Clear();
            if (w.KarrenBefehlVerboten(_spieler!, gewuenscht.Heimat, gewuenscht.Nr) is null) { _gewaehlt.Add(vor); _autoHaken = vor; }
        }
        _vorwahl = null;
        _gewaehlt.RemoveWhere(k => alle.All(e => e.Karren != k || k.Unterwegs));
        if (_karren is not null && alle.FirstOrDefault(e => e.Karren == _karren) is { } markiert)
        {
            // Angekommen: Rahmen und Häkchen gehören zusammen
            if (_warUnterwegs && !_karren.Unterwegs) Anhaken(w, markiert);
            _warUnterwegs = _karren.Unterwegs;
            return;
        }
        // Noch keiner gewählt: ein Karren, der hier steht, sonst der erste
        var erster = alle.FirstOrDefault(e => !e.Karren.Unterwegs && e.Karren.Zustand == KarrenZustand.AmBetrieb && e.Karren.StandortVon(w) == b)
                     ?? alle.FirstOrDefault(e => !e.Karren.Unterwegs) ?? alle.FirstOrDefault();
        _karren = erster?.Karren;
        _warUnterwegs = _karren?.Unterwegs == true;
        if (erster is not null) Anhaken(w, erster);
    }

    private void Anhaken(Stadtwirtschaft w, Karrenrechnung.Eintrag e)
    {
        if (_gewaehlt.Count > 0 && !(_gewaehlt.Count == 1 && _autoHaken is not null && _gewaehlt.Contains(_autoHaken))) return;
        _gewaehlt.Clear();
        _autoHaken = null;
        if (w.KarrenBefehlVerboten(_spieler!, e.Heimat, e.Nr) is not null) return;
        _gewaehlt.Add(e.Karren);
        _autoHaken = e.Karren;
    }

    private Control ListeBauen(Stadtwirtschaft w, Betrieb b)
    {
        var mulde = Tisch.Mulde();
        mulde.CustomMinimumSize = new Vector2(KMass("links"), 0);
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        mulde.AddChild(rolle);
        _listenRolle = rolle;
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        spalte.AddThemeConstantOverride("separation", 2);
        rolle.AddChild(spalte);
        foreach (var gruppe in Karrenrechnung.Gruppen(w, _spieler!, b))
        {
            var kopf = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
            kopf.AddChild(Schrift($"{gruppe.Titel} ({Zahlenformat.Ganz(gruppe.Karren.Count)})", "KarrenGruppe"));
            kopf.AddChild(new HSeparator { ThemeTypeVariation = "KarrenLinie", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            spalte.AddChild(kopf);
            foreach (var e in gruppe.Karren) spalte.AddChild(KarrenZeile(w, e));
        }
        return mulde;
    }

    /// <summary>
    /// Wechselt der gewählte Karren, rollt die Liste ihn ganz ins Bild; sonst folgt sie dem Rollen des Spielers. Erst nach dem Wiederherstellen
    /// der Rollstellung und dem Ausrichten der Zeilen, darum zweimal aufgeschoben.
    /// </summary>
    private void GewaehltenZeigen()
    {
        if (_karren == _gezeigt || _listenRolle is not { } rolle) return;
        _gezeigt = _karren;
        Callable.From(() => Callable.From(() =>
        {
            if (!IsInstanceValid(rolle)) return;
            if (rolle.GetChild<Control>(0).GetChildren().OfType<Button>().FirstOrDefault(x => x.ThemeTypeVariation == "KarrenZeileWahl") is { } zeile)
                rolle.EnsureControlVisible(zeile);
        }).CallDeferred()).CallDeferred();
    }

    private Control KarrenZeile(Stadtwirtschaft w, Karrenrechnung.Eintrag e)
    {
        var k = e.Karren;
        var offen = k == _karren;
        // Am Markt und unterwegs steht bei mehreren Betrieben der eigene dabei
        var mehrere = Karrenrechnung.Meine(w, _spieler!).Select(x => x.Heimat).Distinct().Count() > 1;
        var betrieb = mehrere && (k.Unterwegs || k.Zustand == KarrenZustand.AmMarkt) ? e.Heimat.Name : "";
        var zweizeilig = k.Unterwegs || betrieb.Length > 0;
        var hoehe = (offen ? KMass("zeile") + KMass("kachel") + KMass("wahl_rand") + KMass("rahmen_zugabe") : KMass("zeile")) +
                    (zweizeilig ? KMass("zweite") + KMass("zeilen_abstand") : 0);
        var knopf = Tisch.NurTastenfokus(new Button { ThemeTypeVariation = offen ? "KarrenZeileWahl" : "KarrenZeile", CustomMinimumSize = new Vector2(0, hoehe) });
        knopf.MouseFilter = MouseFilterEnum.Pass;
        string Hinweis() => $"{k.Name}: {k.Typ}, {UiHilfe.Anzahl(k.Daten.Sorten, "Ladefläche", "Ladeflächen")} zu je {Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)} Stück." +
                            $"\nHeimat: {e.Heimat.Name}\n{k.ZustandText(_simulation!.Zeit)}";
        knopf.TooltipText = Hinweis();
        _zeitlich.Add(() => knopf.TooltipText = Hinweis());
        knopf.Pressed += () =>
        {
            // Die angeklickte Zeile ist gewählt, samt Häkchen; weitere Karren kommen über ihr Kästchen dazu
            if (_karren == k && _gewaehlt.Contains(k)) return;
            _karren = k;
            _gewaehlt.Clear();
            _autoHaken = null;
            Anhaken(w, e);
            (_struktur, _sofort) = ("", true);
        };
        var innen = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        innen.AddThemeConstantOverride("separation", KMass("zeilen_abstand"));
        innen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 0);
        (innen.OffsetLeft, innen.OffsetRight, innen.OffsetTop) = (KMass("zeilen_rand"), -KMass("zeilen_rand"), offen ? KMass("wahl_rand") : 1);
        knopf.AddChild(innen);
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, KMass("zeile") - 2) };
        innen.AddChild(zeile);

        var grund = w.KarrenBefehlVerboten(_spieler!, e.Heimat, e.Nr);
        var haken = new CheckBox
        {
            FocusMode = FocusModeEnum.None, ButtonPressed = _gewaehlt.Contains(k), Disabled = grund is not null,
            TooltipText = grund ?? "Häkchen: Dieser Karren fährt beim Losschicken mit.",
            CustomMinimumSize = new Vector2(KMass("haken"), 0), Modulate = k.Unterwegs ? Colors.Transparent : Colors.White,
        };
        haken.Toggled += an =>
        {
            if (an) _gewaehlt.Add(k); else _gewaehlt.Remove(k);
            _autoHaken = null;
            (_struktur, _sofort) = ("", true);
        };
        zeile.AddChild(haken);
        zeile.AddChild(KarrenBildchen(k, KMass("zeichen")));
        var name = Schrift(k.Name, "KarrenName");
        name.MouseFilter = MouseFilterEnum.Ignore;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zeile.AddChild(name);
        HBoxContainer? zweite = null;
        if (zweizeilig)
        {
            zweite = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, KMass("zweite")) };
            zweite.AddChild(new Control { CustomMinimumSize = new Vector2(KMass("haken") + KMass("zeichen"), 0), MouseFilter = MouseFilterEnum.Ignore });
            // In der Gruppe „Unterwegs“ reicht „zum Markt · noch 20 Min.“
            if (k.Unterwegs)
            {
                var fahrt = Gekuerzt(Schrift(FahrtKurz(k.ZustandText(_simulation!.Zeit)), "KarrenHinweis"));
                zweite.AddChild(fahrt);
                _zeitlich.Add(() => Setzen(fahrt, FahrtKurz(k.ZustandText(_simulation!.Zeit))));
            }
            if (betrieb.Length > 0 || !k.Unterwegs) zweite.AddChild(Gekuerzt(Schrift(betrieb, "TischDunkelLeise")));
            innen.AddChild(zweite);
        }
        if (offen)
        {
            if (k.Zustand == KarrenZustand.AmBetrieb && !k.Unterwegs) AllesAbladenKnopf(w, e, zeile);
            else if (k.Zustand == KarrenZustand.AmMarkt)
            {
                var handeln = Tisch.NurTastenfokus(Tisch.Knopf("Handeln …"));
                handeln.TooltipText = "Das Marktfenster mit diesem Karren öffnen (Preise und Marktlage).";
                handeln.Pressed += () =>
                {
                    if (_simulation?.Wirtschaft is { } jetzt && Eintrag(jetzt, k) is { } da) HandelGewuenscht?.Invoke(_betrieb!, da.Schluessel);
                };
                zeile.AddChild(handeln);
            }
            var flaechen = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            flaechen.AddThemeConstantOverride("separation", KMass("warenluecke"));
            flaechen.AddChild(new Control { CustomMinimumSize = new Vector2(KMass("haken"), 0), MouseFilter = MouseFilterEnum.Ignore });
            foreach (var (ware, menge) in Karrenrechnung.Flaechen(k)) flaechen.AddChild(KarrenPlatz(w, e, ware, menge));
            innen.AddChild(flaechen);
        }
        else
        {
            foreach (var (ware, menge) in Karrenrechnung.Flaechen(k)) (zweite ?? zeile).AddChild(KleinerPlatz(w, ware, menge, k.Daten.KapazitaetJeSorte));
        }
        Ablegeziel(knopf, z => ZielKarren(w, z, e), k);
        return knopf;
    }

    /// <summary>Füllt den Rest der Zeile und kürzt mit Auslassungspunkten; der ganze Text steht im Hinweis der Zeile.</summary>
    private static Label Gekuerzt(Label text)
    {
        text.MouseFilter = MouseFilterEnum.Ignore;
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.ClipText = true;
        text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return text;
    }

    /// <summary>„unterwegs zum Markt (noch 20 Min.)“ wird zu „zum Markt · noch 20 Min.“.</summary>
    private static string FahrtKurz(string zustand)
    {
        var text = zustand.StartsWith("unterwegs ", StringComparison.Ordinal) ? zustand["unterwegs ".Length..] : zustand;
        return text.Contains(" (noch ") && text.EndsWith(')') ? text[..^1].Replace(" (noch ", " · noch ") : text;
    }

    private static string Posten(IEnumerable<(string Ware, int Menge)> posten) =>
        string.Join(", ", posten.Select(x => $"{Zahlenformat.Ganz(x.Menge)} {x.Ware}"));

    private void AllesAbladenKnopf(Stadtwirtschaft w, Karrenrechnung.Eintrag e, HBoxContainer zeile)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("Alles abladen"));
        var k = e.Karren;
        var grund = w.KarrenAbladenVerboten(_spieler!, e.Heimat, e.Nr);
        var tipp = grund;
        if (grund is null && k.StandortVon(w) is { } lager)
        {
            var rest = Karrenrechnung.OhnePlatz(lager, k);
            if (Karrenrechnung.Abladbar(lager, k).Count == 0) grund = tipp = $"Das Lager von {lager.Name} hat keinen Platz für {Posten(rest)}.";
            else tipp = rest.Count == 0 ? "Die ganze Ladung ins Lager dieses Betriebs." : $"So viel, wie ins Lager passt. Auf dem Karren bleiben: {Posten(rest)}.";
        }
        knopf.Disabled = grund is not null;
        knopf.TooltipText = tipp ?? "";
        knopf.Pressed += () =>
        {
            // Nummer und freier Platz erst jetzt
            if (_simulation?.Wirtschaft is { } jetzt && Eintrag(jetzt, k) is { } da && k.StandortVon(jetzt) is { } hier &&
                Karrenrechnung.Abladbar(hier, k) is { Count: > 0 } waren)
                Befehlen(new KarrenAbladen(da.Heimat.Name, da.Nr, waren));
        };
        zeile.AddChild(knopf);
    }
}
