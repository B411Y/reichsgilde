using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>Kartenprüfung: Hinweis „tor-ecke“, wenn ein Tor so nah an einer Mauerecke steht, dass ein Mauerstück oder Turm in der Durchfahrt steht (K107).</summary>
static class TorEckeTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kartenprüfung: Ein Tor 0, 1 oder 5 m neben einer Mauerecke gibt einen Hinweis, ab 7,6 m nicht mehr – nie einen Fehler", NebenDerEcke),
        ("Kartenprüfung: Ein Tor nahe am Ende einer offenen Mauer gibt den Hinweis auch (dort steht ein Eckturm)", OffenesEnde),
        ("Kartenprüfung: An einem flachen Knick stört erst das Mauerstück im Tor, nicht schon die nahe Ecke (Köln am Hang, 3,8 m)", FlacherKnick),
        ("Kartenprüfung: Keine Karte des Spiels hat ein Tor zu nah an einer Ecke", KartenDesSpiels),
    };

    static Kartenort O(double x, double z) => new(x, z);

    /// <summary>Die Befunde zum Tor bei (x | z) in einer Mauer aus diesen Ecken.</summary>
    static List<Befund> MitTor(double x, double z, bool geschlossen, params Kartenort[] ecken)
    {
        var e = Kartenentwurf.Neu("probe", "Probe", 400, 300, Katalog.Value);
        var m = e.MauerAnlegen(ecken, geschlossen);
        e.TorSetzen(m, x, z, "Probetor");
        Pruefe.Gleich(O(x, z), m.Tore[0].Punkt, "das Tor steht, wo es soll");
        Pruefe.Wahr(e.Befunde.All(b => b.Regel != "tor"), "kein Fehler am Tor");
        var befunde = e.Befunde.Where(b => b.Regel == "tor-ecke").ToList();
        Pruefe.Wahr(befunde.All(b => b.Schwere == Schwere.Hinweis && b.Ort == O(x, z) && b.Andere.Contains(m)), "Hinweis mit Ort und Mauer");
        return befunde;
    }

    static void NebenDerEcke()
    {
        foreach (var (abstand, hinweis) in new[] { (0.0, true), (1, true), (5, true), (7.6, false), (20, false) })
        {
            var b = MitTor(-40 + abstand, -40, true, O(-40, -40), O(40, -40), O(40, 40), O(-40, 40));
            Pruefe.Gleich(hinweis ? 1 : 0, b.Count, $"{abstand} m neben der Ecke");
        }
        Pruefe.Gleich("Hinweis: Tor „Probetor“: Nur 5 m neben einer Ecke der Mauer „Stadtmauer“ – der Eckturm steht in der Durchfahrt. Setze es mindestens 7,6 m neben die Ecke.",
            MitTor(-35, -40, true, O(-40, -40), O(40, -40), O(40, 40), O(-40, 40)).Single().ToString());
    }

    static void OffenesEnde()
    {
        Pruefe.Gleich(1, MitTor(-37, 0, false, O(-40, 0), O(40, 0)).Count, "3 m vor dem Ende");
        Pruefe.Gleich(0, MitTor(-30, 0, false, O(-40, 0), O(40, 0)).Count, "10 m vor dem Ende");
    }

    static void FlacherKnick()
    {
        // rund 6°: kein Eckturm
        var ecken = new[] { O(-40, 4), O(0, 0), O(40, 0) };
        Pruefe.Wahr(MitTor(0, 0, false, ecken).Single().Text.Contains("ein Mauerstück"), "Tor auf dem Knick");
        Pruefe.Gleich(0, MitTor(3.8, 0, false, ecken).Count, "3,8 m daneben ist die Durchfahrt frei");
    }

    static void KartenDesSpiels()
    {
        foreach (var datei in Directory.GetFiles(Path.GetDirectoryName(Datenpfad.Karte("koeln"))!, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            Pruefe.Gleich("", string.Join("; ", Kartenentwurf.AusJson(File.ReadAllText(datei), Katalog.Value).Befunde.Where(b => b.Regel == "tor-ecke")), Path.GetFileName(datei));
    }
}
