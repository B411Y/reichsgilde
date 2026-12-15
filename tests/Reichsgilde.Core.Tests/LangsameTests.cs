// ─────────────────────────────────────────────────────────────────────────────
//  Langsame Tests: werden mit  --ohne-langsam  übersprungen (nicht abgeschaltet –
//  ohne Schalter und in der CI laufen sie wie alle anderen).
//
//  Ein Eintrag ist eine Testklasse (alle ihre Tests) oder Klasse plus Muster für
//  den Testnamen (ohne Groß- und Kleinschreibung, * für beliebigen Text, das
//  Muster darf irgendwo im Namen stehen; ein Komma im Muster ist hier erlaubt). TestfilterTests prüft, dass jeder
//  Eintrag genau so viele Tests trifft wie angegeben – ein umbenannter Test fällt so
//  auf, ebenso ein Muster, das plötzlich auch schnelle Tests mitnimmt.
//
//  Messen: dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- --zeiten=60
// ─────────────────────────────────────────────────────────────────────────────

static class LangsameTests
{
    /// <summary>Klasse, Namensmuster (null = alle Tests der Klasse) und wie viele Tests der Eintrag trifft.</summary>
    public static readonly (string Klasse, string? Test, int Anzahl)[] Liste =
    {
        // P-4, 15.12.2026 auf Basis 0af037c9 (Release, NAS, seriell). Richtwert je Test etwa drei Sekunden.
        // Bei stark wechselnder NAS-Last auch die Wiederholungen und die Prozesszeit berücksichtigen.
        ("AhtnentumTests", "Ahtnentum Spielstand", 1),
        ("AktionspunkteTests", "hält sich an die AP", 1),
        ("AlteKartenfelderTests", "Die Kartenwerkstatt öffnet die alte Karte", 1),
        ("AlteKartenfelderTests", "Ladeprobe – Karte kaputt", 1),
        ("AussehenTests", "Kinder im Spiel tragen ein Gesicht ihrer Eltern", 1),
        ("Balancing2Tests", "Gelingt in der ganzen Nacht nichts, bleibt eine Spur", 1),
        ("BalancingberichtNeuTests", "Spitzel je Haus und Jahr", 1),
        ("BauortsucheTests", "Rechtecke um Bauzonen und Wege", 1),
        ("BlitzschadenTests", "Sprung ist deterministisch", 1),
        ("BlitzSprungZeitTests", "Sprünge liegen nur auf", 1),
        ("BlitzTests", "Chance 0 – zwanzig Jahre", 1),
        ("BlitzTests", "Gleicher Startwert, gleiche Einschläge", 1),
        ("BodenTests", "Der Boden der Karte liegt im Spielstand", 1),
        ("BuergerDichteTests", "Bürgerdichte und Tagesplan berühren die Wirtschaft", 1),
        ("BuergerHafenarbeitTests", "Hafenarbeit berührt die Wirtschaft", 1),
        ("BuergerHafenarbeitTests", "Solange getragen wird", 1),
        ("BuergerTorwacheTests", "Torwache berührt die Wirtschaft", 1),
        ("DynastieTests", "Haus Eisenbart wirbt und heiratet", 1),
        ("ErbgutTests", "Kinder im Spiel erben von", 1),
        ("ErbgutTests", "Volksgrenzen halten", 1),
        ("ErbgutTests", "Zwerginnen meist ohne Bart", 1),
        ("FelsfuellungTests", "Kartenskript felsen --fuellen", 1),
        ("FelsHangStreuenTests", "Zufällige große Wände", 1),
        ("FelsKartenskriptTests", "Kartenskript setzt eine Drachenfels", 1),
        ("FrontsucheTests", "Frontorte in allen vier Karten", 1),
        ("FuellhausplanTests", "Füllhäuser über zehn Jahre", 1),
        ("GesundheitTests", "Etwa 15 % der Familienmitglieder erkranken", 1),
        ("GleichheitTests", "Startwert", 4),
        ("GreyboxTests", "Bauorte – genau die gültigen Rasterstellen", 1),
        ("HaarStreifenTests", "20 Formen in drei Stufen", 1),                         // alle 60 Bandnetze aufbauen (15.12.2026)
        ("HafenAufschlagTests", "verkauft Silberringe", 1),
        ("HausfarbeWappenTests", "Keine zwei Häuser in derselben Farbe", 1),
        ("KapazitaetInHaeppchenTests", "nach je 40 zufälligen Änderungen", 1),
        ("KiHafenStandortTests", "baut die KI am Rheinhafen", 1),
        ("KirchenstartTests", "Kirchenstart: Spieler", 2),
        ("KlangUmgebungTests", "Umgebungsklänge: die Selbstprüfung", 2),
        ("LogistikTests", "Normale Eskorte halbiert den Raub", 1),
        ("PassantenspurTests", "die Füße rutschen nicht", 1),
        ("PruefungInkrementellTests", "das Bett nach einem Weg oder einer Mauer", 1),
        ("PruefungInkrementellTests", "ein halbes Netz der Startwege", 1),
        ("PruefungInkrementellTests", "Startwege in Häppchen Zahl für Zahl", 1),
        ("PruefungInkrementellTests", "zufälligen Änderungen (auch mitten im Lauf)", 1),
        ("WappenEindeutigTests", "gewürfelte Häuser tragen nie dasselbe Wappen", 1),
        ("WappenKiZufallTests", "Greybox und Köln, 1 bis höchste KI-Zahl", 1),
        ("WasserTests", "Kartenskript – fluss, see, faehre", 1),
        ("WegebauTests", "Kartenskript „belag“", 1),
        ("WegebauTests", "Tempo – auf Fahrweg", 1),
        ("ZufallsgegnerTests", "Die Farbe des Spielers ist vergeben", 1),
        ("ZufallsgegnerTests", "Ein Wappen aus „Erweitert“", 1),
        ("ZufallsgegnerTests", "Eine ältere Karte mit festen Häusern", 1),
        ("ZufallsgegnerTests", "Gleicher Startwert, gleiche Gegner", 1),
        ("ZufallsgegnerTests", "Köln mit drei Gegnern", 1),
        ("ZufallsgegnerTests", "Namen – die Kölner Geschlechter", 1),
        ("ZufallsgegnerTests", "So viele Gegner wie gewählt", 1),
        ("ZufallsgegnerTests", "Umland-Startplätze – mit N Gegnern", 1),
        ("ZwischenspeicherTests", "Bauorte in einer Greybox-Partie", 1),
        ("ZwischenspeicherTests", "Bauorte in einer Köln-Partie", 1),
        ("ZwischenspeicherTests", "Karrennetz – die gemerkte", 1),
        ("ZwischenspeicherTests", "PlatzVerboten mit gemerkter Platzsuche", 1),
    };

    public static bool IstLangsam(Testfall test) =>
        Liste.Any(e => string.Equals(e.Klasse, test.Klasse, StringComparison.OrdinalIgnoreCase)
                       && (e.Test is null || Mustervergleich.Enthaelt(e.Test, test.Name)));
}
