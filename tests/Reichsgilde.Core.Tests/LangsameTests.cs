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
        // Gemessen am 07.11.2026 auf main 10f77b45 + Testkürzung (--zeiten=250, NAS, Last 4–17): jeder Test hier lief allein etwa 3 s oder mehr
        // (vorher 30 Einträge; schneller geworden und gestrichen: Bauorte in Köln, Probestadtvorlage, Blitz-Startwert, Torwache seit #354).
        // Neue langsame Tests unten anhängen.
        ("KlangUmgebungTests", "Umgebungsklänge: die Selbstprüfung", 2),               // je 6–7 s (vorher 14 s)
        ("DynastieTests", "Haus Eisenbart wirbt und heiratet", 1),                      // 10 s: 10 Partien × 20 Jahre, Statistik
        ("AussehenTests", "Kinder im Spiel tragen ein Gesicht ihrer Eltern", 1),        // 5–10 s: 20 + 2 × 15 Jahre
        ("GleichheitTests", "Startwert", 4),                                            // 4 Partien, zusammen 14 s
        ("Balancing2Tests", "Gelingt in der ganzen Nacht nichts, bleibt eine Spur", 1), // 3–6 s: 200 Nächte, Statistik
        ("GesundheitTests", "Etwa 15 % der Familienmitglieder erkranken", 1),          // 3–5 s: 60 Startwerte, Statistik
        ("AktionspunkteTests", "hält sich an die AP", 1),                               // 3–5 s: 15 Jahre KI
        ("LogistikTests", "Normale Eskorte halbiert den Raub", 1),                      // 2–5 s: 300 Jahre, Statistik
        ("FahrzeitAmBauortTests", "Köln – vor dem Bau dieselbe Fahrzeit", 1),           // 3 s (vorher 22 s)
        ("GreyboxTests", "Bauorte – genau die gültigen Rasterstellen", 1),              // 3 s: jede Rasterstelle der Stadt
        ("StartwegpruefungTests", "ein Gebäude ohne Startplatz rechnet nichts neu", 1), // 3 s: Startwege in Köln
        ("BlitzTests", "Ein Feuer vom späten Abend brennt über den Jahreswechsel", 1),  // 3 s
        ("PruefungInkrementellTests", "zufälligen Änderungen (auch mitten im Lauf)", 1), // 10–15 s: volle Prüfung frisch geöffnet nach jeder Änderung
        ("PruefungInkrementellTests", "Startwege in Häppchen Zahl für Zahl", 1),         // 4 s: Startwege zweimal je Runde (Köln)
        ("PruefungInkrementellTests", "das Bett nach einem Weg oder einer Mauer", 1),    // 4–5 s: Bett Punkt für Punkt gegen eine frisch geöffnete Karte
        ("KiHafenStandortTests", "baut die KI am Rheinhafen", 1),                       // 6 s: Bauorte in Köln belegen, zwei Städte (spiel-ki)
        ("HafenAufschlagTests", "verkauft Silberringe", 1),                             // 4 s: sechs Kölner Fahrten mit und ohne Aufschlag
        ("ZeilenFolgenTests", "Zwei Häuser teilen sich den Rest", 1),                   // 8 s: Köln, 2 × 5 und 6 Jahre (03.12.2026)
        ("ZeilenFolgenTests", "Drei Häuser nebeneinander", 1),                          // 4–7 s: Köln, drei Reihenfolgen zu 8 Jahren (03.12.2026)
        ("ZeilenFolgenTests", "Vor der Mauer steht nach dem Abriss", 1),                // 3 s: neun kleine Partien zu 7 Jahren (03.12.2026)
        ("FrontsucheTests", "Frontorte in allen vier Karten", 1),                       // Köln jede Frontstelle auch ohne Vorauswahl der Wege (03.12.2026)
        ("ZwischenspeicherTests", "Bauorte in einer Greybox-Partie", 1),               // 3 s: drei Jahre, Bauorte ohne Speicher alle vier Stunden (14.11.2026)
        ("ZwischenspeicherTests", "Bauorte in einer Köln-Partie", 1),                  // 3 s: zwei Jahre Köln, Bauorte ohne Speicher zweimal am Tag
        ("KlappbrueckeTests", "Karren warten in der Partie", 1),                       // 8 s: bis zu drei Jahre Köln-Prüfkarte, Spielstand, Gegenprobe (15.11.2026)
        ("HausfarbeWappenTests", "Keine zwei Häuser in derselben Farbe", 1),          // 18 s: 13 Fälle × 25 Partien (17.11.2026)
        ("KiBriefSpeichernTests", null, 1),                                             // 12 s: bis zu drei Jahre bis zum Brief, Speichern, zweimal ein Jahr weiter (spiel-ki, 30.11.2026)
        ("FuellhausplanTests", "Füllhäuser über zehn Jahre", 1),                        // 9 s: zehn Jahre Köln mit allen KI-Häusern (05.12.2026)
        ("FuellhausplanTests", "Füllhäuser in der Partie", 1),                          // 6 s: Köln, Frontorte zweier Vorlagen (05.12.2026)
        ("FuellhausplanTests", "Startorte dürfen Füllhaus-Parzellen", 1),               // 3 s: Köln speichern und laden (05.12.2026)
        ("EditorBartTests", "NeuePartie übernimmt die Zwergin", 1),                    // 4–5 s einzeln: drei Starts mit Prüfsumme (13.12.2026)
        ("HaarStreifenTests", "20 Formen in drei Stufen", 1),                         // alle 60 Bandnetze aufbauen (15.12.2026)
        ("BrandhilfeTests", "Laden vor Alarm", 1),                                    // zwei Spielstände und vier Prüfsummen
        ("BrandhilfeTests", "Entdeckung an Tagesgrenzen", 1),                         // Einzelstart mit Hausbrand
        ("MarktbrunnenLoeschwegTests", null, 2),                                       // einzeln 4,4 s für Köln und 5,7 s mit Laden (15.12.2026)
        ("BrandhilfeSpeicherTests", null, 3),                                        // Spielstände mit laufendem Brand und Vergleichslauf (16.12.2026)
    };

    public static bool IstLangsam(Testfall test) =>
        Liste.Any(e => string.Equals(e.Klasse, test.Klasse, StringComparison.OrdinalIgnoreCase)
                       && (e.Test is null || Mustervergleich.Enthaelt(e.Test, test.Name)));
}
