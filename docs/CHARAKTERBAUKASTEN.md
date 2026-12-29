# Ein Charakterbaukasten für alle Figuren

**Die Regel:** Jede Person im Spiel wird aus denselben Dateien gebaut, egal wo man sie sieht: Editor, Porträt, Straße, Innenraum. Keine Stelle bringt eine eigene Figur, einen eigenen Kopf oder eine eigene Haut mit.

Der Nutzer am 27.12.2026:

> „dieser Charakterbaukasten soll einheitlich sein für alle Charaktere, die im Spiel herumlaufen. Ob das für das 3D-Porträt ist, ob das irgendwelche Passanten sind […], ob die in Innenräumen zu sehen sind […] Die sollen alle die gleichen Dateien verwenden.“

> „Wichtig dabei ist, dass du das jetzt auch feste dokumentierst in irgendwelchen Markdown-Dateien.“

## Entscheidungen

| Nr. | Der Nutzer hat entschieden (27.12.2026) |
|---|---|
| CB-1 | Bis der Baukasten steht, gibt es keine neuen Figuren-Extras. Nur Laufendes wird fertig. |
| CB-2 | In der Stadt sind alle 4 Gesichter je Volk und Geschlecht zu sehen, mit kleinen Unterschieden, wenn die Messung passt. Ork und Oger haben heute nur je zwei Köpfe, für sie geht das noch nicht. |
| CB-3 | Jeder Bürger behält sein Gesicht fest. Familie und Mitarbeiter sind draußen wiederzuerkennen. |
| CB-4 | Weit entfernte Figuren dürfen einfacher sein. Das Spiel berechnet sie aus denselben Dateien. |
| CB-5 | Im Entwicklerfenster gibt es eine Figurenschau: eine Person nebeneinander in Editor, Porträt, Raum, Stadt nah und Stadt fern. |
| BK-2 | Zwei Ausnahmen in den Sperren für die Bärte im Porträt: `HaarBartKopf.Ruhe.cs` lädt an 7 statt 3 Stellen aus `baerte/` (Hautschicht, Zopfteil, Ringtextur). Kern und Leder der Zöpfe von Bartzopf und Gabelbart haben gleiche Dreiecke, aber eine andere Form. |

## Wer benutzt heute was

Stand 27.12.2026 (`main` 009c94863). Alle Ordner liegen unter `game/assets/modelle/figuren/`, alle Skripte unter `game/scripts/`.

| Wo | Kopf | Körper | Stelle im Code |
|---|---|---|---|
| Charaktereditor (auch im Startmenü) | `koepfe/` (36 Köpfe) | `koerper/`, nur Mensch; die übrigen Völker zeigen nur den Kopf | `KopfVorschau.cs:269`, `Figurbueste.cs:16` |
| 3D-Porträt: Startmenü, Ladebild, Brautschau, Familie, Briefe und alle anderen Fenster | `koepfe/`; Kinder haben ein gemaltes Bild | keiner | `PortraetAnzeige.cs:213`; Ladebild `Hauptszene.Lade.cs:126`, Brautschau `FamilienAnzeige.cs:414` |
| Straße, einfache Leute (Mensch, Zwerg, Elb, Halbling) | **eigene Kopie** im Stadtkörper, daher ein Gesicht je Volk und Geschlecht | `koerper/` und `kleidung/`, darunter verborgen das Arbeitsmodell | `Stadtansicht.Koerper.cs:102`, `Stadtansicht.Einkleiden.cs:181`, `KleiderDatei.cs:13` |
| Dieselben Leute von fern | Kopie im Stadtkörper | vom Spiel aus `koerper/` und `kleidung/` berechnet (passt zu CB-4) | `Stadtansicht.Einkleiden.cs:121` und `:181` |
| Straße, alle anderen (Schürze, Last, manche Rollen und Kopfbedeckungen, Ork, Oger) | im Arbeitsmodell | Arbeitsmodell `probe/` | `Stadtansicht.Passantenprobe.cs:49`, Auswahl in `FigurenBaukasten.cs:106` |
| Alle anderen von fern, und jeder, dessen Stadtkleidung noch berechnet wird | im Arbeitsmodell | vom Spiel aus `probe/` berechnet | `Stadtansicht.Passantenprobe.cs:918` |
| Wohnstube, erwachsene Menschen im Sitzen und Stehen | Kopie im Stadtkörper | `koerper/` | `RaumfigurWahl.cs:16`, `Stadtansicht.Raumfiguren.cs` |
| Übrige Räume und Arbeiten | im Arbeitsmodell | `probe/` | `Stadtansicht.Baukasten.cs:59`, `Stadtansicht.Figuren.cs:183`, `Stadtansicht.Innenraeume.cs:1148` |
| Kinder | im Arbeitsmodell | `probe/`, verkleinert | `Stadtansicht.Baukasten.cs:47` |
| Geistlicher im Ahtnendom | `koepfe/` | Gewand als eigenes festes Netz `geistlicher.glb` (Halsrand noch aus `koerper/e_m1` kopiert); Unterarme aus `koerper/e_m1`, Hände aus `haende/` | `Stadtansicht.Domgeistlicher.cs:71`, `Stadtansicht.Domahtnisch.cs:55` und `:63` |
| Torwache | im Arbeitsmodell | `probe/`, nie der Stadtkörper (`innen: true`) | `Stadtansicht.Torwache.cs:271`, `Stadtansicht.Figuren.cs:183`, `Stadtansicht.Passantenprobe.cs:431` |
| Begleitschutz | im Arbeitsmodell | wie Torwache, dazu Rüstteile aus `geleit/` | `Stadtansicht.Begleitschutz.cs:64` und `:30` |
| Schatten im Fenster | keiner | keiner: der Shader zeichnet den Umriss nach den Figurenmaßen | `Stadtansicht.Fenstersilhouetten.cs:43` |

