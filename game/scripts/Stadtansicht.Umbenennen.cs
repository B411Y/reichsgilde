using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Ein Betrieb heißt seit dem Ausbau anders (<see cref="Stadtwirtschaft.BetriebUmbenannt"/>): Schild, Klickfläche, Auswahl und alles, was die
/// Stadt unter seinem Namen führt, ziehen mit. Das Gebäude selbst bleibt stehen (die neue Stufe zeigt <see cref="StufeZeigen"/>).
/// </summary>
public partial class Stadtansicht
{
    private void BetriebUmbenennen(Betrieb betrieb, string alt)
    {
        var (altKennung, neuKennung) = ("betrieb:" + alt, BetriebsKennung(betrieb));
        if (Auswahl == altKennung) Auswahl = neuKennung;
        if (_unterDerMaus == altKennung) _unterDerMaus = neuKennung;

        // Rauch, Brand und Anker stehen unter dem Betriebsnamen
        if (_modellAnker.Remove(alt, out var anker)) _modellAnker[betrieb.Name] = anker;
        if (_braende.Remove(alt, out var brand)) _braende[betrieb.Name] = brand;
        foreach (var k in _kamine)
            if (k.Kennung == alt) k.Kennung = betrieb.Name;
        foreach (var blitz in _blitze.Values)
            if (blitz.Kette is { } kette && kette.Brandkennung == alt) kette.Brandkennung = betrieb.Name; // die laufende Löschkette zielt weiter auf ihr Feuer
        _betriebNachName.Clear(); // baut sich beim nächsten Bild neu auf

        if (!_betriebe.TryGetValue(betrieb, out var ansicht)) return;
        if (ansicht.Schild is { } schild) schild.Text = betrieb.Name + (betrieb.UmbauMinuten > 0 ? " (Umbau)" : "");
        if (ansicht.Gruppe is { } gruppe) KennungTauschen(gruppe, altKennung, neuKennung);
    }

    /// <summary>Klickfläche und Schild tragen die Kennung als Metawert.</summary>
    private static void KennungTauschen(Node knoten, string alt, string neu)
    {
        if (knoten.HasMeta("kennung") && knoten.GetMeta("kennung").AsString() == alt) knoten.SetMeta("kennung", neu);
        foreach (var kind in knoten.GetChildren()) KennungTauschen(kind, alt, neu);
    }
}
