using static Reichsgilde.Kettenabstand;

/// <summary>Löschkette (G-4, 20.12.2026): Helfer auf dem Anmarsch gehen nicht ineinander.</summary>
static class KettenabstandTests
{
    static float Abstand((float X, float Z, float Rx, float Rz) a, (float Dx, float Dz) va, (float X, float Z, float Rx, float Rz) b, (float Dx, float Dz) vb)
    {
        var (dx, dz) = (b.X + vb.Dx - a.X - va.Dx, b.Z + vb.Dz - a.Z - va.Dz);
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kettenabstand: weit genug auseinander bleibt alles, nah rücken beide quer auseinander", () =>
        {
            var weit = new List<(float, float, float, float)> { (0, 0, 0, 1), (1, 0, 0, 1) };
            Pruefe.Gleich((0f, 0f), Versatz(weit)[0]);
            var nah = new List<(float X, float Z, float Rx, float Rz)> { (0, 0, 0, 1), (0.2f, 0, 0, 1) };
            var v = Versatz(nah);
            Pruefe.Wahr(Abstand(nah[0], v[0], nah[1], v[1]) > 0.2f + 0.05f, "nach dem Versatz weiter auseinander");
            Pruefe.Ungefaehr(0, v[0].Dz, 1e-6); // nur quer zur Gehrichtung (z), nicht vor oder zurück
        }),
        ("Kettenabstand: deckungsgleich wird nach der Reihenfolge getrennt, stetig zum Mindestabstand hin", () =>
        {
            var gleich = new List<(float X, float Z, float Rx, float Rz)> { (5, 5, 1, 0), (5, 5, 1, 0) };
            var v = Versatz(gleich);
            Pruefe.Wahr(Abstand(gleich[0], v[0], gleich[1], v[1]) > 0.3f, "getrennt");
            var amRand = new List<(float, float, float, float)> { (0, 0, 0, 1), (Mindestabstand - 0.001f, 0, 0, 1) };
            var w = Versatz(amRand);
            Pruefe.Wahr(MathF.Abs(w[0].Dx) < 1e-3f, "am Mindestabstand fast kein Versatz (kein Ruck)");
        }),
    };
}
