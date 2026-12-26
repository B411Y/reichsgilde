using System.Globalization;
using Godot;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

/// <summary>
/// Testszene der Würfelbühne (<c>scenes/Wuerfeltest.tscn</c>, im Editor mit F6 oder <c>--wuerfeltest=1</c>): Brett, Becher, Würfel und Stadtplan (<c>--karte=</c>) allein, ohne
/// Partie. Wie im Spiel geht am Anfang die Kerze an; Taste P fährt auf den Stadtplan und zurück.
/// Linke Maustaste auf dem Becher halten, schütteln, loslassen; Leertaste bzw. A am Controller geht ebenso. Rechte Maustaste halten dreht den Blick,
/// das Mausrad geht näher heran. Die Augen lost die Testszene aus wie sonst der Kern.
/// Startoptionen: <c>--wurfaugen=64</c> feste Augen, <c>--wurfauto=1</c> wirft selbst (<c>--wurfzahl=n</c>: danach beenden),
/// <c>--wurfbahn=gueltig|schraeg|stapel|weit</c> erzwingt eine Bahn, <c>--wurfmessung=1000</c> prüft so viele Bahnen ohne Bild und beendet sich.
/// </summary>
public partial class Wuerfeltest : Node
{
    public const string Szene = "res://scenes/Wuerfeltest.tscn";

    public static bool Angefordert => OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--wuerfeltest") || a.StartsWith("--wurfmessung"));

