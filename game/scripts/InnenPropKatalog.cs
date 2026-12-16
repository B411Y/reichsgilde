using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reichsgilde;

[JsonConverter(typeof(JsonStringEnumConverter<InnenPropArt>))]
internal enum InnenPropArt { Fest, Kaufstueck, Werkstueck, Regal }

/// <summary>Orte und Ausschnitte in lokalen Godot-Koordinaten des Ankers (Meter).
/// Maßstab = längste Seite in Metern, Drehung um Y und Neigung um die lokale X-Achse in Grad, Ursprung mittig unten.</summary>
internal sealed record InnenProp(string Id, string Beruf, int Spalte, InnenPropArt Art, string Datei,
    int AbStufe, float Massstab, string[] Anker, string Platz, float[][] Positionen, float Drehung = 0, float Neigung = 0,
    string? Ware = null, int? Paritaet = null, string? Braucht = null, float[][]? Koerper = null,
    float[][]? Erhalten = null, string[]? Materialien = null)
{
    // Die alten Stücke sind mit dem Raum oder der ganzen Einrichtung verschweißt.
    // Nur vollständige Dreiecke im selben Kasten ersetzen, nie ein angeschnittenes Nachbarteil.
    public bool Ersetzt(Vector3 a, Vector3 b, Vector3 c)
    {
        var min = Vector3.Min(a, Vector3.Min(b, c));
        var max = Vector3.Max(a, Vector3.Max(b, c));
        bool Enthalten(float[] k) => k[0] <= min.X && k[1] <= min.Y && k[2] <= min.Z
            && max.X <= k[3] && max.Y <= k[4] && max.Z <= k[5];
        foreach (var k in Koerper!)
        {
            if (!Enthalten(k)) continue;
            if (Erhalten != null)
                foreach (var ausnahme in Erhalten)
                    if (Enthalten(ausnahme)) return false;
            return true;
        }
        return false;
    }
}

/// <summary>Der Spielcode liefert den Szenenlader. Auch Fehltreffer werden gemerkt,
/// damit ein fehlendes Regalgefäß weder 40 Ladeversuche noch 40 Meldungen erzeugt.</summary>
internal sealed class InnenPropKatalog<T>(string json, Func<string, T?> laden, Action<string> melden) where T : class
{
    public InnenProp[] Eintraege { get; } = JsonSerializer.Deserialize<InnenProp[]>(json,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }) ?? [];
    private readonly Dictionary<string, T?> _modelle = new();

    public T? Modell(InnenProp prop)
    {
        if (_modelle.TryGetValue(prop.Datei, out var modell)) return modell;
        modell = laden(prop.Datei);
        if (modell is null) melden(prop.Datei);
        return _modelle[prop.Datei] = modell;
    }

    public InnenProp? Auswahl(string beruf, string anker, int stufe, InnenPropArt art, string? ware = null, int? paritaet = null) =>
        Eintraege.FirstOrDefault(p => p.Beruf == beruf && p.Art == art && stufe >= p.AbStufe
            && p.Ware == ware && p.Paritaet == paritaet && p.Anker.Contains(anker));
}
