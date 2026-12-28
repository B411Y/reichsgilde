namespace Reichsgilde;

/// <summary>
/// Stände und Brunnen auf einem geneigten Marktplatz (ohne Godot, <c>StandbodenTests</c>): Sie stehen senkrecht auf der Höhe des höchsten Bodens unter ihnen,
/// versinken also bergseitig nicht. Was unten aufsteht (Pfosten, Tischbeine, Mauerfuß), wird talseitig bis in den Boden verlängert, lose Ware am Boden
/// (angelehnter Mühlstein, Kisten) rutscht als Ganzes hinunter. Gilt für jede Größe, auch für breitere Stände.
/// </summary>
public static class Standboden
{
    /// <summary>Bis zu dieser Höhe (Meter über dem Fuß des Modells) gehört eine Ecke zum Fuß eines Teils.</summary>
    public const float Fussrand = 0.05f;
    /// <summary>So tief (Meter) stecken verlängerte Füße im Boden, damit auch an einer Unebenheit nichts schwebt.</summary>
    public const float Einstecken = 0.02f;

    /// <summary>Die Höhe, auf der ein Modell mit dieser Grundfläche steht: der höchste Boden darunter (Mitte <paramref name="x"/>/<paramref name="z"/>, Achse der Breite, halbe Maße), jeden halben Meter gefragt.</summary>
    public static float Hoehe(float x, float z, float achseX, float achseZ, float halbU, float halbV, Func<float, float, float> boden)
    {
        var (nu, nv) = (Math.Max(1, (int)MathF.Ceiling(halbU * 4)), Math.Max(1, (int)MathF.Ceiling(halbV * 4)));
        var hoch = float.MinValue;
        for (var i = 0; i <= nu; i++)
            for (var j = 0; j <= nv; j++)
            {
                var (u, v) = (halbU * (2f * i / nu - 1), halbV * (2f * j / nv - 1));
                hoch = MathF.Max(hoch, boden(x + achseX * u - achseZ * v, z + achseZ * u + achseX * v));
            }
        return hoch;
    }

    /// <summary>Um wie viel ein Fuß an dieser Stelle hinunter muss (≤ 0).</summary>
    private static float Tiefer(float x, float z, float hoehe, Func<float, float, float> boden) => MathF.Min(0, boden(x, z) - hoehe) - Einstecken;

    /// <summary>Verlängert, was unten aufsteht: je Ecke (Ort in der Stadt, Y über dem Fuß des Modells) ihr neues Y.</summary>
    public static float[] Verlaengert(IReadOnlyList<(float X, float Y, float Z)> ecken, float hoehe, Func<float, float, float> boden) =>
        ecken.Select(e => e.Y > Fussrand ? e.Y : e.Y + Tiefer(e.X, e.Z, hoehe, boden)).ToArray();

    /// <summary>Senkt jedes zusammenhängende Stück, das den Boden berührt, als Ganzes bis auf den Boden; was höher liegt (auf dem Tisch), bleibt.</summary>
    public static float[] Abgesenkt(IReadOnlyList<(float X, float Y, float Z)> ecken, IReadOnlyList<int> dreiecke, float hoehe, Func<float, float, float> boden)
    {
        // Ecken am selben Ort sind eine (an harten Kanten liegen sie im Netz mehrfach)
        var vater = Enumerable.Range(0, ecken.Count).ToArray();
        int Wurzel(int k) { while (vater[k] != k) k = vater[k] = vater[vater[k]]; return k; }
        var orte = new Dictionary<(int, int, int), int>();
        for (var i = 0; i < ecken.Count; i++)
        {
            var ort = ((int)MathF.Round(ecken[i].X * 1000), (int)MathF.Round(ecken[i].Y * 1000), (int)MathF.Round(ecken[i].Z * 1000));
            if (!orte.TryAdd(ort, i)) vater[Wurzel(i)] = Wurzel(orte[ort]);
        }
        for (var i = 0; i + 2 < dreiecke.Count; i += 3)
        {
            vater[Wurzel(dreiecke[i])] = Wurzel(dreiecke[i + 1]);
            vater[Wurzel(dreiecke[i + 1])] = Wurzel(dreiecke[i + 2]);
        }
        var runter = new Dictionary<int, float>();
        for (var i = 0; i < ecken.Count; i++)
            if (ecken[i].Y <= Fussrand) runter[Wurzel(i)] = MathF.Min(runter.GetValueOrDefault(Wurzel(i)), Tiefer(ecken[i].X, ecken[i].Z, hoehe, boden));
        return ecken.Select((e, i) => e.Y + runter.GetValueOrDefault(Wurzel(i))).ToArray();
    }
}
