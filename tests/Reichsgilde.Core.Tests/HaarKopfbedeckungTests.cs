using Reichsgilde;

static class HaarKopfbedeckungTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Haaransatz bei freiem Kopf und unter dem Barett", () =>
        {
            foreach (var schnitt in Enum.GetValues<HaarRuhe.Schnitt>())
                Pruefe.Gleich(schnitt is HaarRuhe.Schnitt.Frei or HaarRuhe.Schnitt.Barett, HaarRuhe.MitAnsatz(schnitt));
        });

        yield return ("Barett: Das Haar endet am Rand, darunter bleibt es bei jeder Männerfrisur stehen", () =>
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/daten"))) d = d.Parent;
            foreach (var datei in Enumerable.Range(1, 10).Select(i => Path.Combine(d!.FullName, $"game/assets/modelle/figuren/frisuren/karten/m{i:00}.karte.gz")).Where(File.Exists))
            {
                var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(datei));
                foreach (var stufe in Enum.GetValues<HaarRuhe.Stufe>())
                {
                    var name = Path.GetFileName(datei) + " " + stufe;
                    var frei = HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Frei, stufe).SelectMany(k => k.Punkte).ToArray();
                    var barett = HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Barett, stufe).SelectMany(k => k.Punkte).ToArray();
                    Pruefe.Wahr(frei.Any(p => p.Y > HaarRuhe.Barettrand + .01f), name + ": frei reicht das Haar über den Rand");
                    Pruefe.Wahr(barett.Length > 0 && barett.All(p => p.Y <= HaarRuhe.Barettrand + .0001f), name + ": nichts über dem Rand");
                    Pruefe.Wahr(Math.Abs(barett.Min(p => p.Y) - frei.Min(p => p.Y)) < .0001f, name + ": unten gleich lang");
                }
            }
        });

        yield return ("Elbenflechten bleiben in beiden VAT-Stufen rund und außerhalb des Rocks", () =>
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/daten"))) d = d.Parent;
            var datei = Path.Combine(d!.FullName, "game/assets/modelle/figuren/frisuren/karten/em08.karte.gz");
            var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(datei));
            var rock = new HaarKapsel(new(-.09f,-.19f,-.025f), new(.09f,-.19f,-.025f), .12f);
            foreach (var stufe in new[] { HaarRuhe.Stufe.Mittel, HaarRuhe.Stufe.Fern })
            {
                var karten = HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Frei, stufe).ToArray();
                var alt = karten.Select(k => k.Punkte.ToArray()).ToArray();
                HaarRuhe.Zopfabstand(karten, rock);
                int versetzt = 0;
                for (int k = 0; k < karten.Length; k++)
                {
                    var p = karten[k].Punkte;
                    Pruefe.Gleich(alt[k][0], p[0]);
                    for (int i = 0; i < p.Length; i += 2)
                    {
                        if (p[i] != alt[k][i]) versetzt++;
                        Pruefe.Wahr(((p[i+1]-p[i]) - (alt[k][i+1]-alt[k][i])).Length() < 1e-6f, "Querschnitt");
                    }
                    foreach (var v in p)
                        Pruefe.Wahr((v - rock.Lot(v)).Length() >= rock.Radius + .0029f, "Abstand " + stufe);
                }
                Pruefe.Wahr(versetzt > 0, "Kontakt " + stufe);
            }
        });
    }
}