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
            Pruefe.Gleich((1f, 1f), Russstand.Anfang((1f, 1f), brennt: false));
        }),
        ("Rußstand: ein brennendes Wohnhaus schwärzt nach und nach, auch wenn der Ruß vor dem Feuer ans Modell kommt", () =>
        {
            // Der Ablauf eines Bildes: Modell mit Ruß einsetzen, dann der Stand des Brandes
            var (dach, holz) = Russstand.Anfang(null, brennt: true);
            Pruefe.Gleich(0.05f, Russstand.Weiter(dach, 0.05f));
            Pruefe.Gleich(0.02f, Russstand.Weiter(holz, 0.02f));
            // Mitten im Brand geladen oder neu gebaut: gleich auf dem Stand des Brandes
            Pruefe.Gleich(0.7f, Russstand.Weiter(Russstand.Anfang(null, brennt: true).Dach, 0.7f));
            Pruefe.Gleich(0.7f, Russstand.Weiter(Russstand.Anfang((0.6f, 0.3f), brennt: true).Dach, 0.7f));
        }),
        ("Rußstand: brennt ein schon verrußtes Wohnhaus wieder, bleibt es schwarz", () =>
        {
            var (dach, holz) = Russstand.Anfang((1f, 1f), brennt: true);
            Pruefe.Gleich((1f, 1f), (Russstand.Weiter(dach, 0f), Russstand.Weiter(holz, 0f)));
        }),
        ("Rußstand: das Spielhaus gibt dem Modell den Anfang mit, bevor das Feuer daran hängt", () =>
        {
            string Text(string datei) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "scripts", datei));
            Pruefe.Wahr(Text("Stadtansicht.Spielhaeuser.cs").Contains("Russstand.Anfang(bisher, brennt is not null)") && Text("Stadtansicht.Spielhaeuser.cs").Contains("Russ: russ)"), "Anfang aus dem Brand");
            Pruefe.Wahr(Text("Stadtansicht.Modelle.cs").Contains("BrandschadenSetzen(instanz, true, zustand.Russ)"), "ModellEinsetzen reicht ihn weiter");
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
        ("Rußstand: dasselbe Haus brennt im selben Jahr zweimal, der zweite Einschlag findet die Hülle des ersten", () =>
        {
            var erster = new Einschlag("zeile:14");
            var zweiter = new Einschlag("zeile:14");
            var fremd = new Einschlag("zeile:15");
            Pruefe.Wahr(ReferenceEquals(erster, Russstand.Anderer(new[] { fremd, erster, zweiter }, zweiter, e => e.Haus)), "übernimmt vom ersten");
            Pruefe.Wahr(Russstand.Anderer(new[] { fremd, zweiter }, zweiter, e => e.Haus) is null, "nie sich selbst, nie das Nachbarhaus");
        }),
        ("Rußstand: zum Jahreswechsel geht der Ruß erst mit dem letzten Einschlag des Hauses", () =>
        {
            var alt = new Einschlag("zeile:14");
            var spaet = new Einschlag("zeile:14");
            Pruefe.Wahr(Russstand.Anderer(new[] { spaet }, alt, e => e.Haus) is not null, "eines brennt noch: Ruß bleibt");
            Pruefe.Wahr(Russstand.Anderer(Array.Empty<Einschlag>(), spaet, e => e.Haus) is null, "keines mehr: Ruß ab");
            Pruefe.Wahr(Russstand.Anderer(new[] { new Einschlag(null) }, new Einschlag(null), e => e.Haus) is null, "ohne Haus gibt es nichts zu teilen");
        }),
    };

    sealed class Einschlag(string? haus) { public string? Haus => haus; }
}
