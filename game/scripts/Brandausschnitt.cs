using System;
using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>
/// Schneidet ein Haus aus dem gemeinsamen Netz eines Zeilenabschnitts (Ruß auf den dicken Strohdächern, <c>Stadtansicht.Brandhuelle.cs</c>). Rechnet nur mit den
/// Nummern der Ecken und kennt Godot nicht (Tests: <c>BrandausschnittTests</c>).
/// </summary>
public static class Brandausschnitt
{
    /// <summary>Die Stelle eines Hauses in der Eckenfolge des Abschnittsnetzes: ab <paramref name="Von"/> so viele Einträge (<paramref name="Zahl"/>, drei je Dreieck).</summary>
    public readonly record struct Band(int Von, int Zahl);

    /// <summary>
    /// Die Dreiecke aus <paramref name="band"/> als eigenes kleines Netz: <c>Index</c> zählt die Ecken neu ab 0, <c>Quelle</c> nennt zu jeder neuen Ecke die alte.
    /// Dreiecke mit einer Ecke, für die <paramref name="ohne"/> wahr ist, fallen weg (die durchsichtigen Fransen am Saum). Ein Band außerhalb des Netzes ergibt nichts:
    /// lieber kein Ruß als der eines anderen Hauses.
    /// </summary>
    public static (int[] Index, int[] Quelle) Dreiecke(IReadOnlyList<int> index, Band band, Func<int, bool>? ohne = null)
    {
        if (band.Von < 0 || band.Zahl <= 0 || band.Von % 3 != 0 || band.Zahl % 3 != 0 || band.Von > index.Count - band.Zahl)
            return (Array.Empty<int>(), Array.Empty<int>());
        var neu = new List<int>(band.Zahl);
        var quelle = new List<int>();
        var nummer = new Dictionary<int, int>(); // alte Ecke → neue Ecke, nur nachgeschlagen
        for (var i = band.Von; i < band.Von + band.Zahl; i += 3)
        {
            if (ohne is not null && (ohne(index[i]) || ohne(index[i + 1]) || ohne(index[i + 2]))) continue;
            for (var j = 0; j < 3; j++)
            {
                var alt = index[i + j];
                if (!nummer.TryGetValue(alt, out var n))
                {
                    nummer[alt] = n = quelle.Count;
                    quelle.Add(alt);
                }
                neu.Add(n);
            }
        }
        return (neu.ToArray(), quelle.ToArray());
    }
}
