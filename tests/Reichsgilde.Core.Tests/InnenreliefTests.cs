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
        ("Innenrelief: nur Stein und Pflaster im Werkraum der Schmiede Stufe 1", () =>
        {
            var s1 = Schmiedmodell.Eins;
            Pruefe.Wahr(Innenflaeche.Stoff(s1, "Raum_Werk", "Schmied_Stein") == Innenflaeche.Stein, "Wand");
            Pruefe.Wahr(Innenflaeche.Stoff(s1, "Esse", "Schmied_Stein") == Innenflaeche.Stein, "Esse");
            Pruefe.Wahr(Innenflaeche.Stoff(s1, "Ausbau_Raum_Werk", "Pflaster") == Innenflaeche.Pflaster, "Boden");
            foreach (var (datei, knoten, stoff) in new[] { (s1, "Stufe1", "Schmied_Stein"), (s1, "Haus", "Schmied_Stein"), (s1, "FernDach", "Schmied_Stein"),
                         (s1, "Raum_Werk", "Schmied_Sand"), (s1, "Raum_Lager", "Schmied_Kalk"), (s1, "Ausbau_Raum_Werk", "Schmied_Honig"),
                         (Schmiedmodell.Zwei, "Raum_Werk", "Schmied_Stein"), (Schmiedmodell.AltInnen, "Raum_Werk", "Schmied_Stein") })
                Pruefe.Wahr(Innenflaeche.Stoff(datei, knoten, stoff) is null, $"{datei} {knoten} {stoff} bleibt");
        }),
        ("Innenrelief: Niedrig, Pixel-Look und alt aus, Mittel ohne Parallax, Netz nur in Ultra", () =>
        {
            Reliefstufe S(int boden, int parallax, bool pixel = false, bool pom = false, bool alt = false) => Innenflaeche.Stufe(boden, parallax, pixel, pom, alt);
            Pruefe.Gleich(Reliefstufe.Aus, S(0, 0));
            Pruefe.Gleich(Reliefstufe.Normal, S(1, 0));
            Pruefe.Gleich(Reliefstufe.Parallax, S(2, 4));
            Pruefe.Gleich(Reliefstufe.Netz, S(2, 8));
            Pruefe.Gleich(Reliefstufe.Parallax, S(2, 8, pom: true));
            Pruefe.Gleich(Reliefstufe.Aus, S(2, 8, pixel: true));
            Pruefe.Gleich(Reliefstufe.Aus, S(2, 8, alt: true));
        }),
        ("Innenrelief: Steine auf der alten Fläche, Fugen nach unten, nie darüber und nie durch die Bodenplatte", () =>
        {
            const float tiefe = 0.035f; // beide Schichten, materialbibliothek.json
            foreach (var stoff in new[] { Innenflaeche.Stein, Innenflaeche.Pflaster })
            {
                float vorher = -1;
                for (int i = 0; i <= 255; i++)
                {
                    float hub = Innenflaeche.Hub(i / 255f, stoff.Oben, tiefe);
                    Pruefe.Wahr(hub <= 0 && hub >= vorher, $"{stoff.Schicht} Höhe {i}: {hub}");
                    vorher = hub;
                }
                Pruefe.Gleich(0f, Innenflaeche.Hub(stoff.Oben, stoff.Oben, tiefe));
            }
            Pruefe.Wahr(Innenflaeche.Hub(0, Innenflaeche.Pflaster.Oben, tiefe) > -0.0135f, "Fuge bleibt über der Unterseite der Bodenplatte");
        }),
    };
}
