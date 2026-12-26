using System;
using System.Threading.Tasks;
using Godot;
using Reichsgilde.Core.Mehrspieler;

namespace Reichsgilde;

/// <summary>Was geschieht, wenn beim Laden, in der Simulation oder in der Anzeige ein Fehler auftritt – ein Teil der <c>partial class Hauptszene</c>.</summary>
public partial class Hauptszene
{
    private const string HaltegrundStoerung = "ein Fehler im Spiel";

    private bool _simulationGestoert;
    private bool _anzeigeGemeldet;
    private readonly Fehlergruppen _zuhoererfehler = new();

    /// <summary>
    /// Lässt den Kern rechnen. Wirft eine Tafel, die dem Kern zuhört (<see cref="ZuhoererAusnahme"/>), ist der Stand der Partie in Ordnung:
    /// Das Spiel läuft weiter und speichert. Nur ein Fehler im Kern hält es an. Wird das Spiel beendet, steht die Zeit (<see cref="Beendenregel"/>).
    /// </summary>
    private void KernRechnen(Action rechnen)
    {
        if (_simulationGestoert || !Beendenregel.ZeitLaeuft(Fenster.WirdBeendet, EinzugWartetAufKern)) return;
        try { rechnen(); }
        catch (ZuhoererAusnahme fehler) { AnzeigeGestoert(fehler); }
        catch (Exception fehler) { SimulationGestoert(fehler); }
    }

    /// <summary>Jeder Fehler kommt ins Protokoll, derselbe nur einmal (sonst füllte eine kaputte Tafel es jede Minute).</summary>
    private void AnzeigeGestoert(ZuhoererAusnahme fehler)
    {
        foreach (var einer in fehler.Fehler)
            if (_zuhoererfehler.Erstmals(einer.ToString())) GD.PushError($"Anzeige, während der Kern rechnet: {einer}");
        AnzeigeGestoert();
    }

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
        if (Verlassen) return;
        SetProcess(false);
        SetProcessUnhandledInput(false);
        if (IsInstanceValid(_stadt)) _stadt.Ruhen(true);
        baum.Root.Disable3D = false; // das Laden sperrt die 3D-Welt
        Partiewahl.Ladefehler = "Die Partie ließ sich nicht laden. Eure Spielstände sind unverändert.";
        baum.ChangeSceneToFile("res://scenes/Hauptmenue.tscn");
    }
}
