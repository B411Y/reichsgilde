using System.Numerics;
using System.Runtime.InteropServices;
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

    /// <summary>Bundweite des Hemds in der Datei gegen Rock und Gürtel, wie <see cref="Kleiderausweis.Bundweite"/> sie im Spiel misst.</summary>
    private static float Bund(string datei, JsonElement kopf, Kleidmass mass)
    {
        var roh = File.ReadAllBytes(datei);
        int bin = 28 + BitConverter.ToInt32(roh, 12);
        T[] Feld<T>(JsonElement nummer, int breite) where T : struct
        {
            var a = kopf.GetProperty("accessors")[nummer.GetInt32()];
            var v = kopf.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            Pruefe.Wahr(!v.TryGetProperty("byteStride", out var s) || s.GetInt32() == breite, "Daten liegen dicht");
            int ab = bin + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out o) ? o.GetInt32() : 0);
            return MemoryMarshal.Cast<byte, T>(roh.AsSpan(ab, a.GetProperty("count").GetInt32() * breite)).ToArray();
        }
        var knoten = kopf.GetProperty("nodes").EnumerateArray().ToArray();
        var teil = knoten.Single(k => k.GetProperty("name").GetString() == Kleiderausweis.Oberteil);
        var haut = kopf.GetProperty("skins")[teil.GetProperty("skin").GetInt32()];
        var gelenke = haut.GetProperty("joints").EnumerateArray().Select(j => knoten[j.GetInt32()].GetProperty("name").GetString()).ToArray();
        var umkehr = Feld<Matrix4x4>(haut.GetProperty("inverseBindMatrices"), 64);
        Pruefe.Wahr(Matrix4x4.Invert(umkehr[Array.IndexOf(gelenke, "pelvis")], out var becken), "Becken");
        // Mitte des obersten Rockrings wie in KleiderFeder.Form
        var mitte = becken.Translation + new Vector3(mass.RockQuer[0], mass.BundUeber, mass.BundVor);
        int stoff = Array.IndexOf(gelenke, "Stoff_0_0");
        return kopf.GetProperty("meshes")[teil.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().Max(f =>
        {
            var a = f.GetProperty("attributes");
            var (orte, knochen, gewichte) = (Feld<Vector3>(a.GetProperty("POSITION"), 12), Feld<int>(a.GetProperty("JOINTS_0"), 4), Feld<Vector4>(a.GetProperty("WEIGHTS_0"), 16));
            return Kleiderausweis.Bundweite(orte, i => Enumerable.Range(0, 4).Sum(k => (knochen[i] >> 8 * k & 255) == stoff ? gewichte[i][k] : 0), mitte, mass.RockBreite[0], mass.RockTiefe[0]);
        });
    }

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
        ("Kleiderdatei: kaputte Gewichte fallen auf, bevor sie hinter ein Feld greifen", () =>
        {
            float[] w = [1, 0, 0, 0, .5f, .5f, 0, 0];
            int[] k = [2, 99, -1, 0, 0, 1, 0, 0]; // ohne Gewicht darf eine Nummer beliebig sein
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(2, k, w, 3) == null, "passt");
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(0, [], [], 3) != null, "leeres Netz");
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(3, k, w, 3) != null, "Gewichte fehlen");
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(2, k.AsSpan(0, 4), w, 3) != null, "Knochen fehlen");
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(2, k, w, 2) != null, "Nummer zu groß");
            k[0] = -1;
            Pruefe.Wahr(Kleiderausweis.Gewichtsfehler(2, k, w, 3) != null, "Nummer negativ");
        }),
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
        ("Kleiderdatei: ein Hemd, das am Bund weiter ist als der Rock, fällt auf", () =>
        {
            Vector3 mitte = new(.01f, 1.1f, .03f);
            Vector3[] Ring(float weite) => [.. Enumerable.Range(0, 48).Select(i => mitte + new Vector3(.15f * weite * MathF.Cos(i * .1309f), -.01f, .12f * weite * MathF.Sin(i * .1309f)))];
            float Weite(float weite, float gewicht) => Kleiderausweis.Bundweite(Ring(weite), _ => gewicht, mitte, .15f, .12f);
            Pruefe.Wahr(MathF.Abs(Weite(.974f, 1) - .974f) < .001f, "wie heute gebaut");
            Pruefe.Wahr(Weite(1.05f, 1) > 1.04f, "zu weit");
            Pruefe.Wahr(Weite(1.05f, .2f) == 0, "Ecken an Arm oder Rumpf zählen nicht");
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
                float bund = Bund(datei, kopf, mass);
                Pruefe.Wahr(bund is > .5f and <= 1, $"{id}: Hemd am Bund {bund * 100:F1} % der Weite von Rock und Gürtel, es darf höchstens 100 % haben");
                string import = File.ReadAllText(datei + ".import");
                foreach (string zeile in new[] { "meshes/generate_lods=false", "meshes/force_disable_compression=true", "skins/use_named_skins=true" })
                    Pruefe.Wahr(import.Contains(zeile), $"{id}: {zeile} fehlt in der .import-Datei");
            }
        }),
    ];
}
