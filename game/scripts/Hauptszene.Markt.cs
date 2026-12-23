using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class Hauptszene
{
    /// <summary>
    /// Klicktest (<c>--karrenammarkt=Eisen:10</c>): Ware ins Lager der eigenen Werkstatt, auf ihren ersten Karren und damit zum Markt – nur mit den
    /// Befehlen, die auch ein Spieler oder das Entwicklerfenster gibt. Ankunft und Marktzeit bringt <c>--spulen</c>.
    /// </summary>
    private void KarrenAmMarktVorbereiten(string wert, string gekauft)
    {
        var teile = wert.Split(':');
        if (teile.Length != 2 || !int.TryParse(teile[1], out var menge) || _eigeneGiesserei is not { } betrieb || _spieler is null)
        {
            Protokollieren($"--karrenammarkt={wert}: gemeint ist Ware:Menge.");
            return;
        }
        var ware = teile[0].Replace('_', ' ');
        void Senden(Befehl befehl) => _simulation.Bote.Einreihen(_spieler, befehl, e =>
        {
            if (!e.Erfolg) Protokollieren("--karrenammarkt=" + wert + ": " + e.Meldung);
        });
        Senden(new EntwicklerWare(betrieb.Name, ware, menge));
        Senden(new KarrenBeladen(betrieb.Name, 0, new Dictionary<string, int> { [ware] = menge }));
        // Auch die mit --karren eben erst bestellten fahren mit (leer), für das Aufklappmenü
        var anzahl = betrieb.Karren.Count + gekauft.Split(',', StringSplitOptions.RemoveEmptyEntries).Length;
        Senden(new KarrenLosschicken(betrieb.Name, Enumerable.Range(0, anzahl).ToArray(), null));
    }
}