Die ganz alten Figuren `figur_<volk>.glb` sieht man nur noch, wenn das Arbeitsmodell fehlt oder mit `--passantenprobe=0` abgeschaltet ist (`Stadtansicht.Figuren.cs:183` und `:192`). Ihre Maße werden noch gebraucht.

## So soll es werden

- **Eine Person, ein Rezept.** Volk, Geschlecht, Gesicht, Haut, Haar, Bart, Kleidung und Verletzungen stehen an einer Stelle. Alle Ansichten lesen dasselbe Rezept.
- **Ein Bauweg.** Eine Stelle im Code setzt die Person zusammen. Editor, Porträt, Raum und Straße rufen sie auf.
- **Eine Datei je Bauteil.** Ein Kopf liegt einmal in `koepfe/`, ein Körper einmal in `koerper/`. Wer eine Haut verbessert, verbessert sie überall.
- **Einfacher nur aus der Ferne,** und dann vom Spiel aus denselben Dateien berechnet.

## Die Schritte

1. **Sperre.** Diese Regel und drei Tests, damit nichts Doppeltes dazukommt. Am Bild ändert sich nichts.
2. **Nur noch ein Kopf.** Der Stadtkörper nimmt den Kopf aus `koepfe/`. Probe mit der Menschenfrau, erst wenn Hals, Finger und Gesichtshaut fertig sind. Vorschlag, noch offen: dabei auch die gleichen kleinen Bilder in den Köpfen (Zunge, Schatten, leeres Relief) zu je einer Datei zusammenlegen.
3. **Eine Person überall gleich.** Jeder Bürger hat ein festes Gesicht (CB-2, CB-3).
4. **Körper im Porträt** für Zwerg, Elb und Halbling.
5. **Räume, Berufe, Kinder, Ork,** zuletzt Oger.
6. **Alte Figuren löschen,** erst nach dem Ja des Nutzers.

Für einen späteren Schritt vorgemerkt: Kern und Leder der Zöpfe (Bartzopf, Gabelbart) aus einer gemeinsamen Quelle bauen, dann fällt die Ausnahme aus BK-2 weg.

Dazu kommt die Figurenschau (CB-5). Schritte 2 bis 6 und die Figurenschau sind noch nicht begonnen.

## Die Sperre: Was tun, wenn ein Test rot ist?

Die Tests stehen in `tests/Reichsgilde.Core.Tests/`. Ihre Listen nennen, was es heute schon doppelt gibt. **Die Listen dürfen nur kürzer werden.** Verlängern nur mit Ja des Nutzers (folgt aus CB-1).

| Test | Rot heißt | Was tun |
|---|---|---|
| `FigurenLadestellenTests` | Eine neue Stelle lädt Figurendateien, oder außerhalb von `figuren/` liegt eine Figur. | Die Figur über den vorhandenen Bauweg holen. |
| `KopfhautTests` | Der Kopf am Stadtkörper hat eine andere Haut als in `koepfe/`. | Die Haut auch in den Stadtkörper übertragen. Alte Haut hat noch `m_m1`; besser werden dürfen sie immer. |
| `FigurenDoppelteTests` | Eine Datei, ein Netz oder ein Bild liegt zweimal unter `figuren/`. | Die vorhandene Datei benutzen. |

Der Ladestellen-Test nennt zu jeder neuen Stelle die Zeile im Code und den gefundenen Text. Meldet ein Test „nicht mehr benutzt“, ist das gut: die genannte Zeile löschen oder ihre Zahl senken. Ist eine Stelle nur umgezogen, die alte Zeile durch die neue ersetzen.

Grenze: Wer einen Dateinamen mitten im Wort zerlegt und über mehrere Variablen zusammensetzt, wird nicht gefunden. Lädt eine Datei dieselbe Figur ein zweites Mal über denselben Wert, zählt das nicht, denn es ist keine neue Figurenquelle. Der Test schützt vor Versehen, nicht vor Absicht.
