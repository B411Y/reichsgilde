using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>Was ein Bild von einer Person zeigt, allein aus den Daten des Kerns. Ohne Godot, damit es sich prüfen lässt.</summary>
internal static class Personenbild
{
    /// <summary>
    /// Der Bart im Bild, leer für keinen. Es zählt nur, ob Volk und Geschlecht ihn tragen dürfen: Gibt es für den Kopf keine Haarsimulation, zeigt
    /// <see cref="HaarBartKopf"/> denselben Bart in Ruheform.
    /// </summary>
    public static string Bart(Volk volk, Geschlecht geschlecht, string? bart) =>
        bart != null && Bartkatalog.BaerteFuer(volk, geschlecht).Any(b => b.Kennung == bart) ? bart : "";
}
