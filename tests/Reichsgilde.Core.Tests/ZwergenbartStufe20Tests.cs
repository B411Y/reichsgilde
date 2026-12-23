using Reichsgilde;

static class ZwergenbartStufe20Tests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Stufe 20: Zwergenbart bleibt erhalten, nur die lange Zwerginnenflechte trägt Silber", () =>
        {
            foreach (var form in new[] { "bart", "bartzopf", "bartgabel" })
                Pruefe.Gleich(form, FigurenBaukasten.Nahbart(4, form));
            Pruefe.Gleich("zwergin_flaum", FigurenBaukasten.Nahbart(5, "bartkurz"));
            var lang = FigurenBaukasten.Nahbart(5, "bartzopf");
            Pruefe.Gleich("zwergin_lang", lang);
            Pruefe.Gleich(true, HaarStreifen.Auswahl(lang!, HaarStreifen.Stufe.Fern).Silberring);
            Pruefe.Gleich(true, FigurenBaukasten.Nahbart(5, null) == null);
            foreach (int art in new[] { 6, 7 })
                foreach (var form in new[] { "bart", "bartzopf", "bartgabel", "bartkurz" })
                    Pruefe.Gleich(true, FigurenBaukasten.Nahbart(art, form) == null);
        }),
        ("Stufe 20: Freie Köpfe von Zwergen, Elben und Halblingen brauchen keinen Stadtschnitt", () =>
        {
            for (int art = 4; art <= 9; art++)
            {
                string variante = art % 2 == 0 ? "cotte" : "haube";
                Pruefe.Gleich(true, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Keine, variante));
                // Stadtkleidung haben davon bisher nur der Elb (6) und die Halblingin (9).
                Pruefe.Gleich(art is 6 or 9, FigurenLod.Stadtgewand(art, false, false, "Gehen"));
            }
        }),
    };
}
