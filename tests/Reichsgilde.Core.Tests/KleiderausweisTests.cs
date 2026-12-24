using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>Kleiderdateien je Körper (Schnittstelle „kd-1“): wann das Spiel sie nimmt, wann es beim alten Weg bleibt, und ob die Dateien im Projekt passen.</summary>
static class KleiderausweisTests
{
    private const string Text = """{"kleiderdatei":1,"koerper":"m_m1","koerper_pruefsumme":"abc","koerper_punkte":6365.0,"fassung":"kd-1"}""";
    private static readonly string[] Knoten = ["Oberteil", "Hals"];
    private static readonly string Spiel = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..");

    private static string? Grund(string text, string[] knoten, string koerper = "m_m1", string summe = "abc", int punkte = 6365) =>
        Kleiderausweis.Grund(Kleiderausweis.Lesen(text), knoten, koerper, summe, punkte);

    private static JsonElement Kopf(string datei)
    {
        using var leser = new BinaryReader(File.OpenRead(datei));
        leser.ReadBytes(12);
        int laenge = leser.ReadInt32();
        leser.ReadInt32();
        using var dokument = JsonDocument.Parse(leser.ReadBytes(laenge));
        return dokument.RootElement.Clone();
    }

    public static IEnumerable<(string, Action)> Alle() =>
    [
        ("Kleiderdatei: gilt nur mit Fassung, Körper, Prüfsumme und Punkten des Körpers", () =>
        {
            Pruefe.Wahr(Grund(Text, Knoten) == null, "passt");
            Pruefe.Wahr(Grund(Text, Knoten, summe: "abd")!.Contains("Prüfsumme"), "andere Prüfsumme");
            Pruefe.Wahr(Grund(Text, Knoten, punkte: 6364)!.Contains("Prüfsumme"), "andere Punkte");
            Pruefe.Wahr(Grund(Text, Knoten, koerper: "m_w1")!.Contains("m_m1"), "anderer Körper");
            Pruefe.Wahr(Grund(Text.Replace("kd-1", "kd-2"), Knoten)!.Contains("kd-2"), "andere Fassung");
        }),
        ("Kleiderdatei: ohne oder mit kaputten Angaben bleibt es beim alten Weg", () =>
        {
            foreach (string text in new[] { "", "{", "{}", "[]", "null", """{"koerper":5}""" }) Pruefe.Wahr(Grund(text, Knoten) != null, $"„{text}“");
        }),
        ("Kleiderdatei: ein fehlender Knoten verwirft die ganze Datei", () =>
        {
            Pruefe.Wahr(Grund(Text, ["Oberteil"]) == "Knoten Hals fehlt", "ohne Hals");
            Pruefe.Wahr(Grund(Text, ["Hals", "Rock"]) == "Knoten Oberteil fehlt", "ohne Oberteil");
            Pruefe.Wahr(Grund(Text, ["Rock", "Hals", "Oberteil"]) == null, "weitere Knoten stören nicht");
        }),
        ("Kleiderdatei: Formschlüssel und Knochen nach Namen in der Folge des Körpers", () =>
        {
            Pruefe.Wahr(Kleiderausweis.Plaetze(["l", "r"], ["r", "x", "l"], out var fehlt).SequenceEqual([2, 0]) && fehlt == null, "umsortiert");
            Pruefe.Wahr(Kleiderausweis.Plaetze(["l", "m", "r"], ["r", "l"], out fehlt).SequenceEqual([1, -1, 0]) && fehlt == "m", "fehlender Name");
            Pruefe.Wahr(Kleiderausweis.Formen(["Achsel_l", "Achsel_r", "Vorgriff_l"], ["Achsel_r", "Achsel_l"], out fehlt).SequenceEqual([1, 0]) && fehlt == null, "Zusatzformen dürfen am Ende fehlen");
            Kleiderausweis.Formen(["Achsel_l", "Achsel_r", "Vorgriff_l", "Vorgriff_r"], ["Achsel_l", "Achsel_r", "Vorgriff_r"], out fehlt);
            Pruefe.Wahr(fehlt == "Vorgriff_l", "eine Lücke würde die Nummern verschieben");
            Kleiderausweis.Formen(["Achsel_l", "Achsel_r"], ["Achsel_l"], out fehlt);
            Pruefe.Wahr(fehlt == "Achsel_r", "beide Achselformen sind Pflicht");
            Pruefe.Gleich(12, Kleiderausweis.Hautflaeche("Koerperflaeche_12"));
            foreach (string name in new[] { "", "Koerperflaeche_", "Koerperflaeche_-1", "Koerperflaeche_1a", "Haut_1" })
                Pruefe.Gleich(-1, Kleiderausweis.Hautflaeche(name));
        }),
        ("Körper ohne Kleiderdatei: das Stoffmuster liegt weiter genau auf dem Schnittmaß", () =>
        {
            float[] weg = [.1f, -.02f, 0];
            Vector2[] schnitt = [new(1, 2), new(-.3f, 1.4f), new(float.Epsilon, 0)];
            var kanal = Kleiderausweis.Kanal<Vector2>(weg, schnitt, 1);
            Pruefe.Gleich(weg.Length * Kleiderausweis.Kanalbreite, kanal.Length);
            for (int i = 0; i < weg.Length; i++)
                Pruefe.Wahr(kanal[4 * i] == weg[i] && kanal[4 * i + 1] == 1 && kanal[4 * i + 2] == schnitt[i].X && kanal[4 * i + 3] == schnitt[i].Y, $"Ecke {i}");
        }),
        ("Kleiderdateien im Projekt gehören zu Körper und Maßen und werden richtig importiert", () =>
        {
            string ordner = Path.Combine(Spiel, "assets", "modelle", "figuren", "kleidung");
            if (!Directory.Exists(ordner)) return; // noch keine freigegeben
            foreach (string datei in Directory.GetFiles(ordner, "kleid_*.glb").Order(StringComparer.Ordinal))
            {
                string id = Path.GetFileNameWithoutExtension(datei)["kleid_".Length..];
                var kopf = Kopf(datei);
                var mass = Kleidmass.Lesen(File.ReadAllText(Path.Combine(Spiel, "daten", $"kleidmass_{id}.json")));
                var (lagen, index, _) = KleiderKragenplanTests.Lesen(id);
                var (punkt, schluessel) = KleiderKragenplan.Nummerieren(lagen);
                var ausweis = Kleiderausweis.Lesen(kopf.GetProperty("nodes").EnumerateArray().Single(k => k.GetProperty("name").GetString() == Kleiderausweis.Oberteil).GetProperty("extras").GetRawText());
                var knoten = kopf.GetProperty("nodes").EnumerateArray().Where(k => k.TryGetProperty("mesh", out _)).Select(k => k.GetProperty("name").GetString()!).ToArray();
                string? grund = Kleiderausweis.Grund(ausweis, knoten, id, KleiderKragenplan.Summe(schluessel, punkt, index, mass), schluessel.Length);
                Pruefe.Wahr(grund == null, $"{id}: {grund}");
                string import = File.ReadAllText(datei + ".import");
                foreach (string zeile in new[] { "meshes/generate_lods=false", "meshes/force_disable_compression=true", "skins/use_named_skins=true" })
                    Pruefe.Wahr(import.Contains(zeile), $"{id}: {zeile} fehlt in der .import-Datei");
            }
        }),
    ];
}
