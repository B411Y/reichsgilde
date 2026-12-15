using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Wirtschaft;

static class TestStartkartenTests
{
    // Pro Durchgang eine kalte Vorlage. Der zweite Start benutzt dieselbe Vorlage wie der erste.
    static (string? Erste, string? Zweite) Reihenfolge(int erster, int zweiter)
    {
        var vorlagen = new TestStartkarten();
        var daten = Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson);
        var (a, stadtA) = vorlagen.Partie(daten, "koeln", erster);
        var karteA = stadtA.Karte!;
        var formA = karteA.Gelaendeform;
        _ = formA.EinebnungAbholen();
        var vorher = Zustandspruefsumme.Berechnen(a);
        Pruefe.Wahr(vorher is not null, "Erste Partie ist speicherbar");

        var (b, stadtB) = vorlagen.Partie(daten, "koeln", zweiter);
        var karteB = stadtB.Karte!;
        Pruefe.Wahr(!ReferenceEquals(karteA, karteB), "Eigene Partiekarten");
        Pruefe.Wahr(!ReferenceEquals(formA, karteB.Gelaendeform), "Eigenes Gelände für die Bauflächen jeder Stadt");
        _ = karteB.Gelaendeform.EinebnungAbholen();
        karteB.BauflaechenGeaendert();
        Pruefe.Wahr(karteB.Gelaendeform.EinebnungOffen && !formA.EinebnungOffen, "Nur B muss neu einebnen");
        b.Tick();
        Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(a), "Zweiter Start und Tick ändern die erste Partie nicht");
        a.Tick();
        return (Zustandspruefsumme.Berechnen(a), Zustandspruefsumme.Berechnen(b));
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Startkarten: Zwei Partien in Köln behalten in beiden Reihenfolgen eigene Bauflächen und dieselben Prüfsummen", () =>
        {
            var (a, b) = Reihenfolge(1400, 4711);
            var (b2, a2) = Reihenfolge(4711, 1400);
            Pruefe.Wahr(a is not null && b is not null && a != b, "Zwei verschiedene Partien");
            Pruefe.Gleich(a, a2, "Startwert 1400");
            Pruefe.Gleich(b, b2, "Startwert 4711");
        }),
    };
}
