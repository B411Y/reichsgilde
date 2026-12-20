using System.Globalization;

namespace Reichsgilde;

/// <summary>Ein Entwicklerblitz nach dem Laden (Sekunden) oder ab einer Spielminute.</summary>
internal readonly record struct Blitztermin(string Ziel, long? Minute, double Sekunden)
{
    // Jede Option für sich lesen. Nur innerhalb derselben Liste gilt ein einzelner
    // Zeitpunkt ganz am Ende wie bisher für alle vorangehenden Ziele.
    internal static IEnumerable<Blitztermin> Lesen(IEnumerable<string> argumente, Action<string> fehler)
    {
        const string prefix = "blitzschlag=";
        foreach (var arg in argumente)
        {
            var option = arg.TrimStart('-');
            if (!option.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var liste = option[prefix.Length..].Split(',', StringSplitOptions.TrimEntries);
            var gemeinsam = liste.Take(liste.Length - 1).All(s => !s.Contains('@'));
            var ende = gemeinsam ? liste[^1].Split('@', 2).ElementAtOrDefault(1) : null;
            foreach (var eintrag in liste)
            {
                var teile = eintrag.Split('@', 2, StringSplitOptions.TrimEntries);
                var ziel = teile[0];
                var zeit = (teile.ElementAtOrDefault(1) ?? ende)?.Trim();
                if (ziel == "" && liste.Length > 1)
                    fehler($"[blitz] {arg}: leeres Ziel übersprungen");
                else if (zeit == null)
                    yield return new(ziel, null, 3);
                else if (zeit.StartsWith('m') && long.TryParse(zeit.AsSpan(1), out var minute) && minute >= 0)
                    yield return new(ziel, minute, 0);
                else if (double.TryParse(zeit, CultureInfo.InvariantCulture, out var s) && double.IsFinite(s) && s >= 0)
                    yield return new(ziel, null, s);
                else
                    fehler($"[blitz] {arg}: ungültiger Zeitpunkt für {ziel}");
            }
        }
    }
}
