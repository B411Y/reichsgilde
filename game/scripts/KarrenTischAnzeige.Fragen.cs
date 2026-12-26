using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die kleinen Fenster über dem Karrenfenster: Menge wählen (Rechtsklick), Rückfrage bei Kauf und Verkauf und die Meldung, warum etwas
/// abgebrochen wurde. Solange eines offen ist, prüft es jedes Bild gegen den jetzigen Stand.
/// </summary>
public partial class KarrenTischAnzeige
{
    private Control _schleier = null!;
    private PergamentBlatt _blatt = null!;
    private Action? _frageAuffrischen;

    private bool FrageOffen => _gebaut && _schleier.Visible;

    /// <summary>Nach dem Ablegen steht die Maus still über einer Zeile: Deren Hinweis deckte sonst die Knöpfe der kleinen Fenster zu.</summary>
    private void HinweiseRaeumen()
    {
        if (!IsInsideTree() || !FrageOffen) return;
        Tooltips.SchliessenAus(this); // nur die Hinweise dieses Fensters
        // Die Maus neu melden, damit Godot den Schleier als das Ding unter ihr kennt
        var ort = GetViewport().GetMousePosition();
        GetViewport().PushInput(new InputEventMouseMotion { Position = ort, GlobalPosition = ort }, inLocalCoords: true);
    }

    private void FrageBauen()
    {
        _schleier = new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _schleier.Draw += () => _schleier.DrawRect(new Rect2(Vector2.Zero, _schleier.Size), KFarbe("schleier"));
        _schleier.Resized += _schleier.QueueRedraw;
        AddChild(_schleier);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _schleier.AddChild(mitte);
        _blatt = new PergamentBlatt { CustomMinimumSize = new Vector2(KMass("blatt_breite"), 0) };
        mitte.AddChild(_blatt);
    }

    private void FrageSchliessen()
    {
        if (!_gebaut) return;
        _frageAuffrischen = null;
        _letzterGrund = null;
        _schleier.Visible = false;
        UiHilfe.KinderEntfernen(_blatt);
    }

    private void FragePruefen() => _frageAuffrischen?.Invoke();

    /// <summary>Ein leeres Blatt mit Überschrift; darunter hängt der Aufrufer Zeilen und Knöpfe.</summary>
    private (VBoxContainer Spalte, Label Titel) Blatt(string titel)
    {
        FrageSchliessen();
        _schleier.Visible = true;
        Callable.From(HinweiseRaeumen).CallDeferred();
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", KMass("warenluecke"));
        _blatt.AddChild(spalte);
        var kopf = Schrift(titel, "KarrenBlattTitel", zentriert: true);
        kopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        kopf.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
        spalte.AddChild(kopf);
        return (spalte, kopf);
    }

