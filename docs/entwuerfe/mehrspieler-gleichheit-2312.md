# Mehrspieler: Wodurch zwei Rechner auseinanderlaufen könnten (23.12.2026)

Prüfung des Kerns (`src/Reichsgilde.Core`) und der Stellen in `game/scripts`, die ihn aufrufen. Geprüft auf main a94f23d1 + Zweig `kern/dauertest-cloud` + diesem Zweig, unter Linux x64 mit .NET 8.0.134. Das Spiel selbst (Godot) lief dabei nicht; alles über die Oberfläche ist aus dem Quelltext gelesen, wo es nicht anders dasteht. Windows prüft erst der CI-Job „Gleichheit Linux/Windows“. Am Ende alle 2.905 Tests seriell ohne Fehler.

**Kurz:** Der Kern rechnet gleich. 316 Partien mit drei bzw. acht Häusern von Menschen (1.204 Spieljahre, 397.906 Zufallsbefehle, 4.062 × gespeichert und geladen; die Hälfte davon nach den Behebungen) liefen ohne Abweichung, ebenso 1.000 verschiedene Abfragen dazwischen und sechs Ländereinstellungen. Gefunden und behoben sind fünf Stellen am Rand. Was fehlt, liegt fast alles **zwischen** Oberfläche, Takt und Kern: Pause, Spielende und Entwicklerschalter wirken noch nur auf dem eigenen Rechner.

Schwere: **hoch** = zwei Rechner laufen im gewöhnlichen Spiel auseinander, oder ein Spieler könnte für ein fremdes Haus handeln · **mittel** = nur in besonderer Lage, oder das Ziel eines Befehls stimmt nicht · **niedrig** = Vorsorge. „Belegt“ heißt: ein Test oder Versuch zeigt es.

## Befunde

