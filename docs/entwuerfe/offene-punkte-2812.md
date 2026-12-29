# Offene Punkte, Stand 28.12.2026

In der Liste vom 27.12. ([offene-punkte-2712.md](offene-punkte-2712.md)) waren 341 Einträge nur gelesen. Sie sind heute einzeln an Code, Karten, Daten und Historie auf `main` 2af19b2f angesehen worden. Das Spiel lief dabei nicht. Code wurde nicht geändert.

| Ergebnis | Anzahl |
|---|---:|
| erledigt | 1 |
| gegenstandslos | 0 |
| doppelt | 1 |
| weiter offen | 227 |
| nur im Spiel prüfbar | 71 |
| wartet auf dich | 38 |
| ungeprüft | 3 |
| **zusammen** | **341** |

- **Gegengeprüft:** Der Prüfer hat alle 12 Streichungen und Kürzungen bestätigt und 16 Einträge als Stichprobe geprüft. Den neuen Text von M14 hat er beanstandet; er ist berichtigt.
- **Gestrichen:** 2 Einträge ganz (K23, M13).
- **Gekürzt:** 10 Einträge (K1, K33, D17, D104, D107, D115, D189, D241, D273, M14). Bei ihnen ist nur ein Teil gestrichen, der Rest steht weiter. In der Tabelle tragen sie „gekürzt“.
- **Belege sind oft schwach:** Bei vielen Einträgen wurde nur eine Fundstelle im Code oder in einer Datei angesehen, die keine Behebung zeigt. Das beweist nicht, dass der Fehler noch auftritt. Messwerte wurden meist nicht nachgemessen, Bilder nicht beurteilt. „Nur im Spiel prüfbar“ heißt, dass erst ein Bild, Ton oder Lauf Klarheit bringt, auch wenn die Datei seither geändert wurde.
- **Ungeprüft:** D305 und D308 brauchen eine Rechnung in Blender, K87 einen Lauf des Kerns. Beides gibt es hier nicht.
- **Nicht in dieser Liste:** Seit dem 27.12. sind in den Bereichsdateien 38 Zeilen neu oder neu gefasst. Sie sind nicht bewertet.
- **In Arbeit** (anderer Branch, nicht gestrichen): K105. Der Anfang des Mehrspielers ist Teil desselben Pakets wie der Nachtrag unten (K2, K22, K25, K61, K94, K97, K102); die Pausenregeln (K3) sind darin nicht gebaut.
- **Nachtrag 28.12. (PR #744):** Nach der Prüfung erledigt, am Code belegt: D404, D443, D279, D433, D434, D46, K40, K107, O11, O40, O52, O53, O56, M17, M31. Dazu D402, D403 und D432, am 28.12. gebaut und im Klicktest gesehen. Teilweise erledigt: K111 (Stückzahlen teils noch ohne `Zahlenformat`, `Karren.AuftragAnnehmen` lädt in Auftragsreihenfolge), D317 (Blätter im Vorladen, Ladezeit nicht gemessen) und D113 (`materialarten.json` ergänzt; im Bild erst nach Neuexport von `alchimist_innen.glb`, `parfumeur_innen.glb`, `wirt_innen.glb` und `prediger_innen.glb`). Aus dem Mehrspieler-Anfang: K94 erledigt; K2, K22, K25, K61, K97 und K102 nur teilweise (Stand in den Zeilen unten). D394 bleibt offen. Die Zahlen oben gelten für `main` 2af19b2f.

## Die 20 wichtigsten offenen Punkte

Die Auswahl beruht auf der Liste vom 27.12. und ist mit den Ergebnissen vom 28.12. abgeglichen: Keiner der Einträge ist gestrichen oder gekürzt. Die meisten gehören nicht zu den 341; bei ihnen wurde nur nachgesehen, dass der Eintrag noch dasteht, nicht ob er noch zutrifft. Die 38 seit dem 27.12. neuen Zeilen sind nicht bewertet und könnten Wichtiges enthalten.

| Nr. | Punkt | Größe | Einträge |
|---:|---|---|---|
| 1 | Ein Baukasten für alle Figuren (drinnen und bei der Arbeit noch alte Figuren) | groß | D427, D365 |
| 2 | Partie für mehrere Menschen (**Anfang gebaut 28.12.**; offen: Takt, Verbindung, Lobby) | groß | K22, K25, K97, K102, K3 |
| 3 | Oberfläche „Zunftlade“: Hauptmenü, Ladebild, viele Tafeln noch alt | groß | O5, O49, O51 |
| 4 | Gespräche der Passanten (wartet auf deine Antworten) | groß | S20 |
| 5 | Möbel für die übrigen Stuben | groß | M1 |
| 6 | Hauben und Gugeln für alle Völker | mittel | D359, D360, D364 |
| 7 | Neues Barett | mittel | D366 |
| 8 | Stocken nach Laden und Einzug | mittel | D358, D400, D426, D435 |
| 9 | erledigt (28.12.): Alle Häuser entstehen beim Einzug auf einmal | mittel | D432 |
| 10 | Prüfung der letzten Behebungen am PC | mittel | D375 |
| 11 | Hinken auf der Straße sichtbar machen | mittel | D369, D368 |
| 12 | Zugefrorener Fluss und Schlamm im Bild | mittel | D175 |
| 13 | Geräusche an Ort und Stelle (Hafen, übrige Werkstätten) | mittel | S2 |
| 14 | Geldleiher verdient noch zu viel (**in Arbeit**) | mittel | K105 |
| 15 | Eigene Karten gehen beim Speichern leicht verloren (**erledigt 28.12.**) | mittel | D433 |
| 16 | Hände greifen Laterne, Fackel und Blasebalg nicht (Zwerge und Halblinge haben seit dem 27.12. getrennte Finger; dass die Hand zugreift, ist nicht belegt) | mittel | D441, D413 |
| 17 | erledigt (28.12.): Ruß nach einem Brand unvollständig | mittel | D402, D403 |
| 18 | Karren parken nur am Alten Markt | mittel | D446 |
| 19 | Großer Pferdekarren streift das Stadttor | klein | D406 |
| 20 | Klappbrücke und Würfeltisch ohne Ton (Aufnahmen fehlen) | klein | D272, S29 |

## Schnell zu erledigen ohne Entscheidung

| Nr. | Was zu tun ist | Bereich |
|---|---|---|
| D46 | erledigt (28.12.): Grund für gesperrte Lohnstufe und Prämie als Zeile zeigen (`PersonalAnzeige.cs`, Zeile 128 bis 140) | oberflaeche |
| D113 | teilweise erledigt (28.12.): „Ziegelmauer“ in `materialarten.json` eintragen, damit die Öfen Mauerstruktur bekommen; offen: Neuexport der vier Innenraum-Modelle | darstellung |
| D434 | erledigt (28.12.): Die sieben Wimpelstangen den Wegen als Hindernis geben | darstellung |
| K40 | erledigt (28.12.): Beim Ändern einer berechneten Bauzone das Merkmal „berechnet“ löschen (Empfehlung im Eintrag) | kern |
| L20 | Deutzer Nordtor: Weg und Tor um 5 cm zusammenlegen, beim nächsten Neubau der Karte | leveldesign |

Am 28.12. erledigt (PR #744): D46, D434, K40, K94, D404, D443, D279, K107, O40, O53, O56, O11, O52, M31, M17; von K111 bleiben das `Zahlenformat` der Stückzahlen und die Ladereihenfolge in `Karren.AuftragAnnehmen` (folgt noch dem Auftrag, siehe `docs/bereiche/kern.md`). D113 ist nur teilweise erledigt: wirkt erst nach dem Neuexport von `alchimist_innen.glb`, `parfumeur_innen.glb`, `wirt_innen.glb` und `prediger_innen.glb` (siehe `docs/bereiche/modelle.md`). Vom Mehrspieler sind K2, K22, K25, K61, K97 und K102 nur teilweise erledigt. D394 ist offen und größer als gedacht (siehe `docs/bereiche/darstellung.md`).

## Fragen an den Nutzer

Die Empfehlungen stammen aus den Einträgen oder sind Vorschläge von infra.

| Nr. | Frage | Beispiel | Empfehlung |
|---|---|---|---|
| D175 | Darf der Rhein im strengen Winter für einige Stunden ganz zufrieren? | Das Spiel meldet „zugefroren“, im Bild fließt er weiter | Ja, nur diese Stunden; erst den Schlamm bauen |
| S20 | Wie derb und wie viel sollen die Passanten reden? | Zwei Marktfrauen zanken über den Brotpreis | Die sechs Empfehlungen in `docs/ton/gespraeche-stil.md`, Abschnitt 10 |
| K109 | Was tut der Karren mit Ware, die nicht ins Lager passt? | 20 Säcke geladen, Platz für 12 | So lassen: abladen, sobald Platz ist, sonst verkaufen |
| S3, S7, S21, S24 | Wann hörst du Klänge, Regen und Musik an? | Alles ist nur gemessen, nie gehört | Ein Durchgang im Spiel, dann eine Liste der Störenden |
| K106 | Ein Messspieler, der nachlässig spielt? | Er kauft Zutaten spät und lässt Plätze leer | Ja, sonst weiß niemand, wie es Anfängern geht |
| K17 | Dürfen die ersten Jahre mit Anfängern schwerer sein? | Schmied nach 5 Jahren 4.990 statt 6.833 Gulden | Ja, nach 20 Jahren ist es gleich |
| K10 | Ziel für Arbeiter mit Statut C ändern oder sie stärken? | Der Geselle bleibt die beste Kraft | Ziel anpassen, mit der nächsten Balancing-Runde |
| K20 | Elben liegen 5 % zurück. Haushalt billiger? | 150 Gulden gegen 50 beim Menschen | Vorerst nein |
| K34 | Wirt verliert durch die Jahreszeiten 4 bis 7 %. Hinnehmen? | Im Winter schenkt er weniger aus | Ja, bis zur nächsten Balancing-Runde |
| K37 | Soll dein Verwalter Wintervorrat anlegen? | Gerste im Herbst bis ans Lagerlimit | Nein, das bleibt Handel von Hand |
| K70, K71 | Kartenregeln zum Start so lassen? | Karte ohne Startbelegung ist ein Fehler; Startwege streuen weit | Hinweis statt Fehler; Startwege erst neu messen |
| K74, K76 | Namen: neutrale Flurnamen für Gruben? Stadtgeschlechter zuerst? | „Grube Overstolz“ gehört plötzlich einem anderen Haus | Flurnamen ja; Geschlechter gemischt lassen |
| K42, K92 | Kleine Restflächen und weniger Füllhäuser? | 20 freie Felder bleiben Garten | Beides so lassen |
| O43 | Briefe stehen im Hinterzimmer und als Entscheidungsbrief. Im Buch nur verweisen? | Dieselbe Erpressung zweimal mit „Zahlen“ | Ja |
| D351 | Absatz „Im Innern“ zum Kölner Dom freigeben? | Steht in `docs/WELT.md`, Zeile 72 | Lesen und freigeben |
| D215, D25 | Relief auf Stufe Niedrig? Fensterglas bei Tag leuchtend? | Laptop mit schwacher Grafik; helle Scheiben mittags | Beides nein |
| D230 | Butzenscheiben im einfachen Haus behalten? | Damals eher Läden oder Pergament | In Stufe 1 behalten, größere Fenster in 2 und 3 |
| D283, D300, D309 | Häuser: heller Behang bei Blau, Treppengiebel nur vorn, wenig Efeu? | Behang wirkt grau statt blau | Im Spiel ansehen, sonst so lassen |
| D387, D397 | Säulenkerzen in anderen Domen? Nebentor der Schmiede als Bogentor? | Katholischer Dom ohne die Kerzen der Ahtnen | Erst Bildzeit messen; Tor so lassen |
| D339, D410, M3, M5 | Alte Dateien löschen (25 alte Blätter, rund 255 MB)? | Sie werden im Spiel nicht geladen | Stadtpalais, Stadthof und Gerüst ja, Blätter erst später |

## Vollständige Tabelle

### Am 28.12. einzeln geprüft (die 341 bisher nur gelesenen)

Spalte „Gestrichen“: „ganz“ heißt aus `docs/bereiche/<bereich>.md` unter „Offen“ entfernt, „gekürzt“ heißt nur ein Teil des Eintrags entfernt, der Rest steht weiter. Zeilenangaben im Beleg gelten für `main` 2af19b2f.


#### Darstellung

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| D6 | weiter offen | nein | (Passanten-Kollision) Rest (Messung unter Entscheidung „Passanten gehen nicht durch Häuser und Mauern“): Berührungen von … | Restberührungen auf dem Marktpflaster; game/scripts/Stadtansicht.Gassennetz.cs, keine neue Messung belegt |
| D7 | wartet auf den Nutzer | nein | (Pferd, Nutzerfrage) Der Fesselbehang des neuen Pferds ist nur ein weicher, hellerer Verlauf in der Textur (keine … | Fesselbehang so lassen oder nicht |
| D9 | weiter offen | nein | (Boden) Stempel in der Kartenwerkstatt (dort fehlen Höfe, Wege und Restflächen-Untergründe, die Modelle haben keine Platte … | in game/scripts/*Kartenwerkstatt* kein Bodenstempel-Werkzeug (nur Felsstempel, Stadtansicht.Kartenwerkstatt.Felsen.cs) |
| D12 | weiter offen | nein | (Pixel-Look) Das Eigenfarbenbild (zweite Zeichnung der Welt, früher Beleuchtungsbild) kostet rund ein Drittel; billiger … | game/scripts/Stadtansicht.Pixellook.cs:18 Eigenfarbenbild weiter zweiter Durchgang |
| D13 | weiter offen | nein | (Pixel-Look) Freie Kamera hinkt der Anzeige ein Bild nach (sie läuft nach dem Spiegeln); beim Zoomen mit Tween (Kamerafahrt) … | game/scripts/Stadtansicht.FreieKamera.cs:8 freie Kamera vorhanden; Nachhinken nicht geprüft |
| D14 | weiter offen | nein | (Pixel-Look) Hoher Lichtwechsel (Blitz, Fackeln) nicht gesondert abgestimmt; Lichtskala nach Tageslicht grob geeicht (Boden … | game/scripts/Stadtansicht.Pixellook.cs:454 feste Lichtskala 0,34 |
| D17 | weiter offen | gekürzt | (Wirt) Gäste setzen sich ohne Weg: Sie sind einfach da oder nicht (ein- und ausgeblendet, wenn sich die Zahl ändert). Gehen … | Teil gegenstandslos: Schänke arbeitet 8–22 Uhr (game/daten/wirtschaft.json:1105, Stadtansicht.cs:954, Innenmodell.cs:977); Rest: Gäste ohne Weg |
| D18 | weiter offen | nein | (Wirt) Gäste in der Küche und am Hoftor (Lieferanten), Gäste, die sich unterhalten oder würfeln (Würfeltisch: die Gäste … | Stadtansicht.Innengaeste.cs:71 nur Sitzplätze; Würfelspiel des Spielers ist kein Gästewürfeln |
| D21 | weiter offen | nein | Fahnen im Shader: Ausschlag in der Ferne ausblenden, falls es bei Zoom ganz heraus flimmert; die Shaderzeit springt einmal … | game/assets/shader/fahne.gdshader ohne Ausblenden; kein time_rollover in project.godot |
| D23 | nur im Spiel prüfbar | nein | Schatten auf einer echten Grafikkarte: Schattenakne bei sehr flacher Sonne (05:30, 19:50) und am Rand ganz herausgezoomt … | Schatten auf echter Grafikkarte ansehen (game/scripts/Stadtansicht.Licht.cs:510) |
| D24 | wartet auf den Nutzer | nein | Bloom: ob 50 % auf einem hellen Bildschirm noch dezent wirkt (Bilder/s gemessen in PR #169) | Bloom 50 % |
| D25 | wartet auf den Nutzer | nein | Das Fensterglas der Raumansicht leuchtet bei Tag nicht nach (blauer Himmel, Emission unter 1,0): Soll es das, müsste die … | Fensterglas bei Tag leuchten lassen |
| D26 | weiter offen | nein | Bloom für die Tafeln und das Menü ist nicht vorgesehen (Glow wirkt nur auf die 3D-Ansicht); sollte später eine Lichtquelle … | Glow nur in der 3D-Ansicht (spätere Idee) |
| D27 | weiter offen | nein | Karren haben keine eigene Klickfläche und Hervorhebung (es gab sie vorher auch nicht); anklickbar ist der Betrieb. Wer einen … | game/scripts/Stadtansicht.Karren.cs ohne Klickfläche für Karren |
| D28 | nur im Spiel prüfbar | nein | Zeichenaufrufe der Umlandbetriebe nach der Materialzusammenlegung (#147, 5–12 statt 18–31 Materialien je Modell) auf einer … | Zeichenaufrufe auf echter Grafikkarte messen (game/scripts/Stadtansicht.Neubau.cs:812) |
| D30 | weiter offen | nein | Umgebungsverdeckung: ob Stufe Mittel der richtige Standard bleibt (Bilder/s je Stufe, SSIL und FSR gemessen in PR #169; … | Standardstufe nicht neu geprüft; game/scripts/Stadtansicht.Grafik.cs |
| D31 | weiter offen | nein | FSR 2.2 und die Fahnen: Der Vertex-Shader (fahne.gdshader) liefert keine Bewegungsvektoren, das Tuch wird unter FSR … | game/assets/shader/fahne.gdshader:6 nur render_mode cull_disabled |
| D32 | nur im Spiel prüfbar | nein | FSR 2.2: Flimmern an Zinnen und Fachwerk, Schlieren bei Passanten und bei Kameradrehung in Bewegung beurteilen (Standbilder … | FSR in Bewegung beurteilen (game/scripts/Fenster.Grafik.cs:34) |
| D33 | weiter offen | nein | Die Werte der Umgebungsverdeckung (Reichweite, Stärke) sind für Zoom 25–95 abgestimmt; bei einer späteren Änderung der … | Hinweis: bei Kameraänderung prüfen; game/scripts/Stadtansicht.Grafik.cs |
| D34 | nur im Spiel prüfbar | nein | Vögel: Im westlichen Umland (Weide, Feld, Wald) gibt es kaum Landeplätze, die Schwärme sitzen dort oft auf der Stadtmauer. … | Landeplätze der Vögel im Westen ansehen (game/scripts/Stadtansicht.Voegel.cs:27) |
| D35 | weiter offen | nein | Figuren wechseln die Bewegung ohne Überblenden (Gehen → Stehen springt); bei Bedarf kurzes Überblenden über eine zweite … | game/scripts/Stadtansicht.Figuren.cs:255 Play ohne Überblenden |
| D41 | weiter offen | nein | Im Wald verdecken die hohen Tannen die Arbeitenden (Blick nach Nordosten fast ganz): Tannen in Kameranähe durchscheinend … | kein Ausblenden naher Bäume im Code (DistanceFade/VisibilityRange nicht in Stadtansicht.Natur.cs, .Modelle.cs); Lage der Arbeitsplätze im Bild nicht geprüft |
| D42 | nur im Spiel prüfbar | nein | Winter (Rest der früheren Frage zu Schnee auf Boden, Dächern und Ästen): Äste, Tannen, Ginster, Wacholder und Gras bei der … | Winterbild ansehen (game/scripts/Stadtansicht.Natur.cs:15) |
| D46 | erledigt (28.12.) | nein | Der Tooltip der gesperrten Knöpfe erscheint erst nach Godots Verzögerung; die Gründe stehen deshalb bei Beförderung, … | game/scripts/PersonalAnzeige.cs:139 und :145 Sperrgrund als Zeile (Lohnstufe, Prämie an alle) |
| D47 | weiter offen | nein | Blickpunkte nach oben und unten (_O1, _U1) sind im Gerüst fertig, das Schmiedemodell hat keine: Beim ersten Modell mit ihnen … | kein Modell in tools/modelle mit Blickpunkt _O1 oder _U1 |
| D49 | weiter offen | nein | Späne zählen die Arbeit des Tages nur aus Uhrzeit und Betrieb.StillstandMinuten (kein eigener Zähler im Kern): Während eines … | game/scripts/Stadtansicht.Innenmodell.cs:930 aus Uhrzeit und StillstandMinuten |
| D51 | weiter offen | nein | Sägehalle des Tischlers: Im Blick „Blick_Saege_0“ steht der Arbeiter an der Gattersäge links unter der Infotafel der … | Blickpunkt Säge, keine Änderung belegt; tools/modelle/tischler_innen.py |
| D53 | weiter offen | nein | Vögel: Ganz unten im Flügelschlag reichen die Flügelspitzen der Taube etwa 10 cm unter die Füße – beim Ab- und Anflug können … | tools/modelle/voegel.py seit 4.11. nicht am Flügel geändert |
| D56 | weiter offen | nein | Das Werkstück der Plätze ist weiter eine flache Platte (BoxMesh 0,42 × 0,08 × 0,22 m) in Granitton; der Steinmetz hätte gern … | game/scripts/Stadtansicht.Innenmodell.cs:371 BoxMesh 0,42 × 0,08 × 0,22 |
| D59 | weiter offen | nein | Oberflächendetails, Speicher: Oberflaechendetails hält die Ausgangsmaterialien, die es abgeleitet hat, bis die Stadtansicht … | game/scripts/Oberflaechendetails.cs:101 hält abgeleitete Materialien ohne Entfernen |
| D60 | weiter offen | nein | Oberflächendetails, Dachflächen um 45°: Die dreiseitige Projektion mischt dort zwei Richtungen (Übergang schmal, SCHAERFE … | game/assets/shader/oberflaeche.gdshader:131 SCHAERFE 12 |
| D61 | weiter offen | nein | Oberflächendetails, Feinheiten: Halme, Maserung und Blätter sind in der Stadt (Zoom 25–95) nur als Schimmer zu sehen, … | Stellschrauben game/assets/shader/oberflaeche.gdshader:126-129 (Hinweis) |
| D64 | weiter offen | nein | Dampf gehört über das nächste Werkstück (höchstens 0,6 m) zum Arbeitsplatz, weil Dampf_&lt;n> und Werkstueck_&lt;m> beim … | game/scripts/Stadtansicht.Innenmodell.cs:147 Arbeitsplatz wird aus der Nähe bestimmt |
| D66 | weiter offen | nein | Endet ein Weg der Karte nicht am Anker (Karrenplatz, Gatter), zeichnet das Spiel ein Verbindungsstück und lässt den Rest des … | game/scripts/Stadtansicht.Karte.cs:52 Anschlussstücke an die Wege |
| D68 | weiter offen | nein | (Prediger) Gläubige setzen sich ohne Weg (ein- und ausgeblendet, wenn sich die Zahl ändert), und der Prediger erscheint auf … | game/scripts/Stadtansicht.Innenglaeubige.cs:45 ein- und ausblenden, kein Weg |
| D69 | weiter offen | nein | (Prediger) Am Beichtstuhl sitzt kein Beichtvater hinter dem Gitter, und der Beichtende ist immer dieselbe Figur; ebenso … | game/scripts/Stadtansicht.Innenglaeubige.cs:30 Plätze ohne Beichtvater |
| D73 | nur im Spiel prüfbar | nein | Grafikeinstellungen: Die Messung ist prozessorgebunden (Bildzeit ≈ GPU-Zeit + 25 ms auf dem mitbenutzten Rechner); die … | Grafikstufen auf schnellem Rechner nachmessen (game/scripts/Fenster.Grafik.cs:613) |
| D74 | nur im Spiel prüfbar | nein | Grafikeinstellungen: Bewegung beurteilen – Wolkenschatten (2,5 m/s), Miniatur-Unschärfe beim Zoomen, dynamische Auflösung … | Bewegung beurteilen (game/scripts/Stadtansicht.Grafik.cs:12) |
| D75 | weiter offen | nein | Grafikeinstellungen: Miniatur-Unschärfe macht Label3D-Beschriftungen am oberen und unteren Bildrand weich; falls das stört, … | game/scripts/Stadtansicht.Grafik.cs:115 Unschärfe, Label3D nicht ausgenommen |
| D77 | weiter offen | nein | (Dieb) Der Kartentisch ist so hoch wie die Brüstung der Kanzel (0,95 m), weil Planen die Gesten von „Predigen“ nutzt: … | tools/modelle/dieb_innen.py:140 Platte auf Kanzelhöhe |
| D78 | weiter offen | nein | (Dieb) Die Diebe setzen sich ohne Weg um: Wer die Tätigkeit wechselt, steht plötzlich am neuen Platz (kein Aufstehen, Gehen, … | Diebe wechseln ohne Weg; game/scripts/Stadtansicht.Innendiebe.cs |
| D79 | weiter offen | nein | (Dieb) Nachts zeigt die Stadt Einbrecher und Banden erst nach dem Versuch (der Kern meldet ihn zur vollen Stunde); wer sie … | Teil offen: game/scripts/Stadtansicht.Nachtdiebe.cs:291 Sack ist Kapsel; :25 keine Festnahmen bei Nacht |
| D82 | weiter offen | nein | (Dieb) Die Hover-Hervorhebung der Figuren (warme Schicht) färbt die dunklen Diebe fast gelb; für die Gildenhalle und die … | Hervorhebung der Figuren im Raum unverändert belegt; game/scripts/Stadtansicht.Innendiebe.cs |
| D84 | weiter offen | nein | (Gardist) Die Animation „Arbeit“ des Raums (Schleifstein und Flammen im Kamin) läuft nur, solange jemand am Tretschleifbock … | tools/modelle/gardist_innen.py ohne eigene Animation „Feuer“ (nur geldleiher_innen.py:1838) |
| D89 | weiter offen | nein | (Geldleiher) Die Kunden haben für den Namen unter der Maus eine Klickfläche wie die Gäste; steht ein Kaufmann vor dem … | game/scripts/Stadtansicht.Innenbank.cs Kunden mit Klickfläche |
| D90 | weiter offen | nein | (5a) Der Dunstring am Kartenrand liegt flach über dem Boden: Bäume, Büsche und Felsen nahe der Außenkante ragen unverblasst … | Dunstring flach; game/scripts/Stadtansicht.Rand.cs:131 folgt dem Gelände, Natur nicht ausgeblendet |
| D93 | nur im Spiel prüfbar | nein | (5a) Die Randlandschaft ist nicht in den Grafikoptionen: Natur-Dichte und Sichtweite der Feinheiten gelten für Natur im … | Randlandschaft auf schwachem Rechner messen (game/scripts/Stadtansicht.Rand.cs:351) |
| D95 | weiter offen | nein | (5c) Wasser: Es spiegelt keine Gebäude und Ufer, nur die Himmelsfarbe und Sonne und Mond über die Beleuchtung (SSR wäre erst … | keine Spiegelung von Gebäuden im Wasser belegt; game/scripts/Stadtansicht.Wasser.cs |
| D97 | weiter offen | nein | (5c) Passanten laufen nur über Brücken und durch Furten, nie über die Fähre (Gassennetz.Faehre); steht ein Weg im See … | game/scripts/Stadtansicht.Gassennetz.cs:29 Passanten laufen nie über die Fähre |
| D99 | weiter offen | nein | (5c) Hafenbecken: An den Seiten des Beckens steigt der Boden auf einer Zelle (2 m) zum Ufer an, dort steht ein Erdkeil neben … | src/Reichsgilde.Core/Bauen/Wasserform.cs:385 Becken 1 m breiter als die Kaimauer, Boden auf dem 2-m-Raster; Erdkeil und Sockel nicht im Bild geprüft |
| D100 | weiter offen | nein | Wegbelag (Schritt 5d): An engen Stellen weichen nur Fußgänger aus, Karren fahren nur auf ihrer Seite (kein Ausweichen von … | game/scripts/Karrenkolonne.cs: nur der Hintere wartet; Ausweichen bei Gegenverkehr auf Straßen fehlt |
| D102 | weiter offen | nein | Wegeschicht (Schritt 5g): In der Werkstatt rechnet jede Änderung eines Weges die berührten Kacheln (128 m) neu, auch beim … | Teil gemildert: Kacheln je Bild begrenzt (game/scripts/Stadtansicht.Wegeschicht.cs:184); gerechnet wird weiter beim Ziehen |
| D104 | weiter offen | gekürzt | Jahreszeit und Nässe im Boden (Gras im Herbst gelblich, im Winter fahl; Boden am Wasser dunkler und feucht): eigenes Thema … | Teil erledigt: Wiese je Jahreszeit (game/assets/shader/boden.gdshaderinc:949, gras.gdshader:198); Rest: Boden am Wasser feucht |
| D106 | weiter offen | nein | Boden (Schritt 5h): Die neuen Texturen (je 1024 × 11264, zwei Felder) liegen unkomprimiert im Grafikspeicher (etwa 2 × 60 MB … | game/assets/texturen/boden*: compress/mode=0 (keine VRAM-Kompression) |
| D107 | weiter offen | gekürzt | Grasteppich (Schritt 5i): Er folgt nicht der Jahreszeit (gehört zum Thema Jahreszeit und Nässe), wirft keinen Schatten und … | Teil erledigt: folgt der Jahreszeit (game/assets/shader/gras.gdshader:198); Rest: kein Schatten (game/scripts/Stadtansicht.Gras.cs:704) |
| D108 | weiter offen | nein | Grasteppich (Schritt 5i): Auf Hoch ist er wegen der Grenze von 10 % Bilder/s licht (2,5 Büschel je m² beim Standard-Zoom); … | Entscheidungspunkt Dichte, keine Änderung belegt; game/scripts/Stadtansicht.Gras.cs |
| D109 | weiter offen | nein | Grasteppich (Schritt 5i): depth_draw_never schiebt ihn in den Durchsichtig-Durchgang (nach dem Undurchsichtigen, ohne … | Hinweis zu depth_draw_never; game/scripts/Stadtansicht.Gras.cs |
| D110 | weiter offen | nein | Grasteppich (Schritt 5i): Das Bild je Kachel ist RGBA-Float (130², 270 KB, Greybox und Probestadt 64 Kacheln ≈ 17 MB); bei … | Bildformat je Kachel, keine Änderung belegt; game/scripts/Stadtansicht.Gras.cs |
| D111 | weiter offen | nein | Wege und Stadtboden (Schritt 5j): Die Wegeschicht rechnet mehr (4 m Rand je Kachel für den Abstand zur Erde, die Spurlinien … | Ladezeit der Wegeschicht; game/scripts/Stadtansicht.Wegeschicht.cs:431, nicht neu gemessen |
| D112 | weiter offen | nein | Wege und Stadtboden (Schritt 5j): Die Bögen der Spurrillen gehen von der Richtung der Arme an der Kreuzung aus (gerade … | game/scripts/Stadtansicht.Spurrillen.cs:168 kein Bogen ab 125° |
| D113 | teilweise erledigt, Neuexport offen | nein | Materialname „Ziegelmauer“ (Öfen bei Alchimist, Parfumeur, Wirt) hat laut materialarten.json die Art „keine“ (das Teilwort … | game/daten/materialarten.json:13 „Ziegelmauer“ = mauer; Modelle noch nicht neu exportiert (docs/bereiche/modelle.md) |
| D114 | weiter offen | nein | Wetter (PR #195): Pfützen spiegeln nur die Farbe des Himmels (als Leuchten), keine Häuser; echte Spiegelungen (SSR) wären … | Pfützen ohne Spiegelung der Häuser; game/assets/shader/wetter.gdshaderinc |
| D115 | weiter offen | gekürzt | Wetter (PR #195): Schnee legt sich auf alles, was nach oben zeigt – auch auf Marktstände, Karren und Fässer (Figuren bleiben … | Teil gegenstandslos: Gewässer frieren zu (game/scripts/Stadtansicht.Wasser.cs:25); Rest: Schnee auf Gegenständen, keine Fahrspuren |
| D117 | weiter offen | nein | Modell-Texturen, Gruppe 3: Die Vorschaubilder in docs/modelle/ der neu erzeugten Umland- und Wassermodelle zeigen noch die … | docs/modelle/: alle Umlandbilder vom 18.10., also vor dem Neuexport vom 25.10. (Commit 9241cd685); Wasserbilder nur teils neuer |
| D118 | weiter offen | nein | Modell-Texturen, Gruppe 3: Birkenrinde und Buche (Rinde hell, glatt) haben keine eigene Textur – die Buche zeigt die Furchen … | keine eigene Rindenschicht belegt; game/daten/materialbibliothek.json |
| D119 | weiter offen | nein | Modell-Texturen, Gruppe 3: Die Kaibohlen sind modelliert (33 cm) und tragen die Textur „Bretter“ (Bretter 15–30 cm): Auf … | keine Bohlenschicht belegt; game/daten/materialbibliothek.json |
| D121 | weiter offen | nein | Bauvorhaben der Stadt (PR #200): schlicht aus Quadern (Gerüst, Zaun, Holzstapel, Steinhaufen). Fertig zeigt nur der Brunnen … | game/scripts/Stadtansicht.Stadtbau.cs:60 nur der Brunnen wird gebaut |
| D122 | weiter offen | nein | Nachtlichter, Modelle: Am Wachturm steht schon ein eiserner Feuerkorb mit Glut auf der Wehrplatte (Material „Glut“); die … | game/scripts/Stadtansicht.Nachtlichter.cs:23 Glut am Feuerkorb; Weglassen oben nicht gebaut belegt |
| D125 | nur im Spiel prüfbar | nein | Nachtlichter, Einbau: Ein leeres Haus (Leerstand) bekommt keine Lichter. Die Feuerkörbe am Wachturm sind im Klicktest nicht … | Feuerkörbe am Wachturm im Spiel ansehen (game/scripts/Stadtansicht.Nachtlichter.cs:12) |
| D126 | weiter offen | nein | Nachtlichter, Einbau: Beim Wachwechsel (gerade Stunde) gehen die Nachtwächter neu am Wachhaus los und die Alten verschwinden … | game/scripts/Stadtansicht.Nachtlichter.cs:550 Ort folgt aus der Zeit seit Wachwechsel, kein Heimweg |
| D127 | weiter offen | nein | Asset-Kits: eigene Icons für die Requisiten (heute das Haus-Symbol), Billboard für sehr dichte Wälder (Fernfassung der … | keine Billboards in Stadtansicht.Natur*.cs; Ideenliste |
| D128 | weiter offen | nein | (von kern) Erbgut und 2D-Porträt: Haar- und Augenfarbe stehen doppelt (Person.Aussehen und die Farb-Gene im Person.Erbgut) … | game/scripts/FigurenBaukasten.cs:214 liest weiter Aussehen.Haar neben dem Erbgut (Core/Dynastie/Aussehen.cs:69) |
| D132 | weiter offen | nein | Nebel: Ob es einen Nebelmorgen gibt, hängt am Wetter um 4 Uhr (die Nacht wird nicht gespielt); der Abend- und Nachtnebel … | Nebel nach Wetter um 4 Uhr; game/scripts/Stadtansicht.Bodennebel.cs |
| D134 | weiter offen | nein | Tropfkante: Der nasse Streifen liegt nur auf dem Gelände (boden.gdshaderinc). Wo die Traufe über die Steinplatte eines … | Tropfkante nur im Boden-Shader; game/assets/shader/boden.gdshaderinc |
| D145 | weiter offen | nein | SDFGI, Außenansicht (experimentell): Wohnhäuser, Baustellen, Abriss und sich änderndes Leuchten (Fensterlicht nachts) kommen … | SDFGI außen experimentell; game/scripts/Stadtansicht.GlobaleBeleuchtung.cs |
| D146 | weiter offen | nein | Wasser (Phase 3): Schmale Bäche (unter dem 2-m-Raster) liegen als Band knapp über dem gezeichneten Boden, ohne sichtbares … | game/scripts/Stadtansicht.Wasser.cs schmale Bäche als Band, keine Uferkante belegt |
| D147 | weiter offen | nein | Wasser (Phase 3d): Vom Randeis brechen keine Stücke ab, die dann treiben; Schollen schieben sich am Pfeiler nicht … | Teile nach Nutzerentscheidung nicht gebaut (Entscheidung steht im Eintrag, nicht streichen) |
| D148 | weiter offen | nein | Schollen 2: Aufschieben ist nur gezeichnet (die dünnere liegt angehoben und schräg auf der anderen, die Stoßkreise bleiben … | game/scripts/Stadtansicht.Eisschollen.cs, keine Änderung belegt |
| D149 | weiter offen | nein | Schollen 2: Verkeilte Schollen schaukeln weiter einzeln mit den Wellen (der Stau dämpft sie nicht); bei Sturm sieht man im … | game/scripts/Stadtansicht.Eisschollen.cs, keine Dämpfung belegt |
| D150 | weiter offen | nein | Schollen 2: Ein Bruchstück bricht nicht noch einmal (zweite Generation fehlt; es taucht unter Druck am Pfeiler unter). Ein … | game/scripts/Stadtansicht.Eisschollen.cs, keine zweite Bruchstufe belegt |
| D151 | weiter offen | nein | Schollen 2: Im Compatibility-Renderer (opengl3) kommt die Stelle der Scholle (bis gut 1.000 m) als 16-Bit-Zahl im Shader an: … | Hinweis zum Renderer opengl3; docs/bereiche/darstellung.md:148 |
| D155 | weiter offen | nein | (Regen 4) Wände bleiben nur unter Traufe und Fensterbänken trockener und nur nahe der Kamera (Bild der Tropfkante, Zoom bis … | game/assets/shader/wetter.gdshaderinc:296 Schutz nur unter Traufe und Vorsprung der Fensterreihen |
| D156 | weiter offen | nein | (Regen 4) Kosten: Bei Regen kostet die neue Nässe auf der T400 rund 1,7 ms GPU mehr als vorher (31,4 statt 29,7 ms bei Zoom … | Kosten bei Regen, nicht neu gemessen |
| D157 | nur im Spiel prüfbar | nein | (Regen 4) Nach der Nachbesserung neu messen (Köln, Zoom 30, Regen, Hoch und Mittel, vorher/nachher abwechselnd, nur bei … | Leistungsmessung bei freier Grafikkarte (game/assets/shader/wetter.gdshaderinc:21) |
| D160 | weiter offen | nein | (Regen 4) Unter Dächern ohne Deckung der Bibliothek (Vordach, offener Schuppen, Laube) fallen am Boden weiter Regentropfen, … | game/assets/shader/boden.gdshaderinc kennt keine Überdachung |
| D161 | weiter offen | nein | (Regen 4) Tropfenflecken an Wänden sieht man nur bis etwa Zoom 30, die Rinnsale werden ab Zoom ≈ 50 schwächer und sind bei ≈ … | Sichtweite der Tropfenflecken; game/assets/shader/wetter.gdshaderinc:338 |
| D162 | weiter offen | nein | Fels-Material: Moos „im Schatten“ ist geschätzt (Nordseite, Höhlungen, Klüfte, unter Absätzen); der echte Schatten der Sonne … | Hinweis zum Moos im Schatten |
| D163 | nur im Spiel prüfbar | nein | Eilen der Passanten: Der Clip „Eilen“ kommt nur noch bei Boten vor (ab 2,0 m/s × Beinfaktor); ob normale Figuren unter … | Gehclip bei Tempo 4 ansehen (game/scripts/Gehtempo.cs:45) |
| D166 | weiter offen | nein | Kartenwerkstatt: Die Vorschau zeigt Pflaster und Wege aller Plätze (Anhaengen hängt jeden an), Stände und Passanten aber … | game/scripts/Stadtansicht.Kartenwerkstatt.cs:167 „ohne Passanten, Karren und Vögel“ |
| D169 | weiter offen | nein | Passanten: Ein sehr kurzer Weg nach einem Anschluss mit großem Gegenversatz endet nicht ganz auf der Mitte … | game/scripts/Passantenspur.cs:227 und tests PassantenspurTests.cs:196 (Test verlangt es weiter) |
| D171 | weiter offen | nein | Passanten Markt v3: Auf dem Pflaster bleiben noch Überschneidungen Laufender (Greybox 10 Uhr im Mittel 19 je Minute, mit … | Überschneidungen Laufender, keine neue Messung belegt |
| D172 | weiter offen | nein | Passanten Markt v3: Die meisten Marktbesuche des Kerns sind kurz (oft unter einer Pause), darum bummeln je 10 s nur etwa 1–9 … | Verhalten beim Bummeln; game/scripts/Stadtansicht.Marktbummel.cs |
| D173 | weiter offen | nein | Passanten Markt v3: Das Umschauen dreht den ganzen Körper (eigene Kopfdrehung hat das Skelett nicht als Bewegung) | game/scripts/Stadtansicht.Passanten.cs:652 Umschauen weiter mit ganzem Körper (keine Kopfdrehung belegt) |
| D176 | weiter offen | nein | (F8) Freie Kamera nah auf Hoch kosten 313 Felsstücke weiter etwa +2,5 ms (Spielkamera +1,0 ms, im Ziel). Weitere Hebel, … | Leistungshebel falls nötig |
| D177 | nur im Spiel prüfbar | nein | (Blitzbrand 3D) Bild- und Hörabnahme offen. Fenster, Dach, Tiefenkanten und Rauch bei Zoom 25/50/100 und Tag/Nacht prüfen, … | Bild- und Hörabnahme Blitzbrand (game/scripts/Stadtansicht.Blitzbrand.cs:11) |
| D178 | weiter offen | nein | (Fels R1) Der Übergang am Fuß ist bei kleinen Stücken dezent; den größten Gewinn gegen „hingestellt“ bringen große Stücke … | Beobachtung ohne eigene Aufgabe; „Hang mitformen“ ist gebaut (Stadtansicht.Kartenwerkstatt.Felsen.cs:17), Übergang am Fuß nur im Bild zu beurteilen |
| D180 | nur im Spiel prüfbar | nein | (Fels P2) Ungeprüft im Bild: Rahmen, Strg+D, Schieben mit den Pfeiltasten (auch gehalten), die Tasten 1–4 bei stehendem … | Klicktest Fels P2 (game/scripts/Kartenwerkstatt.Felslage.cs:87) |
| D183 | weiter offen | nein | (Felsen R7) Sichtprüfung im Spiel gemacht (Vulkan, Pixel-Look, Greybox-Werkstatt, 09.11.2026): Rückseiten geschlossen aus … | Rest: Bild der Rampe und Einsprenglinge |
| D184 | weiter offen | nein | (Felsen R7) Die Rückseiten sind bewusst grob und fast senkrecht (die Tiefe T bleibt, oben ist die Wand dünn); aus Spielhöhe … | tools/modelle/natur_felswand.py:34 Rückseite weiter grob knapp vor T/2 |
| D189 | weiter offen | gekürzt | (Passanten) Köln 12 Uhr: Die Wege über die Marktfläche laufen jetzt über ein vorbereitetes Wegenetz (siehe „Marktwege vorab … | Teil erledigt: gebackene Figuren im MultiMesh sind gebaut (game/scripts/Stadtansicht.Passantenprobe.cs:16 und :260, Passantendeckel.cs:17); Rest: Zeit je Weg und Nachzügler nicht neu gemessen |
| D191 | weiter offen | nein | (Zeichenaufrufe) Restflächen-Füllung bei 25 m: auf dem Grafik-PC 64 Aufrufe (Ziel 60), nicht angefasst; auf der NAS nicht … | game/scripts/Stadtansicht.Tiere.cs setzt keinen Schattenwurf ab (Tiere werfen echte Schatten) |
| D194 | weiter offen | nein | (Rasen) Im Spiel (Vulkan, NAS) angesehen: Gärten R6, R8, R28, Heuschober R25 (Sommer, Herbst, Winter) und Greybox zeigen … | kleine Gärten mit wenig Gras; game/daten/restflaechen.json |
| D195 | weiter offen | nein | (Rasen) Der Pfad läuft gerade vom Weg durch die Mitte und kann Beete und Zaunreihen kreuzen (er kennt die Teile nicht); … | game/scripts/Stadtansicht.Restflaechen.cs:62 Pfad nur über die Ecken |
| D196 | weiter offen | nein | (Rasen) Kirchhof hat Rasen, aber Köln hat keinen (keine Restfläche mit Nachbarart Kirche); in der Greybox auch nicht. … | Rasen auf Kirchhof erst prüfbar, wenn eine Karte einen hat; game/scripts/Stadtansicht.Rasen.cs |
| D208 | nur im Spiel prüfbar | nein | (Köln, Paket 3) Ungeprüft (headless, kein Fenster): die neuen Bauten im Spiel mit Vulkan ansehen – Torburgen Eigelstein, … | neue Bauten in Köln mit Vulkan ansehen (game/daten/katalog.json:27) |
| D215 | wartet auf den Nutzer | nein | (Relief) Niedrig zeigt weiter die einfache Struktur ohne Relief (Stufe 0 überspringt die Bibliothek ganz). Soll auch Niedrig … | Relief auch auf Niedrig |
| D216 | nur im Spiel prüfbar | nein | (Fels P4b) Ungeprüft im Bild (nur headless): Hang-Geist beim Ziehen und Stempeln (durchscheinendes Gitternetz über dem … | Fels P4b im Bild (game/scripts/Kartenwerkstatt.Felsen.cs:174) |
| D217 | nur im Spiel prüfbar | nein | (Fels P5, von Kern) Ungeprüft im Bild (nur headless): Tafel-Abschnitt „Felsgruppe“ bei gewählten Stücken (Name, „Als Gruppe … | Fels P5 Tafel im Bild (game/scripts/Stadtansicht.Kartenwerkstatt.Felsen.cs:49) |
| D218 | nur im Spiel prüfbar | nein | (Fels P6) „Fläche füllen“: Vorschau nur als Ringe je Stück (keine Geister; alle Ringe in einem Netz), Bilder der Tafel und … | Fels P6 Ringe und Bildzeit (game/scripts/Kartenwerkstatt.Pinselmessung.cs:116) |
| D220 | weiter offen | nein | (Fels P4b) Der Geist wird bei mehr als 20.000 geänderten Rasterpunkten weggelassen; die Zahl „schwebend“ in der Tafel steht … | Geist ab 20.000 Punkten weggelassen; game/scripts/Stadtansicht.Kartenwerkstatt.Felsen.cs |
| D222 | weiter offen | nein | (Fels P4b) Die Messzeile „Hang-Vorschau beim Ziehen (40 große Wände mit Hang)“ zeigt nach dem Messlauf ein Bild mit rund … | Messbefund zum Zurücknehmen von 40 Stempeln; docs/bereiche/darstellung.md:206 |
| D223 | nur im Spiel prüfbar | nein | (Fels P6) Bildzeit bei Zoom 100 mit Vulkan (3000 Stücke) nicht gemessen (--print-fps gibt im Klicktest nichts aus); Hinweis … | Bildzeit Zoom 100 mit Vulkan (game/scripts/Kartenwerkstatt.Pinselmessung.cs:116) |
| D227 | weiter offen | nein | (Karren, Teil d) Anhalten: Der Karren bremst im Bild nicht (feste Geschwindigkeit, halber Schritt am Halt); Vorschlag: … | keine Bremsrampe in game/scripts/Gehtempo.cs, Karrenblende.cs, Stadtansicht.Karrenfahrt.cs |
| D229 | nur im Spiel prüfbar | nein | (Feuer) Brandschaden: Dächer und Wände anderer Modelle als Rathaus und Fachwerkhaus (Ziegel, Palast, Dom) und Brände in Köln … | Brandschaden an anderen Modellen und in Köln ansehen (game/scripts/Stadtansicht.Gebaeudebrand.cs:11) |
| D230 | wartet auf den Nutzer | nein | (Neubau-Probe) Glas im Haus des Gemeinen: Fensterglas war um 1400 teuer; einfache Häuser hatten eher Läden, geölte Leinwand … | Glas im Haus des Gemeinen |
| D234 | weiter offen | nein | (Neubau Paket 1) Schuppen und Laube sind nur Hülle: Der Bretterschuppen der Grundform 3 ist nicht begehbar und von innen … | tools/modelle/neubau/wohnhaus_mensch_s1.py:11 und :406 Schuppen und Laube ohne Inhalt |
| D235 | weiter offen | nein | (Neubau Paket 1) Grundform 4 „mit Hof bzw. Laube“ ist als Laube gebaut; einen umzäunten Hof gibt es nicht (auf dem 8-m-Platz … | tools/modelle/neubau/wohnhaus_mensch_s1.py:20 Laube auf drei Pfosten, kein Hof |
| D236 | weiter offen | nein | (Neubau Paket 1) Grundform 3 gleicht innen der Grundform 1 (gespiegelt), außen im Hauskörper auch. Falls sie sich stärker … | tools/modelle/neubau/wohnhaus_mensch_s1.py:16 und :131 Grundform 3 ist die gespiegelte Probe |
| D237 | weiter offen | nein | (Neubau Paket 1) Wappen der Grundform 4: Das Wappen der Grundform 4 hängt auf der Verbretterung des Laubengiebels statt auf … | tools/modelle/neubau/wohnhaus_mensch_s1.py:125 Wappen auf der Verbretterung des Laubengiebels |
| D238 | nur im Spiel prüfbar | nein | (Neubau Paket 1) Nicht geprüft: die neuen Grundformen auf den schrägen Plätzen und in Köln, Messung der Zeichenaufrufe mit … | Grundformen in Köln prüfen (game/scripts/Stadtansicht.Neubau.cs:12) |
| D239 | weiter offen | nein | Aufstehen: Redner, Kandidaten und Gewählter stehen noch nicht auf (Teil 2 bringt die Clips). Der Redner geht wie bisher an … | game/scripts/Stadtansicht.Ratssitzung.cs ohne Aufsteh-Bewegung |
| D241 | weiter offen | gekürzt | Die Zuhörerbank ist aus Boxen gebaut, Nachrücker-Ratsherren auf den freien Stühlen 8 bis 12 fehlen; ein Modell mit … | Teil gegenstandslos: Zuhörerbank ist Teil des Modells mit Ankern (tools/modelle/neubau/rathaus_ratshalle.py:153, Stadtansicht.Ratssitzung.cs:103); Rest: Nachrücker-Stühle. Hinweis: „freie Stühle 8 bis 12“ wohl gegenstandslos (Ratshalle hat nur Anker_Buergermeister und Anker_Sitz_1 bis _6); Darstellung entscheidet |
| D242 | weiter offen | nein | Die 3D-Beschriftungen (Zahlen, Stimmen, Namen) sind weiter Schrift im Code (Welt, nicht Oberfläche), Farben dort nicht im … | Schriftfarben im Code (game/scripts/Stadtansicht.Ratssitzung.cs:93) |
| D243 | weiter offen | nein | Die Szene hat noch keinen Ton (Glocke, Hammer, Stuhlrücken: Ton-PR); Ratsbuch und Spruchband brauchen die Holzschnitt-Grafik … | game/scripts/Stadtansicht.Ratssitzung.cs und Hauptszene.Ratssitzung.cs ohne Klang-Aufruf |
| D245 | weiter offen | nein | (Neubau Rathaus, an sound) Treppe und Leiter benutzen die Blende des Hinausgehens und damit den Klang „Tür zu“; ein eigener … | kein Schrittklang für Treppe in game/scripts/Klang*.cs |
| D246 | weiter offen | nein | (Neubau Rathaus) Die Raumleiste unten rechts zeigt weiter alle Räume (auch die noch alten); ob sie im neuen Rathaus bleiben … | Raumleiste, Entscheidung nach Raumumbau offen; docs/bereiche/darstellung.md:228 |
| D248 | nur im Spiel prüfbar | nein | (Ruhe-Clips) Im Spiel nicht gesehen (Außenstelle, nur Blender-Bilder und headless): wie die neuen Stände im Gewimmel wirken, … | Stecken wird senkrecht gesetzt (tools/modelle/passanten_arbeit.py:118); Wirkung im Gewimmel und dunkle Fläche nur im Spiel |
| D249 | weiter offen | nein | (Ruhe-Clips) Ein Clip je Datei: alle Männer einer Datei stehen gleich (nur Phase und Takt verschieden); Abwechslung (zweiter … | game/scripts/Stadtansicht.Passantenprobe.cs:236 ein Ruhe-Clip „Stehen“ |
| D250 | weiter offen | nein | (Baukasten) Die Farbpalette der VAT war schon vorher voll (127 von 128, „ÜBERGELAUFEN“ in Köln mit allen Völkern); das Haar … | game/scripts/Stadtansicht.Passantenprobe.cs:510 Palette bei 127 voll |
| D251 | weiter offen | nein | (Baukasten, Sitzen) Gebackenes Sitzen (VAT, draußen ab Zoom 43) zeigt den Formschlüssel nicht: Bei den Männern (Cotte, Rock, … | game/scripts/Stadtansicht.Passantenprobe.cs:243 Sitzen gebacken als eigene Schleife |
| D252 | weiter offen | nein | (Baukasten) Rathaus-Betreten +7 ms (Runde 1, headless) nicht nachgemessen: Ein Messlauf allein war neben den Läufen der … | seit dem Eintrag keine Nachmessung in docs/bereiche oder im Archiv gefunden; docs/bereiche/darstellung.md:234 einzige Fundstelle |
| D253 | weiter offen | nein | (Baukasten, Sitzen) Der Oger sitzt mit weit vorgestreckten Beinen (Knie 153°, Füße bis gut 1 m vor dem Sitzpunkt), weil … | tools/modelle/passanten_sitzen.py:79 Oger sitzt weiter bewusst mit „Knie tief“; Designfrage offen |
| D254 | weiter offen | nein | (Baukasten, Sitzen) VAT: Sitzen braucht als 5-s-Schleife 30 statt 10 Zeilen (+7,4 MB beim Laden, +27,7 MB mit allen … | game/scripts/Stadtansicht.Passantenprobe.cs:243 Sitzen mit 6 Bildern/s (30 Zeilen) |
| D255 | nur im Spiel prüfbar | nein | (Baukasten, Sitzen) Ratssitzung headless nur bis zur Ansage gestartet (die Sitzung selbst braucht einen Klick); Schänke, … | Ratssitzung im Fenster ansehen (game/scripts/Stadtansicht.Ratssitzung.cs:10) |
| D259 | nur im Spiel prüfbar | nein | (Räume 3D) Nicht geprüft: das Bild im Spiel (Vulkan), Klicks auf Zimmertüren, Kartentisch und Lesepult, Klinke und Blende … | Räume im Bild prüfen (game/scripts/GegenstandAblauf.cs:3) |
| D260 | weiter offen | nein | (Neubau Stufe 2/3) Flügel (Grundform 2), Schuppen (3) und Erker (4) sind Hülle, nicht begehbar. | tools/modelle/neubau/wohnhaus_mensch_s23_formen.py:4 und :7 „nicht begehbar“, „alle drei sind Hülle“ |
| D263 | nur im Spiel prüfbar | nein | (Stoff) Leistung nachmessen, wenn die NAS frei ist: Die Messung lief bei Last 20 auf vier Kernen (Bildzeit 37–130 ms bei … | Leistung bei freier NAS messen (game/scripts/Stadtansicht.Stoff.cs:9) |
| D264 | weiter offen | nein | (Stoff) Schuhspitzen stoßen durch den Saum, wo der Rock länger ist als das Bein hoch: kleine Völker auf niedrigem Sitz … | game/scripts/Stadtansicht.Stoff.cs:14 Kapseln nur an Oberschenkel und Schienbein |
| D265 | weiter offen | nein | (Stoff) Die langen Gewänder der Männer (Cotte, Rock, Kutte) haben keine Ketten (Auftrag: Rock bzw. Kleid der Frauen); sie … | game/scripts/Stadtansicht.Stoff.cs:11 Kettenknochen nur in den Frauen-Dateien |
| D266 | weiter offen | nein | (Stoff) Die Zielformen „Sitzen*“ der Frauenkleider (Nah_*) sind jetzt leer (alle Verschiebungen null, nur die Namen bleiben … | GLB nachgerechnet: „Sitzen“-Formen bei passant_probe_frau und _elbin null, bei _halblingin (bis 0,11) und _zwergin (bis 0,15) nicht null; Eintrag nur noch halb zutreffend, nicht gekürzt |
| D268 | nur im Spiel prüfbar | nein | (Steinebenen) Nicht auf der GPU geprüft: der Shader (nur im Dummy-Renderer geparst), die Reihenfolge der Ebenen nach dem … | Steinebenen auf der GPU prüfen (game/scripts/Steinebenen.cs:7) |
| D273 | weiter offen | gekürzt | (Klappbrücke) Kettenglieder werden beim Öffnen mit gestreckt (Skalierung entlang der Kette: 3,4 bis 8,7 m); echte Kette = … | Teil erledigt: Stoffe und Verdeckung verdrahtet (game/scripts/Stadtansicht.Klappbruecke.cs:73-108); Rest: gestreckte Kettenglieder |
| D275 | weiter offen | nein | (Klappbrücke Einbau) Kartenwerkstatt und Vorschau (Stadtansicht.Kartenwerkstatt.Wasser.cs, Kartenbild) zeigen die … | src/Reichsgilde.Core/Kartenwerkstatt/Kartenentwurf.Wasser.cs:281 Wasserplan ohne klappbruecke |
| D276 | nur im Spiel prüfbar | nein | (Klappbrücke Schranken) Das Warten der Passanten ist nur Anzeige: Eine Figur, die von außen auf die zu Schranke zugeht, … | Warten an den Schranken ansehen (game/scripts/Stadtansicht.Klappbruecke.cs:33) |
| D280 | nur im Spiel prüfbar | nein | (Mensch-Nachtrag) Ungesehen im Spiel (nur Blender-Rechenvorschau, Godot --headless): Schiefer (Stufe 3) und Ziegel (Stufe 2) … | Mensch-Nachtrag im Bild ansehen (game/scripts/Stadtansicht.Karte.cs:328) |
| D283 | wartet auf den Nutzer | nein | (Häuser-Feinschliff) Im Klicktest (Vulkan, Pixel-Look aus, 17.11.2026) gesehen: Behang in gedämpfter Hausfarbe mit Saum und … | Behang bei blauer Hausfarbe |
| D285 | weiter offen | nein | (Rathaus-Reste) Das erste Betreten des Rathauses je Sitzung kostet in Köln noch rund 0,5 s mehr als die weiteren: Das … | Fernbild erst beim ersten Betreten; game/scripts/Stadtansicht.Rathausneubau.cs |
| D286 | weiter offen | nein | (Rathaus-Reste) Die Fensterblick-Probe läuft nur noch bei Starts mit Startoptionen; bei so einem Start kostet sie weiter … | Fensterblick-Probe nur bei Startoptionen; docs/bereiche/darstellung.md:263 |
| D287 | weiter offen | nein | (Rathaus-Reste) Windeisen und Rahmen haben nur die Fenster des Rathauses innen; das Bleinetz außen (bleinetz.gdshader) und … | außen unverändert; game/assets/shader/bleinetz.gdshader |
| D288 | weiter offen | nein | (Rathaus-Reste) Alle Messungen liefen auf belasteter NAS (Last 5–20, Tests anderer Mitglieder); eine freie NAS gab es am … | Hinweis zu Messzahlen; keine Nachmessung des Blendetests auf freier NAS gefunden |
| D290 | weiter offen | nein | (Wohnhaus Elb, Stufe 1) Efeu liegt als Textur im Putzband, das 8 m waagerecht kachelt: drei Ranken je 8 m Wand, auch am Fuß … | Efeu als Textur im Putzband; docs/bereiche/darstellung.md:267 |
| D292 | weiter offen | nein | (Wohnhaus Elb, Stufe 1) Prüfung 36 (Fahne frei vom Schlot im Bild der Stadtkamera) zeigt bei den Grundformen 1 und 3 im … | tools/modelle/neubau/wohnhaus_elb_messen.py:760 Pflicht weiter nur für Grundform 4 |
| D295 | nur im Spiel prüfbar | nein | (Wohnhaus Elb) Grafikspeicher: Häuser-Array 10 Ebenen, AO-Array 9, Innen-Arrays 9 und 8 Ebenen, nicht auf der GPU gemessen. | Grafikspeicher auf der GPU messen (game/scripts/Stadtansicht.Neubau.cs:169) |
| D298 | nur im Spiel prüfbar | nein | (Wohnhaus Elb, Stufe 2/3) Im Pixel-Look verliert der Schiefer seine Struktur und wird graubraun (Klicktest des Teamleiters, … | Schiefer im Pixel-Look ansehen (game/assets/shader/building_trim.gdshaderinc:17) |
| D299 | nur im Spiel prüfbar | nein | (Wohnhaus Elb und Halbling, Stufe 1 Grundform 3; Häuser-Feinschliff 2) Blick ganz nach rechts: Die Rückwand unter der … | Innenblick der Grundform 3 (tools/modelle/neubau/wohnhaus_halbling_s1.py:41); wie viel Wand zu sehen ist, nur im Bild |
| D300 | wartet auf den Nutzer | nein | (Wohnhaus Halbling, Stufe 3, Klicktest 19.11.2026) Der Treppengiebel sitzt nur am Giebel der Haustürseite, der hintere … | Treppengiebel nur vorn |
| D301 | nur im Spiel prüfbar | nein | (Wohnhaus Halbling, Stufen 2 und 3) Hauswappen innen an der Stirn des Schlots über der Herdhaube (die Regel „hoch, nicht an … | Hauswappen am Schlot (tools/modelle/neubau/wohnhaus_halbling_s23.py:52); „zur Kenntnis für den Klicktest“ |
| D302 | weiter offen | nein | (Wohnhaus Halbling, Stufe 1) Prüfung 36 (Fahne frei vom Schlot im Stadtblick) bei Grundform 1 und 3 im Blick 315° … | tools/modelle/neubau/wohnhaus_halbling_messen.py:858 Pflicht weiter nur für Grundform 4 |
| D305 | ungeprüft | nein | (Wohnhaus Elb, Stufe 1) 12c nach dem Grundlicht unter der Galerie noch 13 Stellen: Balkenseiten unter der Galerie mit … | Zahl der Stellen entsteht nur durch Prüfung 12c in Blender (hier nicht vorhanden); Innenmodelle am 27.12. geändert (Commit dabb5cef6) |
| D308 | ungeprüft | nein | (Wohnstuben, Blick beim Umschauen; Feinschliff 2, nur gerechnet, nicht geändert) Prüfung 38 sieht nur das Standardbild. … | Anteile entstehen nur durch eine Blickrechnung in Blender (hier nicht vorhanden); Innenmodelle am 27.12. geändert (Commit dabb5cef6) |
| D309 | wartet auf den Nutzer | nein | (Wohnhaus Elb, Efeu; Nachbesserung 21.11.2026) In drei Häusern bleibt der Efeu spärlich, weil die Hülle schon an der … | Efeu an drei Elbenhäusern |
| D310 | weiter offen | nein | (Wohnstuben Mensch und Zwerg, Stufe 2/3; Nachbesserung 21.11.2026) Das Holzband der Wohnstuben ist fast schwarz (Albedo … | nachgemessen: Band „balken“ in texturen/neubau/innen_ebenen_albedo.png linear 0,010 (Mensch) und 0,006 (Zwerg), also weiter fast schwarz |
| D320 | nur im Spiel prüfbar | nein | (Dom katholisch) Evangelische Einrichtung und Simultankirche sind im Spiel nur auf der Greybox (Glaubensfreiheit = … | Einrichtungen im Spiel ansehen; --domglaube zeigt sie (docs/STARTOPTIONEN.md), stellt aber keinen Stadtglauben ein |
| D328 | weiter offen | nein | (Bodenflecke) Der Vorplatz des Kölner Doms nutzt ein 512er-Bild über rund 40 m: aus der Nähe (Zoom 25) ist das Pflaster … | game/scripts/Stadtansicht.Bodenfleck.cs:14 nur zwei Größenklassen |
| D329 | weiter offen | nein | (Bodenflecke) Der gerechnete Fleck der Werkstätten deckt auf ebenem Grund das ganze Grundstück samt Zaunhof plus 1,8 m; an … | game/scripts/Stadtansicht.Bodenfleck.cs:213 Fleck um den ganzen Sockel plus Rand |
| D330 | nur im Spiel prüfbar | nein | (Bodenflecke) Schlussmessung auf dem Grafik-PC steht aus (NAS: kein Unterschied über dem Rauschen). | Schlussmessung auf dem Grafik-PC (game/scripts/Stadtansicht.Bodenfleck.cs:6) |
| D331 | weiter offen | nein | (Häuserzeilen PR 5) Die Häuser der Zeilen lassen sich nicht betreten (wie die Einwohnerhäuser vorher; anklicken geht seit … | game/scripts/Stadtansicht.Zeilen.cs ohne Betreten |
| D336 | nur im Spiel prüfbar | nein | (Stadtpalais s4 / Stadthof s5) Klicktest am Grafik-PC steht aus (Außen, Innenräume, Gerüst und Leerstand, Brand, Pixel 2 und … | Klicktest Stadtpalais und Stadthof (Neubauten s4/s5: game/daten/katalog.json:138) |
| D337 | nur im Spiel prüfbar | nein | (von modelle) Die Raummodule der Menschen im Stadtpalais und Stadthof (Hinterzimmer, Bibliothek) sind im Bericht des … | Raummodule auf schwarze Verdeckung ansehen (tools/modelle/neubau/wohnhaus_zwerg_neu_messen.py:296) |
| D341 | nur im Spiel prüfbar | nein | (L-Eckhaus) Im Godot-Fenster nicht gesehen: Lage des Rahmens (Kreuzung links, Hauptstraße vorn; gedreht bei Querweg rechts) … | L-Eckhaus im Fenster ansehen (game/scripts/Zeilenplan.cs:109) |
| D342 | nur im Spiel prüfbar | nein | (Köln P3a, Mauer) Klicktest der NAS für die Nachbesserung v2 offen (dasselbe nas_klicktest_p3a.sh, Paket … | Klicktest Mauer Köln (game/daten/katalog.json:45) |
| D344 | weiter offen | nein | (Köln P3a, Mauer) Die Deutzer Mauer nimmt das allgemeine stadtmauer.glb (alle Karten) und bleibt bei der Bibliotheksschicht; … | game/daten/katalog.json:44 ein stadtmauer-Modell für alle Karten |
| D351 | wartet auf den Nutzer | nein | (Kölner Dom innen, Lizenz und Lore) WELT.md: Absatz „Im Innern“ aus dem Konzept (Vorschlag, Nutzer DI-4: im PR mitliefern); … | Absatz „Im Innern“ steht in docs/WELT.md:72; eine Freigabe ist nirgends vermerkt |
| D353 | nur im Spiel prüfbar | nein | Passanten, Körper Stufe 20. In der Nahsicht Halslinie, kantige Achselschatten und Hosensaum besonders bei Zwergen und … | Körper wurden am 27.12. geändert (Commit 2f12e4fcb); Halslinie, Achseln, Saum nur in der Nahsicht zu beurteilen |
| D354 | weiter offen | nein | Vor den Arbeitsclips die Achselform bei nach vorn und unten gerichtetem Arm prüfen. Ab etwa 32° Vorschwung lässt sie nach, … | Arbeit läuft noch am Arbeitsmodell (game/scripts/FigurenBaukasten.cs:99); eine Prüfung der Achsel ist nirgends vermerkt |
| D363 | nur im Spiel prüfbar | nein | (Stadttracht G-1) Offene Formfehler: Mulde im Leinen auf der Schulter von m_w1, kleine helle Kerbe an der Innenkante links … | Kleiderdateien am 27.12. geändert (Commit 2f12e4fcb); Formfehler nur im Bild zu beurteilen |
| D367 | nur im Spiel prüfbar | nein | (Stadtköpfe, Haaransatz) Ganz nah bleiben bei der Elbin mit hochgestecktem Haar feine helle Schlitze zwischen den Haarkarten … | Frisuren am 27.12. geändert (Commits 079acdb59, 29699ce6f); Schlitze nur im Bild zu beurteilen |
| D371 | weiter offen | nein | (Versehrungen VS-1, Ausbau) Hinkgang: Die gebackene Stufe (VAT) des Arbeitsmodells zeigt noch den gesunden Gang; andere … | game/scripts/Stadtansicht.Koerper.cs:413 Hinken am Skelett nur für Stadtgewand; Stadtansicht.Versehrung.cs:16 |
| D372 | weiter offen | nein | (Versehrungen VS-1, Ausbau) Augenklappe: Elben, Zwerge, Halblinge, Orks und Oger (Porträtköpfe, gemalte Bilder), Frauen und … | game/scripts/Stadtansicht.Versehrung.cs:16 „Gebaut für den Menschenmann … Fernstufen zeigen noch nichts“ |
| D380 | nur im Spiel prüfbar | nein | (Verstärkte Eichentür) Noch ohne Bild: Dieb und Wirt (1,054 in der Breite gestreckt), Schmied Stufe 2. Symbol der … | Bilder Dieb, Wirt, Schmied 2 fehlen; das Symbol oberflaeche/icons/einrichtung_eisentuer.png angesehen: Holztür mit Beschlag (ob das der alte Stand ist, muss jemand beurteilen) |
| D383 | nur im Spiel prüfbar | nein | Boden (Schritt 5h): Die Stube blieb im Spiel nach Laden, Brand, Abriss und Neubau frei (27.12.2026, … | Haus auf Kachelgrenze, Reparatur, Köln ansehen (game/scripts/Stadtansicht.Gras.cs:13) |
| D385 | weiter offen | nein | (Dom der Ahtnen) Der Geistliche steht fest und atmet nur, er blinzelt nicht. Von ganz nah und von der Seite sieht man dünne … | game/scripts/Domgeistlicher.cs ohne Blinzeln |
| D386 | weiter offen | nein | (Dom der Ahtnen) Zwerge und Halblinge passen nicht ins Gewand; hat einer von ihnen das Amt, steht die feste Person der … | game/scripts/Domgeistlicher.cs:22 nur Elben und Menschen passen ins Gewand |
| D387 | wartet auf den Nutzer | nein | (Dom der Ahtnen) Die Säulenkerzen gibt es nur im ahtnischen Dom; ob die anderen Glaubensrichtungen sie auch bekommen, ist … | Säulenkerzen auch in anderen Domen |
| D391 | weiter offen | nein | (S2) Rest der abgenommenen Staubhülle, nur bei Nutzerwunsch ändern: An sehr schmalen Wandstücken (Erker, Türmchen) ragt eine … | game/scripts/BauStaub.cs seit dem 24.12. unverändert; nur bei Nutzerwunsch ändern |
| D393 | nur im Spiel prüfbar | nein | (Schmied Stufe 3, Reste) Ladentheke von keinem Blickpunkt gut zu sehen; Klick aufs Lagerregal und Schadensbild nach dem … | Blickpunkte, Klick, Bildzeit Schmied 3 (tools/modelle/schmied_innen.py:717) |
| D397 | wartet auf den Nutzer | nein | (Bogentor, ET-5) Das Nebentor (Bedienung_Karren_Hoftor) bleibt auf allen drei Stufen das alte Holztor mit Bändern, bis der … | Nebentor als Bogentor |
| D408 | weiter offen | nein | (S2, Baugerüst) Am Hang enden die äußeren Pfosten links an der Sockelkante, 15 bis 120 cm über dem Gelände, bei Steinmetz … | game/scripts/BauGeruestPlan.cs:529 Pfosten beginnt auf der Schwelle oder bei −0,15 m, nicht am Gelände |
| D409 | weiter offen | nein | (S2, Baugerüst) Beginnt neben einem schon eingerüsteten Haus ein Neubau auf freiem Land, rückt dessen Gerüst erst beim … | game/scripts/Stadtansicht.S2.cs:157 und :652 Gerüstplan entsteht beim Bau, kein Nachrechnen für das Nachbargerüst |
| D412 | nur im Spiel prüfbar | nein | (Hof der Schmiede, 26.12.2026) Bei dünnem Schnee und Tauwetter liegen im Hof weniger Schneeflecken als ringsum; vermutlich … | Schneeflecken im Hof ansehen (game/scripts/Stadtansicht.Bodenfleck.cs:12) |
| D413 | weiter offen | nein | (Schmiede Stufe 2, Teamleiter, 25.12.2026) Blasebalg, Hebel und Griff sollen sich mit der Figur mitbewegen (heute stehen sie … | Blasebalg und Hand bewegen sich nicht mit; docs/bereiche/darstellung.md:401 |
| D414 | weiter offen | nein | (Schmiede Stufe 2, Prüfer, 25.12.2026) Beim Ausholen geht der Hammer von Elb, Elbin und Ork durch die Kante des Rauchfangs … | neubau/schmied_s2.glb und schmied_s2_ausstattung.glb seit dem Befund (Commit 320cb8933, 25.12.) unverändert |
| D416 | nur im Spiel prüfbar | nein | (Kleiderdatei, Charaktereditor) Das breite Band am Hals endet 17 bis 18,5 mm hinter der Leinenkante, geglättet ist der … | seit dem Eintrag Kleiderdateien geändert (Lieferung 5: Form unverändert; 27.12. Hals und Finger); Stufe nur nah im Editor zu sehen |
| D417 | weiter offen | nein | (Kleiderdatei, Sitzen) In einer Sitzhaltung verdeckt das Hemd den Riemen (Mann vorn 8,9 mm, Frau hinten 9,3 mm). Das gehört … | kein Sitzrock in game/scripts und tools/modelle |
| D418 | nur im Spiel prüfbar | nein | (Kleiderdatei, Rücken des Manns, 26.12.2026) Mit Lichtstufen (Pixel-Look) und Licht von der Seite stehen laut fünfter … | „nur im Bild zu beurteilen“; Kleiderdateien am 27.12. geändert (Commit e42a23730) |
| D419 | nur im Spiel prüfbar | nein | (Charaktereditor, Aufbau der Figur, 26.12.2026) Der größte Einzelschritt beim Aufbau der ganzen Figur dauert auf der NAS bis … | Aufbauzeit am PC messen (Messauftrag, ohne Spiel nicht prüfbar) |
| D420 | weiter offen | nein | (Körper, 26.12.2026) Im Repository doppelt: Jeder der acht Körper trägt die Bilder für Zähne, Zunge und Augen seines … | nachgesehen: koerper/m_m1.glb, m_w1.glb, z_m1.glb tragen Zahn-, Zungen- und Augenbilder selbst |
| D421 | weiter offen | nein | (Arbeitsmodell, Tragen, 25.12.2026) Beim Tragen folgt der lange Rock des alten Arbeitsmodells den Beinen nicht: Beim Mann … | game/scripts/FigurenBaukasten.cs:99 Sonderrollen weiter am Arbeitsmodell |
| D422 | nur im Spiel prüfbar | nein | (Porträthaar, 25.12.2026) Im Porträt der unteren Leiste hängt langes Haar (Frisur m07, Startwert 7) in dünnen Strähnen bis … | Eintrag auf main neu gefasst („(Porträthaar) Langes offenes Haar … am PC ansehen“): der NAS-Befund ist weg, die Ansicht am PC steht aus |
| D426 | nur im Spiel prüfbar | nein | (Vorwärmen, 26.12.2026) Nur beim ersten Start mit leerem Speicher: Beim Setzen der Häuser und wenige Sekunden nach dem … | Pipelines beim ersten Start nur im Lauf messbar; eine Untersuchung der Modelle ist nicht vermerkt |
| D428 | nur im Spiel prüfbar | nein | (Räume Weg 2, Menschenfrau, 26.12.2026) Unter der Haube stehen an der Schläfe zwei dunkle, spitze Haarzipfel hervor (gesehen … | Haaransatz und Kopf der Menschenfrau am 27.12. geändert (8692bd4b4, f4ccfcb75); nur im Bild zu beurteilen |
| D429 | nur im Spiel prüfbar | nein | (Räume Weg 2, Menschenfrau, 26.12.2026) Im Sitzen liegt über dem Gürtel ein dunkler Schatten auf dem Bauch. | Körper m_w1 am 27.12. geändert (f4ccfcb75); Schatten nur im Bild zu beurteilen |
| D432 | erledigt (28.12.) | nein | (Beenden, 26.12.2026) Beim Einzug baut das Spiel alle Wohnhäuser in einem einzigen Bild (NAS 35 bis 97 s). Wer davor … | über viele Bilder verteilt (game/scripts/Wohnbauregel.cs) |
| D434 | erledigt (28.12.) | nein | (Wimpel zum Festmarkt, bekannte Schwäche) Die sieben Stangen am Alten Markt sind kein Hindernis für die Wege: Selten geht … | game/scripts/Stadtansicht.Festmarkt.cs:67-75 Stangen als Hindernis, solange sie stehen (WimpelImWeg) |
| D436 | nur im Spiel prüfbar | nein | (Warenkisten) Ladezeit des ersten Raums mit Kisten messen. | Ladezeit messen (game/scripts/Stadtansicht.Warenkisten.cs:6) |
| D437 | nur im Spiel prüfbar | nein | (Warenkisten) Im Pixel-Look sind die Brandzeichen aus einigen Blicken (Schmied, Blick 0 und R1) nur als dunkler Fleck zu … | seit dem Eintrag Zeichen auf allen vier Seiten (Commit 815437dee); Lesbarkeit nur im Pixel-Look zu sehen |
| D438 | weiter offen | nein | (Warenkisten) Bei vollem Lager steckt der rechte Blick des Predigers in einem Stapel (schon früher mit den Quadern). Die … | tools/modelle/prediger_innen.py:182 Blickpunkte unverändert |
| D440 | nur im Spiel prüfbar | nein | (Innenrelief, 26.12.2026) Beim ersten Umschalten von Niedrig oder Pixel-Look im Raum läuft der Aufbau in einem Bild, ein … | Ruckler „gelesen, nicht gemessen“ und Höhenlinien nur im Spiel; game/scripts/Innenrelief.cs |
| D442 | weiter offen | nein | (Nachtlichter, 27.12.2026) Bei der Arbeit steht die Fackel noch in der Linie des Unterarms, in der gebackenen Arbeitsstufe … | game/scripts/Stadtansicht.Nachtlichter.cs:461 geneigte Fackel nur über die Traglichtregel |

#### Kern

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| K1 | weiter offen | gekürzt | (5) Bauen im Umland (Höfe und Gärten an Vorkommen) und in Köln (die Kölner Karte hat noch keine Wohnhausplätze); Verfall von … | Teil erledigt (Köln hat Bauzonen, docs/bereiche/leveldesign.md:131); Rest: Vorkommen nur Kartengröße (Stadtkarte.cs:518), Sanierung fester Anteil (Baudaten.cs:46) |
| K2 | weiter offen | nein | (6) Multiplayer, Zuschauer-Modus | Zuschauer-Modus fehlt; die Partie kennt seit 28.12. mehrere Menschen (docs/entwuerfe/mehrspieler-gleichheit-2312.md Befunde 1, 5 behoben) |
| K7 | weiter offen | nein | (–) Unfälle und Laune im Umland (Grube, Steinbruch …) und in Betrieben ohne Ware – bisher nur in Werkstätten mit Ware (PR … | src/Reichsgilde.Core/Wirtschaft/Werkstattwesen.cs:126 nur Betriebe mit Werkstattregeln |
| K10 | wartet auf den Nutzer | nein | (Nutzer, Balancing) Z6 (Statut C +15–25 %) ist verfehlt, schon vor PR #177 (+2 %, jetzt 0 %): Bei den Warenwerten bleibt der … | Ziel anpassen oder Statut C stärken |
| K12 | weiter offen | nein | (Balancing) Einrichtung über 5 Jahren, nicht Teil der Entscheidung zu PR #177: Rechenbretter 8 J., Lederhandschuhe von Wirt … | game/daten/wirtschaft.json:1238, :1276 Stücke unverändert vorhanden; Amortisation nicht neu gemessen |
| K13 | weiter offen | nein | (Balancing) Im Bericht misst „Einrichtung simuliert“ seit dem Einrichtungskauf der KI nur den Vorsprung durch den früheren … | kein Messspieler ohne Einrichtungskauf in tests/ gefunden |
| K14 | weiter offen | nein | (Schiffshandel) Die KI handelt nur über den Markt; Ware aus eigenen Lagern verschiffen (Hinfracht) bzw. Rohstoffe für die … | src/Reichsgilde.Core/Ki/KiRivale.Schiffe.cs:8 „nicht aus den Lagern ihrer Betriebe“ |
| K15 | weiter offen | nein | (Balancing) Statisch (Startpreise) außerhalb ±15 %, simuliert im Band: Dieb +19 / +31 / +31 % (die Rechnung kennt Fang und … | docs/WIRTSCHAFTSMODELL.md:2402 spätere Messung nur für Berufe simuliert; statische Abweichung nicht neu belegt |
| K17 | wartet auf den Nutzer | nein | Der Start mit Anfängern drückt die ersten Jahre: Schmied mit einem Betrieb nach 5 Jahren 4.990 statt 6.833 Gulden, nach 10 … | ob der schwere Start gewollt ist |
| K19 | weiter offen | nein | (Balancing) Stadtkasse gegen das Ziel aus Balancing 2 („0 bis leicht im Plus“), Mittel aller Jahre mit Datenversion 113: … | docs/WIRTSCHAFTSMODELL.md:3321 dieselben Werte (−368, +4.650, −1.271) |
| K20 | wartet auf den Nutzer | nein | (Balancing) Elben verlieren im Mittel aller Berufe etwa 5 % gegen Menschen (Familie und Volk −8 %, Talente +4 %; Haushalt … | Haushalt der Elben senken oder nicht |
| K21 | weiter offen | nein | (Balancing) Halbling-Dieb und Zwerg-Geldleiher bleiben weit vor dem Menschen (Völkerboni ±3 %, 20 Jahre, 30 Startwerte: … | tests/Reichsgilde.Core.Tests/Balancingbericht.cs:135 Schalter da, Zerlegung nicht belegt |
| K23 | erledigt | ganz | (Mehrspieler) Reihenfolge aus Dictionary/HashSet nach Remove und Laden durchsehen (Bewerbungen im Rat, Karrenladung und … | Durchsicht aller Felder mit Remove gemacht: docs/entwuerfe/mehrspieler-gleichheit-2312.md:39 (nur Nr. 11, behoben: src/Reichsgilde.Core/Politik/Stadtkasse.cs:48) |
| K26 | weiter offen | nein | (Erbgut) Angeborene Züge und Erbgut hängen nicht zusammen (Stark ohne Muskelkraft, Schön ohne Gesicht). Empfehlung: erst mit … | src/Reichsgilde.Core/Dynastie/Familienbuch.Erbgut.cs:24 würfelt aus der Volkskurve, ohne Züge |
| K27 | weiter offen | nein | Ein Betrieb, dessen Platz am selben Knoten des Karrennetzes hängt wie der Markt, bekommt die feste Fahrzeit statt der … | src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.Fahrzeit.cs:462 leere Stücke → feste Fahrzeit |
| K28 | weiter offen | nein | (Gelände) Höhenkarten: Am Rand des Bildes entsteht eine Kante, wenn das Gelände daneben anders hoch liegt (Punkte außerhalb … | Kartenentwurf.Gelaende.cs:171 Höhenimport ohne weichen Rand |
| K30 | weiter offen | nein | (–) Ohne Weg zum Markt gilt die feste Fahrzeit (30 / 120) und ist dann schneller als für einen verbundenen Nachbarn. Die … | src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.Fahrzeit.cs:462 ohne Weg feste Fahrzeit |
| K31 | wartet auf den Nutzer | nein | (–) Köln, Umland: Die Umlandbetriebe der KI-Häuser fahren mit dem Ochsenkarren im Median 263 Minuten (main 116), stehen 16 % … | Umland/Karren der KI; Ochsenkarren heißt seit Datenversion 99 Pferdekarren mit gleichen Werten (KiRivale.Umland.cs:8) |
| K33 | weiter offen | gekürzt | (Balancing, Sitzplätze) Seit Datenversion 67 wollen 9–15 % mehr Gäste in die Schänken (bewirtet, ohne Ware, ausgefallen … | Teil erledigt: Einwohner-Grenze skaliert (Gastwirtschaft.cs:216, einwohnerBezug 17, Commit ae0c9dc50); Ursache der 9–15 % offen. Hinweis: „Ursache der 9–15 % offen“ wohl überholt (docs/WIRTSCHAFTSMODELL.md:1837, docs/bereiche/archiv/kern.md:814: Schänke ab Mittag voll); kern entscheidet |
| K34 | wartet auf den Nutzer | nein | (Balancing, Jahreszeiten) Der Wirt mit einem Betrieb verliert mit den Jahreszeiten nach dem Schiffsverkehr noch 4–7 % … | Wirt und Weingeist im Winter |
| K35 | weiter offen | nein | (Balancing, Jahreszeiten) Ausbau in der Greybox: ein Bankrott in 80 Partien mit Jahreszeiten (mit dem Schiffsverkehr, auch … | in docs/WIRTSCHAFTSMODELL.md keine Untersuchung des einen Bankrotts gefunden |
| K36 | weiter offen | nein | (Designfrage, aus der Prüfung des Schiffsverkehrs) Mit dem Schiffsverkehr bekommt das erste Haus in der festen Reihenfolge … | src/Reichsgilde.Core/Ki/KiRivale.Schiffe.cs:35 feste Reihenfolge |
| K37 | wartet auf den Nutzer | nein | (Designfrage) Soll auch der Verwalter des Spielers im späten Herbst Wintervorrat anlegen (heute nur die KI)? Empfehlung: … | Wintervorrat: nur KI (KiRivale.Jahreszeiten.cs:30) |
| K38 | weiter offen | nein | (Hafen ruht) Schmied in der Greybox −9 % gegenüber Schiffshandel (Köln im Ziel); ggf. Landhandel-Nachfrage der Schmiedewaren … | game/daten/wirtschaft.json:2342 Abschnitt landhandel; Nachstellen nicht belegt |
| K40 | erledigt (28.12.) | nein | (Raster-Bauzonen) Wird eine berechnete Zone in der Werkstatt von Hand verändert, bleibt sie „berechnet“ und fällt bei der … | src/Reichsgilde.Core/Kartenwerkstatt/Kartenentwurf.cs:1119 jede Änderung von Hand löscht Berechnet |
| K41 | weiter offen | nein | (Raster-Bauzonen) Die Messstadt hat ihre vier Vorstadt-Zonen noch von Hand (Messkarte, bewusst); Kern und Mauerring kommen … | game/karten/messstadt.json: Zonen VON, VOS, VWN, VWS ohne „berechnet“ |
| K42 | wartet auf den Nutzer | nein | (Raster-Bauzonen, Designfrage) Restflächen „klein“ unter 24 Feldern, in die ein Gebäude passt (z. B. 20 Felder = 4 × 5 … | Mindestgröße der Restflächen |
| K43 | weiter offen | nein | (Testzeit) Pruefe.Wahr/Pruefe.Gleich mit Meldung als Funktion (Überladung in Program.cs), damit Meldungen in Schleifen erst … | tests/Reichsgilde.Core.Tests/Program.cs:293 keine Meldung als Funktion |
| K45 | weiter offen | nein | (Lebensweise) Ein Erbe oder Ehepartner, der diese Rolle verliert (neues Testament, Witwer nach dem Erbfall), behält … | src/Reichsgilde.Core/Dynastie/Familienbuch.Lebensweise.cs:101 nur Oberhaupt, Erbe, Ehepartner lernen |
| K47 | weiter offen | nein | (Stress) „Preise verfallen“ misst den Preisfaktor der eigenen Werkstattware am Jahresende gegen eine feste Schwelle (1,1 × … | src/Reichsgilde.Core/Dynastie/Familienbuch.Stress.cs:383 feste Schwelle am Preisfaktor |
| K48 | weiter offen | nein | (Geheimnisse) Ein Ehebruch ist abstrakt (Entscheidung des Nutzers): keine zweite Person, keine Kinder daraus. Mit einer … | src/Reichsgilde.Core/Geheimnisse/Geheimnisdaten.cs:6 Ehebruch abstrakt (spätere Idee) |
| K49 | weiter offen | nein | (Geheimnisse) Schulden entstehen fast nur bei Ratsherren (von Hand gewürfelt): Ein KI-Oberhaupt hat am Jahresende so gut wie … | src/Reichsgilde.Core/Geheimnisse/Geheimniswesen.Entstehen.cs:117 Schulden-Geheimnis nur bei Minus oder hohen Krediten |
| K50 | weiter offen | nein | (Geheimnisse) Ein Mord entsteht nur, wenn das Opfer an der Krankheit stirbt, die ein Anschlag (Krötenschleim der Unterwelt, … | src/Reichsgilde.Core/Geheimnisse/Geheimniswesen.Entstehen.cs:85 Mord nur über diesen Weg |
| K51 | weiter offen | nein | (Kartenprüfung) Nach Gelände-, Boden- und Felsstrichen rechnet die Prüfung weiter alle Regeln, nur in Häppchen (Köln 30–50 … | Entscheidung „erst bauen, wenn sie stört“; Kartenpruefung.cs:321 |
| K52 | weiter offen | nein | (Kartenprüfung) Das Netz der Startwege rechnet nach Geländestrichen nicht neu (Entscheidung vor „Kartenprüfung … | Netz der Startwege; Kartenpruefung.cs:306 |
| K53 | weiter offen | nein | (Kartenprüfung) Längste Häppchen in Köln nach einem neuen Weg (Messhilfe auf diesem Zweig): ein Weg im Wasserplan bis 4–6 ms … | Messwerte; Kartenpruefung.cs:657 Häppchen |
| K55 | weiter offen | nein | (Personal-Nacharbeit) Die Gulden-Rechnung von Dieb und Wache stützt sich auf Annahmen (WIRTSCHAFTSMODELL … | src/Reichsgilde.Core/Wirtschaft/Kalkulation.cs:338, docs/WIRTSCHAFTSMODELL.md:2286; getrennte Buchfelder nicht belegt |
| K56 | weiter offen | nein | (Versehrungen) Einarmig ist nicht gebaut (Entscheidung des Nutzers, 14.11.2026): kommt erst mit einem Kampf-Ereignis (Duell, … | „einarmig“ nicht in src und game/scripts |
| K59 | weiter offen | nein | (Balancing, Startaufstellung) Entscheidung Nutzer 11.11.2026: SO LASSEN – die gelosten KI-Häuser sind erstmal schwächer … | docs/WIRTSCHAFTSMODELL.md „Startaufstellung“; Nutzerentscheidung „SO LASSEN“, die Option bleibt für später |
| K63 | weiter offen | nein | (Klappbrücke) In Köln fährt heute kein Karren über den Rhein (jedes Haus hat seinen Markt auf seiner Seite, zum Hafen ist es … | game/daten/wirtschaft.json:863 Abschnitt klappbruecke; Wartezeit in Köln nicht neu gemessen |
| K64 | weiter offen | nein | (Lagen, Balancing) Parfumeur (−4,7 %) und Steinmetz (−4,0 %) liegen mit den Lagen knapp außerhalb ±3 % (60 Startwerte, … | game/daten/wirtschaft.json:512 (Jasmin); Messung steht aus |
| K65 | weiter offen | nein | (Lagen) Später aus dem Entwurf: Verlauf je Lage (Sturmbruch erst viel, dann knapp), eigene Lagen für Dieb, Geldleiher und … | game/daten/wirtschaft.json:2417 Lagen mit Titel und Text, kein Verlauf je Lage |
| K68 | weiter offen | nein | (Nur noch Bauzonen, Tests) HafenRuhtTests „Schalter an“: Die Kette „bitgleich mit dem Kern vor dem Schalter“ endet am … | tests/Reichsgilde.Core.Tests/HafenRuhtTests.cs:255 „bis 16.11.2026“ (Hinweis, keine Aufgabe) |
| K69 | weiter offen | nein | (Nur noch Bauzonen, Balancing-Bericht) Abschnitt 4 misst 1/3/5/7 KI-Häuser (acht Häuser mit dem Spieler; mehr lost das Spiel … | Hinweis zur Vergleichbarkeit; tests/Reichsgilde.Core.Tests/Balancingbericht.Teile.cs:46 |
| K70 | wartet auf den Nutzer | nein | (Nur noch Bauzonen, Kartenwerkstatt) Eine Karte ganz ohne Startbelegung (weder Farbe des Spielers noch KI-Haus) bleibt ein … | src/Reichsgilde.Core/Kartenwerkstatt/Kartenpruefung.cs:1123 weiter Fehler bei Stadtregeln |
| K71 | wartet auf den Nutzer | nein | (Nur noch Bauzonen, Balancing – Entscheidung Nutzer) Das Los streut die Startwege weit: Greybox 65 m im Mittel (1–112 m), … | Startwege der Rivalen |
| K74 | wartet auf den Nutzer | nein | (Zufallsgegner, an Leveldesign) Die Umlandbetriebe der Umland-Startplätze heißen in den Karten weiter nach den früheren … | game/karten/koeln.json weiter „Grube Overstolz“ |
| K76 | wartet auf den Nutzer | nein | (Zufallsgegner) Namen: Ein KI-Haus würfelt aus den Namen der Stadt und denen seines Volkes in einem Topf (Köln: 7 Namen der … | Namen der Stadtgeschlechter |
| K77 | weiter offen | nein | (Zufallsgegner) Direktstart ohne Menü (--karte=…) stellt jetzt drei gewürfelte KI-Häuser auf wie die Vorwahl im Menü (vorher … | tests/Reichsgilde.Core.Tests/Bauortmessung.cs:29 zählt weiter über Kartenhaeuser.Anzahl (Hinweis) |
| K78 | weiter offen | nein | (Karren selbst) Nach K4 (Hafen, Einkauf ohne Spanne) liegt der Selbstfahrer etwa gleichauf mit dem Verwalter … | Hinweis zum Selbstfahrer; docs/bereiche/kern.md |
| K81 | weiter offen | nein | (Charaktereditor) Namen der Kopfformen (Kopfkatalog, „mensch_m1“) mit dem Kopfpaket des Grafik-PCs abgleichen; die Kennungen … | src/Reichsgilde.Core/Dynastie/Kopfwahl.cs:23 Kopfkatalog, Abgleich nicht belegt |
| K82 | weiter offen | nein | (Häuserzeilen PR 1) Noch nicht gebaut: Völker der Kulissen (Halblinge am Zeilenende, nach den Einwohnern – in PR 3 nicht … | Keilstück nur in game/scripts/Zeilenplan.cs:12, nicht im Kern |
| K84 | weiter offen | nein | (Häuserzeilen PR 2) Ein Brand zerstört heute kein Haus: Der Blitz trifft seit 02.12.2026 auch die Häuser der Zeilen („ein … | src/Reichsgilde.Core/Gefahren/Blitzwesen.cs:308 Brand entfernt kein Haus |
| K87 | ungeprüft | nein | (H12) Die Greybox hat für eine neue Werkstatt nur 9 Stellen an den Fronten (5 ohne Abriss-Geld); mit der freien Form waren … | Zahl der Stellen braucht einen Lauf des Kerns (kein dotnet hier); Karte nach dem Eintrag geändert (Commit 54c939582, 12.12.) |
| K89 | weiter offen | nein | (Häuserzeilen, Startfairness) Das Maß „Startweg gegen das Mittel desselben Hauses“ im Balancing-Bericht vergleicht KI-Häuser … | tests/Reichsgilde.Core.Tests/Balancingbericht.Teile.cs:46 vergleicht über den Hausnamen |
| K92 | wartet auf den Nutzer | nein | (Füllhäuser, 05.12.2026) Die Greybox fasst auch mit jedem vierten Füllhaus (36 Hausplätze) nicht jeHaus × Häuser und bleibt … | Füllhäuser in der Greybox |
| K100 | weiter offen | nein | (Dauertest) Spielstände aus Köln, die schon mit zwei gleichnamigen Gruben begonnen haben, lädt der Kern weiter nicht („steht … | Start verhindert Doppelnamen (Commit 8710b33bc), alte Stände: Stadtkarte.cs:1020 meldet weiter den Fehler |
| K102 | weiter offen | nein | (Mehrspieler, Prüfung 23.12.2026) Offene Befunde mit Vorschlag in … | docs/entwuerfe/mehrspieler-gleichheit-2312.md Befunde 1 und 9 seit 28.12. behoben; 2, 4, 7, 10, 15 stehen auf „offen“ |
| K106 | wartet auf den Nutzer | nein | (Balancing, 23.12.2026) Die Messung kennt keinen nachlässigen Spieler, nur drei KI-Charaktere. Empfehlung: eigener … | eigener Messspieler |
| K110 | weiter offen | nein | (Karrenfenster, 27.12.2026) Einkaufsbegrenzung, zurückgestellt: Der Verwalter könnte Zutaten nur kaufen, soweit sie mit der … | Commit 2b004aa5e wurde mit c858b0c01 zurückgenommen; die Begrenzung fehlt weiter (src/Reichsgilde.Core/Wirtschaft/Karren.cs) |

#### Oberfläche

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| O4 | weiter offen | nein | Aufklappmenüs (OptionButton) erscheinen im Klicktest unter Xvfb/opengl3 nicht auf dem Bildschirmfoto (auch nicht in den … | Einschränkung des Klicktests, keine Klärung belegt; tools/klicktest/lauf.sh, game/project.godot ohne Einbettung der Fenster |
| O7 | weiter offen | nein | Kartenwerkstatt, Belag (Schritt 5d): Der Abschnitt wird mit zwei Reglern gewählt (goldenes Band im Bild), nicht durch Ziehen … | game/scripts/Kartenwerkstatt.Eigenschaften.cs:104 (zwei Regler, goldenes Band) |
| O8 | weiter offen | nein | Grundstruktur (PR #197): Die Reiter von Wohnhaus und Bericht sind je Seite verschieden hoch (die Tafel springt beim … | game/scripts/WohnhausAnzeige.cs:94 TabContainer ohne feste Höhe |
| O9 | weiter offen | nein | Stadtkasse (PR #200): Strafmaß des Stadtrichters und „Freilassen“ des Gefängniswärters sind im Klicktest nur ohne Verfahren … | docs/STARTOPTIONEN.md: --gericht öffnet nur den Saal (Hauptszene.cs:738), keine Option legt Verfahren oder Gefangenen an |
| O10 | wartet auf den Nutzer | nein | Lexikon (PR #214): Die Texte sind eine Erstfüllung aus dem Spielbuch und gehören einmal vom Nutzer gelesen; Zahlen, die … | Texte im Lexikon lesen |
| O27 | nur im Spiel prüfbar | nein | (3D-Handschuh, Branch phase5/handschuh3d-einbau) Klicktest auf der NAS steht aus, der Entwickler sah nichts im Fenster (nur … | Klicktest des 3D-Handschuhs (game/scripts/HandschuhModell.cs) |
| O29 | wartet auf den Nutzer | nein | (3D-Handschuh, Lizenz) Vom Teamleiter geklärt (10.11.2026): „Alle Rechte vorbehalten"; „Built with DINOv3" steht in der … | Steam-KI-Angabe erst bei Veröffentlichung |
| O30 | wartet auf den Nutzer | nein | (Leistung) Mit 3D-Handschuh 26,6 statt 37,9 Bilder/s auf Xvfb/Vulkan (rund 4 ms GPU, Messung der NAS); der Nutzer lässt es … | Bildrate mit Handschuh am PC messen |
| O31 | nur im Spiel prüfbar | nein | 3D-Handschuh 3b/3c: Hänger beim ersten und zweiten Betreten, Blende beim Verlassen (2D und 3D) und die Klinke-Folge (Bereit … | Klicktest 3D-Handschuh 3b/3c (game/scripts/HandschuhZeiger.Klinke.cs:61) |
| O33 | nur im Spiel prüfbar | nein | Ratsbaum: Ein freies Amt (Schatten mit „?“) ließ sich im Klicktest nicht zeigen: Alle Sitze sind zu Beginn besetzt … | der Schatten mit „?“ ist gebaut (game/scripts/RatBaumAnzeige.cs:181); ein freies Amt entsteht erst im Lauf |
| O34 | nur im Spiel prüfbar | nein | (Zeiger-Symbole, Branch phase5/zeiger-symbole) Klicktest mit Grafik steht aus, belegt ist nur die Blender-Rechenvorschau … | Klicktest der Zeiger-Symbole (game/scripts/Mauszeiger.cs:23) (game/scripts/HandschuhZeiger.cs:13) |
| O37 | weiter offen | nein | (Nur noch Bauzonen, Platzwahl) Während der Wahl wirken die Knöpfe für Wohnhaus, Bericht und Hafen nicht (die Bautafel kommt … | game/scripts/Hauptszene.cs:1451 Tafel bleibt bei der Platzwahl offen, kein Hinweis belegt |
| O39 | weiter offen | nein | (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Kartenwerkstatt, Tafel „Start“: Der Hof-Knopf, „Erweitert“, die Zeilen … | game/scripts/Kartenwerkstatt.Start.cs:16 Knöpfe „Werkstatt“ und „Umlandbetrieb“ da; Abnahme nirgends vermerkt |
| O43 | wartet auf den Nutzer | nein | (Hinterzimmer) Briefe an euch stehen weiter doppelt (Kapitel „Wachen, Briefe“ mit „Zahlen“/„Ablehnen“ und … | game/scripts/GaunerAnzeige.Kapitel.cs:225 „Ablehnen“ steht weiter im Buch |
| O44 | weiter offen | nein | (Zunftlade, Teil 3) Aus dem Entwurf der Lade-Fenster nicht umgesetzt, weil das Spiel es nicht kennt (nicht erfunden): Markt … | game/scripts/Hauptszene.Faecher.cs:168 (nur „Bauzonen der Stadt“), übrige Punkte nicht belegt gebaut |
| O45 | weiter offen | nein | (Zunftlade, Teil 3) Kein Lade-Fenster haben „Produktion“ und „Lager“ (öffnen gleich das große Fenster), „Hinterzimmer“ … | game/scripts/Hauptszene.Lade.cs:79 Produktion und Lager öffnen das große Fenster |
| O46 | weiter offen | nein | (Zunftlade, Teil 1) Nicht aus dem Entwurf umgesetzt, weil es im Spiel fehlt: Tasten-Kürzel an den kleinen Knöpfen, Wetter … | game/scripts/Hauptszene.Lade.cs:89 kleine Knöpfe ohne Kürzel |
| O47 | weiter offen | nein | (Zunftlade, Teil 4) Aus dem Entwurf der Charakterseite und des Briefs nicht umgesetzt (nicht erfunden): der Balken „Ansehen … | game/scripts/CharakterAnzeige.cs ohne Balken „Ansehen“; übrige Punkte nicht gebaut belegt |
| O48 | weiter offen | nein | (Zunftlade, Teil 1) Die Lade verdeckt unten 210 Einheiten des Bildes, auch in der Innenansicht (früher 84 bzw. dort keine … | in game/scripts/Stadtansicht*.cs kein Nachrücken für die Lade gefunden |
| O50 | weiter offen | nein | (Zunftlade, Teil 2) Selbst gezeichnete Teile (_Draw mit festen hellen Farben) und Farben im BBCode rechnet die Umrechnung … | Hinweis „Reste melden“; umgerechnet wird nur über game/scripts/FensterStil.cs:224 |
| O51 | weiter offen | nein | (Zunftlade, Teil 2) Dunkel geblieben: Hauptmenü, Ladebildschirm, Kartenwerkstatt, die Einstellungen im Hauptmenü (im Spiel … | game/scripts/Hauptmenue.cs:313 dunkler Stil |
| O54 | nur im Spiel prüfbar | nein | (Häuserzeilen PR 6) Bilder fehlen noch (Fensterläufe waren nicht erlaubt, nur Build geprüft): Bauvorschau über Kulisse und … | Bilder der Bauvorschau fehlen (game/scripts/Stadtansicht.Bauen.cs:10) |
| O58 | weiter offen | nein | (Texte, 22.12.2026) Die Ansage „Das Diebesgut ist fort.“ ist vertont und blieb deshalb unverändert. | game/daten/ansagen.json:197 „Das Diebesgut ist fort.“ |
| O60 | nur im Spiel prüfbar | nein | (Mauszeiger, Bauhammer) Im Spiel noch nicht gesehen (Prüfliste beim Lieferpaket): Erscheinen aus der Faust, Schlag auf dem … | Bauhammer im Spiel ansehen (game/scripts/HandschuhZeiger.cs:109) |
| O64 | weiter offen | nein | (Bautafel) Bei 200 % auf 1280 × 800 rollt die Tafel „Euer Platz in der Stadt“ stark (alter Stil, nicht Teil des Würfelns). | game/scripts/BauAnzeige.cs:413 Tafel „Euer Platz in der Stadt“; Rollen nicht nachgemessen |

#### Modelle

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| M2 | nur im Spiel prüfbar | nein | (von Modelle) Köpfe v6t: kleine Reste: bei k3w mit Ohr 255 ein kleiner dunkler Splitter am hinteren Ohransatz (oben), … | Köpfe am 21.12. nachgebessert (KF-1 798dca1c6, KF-2 cdd90f479), nach dem Eintrag; Splitter am Ohr nur im Bild zu beurteilen |
| M3 | wartet auf den Nutzer | nein | (von Teamleiter) Umstellung auf den malerischen Realismus abgeschlossen (Schritte 1 bis 5). Reste: Waren-Icons in … | alte Einzelblätter liegen noch (docs/modelle/malerisch_rest/einzelblaetter_liste.md) |
| M4 | nur im Spiel prüfbar | nein | (von Modelle) Neuer Dom im Spiel noch nicht im Bild geprüft (Kölner Hülle, probestadt ohne Dom); nur die Blattvorschauen … | neuer Dom im Bild prüfen (game/scripts/Stadtansicht.Domneubau.cs:25) |
| M7 | weiter offen | nein | (von Spiel-KI) Zu jedem neuen Modell die .glb.import mitcommitten: Godot legt sie beim ersten Import an (--headless --import … | Regel für neue Modelle; heute hat jede .glb unter game/assets eine .import-Datei (nachgesehen) |
| M10 | weiter offen | nein | Wege und Stadtboden (Schritt 5j): Der Stadtlehm hat keine eigene Textur im Blender-Skript: Er ist die Lehm-Textur, im Shader … | game/assets/shader/boden.gdshaderinc:486 Stadtlehm nutzt weiter die Lehm-Textur |
| M11 | weiter offen | nein | Fugen entfernt: Die Vorschaubilder in docs/modelle/ der 26 neu erzeugten Modelle zeigen noch die alten Fugenlinien (Cycles … | Vorschaubilder teils vom 17./18.10. (docs/modelle/bauernhof.png, grube.png) |
| M12 | weiter offen | nein | Modell-Texturen: Bleiglas für Glas und Fenster (Dom, Kirche): beide bleiben ohne Bibliothek, weil das Spiel das Licht der … | tools/modelle/bausteine.py:1160, kein Bleiglas in Skripten oder Shadern |
| M13 | doppelt | ganz | Modell-Texturen: Schicht je Fläche (bs.BIBLIOTHEK_JE_FLAECHE = True) in den Innenräumen einschalten, mit ihrer Gruppe, dann … | doppelt mit M14 (derselbe Schritt für die Innenräume) |
| M14 | weiter offen | gekürzt | Modell-Texturen: Schicht je Fläche (bs.BIBLIOTHEK_JE_FLAECHE = True) in den übrigen Modellen mit „Farben“ einschalten – … | Teil erledigt (Umland, Wachturm, Wasser): Wasser seit 25.10. exportiert (tools/modelle/wasser.py:1148, hafenbauten.py:470, Commit 9241cd685); Bibliotheksstoffe bleiben dort eigene Materialien (wasser.py:94), „Farben“ enthält nur den Rest ohne Schicht. Rest: in allen 11 Innenraum-GLB mit „Farben“ fehlt die Schicht (alchimist, dieb, gardist, geldleiher, parfumeur, prediger, schmied, steinmetz, tischler, wirt, wohnstube) |
| M16 | wartet auf den Nutzer | nein | (Neubau-Probe) Relief/Parallax: Die neuen Häuser tragen eigene Texturen; Oberflaechendetails.cs überspringt sie. Nässe, … | Relief an den neuen Häusern ja oder nein |
| M19 | nur im Spiel prüfbar | nein | (Baukasten) Im Spiel nicht gesehen (Außenstelle, nur headless und Blender-Rechenvorschau): Kinder 0,68-fach, Handheben und … | Handheben und Kopfschütteln gebaut (game/scripts/Stadtansicht.Ratssitzung.cs:531); Wirkung nur im Fenster |
| M21 | nur im Spiel prüfbar | nein | (Baukasten) Amtskette, Sitzen und Blick nur in der Rechenvorschau (Blender) und als Rechnung gesehen; im Fenster prüfen. | Amtskette, Sitzen, Blick im Fenster prüfen (game/scripts/FigurenBaukasten.cs:29) |
| M27 | nur im Spiel prüfbar | nein | (Dom evangelisch) Rundbogenfries am Turm ist nur dunkel aufgemalt (Farbfeld, keine Kragsteine); die Glockenstube bleibt ohne … | evangelischer Dom im Spiel ansehen (game/scripts/Stadtansicht.Domneubau.cs:12) |
| M28 | nur im Spiel prüfbar | nein | (von Darstellung) Stadtansicht.Domneubau.cs: Klickfläche, Schild und Turmmaß des evangelischen Doms sind von Modelle auf die … | game/scripts/Stadtansicht.Domneubau.cs Klickfläche und Schild prüfen |
| M30 | nur im Spiel prüfbar | nein | (von Modelle) Fix 10 auf dem Grafik-PC mit frischem Import prüfen. Besonders wichtig sind Brandwände am G8-Knick, die … | Strohdach Fix 10 auf dem Grafik-PC prüfen (docs/bereiche/modelle.md:126) (game/scripts/Stadtansicht.Zeilen.cs:46) |

#### Sound

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| S3 | wartet auf den Nutzer | nein | Schritt 7: Lautheit gemessen und angeglichen (siehe „Lautheit angleichen“ unten); Ducking der Musik bei Ansagen ist da, … | game/scripts/KlangDienst.cs:175 nur Musik-Ducking; Ducking der Umgebung entscheidet die Hörprobe |
| S5 | weiter offen | nein | Quellen: freesound.org nur CC0, Kenney (CC0); Lücken mit Stable Audio Open (Grafik-PC, der Teamleiter erzeugt). Nicht: … | docs/bereiche/sound.md:13 Regel zu Quellen, Lücken (S8, S13) bestehen |
| S7 | wartet auf den Nutzer | nein | (Umgebung) Hörurteil des Nutzers zur Hörprobe 3 steht aus: Gesprächsfetzen (klingen sie nach Menschen, zu laut, zu oft, … | Hörurteil; Klänge unter game/assets/audio/umgebung/ |
| S8 | weiter offen | nein | (Umgebung) Lücken für Stable Audio Open (Grafik-PC): Räder und Holz des Karrens (Ochsenkarren und Handkarren sind ohne … | game/assets/audio/umgebung/karren/ nur Hufe; Ochsenkarren gibt es nicht mehr (Karrenumbenennung.cs:9), Rest offen |
| S9 | weiter offen | nein | (Umgebung) Vormerkung: Dorfnacht 817087 (Hochpass 150 Hz) und Mauersegler 478455 für den Sommer (Grillen 203598 laufen … | umgebung/HERKUNFT.md:27 führt 203598, weder 817087 noch 478455 |
| S11 | wartet auf den Nutzer | nein | (Umgebung) Die robots.txt von freesound.org sperrt ClaudeBot ganz; die Recherche hat einzelne, nutzerveranlasste Abrufe … | Bewertung durch den Teamleiter; docs/bereiche/sound.md:19 |
| S12 | weiter offen | nein | (Umgebung) Arbeitsende 20 Uhr steht noch als Zahl in den Kurven von KlangUmgebungModell (Stadtleben, Fenster der Rufe); … | game/scripts/KlangUmgebungModell.cs:421 (feste 20-Uhr-Fenster) |
| S13 | weiter offen | nein | (Umgebung) Menschen: Hämmern nur Schmied und Steinmetz; Säge und Hobel für Tischler fehlen. Geflügel und das Schnauben der … | KlangStadtlebenKern.cs:19 nur Schmied, Steinmetz; Geflügel nach Uhr KlangUmgebungModell.cs:417, obwohl es inzwischen Hühner gibt (Stadtansicht.Tiere.cs) |
| S14 | nur im Spiel prüfbar | nein | (Umgebung) Menschen: Beim Start der Partie liegen bis 6 Uhr alle zu Hause, um 6–7 Uhr gehen etwa 100 zur Messe: Das ist das … | Verhalten am Morgen nur im Lauf zu sehen; Messe im Kern src/Reichsgilde.Core/Buerger/Einwohnerschaft.cs:870 |
| S16 | weiter offen | nein | (Umgebung) Gesprächsfetzen: nur 14 Stück aus zwei arabischen CC0-Aufnahmen (sounds_from_palestine, Straße bei Nacht, … | 14 Dateien unter umgebung/rufe/gespraeche/ |
| S17 | weiter offen | nein | (Umgebung) Glocken ohne Vorlage der Kölner Glockenordnung: Die Zeiten folgen den Regeln des Spiels (8, 10, 20, 22 Uhr); eine … | KlangUmgebungModell.cs:836 Zeiten nach Spielregel, keine Kölner Quelle |
| S19 | weiter offen | nein | (Umgebung) Donner: Der Tiefpass sitzt am Bus (ein Wert für alle gleichzeitig klingenden Schläge, der zuletzt gesetzte gilt); … | game/scripts/KlangUmgebung.cs:387 ein Tiefpass am Donnerbus |
| S21 | wartet auf den Nutzer | nein | (Umgebung) Regen nur gemessen, nicht gehört (Hörprobe 7 liegt beim Nutzer): Pegel (Regen im Freien klar über der … | Hörprobe 7 beim Nutzer |
| S22 | weiter offen | nein | Blitzschlag: Rufe und Stimmengewirr an der Löschkette (CC0 suchen) | keine Löschketten-Rufe in Klang*.cs und umgebung/rufe/ |
| S24 | wartet auf den Nutzer | nein | (Musik) Alles ungehört: Die 48 Stücke (23 + 25 aus Runde 2) sind vom Nutzer mit Suno erzeugt und gehört; Pegel (−17 LUFS … | Hörurteil; Pausen in game/scripts/MusikModell.cs:283 |

#### Leveldesign

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| L2 | weiter offen | nein | (–) Reichskarte zum Wechsel zwischen den Städten (Idee, später) | keine Reichskarte in game/scripts und src (Idee) |
| L3 | weiter offen | nein | Umlandmodelle sind größer als ihre Fläche im Katalog (z. B. Grube 22 × 18 m auf 16 × 14, Wachturm 12 × 12 auf 4 × 4; die … | game/daten/katalog.json:32 (Grube 16 × 14), :39 (Wachturm 4 × 4), Fläche unverändert |
| L4 | wartet auf den Nutzer | nein | Greybox: Vier Wege im Umland laufen über die Fläche eines Umlandbetriebs (Klosterhof-Weg über den Kräutergarten, … | Wege der Greybox in der Kartenwerkstatt neu führen (game/karten/greybox.json) |
| L6 | weiter offen | nein | Kartenwerkstatt: Das Gassennetz der Werkstatt hängt Markt, Tore, Höfe, Karrenplätze und (seit PR #172) die Gatter der … | game/scripts/Stadtansicht.Kartenwerkstatt.Wege.cs:218 Kommentar „Türen der Häuser kommen im Spiel dazu, hier nicht“ |
| L7 | weiter offen | nein | Kartenwerkstatt: Das Raster einer Bauzone zeigt jedes Feld, dessen Mitte in der Zone liegt, mit allen vier Kanten – an … | game/scripts/Stadtansicht.Bauen.cs:588 (Feldmitte entscheidet, alle vier Kanten) |
| L8 | nur im Spiel prüfbar | nein | Kartenwerkstatt: Beim ersten Klicktest der Probepartie (neue Karte, PR #172) meldete Godot einmal beim Laden der … | Fehlermeldung beim ersten Start nach Import, nur im Lauf zu beobachten (game/scripts/Stadtansicht.Modelle.cs:32) |
| L10 | weiter offen | nein | Probestadt: Der Sandfluss schneidet sich im Rand bei (≈ 410 \| 195) 1,58 m über den Freibord ein – knapp unter der … | game/karten/probestadt.json:326 Sandfluss unverändert; Einschnitt nicht neu berechnet |
| L11 | weiter offen | nein | Köln (PR #213): Weitere Nebengassen, Plätze (Waidmarkt, Domplatz) und Wohnhäuser folgen mit der Verfeinerung in der … | game/karten/koeln.json: Verfeinerung in der Werkstatt, nicht belegt erledigt |
| L12 | nur im Spiel prüfbar | nein | Köln (PR #213): Leistung auf der T400 (Hoch, Startblick) 13,7 Bilder/s, GPU 36,8 ms, 3.900 Zeichenaufrufe gegen 17,1 … | Leistungsmessung am Gerät (docs/LEVELDESIGN.md:11) |
| L14 | nur im Spiel prüfbar | nein | (von Kern) Köln seit 31.10.2026 (Entscheidung des Nutzers, Branch phase5/gehtempo): Alter Markt und Heumarkt an den Enden … | ob der Dom den Alter Markt verdeckt, nur im Bild (game/karten/koeln.json:15) |
| L19 | weiter offen | nein | (an Darstellung, Häuserzeilen PR 4) Restflächen Köln: Seit die Flächen der alten Plätze und der Ufer Bauzone sind, hat Köln … | game/karten/koeln.json weiter 23 Restflächen; Gewichte game/daten/restflaechen.json |
| L20 | weiter offen | nein | Köln: Am Deutzer Nordtor enden Deutzer Kirchstraße und Mülheimer Weg 5 cm neben der Tormitte (Tor z −46,95, Wege z −47). In … | game/karten/koeln.json Deutzer Nordtor z −46,95, Wege z −47 |

#### Spiel-KI

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| KI6 | wartet auf den Nutzer | nein | Aufschlag am Hafen „spürbar“ (Ziel des Nutzers, Hafen v2): Mit 3–5 % ändert sich in Köln weder die Wahl der Bauorte noch das … | Köln hat noch keinen Werkstatt-Bauplatz (kein nurWerkstaetten in game/karten/koeln.json) |
| KI8 | weiter offen | nein | (von Kern) KI-Stärke (KI ÷ Bezug) 0,95 → 0,85 durch die Bremse für KI-Diebe und -Geldleiher (Datenversion 101) – ansehen, ob … | src/Reichsgilde.Core/Ki/KiRivale.cs:741 (Geldleihe je Tag), keine Änderung belegt |
| KI11 | weiter offen | nein | Bauort nach dem Hafen: Die Bauortwahl nimmt die Fahrzeiten der Jahreszeit, in der sie entscheidet (Schlamm im Frühling, im … | src/Reichsgilde.Core/Ki/KiRivale.cs:732, KiRivale.Standort.cs:34 Fahrzeit der laufenden Jahreszeit |
| KI14 | weiter offen | nein | Vorsorge gegen Diebe: nicht gemessen mit vorsichtigen oder wagemutigen Rivalen, anderen Völkern und über 20 Jahre hinaus … | docs/WIRTSCHAFTSMODELL.md:3361 gemessen nur mit diesem Aufbau (Normalprofil, 20 Jahre) |

#### Infra

| Nr. | Ergebnis | Gestrichen | Eintrag (Anfang) | Beleg bzw. heutige Stelle |
|---|---|---|---|---|
| I2 | wartet auf den Nutzer | nein | Lizenz der Inhalte (PR #240): Die Anwaltsprüfung kommt erst zur Veröffentlichung des Spiels (Nutzer, 30.11.2026); dann … | erst zur Veröffentlichung (Nutzer 30.11.2026); LICENSE-INHALTE.md regelt Code-Zeichenketten nicht |

### Übrige offene Einträge aus der Liste vom 27.12. (heute nicht erneut geprüft)

Stand und Beleg wie in [offene-punkte-2712.md](offene-punkte-2712.md). „Fundstelle“ heißt dort nur, dass eine genannte Stelle im Code steht.

| Nr. | Stand 27.12. | Geprüft 27.12. | Eintrag (Anfang) |
|---|---|---|---|
| D1 | offen | Fundstelle | (Patrizier Zwerg und Elb, Stufe 3, Reste für Patch 0007) Klicktest im Spiel am 24.11.2026 gemacht (Vulkan, Pixel-Look an und … |
| D2 | erledigt, Rest offen | einzeln | (Karren in der Kurve) Das neue Pferd vom Grafik-PC passt über die vorhandenen Anker (Anker_Pferd_L/R, Anker_Deichsel) ohne … |
| D3 | offen, im Spiel prüfen | Fundstelle | (Passantendeckel) Messung und Klicktest fehlen noch (Fensterläufe nur mit Nutzerfreigabe; die NAS macht sie beim … |
| D4 | offen | einzeln | (Ladezeit) Rathaus, Dom und Kirchen bauen ihre Innenräume noch beim Laden (Rathaus 3 bis 4 s unter Last); Betriebe der … |
| D8 | offen, im Spiel prüfen | Fundstelle | (Pferd, NAS) Im Godot-Fenster zu prüfen (kein Fenster auf der Außenstelle): Import der drei GLBs … |
| D10 | offen | Fundstelle | (Umland) Felder: Am Rand zu Wegen, Gebäuden und Aussparungen bleiben die Ränder Treppen aus ganzen Zellen (2 m längs, bis 8 … |
| D11 | offen, im Spiel prüfen | Fundstelle | (Relief Kanten/Pixel) Klicktest NAS: Kanten an Dach/Giebel und Wandecken (Streifen, Kantenschatten, Naht der Reihen an … |
| D29 | offen | Fundstelle | Bodenhaftung weiter verbessern (Umgebungsverdeckung ist seit PR #142 da): PCSS (LightAngularDistance > 0: Schatten werden … |
| D45 | offen, im Spiel prüfen | Fundstelle | Räume in Modellen sind auf Software-Rendering abgestimmt (opengl3): auf einer echten Grafikkarte Helligkeit der Räume … |
| D54 | offen | einzeln | Takt der Figuren mit dem Raum: Die Tabelle RaumTakt (Stadtansicht.Innenmodell.cs) ist eine Übergangslösung; sauberer wäre … |
| D55 | offen | Fundstelle | Die Schleife der Figuren ist im Spiel eine Bildlänge kürzer als in Blender (Figur.Dauer = Länge der Animation − … |
| D57 | offen | einzeln | Klicktest ab Stufe 2: --ausbauen=&lt;n> verbraucht den Tag (der Umbau zählt nur Arbeitsminuten, Betrieb.Arbeitsminute: zwei … |
| D58 | offen | Fundstelle | Oberflächendetails, Grundkörper: Die Dinge der Greybox, die noch nicht Modelle sind (Räume von Dom, Rathaus, Wohnstube und … |
| D62 | offen | Fundstelle | Alchimist, Auslage im Laden: Die untere Regalreihe (Auslage_5 bis 8) liegt im Blick vom Eingang hinter dem Klickfeld des … |
| D63 | offen | einzeln | Alchimist, Auslage: Flaschen und Tiegel sind Zylinder aus dem Spiel (AuslageNetz); liefert der Modell-Agent eigene Gefäße, … |
| D65 | offen, im Spiel prüfen | Fundstelle | Alchimist, Dampf und Auslage sind unter Vulkan (NVIDIA T400) und im Compatibility-Renderer (opengl3, llvmpipe) angesehen; … |
| D67 | offen | einzeln | Innenraum des Parfumeurs: Die Form der Auslage im Laden hängt im Code am Werkstil (AuslageBauen: Siederei = Flakons und … |
| D70 | offen | Fundstelle | (Prediger) Der Prediger auf der Kanzel ist eine eigene Figur und kein Arbeiter des Hauses; wer will, dass einer der Gesellen … |
| D71 | offen | Fundstelle | Die Render-Ebenen 21 und 22 (Skriptorium, Schatzkammer) liegen über den 20 Ebenen, die der Godot-Editor anzeigt; die … |
| D72 | offen | Fundstelle | (Prediger) Die bunten Felder der Kirchenfenster sind Farben wenige Millimeter vor dem Fensterglas und leuchten nicht selbst, … |
| D76 | wartet auf den Nutzer | Fundstelle | Grafikeinstellungen: Die Kartenwerkstatt (PR #168) nutzt dieselbe Stadtansicht und zeigt darum auch Miniatur-Unschärfe, … |
| D80 | offen | einzeln | „Haltet den Dieb!“ als Ruf fehlt: Es gibt keine passende CC0-Aufnahme (zu erzeugen wäre Sache von sound). |
| D81 | offen | Fundstelle | (Dieb) Der Kartentisch öffnet das ganze Hinterzimmer (Banden, Briefe, Wächter): Ein eigenes, kleineres Fenster nur für die … |
| D83 | erledigt, Rest offen | einzeln | (Gardist) Die Wachleute setzen sich ohne Weg um wie die Diebe (kein Aufstehen, Gehen, Hinlegen; wer auf Streife oder ins … |
| D85 | offen | Fundstelle | (Gardist) Der Wachplan (Karte an der Wand) hat eine eigene kleine Tafel (WachplanAnzeige: wer wo ist, Zelle, Sold und … |
| D86 | offen | Fundstelle | (Gardist) Die Gefangenen sehen aus wie ärmliche Diebe (Lehrlingsgewand, mancher Ork), nicht nach dem Aussehen der Diebe des … |
| D87 | offen | Fundstelle | (Geldleiher) Schreiber, die Bürger oder Vornehme bedienen, stehen wie die für die Kaufleute am Wechseltisch (Schreiber_1–4): … |
| D88 | offen | Fundstelle | (Geldleiher) Das Kontor der Geldleihe heißt in der Raumleiste wie das Kontor des Hauses „Kontor“ (Schlüssel „Kontor“ im … |
| D92 | erledigt, Rest offen | einzeln | (5a) Felder sind nur Bild: keine Arbeiter, kein Wachstum nach Jahreszeit außer „kahl im Winter“ (FeldJahreszeit: Winter 1, … |
| D96 | offen | Fundstelle | (5c) Fähre: Kein Fährmann an der Winde (Anker_Faehrmann), die Klappen des Prahms bleiben flach (der Steg liegt auf Höhe des … |
| D120 | offen | Fundstelle | Modell-Texturen, Gruppe 3: modelle_normal_rauheit.webp ist mit 22 Schichten 19,4 MB groß (verlustfrei); bei weiteren … |
| D123 | offen | Fundstelle | Sonnenzeiten: Fest an der Uhr bleiben bewusst die Messe (messeUm, Spielregel) und die Fensteranteile im Wohnhaus (20–23 Uhr, … |
| D129 | offen | einzeln | (Feuer) In Hauptmenue.cs (Bereich Oberfläche) steht ein kleiner Haken für --feuertest (Feuertest.Angefordert, … |
| D130 | offen | Fundstelle | (Feuer) Das Flipbook „wild“ (Gebäudebrand) reicht oft bis an den oberen Bildrand und wirkt eher als lohende Masse als in … |
| D131 | offen | einzeln | Nebel: Der Volumennebel (Morgendunst Hoch) misst seine Höhe ab y = 0, nicht ab dem Gelände (Godots FogVolume); auf Karten … |
| D133 | offen | Fundstelle | Nebel: Nachts sieht man den Nebel an Land kaum (so dunkel wie die Wiese im Mondlicht, gewollt: nie heller als eine … |
| D135 | offen, im Spiel prüfen | Fundstelle | Tropfkante: Nahbilder mit --freiekamera=1 (flacher Blick, perspektivisch) nachholen, sobald die freie Kamera auf main ist. |
| D136 | offen | Fundstelle | (Feuer) Schornsteine kommen aus der Geometrie (SchornsteineSuchen, seit Regen 4 mit Schaft, Lage auf dem Dach und je Stufe … |
| D137 | offen | einzeln | (Feuer) Ein Werkstattbrand zeigt Flammen nur, wenn die Darstellung den Anstieg der Reparaturminuten sieht; nach dem Laden … |
| D138 | offen, im Spiel prüfen | Fundstelle | (Feuer) Gebäudebrand neu (Branch phase5/feuer-gebaeudebrand): Nicht im Spiel gesehen (Außenstelle ohne Fenster): Die neuen … |
| D139 | offen, im Spiel prüfen | Fundstelle | (Feuer) Nach dem Nutzerfeedback: Gebaut sind F2 (Eimer 2,3-fach, Abstand 1,7 m bleibt), F3 (Regen länger, schmaler, … |
| D141 | offen | Fundstelle | (Feuer) Helfer der Löschkette sind echte Passanten (Passant.Eingezogen); nach der Kette geht ihr Plan weiter, sie springen … |
| D142 | offen | Fundstelle | (Feuer) Modelle bekommen eigene Anker Anker_Fenster… und Anker_Dach… (das Spiel liest heute Geometrie); Wunsch an die … |
| D143 | offen | Fundstelle | (Feuer) Der Schein um die Flammen (lichtfleck.gdshader) liest die Tiefe der Szene: Wasser und andere durchsichtige Flächen … |
| D144 | offen, im Spiel prüfen | Fundstelle | SDFGI: Messung auf der RTX 4080 – Räume mit --givergleich=0,1,2,3 --givergleich-auch=wohnhaus,rathaus bei Tag … |
| D152 | offen | Fundstelle | Schollen 2: Der Prahm fährt zu einem wartenden Karren mit 8 m/s und setzt sich bei Mitfahrt auf dessen Stelle … |
| D153 | offen, im Spiel prüfen | Fundstelle | SDFGI, Räume ab Stufe 2 und 3 (Sägehalle, Bauhütte, Laden, Laborturm, Duftpavillon, Saal, Skriptorium, Schatzkammer, … |
| D154 | offen | Fundstelle | SDFGI, Godot: Punkt- und Spotlichter kommen bei einer Zellhöhe unter 100 % in Kaskaden weit unter oder über der Höhe 0 nicht … |
| D164 | offen | Fundstelle | Karren am geschlossenen Stadttor (Karren.WartetAmTor, Umland): Der Zug fährt im Bild bis zum Halt am Platzrand und steht … |
| D167 | offen | einzeln | (von Kern) Köln seit 31.10.2026: Die Plätze liegen an den Enden der Mauer und in Deutz, keiner mehr in der Mitte. Der erste … |
| D168 | offen | Fundstelle | Passanten: Der Losgehversatz (bis 45 Spielminuten) kann länger sein als ein Aufenthalt; dann ist die Figur beim nächsten Weg … |
| D170 | offen | Fundstelle | Passanten, Rechenzeit Köln zur vollen Stunde (11 Uhr): schlimmstes Einzelbild der Passanten noch 26 und 33 ms (zwei Läufe), … |
| D174 | offen | Fundstelle | (von Kern) Nachbesserung nach der Prüfung vom 1.11.2026 (Branch phase5/gehtempo, Auftrag des Teamleiters; Einzelheiten in … |
| D175 | offen | einzeln | (von Kern) Jahreszeiten mit Folgen (Datenversion 69, Stadtwirtschaft.Jahreszeiten, Spielbuch „Jahreszeiten“). Was die … |
| D179 | wartet auf den Nutzer | Fundstelle | (Felsen R4, D5) wand_mittel_1 hat seit R7 (Commit 70598c41) 30° Fallen und Front-Neigung 0,22 statt 38° und 0,3. … |
| D185 | offen, im Spiel prüfen | Fundstelle | (Felsen R6) Leistung des Felswand-Satzes messen: tools/klicktest/fels_messung.ps1 (Hoch/Ultra, Zoom 25/50/100, freie Kamera … |
| D186 | offen | einzeln | (von Darstellung, Ton) Die Rufarten „Hahn“ und „Gefluegel“ in KlangUmgebungModell.cs haben nur eine Seite (Pan), keinen Ort: … |
| D187 | offen | Fundstelle | (Restflächen) Neues Thema = Eintrag unter themen, Baukasten unter modelle und Gewichte unter erweiterung (ersetzt nur … |
| D188 | offen | Fundstelle | (Restflächen) Die Kartenwerkstatt zeigt die Füllung nicht; FuellungAufbauen(karte) baut ohne neues Würfeln neu, sobald die … |
| D190 | offen | Fundstelle | (Zeichenaufrufe) Weiterer Hebel, noch nicht gebaut: die Flächen der Gebäudemodelle (13 bis 15 je Haus, in jeder Ansicht … |
| D192 | offen, im Spiel prüfen | Fundstelle | (Zeichenaufrufe) Die Bilder/s der NAS sind zum Vergleichen zu unruhig (Last durch andere Läufe, 40 bis 100 ms Bildzeit); nur … |
| D193 | offen | Fundstelle | (Ladezeit, für den Ladebildschirm-Plan Teil 2; Köln, Vulkan RTX 2000 Ada, Rest nach „Köln lädt schneller“, je ungefähr bei … |
| D197 | offen | Fundstelle | (Werkstatt-Pinsel) Nach dem Strich bleiben in Köln und der Greybox noch einzelne Bilder über 33 ms (Rechenzeit über … |
| D198 | offen, im Spiel prüfen | Fundstelle | (Werkstatt-Pinsel) Ungeprüft: Die Pinselmessung misst headless nur die Rechenzeit; Grafikkarte, Hochladen der Bilder und das … |
| D202 | offen | einzeln | (Probe Passanten Weg A) Offen am Modell: Völker nur gleichmäßig skaliert, keine eigenen Ork- und Ogerformen; Hände ohne … |
| D203 | offen | einzeln | (Vollausbau Passanten) Offen: Körperform, Arme und Hände von Ork und Oger (Nutzer: noch klobig, Hände dünn; Referenzbild des … |
| D209 | offen | einzeln | (Köln, Paket 3) Anker_Waage am Stapelhaus ist noch ungenutzt (für eine spätere Wiege-Bewegung oder einen Händler) |
| D211 | offen | Fundstelle | (Weganlegen) Nach dem Weg bleiben in Köln als größte Einzelbilder (Rechenzeit über Leerlauf, auf den Leerlauf einer ruhigen … |
| D212 | offen | Fundstelle | (Weganlegen) Ein Gewässer, das ein neuer Weg quert, baut das Wasser weiter ganz neu (in Häppchen, aber alle Flächen des … |
| D213 | offen | Fundstelle | (von Kern) Kartenprüfung inkrementell (Branch phase5/pruefung-inkrementell, kern.md): Das lange Häppchen nach einem neuen … |
| D214 | offen, im Spiel prüfen | Fundstelle | (Relief) Sichtprüfung im Spiel steht aus (Vulkan, NAS): Der geänderte oberflaeche.gdshader (Relief-Schichten, Parallax … |
| D224 | erledigt (gegenstandslos), Rest offen | einzeln | (Karren, Teil d) Im Spiel nicht gesehen (Außenstelle ohne Fenster, nur headless): Räder (Drehrichtung, Bibliotheksstruktur), … |
| D226 | erledigt (gegenstandslos), Rest offen | einzeln | (Karren, Teil d) Esel und Stier nicht gebaut; „Fressen“ und die Stehen-Varianten spielt nur das Skelett (nah), gebacken (ab … |
| D228 | offen | Fundstelle | (von Kern) Karren.Fuhrmann (FuhrmannIn, Fuhrmann, Faehrt) und eine Ausnahme im Test „Katalog“ (karren/ statt fahrzeuge/) … |
| D232 | offen | einzeln | (Neubau-Probe, an Kern) Ausnahme im Test „Katalog: Modelle und Katalog passen zusammen“ für gebaeude/neubau/ (eine Zeile in … |
| D233 | offen, im Spiel prüfen | Fundstelle | (Neubau-Probe) Nicht geprüft: Köln, steile Hänge (in der Probestadt nur der sanfte Osthang, dort steht das Haus auf dem … |
| D240 | offen | Fundstelle | Handheben ist weiter die Knochenpose aus GesteAnwenden (Teil 2 ersetzt sie durch Clips); Hände stehen bei kleinen Völkern … |
| D247 | erledigt, Rest offen | einzeln | (Neubau Rathaus) Außenumbau Köln: Die sieben Räume stehen in Köln mittig in der Kölner Hülle (koelner_rathaus.glb, 22 × 13 … |
| D256 | offen, im Spiel prüfen | Fundstelle | (Arbeitsbewegungen) Hocker der kleinen Völker „für jetzt so lassen“ (Nutzer 14.11.2026, Variante a): Über der Schulter … |
| D257 | offen | Fundstelle | (Wasser, Strömungsfeld) Schaum am Ufer und an Pfeilern, Mündungslinien und Eisbrei treiben weiter linear mit der Strömung … |
| D258 | offen | einzeln | (Ein Baukasten) Waffenrock der Torwache und die Mitra fehlen der Figur mit Passanten-Skelett (Teil gibt es nur im alten … |
| D261 | offen | Fundstelle | (Neubau Stufe 2/3) Die Räume gibt es jetzt je Haus (&lt;datei>_&lt;raum>_innen); die Häuser der Stufe 1 in den Grundformen 2 … |
| D262 | offen, im Spiel prüfen | Fundstelle | (Stoff) Im Fenster ansehen (Nutzer): wie stark Rock und Schürze beim Gehen nachschwingen (FigurenLod.StoffSteife 2,5, … |
| D267 | offen, im Spiel prüfen | Fundstelle | (Stoff) Die Feder im Spiel kennt die Sitzfläche nicht (Godots SpringBoneCollisionPlane3D ist unendlich und sperrte auch den … |
| D269 | offen | Fundstelle | (Steinebenen) Innenblätter ohne Steinwahl. K4 PavingStones142 (Pflaster, Böden) ist nirgends eingesetzt; passende Bänder … |
| D272 | offen | einzeln | (Klappbrücke, von sound) Kettenrasseln, Knarren der Klappen und Zahnradklicken beim Öffnen und Schließen (Animationen … |
| D277 | erledigt, Rest offen | einzeln | (Klappbrücke Einbau) Die Stoffe der Brücke (Trim, Verdeckung) sind in Stadtansicht.Klappbruecke.cs verdrahtet; im … |
| D278 | offen, im Spiel prüfen | Fundstelle | (von Kern, 16.11.2026) Köln hat wieder zwei Pferche: Die Karte legt das Thema fest (neues Feld thema der Restfläche, … |
| D279 | erledigt (28.12.) | einzeln | (von Kern, 16.11.2026) Die Kapazitätsprüfung setzt jetzt auch Gebäude der Art „Wohnhaus“ (die Startwohnhäuser); … |
| D284 | offen | Fundstelle | (Behang-Stoff) Die Stofftextur liegt im Objektraum, nicht auf dem Tuch: Schwingt der Behang seitlich (wenige Zentimeter), … |
| D293 | offen | Fundstelle | (Wohnhaus Mensch, Grundform 2) Die Laterne des Hauswächters hängt wie bei den Elben vor dem Türblatt (Straßenwand y −0,13, … |
| D296 | erledigt, Rest offen | einzeln | (Wohnhaus Elb, Stufe 2/3) Nicht im Spiel gesehen: nur Blender-Rechenvorschau (Pixel-Look nachgebaut) und Godot --headless; … |
| D297 | offen | Fundstelle | (Wohnhaus Mensch und Zwerg, Stufe 2/3) Noch wie vor dem Klicktest der Elben: Vordach ohne Dicke (Dachfläche und Untersicht … |
| D303 | erledigt, Rest offen | einzeln | (Halbling-Fix, zweiter Klicktest 19.11.2026) Im Spiel gesehen (Vulkan, Pixel-Look an und aus): Dach S2/S3 blau, Backstein S3 … |
| D306 | offen, im Spiel prüfen | Fundstelle | (3D-Gegenstände, Einbau) Kartentisch und Geldtruhe sind im Kontor eingebaut (Festlegungen des Nutzers vom 19.11.2026, … |
| D307 | offen | Fundstelle | (Häuser, Bau auf der NAS; Feinschliff 2, 20.11.2026) 14 Häuser (Mensch Stufe 1, Halbling Stufe 1 Grundform 2 und 4, Halbling … |
| D311 | offen | Fundstelle | (Modulares Wohnhaussystem) Noch nicht gebaut: Schmalhaus 3 m für Kulissenzeilen (k_g3, Nutzer: 3 m nur dort; im Atlas ist … |
| D312 | wartet auf den Nutzer | Fundstelle | (Modulares Wohnhaussystem, Modulprüfung mit Fenster-Varianten, 21.11.2026) Alle zwölf Sätze, je drei Variantenrunden (105 … |
| D313 | wartet auf den Nutzer | Fundstelle | (Modulares Wohnhaussystem, Ecken der Zeilen, 22.11.2026) Das fast schwarze Eckhaus auf den Bildern koeln_eck25 und … |
| D314 | wartet auf den Nutzer | Fundstelle | (Modulares Wohnhaussystem, Modulprüfung nach dem Fix, 21.11.2026) Der Grafik-PC hat die Befunde der ersten Prüfung im … |
| D315 | offen, im Spiel prüfen | Fundstelle | (Modulares Wohnhaussystem) Nicht gemessen: Zeichenaufrufe und Bildzeit einer Stadt mit Zeilen gegen dieselbe Stadt ohne (das … |
| D316 | offen | einzeln | (Dom katholisch) Kein Katalogbild für dom_katholisch in der Palette der Kartenwerkstatt … |
| D317 | teilweise erledigt, Ladezeit offen | einzeln | (Dom katholisch) Die Blätter des Doms (dom_trim_*, dom_innen_trim_*, AO-Atlanten) sind nicht im Vorladen (Vorladen.cs), … |
| D318 | offen | einzeln | (Dom katholisch) Der Bischof trägt keine Mitra (der Baukasten hat keine; Nutzer: eigener Auftrag). Vorgemerkt vom Nutzer, … |
| D319 | offen | Fundstelle | (Dom katholisch) Das Glas hat einen Farbton für alle Fenster; Bildfenster mit mehreren Farben wären eine Erweiterung von … |
| D321 | offen, im Spiel prüfen | Fundstelle | (Dom katholisch) Brand am neuen Dom (--blitzschlag=Dom) nicht angesehen; die Stoffnamen sind die des Rathauses (Schiefer, … |
| D322 | offen | Fundstelle | (Dom-Folge) Im Dom innen zeichnen sich im Pixel-Look die Mauerlagen als waagerechte Streifen ab (Blatt dom_innen_trim, Zweig … |
| D324 | offen | einzeln | (Karren selbst fahren) Kamera zum Karren (Knopf in der Fahrtafel, springt zum gewählten Karren) ist nicht gebaut: Es braucht … |
| D325 | offen | Fundstelle | (Karren selbst fahren) Fahrt Betrieb → Betrieb zeigt der Karren auf dem Weg des Kerns … |
| D327 | offen | Fundstelle | (Bodenflecke) Einwohnerhäuser und die alten Wohnhaus-Modelle (fachwerkhaus bis stadthof, nur noch mit --neubauprobe=0; … |
| D332 | erledigt, Rest offen | einzeln | (Häuserzeilen PR 5) Kulissen auf Resten unter 4 m (3 m nach dem Anschneiden) bleiben leer, es gibt kein 3-m-Modul (k_g3); … |
| D333 | offen | Fundstelle | (--laden) Ein Spielstand, der sich nicht laden lässt (alte Version), schreibt nur eine Zeile ins Protokoll und startet still … |
| D334 | erledigt, Rest offen | einzeln | (Häuserzeilen, Klicktest 03.12.2026) Hanglagen in Köln nicht abschließend geprüft (in den gewählten Ansichten war das … |
| D338 | offen | Fundstelle | (Stadtpalais s4 / Stadthof s5) Mit --neubauprobe=0 fehlen Hinterzimmer und Bibliothek (Neubau-Räume hängen am Schalter) und … |
| D339 | wartet auf den Nutzer | einzeln | Skripte tools/modelle/stadtpalais.py und stadthof.py (Bau der gelöschten alten Modelle) und die Bilder … |
| D340 | offen, im Spiel prüfen | Fundstelle | (Füllhäuser) Im Godot-Fenster nicht gesehen (NAS, kein Klicktest, Auftrag): Bilder bei Zoom 25, 50, 100 (Pixel 2 und 3, … |
| D343 | offen | Fundstelle | Trim-Sheets aus trimsheet.Blatt.speichere vor dem 12.12.2026 (Albedo linear abgelegt, Entscheidung „Köln P3a … Farbraum“): … |
| D346 | offen | Fundstelle | (Haar H3) Der Bart folgt den Gesichtsreglern des Editors nicht (Haut-Korrektur nur für die Mimik gebaut); Hautshader … |
| D347 | offen, im Spiel prüfen | Fundstelle | (Kölner Dom innen, Klicktest 14.12.2026 gemacht; Bilder Austausch\dom_innen_einbau\klicktest\beste) Gesehen und gut: … |
| D348 | offen, im Spiel prüfen | Fundstelle | (Kölner Dom innen) Parallax der Relieftafeln läuft über das Standardmaterial (HeightmapScale 4,5 = 45 mm, Tiefenparallax 4/8 … |
| D349 | offen, im Spiel prüfen | Fundstelle | (Kölner Dom innen) Die Halle läuft im Pixel-Look wie alle Standardmaterialien über den Vollbild-Pass; die Pixel-Mip des … |
| D352 | offen | einzeln | (Gelände, N4-Klicktest 16.12.2026) Die Prüffigur am Hofsaum (Hirte, hof_saum_figur) meldet sich im Log, ist im Bild aber … |
| D357 | offen | einzeln | (Kollision W-2) Handkarren am Greybox-Markt: Passanten geraten an der Naht zwischen Wagen und Deichsel 0,4–0,5 m in den … |
| D358 | offen | einzeln | (FPS) Etwa 2 s Standbild kurz nach dem Ladebild (Köln): Die Zeit liegt in der Arbeit der Knoten außerhalb aller gemessenen … |
| D359 | offen | einzeln | (Stadttracht G-1) Freigeschaltet sind Menschen, Zwerge, Elben und Halblinge, Männer und Frauen; außer den Menschen nur … |
| D360 | offen | einzeln | (Stadttracht G-1) Nächster Schritt beim Elb: Gugel mit zwei gesäumten Ohrdurchlässen (N2-2). Bis dahin bleiben Zwerge, Elben … |
| D364 | offen | einzeln | (Stadttracht G-1) Haar der Halblingin unter der Haube (Nutzer N2-9): kurzes verschwindet ganz, langes und Zöpfe kommen unter … |
| D365 | offen | einzeln | (Köpfe in Räumen) Das Arbeitsmodell hat keine Ohren. Bei kurzem Haar ist die Schläfe drinnen glatte Haut. Das löst sich mit … |
| D366 | offen | einzeln | (Barett) Neu modellieren mit eigener gemalter Textur: weicher Wollfilz oder Samt mit Falten, leicht hängende Krempe, Naht … |
| D368 | offen | einzeln | (VS-6) Ratsherren und Kandidaten hinken auf der Straße und tragen Klappe bzw. Verband; eigener Schritt nach diesem PR |
| D369 | offen | einzeln | (Versehrungen VS-1, nächster Schritt) Hinken auf der Straße: Im normalen Spiel ist der Hinkgang noch nirgends zu sehen, denn … |
| D370 | offen, im Spiel prüfen | Fundstelle | (Versehrungen VS-1) Oberhäupter auf der Zuhörerbank der Ratssitzung bekommen Klappe und Verband seit Abnahme 6 (sie nutzen … |
| D373 | offen, im Spiel prüfen | einzeln | (von Modelle, Halslänge 22.12.2026) In figuren/koerper/z_w1.glb und h_w1.glb sitzt der Kopf 18,5 mm bzw. 25,6 mm tiefer … |
| D375 | offen, im Spiel prüfen | Fundstelle | (API-Befunde 22.12.2026) Klicktest am PC steht aus, alles bisher nur im Code belegt und gebaut: - Innenansicht: … |
| D378 | offen | Fundstelle | (API-Befunde) Ergrauen: Der Vergleichstext der Raumfiguren (Stadtansicht.Neubau.cs in NeubauInnenBeleben, … |
| D379 | unklar | einzeln | (API-Befunde) Verdacht, nicht nachgestellt: Die Trittflächen abgerissener oder anders großer Häuser bleiben in _fundamente … |
| D382 | offen | einzeln | (Verstärkte Eichentür, Symbol) einrichtung_eisentuer.png zeigt noch die alte Eisentür und muss eine verstärkte Eichentür … |
| D384 | offen, neu | einzeln | (Dom der Ahtnen) Bisher nur Köln; die Neubau-Dome zeigen bei ahtnischem Stadtglauben weiter keine Einrichtung. |
| D388 | offen, neu | Fundstelle | (von Leveldesign, Paket 3 der Dome, 12.12.2026) Die Greybox trägt dom_katholisch jetzt selbst (Fläche 20 × 38 m, Mitte −23 … |
| D389 | offen, neu | einzeln | (Stadttracht G-1) Die Frisuren em03, em07, em09, ew01, ew02, ew06, ew10 und zm05 stecken mit Karten 35 mm und tiefer im Hemd … |
| D390 | offen, neu | Fundstelle | (S2) Arbeiter auf der Baustelle (S2-17) folgen als eigener Schritt; ihre Plätze stehen schon in BauStellen. Stadtbaustellen … |
| D392 | offen, neu | einzeln | (Schmied Stufe 3) Feine Inneneinrichtung als eigener Schritt (Nutzer 22.12.2026): Requisiten, Bücher am Lese- und … |
| D394 | offen, neu | Fundstelle | (Schnee, Gegenstände) 14 Stadtgegenstände der Restflächen (props/fuellung_stadt_…, zusammen rund 40 m² nach oben, am größten … |
| D395 | offen, neu | einzeln | (Schnee, Schmiede) Die Sandsteinquader (Schmied_Sand, Parallaxe) bekommen keinen Schnee und keine Nässe: Kaminköpfe und … |
| D398 | offen, im Spiel prüfen, neu | Fundstelle | (Fehlersuche Anzeige, 23.12.2026) 22 Befunde in docs/entwuerfe/fehlersuche-anzeige-2312.md. Offen sind dort noch: Pausen der … |
| D399 | offen, im Spiel prüfen (gekürzt), neu | einzeln | (Hänger, 23.12.2026) Die Behebungen aus docs/entwuerfe/fehlersuche-anzeige-2312.md (Vögel, Tiere, Strömungsfeld, Gärten, … |
| D400 | offen, neu | Fundstelle | (von Oberfläche) Lange Bilder beim Setzen der Startplätze, die jedes neue Gebäude betreffen (--ladezeit=dauer, Probestadt, … |
| D402 | erledigt (28.12.) | einzeln | (Zeilenbrand) Auf den dicken Strohdächern der Zeilen fehlt nach dem Brand der Ruß, die Wände darunter sind schwarz: Die … |
| D403 | erledigt (28.12.) | Fundstelle | (Zeilenbrand) Weitere Lücken beim Ruß, alle schon vorher so: An der Straßenseite der übrigen Häuser wird nur das Erdgeschoss … |
| D404 | erledigt (28.12.) | einzeln | (von Leveldesign, 25.12.2026) Streife: Zum Mauerweg zählen Gassenpunkte bis 12 m von der Mauer (MauerAbstand in … |
| D405 | offen, neu | einzeln | (von Leveldesign, 25.12.2026) Mauer am Hang: MauerStueckBasis (Stadtansicht.Mauer.cs) dreht jedes Mauerstück in die Neigung … |
| D406 | offen, neu | einzeln | (von Leveldesign, 25.12.2026) Durchfahrt der Stadttore: Das Spiel hält in jedem Tor eine 5 m breite Gasse frei … |
| D407 | offen, neu | Fundstelle | (S2, Baugerüst) Ohne Gerüst bleibt an der hinausgerückten Linie (S2-24) nur noch der Stadthof der Elben (S5 g1). Wo am Platz … |
| D410 | wartet auf den Nutzer, neu | einzeln | (S2, Baugerüst) game/assets/modelle/requisiten/s2_geruest.glb wird nicht mehr benutzt und kann nach der Abnahme weg. |
| D415 | offen, neu | Fundstelle | (Kleiderdatei, Fernfassung) Beim Mann bleibt hinten rechts in der fernen Borte eine Stufe von 5 mm (Leinenkante) und 7 mm … |
| D423 | offen, neu | Fundstelle | (Vorladen, 25.12.2026) Nach jedem Godot-Update neu prüfen: Der Stillstand beim ersten Start steckt in Godot 4.7.2 … |
| D424 | offen, neu | Fundstelle | (Vorladen, Vorschlag) Die acht Körper brauchen beim Laden am längsten (NAS je 0,35 bis 0,75 s), weil ihre rund 15 Bilder … |
| D425 | offen, neu | Fundstelle | (Vorwärmen, 25.12.2026) Auf langsamen Rechnern bleiben Regen und Schnee unvorgewärmt: Dauern die ersten drei Bilder hinter … |
| D427 | offen, neu | einzeln | (Räume Weg 2, N2-12) Bisher tragen nur Menschenmann und Menschenfrau in der Wohnstube den Stufe-20-Körper. Es fehlen Kinder, … |
| D430 | offen, neu | Fundstelle | (Räume, 26.12.2026) Im eigenen Wohnhaus baut das Spiel unsichtbar auch die alte Stube samt Figuren mit auf (schon vor den … |
| D431 | offen, neu | Fundstelle | (Beenden, 26.12.2026) Nach jedem Godot-Update neu prüfen: Der Hänger beim Beenden steckt in Godot (Meldung … |
| D433 | erledigt (28.12.) | einzeln | (Kartenwerkstatt, 26.12.2026) Karten sicher ersetzen: Die Werkstatt überschreibt Karten und den Felsgruppen-Katalog … |
| D435 | offen, neu | Fundstelle | (Passanten, 26.12.2026) Reicht die Grenze von 2 s nicht (leerer user://passanten_vat/, langsamer Rechner), stockt das … |
| D439 | offen, neu | einzeln | (Raumlaterne, 27.12.2026) Handlaterne der Wachen und Passanten ist noch das alte Teil in gebaeude/lichter.glb. Ein Tausch … |
| D441 | offen, neu | einzeln | (Stadtkleidung, 27.12.2026) Die Finger schließen sich noch nicht um den Bügel der Laterne und den Stiel der Fackel (eigener … |
| D443 | erledigt (28.12.) | einzeln | (Passanten, 27.12.2026) Zieht jemand weg, während im selben Augenblick jemand zuzieht, bleibt die alte Figur stehen, bis die … |
| D444 | offen, neu | Fundstelle | (Nachtlichter, 27.12.2026) Lichtfleck und echtes Licht folgen einer getragenen Laterne ein Bild später, weil … |
| D445 | offen, neu | Fundstelle | (Stadtkleidung, 27.12.2026) Der Strumpf steht über den Schuhrand: beim Menschenmann vorn als heller Zipfel (2,7 mm in Ruhe, … |
| K3 | offen · in Arbeit | einzeln | (Nutzer) Pausenregeln im Multiplayer |
| K4 | offen | einzeln | (–) Sporadisches Leck beim Beenden im Rauchtest finden: „10 ObjectDB instances leaked“ und „10 RID allocations of type … |
| K8 | offen | Fundstelle | (Nutzer) Ohne Karte (messen 30 20, Köln) baut die KI nicht, und seit Datenversion 40 gibt es dort keine Werkstatt mehr zu … |
| K16 | erledigt, Rest offen | einzeln | (Plan des Nutzers, 27.10.2026; später mit Designfragen und Messung) Dom als Amt, Kirchen begrenzt: Der Stadt-Dom wird die … |
| K18 | offen | einzeln | Dolch statt Rapier (PR #232): Der Parfumeur liegt die ersten Jahre unter dem alten Stand (nach 5 Jahren 4.013 statt 5.840 … |
| K22 | teilweise erledigt (28.12.): Aufbau und Spielstand fertig, offen nur der erweiterte Gleichheitstest (Schritt 1.4) | einzeln | (Mehrspieler) Partieaufbau für mehrere Menschen: NeuePartie kennt genau einen Menschen, der Spielstand merkt sich ein … |
| K25 | teilweise erledigt (28.12.): Spielende rechnet der Kern, Rest offen | einzeln | (Mehrspieler M3) Was heute außer Befehlen den Zustand ändert, muss zu Befehlen im Zugtakt werden, sonst bleibt das … |
| K29 | offen | Fundstelle | (–) Die Ersparnis eines Wegausbaus (Stadtwirtschaft.GesparteMinuten) rechnet wie das Spiel in ganzen Minuten; bei kleinen … |
| K39 | offen | einzeln | (Raster-Bauzonen, an Oberfläche/Darstellung) Kartenwerkstatt: Knopf „Bauzonen berechnen“ (Kartenentwurf.BauzonenAusRaster(), … |
| K57 | erledigt, Rest offen | einzeln | (Versehrungen, an Darstellung) Porträt-Ebenen (Narbe, Brandmal, Augenklappe), Leinenverband und Baukasten (Zusatzpose, … |
| K58 | offen | Fundstelle | (Entscheidungen) messen meldungen zählt die Entscheidungen noch nicht (Plan N11, Abschnitt 5). |
| K60 | offen, im Spiel prüfen | Fundstelle | (Neue Partie) Messung der KI-Stärke Leicht und Schwer (kiStaerke, Datenversion 85) mit messen bericht – die Werte sind … |
| K61 | teilweise erledigt (28.12.): Züge je Platz, `SpielerWuerfeln` offen | Fundstelle | (Neue Partie) Mehrspieler: ZugWurf und SpielerWuerfeln gelten für den einen Menschen (Hof 1); für mehrere Menschen braucht … |
| K62 | offen | Fundstelle | (Klappbrücke) Läuft der Schiffshandel wieder (schiffshandel.aktiv), kommt kein Zierschiff, und die Klappbrücke bleibt zu – … |
| K67 | offen | Fundstelle | (Nur noch Bauzonen, alte Spielstände) Für Spielstände von vor dem 16.11.2026 bleiben im Kern: … |
| K73 | offen | einzeln | (Hausfarbe aus dem Wappen, an Oberfläche/Darstellung) Die Musterhäuser im Hauptmenü (SpielhaeuserMuster) nehmen jetzt die … |
| K75 | offen | Fundstelle | (Zufallsgegner, an Oberfläche) Die Kartenwerkstatt zeigt Umland-Startplätze und Namen der Stadt im Reiter Start nur an; … |
| K79 | erledigt, Rest offen | einzeln | (Karren selbst) Strecke Betrieb → Betrieb hat noch keinen Kartenverlauf für das Bild (nur Stücke für Fahrzeit und … |
| K83 | erledigt, Rest offen | einzeln | (Häuserzeilen PR 2) Die Kapazitätsprüfung (Kapazitaetspruefung, Kartenwerkstatt) steht noch auf dem freien 2-m-Raster, auch … |
| K85 | offen | einzeln | (Häuserzeilen PR 2) Mit Format 5 lädt das Spiel keine älteren Spielstände mehr; die Umwandlungen alter Stände … |
| K86 | wartet auf den Nutzer | Fundstelle | (H12) Das 2-m-Raster des Bauwesens bleibt für Daten ohne Abschnitt „zeilen“ (nur Tests). Ganz entfernen (Code FreieOrte, … |
| K88 | offen | einzeln | (Häuserzeilen, 03.12.2026) Spielstände mit Datenversion 103, in denen nach einem Abriss schon eine Kulisse in ein anderes … |
| K90 | offen | Fundstelle | (Häuserzeilen, 03.12.2026) zeilenhaus:greybox ist ein Sonderweg im Schlüsseltext von fussGewicht; eigene Karten bekommen … |
| K93 | offen | Fundstelle | Kapazitätsprüfung, Startorte an den Fronten (11.12.2026): In Köln sind zwei der vier Häppchen (Fronten, Stellen) gröber als … |
| K94 | erledigt (28.12.) | einzeln | (Mehrspieler, 22.12.2026) Ändert ein Befehl die Zahl der wirtschaftenden Häuser (letzten Arbeiter entlassen, ersten … |
| K97 | teilweise erledigt (28.12.): Aufbau mit mehreren Menschen fertig, Zugtakt offen | Fundstelle | (Startwürfeln, Mehrspieler) Der Kern würfelt und setzt mit mehreren Menschen (Startreihenfolge.Eroeffnen), der Partieaufbau … |
| K101 | offen, neu | einzeln | (Dauertest) EntwicklerDiebeshaus öffnet bewusst einen Betrieb ohne Platz auf der Karte; das Laden gibt ihm einen. Nur für … |
| K103 | offen, neu | Fundstelle | (Karrenweg am Brunnen, 23.12.2026) Beginnt oder endet eine Fahrt zwischen zwei Betrieben oder zum Hafen weniger als 4,5 m … |
| K105 | offen, neu · in Arbeit | einzeln | (Balancing, 24.12.2026) Nach „Balancing 5“ (Datenversion 113, unten) noch außerhalb der Ziele: Geldleiher +15 % (wagemutig … |
| K107 | erledigt (28.12.) | einzeln | (von Leveldesign, 25.12.2026) Mauerplan: Steht ein Tor auf einer Ecke der Mauer, kürzt er nur die Strecke, auf der das Tor … |
| K109 | wartet auf den Nutzer, neu | einzeln | (Karrenfenster, 26.12.2026) Frage an den Nutzer: Was tut ein automatisch fahrender Karren mit dem Rest, der nicht ins Lager … |
| K111 | teilweise erledigt, `Zahlenformat` und Ladereihenfolge offen | einzeln | (Karrenfenster, Prüfung 26.12.2026) HandelsauftragVerboten und HandelsauftragStarten: Sind mehrere Posten falsch, hängt der … |
| K112 | offen, neu | einzeln | (Karrenfenster, 26.12.2026) Beim Einmergen in kern/heumarkt-halte: Dort gibt es Karren.Karrennummer (für die Halteplätze, … |
| O1 | offen, im Spiel prüfen | Fundstelle | Charaktereditor, Oberfläche (Branch phase5/charaktereditor-gesamt, 03.12.2026): Kern, Fenster und Kopf z_m1 (v2, Dateien … |
| O2 | offen | Fundstelle | Charaktereditor, Ohren (Branch phase5/editor-ohren, 03.12.2026): Elben- und Orkohren färben jetzt mit (Klicktest, 11 von 18 … |
| O3 | offen | Fundstelle | Charaktereditor, Feinschliff (Branch phase5/editor-feinschliff, 03.12.2026): Offen: (1) Elbenohr innen bei freier Hautfarbe … |
| O5 | offen | einzeln | Umbau auf den Stil „Zunftlade“ (Entscheidung unten „Stil der Oberfläche“): vor dem Umbau Entwürfe zeigen; dann Tafeln, … |
| O11 | erledigt (28.12.) | einzeln | (von kern) Erbgut (Charakter-Editor, Phase 1): Knopf „Erbgut neu würfeln“ im Entwicklerfenster bei der Person (wie … |
| O12 | wartet auf den Nutzer | einzeln | DirectX 12 im Export: Godot legt D3D12Core.dll und d3d12SDKLayers.dll nur bei, wenn application/export_d3d12 der … |
| O14 | offen | einzeln | (von Kern) Mehrere Marktplätze je Stadt (Köln: Heumarkt, Alter Markt, Neumarkt; Branch phase5/gehtempo): Ein Stadtmarkt mit … |
| O15 | offen | Fundstelle | (von Kern) Jahreszeiten mit Folgen (Datenversion 69, Stadtwirtschaft.Jahreszeiten): Die Meldungen kommen schon … |
| O16 | offen | Fundstelle | (von Kern) Hafentafel und Schiffsverkehr (schiffshandel.verkehrBeachten, Datenversion 69): Der erwartete Gewinn aus … |
| O17 | erledigt, Rest offen | einzeln | Benachrichtigungen Stufe 2 (kern + oberflaeche): Der Kern meldet strukturierte Ereignisse (Art, Betroffener, Ort, … |
| O18 | offen | Fundstelle | Benachrichtigungen: Ton meldung_siegel und meldung_brief (Glockenspiel-Töne, selbst synthetisiert, vom Nutzer gewählt; … |
| O21 | offen, im Spiel prüfen | Fundstelle | (Stress 3b) Klicktest des Stressbalkens auf der NAS steht aus (Startoption --entwickler=1 --stress=75 --charakter=oberhaupt; … |
| O22 | offen, im Spiel prüfen | Fundstelle | (Geheimnisse) Klicktest der Siegel auf der NAS steht aus: Charakterfenster (Startoptionen siehe nächster Punkt) sowie … |
| O23 | offen, im Spiel prüfen | Fundstelle | (Geheimnisse 3c) Klicktest auf der NAS steht aus (Schritte im Bericht des PR): --entwickler=1 --geheimnis=Ehebruch:rivale … |
| O25 | offen | Fundstelle | Entscheidungsbrief: Ton meldung_entscheidung (Glockenspiel, vom Nutzer gewählt; die Mahnung hat den eigenen Ton … |
| O28 | offen | Fundstelle | (3D-Handschuh) Knöchelreihe nicht klar, Rücken weiter weich, Schlaufe unter dem kleinen Finger, Mulde Daumen/Handballen … |
| O32 | offen (gekürzt) | einzeln | Ratskammer ins Thema umstellen: Der Reiter „Ämter“ (Ratsbaum) und die Kurzübersicht sind im Thema rat_thema.tres. Die … |
| O40 | erledigt (28.12.) | einzeln | (von Kern) „Härte der Zeit“ stellt seit Datenversion 94 auch den strengen Winter (15 / 20 / 30 % der Winter, … |
| O41 | offen | Fundstelle | (3D-Briefe) Ein Brief, der das Blatt ganz streckt (ab etwa sieben Zeilen-Blöcken), ist bei 1600 × 900 rund 860 Pixel hoch … |
| O42 | erledigt, Rest offen | einzeln | (Hinterzimmer) Schritt 2: Buchmodell auf dem Kartentisch bzw. vorhandene Buchschau (BuchAblauf); die Zeichen sind die … |
| O49 | offen | Fundstelle | (Zunftlade, Teil 2) Die alten Tafeln haben ihre festen Farben und Größen weiter im Code (rund 800 Stellen); auf dem … |
| O52 | erledigt (28.12.) | einzeln | (von Kern) Seit der Halt der Ratssitzung entfernt ist (30.11.2026), wird RatssitzungAnzeige.AmZug nur noch mit null … |
| O53 | erledigt (28.12.) | einzeln | (von Kern) Kundschaft des Geldleihers anzeigen (Verwaltung der Wechselstube): Bankwesen.Kundschaft(betrieb) (0–1, Anteil des … |
| O56 | erledigt (28.12.) | einzeln | (von Kern) Hauschronik, Urteile (14.12.2026, Branch phase5/hauschronik): neue Chronikart.Urteil (Schuldspruch des … |
| O57 | offen | einzeln | (Texte, 22.12.2026) Bei Ratsfrauen steht in den Meinungsgründen noch „ihn“ („Hat ihn verklagt“, „Stimmte im Rat gegen ihn“). … |
| O59 | wartet auf den Nutzer, neu | einzeln | (von Kern) Rest aus PR #177, nur ein Vorschlag: neben der Nachfrage auch die Einwohner der Stadt nennen … |
| O62 | offen, neu | einzeln | (Lagerfenster, LA-5, vom Nutzer mit ja entschieden) Tresor und Waffenkammer mit Bildern zeigen und die Einrichtung dort … |
| O63 | offen, neu | einzeln | (Würfeln um die Startplätze) Mehrspieler: StartplatzVerfallen mit den Fristen zählt die Oberfläche noch nicht. … |
| M1 | offen | einzeln | (von Modelle) Tripo-Möbel: Zwerg, Elb, Halbling und Mensch Grundformen 2 bis 4 haben noch die alten Kisten-Möbel (Varianten … |
| M5 | wartet auf den Nutzer | Fundstelle | (von Modelle) Die Einzelblätter neubau/*trim*.png (Häuser, Innen, rathaus_trim_*) werden zur Laufzeit nicht geladen und … |
| M6 | unklar | Fundstelle | (von Modelle, an Darstellung) Shader des Geländes (boden*.gdshader*, acker, gras, fernland, bodennebel) und Fels-Farbe in … |
| M9 | offen | Fundstelle | berg_grube.glb kommt in Godot ohne vertex_color_use_as_albedo an (die Umlandbetriebe mit denselben Importeinstellungen … |
| M15 | erledigt (gegenstandslos), Rest offen | einzeln | (Karren-Nachtrag, Rest) Köpfe und Mähne der Zugtiere: Pferdekopf nah eckig und glatt (Unterteilung/Glättung), Ochsenrumpf … |
| M17 | erledigt (28.12.) | einzeln | (Neubau Rathaus) tools/modelle/pruefen.py kennt weiter den Modus --innen --sonderbau (früher für rathaus_innen.glb), er hat … |
| M24 | offen, im Spiel prüfen | Fundstelle | (Neubau Stufe 2/3) Nicht geprüft: das Bild im Spiel (kein Klicktest mit Vulkan; nur Blender-Kontrollbilder und --headless), … |
| M29 | erledigt (gegenstandslos), Rest offen | einzeln | (von Modelle, an Oberfläche) Ork und Oger stehen nicht in Hauptmenue.Spielbare, die Köpfe ork_m1 und oger_m1 sind im Editor … |
| M31 | erledigt (28.12.) | einzeln | (von Infra, Doku-Aufräumen 20.12.2026) darstellung_dreiecke_zwerg_elb_s3.md und darstellung_geometrie_zwerg_elb_s3.md liegen … |
| M32 | offen, im Spiel prüfen | Fundstelle | (von Modelle, Texturkorrektur KF-1/KF-2) Die nachgemalten Köpfe sind im Charaktereditor mit Vulkan geprüft … |
| M33 | offen | Fundstelle | (von Modelle, Halsübergang) Alle acht Stufe-20-Körper sind übernommen (Runde 2, Tabelle unten). Reste: Unter Bewegung kippen … |
| M34 | erledigt, Rest offen | einzeln | (von Modelle, Halslänge Runde 3) z_w1 und h_w1 haben einen kürzeren Hals (Runde 5: Kopf 18,5 und 25,6 mm tiefer, Tabelle … |
| M35 | offen, neu | Fundstelle | (von Leveldesign, 25.12.2026) Torburgen am Hang: Die Torburg steht waagrecht auf der Höhe der Tormitte. In Köln fällt der … |
| S2 | offen | einzeln | Schritt 6: Geräusche an Orten (Werkstätten, Markt, Hafen) und Innenräume (die Schankstube ist fertig, Glocken und Wetter … |
| S6 | offen | einzeln | Ein Test der Umrechnung KlangDienst.ProzentZuDb fehlt, weil sie im Spielordner liegt und die Tests nur den Kern kennen; … |
| S10 | offen | Fundstelle | (Umgebung) Originale statt HQ-Vorschauen (Anmeldung bei freesound nötig): gleiche Nummern, neu bauen mit … |
| S20 | wartet auf den Nutzer | Fundstelle | (Gespräche) Gesprächsrunden von Passanten im Stil von Gothic 1 (kurz, derb, direkt), lageabhängig: Stil- und Bauleitfaden … |
| S25 | wartet auf den Nutzer | Fundstelle | (Musik) Pausen in Echtzeit-Minuten: Der Auftrag nannte „1–3 Spielminuten“; eine Spielminute dauert bei Tempo 1 etwa 0,8 s, … |
| S26 | offen | einzeln | (Musik) Fehlende Auslöser im Kern: „Brand löschen“, „Kampf der Wache“ und eine Gefahrenmeldung der Wache meldet der Kern … |
| S27 | offen | einzeln | (Musik) Orks und Oger haben kein Volksstück und keinen Glauben mit Stück (Naturglaube); die Tageswahl nimmt dann nur … |
| S28 | wartet auf den Nutzer | Fundstelle | (Musik) Dateigröße: 48 Stücke zusammen etwa 131 MB (Runde 1: 23 Stücke 70 MB, Runde 2: 25 Stücke 61 MB; OGG Vorbis Stereo … |
| S29 | offen, im Spiel prüfen, neu | einzeln | (von Oberfläche) Würfeltisch: Aufnahmen fehlen, alles andere ist da (WU-26; der Nutzer hört sie, bevor sie ins Spiel … |
| L5 | offen | Fundstelle | Felsberg im Katalog 52 × 38 m, das Modell berg_grube nur 45 × 32,5 m; mit dem Rand überdecken die Felsberge der Gruben … |
| L9 | offen | einzeln | Kartenwerkstatt: Die Vorschau beim Ziehen einer Mauerecke rechnet die wandernden Tore wie der Kern nach (ToreNachher); … |
| L16 | offen | Fundstelle | (von Kern) Höhenkarten (Terrain3D-Übernahme Etappe 2): Das Kartenskript liest r16/raw ein (hoehenkarte-einlesen, … |
| L17 | offen | Fundstelle | (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Die Karten sind ohne Plätze, Hofstellen und Startplätze neu geschrieben, … |
| L18 | offen | einzeln | (von Kern, 16.11.2026) Die Kartenprüfung kennt die Regeln für Werkstatt- und Wohnhausplätze noch (werkstattabstand, mauer, … |
| KI1 | offen | einzeln | (von Kern) Die KI-Häuser nutzen die Werkstatt wie in Gilde 1 noch nicht ganz (PR #152): Sie zahlen üblichen Lohn ohne Prämie … |
| KI4 | offen | Fundstelle | (von Darstellung) Hafenarbeit plant Bündel zu 3 Stücken (Zierfahrplan.HubGroesse, HubAnteil, Hafenarbeit.Planen, Test … |
| KI9 | erledigt, Rest offen | einzeln | Häuserzeilen PR 3: Der Rückfall der KI auf das freie Raster fällt weg, wenn die Karten nur noch Bauzonen mit Fronten haben … |
| KI10 | wartet auf den Nutzer, neu | Fundstelle | Vorschlag, wartet auf Entscheidung (untersucht am 23.12.2026, Messung „Stillstand nach dem Karrenkauf“): Die Schätzung … |
| KI12 | offen, neu | einzeln | (von Kern) Hafen im Ertrag eines Neubaus: Der Vergleich der Vorhaben (Expansionskandidaten) rechnet für eine neu zu bauende … |
| KI13 | offen, neu | einzeln | Die Warenwahl (ProduktWert) kennt die Einrichtung nicht: Kalkulation.WertJeArbeitsminute teilt durch … |
| I1 | offen, im Spiel prüfen | einzeln | TressFX fester Takt: tools/tressfx.version zeigt auf tressfx-a5cc2b1-takt1. Noch zu tun (Darstellung): Spiel mit … |
