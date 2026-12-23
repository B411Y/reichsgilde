using System;
using System.Threading.Tasks;
using Godot;

namespace Reichsgilde;

/// <summary>Was geschieht, wenn beim Laden, in der Simulation oder in der Anzeige ein Fehler auftritt – ein Teil der <c>partial class Hauptszene</c>.</summary>
public partial class Hauptszene
{
    private const string HaltegrundStoerung = "ein Fehler im Spiel";

    private bool _simulationGestoert;
    private bool _anzeigeGemeldet;

    /// <summary>
    /// Ein halber Takt macht den Stand unzuverlässig: Die Simulation rechnet nicht mehr weiter, die Zeit steht und es wird nicht mehr
    /// automatisch gespeichert, damit der letzte gute Spielstand bleibt.
    /// </summary>
    private void SimulationGestoert(Exception fehler)
    {
        _simulationGestoert = true;
        GD.PushError($"Simulation: {fehler}");
        _simulation.Takt.Anhalten(HaltegrundStoerung);
        Protokollieren("✗ Im Spiel ist ein Fehler aufgetreten. Die Zeit bleibt stehen, es wird nicht mehr automatisch gespeichert. Bitte ladet den letzten Spielstand.");
    }

    private void AnzeigeGestoert()
    {
        if (_anzeigeGemeldet) return;
        _anzeigeGemeldet = true;
        Protokollieren("✗ Ein Teil der Anzeige hat einen Fehler. Speichert am besten und startet das Spiel neu.");
    }

    /// <summary>
    /// Der Aufbau unter dem Ladebildschirm ist gescheitert: Ladebildschirm schließen und mit einer Meldung zurück ins Hauptmenü,
    /// statt für immer zu laden.
    /// </summary>
    private async Task LadenGescheitert(Exception fehler)
    {
        GD.PushError($"Aufbau der Partie: {fehler}");
        var baum = (SceneTree)Engine.GetMainLoop();
        await Ladebildschirm.Bild(baum); // ein eben erst geöffneter Ladebildschirm hängt dann im Baum und lässt sich schließen
        Ladebildschirm.Aktuell?.Schliessen();
        if (!IsInstanceValid(this)) return;
        SetProcess(false);
        SetProcessUnhandledInput(false);
        if (IsInstanceValid(_stadt)) _stadt.Ruhen(true);
        baum.Root.Disable3D = false; // das Laden sperrt die 3D-Welt
        Partiewahl.Ladefehler = "Die Partie ließ sich nicht laden. Eure Spielstände sind unverändert.";
        baum.ChangeSceneToFile("res://scenes/Hauptmenue.tscn");
    }
}
