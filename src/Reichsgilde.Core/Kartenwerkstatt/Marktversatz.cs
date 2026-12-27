using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Versetzt die Anschlüsse eines Marktplatzes mit Ringfahrbahn mit ihrem Platz: Straßenachsen, Schwenks, Stellplätze, Buchten, Höfe und Seitenstraßen
/// stehen in Weltkoordinaten der Karte, darum wandern und drehen sie mit (nur Vierteldrehungen).
/// </summary>
internal sealed class Marktversatz
{
    private static readonly JsonSerializerOptions Lesen = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonSerializerOptions Schreiben = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly double _altX, _altZ, _neuX, _neuZ, _grad;
    private readonly int _sin, _cos;

    public Marktversatz(double altX, double altZ, double altDrehung, double neuX, double neuZ, double neuDrehung)
    {
        (_altX, _altZ, _neuX, _neuZ, _grad) = (altX, altZ, neuX, neuZ, Math.Round((neuDrehung - altDrehung) / 90) * 90);
        (_sin, _cos) = Marktring.Viertel(_grad);
    }

    public static List<Marktanschluss> AusJson(JsonNode? knoten) => knoten?.Deserialize<List<Marktanschluss>>(Lesen) ?? new();

    public static JsonNode ZuJson(List<Marktanschluss> anschluesse) => JsonSerializer.SerializeToNode(anschluesse, Schreiben)!;

    private static double Rund(double x) => Math.Round(x * 1e6) / 1e6;

    private double[] Ort(double x, double z)
    {
        var (dx, dz) = (x - _altX, z - _altZ);
        return new[] { Rund(_neuX + dx * _cos + dz * _sin), Rund(_neuZ - dx * _sin + dz * _cos) };
    }

    // Unvollständige Angaben bleiben, wie sie sind: Die Prüfung meldet sie (Marktring.Unvollstaendig)
    private double[] Ort(double[] p) => p is not { Length: 2 } ? p : Ort(p[0], p[1]);
    private double[] Richtung(double[] p) => p is not { Length: 2 } ? p : new[] { Rund(p[0] * _cos + p[1] * _sin), Rund(-p[0] * _sin + p[1] * _cos) };
    private double Blick(double w) => Rund(((w - _grad) % 360 + 360) % 360);
    private List<double[]>? Vieleck(List<double[]>? v) => v?.Select(Ort).ToList();

    /// <summary>Eine einzelne Koordinate (x oder z) wird zur Koordinate derselben Linie nach dem Versatz.</summary>
    private double Wert(double wert, bool istX)
    {
        var p = istX ? Ort(wert, _altZ) : Ort(_altX, wert);
        return p[istX == (_cos != 0) ? 0 : 1];
    }

    public Marktanschluss Versetzt(Marktanschluss a, double altDrehung)
    {
        if (a is null) return a!;
        // Läuft die Straße vor dem Versatz längs z? Dann ist ihre Achse ein x und jede Stelle an ihr ein z.
        var laengsZ = (a.Seite is "nord" or "sued") == (Marktring.Viertel(altDrehung).Sin == 0);
        double Quer(double w) => Wert(w, laengsZ);
        double? Laengs(double? w) => w is { } v ? Wert(v, !laengsZ) : null;
        List<Marktschwenk>? Schwenks(List<Marktschwenk>? l) =>
            l?.Select(s => s is null ? s! : new Marktschwenk { Ab = Laengs(s.Ab), Fertig = Laengs(s.Fertig), Auf = Quer(s.Auf), Radius = s.Radius }).ToList();
        Marktbahn Bahn(Marktbahn b) => b is null ? b! : new() { Ab = b.Ab is { } ab ? Ort(ab) : null, Bis = b.Bis is { } bis ? Ort(bis) : null, Blick = Blick(b.Blick), Stuecke = b.Stuecke };
        Markteinmuendung? Seitenstrasse(Markteinmuendung? e)
        {
            if (e is null) return null;
            var (wert, istX) = e.KanteX is { } x ? (x, true) : (e.KanteZ ?? 0, false);
            var neu = Wert(wert, istX);
            var bleibtX = istX == (_cos != 0);
            return new() { Weg = e.Weg, KanteX = bleibtX ? neu : null, KanteZ = bleibtX ? null : neu, PferdewagenFest = e.PferdewagenFest, Hinein = Bahn(e.Hinein), Hinaus = Bahn(e.Hinaus) };
        }
        return new Marktanschluss
        {
            Seite = a.Seite, Weg = a.Weg, Achse = a.Achse?.Select(Quer).ToArray()!, Einfahrt = Richtung(a.Einfahrt), Ausfahrt = Richtung(a.Ausfahrt),
            Schwenk = a.Schwenk is { } s ? new Marktschwenks { Hinein = Schwenks(s.Hinein), Hinaus = Schwenks(s.Hinaus) } : null,
            EngeStrasseBis = Laengs(a.EngeStrasseBis), Freihalten = Vieleck(a.Freihalten),
            Stellplatz = a.Stellplatz is not { } p ? null : new Marktstellplatz
            {
                Punkt = Ort(p.Punkt), Blick = Blick(p.Blick), Rangierbereich = p.Rangierbereich, Bucht = Vieleck(p.Bucht), Hinein = Bahn(p.Hinein), Hinaus = Bahn(p.Hinaus),
                Einmuendung = Seitenstrasse(p.Einmuendung),
                Hoefe = p.Hoefe?.Select(h => h is null ? h! : new Markthof { Hof = Ort(h.Hof), Hinein = Bahn(h.Hinein), Hinaus = Bahn(h.Hinaus) }).ToList(),
            },
        };
    }
}
