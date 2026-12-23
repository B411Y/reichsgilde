using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Ladefenster an einem eigenen Betrieb („Karren selbst fahren“): Steht ein Karren hier, lädt der Spieler Waren aus dem Lager auf den Karren,
/// lädt Ladung ins Lager ab oder lädt „alles ab“. Je Ladefläche gehört eine Ware auf den Karren (<see cref="KarrenBeladen"/>, <see cref="KarrenAbladen"/>).
/// Von hier geht es zurück zum Transportmenü (<see cref="KarrenFahrtAnzeige"/>), um den Karren loszuschicken.
/// </summary>
public sealed class KarrenLadeAnzeige : KarrenTafel
{
    private string? _karren;
    private int _menge = 10;
    private Zahlfeld? _feld;

    // Bestände und Knopf-Sperren des gezeigten Aufbaus: ziehen ohne Neuaufbau nach (bei Mengenänderung und beim Tippen)
    private readonly List<Action> _nachziehen = new();

    // Solange das Mengenfeld den Fokus hat, bleibt die Tafel stehen (ein Neuaufbau nähme ihn samt Schreibmarke weg), Bestände und Sperren ziehen nach
    protected override bool AufbauHaelt()
    {
        if (!GodotObject.IsInstanceValid(_feld) || !_feld!.IsInsideTree() || !_feld.GetLineEdit().HasFocus()) return false;
        Nachziehen();
        return true;
    }

    private void Nachziehen()
    {
        foreach (var nachziehen in _nachziehen) nachziehen();
    }

    private List<Eintrag> Hier(Stadtwirtschaft w, Betrieb b) =>
        MeineKarren(w).Where(e => e.Karren.Zustand == KarrenZustand.AmBetrieb && e.Karren.StandortVon(w) == b).ToList();

    private static List<string> Waren(Betrieb b, Karren k) =>
        b.Zutaten.Keys.Concat(b.Artdaten.Produkte).Append(b.Produkt).Concat(b.Lager.Keys).Concat(k.Ladung.Keys)
            .Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

    protected override string Stand(Stadtwirtschaft w, Betrieb b)
    {
        (_karren, Vorwahl) = (HeutigerSchluessel(w, _karren), HeutigerSchluessel(w, Vorwahl)); // der Heimatbetrieb kann seit dem Ausbau anders heißen
        var hier = Hier(w, b);
        var gewaehlt = Gewaehlt(hier);
        return $"{string.Join(";", hier.Select(e => $"{e.Schluessel}:{LadungStand(e.Karren)}"))}|{gewaehlt?.Schluessel}|" +
               (gewaehlt is { } g ? string.Join(";", Waren(b, g.Karren).Select(x => $"{x}:{b.ImLager(x)}")) : "") + $"|{w.HausFaehrtAutomatisch(Spieler!)}";
    }

    private Eintrag? Gewaehlt(List<Eintrag> hier) => hier.FirstOrDefault(e => e.Schluessel == (Vorwahl ?? _karren)) ?? hier.FirstOrDefault();

