using Reichsgilde;

/// <summary>Regeln des Rußstands (Russstand.cs): zwei Ziele im selben Füllhaus und ein Neubau des Abschnitts, mitten im Brand und danach.</summary>
static class RussstandTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Rußstand: Anfang bei null im Brand, ganz schwarz nach dem Laden", () =>
        {
            Pruefe.Gleich((0f, 0f), Russstand.Anfang(null, brennt: true));
            Pruefe.Gleich((1f, 1f), Russstand.Anfang(null, brennt: false));
        }),
        ("Rußstand: ein Neubau des Abschnitts behält den Stand, im Brand wie danach", () =>
        {
            Pruefe.Gleich((0.6f, 0.3f), Russstand.Anfang((0.6f, 0.3f), brennt: true));
            Pruefe.Gleich((0.6f, 0.3f), Russstand.Anfang((0.6f, 0.3f), brennt: false));
            Pruefe.Gleich((0f, 0f), Russstand.Anfang((0f, 0f), brennt: false)); // eben erst entzündet: nicht plötzlich schwarz
        }),
        ("Rußstand: das zweite Feuer im selben Haus lässt den Ruß nicht von vorn beginnen", () =>
        {
            var stand = 0f;
            foreach (var wert in new[] { 0f, 0.4f, 0.8f }) stand = Russstand.Weiter(stand, wert);
            foreach (var wert in new[] { 0f, 0.5f }) stand = Russstand.Weiter(stand, wert); // das zweite Ziel fängt an
            Pruefe.Gleich(0.8f, stand);
            Pruefe.Gleich(1f, Russstand.Weiter(stand, 1f));
        }),
        ("Rußstand: zwei Ziele im selben Haus teilen ein Feuer bis zum späteren Ende", () =>
        {
            Pruefe.Gleich<long?>(260, Russstand.GemeinsamesEnde(200, beginn: 150, ende: 260));
            Pruefe.Gleich<long?>(200, Russstand.GemeinsamesEnde(200, beginn: 150, ende: 180)); // das erste brennt länger
        }),
        ("Rußstand: sind die Flammen des ersten aus, beginnt ein neues Feuer", () =>
        {
            Pruefe.Gleich<long?>(null, Russstand.GemeinsamesEnde(200, beginn: 200, ende: 320));
            Pruefe.Gleich<long?>(null, Russstand.GemeinsamesEnde(200, beginn: 230, ende: 320));
        }),
    };
}
