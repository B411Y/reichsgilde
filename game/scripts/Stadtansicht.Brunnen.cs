using System.Collections.Generic;
using Godot;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Ein gemeinsames Modell für den festen Marktbrunnen und die frei gesetzten Gassenbrunnen.</summary>
public partial class Stadtansicht
{
    private const string ZiehbrunnenDatei = "gebaeude/ziehbrunnen";
    private const float BrunnenStandradius = 1.0f;
    private readonly List<Node3D> _brunnen = new(); // nur Marktbrunnen für den Ego-Block
    private readonly List<(MeshInstance3D Teil, Mesh Nah)> _ziehbrunnen = new();
    private ShaderMaterial? _ziehbrunnenStoff;
    private bool _brunnenFern;

    // COLOR.a unterscheidet die zwei kleinen Wasserflächen vom Trim. Die Rathaus-Arrays
    // kommen aus demselben Ressourcenspeicher wie am Gebäude. Kein eigener Texturatlas.
    private ShaderMaterial ZiehbrunnenStoff()
    {
        if (_ziehbrunnenStoff is not null) return _ziehbrunnenStoff;
        var stoff = new ShaderMaterial { ResourceName = "Ziehbrunnen", Shader = new Shader { Code = """
            shader_type spatial;
            uniform sampler2DArray farbe : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
            uniform sampler2DArray normale : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
            uniform sampler2DArray orm : filter_linear_mipmap_anisotropic, repeat_enable;
            uniform bool winter = false;
            // Maße beider Netze aus tools/modelle/ziehbrunnen.py. Der Knoten
            // bleibt an der Welle hängen, wenn der Knecht den Bügel abnimmt.
            // Das Hanfseil liegt im Texturband unter dem Eisen des Henkels.
            instance uniform vec4 hub = vec4(0.0);
            instance uniform float kurbel = 0.0;
            void vertex() {
                vec2 achse = vec2(1.682, 0.0);
                vec2 mitte = vec2(1.13, 0.116);
                bool eimer = VERTEX.y > 0.80 && VERTEX.y < 1.37 && length(VERTEX.xz - vec2(0.0, 0.116)) < 0.21;
                // Oberes Seilende liegt tangential auf der Wicklung, das
                // untere Ende gehört zum Knoten. Dazwischen spannt das Netz.
                bool seil = abs(VERTEX.y - 1.69) < 0.003 && abs(VERTEX.x) < 0.04 && VERTEX.z > 0.095;
                bool welle = !seil && ((abs(VERTEX.x) > 0.895 && length(VERTEX.yz - achse) < 0.42)
                    || (abs(VERTEX.x) < 0.56 && length(VERTEX.yz - achse) < 0.14));
                if (eimer || welle) {
                    bool henkel = eimer && VERTEX.y > 1.119 && VERTEX.y < 1.33
                        && abs(VERTEX.z - 0.116) < 0.018 && UV.y > 0.95;
                    bool knoten = eimer && VERTEX.y > 1.29 && UV.y < 0.95;
                    float winkel = welle ? kurbel : (henkel || VERTEX.y > 1.29 ? 0.0 : hub.z);
                    float c = cos(winkel);
                    float s = sin(winkel);
                    mat2 drehen = mat2(vec2(c, s), vec2(-s, c));
                    vec2 punkt = welle ? achse : mitte;
                    if (eimer && COLOR.a < 0.5) {
                        VERTEX.y -= 0.24 * (1.0 - hub.w);
                        VERTEX.xz = vec2(0.0, 0.116) + (VERTEX.xz - vec2(0.0, 0.116)) * (0.90 + 0.10 * hub.w);
                    }
                    VERTEX.yz = punkt + drehen * (VERTEX.yz - punkt);
                    if (eimer) VERTEX.yz += vec2(hub.x, knoten ? 0.0 : hub.y);
                    NORMAL.yz = drehen * NORMAL.yz;
                    TANGENT.yz = drehen * TANGENT.yz;
                    BINORMAL.yz = drehen * BINORMAL.yz;
                }
            }
            void fragment() {
                vec3 uvw = vec3(UV, 0.0);
                vec3 detail = texture(orm, uvw).rgb;
                if (COLOR.a < 0.5) {
                    ALBEDO = winter ? vec3(0.44, 0.58, 0.63) : COLOR.rgb;
                    ROUGHNESS = winter ? 0.42 : 0.14;
                } else {
                    ALBEDO = texture(farbe, uvw).rgb * COLOR.rgb;
                    NORMAL_MAP = texture(normale, uvw).rgb;
                    AO = detail.r;
                    ROUGHNESS = detail.g;
                    METALLIC = detail.b;
                }
            }
            """ } };
        stoff.SetShaderParameter("farbe", NeubauTextur<TextureLayered>("rathaus_ebenen_albedo.png"));
        stoff.SetShaderParameter("normale", NeubauTextur<TextureLayered>("rathaus_ebenen_normal.png"));
        stoff.SetShaderParameter("orm", NeubauTextur<TextureLayered>("rathaus_ebenen_orm.png"));
        stoff.SetShaderParameter("winter", _jahreszeit == Jahreszeit.Winter);
        return _ziehbrunnenStoff = stoff;
    }

    private void MarktbrunnenEinsetzen(Node3D markt)
    {
        // Die fünf alten Netze bleiben in der ursprünglichen GLB. Keine Registrierung
        // für den Strahl-Shader oder die alte Winterumschaltung, auch in der Werkstatt.
        foreach (var kind in markt.GetChildren())
            if (kind is MeshInstance3D teil && teil.Name.ToString() is "Brunnen" or "Brunnen_Trog" or "Brunnen_Wasser" or "Brunnen_Strahl" or "Brunnen_Eis")
                teil.Visible = false;
        if (Modell(ZiehbrunnenDatei)?.Instantiate<Node3D>() is not { } brunnen) return;
        markt.AddChild(brunnen);
        brunnen.Transform = Transform3D.Identity;
        _brunnen.Add(brunnen);
        brunnen.TreeExiting += () => _brunnen.Remove(brunnen);
        ZiehbrunnenEinrichten(brunnen);
    }

    private void ZiehbrunnenEinrichten(Node3D wurzel)
    {
        if (wurzel.FindChild("Brunnen_Nah", true, false) is not MeshInstance3D teil) return;
        teil.MaterialOverride = ZiehbrunnenStoff();
        var eintrag = (teil, teil.Mesh);
        _ziehbrunnen.Add(eintrag);
        teil.TreeExiting += () => _ziehbrunnen.Remove(eintrag);
        if (_brunnenFern && NaturNetz(ZiehbrunnenDatei + "_fern", "Brunnen_Fern") is { } fern) teil.Mesh = fern;
    }

    private void BrunnenNachZoom()
    {
        if (_kamera is null || _ziehbrunnen.Count == 0) return;
        var fern = _raum is null && _ego is null && _kamera.Size >= (_brunnenFern ? 47f : 50f);
        if (fern == _brunnenFern) return;
        var netz = fern ? NaturNetz(ZiehbrunnenDatei + "_fern", "Brunnen_Fern") : null;
        foreach (var (teil, nah) in _ziehbrunnen) teil.Mesh = netz ?? nah;
        _brunnenFern = fern;
    }
}
