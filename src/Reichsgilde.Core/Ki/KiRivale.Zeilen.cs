using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Ki;

/// <summary>
/// Häuserzeilen PR 3 (Plan 3 vom 21.11.2026): Die KI baut an der Front. Gibt es Häuserzeilen, nimmt sie für Wohnhaus und Werkstatt die
/// eingerasteten Stellen an den Straßenfronten (<see cref="Bauwesen.Frontorte"/>: dort darf das Haus bauen, Spieler- und KI-Häuser liegen
/// nie darunter, das Abriss-Geld reicht) – und davon nur die, deren Abriss-Geld in ihren Spielraum passt (nach Bau, Löhnen usw. bleibt
/// die Rücklage). Die Rangfolge bleibt wie bisher (Wohnhaus: die erste Stelle; Werkstatt: Luftlinie zum Markt, dann Karrenweg).
/// H12 Schritt 1 (09.12.2026): Mit Zeilen baut die KI nur noch an den Fronten; der frühere Rückfall auf das freie Raster
/// (<see cref="Bauwesen.Bauorte"/>) entfällt. Gibt es keine passende Stelle, baut sie an diesem Tag nicht.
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
        return _w.Bauen.Frontorte(Konto, vorlage).Where(o => _w.Bauen.Abriss(o).Geld <= spielraum + 1e-9).ToList();
    }
}
