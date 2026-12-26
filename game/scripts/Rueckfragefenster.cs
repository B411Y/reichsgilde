using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Warum ein Vorgang nicht (mehr) geht: Überschrift und Zeilen des Abbruchfensters.</summary>
public sealed record Grund(string Titel, params string[] Zeilen)
{
    public static Grund Abgebrochen(params string[] zeilen) => new("Abgebrochen", zeilen);
}

/// <summary>
/// Die kleinen Fenster über Karren- und Marktfenster: ein Schleier und darauf ein Blatt. Hier liegt die eine Rückfrage bei Kauf und Verkauf
/// und die Meldung, warum etwas abgebrochen wurde. Solange ein Fenster offen ist, prüft es jedes Bild gegen den jetzigen Stand
/// (<see cref="Pruefen"/>). Liest den Kern nur; Maße und Farben kommen aus dem Thema („KarrenFenster“).
/// </summary>
public partial class Rueckfragefenster : Control
{
    private readonly PergamentBlatt _blatt = new();

    /// <summary>Läuft jedes Bild, solange das Fenster offen ist.</summary>
    public Action? Auffrischen { get; set; }

    /// <summary>Der Grund im offenen Abbruchfenster – geht das Fenster darunter gleich zu, steht er in der Meldungsecke.</summary>
    public string? LetzterGrund { get; private set; }

    /// <summary>Ein Abbruch, während das Fenster darunter nicht zu sehen ist.</summary>
    public event Action<string>? Gemeldet;

    public bool Offen => Visible;

    private static int Mass(string name) => FensterStil.Mass(name, "KarrenFenster");