| Nr. | Schwere | Stelle | Ablauf | Folge | Vorschlag | Belegt? | Stand |
|---|---|---|---|---|---|---|---|
| 1 | hoch | `game/scripts/Hauptszene.cs:1257` und `:1263`, `Simulation.cs:264` (`Beenden`) | Das Haus eines Spielers geht bankrott oder erlischt. Nur sein Rechner ruft mitten in der Minute `Beenden`. | Bei ihm steht die Partie, bei den anderen läuft sie. Im Versuch auseinander ab 1403, 04:00. | Im Mehrspieler nicht `Beenden`, sondern zuschauen; der Kern weiß schon, dass das Haus nicht mehr aktiv ist. Umfang mittel (mit Zuschauer-Modus). | belegt (Versuch mit zwei Menschen) | **behoben** 28.12.2026: Der Kern beendet die Partie erst mit dem letzten Menschen |
| 2 | hoch | `Befehlsbote.cs:68` und `:83` (`SofortWennZeitSteht`), dazu `Hauptszene.cs:450`, `:1216`, `:1535`, `Hauptszene.Ratssitzung.cs:73` | Ein Spieler hält bei sich an (Leertaste, Spielmenü; am Jahresende hält der Bericht gerade dann an, wenn die Verzögerung über 0 ist) und gibt einen Befehl. | Der Befehl wirkt bei ihm sofort, bei den anderen erst zwei Minuten später. Danach hat sogar der Zufall einen anderen Stand. | Im Mehrspieler `SofortWennZeitSteht = false`; Pause und Tempo als gemeinsamer Zug des Gastgebers; Zeile 450 und Ratssitzung 73 fallen weg. Umfang mittel. | belegt (Versuch: `KarrenKaufen` in der Pause) | offen |
| 3 | hoch | `Hauptszene.cs:1333` (`Aktualisieren(delta)`), `Taktgeber.cs:44`, `Befehlsbote.cs:102` | Jeder Rechner macht aus seiner eigenen Bildzeit Spielminuten, bei Rucklern verwirft er welche. Der Ziel-Tick eines Befehls entsteht aus der eigenen Uhr. | Die Rechner stehen auf verschiedenen Minuten; Befehle kommen zu spät (`Empfangen` wirft dann). | Zugtakt des Gastgebers: niemand rechnet über die bestätigte Minute hinaus (Vorschlag M3 im Archiv). Umfang groß. | aus dem Code | offen (M3) |
| 4 | hoch | `Befehlsbote.cs:152` (`Empfangen`), `:102` (`Einreihen`) | Der Kern prüft, ob ein Betrieb dem Absender gehört – aber nicht, **wer** der Absender ist. Ein Befehl vom Netz darf jede Hausnummer tragen, auch die eines KI-Hauses, und das Merkmal „sofort“. | Ein veränderter Rechner könnte für ein fremdes Haus handeln. Kein Auseinanderlaufen, alle rechnen dasselbe. | Feste Liste Spielerplatz → Haus; der Gastgeber prüft jeden Befehl dagegen und verwirft „sofort“ und Entwicklerbefehle. Umfang klein, sobald es Plätze gibt. | belegt (Befehl für ein KI-Haus wirkte) | offen |
| 5 | hoch | `Partieaufbau.cs:124` und `:194`, `Speicherstand.cs:45` | Neue Partien und Spielstände kennen genau einen Menschen (Name, Wappen, Züge, Platzwahl, `Spielerkonto`). | Eine Partie zu mehreren lässt sich nicht aufstellen. | Liste von Menschen im Aufbau, Plätze in der Lobby statt im Spielstand. Umfang groß. | aus dem Code | **behoben** 28.12.2026 |
| 6 | hoch | alle Ereignisse des Kerns, z. B. `Stadtwirtschaft.cs:75` | Eine Tafel wirft einen Fehler, während der Kern eine Meldung verschickt. | Die Minute brach halb gerechnet ab und lief beim nächsten Bild noch einmal, nur auf diesem Rechner. Auseinander schon am ersten Morgen (08:58). | Fehler auffangen, zu Ende rechnen, danach weitergeben. | belegt (Test) | **behoben** |
| 7 | mittel | `Hauptszene.Entwickler.cs:16`, `Simulation.cs:188` | Der Haken „Entwickler-Optionen“ steht in den Einstellungen jedes Rechners; die Oberfläche setzt damit die Sperre im Kern. | Verschiedene Prüfsummen von der ersten Minute an; Entwicklerbefehle wirken nur bei einem Teil der Rechner. | Im Mehrspieler immer aus, besser: Teil der Partie-Einstellungen. Umfang klein. | belegt (Prüfsumme) | offen |
| 8 | mittel | `Stadtwirtschaft.cs:495` (`EinwohnerZaehlen`) | Ein Haus entlässt in der Pause die letzte Kraft, in derselben Minute wird gespeichert und geladen. | Die geladene Partie rechnet sofort mit weniger Einwohnern (Faktor 1 gegen 0,875), das Original erst ab dem nächsten Tick: andere Preise. Trifft nur Befehle zwischen zwei Ticks. | Nach jedem Befehl außerhalb eines Ticks zählen – ändert Preise innerhalb der Minute, darum Entscheidung nötig. Entfällt, wenn es im Mehrspieler keine Sofort-Befehle gibt (Nr. 2). Umfang klein. | belegt (steht schon in `kern.md`) | **behoben** 28.12.2026 |
| 9 | mittel | `Stadtwirtschaft.cs:505` (`KontoEroeffnen`) | Zwei Spieler wählen denselben Familiennamen. Befehle nennen Häuser beim Namen (`Anklagen`, `Einbrechen`, `KreditAufnehmen` …), der Kern nimmt das erste. | Taten treffen das falsche Haus, auf allen Rechnern gleich. Betriebsnamen prüft der Kern, Hausnamen nicht. | Lobby vergibt jeden Namen nur einmal, der Kern lehnt doppelte ab. Umfang klein. | aus dem Code | **behoben** 28.12.2026 |
| 10 | mittel | `Befehle.cs:235` und die übrigen Karrenbefehle | Sie nennen den Karren nach seiner Stelle in der Liste. Verkauft jemand einen Karren und klickt vor dem Ziel-Tick noch einmal, ist die Liste schon kürzer. | Der zweite Befehl trifft den nächsten Karren. Überall gleich, aber nicht, was der Spieler wollte. | Karren mit fester Nummer oder Namen ansprechen, wie die Arbeiter. Umfang mittel (Befehle, Oberfläche, KI). | vermutet, nicht nachgestellt | offen |
| 11 | mittel | `Stadtkasse.cs:48` | Einnahmen und Ausgaben wurden in der Reihenfolge der Buchungen summiert, nach dem Laden in der des Spielstands. | In 88 von 200 gewürfelten Büchern wich die letzte Stelle ab; die KI rechnet damit (`HaushaltMit`). In einer Partie über acht Jahre kam es nicht vor. | Feste Reihenfolge. | belegt (Test) | **behoben** |
| 12 | mittel | `Simulation.cs:171`, `Speicherung.cs` | Die Oberfläche speichert im Ereignis `JahrBeendet`; die Siegbedingung prüfte der Kern erst danach. | Der selbsttätige Spielstand am Endjahr lief geladen ein ganzes Jahr weiter. Betraf auch das Einzelspiel. | Das Ende steht vor dem Ereignis fest und kommt in den Spielstand. | belegt (Test) | **behoben** |
| 13 | mittel | `Bauwesen.cs:982` und vier weitere Dateien | Sechs Textvergleiche hingen an der Ländereinstellung. | Mit tschechischem System hieß eine neue Werkstatt „an der Erzbischof“ statt „am Erzbischof“; Befehle nennen Betriebe beim Namen. | Vergleich nach Zeichenwerten; ein Test durchsucht den Kern. | belegt (Test) | **behoben** |
| 14 | niedrig | `Befehlsbote.cs:102` | Ein wartender Befehl hielt dieselbe Mengenliste wie die Tafel. | Ein weiterer Klick hätte ihn nur auf dem eigenen Rechner geändert. Die heutigen Tafeln geben Kopien ab. | Der Bote macht selbst eine Kopie. | belegt (Test) | **behoben** |
| 15 | niedrig | `Befehlsbote.cs:253` | Zwei Häuser wollen im selben Tick denselben Platz oder dieselbe Liegenschaft. | Immer gewinnt die kleinere Hausnummer. Gleich auf allen Rechnern, aber ungerecht. | Reihenfolge je Tick aus dem Startwert mischen, wie bei den Karren am Markt. Umfang klein. | aus dem Code | offen |
| 16 | niedrig | `Betrieb.cs:789`, `Stadtwirtschaft.cs:520`, `:650`, `:883`, `Karren.cs:164` | Einiges, was den Zustand ändert, ist öffentlich (`KarrenKaufen` ohne Bezahlen, `KiAnmelden`, `StatutAendern`, `Eskorte`, `AktionspunkteJeRunde`). | Heute ruft es die Oberfläche nirgends auf; ein Versehen fiele nicht auf. | `internal` machen. Umfang klein. | belegt (Durchsicht aller Zugriffe mit dem Compiler) | **behoben** 28.12.2026 |
| 17 | niedrig | `Hauptszene.Ratssitzung.cs:262` und `:283`, `EntwicklerAnzeige.cs:278` | Startoptionen des Klicktests schicken Befehle für fremde Häuser, das Entwicklerfenster spult vor. | Nur Entwicklung; im Mehrspieler liefe der Rechner davon. | Im Mehrspieler sperren. Umfang klein. | aus dem Code | offen |
| 18 | niedrig | `Zufallsquelle.cs:28`, `Wetterplan.cs:70` | Der Zufall ist der von .NET mit Startwert, das Wetter rechnet mit `float`. | Unter Windows und Linux x64 mit derselben Laufzeit gleich. Eine andere .NET-Fassung oder ein ARM-Rechner (Mac) ist nicht geprüft. | Alle spielen dieselbe Fassung des Spiels; vor einer Mac-Fassung den Gleichheitstest dort laufen lassen. | vermutet | offen |

