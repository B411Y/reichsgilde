using Reichsgilde;

/// <summary>
/// Waren auf den Marktständen (Darstellung, <c>game/scripts/Marktauslage.cs</c>, hier mitübersetzt): feste Reihenfolge, am Ringplatz (Heumarkt) die
/// reichlichsten Waren auf einem zweiten Stand, auf den alten Märkten nie eine Ware doppelt.
/// </summary>
static class MarktauslageTests
{
    static readonly Dictionary<string, double> Keine = new();
    static readonly (string Ware, double Wert)[] Grund =
        { ("Eisen", 500), ("Holz", 300), ("Stein", 700), ("Tinktur", 100), ("Bier", 200), ("Kerzen", 300), ("Duft", 800), ("Rohstoffe", 600) };

    static Dictionary<string, double> Waren(IEnumerable<(string Ware, double Wert)> liste) => liste.ToDictionary(x => x.Ware, x => x.Wert);

    static void Gleich(string soll, string?[] ist)
    {
        var text = string.Join(" ", ist.Select(s => s ?? "-"));
        if (text != soll) throw new Exception($"erwartet: {soll}\nbekommen: {text}");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktauslage: Ringplatz mit zwölf Ständen – acht Waren nach Wert, dann die vier reichlichsten ein zweites Mal", () =>
        {
            // Holz und Kerzen sind gleich viel wert: nach dem Namen
            const string soll = "Duft Stein Rohstoffe Eisen Holz Kerzen Bier Tinktur Duft Stein Rohstoffe Eisen";
            Gleich(soll, Marktauslage.Verteilen(new string?[12], Keine, Waren(Grund), zweitstaende: true));
            // Die Reihenfolge, in der die Waren gezählt wurden, ändert nichts
            Gleich(soll, Marktauslage.Verteilen(new string?[12], Keine, Waren(Grund.Reverse()), zweitstaende: true));
        });
        yield return ("Marktauslage: Nochmaliges Verteilen lässt alle Stände, wie sie sind, auch bei anderem Rang", () =>
        {
            var erst = Marktauslage.Verteilen(new string?[12], Keine, Waren(Grund), zweitstaende: true);
            var anders = Waren(Grund.Select(x => (x.Ware, 1000 - x.Wert)));
            Gleich(string.Join(" ", erst), Marktauslage.Verteilen(erst, Keine, anders, zweitstaende: true));
        });
        yield return ("Marktauslage: Alter Markt mit sieben Ständen – keine Ware doppelt, auch wenn Stände leer bleiben", () =>
        {
            Gleich("Duft Stein Rohstoffe Eisen Holz Kerzen Bier", Marktauslage.Verteilen(new string?[7], Keine, Waren(Grund), zweitstaende: false));
            Gleich("Stein Eisen Holz - - - -", Marktauslage.Verteilen(new string?[7], Keine, Waren(Grund.Take(3)), zweitstaende: false));
        });
        yield return ("Marktauslage: Verkaufte Ware verdrängt am Ring zuerst einen Zweitstand, am alten Markt die kleinste Grundversorgung", () =>
        {
            var verkauft = new Dictionary<string, double> { ["Neu"] = 50 };
            var ring = Marktauslage.Verteilen(new string?[12], Keine, Waren(Grund), zweitstaende: true);
            // Eisen ist die kleinste der vier doppelten Waren; ihr erster Stand wechselt, der zweite bleibt
            Gleich("Duft Stein Rohstoffe Neu Holz Kerzen Bier Tinktur Duft Stein Rohstoffe Eisen", Marktauslage.Verteilen(ring, verkauft, Waren(Grund), zweitstaende: true));
            var alt = Marktauslage.Verteilen(new string?[7], Keine, Waren(Grund), zweitstaende: false);
            Gleich("Duft Stein Rohstoffe Eisen Holz Kerzen Neu", Marktauslage.Verteilen(alt, verkauft, Waren(Grund), zweitstaende: false));
        });
        yield return ("Marktauslage: Fällt eine Ware weg, wird nur ihr Stand neu belegt", () =>
        {
            var vorher = Marktauslage.Verteilen(new string?[7], Keine, Waren(Grund), zweitstaende: false);
            Gleich("Duft Tinktur Rohstoffe Eisen Holz Kerzen Bier", Marktauslage.Verteilen(vorher, Keine, Waren(Grund.Where(x => x.Ware != "Stein")), zweitstaende: false));
        });
    }
}
