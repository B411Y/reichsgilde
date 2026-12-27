using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Reichsgilde;

/// <summary>Die Stellungen der Raumlaterne (<c>innen/props/laterne.glb</c>): am Haken, auf dem Fuß mit zurückgeklapptem Bügel oder am Bügel in der Hand.</summary>
internal enum Laternenstellung { Haengt, Steht, Getragen }

/// <summary>
/// Welche Glutflächen eines Raummodells Scheiben einer Laterne sind und welche zu derselben Laterne gehören (ohne Godot, Test: RaumlaternenTests.cs).
/// Das Bild dazu macht Stadtansicht.Feuer.cs.
/// </summary>
internal static class Raumlaternen
{
    /// <summary>
    /// So weit dürfen die Mitten zweier Scheiben derselben Laterne auseinanderliegen. Gegenüberliegende Scheiben haben 0,17 m Abstand
    /// (Schmied Stufe 2: 0,156 m), die nächste Scheibe einer anderen Laterne ist über 1,4 m entfernt.
    /// </summary>
    public const float Umkreis = 0.2f;

    /// <summary>Eine Scheibe: senkrecht, 0,14–0,18 m breit und 0,2–0,26 m hoch (vier davon bilden einen Körper ohne Deckel und Boden).</summary>
    public static bool IstScheibe(float breiteX, float hoehe, float breiteZ) =>
        System.Math.Min(breiteX, breiteZ) < 0.01f && System.Math.Max(breiteX, breiteZ) is >= 0.14f and <= 0.18f && hoehe is >= 0.2f and <= 0.26f;

    /// <summary>Gehören zwei Scheiben mit diesem Abstand ihrer Mitten zur selben Laterne?</summary>
    public static bool Zusammen(float dx, float dy, float dz) => System.Math.Abs(dy) < 0.02f && dx * dx + dz * dz < Umkreis * Umkreis;

    /// <summary>Das Modell der Laterne (Ordner <c>modelle/</c>, gebaut von <c>tools/modelle/laterne/</c>).</summary>
    public const string Modell = "innen/props/laterne";

    /// <summary>Höhe des Hängepunkts über der Standfläche im Modell: Hier geht der Haken in die Stange über (Knoten <c>Haengepunkt</c>).</summary>
    public const float Haengepunkt = 0.3705f;

    /// <summary>So weit liegt der Boden unter der Unterkante der alten Scheiben, wo eine alte Laterne stand (Bord der Wachstube).</summary>
    public const float Standtiefe = 0.02f;

    /// <summary>Ende des eisernen Stummels auf dem Dach einer alten Laterne ohne Stange, über der Unterkante der Scheiben.</summary>
    public const float Stummel = 0.33f;

    /// <summary>
    /// Stellung und Höhe der Standfläche der neuen Laterne: mit Stange hängt sie an deren Ende, ohne Stange reicht der Haken bis zum alten Stummel;
    /// auf einem Möbel (<paramref name="aufMoebel"/>) steht sie. <paramref name="unten"/>: Unterkante der alten Scheiben.
    /// </summary>
    public static (Laternenstellung Stellung, float Hoehe) Aufstellen(float? stange, float unten, bool aufMoebel) =>
        stange is { } ende ? (Laternenstellung.Haengt, ende - Haengepunkt)
        : aufMoebel ? (Laternenstellung.Steht, unten - Standtiefe)
        : (Laternenstellung.Haengt, unten + Stummel - 0.01f - Haengepunkt); // der Haken steckt noch 1,5 cm über dem Hängepunkt

    /// <summary>Drehung um die Querachse (Grad) von Bügel und Ring und ob der Haken zu sehen ist. Der zurückgeklappte Bügel liegt knapp über der Dachkante, der Ring hängt senkrecht.</summary>
    public static (float Buegel, float Ring, bool Haken) Winkel(Laternenstellung stellung) => stellung switch
    {
        Laternenstellung.Steht => (-84f, -96f, false),
        Laternenstellung.Getragen => (0f, -160f, false),
        _ => (0f, 0f, true),
    };

