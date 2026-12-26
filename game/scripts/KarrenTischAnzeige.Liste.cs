using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Die linke Seite: alle Karren des Hauses nach Standort; der gewählte klappt mit seinen Ladeflächen auf.</summary>
public partial class KarrenTischAnzeige
{
    private Karren? _karren; // der gewählte Karren (wird beladen) – als Objekt, die Nummer verschiebt sich beim Verkauf
    private readonly HashSet<string> _gewaehlt = new(); // Häkchen: wer losfährt („Betrieb#Nummer“)
    private string? _autoHaken; // das Häkchen, das das Anklicken gesetzt hat – es wandert mit dem nächsten Klick
    private string? _vorwahl;
    private ScrollContainer? _listenRolle;

    /// <summary>Beim nächsten Aktualisieren diesen Karren wählen und ankreuzen (Schlüssel „Betrieb#Nummer“).</summary>
    public void Vorwaehlen(string schluessel) => _vorwahl = schluessel;

    /// <summary>Gewählter Karren und Häkchen auf den heutigen Stand (verkauft, losgefahren, Betrieb ausgebaut).</summary>
    private bool _warUnterwegs; // der markierte Karren fuhr beim letzten Blick noch

    private void Waehlen(Stadtwirtschaft w, Betrieb b)
    {
        GemerktesNachfuehren(w);
        var alle = Karrenrechnung.Meine(w, _spieler!);
        if (_vorwahl is { } vor && alle.FirstOrDefault(e => e.Schluessel == vor) is { } gewuenscht)
        {
            _karren = gewuenscht.Karren;
            _gewaehlt.Clear();
            if (w.KarrenBefehlVerboten(_spieler!, gewuenscht.Heimat, gewuenscht.Nr) is null) { _gewaehlt.Add(vor); _autoHaken = vor; }
        }
        _vorwahl = null;
        _gewaehlt.RemoveWhere(k => alle.All(e => e.Schluessel != k || e.Karren.Unterwegs));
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
        _gewaehlt.Add(e.Schluessel);
        _autoHaken = e.Schluessel;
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

    private Control KarrenZeile(Stadtwirtschaft w, Karrenrechnung.Eintrag e)
    {
        var k = e.Karren;
        var offen = k == _karren;
        // Am Markt und unterwegs steht bei mehreren Betrieben der eigene dabei
        var mehrere = Karrenrechnung.Meine(w, _spieler!).Select(x => x.Heimat).Distinct().Count() > 1;
        var betrieb = mehrere && (k.Unterwegs || k.Zustand == KarrenZustand.AmMarkt) ? e.Heimat.Name : "";
        var zweizeilig = k.Unterwegs || betrieb.Length > 0;
        var hoehe = (offen ? KMass("zeile") + KMass("kachel") + KMass("wahl_rand") + 16 : KMass("zeile")) + (zweizeilig ? KMass("zweite") + 4 : 0);
        var knopf = Tisch.NurTastenfokus(new Button { ThemeTypeVariation = offen ? "KarrenZeileWahl" : "KarrenZeile", CustomMinimumSize = new Vector2(0, hoehe) });
        knopf.MouseFilter = MouseFilterEnum.Pass;
        knopf.TooltipText = $"{k.Name}: {k.Typ}, {UiHilfe.Anzahl(k.Daten.Sorten, "Ladefläche", "Ladeflächen")} zu je {Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)} Stück." +
                            $"\nHeimat: {e.Heimat.Name}\n{k.ZustandText(_simulation!.Zeit)}";
        knopf.Pressed += () =>
        {
            // Die angeklickte Zeile ist gewählt, samt Häkchen; weitere Karren kommen über ihr Kästchen dazu
            if (_karren == k && _gewaehlt.Contains(e.Schluessel)) return;
            _karren = k;
            _gewaehlt.Clear();
            _autoHaken = null;
            Anhaken(w, e);
            (_struktur, _sofort) = ("", true);
        };
        var innen = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        innen.AddThemeConstantOverride("separation", 4);
        innen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 0);
        (innen.OffsetLeft, innen.OffsetRight, innen.OffsetTop) = (6, -6, offen ? KMass("wahl_rand") : 1);
        knopf.AddChild(innen);
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, KMass("zeile") - 2) };
        innen.AddChild(zeile);

        var grund = w.KarrenBefehlVerboten(_spieler!, e.Heimat, e.Nr);
        var haken = new CheckBox
        {
            FocusMode = FocusModeEnum.None, ButtonPressed = _gewaehlt.Contains(e.Schluessel), Disabled = grund is not null,
            TooltipText = grund ?? "Häkchen: Dieser Karren fährt beim Losschicken mit.",
            CustomMinimumSize = new Vector2(KMass("haken"), 0), Modulate = k.Unterwegs ? Colors.Transparent : Colors.White,
        };
        haken.Toggled += an =>
        {
            if (an) _gewaehlt.Add(e.Schluessel); else _gewaehlt.Remove(e.Schluessel);
            _autoHaken = null;
            (_struktur, _sofort) = ("", true);
        };
        zeile.AddChild(haken);
        zeile.AddChild(KarrenBildchen(k, KMass("zeichen")));
        var name = Schrift(k.Name, "KarrenName");
        name.MouseFilter = MouseFilterEnum.Ignore;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zeile.AddChild(name);
        // In der Gruppe „Unterwegs“ reicht „zum Markt · noch 20 Min.“
        var rechts = k.Unterwegs ? FahrtKurz(k.ZustandText(_simulation.Zeit)) : "";
        if (rechts.Length > 0)
        {
            var angabe = Schrift(rechts, "KarrenHinweis");
            angabe.MouseFilter = MouseFilterEnum.Ignore;
            zeile.AddChild(angabe);
        }
        HBoxContainer? zweite = null;
        if (zweizeilig)
        {
            zweite = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, KMass("zweite")) };
            zweite.AddChild(new Control { CustomMinimumSize = new Vector2(KMass("haken") + KMass("zeichen"), 0), MouseFilter = MouseFilterEnum.Ignore });
            var ort = Schrift(betrieb, "TischDunkelLeise");
            ort.MouseFilter = MouseFilterEnum.Ignore;
            ort.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            ort.ClipText = true;
            ort.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            zweite.AddChild(ort);
            innen.AddChild(zweite);
        }
        if (offen)
        {
            if (k.Zustand == KarrenZustand.AmBetrieb && !k.Unterwegs) AllesAbladenKnopf(w, e, zeile);
            else if (k.Zustand == KarrenZustand.AmMarkt)
            {
                var handeln = Tisch.NurTastenfokus(Tisch.Knopf("Handeln …"));
                handeln.TooltipText = "Das Marktfenster mit diesem Karren öffnen (Preise und Marktlage).";
                handeln.Pressed += () => HandelGewuenscht?.Invoke(_betrieb!, e.Schluessel);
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

    /// <summary>„unterwegs zum Markt (noch 20 Min.)“ wird zu „zum Markt · noch 20 Min.“.</summary>
    private static string FahrtKurz(string zustand)
    {
        var text = zustand.StartsWith("unterwegs ", StringComparison.Ordinal) ? zustand["unterwegs ".Length..] : zustand;
        return text.Contains(" (noch ") && text.EndsWith(')') ? text[..^1].Replace(" (noch ", " · noch ") : text;
    }

    private void AllesAbladenKnopf(Stadtwirtschaft w, Karrenrechnung.Eintrag e, HBoxContainer zeile)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("Alles abladen"));
        var grund = w.KarrenAbladenVerboten(_spieler!, e.Heimat, e.Nr);
        knopf.Disabled = grund is not null;
        knopf.TooltipText = grund ?? "Die ganze Ladung ins Lager dieses Betriebs.";
        knopf.Pressed += () => Befehlen(new KarrenAbladen(e.Heimat.Name, e.Nr));
        zeile.AddChild(knopf);
    }
}
