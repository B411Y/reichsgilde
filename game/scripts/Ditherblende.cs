using System.Text;
using System.Text.RegularExpressions;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Gerastertes Aus- und Einblenden (KW-14, Teamleiter 22.12.2026: „gerastert ausblenden statt Transparenz“). Über
/// <see cref="GeometryInstance3D.Transparency"/> kam der Wagen unter 50 % milchig-weiß und ohne Schatten in die durchsichtige Zeichenfolge. Hier bekommt
/// jedes Material eine <b>Kopie mit Raster</b> (<c>blende.gdshaderinc</c>): Der Shader lässt nach einem Bayer-Raster 4×4 in Bildschirmpunkten einen Teil
/// der Bildpunkte weg, im Bild wie in der Schattenkarte. Das Material bleibt deckend, Farbe und Schatten bleiben, wie sie sind.
/// <list type="bullet">
/// <item>Die Deckkraft steht je Instanz in <c>instance uniform float rg_blende</c>: Alle Wagen teilen sich die Kopie, keiner verstellt dem anderen sein Material.</item>
/// <item>Eigene Shader (<see cref="ShaderMaterial"/>, z. B. <c>oberflaeche.gdshader</c>, <c>figur.gdshader</c>, <c>tier_skelett.gdshader</c>): Kopie des Codes mit einer
/// Zeile am Anfang von <c>fragment()</c>.</item>
/// <item><see cref="BaseMaterial3D"/> (z. B. das Fell der Pferde): ein schlichter Ersatz-Shader mit Farbe, Textur, Eckenfarbe, Rauheit, Metall, Normalen und
/// Leuchten. Er gilt nur die Sekunde der Blende.</item>
/// <item>Gebackene Figuren (<c>tier_vat</c>, <c>figur_vat</c>, MultiMesh): die Stufe steht in <c>INSTANCE_CUSTOM.y</c> über <see cref="VatFaktor"/> (<see cref="VatShader"/>).</item>
/// </list>
/// Gezeigt wird die Kopie nur, solange geblendet wird; danach gibt die Stadtansicht dem Knoten seine Materialien zurück (kein Mehraufwand für Wagen,
/// die gerade nicht blenden).
/// </summary>
internal sealed class Ditherblende
{
    /// <summary>Name der Instanz-Uniform mit der Deckkraft (0 … 1).</summary>
    public const string Parameter = "rg_blende";

    /// <summary>Gebackene Figuren: Stufe der Blende (1 … 16, 0 = ganz zu sehen) mal diesem Faktor kommt zu <c>INSTANCE_CUSTOM.y</c> dazu.</summary>
    public const float VatFaktor = 65536f;

    private const string Include = "res://assets/shader/blende.gdshaderinc";
    private const string Faktor = "65536.0"; // VatFaktor im Shader-Code (Punkt, nicht Komma)

    private readonly Dictionary<Shader, Shader?> _shader = new();
    private readonly Dictionary<Shader, Shader?> _vatShader = new();
    private readonly Dictionary<Material, Material?> _stoffe = new();
    private readonly Dictionary<string, Shader> _standard = new();
    private readonly Dictionary<Material, ulong> _abgeglichen = new();

    /// <summary>
    /// Die Kopie mit Raster zu <paramref name="quelle"/>, je Material einmal angelegt; ihre Werte werden je Bild höchstens einmal nachgezogen (das Spiel färbt um,
    /// der Pixel-Look stellt Werte um). Null: Für dieses Material gibt es keine (dann blendet die Stadtansicht wie früher über die Transparenz).
    /// </summary>
    public Material? Variante(Material quelle)
    {
        if (!_stoffe.TryGetValue(quelle, out var kopie)) _stoffe[quelle] = kopie = Erzeugen(quelle);
        if (kopie is not null && quelle is BaseMaterial3D b && kopie is ShaderMaterial kb) kb.SetShaderParameter("farbe", b.AlbedoColor); // Hausfarbe umgefärbt
        else if (kopie is not null && quelle is ShaderMaterial s && kopie is ShaderMaterial k)
        {
            var bild = Engine.GetProcessFrames();
            if (!_abgeglichen.TryGetValue(quelle, out var zuletzt) || zuletzt != bild)
            {
                _abgeglichen[quelle] = bild;
                Werte(s, k);
            }
        }
        return kopie;
    }

