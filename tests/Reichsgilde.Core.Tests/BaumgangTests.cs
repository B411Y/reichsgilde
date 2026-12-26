using Reichsgilde;

/// <summary>
/// Baumgang der verteilten Netzsuche (Stadtansicht.Netzsuche.cs): dieselben Knoten in derselben Reihenfolge wie ein Durchlauf am Stück. Die Reihenfolge zählt,
/// weil die Vögel ihren Landeplatz nach der Stelle in der Liste würfeln.
/// </summary>
static class BaumgangTests
{
    private sealed class Knoten
    {
        public int Nummer;
        public bool Weg;
        public readonly List<Knoten> Kinder = new();
        public IEnumerable<Knoten> Darunter() => Kinder.SelectMany(k => new[] { k }.Concat(k.Darunter()));
    }

    private static Knoten Baum(Random wuerfel, int anzahl)
    {
        var alle = new List<Knoten> { new() };
        for (var i = 1; i < anzahl; i++)
        {
            var neu = new Knoten { Nummer = i };
            // manche Knoten sammeln viele Kinder (wie die Ebenen der Stadt), die meisten wenige
            alle[wuerfel.Next(3) == 0 ? wuerfel.Next(Math.Min(6, alle.Count)) : wuerfel.Next(alle.Count)].Kinder.Add(neu);
            alle.Add(neu);
        }
        return alle[0];
    }

    private static IEnumerable<List<Knoten>> Gang(Knoten wurzel, int ast) =>
        Baumgang.Haeppchen(wurzel, k => !k.Weg, k => k.Kinder.Count, k => k.Kinder, k => k.Darunter(), ast);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Baumgang: gleiche Knoten in gleicher Reihenfolge wie am Stück, bei jeder Astgröße", () =>
        {
            var wuerfel = new Random(4711);
            for (var lauf = 0; lauf < 40; lauf++)
            {
                var wurzel = Baum(wuerfel, 1 + lauf * 12);
                var soll = wurzel.Darunter().Select(k => k.Nummer).ToList();
                foreach (var ast in new[] { 0, 1, 8, 1000 })
                    Pruefe.Wahr(Gang(wurzel, ast).SelectMany(h => h).Select(k => k.Nummer).SequenceEqual(soll), $"Lauf {lauf}, Astgröße {ast}");
            }
        }),

        ("Baumgang: ein ungültiger Ast fällt samt Kindern heraus, auch wenn er erst unterwegs verschwindet", () =>
        {
            var wurzel = new Knoten();
            for (var i = 1; i <= 20; i++)
            {
                var haus = new Knoten { Nummer = i };
                haus.Kinder.Add(new Knoten { Nummer = 100 + i });
                wurzel.Kinder.Add(haus);
            }
            wurzel.Kinder[4].Weg = true;
            var gesehen = new List<int>();
            foreach (var haeppchen in Gang(wurzel, 8))
            {
                gesehen.AddRange(haeppchen.Select(k => k.Nummer));
                if (haeppchen[0].Nummer != 10) continue;
                wurzel.Kinder[14].Weg = true;  // Haus 15 wird abgerissen, während die Suche bei Haus 10 ist
                wurzel.Kinder.RemoveAt(14);
            }
            Pruefe.Wahr(gesehen.Count == 36 && !gesehen.Contains(5) && !gesehen.Contains(105) && !gesehen.Contains(15) && !gesehen.Contains(115), string.Join(",", gesehen));
        }),
    };
}
