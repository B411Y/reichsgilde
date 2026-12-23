namespace Reichsgilde;

/// <summary>
/// Grobes Raster über den Grundriss, damit „liegt hier etwas?“ nicht jedes Mal alle Kisten der Stadt prüft. Eingetragen werden Rechtecke mit einer Nummer,
/// gefragt wird nach einer Stelle: <see cref="Bei"/> nennt alle Nummern, deren Rechteck die Stelle enthalten kann (nie zu wenige, die genaue Prüfung macht
/// der Aufrufer). Ohne Godot, damit ein Test es prüfen kann (SuchrasterTests.cs). Benutzt von der Dachsuche der Vögel (Stadtansicht.Voegel.cs).
/// </summary>
public sealed class Suchraster
{
    private static readonly List<int> Leer = new();
    private readonly Dictionary<(int X, int Z), List<int>> _zellen = new();
    private readonly float _zelle;

    /// <param name="zelle">Kantenlänge einer Zelle in Metern.</param>
    public Suchraster(float zelle) => _zelle = zelle;

    private int Zelle(float wert) => (int)MathF.Floor(wert / _zelle);

    /// <summary>Trägt das Rechteck (Ränder eingeschlossen) mit seiner Nummer ein.</summary>
    public void Eintragen(int nummer, float x0, float z0, float x1, float z1)
    {
        int zx1 = Zelle(x1), zz1 = Zelle(z1);
        for (var x = Zelle(x0); x <= zx1; x++)
            for (var z = Zelle(z0); z <= zz1; z++)
            {
                if (!_zellen.TryGetValue((x, z), out var liste)) _zellen[(x, z)] = liste = new List<int>();
                liste.Add(nummer);
            }
    }

    /// <summary>Die Nummern aller Rechtecke, die in der Zelle dieser Stelle liegen (in der Reihenfolge des Eintragens).</summary>
    public List<int> Bei(float x, float z) => _zellen.GetValueOrDefault((Zelle(x), Zelle(z)), Leer);
}
