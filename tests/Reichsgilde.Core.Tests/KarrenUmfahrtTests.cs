using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>Umfahrt der Karren um den Block (Karrennetz.Umfahrt, Darstellung KW-6).</summary>
static class KarrenUmfahrtTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Umfahrt um den Block ohne die Zufahrtskante", UmDenBlock);
        yield return ("Umfahrt: Sackgasse ohne Umweg gibt null", Sackgasse);
    }

    // Höhen spielen für die Wegwahl keine Rolle: das Gelände der Greybox
    static Gelaendeform Gelaende => Stadtkarte.AusDatei(Datenpfad.Karte("greybox")).Gelaendeform;

    static Kartenort O(double x, double z) => new(x, z);

    // Zufahrt von unten über (0|50) bis zum Halt (0|90); der Block rechts daneben: (0|100) – (40|100) – (40|50) – (0|50)
    static void UmDenBlock()
    {
        var linien = new List<IReadOnlyList<Kartenort>>
        {
            new[] { O(0, 0), O(0, 50), O(0, 100) },
            new[] { O(0, 100), O(40, 100), O(40, 50), O(0, 50) },
        };
        var netz = new Karrennetz(linien, Gelaende);
        var zufahrt = new[] { O(0, 0), O(0, 50), O(0, 90) };
        var u = netz.Umfahrt(zufahrt, 30, 500);
        Pruefe.Wahr(u is not null, "Umfahrt gefunden");
        var (punkte, nummer) = u!.Value;
        Pruefe.Gleich(1, nummer);
        Pruefe.Gleich(5, punkte.Count);
        Pruefe.Ungefaehr(0, punkte[0].Abstand(O(0, 90)), 1e-9);
        Pruefe.Ungefaehr(0, punkte[1].Abstand(O(0, 100)), 1e-9);
        Pruefe.Ungefaehr(0, punkte[^1].Abstand(O(0, 50)), 1e-9);
        Pruefe.Ungefaehr(140, punkte.Zip(punkte.Skip(1), (a, b) => a.Abstand(b)).Sum(), 1e-9);
        // zu kurz erlaubt: kein Weg
        Pruefe.Wahr(netz.Umfahrt(zufahrt, 30, 100) is null, "Höchstlänge");
    }

    static void Sackgasse()
    {
        var netz = new Karrennetz(new List<IReadOnlyList<Kartenort>> { new[] { O(0, 0), O(0, 50), O(0, 100) } }, Gelaende);
        Pruefe.Wahr(netz.Umfahrt(new[] { O(0, 0), O(0, 50), O(0, 90) }, 30, 500) is null, "keine Umfahrt in der Sackgasse");
    }
}
