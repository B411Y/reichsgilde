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
        ("Frisuren: Kein kahler Hinterkopf – als bedeckt zählt nur, wer wirklich etwas auf dem Kopf trägt", () =>
        {
            // Diese Hüte haben ein eigenes Netz in jeder Passantendatei (Zub_stroh, Zub_eisenhut); ein Barett gibt es dort nicht.
            foreach (var variante in new[] { "cotte", "rock", "bettler" })
            {
                foreach (var hut in new[] { Kopfbedeckung.Strohhut, Kopfbedeckung.Eisenhut })
                    Pruefe.Gleich(false, FigurenBaukasten.KopfFrei(hut, variante), $"{hut} über {variante}");
                Pruefe.Gleich(true, FigurenBaukasten.KopfFrei(Kopfbedeckung.Barett, variante), $"Barett über {variante}: volles Haar");
            }
        }),
        ("Stadtgewand: Ratsherr, Bürgersohn und Oberhaupt gehen draußen im Stadtgewand, nur der Menschenmann, bis zum neuen Barett mit freiem Kopf", () =>
        {
            foreach (var rolle in new[] { "Ratsherr", "Bürgersohn", "Oberhaupt" })
            {
                var tracht = FigurenBaukasten.Tracht(rolle, false);
                Pruefe.Gleich(Kopfbedeckung.Barett, tracht.Kopf, rolle);
                foreach (var variante in new[] { "cotte", "rock" })
                    for (int art = 0; art < 10; art++)
                    {
                        Pruefe.Gleich(art == 0, FigurenBaukasten.StadtkoerperErlaubt(art, rolle, tracht.Kopf, variante, "m01", false, tracht.Last), $"{rolle}, Art {art}, {variante}");
                        Pruefe.Gleich(art == 0 && FigurenBaukasten.BarettFertig, FigurenBaukasten.TraegtBarett(art, tracht.Kopf, variante), $"{rolle}, Art {art}, {variante}: Barett");
                    }
            }
        }),
        ("Stadtgewand: Gugel und Haube nur beim passenden Schnitt, Berufshüte bleiben am Arbeitsmodell", () =>
        {
            for (int art = 0; art < 10; art++)
            {
                Pruefe.Gleich(art == 0, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Kapuze, "gugel"));
                Pruefe.Gleich(art is 1 or 9, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Haube, "haube"));
                Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Kapuze, "kutte"));
                Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, Kopfbedeckung.Schleier, "gebende"));
                foreach (var hut in new[] { Kopfbedeckung.Strohhut, Kopfbedeckung.Barett, Kopfbedeckung.Eisenhut })
                    Pruefe.Gleich(false, FigurenBaukasten.StadtKopfPasst(art, hut, "haube"));
            }
        }),
    };
}