    public Rueckfragefenster()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        Draw += () => DrawRect(new Rect2(Vector2.Zero, Size), FensterStil.Farbe("schleier", "KarrenFenster"));
        Resized += QueueRedraw;
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        _blatt.CustomMinimumSize = new Vector2(Mass("blatt_breite"), 0);
        mitte.AddChild(_blatt);
    }

    public void Schliessen()
    {
        Auffrischen = null;
        LetzterGrund = null;
        Visible = false;
        UiHilfe.KinderEntfernen(_blatt);
    }

    public void Pruefen() => Auffrischen?.Invoke();

    /// <summary>Ein leeres Blatt mit Überschrift; darunter hängt der Aufrufer Zeilen und Knöpfe.</summary>
    public (VBoxContainer Spalte, Label Titel) Blatt(string titel)
    {
        Schliessen();
        Visible = true;
        Callable.From(HinweiseRaeumen).CallDeferred();
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", Mass("warenluecke"));
        _blatt.AddChild(spalte);
        var kopf = Schrift(titel, "KarrenBlattTitel", zentriert: true);
        kopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        kopf.CustomMinimumSize = new Vector2(Mass("mindestbreite"), 0);
        spalte.AddChild(kopf);
        return (spalte, kopf);
    }

    /// <summary>Nach dem Ablegen steht die Maus still über einer Zeile: Deren Hinweis deckte sonst die Knöpfe der kleinen Fenster zu.</summary>
    private void HinweiseRaeumen()
    {
        if (!IsInsideTree() || !Offen) return;
        Tooltips.SchliessenAus(GetParent<Control>()); // nur die Hinweise des Fensters darunter
        // Die Maus neu melden, damit Godot den Schleier als das Ding unter ihr kennt
        var ort = GetViewport().GetMousePosition();
        GetViewport().PushInput(new InputEventMouseMotion { Position = ort, GlobalPosition = ort }, inLocalCoords: true);
    }

    public static List<Label> Zeilen(VBoxContainer spalte, string? ware, Stadtwirtschaft w, params string[] zeilen)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", Mass("warenluecke"));
        spalte.AddChild(reihe);
        if (ware is not null) reihe.AddChild(new Warenbild(ware, Warenwertigkeit.Stufe(w.Daten, ware), gross: false) { Seite = Mass("blatt_bild") });
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        reihe.AddChild(text);
        var liste = new List<Label>();
        for (var i = 0; i < zeilen.Length; i++)
        {
            var label = Schrift(zeilen[i], i == 0 ? "KarrenBlattFett" : "KarrenBlattText", zentriert: ware is null);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(Mass("mindestbreite"), 0);
            text.AddChild(label);
            liste.Add(label);
        }
        return liste;
    }

    public static HBoxContainer Knopfreihe(VBoxContainer spalte)
    {
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", Mass("warenluecke"));
        spalte.AddChild(reihe);
        return reihe;
    }

    public static Button Antwort(HBoxContainer reihe, string text, bool haupt, Action aktion)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf(text, haupt));
        knopf.CustomMinimumSize = new Vector2(Mass("menge") * 2, Mass("quadrat"));
        knopf.Pressed += aktion;
        reihe.AddChild(knopf);
        return knopf;
    }

    public void Abbruch(Stadtwirtschaft? w, Grund grund)
    {
        if (w is null || GetParent() is not Control { Visible: true }) { Gemeldet?.Invoke("✗ " + string.Join(" ", grund.Zeilen)); return; }
        var (spalte, _) = Blatt(grund.Titel);
        LetzterGrund = string.Join(" ", grund.Zeilen);
        Zeilen(spalte, null, w, grund.Zeilen);
        Antwort(Knopfreihe(spalte), "Schließen", haupt: true, Schliessen);
    }

    /// <summary>
    /// Kauf oder Verkauf am Markt: erst fragen, mit dem Preis, der in diesem Augenblick gilt. Ändert sich etwas, das den Handel verhindert,
    /// bricht die Frage mit einer Meldung ab; bestätigt wird nur nach nochmaliger Prüfung.
    /// </summary>
    public void Handel(Simulation simulation, Konto spieler, Karren karren, string ware, bool kauf, int menge, Action<KarrenHandeln> senden)
    {
        if (simulation.Wirtschaft is not { } w) return;
        var (spalte, titel) = Blatt("");
        var zeilen = Zeilen(spalte, ware, w, kauf ? $"Auf {karren.Name}" : $"Von {karren.Name}", "");

        Grund? Stand(Stadtwirtschaft jetzt, out Karrenrechnung.Eintrag? e)
        {
            e = Karrenrechnung.Meine(jetzt, spieler).FirstOrDefault(x => x.Karren == karren);
            if (e is null) return Grund.Abgebrochen("Der Karren ist nicht mehr da.");
            if (jetzt.KarrenBefehlVerboten(spieler, e.Heimat, e.Nr) is { } gesperrt) return Grund.Abgebrochen(gesperrt);
            return HandelPruefen(jetzt, spieler, e, ware, kauf, menge, menge, geld: true, out _);
        }

        var reihe = Knopfreihe(spalte);
        Antwort(reihe, kauf ? "Kaufen" : "Verkaufen", haupt: true, () =>
        {
            if (simulation.Wirtschaft is not { } jetzt) return;
            Schliessen();
            if (Stand(jetzt, out var e) is { } nein) { Abbruch(jetzt, nein); return; }
            var waren = new Dictionary<string, int> { [ware] = menge };
            var leer = new Dictionary<string, int>();
            senden(new KarrenHandeln(e!.Heimat.Name, e.Nr, kauf ? leer : waren, kauf ? waren : leer));
        });
        Antwort(reihe, "Abbrechen", haupt: false, Schliessen);

        void Zeigen()
        {
            if (simulation.Wirtschaft is not { } jetzt) return;
            if (Stand(jetzt, out _) is { } nein) { Abbruch(jetzt, nein); return; }
            var geld = jetzt.Daten.Allgemein.Waehrung;
            var betrag = kauf ? jetzt.KarrenKaufpreis(ware, menge) : jetzt.KarrenHandelBarerloes(karren, ware, menge);
            Setzen(titel, $"{Zahlenformat.Ganz(menge)} {ware} für {Zahlenformat.Kommazahl(betrag)} {geld} {(kauf ? "kaufen" : "verkaufen")}?");
            Setzen(zeilen[1], $"In der Kasse: {Zahlenformat.Ganz(spieler.Vermoegen)} {geld}" + (kauf ? "" : " · Erlös nach Steuer"));
        }
        Auffrischen = Zeigen;
        Zeigen();
    }

    /// <summary>
    /// Geht dieser Handel jetzt? Null: ja, <paramref name="menge"/> ist dann die Stückzahl (<paramref name="wunsch"/>, ohne ihn so viel, wie
    /// passt bzw. höchstens <paramref name="gewaehlt"/>). <paramref name="geld"/>: beim Kauf auch die Kasse prüfen.
    /// </summary>
    public static Grund? HandelPruefen(Stadtwirtschaft w, Konto spieler, Karrenrechnung.Eintrag e, string ware, bool kauf, int? wunsch, int gewaehlt,
        bool geld, out int menge)
    {
        menge = 0;
        var k = e.Karren;
        var passend = kauf ? Marktrechnung.Platz(k, ware) : Math.Min(gewaehlt, k.Ladung.GetValueOrDefault(ware));
        if (passend <= 0 && !kauf) return Grund.Abgebrochen($"{k.Name} hat keine Ware „{ware}“ mehr geladen.");
        var probe = new Dictionary<string, int> { [ware] = Math.Max(1, wunsch ?? passend) };
        var leer = new Dictionary<string, int>();
        var verboten = w.KarrenHandelnVerboten(spieler, e.Heimat, e.Nr, kauf ? leer : probe, kauf ? probe : leer);
        var stueck = wunsch ?? passend;
        var zuTeuer = kauf && stueck > 0 && w.KarrenKaufpreis(ware, stueck) > spieler.Vermoegen;
        if (geld && zuTeuer)
            return new Grund("Nicht genug Geld", $"{Zahlenformat.Ganz(stueck)} {ware} kosten {Zahlenformat.Kommazahl(w.KarrenKaufpreis(ware, stueck))} {w.Daten.Allgemein.Waehrung}.",
                $"In der Kasse: {Zahlenformat.Kommazahl(spieler.Vermoegen)} {w.Daten.Allgemein.Waehrung}.", "Es wurde nichts gekauft.");
        // Die Geldmeldung des Kerns gilt hier nicht, solange nur die Menge gefragt wird
        if (verboten is not null && !zuTeuer) return Grund.Abgebrochen(verboten);
        if (passend <= 0) return Grund.Abgebrochen($"Auf {k.Name} passt nichts mehr.");
        if (wunsch is { } n && n > passend) return Grund.Abgebrochen($"Jetzt gehen nur noch {Zahlenformat.Ganz(passend)} {ware}.");
        menge = wunsch ?? passend;
        return null;
    }

    private static Label Schrift(string text, string typ, bool zentriert = false) => new()
    {
        Text = text, ThemeTypeVariation = typ, VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = zentriert ? HorizontalAlignment.Center : HorizontalAlignment.Left, MouseFilter = MouseFilterEnum.Pass,
    };

    private static void Setzen(Label label, string text)
    {
        if (label.Text != text) label.Text = text;
    }
}
