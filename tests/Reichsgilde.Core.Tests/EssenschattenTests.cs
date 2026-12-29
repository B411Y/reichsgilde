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

        ("Essenschatten: Esse, Rauchfang, Amboss, Trog und Blasebalg werfen ihn, Glut, Zangen und der Raum nicht", () =>
        {
            foreach (var name in new[] { "Esse", "Esse_40", "Esse_15", "Esse_35", "Esse_08", "Rauchfang", "Rauchfang_35", "Rauchfang_08" })
                Pruefe.Wahr(Schmiedmodell.WirftEssenschatten(name), name);
            foreach (var name in new[] { "Glutbett", "Glutbett_35", "Glutbett_08", "Ausstattung_Zangen", "Ausstattung_Zangen_40", "Raum_Werk", "Decke_Werk", "Tuer_Werk_Lager", "Ausstattung_Halle" })
                Pruefe.Wahr(!Schmiedmodell.WirftEssenschatten(name), name);
            foreach (var (datei, zahl) in new[] { (Schmiedmodell.AusstattungEins, 19), (Schmiedmodell.Ausstattung, 2), (Schmiedmodell.Zwei, 5), (Schmiedmodell.Drei, 5) })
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

        ("Essenschatten: Stufe 1 hat zwischen Ziegelwand und Haube keine Stufe, auf der ein schwarzer Streifen läge", () =>
        {
            // Von der Glut über die Oberkante der Ziegel: Dahinter muss die Haube sofort beginnen, hinten, links und rechts
            var haube = SchmiedAusstattungTests.Lesen(Schmiedmodell.AusstattungEins).Teile.Where(t => t.Knoten == "Rauchfang").SelectMany(t => t.Ecken).Where(e => e.Y is > 2.48f and < 2.5f).ToList();
            foreach (var x in new[] { -3.8f, -3.4f, -2.95f, -2.5f, -2.1f })
                Pruefe.Wahr(haube.Any(e => MathF.Abs(e.X - x) < 0.2f && e.Z is > -1.56f and < -1.54f), $"hinten bei x = {x}");
            // An den Seiten je Stelle der Fußlinie: hinten vor den Ziegeln, ab z = -0,8 vor den Pfeilern, die dort 5,5 cm vorspringen
            foreach (var (z, links, rechts) in new[] { (-1.555f, -3.925f, -1.964f), (-0.86f, -3.925f, -1.964f), (-0.78f, -3.87f, -2.03f), (-0.36f, -3.87f, -2.03f) })
                foreach (var x in new[] { links, rechts })
                    Pruefe.Wahr(haube.Any(e => MathF.Abs(e.Z - z) < 0.01f && MathF.Abs(e.X - x) < 0.01f), $"Seite x = {x} bei z = {z}");
        }),

        ("Essenschatten: Jede Esse wirft ihn, ohne die Verzerrung des DualParaboloid", () =>
        {
            var code = Code("Stadtansicht.Innenmodell.cs");
            Pruefe.Wahr(code.Contains("var an = Schmiedmodell.EsseWirftSchatten("), "auch die zweite Esse der Stufe 3");
            Pruefe.Wahr(code.Contains("rund.OmniShadowMode = OmniLight3D.ShadowMode.Cube"), "sonst Lichtlecks an den großen Flächen");
        }),

        ("Essenschatten: Das versetzte Licht sitzt frei über der Glut, unter dem Rauchfang und hinter der Herdkante", () =>
        {
            foreach (var datei in new[] { Schmiedmodell.Eins, Schmiedmodell.Zwei, Schmiedmodell.Drei })
            {
                var m = SchmiedAusstattungTests.Lesen(datei);
                var glut = m.Teile.Where(t => t.Knoten == "Glutbett").Concat(datei == Schmiedmodell.Eins ? SchmiedAusstattungTests.Lesen(Schmiedmodell.AusstattungEins).Teile.Where(t => t.Knoten == "Glutbett") : []).SelectMany(t => t.Ecken).ToList();
                foreach (var (name, (anker, _)) in m.Lichter.Where(l => l.Value.Art == "Glut"))
                {
                    var ort = anker + Schmiedmodell.EssenlichtVersatz;
                    var (lo, hi) = Kasten(glut.Where(e => MathF.Abs(e.X - ort.X) < 1.5f));
                    Pruefe.Wahr(ort.X > lo.X && ort.X < hi.X && ort.Z > lo.Z && ort.Z < hi.Z, $"{datei}: {name} nicht über der Glut");
                    Pruefe.Wahr(ort.Y - hi.Y is > 0.1f and < 0.4f, $"{datei}: {name} {ort.Y - hi.Y} m über der Glut");
                }
            }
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
