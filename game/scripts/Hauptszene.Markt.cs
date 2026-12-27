using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class Hauptszene
{
    /// <summary>
    /// Klicktest (<c>--karrenammarkt=Eisen:10</c>): Ware ins Lager der eigenen Werkstatt, auf ihren ersten Karren und damit zum Markt – nur mit den
    /// Befehlen, die auch ein Spieler oder das Entwicklerfenster gibt. Ankunft und Marktzeit bringt <c>--spulen</c>.
    /// </summary>
    private void KarrenAmMarktVorbereiten(string wert)
    {
        var teile = wert.Split(':');
        if (teile.Length != 2 || !int.TryParse(teile[1], out var menge) || _eigeneGiesserei is not { } betrieb || _spieler is null)
        {
            Protokollieren($"--karrenammarkt={wert}: gemeint ist Ware:Menge.");
            return;
        }
        var ware = teile[0].Replace('_', ' ');
        void Senden(Befehl befehl, Action? danach = null) => _simulation.Bote.Einreihen(_spieler, befehl, e =>
        {
            if (!e.Erfolg) Protokollieren("--karrenammarkt=" + wert + ": " + e.Meldung);
            danach?.Invoke();
        });
        Senden(new EntwicklerWare(betrieb.Name, ware, menge));
        // Erst danach steht fest, wie viele Karren der Betrieb hat (die mit --karren bestellten fahren leer mit, für das Aufklappmenü)
        Senden(new KarrenBeladen(betrieb.Name, 0, new Dictionary<string, int> { [ware] = menge }, betrieb.Karren.Count > 0 ? betrieb.Karren[0].Kennung : null),
            () => Senden(new KarrenLosschicken(betrieb.Name, Enumerable.Range(0, betrieb.Karren.Count).ToArray(), null,
                Kennungen: betrieb.Karren.Select(k => k.Kennung).ToArray())));
    }
}
