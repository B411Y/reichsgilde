using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Der flache Fuß im Stand. Einige Stadtkörper sind mit gestrecktem Fuß gebunden (Elbin 30 Grad): In ihrer Ruhelage stehen sie auf den Zehen.
/// Wie weit, steht als <see cref="Kleidmass.SchuhNeigung"/> im Kleidmaß, denn der flache Schuh wird um denselben Winkel in diese Ruhelage gedreht.
/// Die Standhaltung dreht den Fuß zurück und senkt das Becken um <see cref="Kleidmass.SchuhHub"/>, dann liegt die Schuhsohle auf dem Boden.
/// Ohne Godot, damit ein Test dieselbe Rechnung am Körpernetz prüft (StandfussTests.cs).
/// </summary>
public static class Standfuss
{
    /// <summary>Drehung des Fußes gegenüber seinem Unterschenkel. Beide Angaben sind Ruhelagen im Skelettraum (Y oben, Z vorn).</summary>
    public static Quaternion Flach(Quaternion unterschenkel, Quaternion fuss, float neigungGrad) =>
        Quaternion.Normalize(Quaternion.Inverse(unterschenkel) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -neigungGrad * MathF.PI / 180) * fuss);
}
