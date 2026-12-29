namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Die Lose der Parzellen für eine Partie (Bausystem „nur Bauplätze“, Nutzer 29.12.2026: „und das zufallsgeneriert“): je Parzelle in der Reihenfolge der
/// Fronten vier Würfe – leer am Partiebeginn, Füllhaus, L-Eckhaus, breites Füllhaus.
///
/// Gewürfelt wird mit einer eigenen <see cref="Zufallsquelle"/> aus dem Startwert der Partie (wie Familienbuch und Einwohnerschaft): Die Plätze der Zeilen
/// entstehen beim ersten Abruf, und den kann auch die Darstellung auslösen. Würfe aus dem laufenden Strom hingen davon ab, wer zuerst fragt.
/// </summary>
public sealed class Zeilenlos
{
    private readonly Dictionary<string, (int Frei, int Fuell, int Ecke, int Paar)> _lose = new(StringComparer.Ordinal); // nur nachgeschlagen

    public Zeilenlos(int startwert, Stadtfronten fronten)
    {
        var zufall = new Zufallsquelle(unchecked(startwert * 139 + 83));
        foreach (var p in fronten.Parzellen)
            _lose[p.Kennung] = (zufall.Next(int.MaxValue), zufall.Next(int.MaxValue), zufall.Next(2), zufall.Next((int)Fuellhausplan.PaarNenner));
    }

    /// <summary>Rang beim Losen der leeren Parzellen (kleine zuerst).</summary>
    public int Frei(string parzelle) => _lose[parzelle].Frei;

    /// <summary>Rang beim Losen der Füllhäuser (kleine zuerst).</summary>
    public int Fuellhaus(string parzelle) => _lose[parzelle].Fuell;

    /// <summary>Darf an dieser Ecke ein L-Eckhaus stehen (jede zweite)?</summary>
    public bool Eckhaus(string parzelle) => _lose[parzelle].Ecke == 0;

    /// <summary>Wird diese Parzelle mit der nächsten ein breites Füllhaus (jedes zweite mögliche Paar)?</summary>
    public bool Paar(string parzelle) => _lose[parzelle].Paar == 0;
}
