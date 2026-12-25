using System.Numerics;

namespace Reichsgilde.Core.Tests;

// S2-16: Der offene Rohbau muss ohne Staub stimmen: Boden nur in Räumen, Balken auf Wänden, keine Decke, nichts über dem Hof.
static class BauRohbauTests
{
    static readonly string[] Modelle =
    {
        "gebaeude/schmied", "gebaeude/prediger", "gebaeude/gardist", "gebaeude/tischler", "gebaeude/wirt", "gebaeude/steinhaus",
        "gebaeude/neubau/wohnhaus_halbling_s1_g1", "gebaeude/neubau/wohnhaus_mensch_s2_g1", "gebaeude/neubau/wohnhaus_elb_s3_g2",
        "gebaeude/neubau/wohnhaus_zwerg_s4_g1", "gebaeude/neubau/wohnhaus_halbling_s5_g1",
        "gebaeude/neubau/wohnhaus_mensch_s1_g1", "gebaeude/neubau/wohnhaus_elb_s1_g1", "gebaeude/neubau/wohnhaus_zwerg_s1_g1",
        "gebaeude/neubau/schmied_s1_flach",
    };

    internal sealed record Bau(string Datei, List<BauRohbau.Dreieck> Dreiecke, BauStaub.Hoehenfeld Feld, float Breite, float Tiefe, float Hoehe, float[] Lagen, bool[] Blatt);

    // Wie im Spiel (Stadtansicht.S2.cs): sichtbare Netze ohne Bäume, Ursprung in der Mitte, Gerüst 45 cm größer als das Maß.
    internal static readonly Lazy<Bau[]> Bauten = new(() => Modelle.Select(Lesen).ToArray());

