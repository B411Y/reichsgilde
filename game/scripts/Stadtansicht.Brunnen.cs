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
            // Nah- und Fernmodell aus tools/modelle/ziehbrunnen.py haben dieselben
            // Lagegrenzen. Nur der Kübel um (0, 0.116) und das freie Seil bewegen sich.
            instance uniform vec3 hub = vec3(0.0);
            void vertex() {
                if (VERTEX.y > 0.80 && VERTEX.y < 1.37 && length(VERTEX.xz - vec2(0.0, 0.116)) < 0.21) {
                    vec3 mitte = vec3(0.0, 1.13, 0.116);
                    float c = cos(hub.z);
                    float s = sin(hub.z);
                    mat2 kippen = mat2(vec2(c, s), vec2(-s, c));
                    VERTEX.yz = mitte.yz + kippen * (VERTEX.yz - mitte.yz) + hub.xy;
                    NORMAL.yz = kippen * NORMAL.yz;
                    TANGENT.yz = kippen * TANGENT.yz;
                    BINORMAL.yz = kippen * BINORMAL.yz;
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
