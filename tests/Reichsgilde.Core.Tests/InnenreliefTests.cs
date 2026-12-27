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
        ("Innenrelief: Niedrig, Pixel-Look und alt aus, Mittel ohne Parallax, Hoch und Ultra mit", () =>
        {
            Reliefstufe S(int boden, int parallax, bool pixel = false, bool alt = false) => Innenflaeche.Stufe(boden, parallax, pixel, alt);
            Pruefe.Gleich(Reliefstufe.Aus, S(0, 0));
            Pruefe.Gleich(Reliefstufe.Normal, S(1, 0));
            Pruefe.Gleich(Reliefstufe.Parallax, S(2, 4));
            Pruefe.Gleich(Reliefstufe.Parallax, S(2, 8));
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
        ("Innenrelief: Raum A Ultra, Raum B Mittel, draußen Ultra, wieder A – der geteilte Stoff zeigt immer die Werte des Raums", () =>
        {
            var werte = new Reliefwerte(); // einer für alle Räume, wie in Oberflaechendetails
            foreach (var regel in new[] { Innenflaeche.Stein, Innenflaeche.Pflaster })
            {
                (int, float) stoff = default;
                int gesetzt = 0;
                void Raum(int boden, int parallax)
                {
                    for (int bild = 0; bild < 3; bild++)
                        if (werte.Neu(regel, Innenflaeche.Stufe(boden, parallax, false, false), parallax, out int s, out float n)) { stoff = (s, n); gesetzt++; }
                }
                Raum(2, 8);
                Pruefe.Gleich((8, regel.NormaleNah), stoff);
                Raum(1, 0);
                Pruefe.Gleich((0, regel.NormaleMittel), stoff);
                Raum(2, 8); // draußen auf Ultra gestellt, dann wieder A
                Pruefe.Gleich((8, regel.NormaleNah), stoff);
                Pruefe.Gleich(3, gesetzt);
                Raum(2, 4);
                Pruefe.Gleich((4, regel.NormaleNah), stoff);
            }
            // Der Raum selbst darf sich keinen Stand merken, der das Setzen überspringt
            var ordner = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(ordner, "game", "scripts"))) ordner = Path.GetDirectoryName(ordner.TrimEnd('/', '\\')) ?? throw new DirectoryNotFoundException("game/scripts");
            var code = File.ReadAllText(Path.Combine(ordner, "game", "scripts", "Innenmauer.cs"));
            Pruefe.Wahr(code.Contains("foreach (var regel in _regeln) _details.InnenreliefStellen(regel, stufe, schritte);") && !code.Contains("_gezeigt"), "Innenmauer.Zeigen");
        }),
        ("Innenrelief: Sehtiefe vertieft nur den Seheindruck, höchstens bis 35 mm, und dunkelt die Fugen", () =>
        {
            foreach (var stoff in new[] { Innenflaeche.Stein, Innenflaeche.Pflaster })
            {
                float tiefe = -Innenflaeche.Hub(0, stoff.Oben, 0.035f) * stoff.Sehtiefe;
                Pruefe.Wahr(tiefe is >= 0.02f and <= 0.035f, $"{stoff.Schicht}: {tiefe * 1000:0.0} mm");
                Pruefe.Wahr(stoff.Fuge is > 0 and <= 0.5f, "Fuge");
            }
        }),
        ("Schwarzbild: fertiger Raum ohne Zusatzbild, Nacharbeit beginnt im Bild des letzten Schritts", () =>
        {
            int Bilder(int nacharbeit) // so viele Bilder braucht die Nacharbeit; 0 = Raum steht schon, −1 = keine
            {
                var arbeit = new Schwarzarbeit();
                int schritte = 0, rufe = 0;
                arbeit.Beginnen([() => schritte++, () => schritte++]);
                if (nacharbeit >= 0) arbeit.Nacharbeit = () => { Pruefe.Gleich(2, schritte); return ++rufe >= nacharbeit; };
                int bilder = 1;
                while (!arbeit.Bild()) bilder++;
                Pruefe.Gleich(2, schritte);
                return bilder;
            }
            Pruefe.Gleich(2, Bilder(-1));
            Pruefe.Gleich(2, Bilder(0));
            Pruefe.Gleich(2, Bilder(1));
            Pruefe.Gleich(5, Bilder(4));
            Pruefe.Wahr(Schwarzarbeit.MillisekundenJeBild is >= 15 and <= 20, "15 bis 20 ms je Bild");
            var leer = new Schwarzarbeit { Nacharbeit = () => false };
            leer.Beginnen([]); // ein neuer Übergang erbt keine alte Nacharbeit
            Pruefe.Wahr(leer.Bild(), "leer");
        }),
    };
}
