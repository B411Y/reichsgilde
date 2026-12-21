using Reichsgilde;

static class BlitzterminTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Blitztermine: wiederholte Optionen, Listen und gemischte Zeiten", () =>
        {
            var termine = Blitztermin.Lesen(["--blitzschlag=haus@m5", "--karte=greybox",
                "--blitzschlag=Rathaus@m6,Dom@2.5,werkstatt", "--blitzschlag=1"],
                meldung => throw new Exception(meldung)).ToArray();
            Pruefe.Wahr(termine.SequenceEqual(new Blitztermin[] { new("haus", 5, 0), new("Rathaus", 6, 0),
                new("Dom", null, 2.5), new("werkstatt", null, 3), new("1", null, 3) }), "Reihenfolge und Einzelzeiten");
        });

        yield return ("Blitztermine: gemeinsamer Endtermin gilt nur in der eigenen Liste", () =>
        {
            var termine = Blitztermin.Lesen(["--blitzschlag=haus", "--blitzschlag=zeile:344,zeile:88@m20",
                "--blitzschlag=Dom,Rathaus@4"], meldung => throw new Exception(meldung));
            Pruefe.Wahr(termine.SequenceEqual(new Blitztermin[] { new("haus", null, 3), new("zeile:344", 20, 0),
                new("zeile:88", 20, 0), new("Dom", null, 4), new("Rathaus", null, 4) }), "gemeinsame Termine");
        });

        yield return ("Blitztermine: fehlerhafte Einträge lösen keinen Ersatzblitz aus", () =>
        {
            var fehler = new List<string>();
            var termine = Blitztermin.Lesen(["--blitzschlag=haus@m5,,Dom@NaN,Rathaus@m7"], fehler.Add).ToArray();
            Pruefe.Gleich(2, fehler.Count);
            Pruefe.Gleich(2, termine.Length);
            Pruefe.Gleich(new Blitztermin("Rathaus", 7, 0), termine[1]);
        });
    }
}
