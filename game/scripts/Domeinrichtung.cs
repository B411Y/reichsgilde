using System;
using System.Linq;
using System.Text.Json;
using Reichsgilde.Core.Glaube;

namespace Reichsgilde;

/// <summary>Nur Darstellung, ohne Godot: Welche Einrichtung zeigt der Dom bei diesem Stadtglauben?</summary>
internal static class Domeinrichtung
{
    /// <param name="aktiv">Läuft das Glaubensmodul? Ohne ist der Dom katholisch.</param>
    /// <param name="stadtglaube">null: Glaubensfreiheit (Simultankirche mit beiden christlichen Tischen).</param>
    public static (bool Katholisch, bool Evangelisch, bool Simultan, bool Ahtnisch) Zeigt(bool aktiv, Konfession? stadtglaube)
    {
        if (!aktiv) return (true, false, false, false);
        if (stadtglaube is null) return (true, true, true, false);
        return (stadtglaube == Konfession.Katholisch, stadtglaube == Konfession.Evangelisch, false,
            stadtglaube is Konfession.Altahtnisch or Konfession.Neuahtnisch);
    }

    private static readonly string[] AhtnischBilder =
        { "tuch_nah.png", "tuch_fern.png", "ahtnisch_albedo.png", "altar_albedo.png", "kleid.png", "aermel.png", "haar_straehnen.png" };

    /// <summary>
    /// Prüft den Plan eines Doms aus <c>dom_ahtnisch.json</c>, bevor etwas gebaut wird: alle Teile sind Pflicht, jede Zahlenliste hat die
    /// richtige Länge, jedes Modell und Bild ist da. So entsteht nie eine halbe Einrichtung.
    /// </summary>
    /// <param name="dateiDa">Gibt es diese Datei im Ordner der ahtnischen Modelle?</param>
    /// <returns>null: alles da; sonst der erste Fehler.</returns>
    public static string? AhtnischPlanfehler(JsonElement plan, Func<string, bool> dateiDa)
    {
        static JsonElement Feld(JsonElement o, string name) =>
            o.ValueKind == JsonValueKind.Object && o.TryGetProperty(name, out var f) ? f : default;
        static bool Zahlen(JsonElement o, int anzahl) => o.ValueKind == JsonValueKind.Array && o.GetArrayLength() == anzahl
            && o.EnumerateArray().All(v => v.ValueKind == JsonValueKind.Number);
        static bool Text(JsonElement o) => o.ValueKind == JsonValueKind.String;
        static bool Zahl(JsonElement o) => o.ValueKind == JsonValueKind.Number;

        foreach (var teil in new[] { "tuch", "altar", "geistlicher", "halter" })
        {
            var t = Feld(plan, teil);
            if (!Text(Feld(t, "datei"))) return $"Teil {teil} fehlt";
            if (!dateiDa(Feld(t, "datei").GetString() + ".glb")) return $"Modell von {teil} fehlt";
        }
        foreach (var datei in AhtnischBilder.Prepend("leuchter.glb"))
            if (!dateiDa(datei)) return $"Datei {datei} fehlt";
        foreach (var teil in new[] { "tuch", "altar", "geistlicher" })
            if (!Zahlen(Feld(Feld(plan, teil), "ort"), 3)) return $"{teil}.ort braucht drei Zahlen";
        if (!Zahl(Feld(Feld(plan, "geistlicher"), "drehung"))) return "geistlicher.drehung fehlt";

        var halter = Feld(plan, "halter");
        if (!Zahlen(Feld(halter, "docht"), 3)) return "halter.docht braucht drei Zahlen";
        var orte = Feld(halter, "orte");
        if (orte.ValueKind != JsonValueKind.Array || orte.EnumerateArray().Any(o => !Zahlen(o, 4))) return "halter.orte: je Halter vier Zahlen";

        var leuchter = Feld(plan, "leuchter");
        if (leuchter.ValueKind != JsonValueKind.Array || leuchter.EnumerateArray().Any(l => l.ValueKind != JsonValueKind.Array
                || l.GetArrayLength() != 4 || !Text(l[0]) || !Zahl(l[1]) || !Zahl(l[2]) || !Zahl(l[3])))
            return "leuchter: je Stück Größe und drei Zahlen";

        var kerzen = Feld(plan, "kerzen");
        if (kerzen.ValueKind != JsonValueKind.Array) return "kerzen fehlen";
        foreach (var k in kerzen.EnumerateArray())
        {
            if (!Text(Feld(k, "docht")) || !Text(Feld(k, "rolle")) || !Zahl(Feld(k, "energie")) || !Zahl(Feld(k, "reichweite")))
                return "kerzen: docht, rolle, energie und reichweite sind Pflicht";
            foreach (var name in new[] { "licht", "farbe" })
                if (Feld(k, name) is { ValueKind: not JsonValueKind.Undefined } liste && !Zahlen(liste, 3))
                    return $"{Feld(k, "docht").GetString()}.{name} braucht drei Zahlen";
        }
        // Je Leuchter und Halter genau ein Docht: zuerst die der Leuchter in ihrer Reihenfolge, dazu Feuer_Saeule_1…n für die Halter
        var dochte = kerzen.EnumerateArray().Select(k => Feld(k, "docht").GetString()!).ToList();
        var zahlLeuchter = leuchter.GetArrayLength();
        if (dochte.Distinct().Count() != dochte.Count) return "kerzen: ein Docht ist doppelt";
        if (dochte.Count != zahlLeuchter + orte.GetArrayLength()) return "kerzen: je Leuchter und Halter genau ein Docht";
        if (dochte.Take(zahlLeuchter).Any(d => d.StartsWith("Feuer_Saeule_", StringComparison.Ordinal))) return "kerzen: die Leuchter kommen zuerst";
        for (var i = 1; i <= orte.GetArrayLength(); i++)
            if (!dochte.Contains($"Feuer_Saeule_{i}")) return $"kerzen: Docht Feuer_Saeule_{i} fehlt";

        var aus = Feld(plan, "aus");
        if (aus.ValueKind != JsonValueKind.Array || aus.GetArrayLength() == 0 || !aus.EnumerateArray().All(Text)) return "aus fehlt oder ist leer";
        if (aus.EnumerateArray().Select(n => n.GetString()).Distinct().Count() != aus.GetArrayLength()) return "aus: ein Stück ist doppelt";
        return null;
    }
}
