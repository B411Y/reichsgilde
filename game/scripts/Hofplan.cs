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

    /// <summary>Das Tor im Zaun: Stück, Stufenstück, Lage und Sockelkante (dort beginnen die Stufen und der freie Streifen dahinter).</summary>
    public sealed record Torlage(string Stueck, string? Stufe, float X, float Z, float Kante);

    /// <summary>Tiefe einer Torstufe (Auftritt) in Metern.</summary>
    public const float Auftritt = 0.28f;
    /// <summary>So hoch ist eine Torstufe höchstens (Meter).</summary>
    public const float Steigung = 0.20f;
    /// <summary>Braucht es mehr Stufen, steht kein Tor.</summary>
    public const int Stufenmax = 6;
    /// <summary>Breite des freien Streifens hinter dem Tor (und der Abstand der drei Messpunkte quer).</summary>
    public const float Torbreite = 1.3f;

    /// <summary>
    /// Die Torstufen am Hang (Bauplan „Hof der Schmiede“, Abschnitt 5): die kleinste Zahl n, bei der Höhenunterschied ÷ (n + 1) höchstens 20 cm ist, mit
    /// der Höhe jeder Stufe (Höhenunterschied ÷ (n + 1); ohne Stufen 0); null, wenn es mehr als 6 wären. <paramref name="tiefer"/>(x, z): so viel tiefer als
    /// der Hof liegt der Boden an dieser Stelle des Hausmodells (Meter). Gemessen wird 15 cm hinter der letzten Stufe an drei Punkten quer, der tiefste zählt.
    /// </summary>
    public static (int Stufen, float Hoehe)? Torstufen(Torlage tor, Func<float, float, float> tiefer)
    {
        for (var n = 0; n <= Stufenmax; n++)
        {
            var z = tor.Kante - n * Auftritt - 0.15f;
            var abfall = MathF.Max(tiefer(tor.X - Torbreite / 2, z), MathF.Max(tiefer(tor.X, z), tiefer(tor.X + Torbreite / 2, z)));
            if (abfall <= Steigung * (n + 1) + 0.0005f) return (n, n == 0 ? 0f : abfall / (n + 1));
        }
        return null;
    }

    /// <summary>
    /// Der freie Streifen hinter dem Tor in Metern des Hausmodells: ab der Sockelkante <see cref="Torbreite"/> breit und 0,9 m tief, mit Stufen
    /// mindestens n × <see cref="Auftritt"/> + 0,6 m.
    /// </summary>
    public static (float XVon, float XBis, float ZVon, float ZBis) Torstreifen(Torlage tor, int stufen) =>
        (tor.X - Torbreite / 2, tor.X + Torbreite / 2, tor.Kante - MathF.Max(0.9f, stufen * Auftritt + 0.6f), tor.Kante);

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

    /// <summary>Feldnamen, die niemand liest (meist Tippfehler), mit Fundstelle: „Schmied 1, Stück: drehe“.</summary>
    public IReadOnlyList<string> Unbekannt { get; }

    private Hofplan(IReadOnlyList<Hof> hoefe, string? fehler, IReadOnlyList<string>? unbekannt = null) => (Hoefe, Fehler, Unbekannt) = (hoefe, fehler, unbekannt ?? Array.Empty<string>());

    /// <summary>Liest die Datei. Wirft nie: Fehlt sie (<paramref name="text"/> ist null) oder ist sie kaputt, ist der Plan leer und <see cref="Fehler"/> sagt, warum.</summary>
    public static Hofplan Lesen(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new Hofplan(Array.Empty<Hof>(), text is null ? "fehlt" : "ist leer");
        try
        {
            using var dok = JsonDocument.Parse(text);
            var hoefe = new List<Hof>();
            var unbekannt = new List<string>();
            Felder(unbekannt, "Datei", dok.RootElement, "_hinweis", "hoefe");
            foreach (var beruf in dok.RootElement.GetProperty("hoefe").EnumerateObject())
                foreach (var stufe in beruf.Value.EnumerateObject())
                    hoefe.Add(HofVon(beruf.Name, int.Parse(stufe.Name, CultureInfo.InvariantCulture), stufe.Value, unbekannt));
            return new Hofplan(hoefe, null, unbekannt);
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

    private static Hof HofVon(string beruf, int stufe, JsonElement e, List<string> unbekannt)
    {
        var wo = $"{beruf} {stufe}";
        Felder(unbekannt, wo, e, "haus", "datei", "teile", "boden", "rauch", "tor");
        var teile = e.GetProperty("teile").EnumerateArray().Select(teil =>
        {
            Felder(unbekannt, wo + ", Stück", teil, "k", "x", "z", "dreh", "m");
            return new Teil(Text(teil.GetProperty("k")), Zahl(teil, "x"), Zahl(teil, "z"),
                teil.TryGetProperty("dreh", out var w) ? w.GetSingle() : 0f, teil.TryGetProperty("m", out var m) ? Text(m) : null);
        }).ToList();
        Bodenbild? boden = null;
        if (e.TryGetProperty("boden", out var b))
        {
            Felder(unbekannt, wo + ", boden", b, "bild", "x", "z", "breite", "tiefe");
            boden = new Bodenbild(Text(b.GetProperty("bild")), Zahl(b, "x"), Zahl(b, "z"), Zahl(b, "breite"), Zahl(b, "tiefe"));
        }
        Torlage? torlage = null;
        if (e.TryGetProperty("tor", out var tor))
        {
            Felder(unbekannt, wo + ", tor", tor, "k", "stufe", "x", "z", "kante");
            torlage = new Torlage(Text(tor.GetProperty("k")), tor.TryGetProperty("stufe", out var s) ? Text(s) : null, Zahl(tor, "x"), Zahl(tor, "z"), Zahl(tor, "kante"));
        }
        return new Hof(beruf, stufe, Text(e.GetProperty("haus")), e.TryGetProperty("datei", out var d) ? Text(d) : null, teile, boden,
            e.TryGetProperty("rauch", out var r) ? new Punkt(r[0].GetSingle(), r[1].GetSingle(), r[2].GetSingle()) : null, torlage);
    }

    /// <summary>Jeder Name in <paramref name="e"/>, den der Leser nicht kennt, kommt in <paramref name="unbekannt"/>.</summary>
    private static void Felder(List<string> unbekannt, string wo, JsonElement e, params string[] bekannt) =>
        unbekannt.AddRange(e.EnumerateObject().Select(f => f.Name).Except(bekannt).Select(name => $"{wo}: {name}"));

    private static string Text(JsonElement e) => e.GetString() ?? throw new FormatException("leerer Text");

    private static float Zahl(JsonElement e, string name) => e.GetProperty(name).GetSingle();
}
