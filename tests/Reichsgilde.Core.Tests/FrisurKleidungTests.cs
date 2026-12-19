using Reichsgilde;

static class FrisurKleidungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Frisuren: Nur freie Köpfe bekommen Karten oder Strähnen", () =>
        {
            foreach (var name in new[] { "haube", "offen", "cotte", "rock", "bettler" })
                Pruefe.Gleich(true, FigurenBaukasten.KopfFrei(Kopfbedeckung.Keine, name));
            foreach (var name in new[] { "gugel", "kutte", "gebende" })
                Pruefe.Gleich(false, FigurenBaukasten.KopfFrei(Kopfbedeckung.Keine, name));
            foreach (var kopf in Enum.GetValues<Kopfbedeckung>())
            {
                Pruefe.Gleich(kopf == Kopfbedeckung.Keine, FigurenBaukasten.KopfFrei(kopf, "haube"));
                foreach (var name in new[] { "wams", "sack" })
                    Pruefe.Gleich(true, FigurenBaukasten.KopfFrei(kopf, name));
            }
        }),
        ("Stadtgewand: Gugel und Haube nur beim passenden Schnitt, Berufshüte bleiben am Arbeitsmodell", () =>
        {
            for (int art = 0; art < 10; art++)
            {
                Pruefe.Gleich(art < 2, FigurenLod.StadtschnittVorhanden(art));
                Pruefe.Gleich(art == 0, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Kapuze, "gugel"));
                Pruefe.Gleich(art == 1, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Haube, "haube"));
                Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Kapuze, "kutte"));
                Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Schleier, "gebende"));
                foreach (var hut in new[] { Kopfbedeckung.Strohhut, Kopfbedeckung.Barett, Kopfbedeckung.Eisenhut })
                    Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, hut, "haube"));
            }
        }),
    };
}
