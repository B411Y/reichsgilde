using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace Reichsgilde;

/// <summary>
/// Höfe hinter den Werkstätten (<c>game/daten/hoefe.json</c>, Bauplan „Hof der Schmiede“, 25.12.2026): je Beruf und Gebäudestufe das Haus, zu dem der Hof
/// gehört, seine Stücke mit Lage und Drehung, das Bodenbild, der Rauchpunkt und das Tor. Ohne Godot, damit die Tests die Datei gegen die Modelle prüfen
/// (<c>HofplanTests.cs</c>); aufgestellt wird in <c>Stadtansicht.Hoefe.cs</c>. Ein neuer Beruf oder eine neue Stufe ist nur ein weiterer Eintrag.
/// Lagen in Metern des Hausmodells (x quer, z zur Straße), Drehung in Grad um die Hochachse.
/// </summary>
public sealed class Hofplan
{
    /// <summary>Ein Stück: Knotenname im Modell (<c>k</c>), Lage, Drehung und, wenn es nicht aus der Datei des Hofes kommt, eine andere Datei (<c>m</c>).</summary>
    public sealed record Teil(string Stueck, float X, float Z, float Dreh, string? Datei);

    /// <summary>Das Bodenbild unter <c>assets/texturen/bodenflecke/</c>: Name ohne Endung, Mitte und Größe im Haus (Meter).</summary>
    public sealed record Bodenbild(string Bild, float X, float Z, float Breite, float Tiefe);

    /// <summary>Das Tor im Zaun (liest erst Schritt 3): Stück, Stufenstück, Lage und Sockelkante.</summary>
    public sealed record Torlage(string Stueck, string? Stufe, float X, float Z, float Kante);

    /// <summary>Ein Punkt im Haus (Meter).</summary>
    public readonly record struct Punkt(float X, float Y, float Z);

    /// <summary>Der Hof eines Berufs in einer Stufe. Gezeigt wird er nur, wenn das Haus <see cref="Haus"/> steht.</summary>
    public sealed record Hof(string Beruf, int Stufe, string Haus, string? Datei, IReadOnlyList<Teil> Teile, Bodenbild? Boden, Punkt? Rauch, Torlage? Tor)
    {
        /// <summary>Die Datei eines Stücks: seine eigene, sonst die des Hofes; null, wenn keine genannt ist.</summary>
        public string? DateiVon(Teil teil) => teil.Datei ?? Datei;
    }

    /// <summary>Alle Höfe in der Reihenfolge der Datei.</summary>
    public IReadOnlyList<Hof> Hoefe { get; }

    /// <summary>Warum nichts gelesen werden konnte (fehlt, leer, kaputt); null, wenn alles gelesen ist.</summary>
    public string? Fehler { get; }

    private Hofplan(IReadOnlyList<Hof> hoefe, string? fehler) => (Hoefe, Fehler) = (hoefe, fehler);

    /// <summary>Liest die Datei. Wirft nie: Fehlt sie (<paramref name="text"/> ist null) oder ist sie kaputt, ist der Plan leer und <see cref="Fehler"/> sagt, warum.</summary>
    public static Hofplan Lesen(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new Hofplan(Array.Empty<Hof>(), text is null ? "fehlt" : "ist leer");
        try
        {
            using var dok = JsonDocument.Parse(text);
            var hoefe = new List<Hof>();
            foreach (var beruf in dok.RootElement.GetProperty("hoefe").EnumerateObject())
                foreach (var stufe in beruf.Value.EnumerateObject())
                    hoefe.Add(HofVon(beruf.Name, int.Parse(stufe.Name, CultureInfo.InvariantCulture), stufe.Value));
            return new Hofplan(hoefe, null);
        }
        catch (Exception ex) // falscher Typ, fehlendes Pflichtfeld, kein JSON: alles heißt „kaputt“
        {
            return new Hofplan(Array.Empty<Hof>(), "ist kaputt (" + ex.Message + ")");
        }
    }

    /// <summary>Der Hof zu Beruf, Stufe und gezeigtem Haus; null, wenn es keinen gibt oder das Haus nicht passt (etwa mit <c>--schmiedalt=1</c>).</summary>
    public Hof? Fuer(string beruf, int stufe, string haus) => Hoefe.FirstOrDefault(h => h.Beruf == beruf && h.Stufe == stufe && h.Haus == haus);

    /// <summary>Alle Höfe eines Berufs (zum Vorladen).</summary>
    public IEnumerable<Hof> FuerBeruf(string beruf) => Hoefe.Where(h => h.Beruf == beruf);

    private static Hof HofVon(string beruf, int stufe, JsonElement e) => new(beruf, stufe,
        Text(e.GetProperty("haus")),
        e.TryGetProperty("datei", out var d) ? Text(d) : null,
        e.GetProperty("teile").EnumerateArray().Select(teil => new Teil(Text(teil.GetProperty("k")), Zahl(teil, "x"), Zahl(teil, "z"),
            teil.TryGetProperty("dreh", out var w) ? w.GetSingle() : 0f, teil.TryGetProperty("m", out var m) ? Text(m) : null)).ToList(),
        e.TryGetProperty("boden", out var b)
            ? new Bodenbild(Text(b.GetProperty("bild")), Zahl(b, "x"), Zahl(b, "z"), Zahl(b, "breite"), Zahl(b, "tiefe"))
            : null,
        e.TryGetProperty("rauch", out var r) ? new Punkt(r[0].GetSingle(), r[1].GetSingle(), r[2].GetSingle()) : null,
        e.TryGetProperty("tor", out var tor)
            ? new Torlage(Text(tor.GetProperty("k")), tor.TryGetProperty("stufe", out var s) ? Text(s) : null, Zahl(tor, "x"), Zahl(tor, "z"), Zahl(tor, "kante"))
            : null);

    private static string Text(JsonElement e) => e.GetString() ?? throw new FormatException("leerer Text");

    private static float Zahl(JsonElement e, string name) => e.GetProperty(name).GetSingle();
}
