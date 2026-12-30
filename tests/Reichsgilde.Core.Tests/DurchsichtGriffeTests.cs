using Reichsgilde;

/// <summary>Code-Durchsicht Nr. 12: Nach vielen Griffen darf ein gerade gezeigter Griff nicht vergessen werden (sonst entsteht er doppelt, die alte Figur bleibt stehen).</summary>
static class DurchsichtGriffeTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Durchsicht 12: Aufräumen der Griffliste behält laufende Griffe und wirft vergangene weg", () =>
        {
            const double jetzt = 100_000;
            var erledigt = new HashSet<(string Haus, int Nummer, long Minute)>();
            for (var i = 0; i < 400; i++) erledigt.Add(("alt", i, 1_000 + i));
            var laufend = ("Versteck", 1, (long)jetzt + 5);
            var imGriff = ("Versteck", 2, (long)jetzt - 1);
            erledigt.Add(laufend);
            erledigt.Add(imGriff);
            Taschendiebgang.ErledigteAufraeumen(erledigt, jetzt);
            Pruefe.Wahr(erledigt.Contains(laufend), "der kommende Griff, dessen Dieb schon anschleicht, muss erledigt bleiben");
            Pruefe.Wahr(erledigt.Contains(imGriff), "der Griff, der gerade läuft, muss erledigt bleiben");
            Pruefe.Gleich(2, erledigt.Count, "vergangene Griffe sind weg");
        }),
    };
}
