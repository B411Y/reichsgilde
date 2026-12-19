using Reichsgilde;

static class InnenreliefTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bodenauflagen: kein Hub bei Niedrig, Mittel, Hoch, Pixel-Look oder erzwungenem POM", () =>
        {
            foreach (var modus in new Innenrelief[] { new(0, false, false), new(4, false, false),
                         new(8, true, false), new(8, false, true) })
                Pruefe.Gleich(0f, modus.Auflagehub(1, 0.02f, 1));
        }),
        ("Bodenauflagen: Ultra folgt der Materialtiefe und geht mit dem Stein in POM über", () =>
        {
            var ultra = new Innenrelief(8, false, false);
            Pruefe.Gleich(0.01f, ultra.Auflagehub(1, 0.02f, 1));
            Pruefe.Gleich(0.01f, ultra.Auflagehub(0.75f, 0.04f, Innenrelief.Nah));
            Pruefe.Gleich(0f, ultra.Auflagehub(0.25f, 0.04f, 1));
            Pruefe.Gleich(0f, ultra.Auflagehub(1, 0.04f, Innenrelief.Fern));
            float mitte = (Innenrelief.Nah + Innenrelief.Fern) / 2;
            Pruefe.Wahr(Math.Abs(ultra.Auflagehub(1, 0.04f, mitte) - 0.01f) < 1e-6f, "halber Hub");
        }),
    };
}
