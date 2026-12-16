using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// L-Eckhaus an der gedrehten Ecke (Messstadt Hauptstraße R 1/0): Der Rahmen schließt bündig mit der Front der Nachbarreihe ab, die Tür
/// </summary>
static class EckhausFrontTests
{
    static Fuellhausplan Plan(string name)
    {
        var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
        var pfad = Datenpfad.Karte(name);
        var karte = Stadtkarte.AusDatei(pfad);
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos },
            daten, new NeuePartie(Rivalen: Math.Min(7, Kartenhaeuser.Anzahl(File.ReadAllText(pfad)))), karte: karte);
        sim.Tick();
        var b = sim.Wirtschaft!.Bauen;
        return Fuellhausplan.Planen(b.ZeilenFronten!, karte, b.Zeilendaten!.Vorgaben());
    }

    // Abstand vom Fahrbahnrand der nächsten Straße mit Front
    static double Strassenrand(Stadtkarte karte, double x, double z)
    {
        var best = double.PositiveInfinity;
        foreach (var w in karte.Wege.Where(w => Frontvorgaben.HatFront(w.Klasse)))
            for (int i = 1; i < w.Verlauf.Count; i++)
            {
                var (a, c) = (w.Verlauf[i - 1], w.Verlauf[i]);
                var (dx, dz) = (c[0] - a[0], c[1] - a[1]);
                var q = dx * dx + dz * dz;
                var t = q == 0 ? 0 : Math.Clamp(((x - a[0]) * dx + (z - a[1]) * dz) / q, 0, 1);
                var (u, v) = (a[0] + t * dx - x, a[1] + t * dz - z);
                best = Math.Min(best, Math.Sqrt(u * u + v * v) - w.BreiteWirksam / 2);
            }
        return best;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("L-Eckhaus Front: Messstadt – bei Ziegel und Stroh liegt die Tür höchstens einen Vorplatz (1 m, bei Türtiefe unter 0,4 m also 1,35 m) hinter der Türtiefe von der Straße, auch an der gedrehten Ecke (Hauptstraße R 1/0)", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("messstadt"));
            var plan = Plan("messstadt");
            Pruefe.Wahr(plan.Eckhaeuser.Count > 0, "keine L-Eckhäuser");
            foreach (var art in Fuellhaeuser.EckL)
            {
                var m = new Hausmodell("gebaeude/fuellhaus/" + art.Datei + "_lod0");
                var schwelle = m.Anker("Tuer_" + art.Modul[2..]);
                foreach (var e in plan.Eckhaeuser)
                {
                    var r = e.Rechteck;
                    var lage = Hauslage.Fuellhaus(art, r.Breite, r.Tiefe);
                    var (x, z) = lage.Punkt(schwelle.X, schwelle.Z);
                    var (px, pz) = r.Punkt(x, -z);
                    var rand = Strassenrand(karte, px, pz);
                    Pruefe.Wahr(rand <= -z + 1 + 1e-6, $"{art.Modul} {e.Ecke}: Tür {rand:F2} m von der Straße, erlaubt {-z + 1:F2} m");
                }
            }
        });
        yield return ("L-Eckhaus Front: kein Rahmen in Köln und Messstadt ist über die höchste Streckung hinaus gewachsen", () =>
        {
            foreach (var name in new[] { "koeln", "messstadt" })
                foreach (var e in Plan(name).Eckhaeuser)
                {
                    var grenze = Fuellhausplan.HoechsteStreckungLEcke * Fuellhausplan.EckMass + 1e-6;
                    Pruefe.Wahr(e.Breite <= grenze && e.Tiefe <= grenze, $"{name} {e.Ecke}: {e.Breite:F2} × {e.Tiefe:F2}");
                }
        });
    }
}
