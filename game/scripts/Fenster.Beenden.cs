using System;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Der eine Weg, das Spiel zu beenden (Knöpfe, Fenster-X, SIGTERM, Testskripte). Wer mitten in laufender Arbeit beendet (Laden, Nachbacken),
/// ließ das Windows-Spiel oft abstürzen; darum wird erst gewartet, höchstens <see cref="Beendenregel.Hoechstens"/> Sekunden.
/// </summary>
public partial class Fenster
{
    /// <summary>Gesetzt, sobald beendet wird: Neue Hintergrundarbeit fängt dann nicht mehr an.</summary>
    public static bool WirdBeendet { get; private set; }

    /// <summary>Was das Fenster-X stattdessen tut (Kartenwerkstatt: erst nach ungespeicherten Änderungen fragen); null = beenden.</summary>
    public static Action? BeimSchliessen { get; set; }

    public static void Beenden(int rueckgabe = 0)
    {
        if (_instanz is null) { ((SceneTree)Engine.GetMainLoop()).Quit(rueckgabe); return; }
        if (WirdBeendet) return;
        WirdBeendet = true;
        _instanz.BeendenLaufen(rueckgabe);
    }

    public override void _Notification(int was)
    {
        if (was != NotificationWMCloseRequest || WirdBeendet) return;
        if (BeimSchliessen is { } fragen) fragen();
        else Beenden();
    }

    private async void BeendenLaufen(int rueckgabe)
    {
        var baum = GetTree();
        try
        {
            BeendenAnzeigen();
            static bool Laedt() => Hauptszene.AufbauLaeuft || Ladebildschirm.Aktuell is not null || Stadtansicht.Vorwaermt || Vorladen.Laeuft || Brandvolumen.Laeuft;
            var anfang = Time.GetTicksMsec();
            var beimLaden = Laedt(); // dann wird auch das angefangene Nachbacken abgewartet, nicht abgebrochen
            do await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            while (!Beendenregel.Jetzt((Time.GetTicksMsec() - anfang) / 1000.0, Laedt(), Stadtansicht.Nachbackt, beimLaden));
            GD.Print($"Beenden nach {(Time.GetTicksMsec() - anfang) / 1000.0:0.00} s");
            for (var i = 0; i < 2; i++) await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        }
        catch (Exception fehler) { GD.PushError($"Beenden: {fehler}"); }
        baum.Quit(rueckgabe);
    }

    private void BeendenAnzeigen()
    {
        var ebene = new CanvasLayer { Layer = 130, Name = "Beenden" }; // über dem Ladebildschirm
        var grund = new ColorRect { Color = new Color(0.09f, 0.075f, 0.06f, 0.85f), MouseFilter = Control.MouseFilterEnum.Stop };
        grund.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var text = new Label { Text = "Wird beendet …", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        text.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        text.AddThemeColorOverride("font_color", new Color(0.95f, 0.9f, 0.78f));
        grund.AddChild(text);
        ebene.AddChild(grund);
        AddChild(ebene);
    }
}
