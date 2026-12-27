using System.IO;
using System.Text.Json;
using Reichsgilde.Core;

namespace Reichsgilde;

/// <summary>
/// Welche Personen in Räumen schon den Stufe-20-Körper tragen (N2-12, Weg 2). Reine Entscheidung ohne Godot, geprüft in RaumfigurTests.
/// Alle anderen Plätze behalten bis zu ihrem eigenen Teil die bisherige Figur.
/// </summary>
public static class RaumfigurWahl
{
    /// <summary>Kennung des Körpers (figuren/koerper, figuren/bewegungen, daten/raumsitz_…) oder null für die bisherige Figur.</summary>
    /// <param name="wohnstube">Der Aufruf kommt aus der Wohnstube, alt oder neu gebaut. Bewusst nicht aus der Rolle oder dem gezeigten Raum abgeleitet.</param>
    public static string? Koerper(bool wohnstube, Volk volk, bool frau, bool kind, string? bewegung) =>
        wohnstube && volk == Volk.Mensch && !kind && bewegung is ("Sitzen" or "Stehen") ? (frau ? "m_w1" : "m_m1") : null;
}

/// <summary>Sitzhaltung eines Körpers (game/daten/raumsitz_&lt;id&gt;.json, Werkzeuge tools/modelle/raumbewegungen.py und raumhaltung_frau.py), Meter im Modellraum.</summary>
public sealed record Raumsitz
{
    public required string Koerper { get; init; }
    /// <summary>Unterseite des Gesäßes über den Sohlen.</summary>
    public required float Gesaess { get; init; }
    /// <summary>Mitte der Hüftgelenke (x, z). Sie kommt über den Sitzpunkt des Platzes.</summary>
    public required float[] Huefte { get; init; }
    /// <summary>Abstand der Wadenrückseite vor der Hüfte, für tiefe Sitze.</summary>
    public required float Schienbein { get; init; }
    /// <summary>Drehung der vier Rockreihen um X (Radiant), vom Bund zum Saum.</summary>
    public required float[] Neigung { get; init; }
    /// <summary>Lage der acht Rockbahnen mit je vier Reihen.</summary>
    public required float[][] Saum { get; init; }
    /// <summary>Drehung je Saumpunkt (Quaternion x, y, z, w) für den langen Rock der Frau. Fehlt sie, gilt <see cref="Neigung"/> für die ganze Reihe.</summary>
    public float[][]? Drehung { get; init; }

    public static Raumsitz Lesen(string json)
    {
        var s = JsonSerializer.Deserialize<Raumsitz>(json) ?? throw new InvalidDataException("Raumsitz ist leer");
        if (s.Huefte is not { Length: 2 } || s.Neigung is not { Length: 4 } || s.Saum is not { Length: 32 } || System.Array.Exists(s.Saum, p => p is not { Length: 3 })
            || s.Drehung is { } d && (d.Length != 32 || System.Array.Exists(d, q => q is not { Length: 4 })))
            throw new InvalidDataException($"Raumsitz {s.Koerper} ist unvollständig");
        return s;
    }

    /// <summary>Wie <see cref="Lesen"/>, aber eine defekte Datei gibt null und den Grund in <paramref name="fehler"/>, damit nur dieser Platz leer bleibt.</summary>
    public static Raumsitz? LesenOderNull(string json, out string fehler)
    {
        fehler = "";
        try { return Lesen(json); }
        catch (System.Exception e) when (e is JsonException or InvalidDataException) { fehler = e.Message; return null; }
    }

    /// <summary>So weit rückt die Figur vor, damit die Wade 1 cm vor der Sitzkante bleibt.</summary>
    public float Vorruecken(float vorderkante) => System.MathF.Max(0, vorderkante + 0.01f - Schienbein);
}
