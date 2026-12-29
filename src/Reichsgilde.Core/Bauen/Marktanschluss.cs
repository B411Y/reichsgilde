using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Die Kartenfelder des Marktplatzes mit Ringfahrbahn (Baustein „markt_ring“, HM-1 vom 25.12.2026)
//
//  Alle Punkte und Blickrichtungen eines Anschlusses stehen in Weltkoordinaten der Karte, nur der Stellplatz der Vorlage (Katalog) steht in
//  Metern vor der Platzkante und rechts der Straßenachse, in Fahrtrichtung zum Platz gesehen. Blick: 0 = Norden, 90 = Osten.
//  Was daraus wird (Bahnen, Längen, Prüfung), rechnet Marktring.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Eine Straße, die an einem Marktplatz mit Ringfahrbahn endet: ihre Achse, wo sie auf den Ring führt und wo die Handkarren halten.</summary>
public sealed class Marktanschluss
{
    /// <summary>Seite der Vorlage (vor dem Drehen): „nord“, „ost“, „sued“ oder „west“.</summary>
    public string Seite { get; init; } = "";

    /// <summary>Name der Straße (<see cref="Kartenweg.Name"/>).</summary>
    public string Weg { get; init; } = "";

    /// <summary>Straßenmitte an der Platzkante, hinein und hinaus (die Koordinate quer zur Straße).</summary>
    public double[] Achse { get; init; } = { 0, 0 };

    /// <summary>Wo die Bahn hinein den Ring erreicht, ab der Marktmitte.</summary>
    public double[] Einfahrt { get; init; } = { 0, 0 };

    /// <summary>Wo die Bahn hinaus den Ring verlässt, ab der Marktmitte.</summary>
    public double[] Ausfahrt { get; init; } = { 0, 0 };

    /// <summary>Wo die Fahrspur in der engen Straße die Achse wechselt.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Marktschwenks? Schwenk { get; init; }

