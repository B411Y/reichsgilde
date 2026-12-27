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

    /// <summary>Gesetzt, wenn nicht länger auf den Aufbau gewartet wird: Er hört am nächsten Bild auf (Hauptszene.Verlassen).</summary>
    public static bool Schliesst { get; private set; }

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
            baum.Root.GuiDisableInput = true; // auch keine Tasten mehr: Escape schlösse sonst das Spielmenü, und die Partie liefe weiter
            static bool Laedt() => Hauptszene.AufbauLaeuft || Ladebildschirm.Aktuell is not null || Stadtansicht.Vorwaermt || Vorladen.Laeuft || Brandvolumen.Laeuft;
            var anfang = Time.GetTicksMsec();
            var beimLaden = Laedt(); // dann wird auch das angefangene Nachbacken abgewartet, nicht abgebrochen
            do await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            while (!Beendenregel.Jetzt((Time.GetTicksMsec() - anfang) / 1000.0, Laedt(), Stadtansicht.Nachbackt, beimLaden));
            GD.Print($"Beenden nach {(Time.GetTicksMsec() - anfang) / 1000.0:0.00} s");
            // Das meiste stilllegen, was noch Aufträge bringt: Aufbau, Knoten (außer denen mit Always, etwa Musik) und Zeichnen; „Wird beendet …“ bleibt stehen
            Schliesst = true;
            baum.Paused = true;
            RenderingServer.RenderLoopEnabled = false;
            NotgrenzeStellen();
            for (var i = 0; i < 2; i++) await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            anfang = Time.GetTicksMsec();
            while (!Schlange.Pruefen())
            {
                OS.DelayMsec(10); // ohne Zeichnen bremst sonst nichts die Hauptschleife
                await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            }
            SchlangeMelden($"Schlange geprüft nach {(Time.GetTicksMsec() - anfang) / 1000.0:0.00} s");
        }
        catch (Exception fehler) { GD.PushError($"Beenden: {fehler}"); }
        baum.Quit(rueckgabe);
    }

    private static Schlangenende? _schlange;

    /// <summary>
    /// Nötig wegen eines Fehlers in Godot 4.7.2 (gemeldet als godotengine/godot#126038): Wartet beim Herunterfahren noch etwas in der Schlange niedriger
    /// Dringlichkeit (nach einem kalten Start Shader-Pipelines), schlafen die freien Arbeitsfäden wieder ein, ohne sich als fertig zu melden. Niemand weckt
    /// sie mehr, und <c>WorkerThreadPool::exit_languages_threads</c> wartet für immer.
    /// </summary>
    private static Schlangenende Schlange => _schlange ??= new Schlangenende(
        Schlangenende.Plaetze(ProjectSettings.GetSetting("threading/worker_pool/max_threads", -1).AsInt32() is var n and >= 0 ? n : OS.GetProcessorCount(),
            ProjectSettings.GetSetting("threading/worker_pool/low_priority_thread_ratio", 0.3f).AsSingle()),
        tun => WorkerThreadPool.AddTask(Callable.From(tun), highPriority: false, "Beenden"),
        WorkerThreadPool.IsTaskCompleted,
        kennung =>
        {
            if (WorkerThreadPool.WaitForTaskCompletion(kennung) is not Error.Ok and var fehler) GD.PushWarning($"Beenden: Auftrag {kennung}: {fehler}");
        });

    /// <summary>
    /// Letzte Prüfung, für jeden Weg hinaus (auch Testszenen, die selbst <c>Quit</c> rufen). Aufgeschoben aus <see cref="_ExitTree"/> läuft sie so spät, wie
    /// C# in Godot noch laufen kann: Der Szenenbaum ist gelöscht, gezeichnet wird nicht mehr, danach folgt fast sofort die fehlerhafte Stelle. Was während
    /// oder nach der letzten Runde noch eingereiht wird, bleibt unbemerkt; dafür gibt es die Notgrenze.
    /// </summary>
    private static void SchlangeLeeren()
    {
        NotgrenzeStellen();
        Schlange.VonVorn();
        var anfang = Time.GetTicksMsec();
        while (!Schlange.Pruefen()) OS.DelayMsec(5);
        SchlangeMelden($"letzte Prüfung der Schlange {(Time.GetTicksMsec() - anfang) / 1000.0:0.00} s");
    }

    private static bool _schlangenfehlerGemeldet;

    private static void SchlangeMelden(string text)
    {
        GD.Print($"Beenden: {text}");
        if (Schlange.Fehler is not { } fehler || _schlangenfehlerGemeldet) return;
        _schlangenfehlerGemeldet = true;
        GD.PushError($"Beenden: Schlange nicht zu Ende geprüft: {fehler.Message}");
    }

    private static bool _notgrenze;

    /// <summary>
    /// Nur falls das Schließen gar nicht endet: beendet nach <see cref="Beendenregel.Notgrenze"/> Sekunden den Prozess. Ein Spielstand ist dann nicht in
    /// Arbeit: Gespeichert wird nur auf dem Hauptfaden am Stück, und seit dem Wunsch zu beenden fängt kein Speichern mehr an.
    /// </summary>
    private static void NotgrenzeStellen()
    {
        if (_notgrenze) return;
        _notgrenze = true;
        new System.Threading.Thread(() =>
        {
            System.Threading.Thread.Sleep(TimeSpan.FromSeconds(Beendenregel.Notgrenze));
            Console.Error.WriteLine($"Beenden: nach {Beendenregel.Notgrenze} s noch nicht geschlossen, Prozess wird beendet");
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }) { IsBackground = true, Name = "Notgrenze" }.Start();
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
