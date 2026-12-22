namespace Reichsgilde;

/// <summary>
/// Winkelregel für das schwingende Nasenschild (Schmied Stufe 1, nur Darstellung, kennt Godot nicht – SchildpendelTests.cs).
/// Der Ausschlag wächst mit der Windstärke des Wetters (0 bis 1): bis 0,2 hängt das Schild ruhig, bei 0,5 (windig, Regen)
/// schwingt es um höchstens ±4°, bei 1,0 (Sturm) um höchstens ±8°. Ein schweres Blechschild schwingt langsam (rund 1,7 s).
/// </summary>
public static class Schildpendel
{
    public const float RuheBis = 0.2f;
    public const float WindigWind = 0.5f;
    public const float WindigGrad = 4f;
    public const float SturmGrad = 8f;

    /// <summary>Größter Ausschlag in Grad bei dieser Windstärke.</summary>
    public static float Ausschlag(float wind)
    {
        if (wind <= RuheBis) return 0f;
        if (wind >= 1f) return SturmGrad;
        if (wind <= WindigWind) return WindigGrad * (wind - RuheBis) / (WindigWind - RuheBis);
        return WindigGrad + (SturmGrad - WindigGrad) * (wind - WindigWind) / (1f - WindigWind);
    }

    /// <summary>Winkel in Grad; <paramref name="schwingung"/> ist die Schwingung zwischen −1 und 1.</summary>
    public static float Winkel(float wind, float schwingung)
        => Ausschlag(wind) * System.Math.Clamp(schwingung, -1f, 1f);
}
