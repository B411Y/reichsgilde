using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

// ═════════════════════════════════════════════════════════════════════════════
//  Balancing-Bericht, Zusatz „Partien“ (Messung, kein Test; 23.12.2026)
//
//  Mit --partien=datei.jsonl schreibt der Bericht jede Partie als eine JSON-Zeile: der Spieler (Zuwachs je Jahr, Jahr der Bürgerschwelle, Amt,
//  Ablassgeld …), jedes KI-Haus und die Stadtkasse. Damit lassen sich zwei Stände Startwert für Startwert vergleichen (Fehlerbereiche, gepaarte
//  Unterschiede). Die Dateien sind groß und gehören nicht ins Repository. Ändert keinen Wert.
// ═════════════════════════════════════════════════════════════════════════════

static partial class Balancingbericht
{
    /// <summary>Schreibt je fehlerfreie Partie eine Zeile, in fester Reihenfolge (Karte, Beruf, Führung, Startwert).</summary>
    private static void PartienSchreiben(string datei, IEnumerable<Partieergebnis> partien)
    {
        var form = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var sb = new StringBuilder();
        foreach (var p in partien.Where(p => p.Fehler is null)
                     .OrderBy(p => p.Aufbau.Karte, StringComparer.Ordinal).ThenBy(p => p.Aufbau.Beruf, StringComparer.Ordinal)
                     .ThenBy(p => p.Aufbau.BezugCharakter).ThenBy(p => p.Aufbau.Startwert).ThenBy(p => p.Aufbau.ToString(), StringComparer.Ordinal))
            sb.Append(PartieZeile(p).ToJsonString(form)).Append('\n');
        File.WriteAllText(datei, sb.ToString());
    }

    private static JsonObject PartieZeile(Partieergebnis p) => new()
    {
        ["karte"] = p.Aufbau.Karte, ["startwert"] = p.Aufbau.Startwert, ["beruf"] = p.Aufbau.Beruf, ["volk"] = p.Aufbau.Volk.ToString(),
        ["bezug"] = p.Aufbau.Bezug.ToString(), ["stil"] = p.Aufbau.BezugCharakter.ToString(),
        ["spieler"] = HausZeile(p.Spieler), ["ki"] = new JsonArray(p.Ki.Select(h => (JsonNode)HausZeile(h)).ToArray()),
        ["kasse"] = new JsonArray(p.Kassenstand.Select(x => (JsonNode)R(x)).ToArray()),
        ["kassenposten"] = new JsonObject(p.Kassenposten.Select(x => new KeyValuePair<string, JsonNode?>(x.Key.ToString(), R(x.Value)))),
    };

    private static JsonObject HausZeile(Hausverlauf h)
    {
        var o = new JsonObject
        {
            ["startberuf"] = h.Startberuf, ["wegMeter"] = h.StartwegMeter is { } weg ? R(weg, 1) : null,
            ["rein"] = new JsonArray(h.Jahre.Select(j => (JsonNode)R(j.Rein)).ToArray()),
            ["gewinnJeJahr"] = R(h.Jahre.Average(j => j.Gewinn), 1), ["umsatzJeJahr"] = R(h.Jahre.Average(j => j.Umsatz), 1),
            ["amtJeJahr"] = R(h.Jahre.Average(j => j.Amt), 1), ["amtsjahre"] = h.Jahre.Count(j => j.Amt > 0),
            ["gerichtJeJahr"] = R(h.Jahre.Average(j => j.Gericht), 1), ["betriebe"] = h.Jahre[^1].Betriebe, ["aktiv"] = h.Jahre[^1].Aktiv,
            ["buerger"] = h.BuergerReinJahr, ["bankrott"] = h.BankrottJahr, ["erloschen"] = h.ErloschenJahr,
        };
        var sonder = h.Jahre.SelectMany(j => j.Sonder.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (sonder.Count > 0)
            o["sonderJeJahr"] = new JsonObject(sonder.Select(k => new KeyValuePair<string, JsonNode?>(k, R(h.Jahre.Average(j => j.Sonder.GetValueOrDefault(k)), 1))));
        return o;
    }
}
