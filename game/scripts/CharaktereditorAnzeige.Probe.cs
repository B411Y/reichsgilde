using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// Prüfläufe für die ganze Figur (--editorprobe=…, docs/STARTOPTIONEN.md). Kein Teil des Spiels.
public partial class CharaktereditorAnzeige
{
    internal async void ProbeStarten(string art)
    {
        async Task Warten(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        async Task<bool> Fertig()
        {
            for (int i = 0; i < 1200 && _vorschau.FigurLaedt; i++) await Warten(.05);
            await Warten(.1);
            return !_vorschau.FigurLaedt;
        }
        try
        {
            await Fertig();
            switch (art)
            {
                case "wechsel":
                    await Wechsel(Warten, Fertig);
                    break;
                case "laden":
                    Figurbueste.ProbePause = 20000;
                    _vorschau.FigurAnsicht();
                    Setzen(Volk.Mensch, Geschlecht.Frau);
                    await Fertig();
                    GD.Print("[editorprobe] laden: " + (_vorschau.Figuranteil > .98f ? "OK, wieder ganze Figur" : "FEHLER"));
                    KopfAusOption(2);
                    await Fertig();
                    Figurbueste.ProbePause = 0;
                    break;
                case "clip":
                    GD.Print("[editorprobe] clip " + _vorschau.ClipProbe());
                    break;
                case "toenung":
                    Figurbueste.Kopftoenung = (_, ort) => Colors.White.Lerp(new Color(.55f, .75f, 1.2f), Mathf.SmoothStep(-.9f, -.3f, ort.Y));
                    await Warten(.1);
                    GD.Print("[editorprobe] toenung " + (await Fertig() ? "fertig" : "FEHLER hängt"));
                    break;
            }
        }
        catch (Exception e) { GD.PrintErr("[editorprobe] FEHLER " + e); }
    }

    private async Task Wechsel(Func<double, Task> warten, Func<Task<bool>> fertig)
    {
        void Ablauf(string name, bool gut) => GD.Print($"[editorprobe] {name}: {(gut && _vorschau.ProbeStand(_volk == Volk.Mensch) is "" ? "OK" : "FEHLER " + _vorschau.ProbeStand(_volk == Volk.Mensch))}");
        Setzen(Volk.Mensch, Geschlecht.Mann);
        await fertig();
        KopfAusOption(2);
        Setzen(Volk.Mensch, Geschlecht.Frau);
        Ablauf("Mann, Kopf 2, sofort Frau", await fertig());
        Setzen(Volk.Mensch, Geschlecht.Mann);
        await fertig();
        KopfAusOption(3); // Kopf 2 liegt jetzt vielleicht schon bereit
        Setzen(Volk.Zwerg, Geschlecht.Mann);
        await warten(.4);
        Ablauf("Mann, Kopf 3, sofort Zwerg", await fertig());
        Setzen(Volk.Mensch, Geschlecht.Mann);
        Ablauf("zurück zum Mann", await fertig());
        // B6: „Ganze Figur“ und dann „Kopf“ während des Ladens
        Figurbueste.Kopftoenung = (_, _) => Colors.White; // leert den Vorrat, damit wieder geladen wird
        Setzen(Volk.Mensch, Geschlecht.Frau);
        _vorschau.FigurAnsicht();
        _vorschau.KopfAnsicht();
        await fertig();
        GD.Print($"[editorprobe] Kopf nach Ganze Figur beim Laden: {(_vorschau.Figuranteil < .02f ? "OK" : $"FEHLER {_vorschau.Figuranteil:F2}")}");
        foreach (var frisur in new[] { "f06", "f09", "f01" })
        {
            FrisurAusOption(frisur);
            _vorschau.KopfAnsicht();
            GD.Print($"[editorprobe] {frisur}: Kopfansicht {(_ansichtKopf.ButtonPressed && _vorschau.Figuranteil == 0 ? "OK" : "FEHLER")}");
        }
        var zufall = new Random(23);
        var voelker = new[] { Volk.Mensch, Volk.Mensch, Volk.Mensch, Volk.Zwerg, Volk.Elb };
        for (int i = 0; i < 50; i++)
        {
            switch (zufall.Next(7))
            {
                case 0 or 1: Setzen(voelker[zufall.Next(voelker.Length)], zufall.Next(2) == 0 ? Geschlecht.Mann : Geschlecht.Frau); break;
                case 2 or 3: KopfAusOption(1 + zufall.Next(4)); break;
                case 4: _leinen.ButtonPressed = !_leinen.ButtonPressed; break;
                case 5: if (zufall.Next(2) == 0) _vorschau.FigurAnsicht(); else _vorschau.KopfAnsicht(); break;
                case 6: Figurbueste.Kopftoenung = (_, _) => Colors.White; break;
            }
            await warten(zufall.Next(4) * .08);
        }
        Setzen(Volk.Mensch, Geschlecht.Mann);
        _vorschau.FigurAnsicht();
        Ablauf("50 zufällige Wechsel", await fertig());
        Figurbueste.Kopftoenung = null;
        await fertig();
        GD.Print("[editorprobe] fertig");
    }
}
