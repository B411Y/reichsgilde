using System.Text.Json;

namespace Reichsgilde.Core.Tests;

/// <summary>Stoffe mit eigenem Bild an Gebäuden: Regeln und ein Wächter über die Modelle, damit kein Haus mehr ohne Schnee und Nässe dasteht.</summary>
public static class WetterbildTests
{
    /// <summary>Bekannte Ausnahme: Die Sandsteinquader der Schmiede bekommen im Spiel eine Höhenkarte (Parallaxe) und behalten ihren Stoff. Kein Dach.</summary>
    const string Quader = Wetterbild.Quader;

    static readonly string Modelle = Path.Combine(Directory.GetParent(Datenpfad.Wirtschaft())!.Parent!.FullName, "assets", "modelle");

    /// <summary>Alle Außenmodelle unter „gebaeude“ mit ihren Stoffen, die ein Farbbild tragen.</summary>
    static IEnumerable<(string Datei, JsonElement Stoff)> Bildstoffe()
    {
        foreach (var pfad in Directory.GetFiles(Path.Combine(Modelle, "gebaeude"), "*.glb", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var datei = Path.GetRelativePath(Modelle, pfad).Replace('\\', '/')[..^4];
            if (datei.EndsWith("_innen") || datei.Contains("/kirchenmoebel/") || datei.Contains("/bauteile/")) continue;
            using var leser = new BinaryReader(File.OpenRead(pfad));
            leser.BaseStream.Position = 12;
            var laenge = leser.ReadInt32();
            leser.BaseStream.Position = 20;
            using var dokument = JsonDocument.Parse(leser.ReadBytes(laenge));
            if (!dokument.RootElement.TryGetProperty("materials", out var stoffe)) continue;
            foreach (var stoff in stoffe.EnumerateArray())
                if (stoff.TryGetProperty("pbrMetallicRoughness", out var pbr) && pbr.TryGetProperty("baseColorTexture", out _)) yield return (datei, stoff.Clone());
        }
    }

    static bool Geeignet(JsonElement stoff)
    {
        var undurchsichtig = !stoff.TryGetProperty("alphaMode", out var alpha) || alpha.GetString() == "OPAQUE";
        var leuchtet = stoff.TryGetProperty("emissiveTexture", out _)
            || stoff.TryGetProperty("emissiveFactor", out var farbe) && farbe.EnumerateArray().Any(w => w.GetDouble() > 0);
        var doppelseitig = stoff.TryGetProperty("doubleSided", out var beide) && beide.GetBoolean();
        return Wetterbild.Geeignet(undurchsichtig, leuchtet, doppelseitig, stoff.GetProperty("name").GetString() == Quader);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wetterbild: Nur undurchsichtige, doppelseitige Stoffe ohne Leuchten und Höhenkarte bekommen Schnee über ihr Bild", () =>
        {
            Pruefe.Wahr(Wetterbild.Geeignet(true, false, true, false), "Dach");
            Pruefe.Wahr(!Wetterbild.Geeignet(false, false, true, false), "durchsichtig");
            Pruefe.Wahr(!Wetterbild.Geeignet(true, true, true, false), "leuchtet");
            Pruefe.Wahr(!Wetterbild.Geeignet(true, false, false, false), "einseitig");
            Pruefe.Wahr(!Wetterbild.Geeignet(true, false, true, true), "Höhenkarte");
        });
        yield return ("Wetterbild: Die Dächer der Schmieden zählen als Ziegel und Schiefer, Wände und Dom nicht", () =>
        {
            Pruefe.Gleich("Dachziegel", Wetterbild.Schicht("Schmied_Ton"));
            Pruefe.Gleich("Dachziegel", Wetterbild.Schicht("Schmied_Brand"));
            Pruefe.Gleich("Schiefer", Wetterbild.Schicht("Schiefer"));
            foreach (var stoff in new[] { "Schmied_Eiche", "Schmied_Kalk", "Pflaster", "Domstein" }) Pruefe.Gleich(null, Wetterbild.Schicht(stoff), stoff);
        });
        yield return ("Wetterbild: Nur Gebäude werden gekennzeichnet, keine Karren, Schiffe oder Figuren", () =>
        {
            Pruefe.Wahr(Wetterbild.Gebaeude("gebaeude/koelner_dom") && Wetterbild.Gebaeude("gebaeude/neubau/schmied_s3"), "Gebäude");
            foreach (var datei in new[] { "props/karren", "wasser/wasser_hafensteg", "figuren/mensch", "umland/gebaeude/x" }) Pruefe.Wahr(!Wetterbild.Gebaeude(datei), datei);
        });
        yield return ("Wetterbild: Der Oberflächen-Shader hat genau einen render_mode außerhalb von #ifdef (das Raster der Karren hängt dahinter)", () =>
        {
            var zeilen = File.ReadAllLines(Path.Combine(Modelle, "..", "shader", "oberflaeche.gdshader"));
            Pruefe.Gleich(1, zeilen.Count(z => z.TrimStart().StartsWith("render_mode")));
            var davor = zeilen.TakeWhile(z => !z.TrimStart().StartsWith("render_mode")).ToList();
            Pruefe.Gleich(davor.Count(z => z.StartsWith("#if")), davor.Count(z => z.StartsWith("#endif")));
        });
        yield return ("Wetterbild: Jedes Außenmodell mit Farbbild kann Schnee und Nässe zeigen (Dom und Schmieden sind dabei)", () =>
        {
            var gefunden = Bildstoffe().ToList();
            foreach (var haus in new[] { "gebaeude/koelner_dom", "gebaeude/neubau/schmied_s1_flach", "gebaeude/neubau/schmied_s2", "gebaeude/neubau/schmied_s3" })
                Pruefe.Wahr(gefunden.Any(b => b.Datei == haus), $"{haus} mit eigenem Bild erwartet");
            var ohne = gefunden.Where(b => !Geeignet(b.Stoff)).Select(b => (b.Datei, Name: b.Stoff.GetProperty("name").GetString()!)).Where(b => b.Name != Quader).ToList();
            Pruefe.Wahr(ohne.Count == 0, "ohne Schnee und Nässe: " + string.Join(", ", ohne.Select(b => $"{b.Datei} „{b.Name}“")));
        });
    }
}
