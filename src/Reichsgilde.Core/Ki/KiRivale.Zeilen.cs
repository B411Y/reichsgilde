using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Ki;

/// <summary>
/// Häuserzeilen PR 3 (Plan 3 vom 21.11.2026): Die KI baut an der Front. Gibt es Häuserzeilen, nimmt sie für Wohnhaus und Werkstatt die
/// eingerasteten Stellen an den Straßenfronten (<see cref="Bauwesen.Frontorte"/>: dort darf das Haus bauen, Spieler- und KI-Häuser liegen
/// nie darunter, das Abriss-Geld reicht) – und davon nur die, deren Abriss-Geld in ihren Spielraum passt (nach Bau, Löhnen usw. bleibt
/// die Rücklage). Die Rangfolge bleibt wie bisher (Wohnhaus: die erste Stelle; Werkstatt: Luftlinie zum Markt, dann Karrenweg).
/// Nur wenn es an keiner Front eine Stelle gibt, sucht sie wie bisher auf dem freien Raster (<see cref="Bauwesen.Bauorte"/>) – Übergang, bis die
/// Karten nur noch Bauzonen mit Fronten haben (PR 4).
/// </summary>
public sealed partial class KiRivale
{
    /// <summary>
    /// Die Stellen, an denen die KI das Gebäude der <paramref name="vorlage"/> bauen kann (siehe oben); <paramref name="spielraum"/>: so viel
    /// Abriss-Geld darf es höchstens sein. Ohne Zeilen wie <see cref="Bauwesen.Bauorte"/>.
    /// </summary>
    internal IReadOnlyList<BauBefehl> KiBauorte(BauBefehl vorlage, double spielraum)
    {
        if (!_w.Bauen.ZeilenAktiv) return _w.Bauen.Bauorte(Konto, vorlage);
        bool Passt(BauBefehl o) => _w.Bauen.Abriss(o).Geld <= spielraum + 1e-9;
        var front = _w.Bauen.Frontorte(Konto, vorlage).Where(Passt).ToList();
        return front.Count > 0 ? front : _w.Bauen.Bauorte(Konto, vorlage).Where(Passt).ToList();
    }
}