    private Material? Erzeugen(Material quelle)
    {
        Material? kopie = quelle switch
        {
            ShaderMaterial { Shader: { } shader } s when Variante(shader) is { } neu => new ShaderMaterial { Shader = neu, RenderPriority = s.RenderPriority, ResourceName = s.ResourceName },
            BaseMaterial3D b => Standard(b),
            _ => null,
        };
        if (kopie is null)
        {
            GD.PushWarning($"[blende] keine Kopie mit Raster für {quelle.GetType().Name} „{quelle.ResourceName}“ ({(quelle as ShaderMaterial)?.Shader?.ResourcePath}); blendet über die Transparenz");
            return null;
        }
        if (quelle.NextPass is { } weiter) kopie.NextPass = Variante(weiter) ?? weiter;
        if (quelle is ShaderMaterial s0 && kopie is ShaderMaterial k0) Werte(s0, k0);
        return kopie;
    }

    // Alle Uniforms des Materials in die Kopie (gleicher Code, gleiche Namen)
    private static void Werte(ShaderMaterial quelle, ShaderMaterial ziel)
    {
        foreach (var eintrag in quelle.Shader.GetShaderUniformList())
        {
            var name = eintrag.AsGodotDictionary()["name"].AsStringName();
            ziel.SetShaderParameter(name, quelle.GetShaderParameter(name));
        }
    }

    private Shader? Variante(Shader shader)
    {
        if (!_shader.TryGetValue(shader, out var neu)) _shader[shader] = neu = Bauen(shader.Code, vat: false);
        return neu;
    }

    /// <summary>Kopie eines Shaders der gebackenen Figuren (<c>tier_vat</c>, <c>figur_vat</c>): Stufe der Blende aus <c>INSTANCE_CUSTOM.y</c>.</summary>
    public Shader? VatShader(Shader shader)
    {
        if (!_vatShader.TryGetValue(shader, out var neu)) _vatShader[shader] = neu = Bauen(shader.Code, vat: true);
        return neu;
    }

    /// <summary>Kopie eines Materials der gebackenen Figuren mit <see cref="VatShader"/> und denselben Werten; null, wenn der Shader nicht passt.</summary>
    public ShaderMaterial? VatStoff(ShaderMaterial quelle)
    {
        if (VatShader(quelle.Shader) is not { } shader) return null;
        var kopie = new ShaderMaterial { Shader = shader, RenderPriority = quelle.RenderPriority, ResourceName = quelle.ResourceName };
        Werte(quelle, kopie);
        return kopie;
    }

    private static Shader? Bauen(string code, bool vat)
    {
        var neu = Einbauen(code, vat);
        if (neu is null) return null;
        return new Shader { Code = neu };
    }

