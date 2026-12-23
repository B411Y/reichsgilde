using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Tests;

public static class WarenwertigkeitTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    // Jede Ware mit ihrer Wertigkeit (Zeile = Stufe 0 bis 3). Gold ist nach Entscheidung kostbar, obwohl keine Werkstatt es herstellt.
    static readonly string[] Erwartet =
    {
        "Eisen|Silber|Holz|Bruchstein|Granit|Kräuter|Kröte|Gerste|Roggen|Lumpen|Wachs|Lavendel|Jasmin",
        "Beschlag|Dolch|Silberring|Holzzapfen|Schemel|Truhe|Schleifziegel|Grabstein|Mühlstein|Farbe|Heilsalbe|Weingeist|Körnermahlzeit|Dünnbier|Papier|Kerze|Lehrschrift|Kräuterschnaps|Politur|Blume der Zwietracht|Giftdolch",
        "Werkzeug|Silberkette|Gehstock|Armbrust|Säule|Taufbecken|Rosenwasser|Gegengift|Starkbier|Kräuterlikör|Hetzschrift|Psalter|Moschusduft|Fechterduft",
        "Gold|Goldkette|Prunkschwert|Schrank|Prunktruhe|Steinfigur|Grabmal|Theriak|Zinnober|Festbier|Schädelbrand|Stundenbuch|Reliquiar|Heiligenduft|Schattendolch",
    };

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wertigkeit: alle 63 Waren haben die erwartete Stufe", () =>
        {
            var d = Daten.Value;
            var erwartet = Erwartet.SelectMany((zeile, stufe) => zeile.Split('|').Select(ware => (ware, stufe))).ToDictionary(x => x.ware, x => x.stufe);
            Muss(erwartet.Count == 63, $"Die Tabelle nennt {erwartet.Count} statt 63 Waren");
            foreach (var ware in d.Waren.Keys)
                Muss(erwartet.TryGetValue(ware, out var stufe) && Warenwertigkeit.Stufe(d, ware) == stufe,
                     $"{ware}: Stufe {Warenwertigkeit.Stufe(d, ware)}");
            Muss(d.Waren.Count == erwartet.Count, $"{d.Waren.Count} Waren in den Daten");
        });

        yield return ("Wertigkeit: jede Ware hat ihr Bild im Spielordner", () =>
        {
            var spiel = Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
            foreach (var ware in Daten.Value.Waren.Keys)
                Muss(File.Exists(Path.Combine(spiel, "assets", "oberflaeche", "waren", Warenwertigkeit.Dateiname(ware))),
                     $"{ware}: {Warenwertigkeit.Dateiname(ware)} fehlt");
        });
    }

    static void Muss(bool bedingung, string warum)
    {
        if (!bedingung) throw new Exception(warum);
    }
}
