using System.Text;
using System.Text.Json;
using Reichsgilde.Core.Partie;

/// <summary>
/// Stube Mensch S1 mit Tripo-Möbeln (Nutzer 08.12.2026): Das Raummodell <c>gebaeude/neubau/wohnhaus_mensch_s1_g1_innen.glb</c> behält alle Knoten,
/// die das Spiel sucht (Einrichtung_*, Gegenstand_*, Platz_*, Blick_*, Licht_*, Zimmertuer_*, Feuer_Herd, Tuer_*), hält das Budget (höchstens
/// 100.000 Dreiecke und 20 Materialien, Nutzer 08.12.2026), und jedes Netz der Tripo-Möbel trägt das Material <c>Moebel_Tripo_*</c> mit eigener Farbtextur und UV2 (Verdeckung
/// aus dem AO-Array). Die Regel dazu steht in <c>Stadtansicht.Neubau.cs</c> (Shader <c>moebel_tripo.gdshader</c>). Liest nur den JSON-Teil der Datei.
/// </summary>
static class MoebelTripoTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    static JsonDocument Glb(string datei)
    {
        var b = File.ReadAllBytes(datei);
        return JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, BitConverter.ToInt32(b, 12)));
    }

    static string Stube() => Path.Combine(Spiel(), "assets", "modelle", "gebaeude", "neubau", "wohnhaus_mensch_s1_g1_innen.glb");

    static readonly string[] Praefixe = { "Einrichtung_", "Gegenstand_", "Platz_", "Blick_", "Licht_", "Zimmertuer_", "Tuer_" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Tripo-Möbel: Die Stube Mensch S1 behält alle Knoten, die das Spiel sucht", () =>
        {
            using var glb = Glb(Stube());
            var namen = glb.RootElement.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("name").GetString()!).ToHashSet();
            foreach (var n in new[]
            {
                "Einrichtung_Hausapotheke", "Einrichtung_Hauswaechter", "Einrichtung_Hauswappen", "Gegenstand_Truhe", "Gegenstand_Familienbuch", "Gegenstand_Bauplan",
                "Gegenstand_Werkzeug", "Gegenstand_Geld", "Platz_Oberhaupt", "Platz_Partner", "Platz_Kind_1", "Platz_Kind_2", "Platz_Kind_3", "Platz_Kind_4",
                "Blick_Auge", "Blick_Ziel", "Licht_Herd", "Licht_Raum", "Zimmertuer_Hinterzimmer", "Zimmertuer_Bibliothek", "Feuer_Herd", "Tuer_Innen",
                "Tuer_Wohnstube_Hinterzimmer", "Tuer_Wohnstube_Bibliothek", "Raum", "Tisch_Tripo", "Bank_Tripo", "Wandbrett_Tripo", "Wiege_Tripo", "Holzkorb_Tripo", "Eimer_Tripo", "Fass_Tripo", "Mehlkiste_Tripo", "Butterfass_Tripo", "Kienspanhalter_Tripo",
            })
                Pruefe.Wahr(namen.Contains(n), $"Knoten fehlt: {n}");
            Pruefe.Wahr(namen.Count(n => Praefixe.Any(p => n.StartsWith(p))) >= 22, "zu wenige Knoten mit Präfix");
        }),

        ("Tripo-Möbel: Stube höchstens 100.000 Dreiecke und 20 Materialien (Nutzer 08.12.2026), Tripo-Teile höchstens 6.000 Dreiecke, Tripo-Netze mit Moebel_Tripo_*, Farbtextur und UV2", () =>
        {
            using var glb = Glb(Stube());
            var w = glb.RootElement;
            var acc = w.GetProperty("accessors");
            var materialien = w.GetProperty("materials").EnumerateArray().Select(m => m.GetProperty("name").GetString()!).ToList();
            Pruefe.Wahr(materialien.Count <= 20, $"{materialien.Count} Materialien");
            var dreiecke = 0;
            foreach (var mesh in w.GetProperty("meshes").EnumerateArray())
                foreach (var p in mesh.GetProperty("primitives").EnumerateArray())
                    if (p.TryGetProperty("indices", out var i)) dreiecke += acc[i.GetInt32()].GetProperty("count").GetInt32() / 3;
            Pruefe.Wahr(dreiecke <= 100000, $"{dreiecke} Dreiecke");
            var gezaehlt = 0;
            foreach (var n in w.GetProperty("nodes").EnumerateArray())
            {
                var name = n.GetProperty("name").GetString()!;
                if (!n.TryGetProperty("mesh", out var m) || !name.EndsWith("_Tripo") && name != "Gegenstand_Truhe") continue;
                var p = w.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives")[0];
                Pruefe.Wahr(p.GetProperty("attributes").TryGetProperty("TEXCOORD_1", out _), $"{name}: UV2 fehlt (Verdeckung)");
                var stoff = w.GetProperty("materials")[p.GetProperty("material").GetInt32()];
                Pruefe.Wahr(stoff.GetProperty("name").GetString()!.StartsWith("Moebel_Tripo"), $"{name}: Materialname");
                Pruefe.Wahr(stoff.GetProperty("pbrMetallicRoughness").TryGetProperty("baseColorTexture", out _), $"{name}: eigene Farbtextur fehlt");
                var tri = w.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives")[0];
                Pruefe.Wahr(acc[tri.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32() / 3 <= 6000, $"{name}: mehr als 6.000 Dreiecke");
                gezaehlt++;
            }
            Pruefe.Gleich(11, gezaehlt);      // elf Tripo-Teile; Kamin und Kessel von Tripo ersetzt seit 27.12.2026 der Kamin mit Eisenarm (KaminTests)
        }),

        ("Tripo-Möbel: Materialregel und Shader stehen im Spiel (Moebel_Tripo, UV2-Verdeckung aus dem AO-Array)", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spiel(), "scripts", "Stadtansicht.Neubau.cs"));
            Pruefe.Wahr(code.Contains("MoebelTripoName = \"Moebel_Tripo\""), "Regel in Stadtansicht.Neubau.cs fehlt");
            Pruefe.Wahr(code.Contains("moebel_tripo.gdshader"), "Shader nicht eingebunden");
            var shader = File.ReadAllText(Path.Combine(Spiel(), "assets", "shader", "moebel_tripo.gdshader"));
            Pruefe.Wahr(shader.Contains("ao_uv2_tex") && shader.Contains("UV2") && shader.Contains("albedo_tex"), "Shader ohne Farbtextur oder UV2-Verdeckung");
        }),

        ("Tripo-Möbel: Die eingebetteten Farbtexturen bleiben im Modell (Import „einbetten“, keine Bilddateien neben der GLB)", () =>
        {
            var einstellung = File.ReadAllText(Stube() + ".import");
            Pruefe.Wahr(einstellung.Contains("gltf/embedded_image_handling=2"), "Import muss die Bilder einbetten (Wert 2), sonst legt Godot vier JPG neben die GLB");
            Pruefe.Gleich(0, Directory.GetFiles(Path.GetDirectoryName(Stube())!, "wohnhaus_mensch_s1_g1_innen_*.jpg").Length);
        }),

        ("Tripo-Möbel: Die anderen Grundformen und Völker behalten ihre Möbel (kein Moebel_Tripo außerhalb von Mensch S1 g1)", () =>
        {
            var ordner = Path.GetDirectoryName(Stube())!;
            foreach (var datei in Directory.GetFiles(ordner, "wohnhaus_*_innen.glb"))
            {
                if (datei == Stube()) continue;
                using var glb = Glb(datei);
                var tripo = glb.RootElement.GetProperty("materials").EnumerateArray().Any(m => m.GetProperty("name").GetString()!.StartsWith("Moebel_Tripo"));
                Pruefe.Wahr(!tripo, $"{Path.GetFileName(datei)} enthält Tripo-Möbel");
            }
        }),
    };
}