Offen (28.12.2026): hoch 3, mittel 2, niedrig 3. Behoben: 10 (hoch 3, mittel 5, niedrig 2).

## Was geprüft wurde und in Ordnung ist

| Bereich | Wie geprüft | Ergebnis |
|---|---|---|
| Mathematik | Suche im ganzen Kern, `DetMatheTests` | Kein verbotener Aufruf. FMA setzt .NET 8 nicht von selbst ein. |
| Reihenfolge aus `Dictionary` und `HashSet` | Alle Schleifen und Abfragen darüber mit dem Compiler ausgelesen, jedes Feld mit `Remove` angesehen | Nur Nr. 11. Alles andere ist beim Rechnen oder Speichern geordnet oder hängt nicht an der Reihenfolge. |
| Sortieren | Ebenso | Kein Text ohne `StringComparer.Ordinal` sortiert. |
| Uhrzeit, Threads, statischer Zustand | Suche | `DateTime.Now` nur als Speicherzeit (nicht in der Prüfsumme). Der einzige veränderliche statische Wert wird im selben Zug zurückgesetzt. |
| Zwischenspeicher | Zweite und dritte Partie auf derselben Karte gegen eine frische (Greybox und Köln, je 1.500 Minuten) | gleich |
| Abfragen | Rund 1.000 öffentliche Abfragen per Reflexion zwischen den Minuten, auch vor der ersten; Greybox, Köln, Messstadt | Keine ändert etwas, keine verbraucht Zufall. |
| Oberfläche | Alle Schreibzugriffe aus `game/scripts` auf Klassen des Kerns ausgelesen | Außer Takt, `EntwicklerErlaubt`, `Beenden` und Vorspulen geht alles über den Befehlsboten. |
| Ländereinstellung | Dieselben Befehle unter Deutsch, Türkisch, Schwedisch, Persisch, Arabisch, Thailändisch | gleich, bis auf Nr. 13 (Tschechisch) |
| Mehrere Menschen | Dauertest mit drei und acht Menschen, 316 Partien | keine Abweichung; Fragen, Stimmen und Meldungen gelten je Haus |
| Fremde Häuser | Rund 72.000 Befehle eines Hauses mit den Angaben eines anderen | Keiner änderte Konto, Betriebe, Familie oder offene Fragen des anderen, außer wo es so gedacht ist (Kredit). Schiffe kamen dabei nicht vor, der Schiffshandel ruht. |