    /// <summary>
    /// Baut das Raster in den Code eines räumlichen Shaders ein: Kopf (Include und Instanz-Uniform) hinter <c>render_mode</c> bzw. <c>shader_type</c>, die Prüfung
    /// als erste Zeile von <c>fragment()</c> (ohne <c>fragment()</c> kommt eines dazu). <paramref name="vat"/>: zusätzlich die Stufe je Instanz aus
    /// <c>INSTANCE_CUSTOM.y</c> (die übrigen Stellen lesen den Wert ohne sie). Null für andere Shaderarten.
    /// </summary>
    internal static string? Einbauen(string code, bool vat)
    {
        var art = Regex.Match(code, @"^\s*shader_type\s+spatial\s*;", RegexOptions.Multiline);
        if (!art.Success) return null;
        var modus = Regex.Match(code, @"^\s*render_mode[^;]*;", RegexOptions.Multiline);
        var kopfNach = modus.Success && modus.Index > art.Index ? modus.Index + modus.Length : art.Index + art.Length;
        var kopf = new StringBuilder();
        kopf.Append("\n#include \"").Append(Include).Append("\"\ninstance uniform float ").Append(Parameter).Append(" = 1.0;\n");
        var deckkraft = Parameter;
        if (vat)
        {
            kopf.Append("varying flat float rg_vat_blende;\n");
            deckkraft = $"min({Parameter}, rg_vat_blende)";
        }
        var rest = code[kopfNach..];
        if (vat)
        {
            var vertex = Regex.Match(rest, @"void\s+vertex\s*\(\s*\)\s*\{");
            if (!vertex.Success) return null;
            rest = Regex.Replace(rest, @"INSTANCE_CUSTOM\.y\b", $"(INSTANCE_CUSTOM.y - {Faktor} * floor(INSTANCE_CUSTOM.y / {Faktor}))");
            vertex = Regex.Match(rest, @"void\s+vertex\s*\(\s*\)\s*\{");
            var ende = vertex.Index + vertex.Length;
            rest = rest[..ende] + $"\n\trg_vat_blende = 1.0 - floor(INSTANCE_CUSTOM.y / {Faktor}) / 16.0;" + rest[ende..];
        }
        var pruefung = $"\n\tif ({deckkraft} < blende_schwelle(FRAGCOORD.xy)) {{ discard; }}\n";
        var fragment = Regex.Match(rest, @"void\s+fragment\s*\(\s*\)\s*\{");
        rest = fragment.Success
            ? rest[..(fragment.Index + fragment.Length)] + pruefung + rest[(fragment.Index + fragment.Length)..]
            : rest + "\nvoid fragment() {" + pruefung + "}\n";
        return code[..kopfNach] + kopf + rest;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Ersatz für BaseMaterial3D
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Schlichter Ersatz für ein <see cref="BaseMaterial3D"/> mit Raster: Albedo (Farbe, Textur, Eckenfarbe), Rauheit, Metall, Glanz, Normalen, ORM, Leuchten,
    /// Alpha (Schere bzw. Mischung), Seiten und Filter wie das Original. Billboards und Triplanar gehen nicht (null).
    /// </summary>
    private ShaderMaterial? Standard(BaseMaterial3D b)
    {
        if (b.BillboardMode != BaseMaterial3D.BillboardModeEnum.Disabled || b.Uv1Triplanar) return null;
        var orm = b is OrmMaterial3D ? b.Get("orm_texture").As<Texture2D>() : null;
        var filter = b.TextureFilter switch
        {
            BaseMaterial3D.TextureFilterEnum.Nearest => "filter_nearest",
            BaseMaterial3D.TextureFilterEnum.Linear => "filter_linear",
            BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps => "filter_nearest_mipmap",
            BaseMaterial3D.TextureFilterEnum.NearestWithMipmapsAnisotropic => "filter_nearest_mipmap_anisotropic",
            BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic => "filter_linear_mipmap_anisotropic",
            _ => "filter_linear_mipmap",
        };
        var wiederholen = b.TextureRepeat ? "repeat_enable" : "repeat_disable";
        var seiten = b.CullMode switch { BaseMaterial3D.CullModeEnum.Disabled => "cull_disabled", BaseMaterial3D.CullModeEnum.Front => "cull_front", _ => "cull_back" };
        var modus = new List<string> { seiten };
        if (b.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded) modus.Add("unshaded");
        if (b.Transparency == BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass) modus.Add("depth_prepass_alpha");
        var alpha = b.Transparency switch
        {
            BaseMaterial3D.TransparencyEnum.AlphaScissor => "\tALPHA = a.a;\n\tALPHA_SCISSOR_THRESHOLD = schwelle;\n",
            BaseMaterial3D.TransparencyEnum.AlphaHash => "\tALPHA = a.a;\n\tALPHA_HASH_SCALE = 1.0;\n",
            BaseMaterial3D.TransparencyEnum.Disabled => "",
            _ => "\tALPHA = a.a;\n",
        };
        // Nur mit Normalkarte im Code: Wer NORMAL_MAP nennt, verlangt Tangenten im Netz (sonst warnt Godot je Fläche)
        var normalkarte = b.NormalEnabled ? b.NormalTexture : null;
        var (normalKopf, normalZeilen) = normalkarte is null ? ("", "") : (
            $"uniform sampler2D normal_textur : hint_normal, {filter}, {wiederholen};\nuniform float normal_staerke = 1.0;",
            "\tNORMAL_MAP = texture(normal_textur, UV).rgb;\n\tNORMAL_MAP_DEPTH = normal_staerke;");
        var schluessel = $"{string.Join(',', modus)}|{filter}|{wiederholen}|{alpha}|{normalkarte is not null}";
        if (!_standard.TryGetValue(schluessel, out var shader))
        {
            var code = $$"""
                shader_type spatial;
                render_mode {{string.Join(", ", modus)}};
                #include "{{Include}}"
                instance uniform float {{Parameter}} = 1.0;
                uniform vec4 farbe : source_color = vec4(1.0);
                uniform bool hat_textur = false;
                uniform sampler2D textur : source_color, {{filter}}, {{wiederholen}};
                uniform bool ecken = false;
                uniform bool ecken_srgb = false;
                uniform float rauheit = 1.0;
                uniform float metall = 0.0;
                uniform float glanz = 0.5;
                uniform bool hat_rauheit = false;
                uniform sampler2D rauheit_textur : hint_roughness_r, {{filter}}, {{wiederholen}};
                uniform vec4 rauheit_kanal = vec4(1.0, 0.0, 0.0, 0.0);
                uniform bool hat_orm = false;
                uniform sampler2D orm_textur : hint_default_white, {{filter}}, {{wiederholen}};
                {{normalKopf}}
                uniform bool leuchtet = false;
                uniform vec3 leuchten : source_color = vec3(0.0);
                uniform float leuchten_staerke = 1.0;
                uniform float schwelle = 0.5;
                uniform vec3 uv_mass = vec3(1.0);
                uniform vec3 uv_versatz = vec3(0.0);

                void vertex() {
                	UV = UV * uv_mass.xy + uv_versatz.xy;
                	if (ecken_srgb) {
                		COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) * (1.0 / 1.055), vec3(2.4)), COLOR.rgb * (1.0 / 12.92), lessThan(COLOR.rgb, vec3(0.04045)));
                	}
                }

                void fragment() {
                	if ({{Parameter}} < blende_schwelle(FRAGCOORD.xy)) { discard; }
                	vec4 a = farbe;
                	if (hat_textur) a *= texture(textur, UV);
                	if (ecken) a *= COLOR;
                	ALBEDO = a.rgb;
                	ROUGHNESS = rauheit;
                	METALLIC = metall;
                	SPECULAR = glanz;
                	if (hat_rauheit) ROUGHNESS *= dot(texture(rauheit_textur, UV), rauheit_kanal);
                	if (hat_orm) {
                		vec3 o = texture(orm_textur, UV).rgb;
                		AO = o.r;
                		ROUGHNESS *= o.g;
                		METALLIC *= o.b;
                	}
                {{normalZeilen}}
                	if (leuchtet) EMISSION = leuchten * leuchten_staerke;
                {{alpha}}
                }
                """;
            _standard[schluessel] = shader = new Shader { Code = code };
        }
        var m = new ShaderMaterial { Shader = shader, ResourceName = b.ResourceName, RenderPriority = b.RenderPriority };
        m.SetShaderParameter("farbe", b.AlbedoColor);
        if (b.AlbedoTexture is { } tex) { m.SetShaderParameter("hat_textur", true); m.SetShaderParameter("textur", tex); }
        m.SetShaderParameter("ecken", b.VertexColorUseAsAlbedo);
        m.SetShaderParameter("ecken_srgb", b.VertexColorUseAsAlbedo && b.VertexColorIsSrgb);
        m.SetShaderParameter("rauheit", b.Roughness);
        m.SetShaderParameter("metall", b.Metallic);
        m.SetShaderParameter("glanz", b.MetallicSpecular);
        if (orm is not null) { m.SetShaderParameter("hat_orm", true); m.SetShaderParameter("orm_textur", orm); }
        else if (b.RoughnessTexture is { } rau)
        {
            m.SetShaderParameter("hat_rauheit", true);
            m.SetShaderParameter("rauheit_textur", rau);
            m.SetShaderParameter("rauheit_kanal", b.RoughnessTextureChannel switch
            {
                BaseMaterial3D.TextureChannel.Green => new Vector4(0, 1, 0, 0),
                BaseMaterial3D.TextureChannel.Blue => new Vector4(0, 0, 1, 0),
                BaseMaterial3D.TextureChannel.Alpha => new Vector4(0, 0, 0, 1),
                BaseMaterial3D.TextureChannel.Grayscale => new Vector4(0.333f, 0.333f, 0.333f, 0),
                _ => new Vector4(1, 0, 0, 0),
            });
        }
        if (normalkarte is not null)
        {
            m.SetShaderParameter("normal_textur", normalkarte);
            m.SetShaderParameter("normal_staerke", b.NormalScale);
        }
        if (b.EmissionEnabled)
        {
            m.SetShaderParameter("leuchtet", true);
            m.SetShaderParameter("leuchten", b.Emission);
            m.SetShaderParameter("leuchten_staerke", b.EmissionEnergyMultiplier);
        }
        m.SetShaderParameter("schwelle", b.AlphaScissorThreshold);
        m.SetShaderParameter("uv_mass", b.Uv1Scale);
        m.SetShaderParameter("uv_versatz", b.Uv1Offset);
        return m;
    }
}
