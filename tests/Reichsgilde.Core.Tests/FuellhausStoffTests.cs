/// <summary>Füllhaus-Shader (Nutzer, 05.12.2026): Schnee wie bei den Zeilenhäusern; liest den Text von Shader und Spielcode (Godot läuft in den Tests nicht).</summary>
static class FuellhausStoffTests
{
    static string Spielordner()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "assets"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d ?? ".", "game");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Füllhaus-Stoff: Shader ruft wetter_flaeche mit den Grenzwerten des Trim-Shaders, Schnee dämpft die AO, Ruß und Innenansicht", () =>
        {
            var shader = File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", "fuellhaus.gdshader"));
            var trim = File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", "building_trim.gdshaderinc"));
            Pruefe.Wahr(shader.Contains("#include \"res://assets/shader/wetter.gdshaderinc\""), "teilt die Wetterfunktionen");
            Pruefe.Wahr(shader.Contains("wetter_flaeche(farbe, rau, wn_neu, schimmer, wn, wn, welt_ort, dach, 0.0,"), "derselbe Aufruf, Reihenhöhe 0 (geschlossene Decke, keine Reihen auf den Tripo-Dächern)");
            Pruefe.Wahr(trim.Contains("wetter_flaeche(final_color, rauheit, wn_neu, schimmer, wn, wn, welt_ort, dach, 1.55,"), "Gegenprobe: Trim-Shader unverändert");
            foreach (var zeile in new[] { "vec3(0.0, 0.45 + 0.9 * step(0.001, wetter_dach), 0.0)", "schnee = smoothstep(0.03, 0.3, dot(farbe - trocken, vec3(0.3, 0.59, 0.11)))" })
                Pruefe.Wahr(shader.Contains(zeile), "gleiche Grenzwerte: " + zeile);
            Pruefe.Wahr(File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", "wetter.gdshaderinc")).Contains("if (reihe <= 0.0) fein = 0.0;"), "Reihenhöhe 0 gibt die geschlossene Schneedecke");
            var eck = File.ReadAllText(Path.Combine(Spielordner(), "scripts", "Stadtansicht.Fuellhaeuser.cs"));
            Pruefe.Wahr(eck.Contains("new Decal") && !eck.Contains("new PlaneMesh") && eck.Contains("EckPflasterJahreszeit"), "Eckplatz: keine Bodenplatte, Pflaster als Decal, im Winter liegt der Schnee der Karte");
            Pruefe.Wahr(shader.Contains("ao_vorhanden > 0.5 ? texture(ao_tex, UV2).r : 1.0") && shader.Contains("AO = mix(verdeckung, 1.0, schnee)"), "Schnee dämpft die gebackene Verdeckung");
            Pruefe.Wahr(shader.Contains("s7_fuge(trocken, verdeckung") && shader.Contains("schnee = anteil.y * s7_dach_glattung") &&
                        shader.Contains("s7_traufrand(fuss_hoehe - s7_traufe)") && eck.Contains("SetShaderParameter(\"s7_traufe\", S7Traufhoehe"), "S7 nutzt die AO auch für die Schneedicke und spart die Traufe aus");
            Pruefe.Wahr(shader.Contains("uniform vec3 russ_tint") && shader.Contains("uniform float wetter_an"), "Ruß und Innenansicht");
        }),
        ("Füllhaus-Stoff: Spiel setzt den Shader für alle Flächen außer „Fenster“ (Nachtlicht), Brandschaden hat eine eigene Variante", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spielordner(), "scripts", "Stadtansicht.Fuellhaeuser.cs"));
            var brand = File.ReadAllText(Path.Combine(Spielordner(), "scripts", "Stadtansicht.Brandschaden.cs"));
            Pruefe.Wahr(code.Contains("res://assets/shader/fuellhaus.gdshader") && code.Contains("FuellStoffBauen(stoff, ao)"), "Füllhaus-Stoff aus dem Modellmaterial");
            Pruefe.Wahr(code.IndexOf("ResourceName == \"Fenster\"") < code.IndexOf("FuellStoffBauen(stoff, ao)"), "Fenster zuerst und ohne Füllhaus-Stoff");
            Pruefe.Wahr(!code.Contains("if (stoff.AlbedoTexture is null) continue;"), "auch Stufe 2 (nur Farbe) trägt Schnee");
            Pruefe.Wahr(code.Contains("vorlage.ResourceName == \"Stroh\" ? 1f : 0f"), "Strohdach mit steilem Schnee");
            Pruefe.Wahr(brand.Contains("FuellIstStoff(fuell)") && brand.Contains("FuellRussStoff(fuell, name, grad!)"), "Ruß am Dach über den Füllhaus-Stoff");
        }),
    };
}