    private static List<Label> Zeilen(VBoxContainer spalte, string? ware, Stadtwirtschaft w, params string[] zeilen)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", KMass("warenluecke"));
        spalte.AddChild(reihe);
        if (ware is not null) reihe.AddChild(new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Seite = KMass("blatt_bild") });
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        reihe.AddChild(text);
        var liste = new List<Label>();
        for (var i = 0; i < zeilen.Length; i++)
        {
            var label = Schrift(zeilen[i], i == 0 ? "KarrenBlattFett" : "KarrenBlattText", zentriert: ware is null);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(KMass("mindestbreite"), 0);
            text.AddChild(label);
            liste.Add(label);
        }
        return liste;
    }

    private static HBoxContainer Knopfreihe(VBoxContainer spalte)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", KMass("warenluecke"));
        spalte.AddChild(reihe);
        return reihe;
    }

    private static Button Antwort(HBoxContainer reihe, string text, bool haupt, Action aktion)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf(text, haupt));
        knopf.CustomMinimumSize = new Vector2(KMass("menge") * 2, KMass("quadrat"));
        knopf.Pressed += aktion;
        reihe.AddChild(knopf);
        return knopf;
    }

    private void Abbruch(string grund) => Abbruch(Abgebrochen(grund));

    private string? _letzterGrund; // der Grund im offenen Abbruchfenster – geht das Karrenfenster gleich zu, steht er in der Meldungsecke

    private void Abbruch(Grund grund)
    {
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w) { Gemeldet?.Invoke("✗ " + string.Join(" ", grund.Zeilen)); return; }
        var (spalte, _) = Blatt(grund.Titel);
        _letzterGrund = string.Join(" ", grund.Zeilen);
        Zeilen(spalte, null, w, grund.Zeilen);
        Antwort(Knopfreihe(spalte), "Schließen", haupt: true, FrageSchliessen);
    }

    /// <summary>Wohin ein Rechtsklick auf diesen Platz führt: vom Lager und vom Markt auf den gewählten Karren, vom Karren ins Lager bzw. zum Verkauf.</summary>
    private Vorgang? Rechtsklickziel(Stadtwirtschaft w, Zug z) => z.Quelle switch
    {
        Quelle.Lager when _karren is not null => new Vorgang(Art.Laden, _karren, z.Ware, z.Lager, 0),
        Quelle.Markt when _karren is not null => new Vorgang(Art.Kaufen, _karren, z.Ware, null, 0),
        Quelle.Karren => new Vorgang(Art.Abladen, z.Karren!, z.Ware, z.Karren!.StandortVon(w), z.Karren!.Ladung.GetValueOrDefault(z.Ware)),
        Quelle.KarrenAmMarkt => new Vorgang(Art.Verkaufen, z.Karren!, z.Ware, null, z.Karren!.Ladung.GetValueOrDefault(z.Ware)),
        _ => null,
    };

    private void MengeFragen(Zug z)
    {
        if (_simulation?.Wirtschaft is not { } w || Rechtsklickziel(w, z) is not { } v) return;
        if (Pruefen(w, v, null, geld: false, out var hoechst) is { } grund) { Abbruch(grund); return; }
        var menge = hoechst;
        var (spalte, _) = Blatt(v.Art switch
        {
            Art.Laden => $"Wie viel {v.Ware} aufladen?", Art.Abladen => $"Wie viel {v.Ware} abladen?",
            Art.Kaufen => $"Wie viel {v.Ware} kaufen?", _ => $"Wie viel {v.Ware} verkaufen?",
        });
        var zeilen = Zeilen(spalte, v.Ware, w, v.Art == Art.Abladen ? $"Von {v.Karren.Name}" : v.Art == Art.Verkaufen ? $"Von {v.Karren.Name}" : $"Auf {v.Karren.Name}", "", "");

        var mengen = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        mengen.AddThemeConstantOverride("separation", KMass("luecke"));
        spalte.AddChild(mengen);
        mengen.AddChild(Schrift("Menge", "KarrenBlattFett"));
        var weniger = Tisch.NurTastenfokus(Tisch.QuadratKnopf("−", ""));
        mengen.AddChild(weniger);
        var feld = new LineEdit
        {
            ThemeTypeVariation = "TischMengeFeld", Text = menge.ToString(System.Globalization.CultureInfo.InvariantCulture), Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(KMass("menge"), KMass("quadrat")), SelectAllOnFocus = true,
        };
        mengen.AddChild(feld);
        var mehr = Tisch.NurTastenfokus(Tisch.QuadratKnopf("+", ""));
        mengen.AddChild(mehr);
        var alles = Tisch.NurTastenfokus(Tisch.Knopf("alles"));
        mengen.AddChild(alles);

        var reihe = Knopfreihe(spalte);
        var los = Antwort(reihe, v.Art switch { Art.Laden => "Aufladen", Art.Abladen => "Abladen", Art.Kaufen => "Kaufen …", _ => "Verkaufen …" }, haupt: true, () => { });
        Antwort(reihe, "Abbrechen", haupt: false, FrageSchliessen);

        // Eine Menge über dem Höchstwert (getippt, oder der Bestand ist inzwischen gesunken) bleibt stehen, rot, bis man neu wählt
        void Zeigen()
        {
            var gilt = menge >= 1 && menge <= hoechst;
            weniger.Disabled = menge <= 1;
            mehr.Disabled = menge >= hoechst;
            los.Disabled = !gilt;
            zeilen[2].ThemeTypeVariation = gilt ? "KarrenBlattText" : "KarrenBlattWarnung";
            Setzen(zeilen[2], gilt ? $"Höchstens {Zahlenformat.Ganz(hoechst)}." : $"Geht nicht: nur 1 bis {Zahlenformat.Ganz(hoechst)}.");
        }
        void Setze(int n)
        {
            menge = Math.Clamp(n, 0, hoechst);
            feld.ReleaseFocus();
            feld.Text = menge.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Zeigen();
        }
        weniger.Pressed += () => Setze(Math.Min(menge - 1, hoechst));
        mehr.Pressed += () => Setze(menge + 1);
        alles.Pressed += () => Setze(hoechst);
        feld.TextChanged += t => { menge = int.TryParse(t, out var n) ? n : 0; Zeigen(); };
        feld.TextSubmitted += _ => feld.ReleaseFocus();
        los.Pressed += () =>
        {
            if (_simulation?.Wirtschaft is not { } jetzt || menge <= 0 || menge > hoechst) return;
            FrageSchliessen();
            if (Pruefen(jetzt, v, menge, geld: true, out var n) is { } nein) Abbruch(nein);
            else Ausfuehren(v, n);
        };

        void Auffrischen()
        {
            if (_simulation?.Wirtschaft is not { } jetzt) return;
            if (Pruefen(jetzt, v, null, geld: false, out var neu) is { } nein) { Abbruch(nein); return; }
            hoechst = neu;
            var geld = jetzt.Daten.Allgemein.Waehrung;
            Setzen(zeilen[1], v.Art switch
            {
                Art.Laden => $"Im Lager: {Zahlenformat.Ganz(v.Lager!.ImLager(v.Ware))}",
                Art.Abladen => $"Im Lager ist Platz für {Zahlenformat.Ganz(Karrenrechnung.Lagerplatz(v.Lager!, v.Ware))}.",
                Art.Kaufen => $"Kostet {Zahlenformat.Kommazahl(jetzt.KarrenKaufpreis(v.Ware, Math.Clamp(menge, 0, hoechst)))} {geld}.",
                _ => $"Bringt {Zahlenformat.Kommazahl(jetzt.KarrenHandelBarerloes(v.Karren, v.Ware, Math.Clamp(menge, 0, hoechst)))} {geld} nach Steuer.",
            });
            Zeigen();
        }
        _frageAuffrischen = Auffrischen;
        Auffrischen();
    }

    /// <summary>Kauf und Verkauf am Markt: erst fragen, mit dem Preis, der in diesem Augenblick gilt.</summary>
    private void Rueckfrage(Vorgang v, int menge)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var kauf = v.Art == Art.Kaufen;
        var (spalte, titel) = Blatt("");
        var zeilen = Zeilen(spalte, v.Ware, w, kauf ? $"Auf {v.Karren.Name}" : $"Von {v.Karren.Name}", "");
        var reihe = Knopfreihe(spalte);
        Antwort(reihe, kauf ? "Kaufen" : "Verkaufen", haupt: true, () =>
        {
            if (_simulation?.Wirtschaft is not { } jetzt) return;
            FrageSchliessen();
            if (Pruefen(jetzt, v, menge, geld: true, out var n) is { } nein) { Abbruch(nein); return; }
            if (Eintrag(jetzt, v.Karren) is not { } e) return;
            var waren = new Dictionary<string, int> { [v.Ware] = n };
            var leer = new Dictionary<string, int>();
            Befehlen(new KarrenHandeln(e.Heimat.Name, e.Nr, kauf ? leer : waren, kauf ? waren : leer));
        });
        Antwort(reihe, "Abbrechen", haupt: false, FrageSchliessen);

        void Auffrischen()
        {
            if (_simulation?.Wirtschaft is not { } jetzt) return;
            if (Pruefen(jetzt, v, menge, geld: true, out _) is { } nein) { Abbruch(nein); return; }
            var geld = jetzt.Daten.Allgemein.Waehrung;
            var betrag = kauf ? jetzt.KarrenKaufpreis(v.Ware, menge) : jetzt.KarrenHandelBarerloes(v.Karren, v.Ware, menge);
            Setzen(titel, $"{Zahlenformat.Ganz(menge)} {v.Ware} für {Zahlenformat.Kommazahl(betrag)} {geld} {(kauf ? "kaufen" : "verkaufen")}?");
            Setzen(zeilen[1], $"In der Kasse: {Zahlenformat.Ganz(_spieler!.Vermoegen)} {geld}" + (kauf ? "" : " · Erlös nach Steuer"));
        }
        _frageAuffrischen = Auffrischen;
        Auffrischen();
    }
}
