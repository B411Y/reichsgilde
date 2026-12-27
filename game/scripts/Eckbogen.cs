using System;
using System.Collections.Generic;
using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Der Bogen eines Pferdewagens um eine Straßenecke gleich neben einem festen Stück der <see cref="Buchungsfahrt"/> (Filzengraben in den Kartäuserwall, 27.12.2026). Zwischen dem festen
/// Stück und der Ecke liegen dort nur gut 5 m, der gewohnte Bogen (<see cref="Wegbogen.Ausholen"/>, 9 m) passt nicht, und der Zugpunkt bog um die Straßenspur fast auf der Stelle ab: Das
/// Tier lief bis 27 Grad neben dem Weg. Jetzt holt er wie ein Fuhrmann aus: Er zieht auf der engen Straße vorher zur Außenseite, fährt einen Bogen von 7 m und kommt danach in seine Spur
/// zurück. Dafür gibt das feste Stück seine letzten geraden Meter her; Gegenverkehr ist dort nach den Buchungen nie zugleich.
/// </summary>
internal static class Eckbogen
{
    /// <summary>Halbmesser des Zugpunkts, der größte zuerst (Meter): Mit 7 m bleibt das Tier des großen Wagens unter 8 Grad neben dem Weg.</summary>
    static readonly float[] Halbmesser = [7f, 6.5f, 6f];
    /// <summary>So weit (Meter) neben der Straßenmitte, zur Außenseite der Ecke hin, fährt er auf der festen und auf der freien Seite wenigstens.</summary>
    const float AussenFest = 0.2f, AussenFrei = 0.4f;
    /// <summary>Auf so vielen Metern wechselt er auf der festen und auf der freien Seite zwischen Spur und Außenseite.</summary>
    const float WechselFest = 6f, WechselFrei = 8f;
    /// <summary>Für jeden Meter zur Seite braucht er wenigstens so viele Meter Weg.</summary>
    const float WechselJeMeter = 3.5f;
    /// <summary>Abstand (Meter) der Punkte.</summary>
    const float Schritt = 0.25f;

