using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Rechteck = Reichsgilde.Core.Bauen.Rechteck;

static class WohnhausModulTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wohnhäuser – der Weg von der Schwelle zum Vorplatz zeigt auch bei seitlichem Eingang zur Straße", Tueren);
        yield return ("Schmalhaus – nur für angeschnittene Kulissen in Zeilen ab drei bis unter vier Metern", Belegung);
        yield return ("Schmalhaus – alle drei Entfernungen halten die Dachfuge und die Türlage ein", Huelle);
    }

    static void Tueren()
    {
        foreach (var volk in Zeilenbelegung.Voelker)
            for (int stufe = 1; stufe <= 5; stufe++)
                for (int form = 1; form <= (stufe >= 4 ? 1 : 4); form++)
                {
                    var name = $"wohnhaus_{volk}_s{stufe}_g{form}";
                    var modell = new Hausmodell("gebaeude/neubau/" + name);
                    var lage = Hauslage.Wohnhaus(modell.Datei, 20, 20, 0);
                    var d = modell.Anker("Anker_Tuer") - modell.Anker("Tuer_" + name);
                    Pruefe.Wahr(Math.Abs(lage.Xx * d.X + lage.Zx * d.Z) < 0.001 &&
                        Math.Abs(lage.Xz * d.X + lage.Zz * d.Z - 0.20) < 0.001 && Math.Abs(d.Y - 0.02) < 0.001, name);
                }
    }

    static void Belegung()
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        var f = karte.Fronten;
        var p = f.Abschnitte.Where(a => a.Zeile).SelectMany(a => a.Parzellen)
            .First(p => p.Art == Parzellenart.Zeilenhaus && p.Breite > 4);
        var m = new Zeilenbelegung.Mischung(new[] { ("mensch", 1.0) }, 0);
        string? Modul(double breite, Zeilenbelegung.Art art = Zeilenbelegung.Art.Kulisse, bool aktiv = true)
        {
            var stueck = new Zeilenbelegung.Stueck(p.Kennung, 0, breite, art);
            return Zeilenbelegung.Planen(f, new[] { stueck }, Array.Empty<Rechteck>(), karte.Wege,
                m, null, aktiv ? Fuellhausplan.Leer : null).SingleOrDefault()?.Modul;
        }
        Pruefe.Wahr(Modul(2.99) is null && Modul(3, aktiv: false) is null, p.Kennung);
        Pruefe.Gleich("f_g3_ziegel", Modul(3));
        Pruefe.Gleich("f_g3_ziegel", Modul(3.99));
        Pruefe.Gleich("k_g4", Modul(4));
        Pruefe.Wahr(Modul(3, Zeilenbelegung.Art.Einwohnerhaus) is null, p.Kennung);
    }

    static void Huelle()
    {
        var art = Fuellhaeuser.Schmalhaus;
        var lage = Hauslage.Fuellhaus(art, 3, 8);
        for (int stufe = 0; stufe < 3; stufe++)
        {
            var modell = new Hausmodell($"gebaeude/fuellhaus/{art.Modul}_lod{stufe}");
            foreach (var e in modell.Huelle())
            {
                var (x, z) = lage.Punkt(e.X, e.Z);
                Pruefe.Wahr(x >= 0.00999 && x <= 2.99001 && z >= -8.00001 && z <= 0.00001, modell.Datei);
            }
            var tuer = modell.Anker("Tuer_g3_ziegel");
            var d = modell.Anker("Anker_Tuer") - tuer;
            Pruefe.Wahr(Math.Abs(tuer.X - 1.5) < 0.001 && Math.Abs(tuer.Z + 0.38) < 0.001 &&
                Math.Abs(d.X) < 0.001 && Math.Abs(d.Z - 0.20) < 0.001, modell.Datei);
        }
    }
}
