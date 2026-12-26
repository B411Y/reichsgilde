using System.Reflection;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Prüft die Aufzählungswerte eines Befehls (Talent, Statut, Glaube …), bevor eine Regel sie liest. Ein Befehl kommt später übers Netz oder steht
/// im Spielstand; dort kann statt eines Namens jede Zahl stehen (<c>"Talent": 99</c>). Ohne diese Prüfung griffen Regeln mit einem solchen Wert
/// in eine Liste (Absturz) oder nahmen ihn an (ein Antrag auf ein Statut, das es nicht gibt).
/// </summary>
internal static class Befehlswerte
{
    /// <summary>Je Befehlsart ihre Aufzählungsfelder (nur Arten, die welche haben) – einmal gebaut, danach nur nachgeschlagen.</summary>
    private static readonly Dictionary<Type, (PropertyInfo Feld, Type Art)[]> Felder = Speichern.BefehlKonverter.AlleArten
        .Select(t => (Art: t, Felder: t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => (Feld: p, Art: Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType)).Where(x => x.Art.IsEnum).OrderBy(x => x.Feld.Name, StringComparer.Ordinal).ToArray()))
        .Where(x => x.Felder.Length > 0).ToDictionary(x => x.Art, x => x.Felder);

    /// <summary>Warum dieser Befehl einen Wert trägt, den es nicht gibt – oder null.</summary>
    public static string? Verboten(Befehl befehl)
    {
        if (!Felder.TryGetValue(befehl.GetType(), out var felder)) return null;
        foreach (var (feld, art) in felder)
            if (feld.GetValue(befehl) is { } wert && !Enum.IsDefined(art, wert))
                return $"Diesen Wert gibt es nicht ({feld.Name}: {Convert.ToInt32(wert, System.Globalization.CultureInfo.InvariantCulture)}).";
        return null;
    }
}