    /// <summary>
    /// Ersetzt die Punkte <c>Von</c> bis <c>Bis</c> (beide eingeschlossen) durch den Bogen. Alles zählt vom festen Stück aus, auf der Fahrt dorthin also rückwärts.
    /// Null: Neben dem festen Stück ist keine Ecke, der gewohnte Bogen passt, oder es fehlt der Platz.
    /// </summary>
    /// <param name="orte">Der Weg des Zugpunkts.</param>
    /// <param name="fest">Gehört der Punkt zu einem festen Stück?</param>
    /// <param name="naht">Der letzte feste Punkt vor der Ecke.</param>
    /// <param name="ende">Der letzte Punkt des freien Stücks.</param>
    /// <param name="mitte">Die Straßenmitte des freien Stücks, ab dem festen Punkt.</param>
    /// <param name="gewohnt">Halbmesser des gewohnten Bogens.</param>
    internal static (int Von, int Bis, List<Vector2> Orte)? Rechnen(Vector2[] orte, bool[] fest, int naht, int ende, Vector2[] mitte, float gewohnt)
    {
        if (naht < 4 || mitte.Length < 3) return null;
        var ta = Vector2.Normalize(orte[naht] - orte[naht - 4]);
        if (float.IsNaN(ta.X) || Ecke(mitte, ta) is not { } ecke) return null;
        var (e, tb) = ecke;
        var tangens = MathF.Tan(MathF.Acos(Math.Clamp(Vector2.Dot(ta, tb), -1f, 1f)) / 2);
        if (Vector2.Dot(e - mitte[0], ta) >= gewohnt * tangens) return null; // der gewohnte Bogen passt
        var drehung = Vector2.Dot(Rechts(ta), tb) > 0 ? 1f : -1f;
        var (aussenA, aussenB) = (Rechts(ta) * -drehung, Rechts(tb) * -drehung);

        // Die gerade Strecke des festen Stücks bis zur Naht
        var erster = naht;
        while (erster > 0 && fest[erster - 1] && Vector2.Dot(orte[erster] - orte[erster - 1], ta) > 0 && MathF.Abs(Vector2.Dot(orte[erster - 1] - orte[naht], aussenA)) < 0.05f) erster--;
        var spurFest = Vector2.Dot(orte[naht] - mitte[0], aussenA);
        var linieFest = Math.Max(spurFest, AussenFest);

        foreach (var r in Halbmesser)
        {
            var t = r * tangens;
            // Die Spur auf der freien Seite: hinter dem Bogen, solange der Weg ungefähr geradeaus geht
            var linieFrei = AussenFrei;
            for (var versuch = 0; versuch < 2; versuch++)
            {
                var spitze = Schnitt(mitte[0] + aussenA * linieFest, ta, e + aussenB * linieFrei, tb);
                float Voraus(int i) => Vector2.Dot(orte[i] - spitze, tb) - t;
                var j = naht + 1;
                while (j <= ende && Voraus(j) < 0) j++;
                if (j > ende) break;
                var letzter = j;
                while (letzter < ende && Voraus(letzter) < WechselFrei && Vector2.Dot(orte[letzter + 1] - orte[letzter], tb) > 0.87f * Vector2.Distance(orte[letzter + 1], orte[letzter])) letzter++;
                var spurFrei = Vector2.Dot(orte[letzter] - e, aussenB);
                if (versuch == 0 && spurFrei > linieFrei) { linieFrei = spurFrei; continue; } // seine Spur liegt schon außen

                var anfang = spitze - ta * t;
                var (platzFest, platzFrei) = (Vector2.Dot(anfang - orte[erster], ta), Voraus(letzter));
                if (platzFest < Math.Max(Schritt, (linieFest - spurFest) * WechselJeMeter) || platzFrei < Math.Max(Schritt, (linieFrei - spurFrei) * WechselJeMeter)) break;
                var (vor, nach) = (Math.Min(platzFest, WechselFest), Math.Min(platzFrei, WechselFrei));

                var von = erster;
                while (von < naht && Vector2.Dot(orte[von + 1] - anfang, ta) <= -vor) von++;
                var bis = letzter;
                while (bis > j && Voraus(bis - 1) >= nach) bis--;
                var neu = new List<Vector2> { orte[von] };
                for (var s = Schritt; s < vor; s += Schritt) neu.Add(anfang + ta * (s - vor) + aussenA * ((spurFest - linieFest) * (1 - Glatt(s / vor))));
                var m = anfang - aussenA * r;
                var winkel = 2 * MathF.Atan(tangens);
                var stuecke = (int)MathF.Ceiling(r * winkel / Schritt);
                for (var i = 0; i <= stuecke; i++)
                {
                    var w = winkel * i / stuecke;
                    neu.Add(m + aussenA * (r * MathF.Cos(w)) + ta * (r * MathF.Sin(w)));
                }
                var k = j - 1;
                for (var s = Schritt; s < nach; s += Schritt)
                {
                    while (k + 1 < bis && Voraus(k + 1) < s) k++;
                    var (a, b) = (Voraus(k), Voraus(k + 1));
                    var spur = Vector2.Lerp(orte[k], orte[k + 1], b - a > 1e-5f ? Math.Clamp((s - a) / (b - a), 0f, 1f) : 1f);
                    neu.Add(Vector2.Lerp(spitze + tb * (t + s), spur, Glatt(s / nach)));
                }
                neu.Add(orte[bis]);
                return (von, bis, neu);
            }
        }
        return null;
    }

    /// <summary>Die erste Ecke (45 bis 120 Grad) der Straßenmitte und die Richtung dahinter.</summary>
    private static (Vector2 Ort, Vector2 Richtung)? Ecke(Vector2[] mitte, Vector2 ta)
    {
        for (var i = 1; i + 1 < mitte.Length; i++)
        {
            if (Hinter(mitte, i, 1f) is not { } nah || Hinter(mitte, i, 8f) is not { } weit) return null;
            var (a, b) = (Vector2.Dot(ta, nah), Vector2.Dot(ta, weit));
            if (a < 0.7071f && b is < 0.7071f and > -0.5f) return (mitte[i], weit);
        }
        return null;
    }

    private static Vector2? Hinter(Vector2[] linie, int i, float meter)
    {
        var p = linie[i];
        for (var k = i + 1; k < linie.Length; k++)
        {
            var l = Vector2.Distance(linie[k - 1], linie[k]);
            if (l > 1e-4f) p = Vector2.Lerp(linie[k - 1], linie[k], Math.Min(1f, meter / l));
            if ((meter -= l) <= 0) break;
        }
        return Vector2.Distance(p, linie[i]) > 0.5f ? Vector2.Normalize(p - linie[i]) : null;
    }

    private static Vector2 Schnitt(Vector2 a, Vector2 ta, Vector2 b, Vector2 tb)
    {
        var nenner = ta.X * tb.Y - ta.Y * tb.X;
        return a + ta * (((b.X - a.X) * tb.Y - (b.Y - a.Y) * tb.X) / nenner);
    }

    private static Vector2 Rechts(Vector2 kurs) => new(-kurs.Y, kurs.X);
    private static float Glatt(float t) => t * t * (3 - 2 * t);
}
