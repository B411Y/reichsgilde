using Godot;

namespace Reichsgilde;

/// <summary>
/// Wasser aus einem Eimer, das gegen ein brennendes Haus geschüttet wird (Löschkette, <c>Stadtansicht.Loeschkette.cs</c>): ein Schwall Tropfen fliegt in einem
/// Bogen nach vorn (lokal +Z), spritzt am Ziel auseinander und dampft kurz auf. Ein
/// einziges Netz aus 48 Flächen, die Flugbahn rechnet der Shader (<c>wasserspritzer.gdshader</c>): ein Zeichenaufruf, keine Arbeit des Prozessors, kein Partikelsystem.
/// Das Netz ist geteilt. Jede Kette steuert ihre eigene Flugzeit ab dem Ausguss.
/// </summary>
public sealed partial class Wasserspritzer : Node3D
{
    private const int Tropfen = 48;
    private static ArrayMesh? _netz;
    private ShaderMaterial _material = null!;
    private MeshInstance3D _tropfen = null!;

    private static ArrayMesh Netz()
    {
        if (_netz is not null) return _netz;
        var ecken = new Vector3[Tropfen * 4];
        var farben = new Color[Tropfen * 4];
        var uv = new Vector2[Tropfen * 4];
        var index = new int[Tropfen * 6];
        var kanten = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        for (var i = 0; i < Tropfen; i++)
        {
            for (var k = 0; k < 4; k++)
            {
                ecken[i * 4 + k] = Vector3.Zero;
                farben[i * 4 + k] = new Color((i + 0.5f) / Tropfen, 0, 0, 1);
                uv[i * 4 + k] = kanten[k];
            }
            var b = i * 4;
            (index[i * 6], index[i * 6 + 1], index[i * 6 + 2], index[i * 6 + 3], index[i * 6 + 4], index[i * 6 + 5]) = (b, b + 1, b + 2, b, b + 2, b + 3);
        }
        var felder = new Godot.Collections.Array();
        felder.Resize((int)Mesh.ArrayType.Max);
        felder[(int)Mesh.ArrayType.Vertex] = ecken;
        felder[(int)Mesh.ArrayType.Color] = farben;
        felder[(int)Mesh.ArrayType.TexUV] = uv;
        felder[(int)Mesh.ArrayType.Index] = index;
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
        return _netz = netz;
    }

    // Keine Scherung entlang der Flugbahn. So steigt der Dampf auch bei
    // hohen Fenstern senkrecht auf und Spritzer bleiben gleich groß.
    public void Flugbahn(Vector3 start, Vector3 ziel)
    {
        var weg = ziel - start;
        Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(weg.X, weg.Z)), start);
        var lokal = new Vector3(0, weg.Y, new Vector2(weg.X, weg.Z).Length());
        _material.SetShaderParameter("aufschlag", lokal);
        _tropfen.CustomAabb = new Aabb(Vector3.Zero, lokal).Abs().Grow(1.5f);
    }

    public void Impuls(float seit)
    {
        _material.SetShaderParameter("zeit", seit);
        _material.SetShaderParameter("umgebung", Feuer.Umgebung);
    }

    public override void _Ready()
    {
        // Vor der glühenden Öffnung (2) und dem Brandvolumen (3) sichtbar.
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/wasserspritzer.gdshader"), RenderPriority = 4 };
        _tropfen = new MeshInstance3D
        {
            Name = "Tropfen", Mesh = Netz(), MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_tropfen);
    }
}