    private static string? Option(string name) => OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith($"--{name}="))?.Split('=', 2)[1];

    private readonly Random _zufall = new();
    private WuerfelTisch? _tisch;
    private Label _text = null!;
    private Augen _augen;
    private bool _gemeldet;
    private int _wuerfe, _ungueltig;

    public override void _Ready()
    {
        if (int.TryParse(Option("wurfmessung"), out var zahl)) { Messen(zahl); return; }
        AddChild(new Mauszeiger());
        var ebene = new CanvasLayer();
        AddChild(ebene);
        _tisch = new WuerfelTisch { Selbst = Option("wurfauto") == "1" };
        _tisch.Buehne.Vorrat.NurLage = Option("wurfbahn") switch { "gueltig" => Wurflage.Gueltig, "schraeg" => Wurflage.Schraeg, "stapel" => Wurflage.Gestapelt, _ => null };
        _tisch.Buehne.Vorrat.Weit = Option("wurfbahn") == "weit";
        ebene.AddChild(_tisch);
        _tisch.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _text = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(24, 18) };
        _text.AddThemeFontSizeOverride("font_size", 22);
        ebene.AddChild(_text);
        Auslosen();
        _tisch.Augen = () => _augen;
        _tisch.Gewuerfelt += () =>
        {
            var (a, b) = _tisch.Buehne.GezeigteAugen;
            _wuerfe++;
            GD.Print($"[wuerfel] Wurf {_wuerfe}: Kern {_augen}, gezeigt {new Augen(a, b)}, {(new Augen(a, b) == _augen ? "gleich" : "FALSCH")}");
            _ = Weiter();
        };
        _tisch.Ungueltig += () =>
        {
            _ungueltig++;
            GD.Print("[wuerfel] Der Wurf gilt nicht.");
        };
        if (Stadtkarten.Startkarte is { } karte) _tisch.Buehne.Stadtplan = new StadtplanBild(karte);
        _tisch.Buehne.KerzeLoeschen();
        _tisch.Buehne.KerzeAnzuenden();
        _tisch.Buehne.Vorbereiten();
    }

    private void Auslosen()
    {
        var fest = Option("wurfaugen");
        _augen = fest is { Length: 2 } && fest.All(c => c is >= '1' and <= '6') ? new Augen(fest[0] - '0', fest[1] - '0') : new Augen(_zufall.Next(1, 7), _zufall.Next(1, 7));
    }

    private async Task Weiter()
    {
        await ToSignal(GetTree().CreateTimer(2.5), SceneTreeTimer.SignalName.Timeout);
        if (int.TryParse(Option("wurfzahl"), out var n) && _wuerfe >= n) { GetTree().Quit(); return; }
        Auslosen();
        _tisch!.NaechsterWurf();
    }

    public override void _Process(double delta)
    {
        if (_tisch is null) return;
        var b = _tisch.Buehne;
        if (b.Bereit && !_gemeldet) GD.Print($"[wuerfel] bereit nach {(_gemeldet = true, Time.GetTicksMsec()).Item2 / 1000.0:0.0} s");
        var (x, y) = b.GezeigteAugen;
        _text.Text = b.Lage switch
        {
            Buehnenlage.Ruht when !b.Bereit => $"Die Würfel werden bereitgelegt … {b.Fortschritt:P0}",
            Buehnenlage.Ruht => "Becher mit der linken Maustaste nehmen (oder Leertaste halten)",
            Buehnenlage.InDerHand => "Schütteln und loslassen",
            Buehnenlage.Liegt => b.WurfGilt ? $"{new Augen(x, y)}{(new Augen(x, y).IstMeier ? " – Meier!" : new Augen(x, y).IstPasch ? " – Pasch" : "")}" : "Der Wurf gilt nicht",
            _ => "",
        };
        _text.Text += $"\nWürfe {_wuerfe}, ungültig {_ungueltig}, Vorrat {b.Vorrat.Anzahl}";
    }

    public override void _Input(InputEvent eingabe)
    {
        if (_tisch is null) return;
        if (eingabe is InputEventKey { Pressed: true, Echo: false, Keycode: Key.P }) _tisch.Buehne.ZumPlan(new Vector2(0.5f, 0.5f), zurueck: true);
        var a = _tisch.Buehne.Ansicht;
        if (eingabe is InputEventMouseMotion m && Input.IsMouseButtonPressed(MouseButton.Right)) a = (a.Seite - m.Relative.X * 0.3f, a.Neigung + m.Relative.Y * 0.3f, a.Weite);
        else if (eingabe is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }) a.Weite = Math.Max(0.3f, a.Weite * 0.9f);
        else if (eingabe is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }) a.Weite = Math.Min(2f, a.Weite * 1.1f);
        else return;
        _tisch.Buehne.Ansicht = a;
    }

    /// <summary>Prüflauf ohne Bild: So viele Bahnen aufzeichnen, jeden Schritt gegen Brett und Wände prüfen und für alle Augen die Startdrehung nachrechnen.</summary>
    private void Messen(int zahl)
    {
        Engine.TimeScale = 4;
        var vorrat = new WuerfelVorrat(1) { Voll = zahl };
        AddChild(vorrat);
        int n = 0, heraus = 0, unruhig = 0, falsch = 0, geprueft = 0, teilung = 0;
        var dauer = new List<float>();
        var (tief, weit) = (0f, 0f);
        var gezaehlt = new int[7];
        var beginn = Time.GetTicksMsec();
        vorrat.Aufgezeichnet += bahn =>
        {
            if (n >= zahl) return;
            n++;
            for (var w = 0; w < 2; w++)
            {
                if (bahn.Ort[w].Any(o => o.Y < 0 || Math.Abs(o.X) > WuerfelModell.BrettBreite / 2 || Math.Abs(o.Z) > WuerfelModell.BrettTiefe / 2)) heraus++; // Mitte jenseits der Fläche
                tief = Math.Max(tief, WuerfelModell.Kante / 2 - bahn.Ort[w].Min(o => o.Y));
                weit = Math.Max(weit, bahn.Ort[w].Max(o => Math.Max(Math.Abs(o.X) - WuerfelModell.BrettBreite / 2, Math.Abs(o.Z) - WuerfelModell.BrettTiefe / 2)) + WuerfelModell.Kante / 2);
            }
            if (bahn.Lage == Wurflage.Fehler) { unruhig++; GD.Print($"[wurfmessung] Fehlerbahn: Dauer {bahn.Dauer:0.00}, Enden {bahn.Ort[0][^1]} {bahn.Ort[1][^1]}"); return; }
            dauer.Add(bahn.Dauer);
            if (bahn.Aufschlaege.Count == 0) teilung++;
            if (bahn.Lage != Wurflage.Gueltig) return;
            for (var w = 0; w < 2; w++)
            {
                var ende = WuerfelVorrat.Num(bahn.Drehung[w][^1]);
                gezaehlt[WuerfelModell.Oben(ende)]++;
                for (var augen = 1; augen <= 6; augen++)
                    for (var viertel = 0; viertel < 4; viertel++)
                    {
                        // Derselbe Weg wie auf der Bühne: letzte Körperdrehung mal Startdrehung
                        var d = WuerfelModell.Startdrehung(ende, augen, viertel);
                        var (_, gezeigt) = bahn.Bei(w, bahn.Dauer);
                        geprueft++;
                        if (WuerfelModell.Oben(WuerfelVorrat.Num((gezeigt * new Quaternion(d.X, d.Y, d.Z, d.W)).Normalized())) != augen) falsch++;
                    }
            }
        };
        _ = Abwarten();

        async Task Abwarten()
        {
            vorrat.Auffuellen();
            while (n < zahl)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                vorrat.Auffuellen(); // Fehlerbahnen zählen nicht zum Vorrat
            }
            dauer.Sort();
            var g = vorrat.Gezaehlt;
            string Z(double x) => x.ToString("0.###", CultureInfo.InvariantCulture);
            GD.Print($"[wurfmessung] {n} Würfe in {Z((Time.GetTicksMsec() - beginn) / 1000.0)} s, Physik {ProjectSettings.GetSetting("physics/3d/physics_engine")}");
            GD.Print($"[wurfmessung] heraus {heraus}, Fehlerbahnen {unruhig}, tiefstes Eindringen Boden {Z(tief * 100)} mm, Wand {Z(weit * 100)} mm");
            GD.Print($"[wurfmessung] Dauer Mittel {Z(dauer.Average())} s, 95 % {Z(dauer[(int)(dauer.Count * 0.95)])} s, längste {Z(dauer[^1])} s");
            GD.Print($"[wurfmessung] gültig {g[0]}, schräg {g[1]}, gestapelt {g[2]}, Fehler {g[3]}; ohne Aufschlag {teilung}");
            GD.Print($"[wurfmessung] Augen geprüft {geprueft}, falsch {falsch}; Flächen roh 1–6: {string.Join(", ", gezaehlt.Skip(1))}");
            GetTree().Quit(heraus + falsch > 0 ? 1 : 0);
        }
    }
}
