using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Die Stufe „Boden“ bleibt auch unter „Eigene“ eindeutig. Niedrig und Mittel behalten
    // die einfacheren Materialien und die bisherige Windbewegung ohne Maskenzugriffe.
    private static readonly string? S1Vergleich = Wasserarten.Startoption("s1vergleich");
    private static ImageTexture? _windmaske;
    private readonly List<(MultiMeshInstance3D Teil, ShaderMaterial Stoff)> _streufelsen = new();
    private bool _felsrandAn;

    private void ShaderS1Setzen(string? vergleich)
    {
        var hoch = Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch;
        if (hoch && _windmaske is null)
        {
            // Einmal für alle Pflanzen. Synchron, damit die Textur schon im ersten Bild bereitsteht.
            using var rauschen = new FastNoiseLite { Seed = 83, Frequency = 0.024f, FractalOctaves = 3 };
            using var bild = rauschen.GetSeamlessImage(256, 256);
            _windmaske = ImageTexture.CreateFromImage(bild);
            RenderingServer.GlobalShaderParameterSet("s1_windmaske", _windmaske);
        }

        // X Hex, Y Obergrenze des Felsrands in Metern, Z Wind. Der Vergleich nimmt jeweils
        // nur einen Teil heraus, ohne die restlichen Regler, die Grasmenge oder die Kamera zu ändern.
        var werte = !hoch || vergleich == "aus" ? Vector3.Zero : new Vector3(
            vergleich == "hex" ? 0f : 1f,
            vergleich switch { "fels" => 0f, "alt" => 0.46f, _ => 0.18f },
            vergleich == "wind" ? 0f : 1f);
        RenderingServer.GlobalShaderParameterSet("s1_effekte", werte);
        if (_felsrandAn == (werte.Y > 0f)) return;
        _felsrandAn = werte.Y > 0f;
        foreach (var (teil, stoff) in _streufelsen)
            if (IsInstanceValid(teil)) teil.MaterialOverride = _felsrandAn ? stoff : null;
        if (_felsrandAn && _felsBodenBild is null && _felsGelaendeBild is not null) FelsBodenBauen();
    }

    private static readonly string[] S1Zustaende = { "alle", "hex", "fels", "wind" };
    private int _s1Abschnitt = -1;
    private double _s1Zeit = -WassermessungVorlauf;
    private readonly List<double> _s1Bild = new(), _s1Gpu = new();
    private readonly List<(double Bild, double Gpu)> _s1Zeiten = new();

    /// <summary>Wie beim Wasservergleich eine Aufwärmrunde und drei Messrunden im selben Prozess.</summary>
    private void ShaderS1Messen(double delta)
    {
        if (S1Vergleich != "1" || !_karteGebaut) return;
        var rid = GetTree().Root.GetViewportRid();
        if (_s1Abschnitt < 0 && _s1Zeit == -WassermessungVorlauf)
        {
            if (Fenster.AktuelleBodenqualitaet != Bodenqualitaet.Hoch)
            {
                GD.PushError("[s1] Messung braucht Boden Hoch. Auf Niedrig und Mittel ist S1 aus.");
                GetTree().Quit(1);
                return;
            }
            RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
        }
        _s1Zeit += delta;
        if (_s1Zeit < 0) return;
        var anzahl = S1Zustaende.Length;
        if (_s1Abschnitt >= anzahl && _s1Zeit > WassermessungEinschwingen)
        {
            _s1Bild.Add(delta * 1000);
            _s1Gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid) + (Fenster.PixelGpuZeit?.Invoke() ?? 0));
        }
        if (_s1Abschnitt >= 0 && _s1Zeit < WassermessungDauer) return;
        if (_s1Abschnitt >= anzahl)
        {
            _s1Zeiten.Add((Median(_s1Bild), Median(_s1Gpu)));
            _s1Bild.Clear();
            _s1Gpu.Clear();
        }
        _s1Zeit = 0;
        if (++_s1Abschnitt < anzahl * (WassermessungRunden + 1))
        {
            ShaderS1Setzen(S1Zustaende[_s1Abschnitt % anzahl]);
            return;
        }

        var alle = (Bild: 0.0, Gpu: 0.0);
        for (var i = 0; i < anzahl; i++)
        {
            var werte = _s1Zeiten.Where((_, j) => j % anzahl == i).ToList();
            var bild = Median(werte.Select(w => w.Bild).ToList());
            var gpu = Median(werte.Select(w => w.Gpu).ToList());
            if (i == 0) alle = (bild, gpu);
            var name = i == 0 ? "alle" : "ohne " + S1Zustaende[i];
            GD.Print($"[s1] {name}: Bildzeit {bild:0.000} ms, GPU {gpu:0.000} ms, Mehrzeit mit Teil " +
                     $"Bild {alle.Bild - bild:+0.000;-0.000;0} ms, GPU {alle.Gpu - gpu:+0.000;-0.000;0} ms, " +
                     $"Bild je Runde {string.Join(" / ", werte.Select(w => w.Bild.ToString("0.000")))} ms");
        }
        GD.Print($"[s1] {RenderingServer.GetVideoAdapterName()}, Boden {Fenster.AktuelleBodenqualitaet}, Gras {Fenster.AktuellerGrasteppich}, " +
                 $"{FelsAnzahl} Felspinsel-Stücke auf der Karte, Pixel-Look {Fenster.PixelLookAn}");
        GetTree().Quit();
    }
}
