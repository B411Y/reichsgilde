using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>Die Verbünde (Lauf–See) der Werkstatt nach Schlüssel (Stadtansicht.Kartenwerkstatt.Wasser.cs). Ohne Godot, damit ein Test es mitübersetzen kann.</summary>
public static class Verbundliste
{
    public static Dictionary<string, Kartenrechteck> Bereiche(IEnumerable<Wasserverbund> verbuende) =>
        verbuende.ToDictionary(v => $"{v.Lauf.Name} ({v.Lauf.Nummer})–{v.See.Name} ({v.See.Nummer})", v => v.Bereich);
}
