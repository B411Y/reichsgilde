using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// <b>Vorwärmen der Werkstätten</b> für das Setzen der Startplätze – ein Teil der <c>partial class Stadtansicht</c>. Würfeln die Häuser um ihre Plätze, steht beim Laden noch
/// keine Werkstatt. Setzt ein Rivale später seine, müsste die Stadt ihr Modell erst laden und aufbereiten (Dach- und Fensternetze, Schornsteine, Kantendaten), und das hielt
/// je Betrieb das Bild an. Darum stehen diese Modelle hinter dem Ladebildschirm schon einmal da. Alles Gerechnete hängt an Datei und Netz und bleibt, wenn sie wieder gehen.
/// </summary>
public partial class Stadtansicht
{
    private const string StartmodellKennung = "vorwaermen:";
    private Node3D? _startmodelle;

    /// <summary>Die Werkstätten, die beim Setzen der Startplätze noch kommen, jede Art einmal. <c>--vorwaermen=0</c>: keine, zum Vergleich.</summary>
    private static IReadOnlyList<Betriebsart> Startwerkstaetten(Stadtwirtschaft w) =>
        !w.StartreihenfolgeOffen || OS.GetCmdlineUserArgs().Contains("--vorwaermen=0") ? Array.Empty<Betriebsart>()
            : w.Startreihenfolge!.Haeuser.Select(h => w.Bauen.StartwahlVon(h)?.Werkstatt).OfType<Betriebsart>().Distinct().ToList();

    /// <summary>Stellt das Außenmodell dieser Werkstatt an den Blickpunkt, damit auch der Grafiktreiber seine Pipelines hinter dem Ladebildschirm übersetzt.</summary>
    private void StartmodellAufstellen(Betriebsart art)
    {
        if (_wirtschaft is not { } w) return;
        if (_startmodelle is null) AddChild(_startmodelle = new Node3D { Name = "Startwerkstaetten" });
        ModellEinsetzen(WerkstattModellDatei(w.Daten.Art(art).Beruf), _startmodelle, _kameraDrehung.Position with { Y = 0 }, new ModellZustand(Stufe: Modellstufe(1), Besitzer: Rivale), StartmodellKennung + art);
    }

    /// <summary>Räumt die Modelle weg, bevor der Ladebildschirm geht.</summary>
    public void StartmodelleAbraeumen()
    {
        if (_startmodelle is null) return;
        KnotenEntfernen(_startmodelle);
        _startmodelle = null;
        foreach (var kennung in _modellAnker.Keys.Where(k => k.StartsWith(StartmodellKennung)).ToList()) _modellAnker.Remove(kennung);
    }
}
