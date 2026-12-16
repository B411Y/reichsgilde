using System.Numerics;
using System.Text.RegularExpressions;
using Reichsgilde;

static class WohnhausHoeheTests
{
    // Wandkrone ab Gelände. Die höchsten zulässigen Bestandsmaße sind 3,4 + 3,0 m
    // bei den Zeilen und 0,5 m Sockel + 3,1 + 2,8 m beim alten Steinhaus.
    const int MaxVollgeschosse = 2;
    const float MaxTraufe = 6.40f;
    const float Toleranz = 0.01f;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wohnhaushöhe – Zeilen mit höchstens EG und einem OG, einschließlich aller Eckvarianten", Zeilen);
        yield return ("Wohnhaushöhe – Neubauten aller Völker und Stufen mit höchstens einem Dachgeschoss", Neubauten);
        yield return ("Wohnhaushöhe – Füllhäuser in allen Entfernungen und ältere Wohnhäuser", Weitere);
    }

    static void PruefeDach(Hausmodell modell, string knoten, float grenze = MaxTraufe)
    {
        var name = $"{modell.Datei}/{knoten}";
        if (!modell.Dachflaechen.TryGetValue(knoten, out var dach) || dach.Count == 0)
            throw new InvalidDataException($"{name} ohne Dachdeckung");

        // Vordach, Gauben und Stall nutzen denselben Stoff. Die größte zusammenhängende
        // Deckung im Grundriss ist das Hauptdach. An UV-Nähten sind Eckpunkte doppelt.
        var eltern = new Dictionary<Vector3, Vector3>();
        Vector3 Gruppe(Vector3 p)
        {
            while (eltern.TryGetValue(p, out var weiter)) p = weiter;
            return p;
        }
        foreach (var (a, b, c) in dach)
        {
            var ziel = Gruppe(a);
            foreach (var punkt in new[] { b, c })
            {
                var quelle = Gruppe(punkt);
                if (quelle != ziel) eltern[quelle] = ziel;
            }
        }
        var hauptdach = dach.GroupBy(d => Gruppe(d.A)).MaxBy(g =>
            g.Sum(d => Math.Abs(Vector3.Cross(d.B - d.A, d.C - d.A).Y)))!;
        var unten = hauptdach.Min(d => Math.Min(d.A.Y, Math.Min(d.B.Y, d.C.Y)));
        Pruefe.Wahr(unten > 0 && unten <= grenze + Toleranz, $"{name} Dachunterkante {unten} m, Grenze {grenze} m");
    }

    static void Zeilen()
    {
        var repo = Directory.GetParent(Datenpfad.Wirtschaft())!.Parent!.Parent!;
        var skript = File.ReadAllText(Path.Combine(repo.FullName, "tools", "modelle", "neubau", "zeile_module.py"));
        foreach (var satz in Zeilenplan.Saetze)
        {
            // Summe der Geschosshöhen gegen den Spielwert prüft zusätzlich ZeilenplanTests.
            var treffer = Regex.Match(skript, $@"""{satz.Name}"":\s*dict\([^)]*geschosse=\(([^)]+)\)");
            Pruefe.Wahr(treffer.Success && treffer.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Length
                <= MaxVollgeschosse && satz.Traufhoehe <= MaxTraufe, satz.Name);
            var modell = new Hausmodell("gebaeude/zeilen/zeile_" + satz.Name, mitDach: true);
            foreach (var modul in modell.NetzNamen.Where(n => n.StartsWith("k_", StringComparison.Ordinal)
                || n.StartsWith("eck", StringComparison.Ordinal) || n == "hinterhaus"))
                PruefeDach(modell, modul, satz.Traufhoehe);
        }
        var stroh = new Hausmodell("gebaeude/zeilen/strohdach_mensch_s1_v3i", mitDach: true);
        foreach (var name in stroh.NetzNamen) PruefeDach(stroh, name);
    }

    static void Neubauten()
    {
        foreach (var volk in Zeilenbelegung.Voelker)
            for (int stufe = 1; stufe <= 5; stufe++)
                for (int form = 1; form <= (stufe >= 4 ? 1 : 4); form++)
                {
                    var modell = new Hausmodell($"gebaeude/neubau/wohnhaus_{volk}_s{stufe}_g{form}", mitDach: true);
                    // Die Dachkante liegt durch den Überstand unter der Wandkrone.
                    // Die höchste Wandkrone der Neubauten ist das Menschenpalais.
                    const float MaxTraufeNeubau = 5.70f;
                    PruefeDach(modell, "Dach", MaxTraufeNeubau);
                }
    }

    static void Weitere()
    {
        foreach (var art in Fuellhaeuser.Alle.Concat(Fuellhaeuser.EckL).Append(Fuellhaeuser.Schmalhaus))
            for (int lod = 0; lod < 3; lod++)
            {
                var modell = new Hausmodell($"gebaeude/fuellhaus/{art.Datei}_lod{lod}", mitDach: true);
                PruefeDach(modell, modell.NetzNamen.Single());
            }
        foreach (var haus in new[] { "fachwerkhaus", "buergerhaus", "steinhaus" })
            PruefeDach(new Hausmodell("gebaeude/" + haus, mitDach: true), "Haus");
        foreach (var haus in new[] { "wohnhaus", "buergerhaus", "ratsherrenhaus" })
        {
            var modell = new Hausmodell("gebaeude/einwohner_" + haus, mitDach: true);
            foreach (var name in modell.NetzNamen) PruefeDach(modell, name);
        }
    }
}