    /// <summary>Äußeres Ende der engen Straße (Koordinate längs der Straße). Fehlt es, gelten die letzten 16 m vor der Platzkante.</summary>
    [JsonPropertyName("enge_strasse_bis"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EngeStrasseBis { get; init; }

    /// <summary>Vieleck, das frei bleibt (kein Bauland).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<double[]>? Freihalten { get; init; }

    /// <summary>Wo die Handkarren dieser Straße halten. Fehlt er, gilt der Stellplatz der Vorlage.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Marktstellplatz? Stellplatz { get; init; }
}

/// <summary>Die Wechsel der Achse eines Anschlusses, je Richtung in Fahrtrichtung geordnet.</summary>
public sealed class Marktschwenks
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Marktschwenk>? Hinein { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Marktschwenk>? Hinaus { get; init; }
}

/// <summary>Ein Wechsel der Achse aus zwei Bögen: beginnt bei <see cref="Ab"/> oder ist bei <see cref="Fertig"/> zu Ende (Koordinate längs der Straße).</summary>
public sealed class Marktschwenk
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Ab { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Fertig { get; init; }

    /// <summary>Die neue Achse (Koordinate quer zur Straße).</summary>
    public double Auf { get; init; }

    public double Radius { get; init; }
}

/// <summary>Der eine Stellplatz der Handkarren an einem Anschluss samt den Bahnen dorthin und zurück.</summary>
public sealed class Marktstellplatz
{
    /// <summary>Mitte der Radachse des stehenden Karrens.</summary>
    public double[] Punkt { get; init; } = { 0, 0 };

    public double Blick { get; init; }

    /// <summary>So viele Meter vor der Platzkante beginnt der Bereich, in dem rangiert wird.</summary>
    public double Rangierbereich { get; init; }

    /// <summary>Vieleck, nur wo das Pflaster fehlt.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<double[]>? Bucht { get; init; }

    public Marktbahn Hinein { get; init; } = new();
    public Marktbahn Hinaus { get; init; } = new();

    /// <summary>Bahnen aus einer Seitenstraße der engen Straße, an Stelle von <see cref="Hinein"/> und <see cref="Hinaus"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Markteinmuendung? Einmuendung { get; init; }

    /// <summary>Bahnen von Höfen direkt an der engen Straße.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Markthof>? Hoefe { get; init; }
}

/// <summary>
/// Der Stellplatz der Vorlage: Meter vor der Platzkante und rechts der Straßenachse, Blick gegen die Fahrtrichtung zum Platz (im Uhrzeigersinn).
/// <see cref="Marktbahn.Ab"/> und <see cref="Marktbahn.Bis"/> sind ebenso [vor der Kante, rechts der Achse].
/// </summary>
public sealed class Vorlagenstellplatz
{
    [JsonPropertyName("vor_der_kante")]
    public double VorDerKante { get; init; }

    [JsonPropertyName("rechts_der_achse")]
    public double RechtsDerAchse { get; init; }

    public double Blick { get; init; }
    public double Rangierbereich { get; init; }
    public Marktbahn Hinein { get; init; } = new();
    public Marktbahn Hinaus { get; init; } = new();
}

/// <summary>Bahn der Radachse aus Stücken gleichmäßig wachsender Krümmung: hinein ab <see cref="Ab"/>, hinaus bis <see cref="Bis"/>.</summary>
public sealed class Marktbahn
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double[]? Ab { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double[]? Bis { get; init; }

    /// <summary>Blick am Anfang (hinein) bzw. am Ende (hinaus).</summary>
    public double Blick { get; init; }

    public List<Bahnstueck> Stuecke { get; init; } = new();
}

/// <summary>Die Seitenstraße einer engen Straße, aus der Handkarren kommen.</summary>
public sealed class Markteinmuendung
{
    public string Weg { get; init; } = "";

    /// <summary>Rand der engen Straße zur Seitenstraße, wenn die enge Straße längs z läuft.</summary>
    [JsonPropertyName("kante_x"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? KanteX { get; init; }

    /// <summary>Dasselbe, wenn die enge Straße längs x läuft (gedrehter Platz).</summary>
    [JsonPropertyName("kante_z"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? KanteZ { get; init; }

    /// <summary>
    /// Pferdewagen biegen hier eckig ab. Ihre Bahn ist erst so viele Meter vor der Platzkante fest: [hinein, hinaus]; davor zeichnet das Bild die Ecke auf der
    /// Straßenmitte. Fehlt es: ab der Seitenstraße.
    /// </summary>
    [JsonPropertyName("pferdewagen_fest"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double[]? PferdewagenFest { get; init; }

    public Marktbahn Hinein { get; init; } = new();
    public Marktbahn Hinaus { get; init; } = new();
}

/// <summary>Die Bahnen der Handkarren von einem Hofpunkt an der engen Straße zum Stellplatz und zurück.</summary>
public sealed class Markthof
{
    public double[] Hof { get; init; } = { 0, 0 };
    public Marktbahn Hinein { get; init; } = new();
    public Marktbahn Hinaus { get; init; } = new();
}

/// <summary>
/// Ein Stück einer Bahn: vor oder zurück, Länge der Radachse, Krümmung am Anfang und am Ende (1/Meter, + = Bogenmitte rechts vom Karren),
/// dazwischen gleichmäßig. In der Karte ["vor", 1.0, 0.0, -0.30303].
/// </summary>
[JsonConverter(typeof(BahnstueckKonverter))]
public sealed record Bahnstueck(bool Rueckwaerts, double Laenge, double KruemmungVon, double KruemmungBis);

/// <summary>Liest und schreibt ein <see cref="Bahnstueck"/> als Liste aus vier Werten.</summary>
internal sealed class BahnstueckKonverter : JsonConverter<Bahnstueck>
{
    public override Bahnstueck Read(ref Utf8JsonReader r, Type typ, JsonSerializerOptions optionen)
    {
        if (r.TokenType != JsonTokenType.StartArray || !r.Read() || r.TokenType != JsonTokenType.String) throw new JsonException("Bahnstück: [\"vor\"|\"zurueck\", Länge, Krümmung, Krümmung] erwartet.");
        var art = r.GetString();
        if (art is not ("vor" or "zurueck")) throw new JsonException($"Bahnstück: „{art}“ ist weder „vor“ noch „zurueck“.");
        var zahlen = new double[3];
        for (var i = 0; i < 3; i++)
        {
            if (!r.Read() || r.TokenType != JsonTokenType.Number) throw new JsonException("Bahnstück: drei Zahlen erwartet.");
            zahlen[i] = r.GetDouble();
        }
        if (!r.Read() || r.TokenType != JsonTokenType.EndArray) throw new JsonException("Bahnstück: genau vier Werte erwartet.");
        return new Bahnstueck(art == "zurueck", zahlen[0], zahlen[1], zahlen[2]);
    }

    public override void Write(Utf8JsonWriter w, Bahnstueck s, JsonSerializerOptions optionen)
    {
        w.WriteStartArray();
        w.WriteStringValue(s.Rueckwaerts ? "zurueck" : "vor");
        w.WriteNumberValue(s.Laenge);
        w.WriteNumberValue(s.KruemmungVon);
        w.WriteNumberValue(s.KruemmungBis);
        w.WriteEndArray();
    }
}