    internal static Bau Lesen(string datei)
    {
        var modell = new Hausmodell(datei, mitNetz: true);
        var namen = modell.Netz.Keys.Where(n => BauRohbau.StehtIn(datei, n) && !BauRohbau.Gewaechs(n)).ToList();
        var netz = namen.SelectMany(n => modell.Netz[n]).ToList();
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var (a, b, c) in netz)
        {
            min = Vector3.Min(min, Vector3.Min(a, Vector3.Min(b, c)));
            max = Vector3.Max(max, Vector3.Max(a, Vector3.Max(b, c)));
        }
        var mitte = new Vector3((min.X + max.X) / 2, 0, (min.Z + max.Z) / 2);
        float x = max.X - min.X + 0.45f, z = max.Z - min.Z + 0.45f;
        var dreiecke = netz.Select(t => new BauRohbau.Dreieck(t.A - mitte, t.B - mitte, t.C - mitte)).ToList();
        var feld = new BauStaub.Hoehenfeld(x, z);
        foreach (var (a, b, c) in dreiecke) feld.Dreieck((a.X, a.Y, a.Z), (b.X, b.Y, b.Z), (c.X, c.Y, c.Z));
        return new Bau(datei, dreiecke, feld, x, z, max.Y, BauHoehe.Geruestlagen(datei, max.Y), namen.SelectMany(n => modell.Stoffe[n]).Select(BauRohbau.IstBlatt).ToArray());
    }

    // Arbeitsstellen aller Bauten wie im Spiel, mit den Gerüstfeldern des Modells.
    internal static readonly Lazy<(Bau Bau, Arbeitsstelle[] Stellen)[]> Stellen = new(() => Bauten.Value.Select(b => (b, StellenLesen(b, true))).ToArray());

    internal static Arbeitsstelle[] StellenLesen(Bau b, bool neubau, IReadOnlyList<Belag>? belaege = null)
    {
        var boden = BauRohbau.Boden(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Lagen[0]);
        var holz = BauRohbau.Bauholz(b.Dreiecke, boden, 1, BauRohbau.Bodenhoehe(b.Dreiecke, b.Feld, b.Lagen[0]));
        var seiten = Enumerable.Range(0, 4).Select(i => BauGeruest.Seite(b.Lagen, i, (f, stelle) =>
        {
            float lang = (i % 2 == 0 ? b.Breite : b.Tiefe) / 8 * (-3 + 2 * f + stelle);
            var ort = BauStellen.Nach[i] * ((i % 2 == 0 ? b.Tiefe : b.Breite) / 2) + Vector3.Cross(Vector3.UnitY, BauStellen.Nach[i]) * lang;
            return BauStaub.RandHoehe(b.Feld, ort.X, ort.Z);
        })).ToArray();
        return BauStellen.Lesen(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Hoehe, b.Lagen, seiten, neubau ? holz : new(), neubau, belaege);
    }

    static float Hoch(Bau b, float x, float z) => b.Feld.Spitze(x, z, 0.01f).Hoehe;
    static float Flaeche(BauRohbau.Dreieck d) => Vector3.Cross(d.B - d.A, d.C - d.A).Length() / 2;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Rohbau S2-16: Balken liegen an beiden Enden auf einer Wand, immer unter dem Haus, und erscheinen erst über der Mauer", () =>
        {
            foreach (var b in Bauten.Value)
            {
                var balken = BauRohbau.Balken(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Hoehe, b.Lagen);
                foreach (float lage in b.Lagen[..^1]) Pruefe.Gleich(true, balken.Count(h => Math.Abs(h.Mitte.Y - lage + 0.12f) < 0.01f) >= 2);
                foreach (var h in balken)
                {
                    bool laengs = h.Mass.X > h.Mass.Z;
                    float lang = Math.Max(h.Mass.X, h.Mass.Z), mitte = laengs ? h.Mitte.X : h.Mitte.Z;
                    Pruefe.Gleich(true, h.Ab >= h.Mitte.Y + 0.3f && h.Ab < 0.86f * b.Hoehe + 1);
                    // Kreuzhölzer im Turm liegen 20 cm höher auf dem ersten Holz; die Wand dahinter ist dieselbe.
                    var wand = BauRohbau.Wandstellen(b.Dreiecke, laengs, laengs ? h.Mitte.Z : h.Mitte.X, h.Mitte.Y - (laengs ? 0 : 0.2f));
                    foreach (float ende in new[] { mitte - lang / 2, mitte + lang / 2 }) Pruefe.Gleich(true, wand.Any(w => Math.Abs(w - ende) < 0.05f));
                    for (float s = mitte - lang / 2 + 0.6f; s < mitte + lang / 2 - 0.6f; s += 0.25f)
                        Pruefe.Gleich(true, (laengs ? Hoch(b, s, h.Mitte.Z) : Hoch(b, h.Mitte.X, s)) > h.Mitte.Y);
                }
            }
        });
        yield return ("Rohbau S2-16: im hohen Kirchturm liegt über den Geschossen je Öffnung ein Balkenkreuz, im Giebel eines Hauses keines", () =>
        {
            foreach (var b in Bauten.Value)
            {
                var quer = BauRohbau.Balken(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Hoehe, b.Lagen).Where(h => h.Mass.Z > h.Mass.X).ToList();
                if (b.Datei != "gebaeude/prediger") { Pruefe.Gleich(0, quer.Count(h => h.Mass.Z > 6)); continue; }
                Pruefe.Gleich(3, quer.Count);
                Pruefe.Gleich(true, quer.All(h => h.Mitte.X > 0 && h.Mass.Z < 3.5f));
            }
        });
        yield return ("Rohbau S2-16: der dunkle Boden liegt nur in Räumen unter dem Haus, nie unter Hof, Zaun oder flachem Anbau", () =>
        {
            foreach (var b in Bauten.Value)
            {
                var boden = BauRohbau.Boden(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Lagen[0]);
                Pruefe.Wahr(boden.Sum(s => s.Breite * s.Tiefe) is > 18 and < 100, $"{b.Datei}: {boden.Sum(s => s.Breite * s.Tiefe):0.0} m² Boden");
                foreach (var s in boden)
                    for (float x = s.X - s.Breite / 2 + 0.3f; x < s.X + s.Breite / 2 - 0.3f; x += 0.25f)
                        Pruefe.Wahr(Hoch(b, x, s.Z) > b.Lagen[0], $"{b.Datei}: Boden im Freien bei {x:0.0} | {s.Z:0.0}");
            }
            Pruefe.Gleich(0, BauRohbau.Boden(new List<BauRohbau.Dreieck>(), new BauStaub.Hoehenfeld(8, 8), 8, 8, 2.75f).Count);
        });
        yield return ("Rohbau S2-16: Bauholz steht auf dem Boden, bleibt niedrig, hält Abstand zu Wänden und hängt nur an der Nummer", () =>
        {
            foreach (var b in Bauten.Value)
            {
                var boden = BauRohbau.Boden(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Lagen[0]);
                for (int nummer = 1; nummer <= 3; nummer++)
                {
                    var holz = BauRohbau.Bauholz(b.Dreiecke, boden, nummer);
                    Pruefe.Gleich(true, holz.Count >= 7);
                    Pruefe.Gleich(true, holz.SequenceEqual(BauRohbau.Bauholz(b.Dreiecke, boden, nummer)));
                    foreach (var h in holz)
                    {
                        Pruefe.Gleich(0f, h.Ab);
                        float unten = h.Mitte.Y - h.Mass.Y / 2;
                        Pruefe.Gleich(true, unten >= 0.139f && h.Mitte.Y + h.Mass.Y / 2 < 1.45f);
                        // Auf dem Boden oder auf einem anderen Holz.
                        Pruefe.Gleich(true, unten < 0.141f || holz.Any(u => Math.Abs(u.Mitte.Y + u.Mass.Y / 2 - unten) < 0.011f
                            && Math.Abs(u.Mitte.X - h.Mitte.X) < (u.Mass.X + h.Mass.X) / 2 && Math.Abs(u.Mitte.Z - h.Mitte.Z) < (u.Mass.Z + h.Mass.Z) / 2));
                        Pruefe.Gleich(true, BauRohbau.Wandstellen(b.Dreiecke, true, h.Mitte.Z, 0.4f).All(w => Math.Abs(w - h.Mitte.X) > h.Mass.X / 2));
                    }
                }
                Pruefe.Gleich(false, BauRohbau.Bauholz(b.Dreiecke, boden, 1).SequenceEqual(BauRohbau.Bauholz(b.Dreiecke, boden, 2)));
            }
        });
        yield return ("Rohbau S2-16: große innere Böden und Decken sind erkannt, Dachbahnen, Simse und flache Anbauten bleiben", () =>
        {
            foreach (var b in Bauten.Value)
            {
                var innen = BauRohbau.Innenflaechen(b.Dreiecke, b.Feld);
                float weg = 0;
                for (int i = 0; i < innen.Length; i++)
                {
                    var d = b.Dreiecke[i];
                    var m = (d.A + d.B + d.C) / 3;
                    var n = Vector3.Normalize(Vector3.Cross(d.B - d.A, d.C - d.A));
                    if (innen[i])
                    {
                        if (Flaeche(d) >= 0.35f) weg += Flaeche(d); // ohne die kleinen Oberseiten der Ecksteine
                        Pruefe.Gleich(true, m.Y > (Flaeche(d) >= 0.35f ? 1.2f : 0.6f) && Math.Abs(n.Y) > 0.94f);
                    }
                    // Was über einem Viertel des Grundrisses als Decke übrig bliebe, wäre zu sehen.
                    else if (Math.Abs(n.Y) > 0.95f && m.Y > b.Lagen[0] - 0.6f && Flaeche(d) > 6) Pruefe.Gleich(true, Hoch(b, m.X, m.Z) < m.Y + 0.6f);
                }
                if (b.Datei is "gebaeude/schmied" or "gebaeude/tischler" or "gebaeude/wirt") Pruefe.Gleich(true, weg is > 50 and < 75);
                if (b.Datei is "gebaeude/prediger") Pruefe.Gleich(true, weg is > 90 and < 105); // Schiff und drei Turmböden
            }
        });
        yield return ("Rohbau S2-16: kein Schornstein schwebt – unter jedem steht ein Schacht vom Boden bis an seinen Fuß, Gauben und Strebepfeiler bekommen keinen", () =>
        {
            foreach (var b in Bauten.Value)
            {
                float unten = BauRohbau.Bodenhoehe(b.Dreiecke, b.Feld, b.Lagen[0]);
                var alle = BauRohbau.Schaechte(b.Dreiecke, b.Feld, unten).GroupBy(h => (h.Mitte.X, h.Mitte.Z)).ToList();
                if (b.Datei is "gebaeude/prediger") Pruefe.Gleich(0, alle.Count);
                if (b.Datei is "gebaeude/schmied" or "gebaeude/gardist" or "gebaeude/tischler" or "gebaeude/wirt" or "gebaeude/steinhaus" || b.Datei.Contains("_s1_g")) Pruefe.Gleich(1, alle.Count);
                if (b.Datei is "gebaeude/neubau/schmied_s1_flach") Pruefe.Gleich(0, alle.Count); // Esse, Rauchfang und Schlot stehen aufeinander
                foreach (var schacht in alle)
                {
                    float y = unten;
                    foreach (var h in schacht)
                    {
                        Pruefe.Gleich(true, Math.Abs(h.Mitte.Y - h.Mass.Y / 2 - y) < 0.01f);
                        y += h.Mass.Y;
                    }
                    // Oben sitzt der Schornstein des Modells darauf und ragt über das Dach.
                    Pruefe.Gleich(true, y > 1.2f && Hoch(b, schacht.Key.X, schacht.Key.Z) > y + 1);
                    var boden = BauRohbau.Boden(b.Dreiecke, b.Feld, b.Breite, b.Tiefe, b.Lagen[0]);
                    foreach (var holz in BauRohbau.Bauholz(b.Dreiecke, boden, 3, unten, schacht.ToList()))
                        Pruefe.Gleich(true, Math.Abs(holz.Mitte.X - schacht.Key.X) > (holz.Mass.X + schacht.Max(h => h.Mass.X)) / 2 || Math.Abs(holz.Mitte.Z - schacht.Key.Z) > (holz.Mass.Z + schacht.Max(h => h.Mass.Z)) / 2);
                }
            }
        });
        yield return ("Rohbau S2-16: im offenen Kirchturm liegt vom untersten bis zum obersten Eckstein keine Oberseite frei, die Stufen vor der Kirche bleiben", () =>
        {
            var b = Bauten.Value.First(x => x.Datei == "gebaeude/prediger");
            var innen = BauRohbau.Innenflaechen(b.Dreiecke, b.Feld);
            int weg = 0;
            for (int i = 0; i < innen.Length; i++)
            {
                var d = b.Dreiecke[i];
                if (d.A.Y != d.B.Y || d.A.Y != d.C.Y || d.A.Y > 11 || Flaeche(d) is < 0.1f or > 0.2f) continue;
                var m = (d.A + d.B + d.C) / 3;
                if (d.A.Y < 0.6f) Pruefe.Wahr(!innen[i], $"Stufe bei {m} fehlt");
                if (d.A.Y < 0.9f || m.X is < 3 or > 4 || m.Z is < 2.5f or > 5.5f) continue; // innere Turmecken
                Pruefe.Wahr(innen[i], $"Eckstein bei {m} liegt frei");
                weg++;
            }
            Pruefe.Gleich(72, weg); // 18 Lagen, zwei Ecken, je zwei Dreiecke
        });
        yield return ("Rohbau S2-16: nur Netze der Stufe 1 stehen, Bäume zählen nicht zum Haus", () =>
        {
            Pruefe.Gleich(true, BauRohbau.Steht("Haus", true) && BauRohbau.Steht("Scheiben", true) && !BauRohbau.Steht("Geruest", true));
            Pruefe.Gleich(true, BauRohbau.Steht("Stufe1", false) && !BauRohbau.Steht("Stufe2", false) && !BauRohbau.Steht("Laubkrone_Stufe3", false));
            // Die Gießerei wächst mit dem Modell, das am Ende dasteht: Haus, Dach und Ziegel, aber weder Ferndach noch Schild, Fahne oder Bedienziele.
            const string Giesserei = "gebaeude/neubau/schmied_s1_flach";
            Pruefe.Gleich(Giesserei, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 1, alt: false));
            foreach (var name in new[] { "Haus", "Dach", "Nahdetails", "Schlot", "Stufe1", "Haustuer", "Bedienung_Karren_Hoftor" }) Pruefe.Gleich(true, BauRohbau.StehtIn(Giesserei, name));
            foreach (var name in new[] { "FernDach", "Wappen", "Fahne", "Geruest", "Leerstand", "Bedienung_Personal_Buch", "Grundausstattung" }) Pruefe.Gleich(false, BauRohbau.StehtIn(Giesserei, name));
            Pruefe.Gleich(true, BauRohbau.StehtIn("gebaeude/tischler", "Stufe1") && !BauRohbau.StehtIn("gebaeude/neubau/wohnhaus_mensch_s1_g1", "Efeu"));
            Pruefe.Gleich(true, BauRohbau.Gewaechs("Laubkrone_Stufe1") && !BauRohbau.Gewaechs("Haus"));
        });
    }
}
