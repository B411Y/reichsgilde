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
        ("Kettenabstand: ein Gehender weicht einem Stehenden ganz aus, der Stehende bleibt", () =>
        {
            var lage = new List<(float X, float Z, float Rx, float Rz, bool Fest, int Nummer)> { (0, 0, 0, 1, false, 3), (0.1f, 0.2f, 0, 0, true, 5) };
            var v = Versatz(lage, null);
            Pruefe.Gleich((0f, 0f), v[1]);
            Pruefe.Wahr(v[0].Dx < -0.1f, "der Gehende tritt zur Seite, weg vom Stehenden");
        }),
        ("Kettenabstand: zwei Stehende verschieben sich nicht", () =>
        {
            var lage = new List<(float X, float Z, float Rx, float Rz, bool Fest, int Nummer)> { (0, 0, 0, 0, true, 1), (0.1f, 0, 0, 0, true, 2) };
            var v = Versatz(lage, null);
            Pruefe.Gleich((0f, 0f), v[0]); Pruefe.Gleich((0f, 0f), v[1]);
        }),
        ("Kettenabstand: beim Kreuzen der Linie bleibt die gewählte Seite (kein Kippen)", () =>
        {
            var seiten = new Dictionary<(int, int), float>();
            // b liegt erst rechts von a, dann knapp links (quer < Seitenhalt): die Seite bleibt
            var v1 = Versatz(new List<(float, float, float, float, bool, int)> { (0, 0, 0, 1, false, 9), (0.1f, 0.1f, 0, 1, false, 12) }, seiten);
            var v2 = Versatz(new List<(float, float, float, float, bool, int)> { (0, 0, 0, 1, false, 9), (-0.05f, 0.1f, 0, 1, false, 12) }, seiten);
            Pruefe.Wahr(MathF.Sign(v1[0].Dx) == MathF.Sign(v2[0].Dx), "Seite von a bleibt");
            Pruefe.Wahr(MathF.Sign(v1[1].Dx) == MathF.Sign(v2[1].Dx), "Seite von b bleibt");
        }),
        ("Kettenabstand: der gezeigte Versatz folgt höchstens mit dem Folgetempo (kein Sprung)", () =>
        {
            var jetzt = (0f, 0f);
            var neu = Folgen(jetzt, (0.6f, 0f), 1f / 30);
            Pruefe.Ungefaehr(Folgetempo / 30, neu.Item1, 1e-6);
            Pruefe.Gleich((0.01f, 0f), Folgen(jetzt, (0.01f, 0f), 1f / 30));
        }),
    };
}
