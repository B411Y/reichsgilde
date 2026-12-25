using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Reichsgilde;

/// <summary>
/// Export-Ausschluss (AL-2, 23.12.2026): Die Bauvorlagen-Texturen bleiben im Projekt, gehen aber nicht ins fertige Spiel
/// (<c>exclude_filter</c> in <c>game/export_presets.cfg</c>). Geprüft wird, dass das Spiel nichts davon lädt – auch nicht über eine GLB
/// mit externer Textur oder einen zusammengesetzten Namen.
/// </summary>
static class ExportAusschlussTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    /// <summary>Alle Ausschlussmuster; beide Vorlagen müssen dieselben nennen. Godot schneidet Leerzeichen um das Komma ab.</summary>
    static List<string> AlleMuster()
    {
        var zeilen = File.ReadLines(Path.Combine(Spiel(), "export_presets.cfg")).Where(z => z.StartsWith("exclude_filter=")).ToList();
        Pruefe.Gleich(2, zeilen.Count, "Export-Vorlagen");
        Pruefe.Gleich(zeilen[0], zeilen[1], "Windows und Linux schließen dasselbe aus");
        return zeilen[0].Split('"')[1].Split(',').Select(m => m.Trim()).Where(m => m != "").ToList();
    }

    /// <summary>Die Muster unter <c>assets/texturen/</c> (Bauvorlagen).</summary>
    static List<string> Muster() => AlleMuster().Where(m => m.StartsWith("assets/texturen/")).ToList();

    /// <summary>Wie Godots <c>matchn</c>: <c>*</c> passt auf alles, auch auf <c>/</c>; Groß und klein egal.</summary>
    static Regex Als(string muster) => new("^" + Regex.Escape(muster).Replace("\\*", ".*").Replace("\\?", ".") + "$", RegexOptions.IgnoreCase);

    static IEnumerable<string> Dateien() => Directory.EnumerateFiles(Path.Combine(Spiel(), "assets"), "*", SearchOption.AllDirectories)
        .Where(d => !d.EndsWith(".import") && !d.EndsWith(".uid"))
        .Select(d => Path.GetRelativePath(Spiel(), d).Replace('\\', '/'));

    static HashSet<string> Ausgeschlossen()
    {
        var muster = Muster().Select(Als).ToList();
        return Dateien().Where(d => muster.Any(m => m.IsMatch(d))).ToHashSet();
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Export-Ausschluss: jedes Muster trifft etwas, und kein Code, keine Szene und keine Datendatei nennt eine ausgeschlossene Datei", () =>
        {
            var alle = Dateien().ToList();
            foreach (var muster in Muster())
                Pruefe.Wahr(alle.Any(Als(muster).IsMatch), "Muster ohne Treffer: " + muster);

            var namen = Ausgeschlossen().Select(d => Regex.Escape(Path.GetFileName(d))).Distinct();
            var suche = new Regex("(?<![A-Za-z0-9_])(" + string.Join("|", namen) + ")");
            string[] arten = { ".cs", ".gd", ".tscn", ".tres", ".json", ".gdshader", ".gdshaderinc", ".godot" };
            var texte = new[] { "scripts", "scenes", "daten", "karten", "assets", "addons" }
                .Select(o => Path.Combine(Spiel(), o)).Where(Directory.Exists)
                .SelectMany(o => Directory.EnumerateFiles(o, "*", SearchOption.AllDirectories))
                .Append(Path.Combine(Spiel(), "project.godot"))
                .Where(d => arten.Contains(Path.GetExtension(d)));
            foreach (var datei in texte)
                foreach (var zeile in File.ReadLines(datei))
                {
                    if (zeile.TrimStart().StartsWith("//")) continue; // Kommentare dürfen die Bauvorlagen nennen
                    var treffer = suche.Match(zeile);
                    Pruefe.Wahr(!treffer.Success, $"{Path.GetFileName(datei)} nennt die ausgeschlossene Datei {treffer.Value}");
                }
        });

        // Eine GLB mit externer Textur zieht diese beim Laden mit (so bei fuellung_heuschober.glb und strohdach_tripo_albedo_v3d.jpg)
        yield return ("Export-Ausschluss: keine GLB verweist auf eine ausgeschlossene Textur", () =>
        {
            var weg = Ausgeschlossen();
            foreach (var glb in Dateien().Where(d => d.EndsWith(".glb")))
            {
                var pfad = Path.Combine(Spiel(), glb);
                using var datei = new BinaryReader(File.OpenRead(pfad));
                datei.ReadBytes(12);
                var laenge = datei.ReadInt32();
                datei.ReadInt32();
                using var json = JsonDocument.Parse(Encoding.UTF8.GetString(datei.ReadBytes(laenge)));
                if (!json.RootElement.TryGetProperty("images", out var bilder)) continue;
                foreach (var bild in bilder.EnumerateArray())
                {
                    if (!bild.TryGetProperty("uri", out var uri) || uri.GetString()!.StartsWith("data:")) continue;
                    var ziel = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(pfad)!, Uri.UnescapeDataString(uri.GetString()!)));
                    var kurz = Path.GetRelativePath(Spiel(), ziel).Replace('\\', '/');
                    Pruefe.Wahr(!weg.Contains(kurz), $"{glb} braucht die ausgeschlossene Textur {kurz}");
                }
            }
        });

        // Zusammengesetzte Namen (NeubauStoff, RathausStoff): Blatt + "_albedo.png", Gruppe + "_ao_atlas.png" usw.
        yield return ("Export-Ausschluss: die zusammengesetzt geladenen Texturen bleiben im Spiel", () =>
        {
            var geladen = new List<string> { "haeuser_ao_ebenen", "innen_ao_ebenen", "zeilen_ao_ebenen" };
            foreach (var blatt in new[] { "haeuser_ebenen", "innen_ebenen", "rathaus_ebenen", "koelner_rathaus_ebenen", "rathaus_innen_trim",
                         "dom_trim", "dom_innen_trim", "dom_evangelisch_trim" })
                foreach (var art in new[] { "albedo", "normal", "orm" })
                    geladen.Add(blatt + "_" + art);
            geladen.AddRange(new[] { "rathaus_ao_atlas", "rathaus_innen_ao_atlas", "koelner_rathaus_ao_atlas", "dom_ao_atlas", "dom_innen_ao_atlas",
                "trim_s2_albedo", "trim_s2_normal", "strohdach_cc0_albedo", "strohdach_cc0_normal" });
            var weg = Ausgeschlossen();
            foreach (var name in geladen)
            {
                var pfad = $"assets/texturen/neubau/{name}.png";
                Pruefe.Wahr(File.Exists(Path.Combine(Spiel(), pfad)), "fehlt: " + pfad);
                Pruefe.Wahr(!weg.Contains(pfad), "ausgeschlossen: " + pfad);
            }
        });

        // Raster, Bildrate und Größe der Flammen (Feuer.cs, SimKennwerte): Fehlen sie, zeigt das fertige Spiel die Flammen in falscher Teilung.
        // Sie stehen nicht im include_filter; mit kommen sie, weil JSON für Godot eine Ressource ist (voller Export geprüft am 25.12.2026).
        yield return ("Export: die Kennwerte der Flammen kommen ins fertige Spiel", () =>
        {
            var filter = File.ReadLines(Path.Combine(Spiel(), "export_presets.cfg")).Where(z => z.StartsWith("export_filter=")).ToList();
            Pruefe.Gleich(2, filter.Count, "Export-Vorlagen");
            Pruefe.Wahr(filter.All(z => z == "export_filter=\"all_resources\""), "beide Vorlagen nehmen alle Ressourcen mit");
            var muster = AlleMuster().Select(Als).ToList(); // auch „*.json“ oder „assets/*“ nähme sie weg
            var bilder = Dateien().Where(d => Regex.IsMatch(d, "^assets/texturen/feuer/flamme_[a-z0-9_]+[.]png$")).ToList();
            Pruefe.Wahr(bilder.Count >= 4, "ruhig, wild, fenster und dach");
            foreach (var werte in bilder.Select(b => Path.ChangeExtension(b, ".json")))
            {
                Pruefe.Wahr(File.Exists(Path.Combine(Spiel(), werte)), "fehlt: " + werte);
                Pruefe.Wahr(!muster.Any(m => m.IsMatch(werte) || m.IsMatch("res://" + werte)), "ausgeschlossen: " + werte); // Godot vergleicht mit und ohne res://
            }
        });
    }
}
