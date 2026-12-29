using Reichsgilde;

/// <summary>Die Wimpelstangen als Hindernisse der Wege über den Alten Markt (Stadtansicht.Festmarkt.cs trägt sie in die <see cref="Marktflaeche"/> ein).</summary>
public static class FestwimpelWegeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Festwimpel: Wege gehen um jede stehende Stange und danach wieder gerade", () =>
        {
            const float Frei = 1.1f; // Stadtansicht.FlaecheFrei
            foreach (var (x, z) in Festwimpel.Stangen)
            {
                var flaeche = new Marktflaeche(0, 0, 1, 0, 12); // Alter Markt: 24 × 24 m
                var (von, nach) = ((x - 1.5f, z), (x + 1.5f, z));
                flaeche.Kreis(x, z, Festwimpel.Stangenradius);
                var weg = flaeche.Pfad(von, nach, Frei);
                Pruefe.Wahr(weg is not null, $"kein Weg an der Stange ({x}|{z})");
                for (var i = 1; i < weg!.Count; i++)
                    for (var t = 0f; t <= 1f; t += 0.02f)
                    {
                        var (dx, dz) = (weg[i - 1].X + (weg[i].X - weg[i - 1].X) * t - x, weg[i - 1].Z + (weg[i].Z - weg[i - 1].Z) * t - z);
                        Pruefe.Wahr(MathF.Sqrt(dx * dx + dz * dz) > 0.8f, $"Weg geht durch die Stange ({x}|{z})");
                    }
                flaeche.OhneKreis(x, z, Festwimpel.Stangenradius);
                Pruefe.Gleich(0, flaeche.Hindernisse);
                Pruefe.Gleich(2, flaeche.Pfad(von, nach, Frei)!.Count);
            }
        });
    }
}
