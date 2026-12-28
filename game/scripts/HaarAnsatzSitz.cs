using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Sitz des gemalten Haaransatzes auf den Stadtköpfen. Die Schicht liegt nur <see cref="Hub"/> über der Haut, die Haarkarten viel höher: Sie braucht deshalb einen
/// eigenen, genau eingepassten Sitz, sonst verschwindet sie stellenweise unter der Haut. Eingepasst mit tools/modelle/haar_ansatz_sitz.py.
/// </summary>
internal readonly record struct HaarAnsatzSitz(Vector3 Ort, float Mass, Vector3 Grad = default)
{
    /// <summary>So weit hebt haar_ansatz.gdshader die Schicht im Kopfraum an, weg von der Kopfmitte.</summary>
    internal const float Hub = .001f;
    internal static readonly Vector3 Kopfmitte = new(0, .036f, .01f);

    internal static HaarAnsatzSitz? Fuer(string koerper) => koerper switch
    {
        "m_m1" => new(new(-.00118f, 1.66234f, -.00595f), 1.0622f, new(.02f, -.28f, -.2f)),
        "m_w1" => new(new(0, 1.5176f, -.047f), .971f),
        "z_m1" => new(new(-.003f, 1.1693f, .0047f), 1.247f),
        "z_w1" => new(new(-.0027f, 1.1159f, -.0432f), 1.15f),
        "e_m1" => new(new(-.0015f, 1.82237f, -.0274f), 1.1617f, new(.65f, -.1f, -.08f)),
        "e_w1" => new(new(-.00203f, 1.72709f, -.00548f), 1.0933f, new(1.04f, .02f, .07f)),
        "h_m1" => new(new(-.0024f, .9674f, -.0018f), .968f),
        "h_w1" => new(new(-.0024f, .9012f, -.0193f), .899f),
        _ => null,
    };

    /// <summary>Aus dem Kopfraum der Frisuren in den Ruheraum des Stadtkörpers (Drehung um x, dann y, dann z).</summary>
    internal Vector3 Punkt(Vector3 p)
    {
        const float r = MathF.PI / 180;
        p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitX, Grad.X * r));
        p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Grad.Y * r));
        return Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Grad.Z * r)) * Mass + Ort;
    }
}
