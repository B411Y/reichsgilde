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
        // NAS, 15.12.2026, Release, seriell auf a19ba071. Ab 2,8 s, bei Grenzfällen
        // Median aus dem Gesamtlauf und zwei Wiederholungen. „Einzeln“ steht für den Median
        // dreier Einzelstarts. Einzige Ausnahme unter der Grenze sind die Haarstreifen aus main.
        ("AhtnentumTests", "Ahtnentum Spielstand", 1),                                      // 2,8 s, alter und neuer Spielstand mit Glaubensanteilen
        ("AktionspunkteTests", "hält sich an die AP", 1),                                   // 5,2 s, KI mit Aktionspunkten über 15 Jahre
        ("AlteKartenfelderTests", "Ladeprobe – Karte kaputt", 1),                           // 6,5 s, Startwege unterbrochen, repariert und neu berechnet
        ("ApiBefundeTests", "In der ersten Minute des Jahres", 1),                          // 7,2 s einzeln (22.12.2026), vier Jahre mit Speichern und Laden je Jahreswechsel
        ("AussehenTests", "Kinder im Spiel tragen ein Gesicht ihrer Eltern", 1),            // 8,4 s, Aussehen der Kinder über 20 und zweimal 15 Jahre
        ("Balancing2Tests", "Gelingt in der ganzen Nacht nichts, bleibt eine Spur", 1),     // 5,8 s, Spuren in 200 Gaunernächten
        ("BalancingberichtNeuTests", "Spitzel je Haus und Jahr", 1),                        // 5,1 s, Spitzelkosten im Jahresbericht mit KI-Schiffen
        ("BauGeruestPlanTests", "jedes Holz liegt an", 1),                                  // 8,4 s (24.12.2026), Holz für Holz an 57 Häusern und den Ausbaustufen, enge und hinausgerückte Linie
        ("BauGeruestPlanTests", "in keiner der 1140 Spielminuten", 1),                      // 19,9 s (24.12.2026), dieselben Gerüste durch jede Spielminute
        ("BauGeruestPlanTests", "nur vorn und links", 1),                                   // 10,4 s (24.12.2026), jedes Holz gegen die Wände, alle vier Lagen der beiden Linien
        ("BauGeruestPlanTests", "Feld für Feld", 1),                                        // 4,0 s (24.12.2026), jeder Wechsel in jeder Spielminute
        ("BauGeruestPlanTests", "auf jeden Belag kommt man", 1),                            // 7,1 s (24.12.2026), Weg auf jeden Belag, alle vier Lagen der beiden Linien
        ("BauplaetzeTests", "etwa drei von vier", 1),                                       // 26,0 s unter Last (29.12.2026), zwanzig Partien auf vier Karten
        ("BauplaetzeTests", "über zehn Jahre Köln", 1),                                     // 48,0 s unter Last (29.12.2026), zehn Jahre Köln mit allen KI-Häusern
        ("BauplaetzeTests", "nach 1 bis 2 Spieljahren", 1),                                 // 5,2 s unter Last (29.12.2026), drei Partien über je fünf Jahre
        ("BauplaetzeTests", "Speichern und Laden", 1),                                      // 30,9 s unter Last (29.12.2026), Köln und Greybox, zweimal weitergerechnet
        ("BauplaetzeTests", "egal, wer zuerst", 1),                                         // 4,0 s unter Last (29.12.2026), zweimal zwei Partien je Karte auf vier Karten
        ("BauplaetzeTests", "Auf ein brennendes Haus", 1),                                  // 3,2 s (29.12.2026), BS-5: Brände auf Greybox, mehrere Jahre gerechnet
        ("BauplaetzeTests", "Brennende Werkstatt und brennender Umlandbetrieb", 1),
        ("BauplaetzeTests", "In der freien Form sperrt", 1),
        ("BauplaetzeTests", "Die Startform baut nicht über", 1),
        ("BauplaetzeTests", "Einwohner ziehen in kein brennendes", 1),                          // 3,8 s (29.12.2026), BS-6: zwei Partien, Brände bis zum Ende
        ("BauortsucheTests", "Rechtecke um Bauzonen und Wege", 1),                          // 4,2 s, Bauzonen und Wege mit und ohne Vorauswahl
        ("BetriebsnamenTests", "In einer gespielten Partie", 1),                            // 16 s (23.12.2026), fünf Partien Greybox, Spielstand nach jedem Ausbau durchsucht
        ("BlitzschadenTests", "Sprung ist deterministisch", 1),                             // 2,9 s, zweimal acht Jahre Köln mit Brandsprüngen
        ("BlitzSprungZeitTests", "Sprünge liegen nur auf", 1),                              // 7,3 s, 120 Einschläge mit Abständen zu den Nachbarn
        ("BlitzTests", "Chance 0 – zwanzig Jahre", 1),                                      // 5,9 s, 20 Jahre Greybox ohne Einschlag
        ("BlitzTests", "Gleicher Startwert, gleiche Einschläge", 1),                        // 3,7 s, zweimal acht Jahre Köln mit Gewittern
        ("BodenTests", "Der Boden der Karte liegt im Spielstand", 1),                       // 3,6 s, Bodenraster speichern und wieder laden
        ("BuergerDichteTests", "Bürgerdichte und Tagesplan berühren die Wirtschaft", 1),    // 3,2 s, Köln und Greybox je zwei Jahre mit und ohne Tagesplan
        ("BuergerHafenarbeitTests", "Hafenarbeit berührt die Wirtschaft", 1),               // 3,1 s, zwei Karten je drei Jahre mit und ohne Hafenarbeit
        ("DynastieTests", "Haus Eisenbart wirbt und heiratet", 1),                          // 16,7 s, zehn Zwergenhäuser je 20 Jahre
        ("ErbgutTests", "Kinder im Spiel erben von", 1),                                    // 3,3 s, Erbgänge in der Partie samt Laden und Prüfsumme
        ("ErbgutTests", "Zwerginnen meist ohne Bart", 1),                                   // 2,8 s, Bartverteilung nach Volk und Geschlecht
        ("FelsfuellungTests", "Kartenskript felsen --fuellen", 1),                          // 6,7 s, Drachenfels mit Hügel und Schutthalde füllen
        ("FelsKartenskriptTests", "Kartenskript setzt eine Drachenfels", 1),                // 3,6 s, Drachenfels stempeln, streuen und laden
        ("FuellhausplanTests", "Am Partiebeginn wohnt dort niemand", 1),                     // 19,9 s unter Last (29.12.2026), jedes Füllhaus von Köln und Greybox überbauen
        ("GesundheitTests", "Etwa 15 % der Familienmitglieder erkranken", 1),               // 5,5 s, Erkrankungen über 60 Startwerte
        ("GleichheitTests", "Startwert", 4),                                                // 4,8–7,4 s, je drei Läufe mit Ländereinstellung und Ladepunkten
        ("GleichheitTests", "Würfeln um die Startplätze", 1),                               // 24 s (25.12.2026, im ganzen Lauf), drei Läufe mit je zwei Partien, einer mit Laden nach jedem Zug
        // Einzeln gemessen am 23.12.2026 bei voller NAS (Last 17–25, Median aus drei Starts samt Kartenladen; frei etwa ein Drittel davon)
        ("DauertestFundeTests", "Fund Brand", 1),                                           // 20,8 s
        ("DauertestFundeTests", "Fund Entwicklertod", 1),                                   // 15,8 s
        ("DauertestFundeTests", "Fund KI-Gedächtnis", 1),                                   // 17,2 s
        ("DoppelteStartnamenTests", "Startwert", 2),                                        // 20,5 und 21,1 s, Köln über ein Jahr, zweimal gerechnet
        ("DauertestTests", "Startzahl", 5),                                                  // je 2–7 s, zusammen 16 s (Cloud, 4 Kerne): Partien mit Zufallsbefehlen, zweimal gerechnet
        ("DauertestTests", "auf die nötigen Schritte gekürzt", 1),                           // 5 s, ein halbes Dutzend kurze Partien
        ("HeumarktPruefzielTests", "Durchfahrten zwischen Salzgasse", 1),                   // 14,8 s (27.12.2026), 64 gebuchte Durchfahrten und alle Fahrten zum Heumarkt im Bild
        ("HeumarktPruefzielTests", "Jedes Stück jeder Fahrt", 1),                           // 7,4 s (27.12.2026), alle Fahrten des Kerns mit Gegenproben
        ("HeumarktPruefzielTests", "Ein, zwei und drei Wagen", 1),                          // 12 s (27.12.2026), jede Karrenart von fünf Höfen, alle 5 cm ein Bild
        ("HofabstandTests", "nach dem Laden sucht der nächste Wagen", 1),                   // 4,1 s (28.12.2026), jede Karrenart speichern und laden
        ("HofabstandTests", "zwei Karren vom selben Betrieb, ganze Fahrt", 1),               // 6,6 s (28.12.2026), neun Paarungen, fünf Höfe, alle 5 cm ein Bild
        ("MarktbuchungFaelleTests", "20 Jahre", 4),                                       // rund 4 × 40 s, jede Buchung gegen alle anderen
        ("MarktbuchungFaelleTests", "Speichern und Laden mitten in einer Partie", 1),     // 12,6 s, drei Tage doppelt mit Prüfsummen
        ("MarktbuchungLadenTests", "Köln, drei Jahre", 1),                                // 8,3 s, Laden in jedem Abschnitt der Fahrten und an jedem Jahreswechsel
        ("MehrspielerGleichheitTests", "unter jeder Ländereinstellung", 1),                  // 4,2 s, dieselbe Partie mit Zufallsbefehlen unter fünf Ländereinstellungen
        ("GreyboxTests", "Bauorte – genau die gültigen Rasterstellen", 1),                  // 3,9 s, alle Rasterstellen gegen die vollständige Bauortsuche
        ("HaarStreifenTests", "20 Formen in drei Stufen", 1),                               // 1,2 s einzeln, 60 Bandnetze (aus main beibehalten)
        ("HafenAufschlagTests", "verkauft Silberringe", 1),                                 // 3,9 s, sechs Kölner Fahrten mit und ohne Aufschlag
        ("HausfarbeWappenTests", "Keine zwei Häuser in derselben Farbe", 1),                // 27,3 s, 25 Starts je Kombination aus Karte und KI-Zahl
        ("HauslageTests", "Köln", 3),                                                  // Partie, Menü und alle Neubauorte, je nach Filter einmal geteilt
        ("HauslageTests", "Greybox", 2),
        ("HauslageTests", "Messstadt", 2),
        ("HauslageTests", "Probestadt", 2),
        ("KapazitaetInHaeppchenTests", "nach je 40 zufälligen Änderungen", 1),              // 2,8 s, je 40 Änderungen in drei Städten
        ("KarrenbeiseiteTests", "findet jede der 108 Stellen", 1),                          // 4,5 s, Karren an der Ecke 37/−138 an 108 Stellen vorbei, 25.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KarrenFahrtTests", "zurück in greybox", 1),                                       // 4,5 s, Fahrprobe der Karren, vier Halte, 22.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KarrenFahrtTests", "zurück in koeln", 1),                                         // 13,9 s, Fahrprobe der Karren, drei Märkte mit 13 Halten, 22.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KarrenFahrtTests", "zurück in messstadt", 1),                                     // 15,7 s, Fahrprobe der Karren, vier Halte mit langen Wegen, 22.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KarrenZugpunktTests", "Auf keinem Weg", 1),                                       // 14 s, alle Fahrten in Köln über die Marktplätze, 24.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("BuchungsfahrtTests", "Bild und Karrenbahn", 1),                                   // 6,9 s, baut die Stadt Köln und alle Fahrten zum Heumarkt auf, 26.12.2026
        ("BuchungssperreTests", "erst gebucht, während einer ausparkt", 1),                  // rund 1.800 Läufe mit Gegenprobe, spät gebuchte Rückfahrt, 27.12.2026
        ("BuchungssperreTests", "schon sichtbaren Rückfahrt", 1),                           // Rückfahrt bei vier Jahresdauern gegen jeden Stellplatz, 27.12.2026
        ("BuchungssperreTests", "Bild für Bild", 1),                                        // baut Köln dreimal auf, Ausparken gegen Durchfahrt nach der Meldefolge des Spiels, 27.12.2026
        ("BuchungsleuteTests", null, 2),                                                    // 31 s und die verschobenen Kreuzungen, Leute vor gebuchten Wagen, je Kreuzung bis zu 380 Figuren, 27.12.2026
        ("KarrenZugpunktTests", "Auf allen Wegen zu den Stellplätzen", 1),                  // 11,2 s, Drehung je Bild auf allen Wegen zum Alten Markt, 24.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KarrenvorschauTests", "An der Ecke und an den Stellplätzen", 1),                  // 6 s, Figuren und Wagen am Kunibertswall mit und ohne Vorschau, 25.12.2026 auf dem Grafik-PC mit Idle-Priorität
        ("KiHafenStandortTests", "baut die KI am Rheinhafen", 1),                           // 5,4 s, Marktbauorte in zwei Kölner Partien belegen
        ("KiTuervorsorgeTests", "Speichern und Laden", 1),                                  // rund 5 s einzeln (25.12.2026), zweimal zwei Jahre mit Spielstand und Prüfsumme
        ("KirchenstartTests", "Kirchenstart: Spieler", 2),                                  // 6,6–7,0 s, je 100 Starts mit und ohne Prediger
        ("KlangUmgebungTests", "Umgebungsklänge: die Selbstprüfung", 2),                    // 13,7–14,7 s, Klang-Selbstprüfung mit und ohne Kurvenfehler
        ("KopfhautTests", "ist die Haut aus figuren/koepfe", 1),                            // 4,8 s einzeln (27.12.2026), 16 Kopfhäute mit 2048 Punkten Kante lesen und vergleichen
        ("ReliefrichtungTests", "Grünkanal aller Normalkarten", 1),                         // 11,6 s einzeln (29.12.2026), rund 220 Normalkarten entpacken und messen
        ("LogistikTests", "Normale Eskorte halbiert den Raub", 1),                          // 3,7 s, Raubstatistik über 300 Jahre
        ("PruefungInkrementellTests", "das Bett nach einem Weg oder einer Mauer", 1),       // 8,1 s, Geländebett Punkt für Punkt gegen Neuberechnung
        ("PruefungInkrementellTests", "ein halbes Netz der Startwege", 1),                  // 2,9 s, Teilnetz nach Boden- und Wegänderungen
        ("PruefungInkrementellTests", "Startwege in Häppchen Zahl für Zahl", 1),            // 5,6 s, Kölner Startwege je Runde zweimal rechnen
        ("PruefungInkrementellTests", "zufälligen Änderungen (auch mitten im Lauf)", 1),    // 28,0 s, volle Prüfung nach jeder zufälligen Änderung
        ("RivalenStadtmitteTests", "Der Weg einer Stelle", 1),                              // 5,4 s (24.12.2026), lädt Köln mit seinem Wegenetz
        ("RivalenStadtmitteTests", "Je schwerer, desto näher", 1),                          // 4,1 s (24.12.2026), sechs Kölner Partien gesetzt
        ("StartreihenfolgeTests", "Speichern und Laden nach jedem Schritt", 1),              // 18 s, zwei Partien mit Laden nach jedem Zug
        ("StartreihenfolgeTests", "Die Partie beginnt ohne Häuser", 1),                      // 12 s, zwölf Kölner Partien
        ("StartreihenfolgeTests", "Gleichstand – nur die Gleichen", 1),                      // 10 s, 80 Aufstellungen
        ("StartreihenfolgeTests", "Platz für alle", 1),                                      // 5 s, volle Häuserzahl auf vier Karten
        ("StartreihenfolgeBoteTests", "Aufgezeichnet vor dem ersten Wurf", 1),               // 6 s (unter Last bis 17 s), Aufzeichnen und Abspielen ab zwei Stellen
        ("StartreihenfolgeBoteTests", "Mit Verzögerung wirkt ein Befehl", 1),                // 3 s (unter Last bis 8 s), zwei Rechner im Gleichschritt
        ("StartprobeTests", "Eine Kopie spielt", 1),                                         // 12 s (unter Last bis 60 s), die Partie je Schritt speichern, laden und durchspielen
        ("StartwegpruefungTests", "ein Gebäude ohne Startplatz", 1),                        // 7,8 s einzeln, mehrfache Netzberechnung bei Ladefehlern
        ("WappenEindeutigTests", "gewürfelte Häuser tragen nie dasselbe Wappen", 1),        // 117,8 s, vier Karten mit je 200 Starts
        ("WappenKiZufallTests", "Greybox und Köln, 1 bis höchste KI-Zahl", 1),              // 66,2 s, jedes Spielerwappen bei jeder KI-Zahl auf zwei Karten
        ("WarenwahlHafenTests", null, 1),                                                   // 3,0 s einzeln (Cloud, 4 Kerne): Köln laden, Bauort am Hafen suchen
        ("ZufallsgegnerTests", "Die Farbe des Spielers ist vergeben", 1),                   // 6,3 s, 20 Starts mit wechselnden Spielerfarben
        ("ZufallsgegnerTests", "Ein Wappen aus „Erweitert“", 1),                            // 6,4 s, 20 Starts mit festem KI-Wappen
        ("ZufallsgegnerTests", "Eine ältere Karte mit festen Häusern", 1),                  // 8,6 s, neue und alte Karte über 200 Ticks vergleichen
        ("ZufallsgegnerTests", "Gleicher Startwert, gleiche Gegner", 1),                    // 3,4 s, Kölner Besetzungen für zwölf Startwerte vergleichen
        ("ZufallsgegnerTests", "Köln mit drei Gegnern", 1),                                 // 6,0 s, 25 Kölner Starts mit drei Gegnern
        ("ZufallsgegnerTests", "Namen – die Kölner Geschlechter", 1),                       // 13,7 s, Kölner Namen über 60 Startwerte
        ("ZufallsgegnerTests", "So viele Gegner wie gewählt", 1),                           // 2,8 s, alle Gegnerzahlen auf vier Karten
        ("ZufallsgegnerTests", "Umland-Startplätze – mit N Gegnern", 1),                    // 8,4 s, Umlandbetriebe für 15 Startwerte je Schwierigkeit
        ("ZwischenspeicherTests", "Bauorte in einer Greybox-Partie", 1),                    // 3,5 s, drei Jahre Bauorte mit und ohne Zwischenspeicher
        ("ZwischenspeicherTests", "Bauorte in einer Köln-Partie", 1),                       // 10,4 s, zwei Jahre Kölner Bauorte mit allen KI-Häusern
        ("ZwischenspeicherTests", "Karrennetz – die gemerkte", 1),                          // 3,0 s, gemerkte und neu gesuchte Karrenfahrten vergleichen
        ("ZwischenspeicherTests", "PlatzVerboten mit gemerkter Platzsuche", 1),             // 5,8 s, jede Rasterstelle mit und ohne Platzsuche
        ("BrandhilfeTests", "Laden vor Alarm", 1),                                    // zwei Spielstände und vier Prüfsummen
        ("BrandhilfeTests", "Entdeckung an Tagesgrenzen", 1),                         // Einzelstart mit Hausbrand
        ("MarktbrunnenLoeschwegTests", null, 2),                                       // einzeln 4,4 s für Köln und 5,7 s mit Laden (15.12.2026)
        ("BrandhilfeSpeicherTests", null, 3),                                        // Spielstände mit laufendem Brand und Vergleichslauf (16.12.2026)
        ("StandbodenTests", "Karren auf ihren Bahnen", 1),                           // alle Bahnen über den Heumarkt, 35 s (28.12.2026)
    };

    public static bool IstLangsam(Testfall test) =>
        Liste.Any(e => string.Equals(e.Klasse, test.Klasse, StringComparison.OrdinalIgnoreCase)
                       && (e.Test is null || Mustervergleich.Enthaelt(e.Test, test.Name)));
}
