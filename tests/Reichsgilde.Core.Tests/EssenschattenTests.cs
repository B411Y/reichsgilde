using System.Numerics;
using Reichsgilde;

/// <summary>Das Licht der Esse wirft in den Räumen der Schmiede Schatten (Nutzer, 29.12.2026): wann, und welche Teile keinen werfen.</summary>
static class EssenschattenTests
{
    static string Code(string datei) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "scripts", datei));

    static (Vector3 Lo, Vector3 Hi) Kasten(IEnumerable<Vector3> ecken) => ecken.Aggregate((Lo: new Vector3(float.MaxValue), Hi: new Vector3(float.MinValue)),
        (k, e) => (Vector3.Min(k.Lo, e), Vector3.Max(k.Hi, e)));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Essenschatten: nur im gezeigten Raum und nicht bei Schattenqualität Niedrig", () =>
        {
            Pruefe.Wahr(Schmiedmodell.EsseWirftSchatten(false, "raum:werk", "raum:werk"), "Werkraum, Mittel und Hoch");
            Pruefe.Wahr(!Schmiedmodell.EsseWirftSchatten(true, "raum:werk", "raum:werk"), "Niedrig: aus");
            Pruefe.Wahr(!Schmiedmodell.EsseWirftSchatten(false, "raum:werk", "raum:lager"), "im Lager: aus");
            Pruefe.Wahr(!Schmiedmodell.EsseWirftSchatten(false, "raum:werk", null), "nicht im Haus: aus");
        }),

        ("Essenschatten: Nur die Schmiede hat sie, und nur Teile des eigenen Raums werfen sie", () =>
        {
            var code = Code("Stadtansicht.Innenmodell.cs");
            Pruefe.Wahr(code.Contains("if (schmiedNeu && !_essenlichtAlt) EssenschattenAnlegen(md, wurzel);"), "andere Berufe bleiben ohne");
            Pruefe.Wahr(code.Contains("licht.ShadowCasterMask = Essenwerfer;"), "nur ausgesuchte Teile, nichts aus dem Lager darüber");
            Pruefe.Wahr(code.Contains("if (art != LichtArt.Glut) continue;"), "Fenster und Lampen bleiben ohne");
        }),

        ("Essenlicht: Der Blasebalg macht es weich heller, höchstens ein Viertel, und ohne Pumpen nicht", () =>
        {
            for (var i = 0; i <= 100; i++)
            {
                Pruefe.Gleich(1f, Schmiedmodell.Balgschub(0f, i / 100.0), "niemand pumpt");
                Pruefe.Wahr(Schmiedmodell.Balgschub(1f, i / 100.0) is >= 1.08f and <= 1.2501f, "Grenzen");
                Pruefe.Wahr(MathF.Abs(Schmiedmodell.Balgschub(1f, i / 100.0) - Schmiedmodell.Balgschub(1f, (i + 1) / 100.0)) < 0.01f, "kein Sprung");
            }
            Pruefe.Wahr(Schmiedmodell.Balgschub(1f, 0.5) > Schmiedmodell.Balgschub(1f, 0), "am hellsten, wenn der Hebel unten ist");
        }),

        ("Essenlicht: Es flackert nach der vorhandenen Regel des Feuers, der Lichtort bleibt", () =>
        {
            var code = Code("Stadtansicht.Innenmodell.cs");
            var von = code.IndexOf("private void EssenlichtNachfuehren(", StringComparison.Ordinal);
            var teil = code[von..code.IndexOf("\n    }", von, StringComparison.Ordinal)];
            Pruefe.Wahr(teil.Contains("flamme.Lichtfaktor()"), "Takt der Flamme");
            Pruefe.Wahr(teil.Contains("glut.EmissionEnergyMultiplier = md.GlutAn * staerke"), "Glut im selben Takt");
            Pruefe.Wahr(!teil.Contains("Position"), "ein wandernder Lichtort zeichnete die Schattenkarte jedes Bild neu");
        }),

        ("Essenschatten: Amboss, Trog und Blasebalg werfen ihn, die Esse selbst, Zangen und der Raum nicht", () =>
        {
            foreach (var name in new[] { "Esse", "Esse_40", "Esse_15", "Glutbett", "Rauchfang", "Ausstattung_Zangen", "Ausstattung_Zangen_40", "Raum_Werk", "Decke_Werk", "Tuer_Werk_Lager", "Ausstattung_Halle" })
                Pruefe.Wahr(!Schmiedmodell.WirftEssenschatten(name), name);
            foreach (var (datei, zahl) in new[] { (Schmiedmodell.AusstattungEins, 15), (Schmiedmodell.Ausstattung, 2), (Schmiedmodell.Zwei, 3), (Schmiedmodell.Drei, 3) })
                Pruefe.Gleich(zahl, SchmiedAusstattungTests.Lesen(datei).Namen.Where(Schmiedmodell.WirftEssenschatten).Distinct().Count(), datei);
        }),

        ("Essenschatten: Was weggelassen ist, steht außer Reichweite des Lichts (5 m)", () =>
        {
            var licht = SchmiedAusstattungTests.Lesen(Schmiedmodell.Eins).Lichter.Single(l => l.Value.Art == "Glut").Value.Ort;
            foreach (var name in new[] { "Ausstattung_Werkbank", "Ausstattung_Stabeisen" })
            {
                var (lo, hi) = Kasten(SchmiedAusstattungTests.Lesen(Schmiedmodell.AusstattungEins).Teile.Where(t => t.Knoten == name).SelectMany(t => t.Ecken));
                Pruefe.Wahr(Vector3.Distance(licht, Vector3.Clamp(licht, lo, hi)) > 5f, name);
            }
        }),

        ("Essenschatten: Nur das erste Licht wirft ihn, in zwei Durchgängen", () =>
        {
            var code = Code("Stadtansicht.Innenmodell.cs");
            Pruefe.Wahr(code.Contains("var an = i == 0 && Schmiedmodell.EsseWirftSchatten("), "zweite Esse der Stufe 3 ohne");
            Pruefe.Wahr(code.Contains("rund.OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid"), "zwei statt sechs Durchgänge");
        }),

        ("Essenschatten: In allen drei Stufen sitzt jedes Glutlicht in der Esse", () =>
        {
            foreach (var (datei, zahl) in new[] { (Schmiedmodell.Eins, 1), (Schmiedmodell.Zwei, 1), (Schmiedmodell.Drei, 2) })
            {
                var m = SchmiedAusstattungTests.Lesen(datei);
                var lichter = m.Lichter.Where(l => l.Value.Art == "Glut").ToList();
                Pruefe.Gleich(zahl, lichter.Count, datei);
                var (lo, hi) = Kasten(m.Teile.Where(t => t.Knoten == "Esse").SelectMany(t => t.Ecken));
                foreach (var (name, (ort, _)) in lichter) Pruefe.Wahr(Vector3.Clamp(ort, lo, hi) == ort, $"{datei}: {name} liegt nicht in der Esse");
            }
        }),

        ("Essenschatten: Der Schattenwerfer der Halle (Stufe 2) lässt nur die Zangen am Essensockel weg, und zwar ganz", () =>
        {
            var dreiecke = SchmiedAusstattungTests.Lesen(Schmiedmodell.Ausstattung).Teile.Where(t => t.Knoten == "Ausstattung_Halle").SelectMany(t => t.Ecken.Chunk(3)).ToList();
            var weg = dreiecke.Where(d => d.All(Schmiedmodell.AmEssensockel)).ToList();
            Pruefe.Wahr(weg.Count > 100 && weg.Count < dreiecke.Count / 4, $"{weg.Count} von {dreiecke.Count} Dreiecken");
            Pruefe.Gleich(weg.Count, dreiecke.Count(d => d.Any(Schmiedmodell.AmEssensockel)), "angeschnittene Teile");
        }),
    };
}
