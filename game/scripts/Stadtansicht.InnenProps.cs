using Godot;
using Punkt = System.Numerics.Vector3;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static InnenPropKatalog<PackedScene>? _innenProps;
    private static InnenPropKatalog<PackedScene> InnenProps => _innenProps ??= InnenPropsLesen();

    private static InnenPropKatalog<PackedScene> InnenPropsLesen()
    {
        const string pfad = "res://daten/innen_props.json";
        static PackedScene? Laden(string datei) => ResourceLoader.Exists(datei) ? Vorladen.Laden<PackedScene>(datei) : null;
        static void Fehlt(string datei) => GD.Print($"Innenraum: {datei} fehlt, bisherige Darstellung bleibt.");

        if (!Godot.FileAccess.FileExists(pfad)) Fehlt(pfad);
        else
        {
            try { return new(Godot.FileAccess.GetFileAsString(pfad), Laden, Fehlt); }
            catch (System.Text.Json.JsonException ex) { GD.PushWarning($"Innenraum: {pfad} nicht lesbar: {ex.Message}"); }
        }
        return new("[]", Laden, Fehlt);
    }

    /// <summary>Die Originaltransformation der GLB bleibt erhalten. Der Halter setzt
    /// ihre Unterkante auf den Platz und skaliert alle Achsen gleichmäßig.</summary>
    private static Node3D? PropBauen(InnenProp? prop)
    {
        if (prop is null || InnenProps.Modell(prop) is not { } szene) return null;
        var gruppe = new Node3D { Name = "Prop_" + prop.Id };
        foreach (var ort in prop.Positionen)
        {
            var modell = szene.Instantiate<Node3D>();
            var halter = new Node3D { Position = new Vector3(ort[0], ort[1], ort[2]), RotationDegrees = new Vector3(prop.Neigung, prop.Drehung, 0) };
            gruppe.AddChild(halter);
            halter.AddChild(modell);
            var box = LokalerUmriss(halter) ?? default;
            var laenge = box.Size[(int)box.Size.MaxAxisIndex()];
            if (laenge <= 0)
            {
                gruppe.Free();
                return null;
            }
            modell.Position -= box.GetCenter() with { Y = box.Position.Y };
            halter.Scale = Vector3.One * (prop.Massstab / laenge);
        }
        return gruppe;
    }

    /// <summary>Erst nach den Klickflächen und dem Feuer. Der Kaufknoten selbst
    /// bleibt mit allen Kindern, seiner Sichtbarkeit und seiner Bedienung bestehen.</summary>
    private static void FestePropsAnlegen(ModellRaumDaten md, string beruf)
    {
        var gesetzt = new HashSet<string>();
        foreach (var p in InnenProps.Eintraege.Where(p => p.Beruf == beruf && p.Art is InnenPropArt.Fest or InnenPropArt.Kaufstueck)
                     .OrderBy(p => p.Braucht != null))
        {
            if (p.Braucht is { } basis && !gesetzt.Contains(basis)) continue;
            if (md.Wurzel.FindChild(p.Anker[0], true, false) is not Node3D anker || PropBauen(p) is not { } gruppe) continue;
            if (p.Koerper != null && (anker is not MeshInstance3D teil || !PropKoerperErsetzen(teil, p)))
            {
                gruppe.Free();
                continue;
            }
            anker.AddChild(gruppe);
            gesetzt.Add(p.Id);
            if (p.AbStufe > 1) md.StufenKnoten.Add((gruppe, p.AbStufe));
        }
    }

    /// <summary>Wie bei den Kegelflammen eine eigene Netzkopie. Materialien der
    /// Instanz (z. B. Glut, Laternen, Hausfarbe) auch bei wegfallenden Flächen mitnehmen.</summary>
    private static bool PropKoerperErsetzen(MeshInstance3D teil, InnenProp p)
    {
        if (teil.Mesh is not ArrayMesh netz) return false;
        var rest = new ArrayMesh();
        var stoffe = new List<Material?>();
        var ersetzt = 0;
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var stoff = netz.SurfaceGetMaterial(i);
            var felder = netz.SurfaceGetArrays(i);
            var art = netz.SurfaceGetPrimitiveType(i);
            if (art == Mesh.PrimitiveType.Triangles && (p.Materialien is null || p.Materialien.Contains(stoff?.ResourceName)))
            {
                var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var indizes = felder[(int)Mesh.ArrayType.Index];
                var alt = indizes.VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : indizes.AsInt32Array();
                var neu = new List<int>(alt.Length);
                Punkt Ecke(int j) => new(ecken[alt[j]].X, ecken[alt[j]].Y, ecken[alt[j]].Z);
                for (var j = 0; j < alt.Length; j += 3)
                {
                    if (p.Ersetzt(Ecke(j), Ecke(j + 1), Ecke(j + 2))) { ersetzt++; continue; }
                    neu.Add(alt[j]);
                    neu.Add(alt[j + 1]);
                    neu.Add(alt[j + 2]);
                }
                if (neu.Count == 0) continue;
                felder[(int)Mesh.ArrayType.Index] = neu.ToArray();
            }
            rest.AddSurfaceFromArrays(art, felder);
            rest.SurfaceSetMaterial(stoffe.Count, stoff);
            stoffe.Add(teil.GetSurfaceOverrideMaterial(i));
        }
        if (ersetzt == 0 || stoffe.Count == 0) return false;
        teil.Mesh = rest;
        for (var i = 0; i < stoffe.Count; i++) teil.SetSurfaceOverrideMaterial(i, stoffe[i]);
        return true;
    }

    private static void WerkstueckWechseln(ModellPlatz platz, string beruf, string ware, int stufe)
    {
        // Flüssigkeitsanker haben keine Platte und behalten Blasen und Dampf.
        if (platz.Platte is null || platz.WerkstueckAnker is not { } anker) return;
        var prop = InnenProps.Auswahl(beruf, anker.Name.ToString(), stufe, InnenPropArt.Werkstueck, ware);
        Node3D ziel = platz.Platte;
        if (prop != null)
        {
            if (!platz.Formen.TryGetValue(prop.Id, out var form))
            {
                form = platz.Formen[prop.Id] = PropBauen(prop);
                if (form != null)
                {
                    anker.AddChild(form);
                    RaumEbeneUebernehmen(form);
                }
            }
            ziel = form ?? platz.Platte;
        }
        platz.Werkstueck!.Visible = false;
        platz.Werkstueck = ziel;
    }

    // Ein Material pro Vorlage, auch bei acht verschiedenen Warenfarben.
    private static readonly Dictionary<BaseMaterial3D, ShaderMaterial> RegalStoffe = new();
    private static Shader? _regalShader;
    private static ShaderMaterial RegalStoff(BaseMaterial3D vorlage)
    {
        if (RegalStoffe.TryGetValue(vorlage, out var stoff)) return stoff;
        _regalShader ??= new Shader { Code = """
            shader_type spatial;
            uniform sampler2D farbbild : source_color, hint_default_white;
            uniform sampler2D normalbild : hint_normal;
            uniform vec4 grundfarbe : source_color;
            uniform float rauheit;
            uniform float metall;
            uniform float tiefe;
            instance uniform vec4 warenfarbe = vec4(1.0);
            void fragment() {
                ALBEDO = texture(farbbild, UV).rgb * grundfarbe.rgb * mix(vec3(1.0), warenfarbe.rgb, 0.65);
                ROUGHNESS = rauheit;
                METALLIC = metall;
                NORMAL_MAP = texture(normalbild, UV).rgb;
                NORMAL_MAP_DEPTH = tiefe;
            }
            """ };
        stoff = new ShaderMaterial { Shader = _regalShader };
        stoff.SetShaderParameter("farbbild", vorlage.AlbedoTexture);
        stoff.SetShaderParameter("normalbild", vorlage.NormalTexture);
        stoff.SetShaderParameter("grundfarbe", vorlage.AlbedoColor);
        stoff.SetShaderParameter("rauheit", vorlage.Roughness);
        stoff.SetShaderParameter("metall", vorlage.Metallic);
        stoff.SetShaderParameter("tiefe", vorlage.NormalEnabled ? vorlage.NormalScale : 0f);
        return RegalStoffe[vorlage] = stoff;
    }

    private static bool RegalPropAnlegen(string beruf, Node3D anker, int stufe, int nummer, Node3D gefaess, List<MeshInstance3D> farbteile)
    {
        var prop = InnenProps.Auswahl(beruf, anker.Name.ToString(), stufe, InnenPropArt.Regal, paritaet: nummer % 2);
        if (PropBauen(prop) is not { } modell) return false;
        gefaess.AddChild(modell);
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (teil.GetActiveMaterial(i) is not BaseMaterial3D vorlage) continue;
                teil.SetSurfaceOverrideMaterial(i, RegalStoff(vorlage));
            }
            farbteile.Add(teil);
        }
        return true;
    }
}
