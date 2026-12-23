using Reichsgilde;

static class FigurenLodKleidungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Stadtgewand: Menschen, Elb und Halblingin bei Gang, Halt und Gespräch draußen", () =>
        {
            foreach (var klip in new[] { "Gehen", "Stehen", "Reden" })
            for (int art = 0; art < 10; art++)
                Pruefe.Gleich(art is 0 or 1 or 6 or 9, FigurenLod.Stadtgewand(art, false, false, klip));
        }),
        ("Stadtgewand: Arbeitsmodell bei Last, Werkzeug und in Innenräumen", () =>
        {
            for (int art = 0; art <= 1; art++)
            {
                Pruefe.Gleich(false, FigurenLod.Stadtgewand(art, false, true, "Gehen"));
                Pruefe.Gleich(false, FigurenLod.Stadtgewand(art, true, false, "Stehen"));
                foreach (var klip in new[] { "Hacken", "Tragen", "Sitzen", "" })
                    Pruefe.Gleich(false, FigurenLod.Stadtgewand(art, false, false, klip));
            }
        }),
    };
}
