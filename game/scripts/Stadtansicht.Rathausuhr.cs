using Godot;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// <b>Turmuhr des Kölner Rathauses</b> (<c>gebaeude/koelner_rathaus.glb</c>, Fassung b15): Das Modell trägt einen Stundenzeiger
/// (<c>Zeiger_Stunde</c>, Drehpunkt im Knoten, Ruhelage XII = nach oben) am Anker <c>Anker_Uhr</c>; einen Minutenzeiger gibt es nicht
/// (Einzeigeruhr, wie im Spätmittelalter). Das Zifferblatt schaut nach +Z (zum Markt). Der Zeiger dreht im Uhrzeigersinn, von vorn gesehen also
/// negativ um +Z: −30° je Stunde und −0,5° je Minute. Gerechnet aus der Spielzeit (<see cref="Spielzeit.UhrzeitInMinuten"/> samt angebrochener
/// Minute, bei <c>LichtUhrVorgeben</c> aus der erzwungenen Stunde), nie aus der Uhr des Rechners.
/// </summary>
public partial class Stadtansicht
{
    private Node3D? _rathausZeiger;

    /// <summary>Sucht den Stundenzeiger im Modell des Rathauses (Köln) und stellt ihn auf die jetzige Zeit.</summary>
    private void RathausUhrAnlegen(Node3D? huelle)
    {
        _rathausZeiger = huelle?.FindChild("Zeiger_Stunde", true, false) as Node3D;
        if (_rathausZeiger is null) return;
        if (_simulation is { } sim) RathausUhrAktualisieren(sim.Zeit, sim.Takt.AngebrocheneMinute);
    }

    /// <summary>Winkel des Stundenzeigers um +Z in Bogenmaß für eine Uhrzeit in Minuten (12-Stunden-Zifferblatt, 0 = XII).</summary>
    public static float RathausZeigerWinkel(float uhrzeitInMinuten)
    {
        var minutenSeitZwoelf = uhrzeitInMinuten % 720f;   // 12 Stunden = 720 Minuten
        return -Mathf.DegToRad(minutenSeitZwoelf * 0.5f);  // 30° je Stunde = 0,5° je Minute, im Uhrzeigersinn = negativ
    }

    private void RathausUhrAktualisieren(Spielzeit zeit, double bruchteil)
    {
        if (_rathausZeiger is null || !IsInstanceValid(_rathausZeiger)) return;
        var minute = _lichtUhrVorgabe is { } stunde ? stunde * 60f : zeit.UhrzeitInMinuten + (float)bruchteil;
        _rathausZeiger.Rotation = new Vector3(0, 0, RathausZeigerWinkel(minute));
    }
}