## Was vor dem Netzwerk fertig sein muss

1. **Ein gemeinsamer Takt** (Nr. 3): Der Gastgeber gibt Züge vor, niemand rechnet weiter. Pause und Tempo gehören zum Zug (Nr. 2).
2. **Keine Sofort-Befehle mehr** (Nr. 2, 8): `SofortWennZeitSteht` aus, die Regel für Befehle in der Pause steht fest.
3. **Partieaufbau für mehrere Menschen** (Nr. 5) mit eindeutigen Hausnamen (Nr. 9) und der Regel „alle wählen ihren Platz, dann beginnt die Zeit“.
4. **Spielerplätze** (Nr. 4): Wer spielt welches Haus? Der Gastgeber prüft jeden Befehl dagegen. Was geschieht mit dem Haus, wenn jemand die Verbindung verliert (KI übernimmt, Zeit steht)?
5. **Bankrott und Erlöschen eines Menschen** (Nr. 1): zuschauen statt die Partie beenden.
6. **Entwicklerschalter und Vorspulen aus** (Nr. 7, 17).
7. **Gleiche Grundlage prüfen**, bevor die Partie beginnt: Fassung des Spiels, `wirtschaft.json`, Karte und Gebäudekatalog als Prüfsumme vergleichen.
8. **Vergleich im Lauf**: Prüfsumme etwa einmal je Spielstunde. Sie kostet 9 ms (Greybox, vier Häuser) bis 17 ms (Köln, acht Häuser), ohne Daten und Karte 4 bis 7 ms. Bei Abweichung den Spielstand des Gastgebers laden: 1 bis 1,6 MB, 0,2 bis 0,4 s.

Gut dazu, aber nicht nötig: Nr. 10, 15 und 16.

Empfohlene Reihenfolge: 1 und 2 zusammen (Entscheidung zur Pause im Mehrspieler steht noch aus), dann 3 bis 5, der Rest nebenbei.

## Nachstellen

```bash
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- --klasse=MehrspielerGleichheitTests
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen dauertest 80 4 --ab=3001 --menschen=3
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen dauertest 80 4 --ab=8001 --menschen=8
```

Die Versuche zu Nr. 1, 2, 4, 7 und 8 waren Wegwerf-Tests und liegen nicht im Repository: Sie zeigten einen Zustand, der sich mit der Behebung ändert.
