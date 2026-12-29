using System;
using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>
/// Dreieckswimpel zum Festmarkt: die reine Rechnung ohne Godot (vom Test mitübersetzt: <c>FestwimpelTests</c>; gezeichnet in Stadtansicht.Festmarkt.cs)
/// und die kleine Datei der Orte. Alle Orte in Metern des Marktplatzes (Mitte im Ursprung, x nach Osten, z nach Süden, y ab Pflaster).
/// <para><b>Durchfahrt</b>: Nicht nur an den bekannten Karrenwegen, sondern an jeder Stelle jeder Schnur bleibt die tiefste Wimpelspitze mindestens
/// <see cref="Frei"/> über dem Boden. Damit ist die ganze Fahrbreite erfasst; der Wind schlägt die Wimpel nur waagerecht aus (wimpel.gdshader).</para>
/// </summary>
public static class Festwimpel
{
    /// <summary>
    /// Höchste Stelle am Großen Pferdekarren (Meter, 26.12.2026 im Spiel gemessen, alle Völker als Kutscher, 24 Aussehen, 16 Takte von „SitzenBock“):
    /// Elbenmann mit Haar 2,81; Oger 2,65; Karren 2,74, Ladung 1,77, Pferde 2,04 (alle Clips).
    /// </summary>
    public const float WagenHoehe = 2.81f;
    /// <summary>So hoch hängt die tiefste Wimpelspitze mindestens (verlangt: Wagen + 0,40 m, nie unter 3,6 m): 0,79 m über dem höchsten Wagen.</summary>
    public const float Frei = 3.6f;
    /// <summary>Reserve beim Rechnen.</summary>
    public const float Reserve = 0.12f;
    public const float Kuerzester = 0.55f, Laengster = 0.65f;
    public const float Stangenhoehe = 5.2f;
    public const float Stangenradius = 0.07f;
    /// <summary>So viele Stücke hat eine gezeichnete Schnur.</summary>
    public const int Schnurstuecke = 20;
    public const float Schnurradius = 0.022f;
    /// <summary>So weit vor der Wand endet die Schnur; den Rest hält ein Haken.</summary>
    public const float Hakenlaenge = 0.06f;

    /// <summary>Stangen hinter den Ständen des Alten Markts (x, z).</summary>
    public static readonly (float X, float Z)[] Stangen =
        { (-7.29f, -9.98f), (1.9f, -9.9f), (9.98f, -7.29f), (10.29f, 0.34f), (2.7f, 9.65f), (-2.7f, 9.65f), (-10.29f, 0.34f) };

    /// <summary>Schnüre von Stange zu Stange: fünf zwischen den Ständen, zwei quer am Brunnen vorbei.</summary>
    public static readonly (int Von, int Nach)[] Schnuere = { (0, 1), (2, 3), (3, 4), (4, 5), (6, 0), (2, 6), (3, 5) };

    /// <summary>
    /// Schnüre von einer Stange an ein Haus: Stange, Punkt auf der Wand und wie viele Meter vor der Wand ohne Wimpel bleiben (Vorsprünge, Ausschlag im Wind).
    /// Steht dort keine Wand mehr, fällt die Schnur weg.
    /// </summary>
    public static readonly (int Von, float X, float Y, float Z, float WandFrei)[] Hausschnuere =
    {
        (1, 4.01f, 5.14f, -14.25f, Randfrei),    // Häuser an der Rheingasse
        (0, -7.96f, 5.13f, -16.2f, Randfrei),
        (5, -5.26f, 5.12f, 18.79f, Randfrei),    // Rathaus
        (6, -17.25f, 5.12f, -6.17f, 0.95f),      // Häuser an der Engelspforte
        (4, -4.9f, 5.45f, 23.17f, 1.5f),         // Rathaus
    };

    /// <summary>So weit (Meter) hängt an den Enden einer Schnur kein Wimpel.</summary>
    public const float Randfrei = 0.55f;

    /// <summary>Ein Wimpel: Mitte entlang der Schnur (Meter), Breite, Hängelänge, Versatz der Spitze, Tuchfarbe (Nummer) und Phase im Wind.</summary>
    public readonly record struct Wimpel(float Mitte, float Breite, float Tiefe, float Spitze, int Farbe, float Phase);

    /// <summary>Höhe der Schnur bei <paramref name="t"/> (0 bis 1) mit Durchhang <paramref name="durch"/> in der Mitte.</summary>
    public static float Hoehe(float a, float b, float durch, float t) => a + (b - a) * t - 4f * durch * t * (1f - t);

    /// <summary>
    /// Durchhang einer Schnur der waagerechten Länge <paramref name="laenge"/> zwischen den Höhen <paramref name="a"/> und <paramref name="b"/>: etwa 5 % der
    /// Länge, so weit verkleinert, dass überall über dem Boden (<paramref name="boden"/> bei t) die Durchfahrt frei bleibt. Null, wenn das nicht geht.
    /// </summary>
    public static float? Durchhang(float a, float b, float laenge, Func<float, float> boden)
    {
        var durch = MathF.Min(0.055f * laenge, 0.75f);
        while (true)
        {
            var frei = true;
            for (var i = 0; i <= 40 && frei; i++)
                frei = Hoehe(a, b, durch, i / 40f) - Laengster - boden(i / 40f) >= Frei + Reserve;
            if (frei) return durch;
            if (durch <= 0.02f) return null;
            durch = MathF.Max(0.02f, durch - 0.03f);
        }
    }

    /// <summary>Die Wimpel einer Schnur der Länge <paramref name="laenge"/>; dieselbe Nummer ergibt dieselbe Reihe.</summary>
    public static List<Wimpel> Aufreihen(float laenge, int schnur, int farben, float endeFrei = Randfrei)
    {
        var zufall = new Random(1400 + schnur);
        float Zwischen(float von, float bis) => von + (bis - von) * (float)zufall.NextDouble();
        var reihe = new List<Wimpel>();
        var x = Randfrei;
        var nummer = schnur;
        while (x < laenge - endeFrei)
        {
            var breite = Zwischen(0.40f, 0.48f);
            var farbe = (nummer++ + (zufall.NextDouble() < 0.25 ? 1 : 0)) % farben;
            reihe.Add(new Wimpel(x + breite / 2, breite, Zwischen(Kuerzester, Laengster), Zwischen(-0.07f, 0.07f), farbe, (float)zufall.NextDouble()));
            x += breite + Zwischen(0.07f, 0.14f);
        }
        return reihe;
    }
}
