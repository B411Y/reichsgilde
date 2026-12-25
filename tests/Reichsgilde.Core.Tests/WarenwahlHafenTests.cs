using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Warenwahl in Kurzübersicht und Verwaltung (<c>BetriebsKnoepfe.WarenText</c>, hier mitübersetzt) und Marktfenster: Der gezeigte Gewinn je Minute enthält den Aufschlag,
/// den die Karren des Betriebs am Hafen bekämen – wie der Mehrgewinn des Ausbaus und die Rechnung der KI-Häuser. Bis 25.12.2026 fehlte er dort.
/// Die Proben stehen in Köln wie in <see cref="HafenAufschlagTests"/>.
/// </summary>
static class WarenwahlHafenTests
{
    /// <summary>Eine Gießerei am Bauort mit der kürzesten Fahrt zum Hafen, zu dieser Minute.</summary>
    static (Stadtwirtschaft W, Betrieb B) AmHafen(long minute)
    {
        var (_, w, k) = HafenAufschlagTests.Koeln(HafenAufschlagTests.Daten(0.03), minute);
        var e = w.Ausfuehren(k, HafenAufschlagTests.NahAmHafen.Value);
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        return (w, w.Betriebe.Single(x => x.Konto == k));
    }

    /// <summary>Der Text mit einem Aufschlag auf den Marktpreis, von Hand gerechnet: (Preis × Aufschlag nach Steuer − Zutaten) ÷ Zeit.</summary>
    static string VonHand(Stadtwirtschaft w, string ware, double aufschlag)
    {
        var d = w.Daten.Waren[ware];
        var gewinn = (w.Markt[ware].Preis * (1 + aufschlag) * (1 - w.Umsatzsteuer) - d.Zutaten.Sum(z => w.Markt[z.Key].Preis * z.Value)) / d.Zeit;
        return $"{ware} · {Zahlenformat.Kommazahl(gewinn)} {w.Daten.Allgemein.Waehrung}/Min.";
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Warenwahl am Hafen: Ausfuhrware zeigt den Gewinn je Minute mit 3 % Aufschlag, andere Ware ohne; im Winter (Hafen zu) gilt der Marktplatz; das Marktfenster rechnet gleich", () =>
        {
            var (w, b) = AmHafen(HafenAufschlagTests.Minute(1, 9));
            Pruefe.Wahr(w.HandeltAmHafen(b.Karren[0]), "der Karren fährt zum Hafen");
            // 3 % vom Preis sind je Minute etwa 0,06 Gulden, gezeigt wird eine Nachkommastelle: den Preis so weit heben, dass man den Unterschied sieht
            for (var i = 0; i < 20 && VonHand(w, "Silberring", 0.03) == VonHand(w, "Silberring", 0); i++) w.Markt["Silberring"].Jahreszeitfaktor *= 1.02;
            Pruefe.Wahr(VonHand(w, "Silberring", 0.03) != VonHand(w, "Silberring", 0), "der Aufschlag ist in der Anzeige zu sehen");
            Pruefe.Gleich(VonHand(w, "Silberring", 0.03), BetriebsKnoepfe.WarenText(w, b, "Silberring"));
            Pruefe.Gleich(VonHand(w, "Beschlag", 0), BetriebsKnoepfe.WarenText(w, b, "Beschlag"));

            var (winter, bw) = AmHafen(HafenAufschlagTests.Minute(3, 9));
            Pruefe.Wahr(!winter.Schiffahrt.HafenOffen, "Winter: Hafen zu");
            Pruefe.Gleich(VonHand(winter, "Silberring", 0), BetriebsKnoepfe.WarenText(winter, bw, "Silberring"));

            // Der Tooltip der Ware im Marktfenster nimmt den Betrieb des gewählten Karrens (Godot läuft in den Tests nicht, gelesen wird der Quelltext)
            Pruefe.Wahr(UmzugKameraTests.Skript("MarktTischAnzeige.Liste.cs").Contains("Kalkulation.GewinnJeArbeitsminute(w, ware, Gewaehlt(w)?.Heimat)"), "Marktfenster: Gewinn mit dem Betrieb des Karrens");
        }),
    };
}
