using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly string[] S7Zustaende = { "alle", "S7" };
    private static readonly string[] S1Zustaende = { "alle", "hex", "fels", "wind" };
    private int _shaderAbschnitt = -1;
    private double _shaderZeit = -WassermessungVorlauf;
    private readonly List<double> _shaderBild = new(), _shaderGpu = new();
    private readonly List<(double Bild, double Gpu)> _shaderZeiten = new();

    /// <summary>Wie beim Wasservergleich eine Aufwärmrunde und drei Messrunden im selben Prozess.</summary>
    private void ShaderMessen(double delta)
    {
        if (!_karteGebaut || (!S7Vergleich && S1Vergleich != "1")) return;
        var kennung = S7Vergleich ? "s7" : "s1";
        var zustaende = S7Vergleich ? S7Zustaende : S1Zustaende;
        var rid = GetTree().Root.GetViewportRid();
        if (_shaderAbschnitt < 0 && _shaderZeit == -WassermessungVorlauf)
        {
            if (S7Vergleich ? !S7An : Fenster.AktuelleBodenqualitaet != Bodenqualitaet.Hoch)
            {
                GD.PushError(S7Vergleich ? "[s7] Messung braucht mindestens Boden Mittel und aktives S7." : "[s1] Messung braucht Boden Hoch. Auf Niedrig und Mittel ist S1 aus.");
                GetTree().Quit(1);
                return;
            }
            RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
        }
        _shaderZeit += delta;
        if (_shaderZeit < 0) return;
        var anzahl = zustaende.Length;
        if (_shaderAbschnitt >= anzahl && _shaderZeit > WassermessungEinschwingen)
        {
            _shaderBild.Add(delta * 1000);
            _shaderGpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid) + (Fenster.PixelGpuZeit?.Invoke() ?? 0));
        }
        if (_shaderAbschnitt >= 0 && _shaderZeit < WassermessungDauer) return;
        if (_shaderAbschnitt >= anzahl)
        {
            _shaderZeiten.Add((Median(_shaderBild), Median(_shaderGpu)));
            _shaderBild.Clear();
            _shaderGpu.Clear();
        }
        _shaderZeit = 0;
        if (++_shaderAbschnitt < anzahl * (WassermessungRunden + 1))
        {
            var zustand = zustaende[_shaderAbschnitt % anzahl];
            if (S7Vergleich)
            {
                _s7VergleichAus = zustand == "S7";
                ShaderS7Setzen();
            }
            else ShaderS1Setzen(zustand);
            return;
        }

        var alle = (Bild: 0.0, Gpu: 0.0);
        for (var i = 0; i < anzahl; i++)
        {
            var werte = _shaderZeiten.Where((_, j) => j % anzahl == i).ToList();
            var bild = Median(werte.Select(w => w.Bild).ToList());
            var gpu = Median(werte.Select(w => w.Gpu).ToList());
            if (i == 0) alle = (bild, gpu);
            var name = i == 0 ? (S7Vergleich ? "mit S7" : "alle") : "ohne " + zustaende[i];
            GD.Print($"[{kennung}] {name}: Bildzeit {bild:0.000} ms, GPU {gpu:0.000} ms, Mehrzeit mit Teil " +
                     $"Bild {alle.Bild - bild:+0.000;-0.000;0} ms, GPU {alle.Gpu - gpu:+0.000;-0.000;0} ms, " +
                     $"Bild je Runde {string.Join(" / ", werte.Select(w => w.Bild.ToString("0.000")))} ms");
        }
        GD.Print($"[{kennung}] {RenderingServer.GetVideoAdapterName()}, Voreinstellung {Fenster.AktuelleVoreinstellung}, " +
                 $"Boden {Fenster.AktuelleBodenqualitaet}, Gras {Fenster.AktuellerGrasteppich}, " +
                 $"{FelsAnzahl} Felspinsel-Stücke auf der Karte, Pixel-Look {Fenster.PixelLookAn}");
        GetTree().Quit();
    }
}
