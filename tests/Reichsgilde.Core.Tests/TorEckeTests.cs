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
        ("Kartenprüfung: An einer spitzen Mauerecke steht die Nachbarmauer auch weiter als 7,6 m daneben noch im Tor – der Hinweis nennt den nötigen Abstand", SpitzeEcke),
        ("Kartenprüfung: Läuft eine fremde Strecke der Mauer durch das Tor, gibt es den Hinweis auch fern jeder Ecke", FremdeStrecke),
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

    static void SpitzeEcke()
    {
        // Dreieck mit dem Innenwinkel an der Ecke (-60 | -40); das Tor steht auf der geraden Strecke davon weg
        List<Befund> Spitz(double grad, double abstand) =>
            MitTor(-60 + abstand, -40, true, O(-60, -40), O(60, -40), O(Math.Round(-60 + 120 * Math.Cos(grad * Math.PI / 180), 2), Math.Round(-40 + 120 * Math.Sin(grad * Math.PI / 180), 2)));
        foreach (var (grad, noetig) in new[] { (20, 18), (25, 14), (30, 12), (35, 10), (45, 8) })
        {
            foreach (var abstand in new[] { 5, 7.6, noetig - 1.5 })
            {
                var text = Spitz(grad, abstand).Single().Text;
                Pruefe.Wahr(text.Contains($"Setze es mindestens {noetig} m neben die Ecke oder mach die Ecke stumpfer."), $"{grad}°, {abstand} m: {text}");
            }
            Pruefe.Gleich(0, Spitz(grad, noetig).Count, $"{grad}°: Der genannte Abstand genügt");
        }
        Pruefe.Gleich("Hinweis: Tor „Probetor“: Nur 9 m neben einer Ecke der Mauer „Stadtmauer“ – ein Mauerstück steht in der Durchfahrt. Setze es mindestens 12 m neben die Ecke oder mach die Ecke stumpfer.",
            Spitz(30, 9).Single().ToString());
        Pruefe.Gleich(0, Spitz(60, 7.6).Count, "60° ist bei 7,6 m frei");
    }

    static void FremdeStrecke()
    {
        // Eine Haarnadel: Die obere Strecke läuft 4 m neben der unteren zurück, die nächste Ecke ist 40 m weit weg
        Pruefe.Gleich("Hinweis: Tor „Probetor“: Ein Mauerstück der Mauer „Stadtmauer“ steht in der Durchfahrt. Setze es an eine Stelle, an der keine andere Strecke der Mauer so nah vorbeiläuft.",
            MitTor(0, 0, false, O(-40, 0), O(40, 0), O(40, 4), O(-40, 4)).Single().ToString());
    }

    static void KartenDesSpiels()
    {
        foreach (var datei in Directory.GetFiles(Path.GetDirectoryName(Datenpfad.Karte("koeln"))!, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            Pruefe.Gleich("", string.Join("; ", Kartenentwurf.AusJson(File.ReadAllText(datei), Katalog.Value).Befunde.Where(b => b.Regel == "tor-ecke")), Path.GetFileName(datei));
    }
}