    /// <summary>
    /// Nimmt den eisernen Rahmen der alten Laternen aus einer Fläche: Boden, vier Pfosten, Dach und, wo es keine Stange gibt, den Stummel darauf. Die Stange zur Decke, Wandarme und was sonst
    /// daneben hängt (Schlüssel der Wachstube) bleiben. <paramref name="laternen"/>: Mitte der vier Scheiben auf ihrer Unterkante.
    /// Zurück kommen die übrigen Dreiecke und je Laterne die Unterkante ihrer Stange (null: Sie steht oder hängt ohne Stange).
    /// </summary>
    public static (List<int> Uebrig, float?[] Stange) RahmenEntfernen(IReadOnlyList<Vector3> ecken, IReadOnlyList<int> dreiecke, IReadOnlyList<Vector3> laternen)
    {
        var weg = new HashSet<int>();
        var stange = new float?[laternen.Count];
        for (var l = 0; l < laternen.Count; l++)
        {
            var mitte = laternen[l];
            // nur Dreiecke, die ganz in den Umriss der alten Laterne passen, nach Teilen (gemeinsame Ecken auf 1 mm)
            var drin = new List<int>();
            for (var d = 0; d + 2 < dreiecke.Count; d += 3)
            {
                bool nah = true, imLot = true;
                float unten = float.MaxValue, oben = float.MinValue;
                for (var k = 0; k < 3; k++)
                {
                    var p = ecken[dreiecke[d + k]] - mitte;
                    nah &= System.Math.Abs(p.X) < 0.125f && System.Math.Abs(p.Z) < 0.125f && p.Y is > -0.04f and < 0.335f;
                    imLot &= System.Math.Abs(p.X) < 0.02f && System.Math.Abs(p.Z) < 0.02f;
                    (unten, oben) = (System.Math.Min(unten, p.Y), System.Math.Max(oben, p.Y));
                }
                if (nah) drin.Add(d);
                else if (imLot && unten is > 0.28f and < 0.335f && oben > 0.35f) stange[l] = mitte.Y + unten;
            }
            var stelle = new Dictionary<(int, int, int), int>();
            var wurzel = new List<int>();
            int Finden(int i) { while (wurzel[i] != i) i = wurzel[i] = wurzel[wurzel[i]]; return i; }
            int Ecke(int nummer)
            {
                var p = ecken[nummer];
                var ort = ((int)System.MathF.Round(p.X * 1000), (int)System.MathF.Round(p.Y * 1000), (int)System.MathF.Round(p.Z * 1000));
                if (stelle.TryGetValue(ort, out var schon)) return schon;
                wurzel.Add(wurzel.Count);
                return stelle[ort] = wurzel.Count - 1;
            }
            foreach (var d in drin)
            {
                var a = Finden(Ecke(dreiecke[d]));
                wurzel[Finden(Ecke(dreiecke[d + 1]))] = a;
                wurzel[Finden(Ecke(dreiecke[d + 2]))] = Finden(a);
            }
            foreach (var teil in drin.GroupBy(d => Finden(Ecke(dreiecke[d]))))
            {
                var punkte = teil.SelectMany(d => new[] { ecken[dreiecke[d]], ecken[dreiecke[d + 1]], ecken[dreiecke[d + 2]] }).ToList();
                var (min, max) = (punkte.Aggregate(Vector3.Min) - mitte, punkte.Aggregate(Vector3.Max) - mitte);
                var g = max - min;
                var platte = System.Math.Min(g.X, g.Z) > 0.16f;                                   // Boden, Deckplatte, Dach
                var pfosten = g.Y > 0.2f && System.Math.Max(g.X, g.Z) < 0.03f;
                var stummel = stange[l] is null && System.Math.Max(System.Math.Max(max.X, -min.X), System.Math.Max(max.Z, -min.Z)) < 0.02f;
                if (platte || pfosten || stummel) weg.UnionWith(teil);
            }
        }
        var rest = new List<int>(dreiecke.Count);
        for (var d = 0; d + 2 < dreiecke.Count; d += 3)
            if (!weg.Contains(d)) { rest.Add(dreiecke[d]); rest.Add(dreiecke[d + 1]); rest.Add(dreiecke[d + 2]); }
        return (rest, stange);
    }
}