    protected override void Aufbauen(Stadtwirtschaft w, Betrieb b)
    {
        _nachziehen.Clear();
        Titel("Karren beladen", b, "Waren aus dem Lager auf den Karren laden oder von ihm abladen. Je Ladefläche gehört eine Ware auf den Karren.");
        if (w.HausFaehrtAutomatisch(Spieler!))
        {
            Hauptmenue.Text(Inhalt, "Die Karren dieses Hauses fahren von selbst und laden selbst.", Masz("schrift"), Leise);
            return;
        }
        var hier = Hier(w, b);
        if (hier.Count == 0)
        {
            Hauptmenue.Text(Inhalt, "Hier steht kein Karren. Schickt einen Karren hierher (Karrenfahrt, Ziel dieser Betrieb).", Masz("schrift"), Leise, umbruchBreite: Masz("breite") - 60);
            Knopf(Inhalt, "Karrenfahrt …", "Das Transportmenü öffnen.", () => Weiter("fahrt", b, null));
            return;
        }
        var e = Gewaehlt(hier)!;
        _karren = e.Schluessel;
        Vorwahl = null;
        var k = e.Karren;

        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(kopf);
        Zeile(kopf, "Karren:", Schrift);
        var liste = new OptionButton { FocusMode = Control.FocusModeEnum.None, TooltipText = "Welcher der hier stehenden Karren geladen wird." };
        foreach (var x in hier) liste.AddItem(x.Heimat == b ? x.Karren.Name : $"{x.Karren.Name} ({x.Heimat.Name})");
        liste.Select(hier.IndexOf(e));
        liste.ItemSelected += i => _karren = hier[(int)i].Schluessel;
        kopf.AddChild(liste);
        string FlaechenText() => $"Ladeflächen: {Zahlenformat.Ganz(k.BelegteFlaechen)} von {Zahlenformat.Ganz(k.Daten.Sorten)} (je {Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)} Stück)";
        var flaeche = Zeile(kopf, FlaechenText(), k.BelegteFlaechen >= k.Daten.Sorten ? Warnung : Leise);
        _nachziehen.Add(() => flaeche.Text = FlaechenText());
        flaeche.TooltipText = "Jede Ladefläche trägt eine Ware, bis zu der Stückzahl je Fläche.";

        var mengenzeile = new HBoxContainer();
        mengenzeile.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(mengenzeile);
        Zeile(mengenzeile, "Menge:", Schrift);
        // Die Menge gehört nicht in den Stand: Das Zahlfeld übernimmt Getipptes beim Drücken der Maustaste (Zahlfeld.cs), ein Neuaufbau
        // könnte den gedrückten Knopf ersetzen. Stattdessen setzt jede Mengenänderung Sperre und Hinweis der Knöpfe direkt
        _feld = Zahl(mengenzeile, _menge, 9999, v =>
        {
            _menge = v;
            Nachziehen();
        }, "So viele Stück werden mit „laden“ und „abladen“ bewegt (höchstens so viele, wie da sind).");

        var raster = Raster(6, 12, true);
        void Mengenknopf(string text, string tipp, Action aktion, Func<string?> verboten)
        {
            var knopf = Knopf(raster, text, tipp, aktion);
            void Sperre()
            {
                var grund = _menge == 0 ? "Gebt eine Menge ein." : verboten();
                knopf.Disabled = grund is not null;
                knopf.TooltipText = grund ?? tipp;
            }
            Sperre();
            _nachziehen.Add(Sperre);
        }
        foreach (var kopfzeile in new[] { "", "Ware", "Lager", "Karren", "", "" }) Zeile(raster, kopfzeile, Leise);
        foreach (var ware in Waren(b, k))
        {
            int ImLager() => b.ImLager(ware);
            int AufKarren() => k.Ladung.GetValueOrDefault(ware);
            var ab = raster.GetChildCount();
            raster.AddChild(WarenIcons.Bild(ware, 32));
            Zeile(raster, ware, Schrift, Masz("spalte_ware"));
            var lagerZahl = Zeile(raster, Zahlenformat.Ganz(ImLager()), Schrift, Masz("spalte_zahl"), rechts: true);
            var karrenZahl = Zeile(raster, Zahlenformat.Ganz(AufKarren()), AufKarren() > 0 ? Akzent : Leise, Masz("spalte_zahl"), rechts: true);
            _nachziehen.Add(() => { lagerZahl.Text = Zahlenformat.Ganz(ImLager()); karrenZahl.Text = Zahlenformat.Ganz(AufKarren()); });
            // Die Menge erst beim Klick nehmen
            Dictionary<string, int> Laden() => new() { [ware] = Math.Min(_menge, b.ImLager(ware)) };
            Mengenknopf("laden", "Aus dem Lager auf den Karren laden.", () => Befehlen(new KarrenBeladen(e.Heimat.Name, e.Nr, Laden())),
                () => ImLager() == 0 ? $"Im Lager liegt keine {ware}." : w.KarrenBeladenVerboten(Spieler!, e.Heimat, e.Nr, Laden()));
            Dictionary<string, int> Abladen() => new() { [ware] = Math.Min(_menge, k.Ladung.GetValueOrDefault(ware)) };
            Mengenknopf("abladen", "Vom Karren ins Lager abladen.", () => Befehlen(new KarrenAbladen(e.Heimat.Name, e.Nr, Abladen())),
                () => AufKarren() == 0 ? $"Auf dem Karren liegt keine {ware}." : w.KarrenAbladenVerboten(Spieler!, e.Heimat, e.Nr, Abladen()));
            ZeileTipp(raster, ab, WarenTipp(w, b, ware));
        }

        Inhalt.AddChild(new HSeparator());
        var fuss = new HBoxContainer();
        fuss.AddThemeConstantOverride("separation", 10);
        Inhalt.AddChild(fuss);
        Knopf(fuss, "Alles abladen", "Die ganze Ladung des Karrens ins Lager legen.", () => Befehlen(new KarrenAbladen(e.Heimat.Name, e.Nr, null)),
            w.KarrenAbladenVerboten(Spieler!, e.Heimat, e.Nr));
        Knopf(fuss, "Karrenfahrt …", "Den Karren losschicken (Transportmenü).", () => Weiter("fahrt", b, e.Schluessel));
    }
}
