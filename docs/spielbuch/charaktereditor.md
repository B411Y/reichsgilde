# Charaktereditor

Stand 02.12.2026: Die Grundlage im Kern steht (Kopfform, Gesichtsgene und Hautfarbe werden geprüft und gespeichert), die Oberfläche steht, und es gibt zehn 3D-Standardköpfe (siehe „Herkunft der Köpfe“). Der Rest des Kapitels ist Plan. Beim Start einer neuen Partie baut der Spieler seinen Charakter. Festgehalten ist nur, was der Nutzer entschieden hat; Offenes steht gekennzeichnet am Ende.

## Wer wird gebaut

- Der Editor gilt **nur für den Spielercharakter**.
- Familie und Kinder entstehen über **Vererbung**: Mischung der Regler der Eltern plus Zufall (siehe [Erbgut](erbgut.md)).
- KI-Häuser würfeln ihre Charaktere aus **demselben System**.

## Ablauf

Beim Start einer Partie gibt es zwei Schritte wie bei *Crusader Kings 3*:

1. **Dynastie:** Name, Wappen, Volk, Glaube.
2. **Eigener Charakter:** 3D-Kopf, Gesichtsregler, Hautfarbe.

Die Gesichtsregler stellen die Gene des [Erbguts](erbgut.md) ein, jedes von 0 bis 255, auch weit außerhalb dessen, was im Volk üblich ist. Einzige Ausnahme sind die **Hauer**: Menschen, Zwerge, Elben und Halblinge bekommen keine. Was nicht eingestellt ist, wird gewürfelt. Kinder erben die Gene, bleiben aber im Rahmen ihres Volkes. Eine frei gewählte Hautfarbe („Alle Farben erlauben“) gilt nur für den eigenen Charakter und wird nicht vererbt.

Das Aussehen wird gespeichert, ist aber vorerst **nur im Editor** zu sehen, nicht in der Stadt und nicht im gemalten Porträt. Körper, Frisuren und Bärte kommen später.

## Gesicht

- **4 Gesichter je Volk und Geschlecht**.
- Frisuren zur Wahl, Augenbrauen, Augenfarbe, Bart (optional).
- **Schichten** für Dreck, Tätowierung, Schminke und Narben.
- **Formregler** für Nase, Augen, Ohren, Mund, Kinn, Wangen und Brauen. Es sind eigene Formschlüssel, nicht die Mimik. Seit dem 03.12.2026 hat jeder Formschlüssel der Köpfe ein Gen, neu sind abstehende Ohren, Ohrenhöhe, Augenhöhe, Nasenspitze, Mundhöhe und Kinnlänge. In der Mitte des Volkes steht der Kopf so da, wie er modelliert ist.
- Die Grenzen sind **weit**: Hässliche Figuren sind ausdrücklich erlaubt. Verhindert werden nur kaputte Netze und Durchstöße.
- **Alter** als Regler, gekoppelt an Form und Textur. Halblinge 20 bis 90 Jahre, Menschen 18 bis 75. Haare werden vorerst nur grau; der zurückweichende Haaransatz kommt später.
- **Bartwuchs** 0 bis 100 %.
- **Zahnpflege** in gleichmäßigen Stufen 0 / 0,25 / 0,5 / 0,75 / 1.

## Bart

Stand 12.12.2026: Der Kern merkt sich Bart, Bartfarbe, Haarfarbe und Bartwuchs des eigenen Charakters; die 3D-Vorschau kann schon zwei Bärte am Zwergenmann (Kopf 1) zeigen: den Vollbart mit Goldzöpfen und den Kurzbart. Der Reiter „Bart“ zum Auswählen kommt im nächsten Schritt; bis dahin gibt es die Bärte nur für Prüfbilder.

- **Wer Bart trägt:** die Männer der Menschen, Zwerge und Halblinge und von den Frauen nur die Zwerginnen. Wer Bart tragen darf, wählt jeden Bart der Liste, Zwerginnen also auch die Männerbärte und Männer auch den Zwerginnen-Kurzbart. Elben tragen nie Bart, weder Männer noch Frauen. „Kein Bart“ geht für alle.
- **Die Bärte:** Vollbart mit Goldzöpfen, Kurzbart, Bartzopf, Gabelbart, Menschen-Vollbart, Schnurrbart, Menschen-Kurzbart, Kinnbart, Halbling-Kurzbart, Halbling-Koteletten und Zwerginnen-Kurzbart.
- **Bartfarbe** ist ein eigener Wert neben der Haarfarbe, im Farbrahmen der Haare des Volkes. Wer keine wählt, bekommt die Farbe seiner Haare.
- Bart und Bartfarbe gehören nur dem eigenen Charakter; Kinder erben sie nicht. Alle anderen Figuren bekommen ihren Bart weiter aus dem Erbgut.

## Farben

- Haar, Bart, Augen und Haut werden über einen **Farbkreis** gewählt, dazu ein Regler für die Helligkeit und Schnellwahl-Felder mit natürlichen Tönen.
- Die **Hautfarbe ist je Volk eingegrenzt**. Der Schalter „Alle Farben erlauben“ gibt das volle Spektrum frei.

## Körper

- Männlich oder weiblich, auf Basis des UBC-Körpers (gekauft, bearbeitet).
- Ein **Dreieck** mit dünn, dick und muskulös sowie ein Regler für die **Körpergröße**.
- Muskulös und dünn gibt es schon als Regler (v5). „Dick“ ist offen und wird gemeinsam mit dem Nutzer gemacht.

## Bedienung beim Partiestart (Oberfläche, Stand 02.12.2026)

„Neue Partie“ hat zwei Schritte, oben als Schrittleiste: **1 Dynastie** (Name des Hauses, Wappen, Volk, Glaube, Startberuf, KI-Gegner) und **2 Oberhaupt**. In Schritt 2 stehen links der 3D-Kopf (mit gedrückter Maustaste drehen, Mausrad zoomt) und rechts die Reiter: **Gesicht** (eine von vier Kopfformen, dazu die Gesichtsregler; es erscheinen nur Regler, die der gewählte Kopf auch umsetzen kann), **Haut** (im Rahmen des Volkes; „Alle Farben erlauben“ öffnet einen freien Farbwähler) und **Porträt** (Gesicht, Haar- und Augenfarbe des gemalten Porträts, das in der Partie gilt). Unter dem Kopf würfelt „Zufall“ Gesicht und Haut innerhalb der Grenzen des Volkes (die Kopfform bleibt), „Zurücksetzen“ stellt alles auf den Vorschlag des Volkes. Wechselt ihr Volk oder Geschlecht, stehen Kopf, Regler und Haut ebenfalls wieder auf dem Vorschlag des Volkes. Ist das Fenster zu schmal (Hochformat), stehen Kopf und Reiter untereinander. Mit Tab, Pfeiltasten und Esc lässt sich alles ohne Maus bedienen. Den Kopf seht ihr vorerst nur im Editor.

## Technik

- Der Kopf wird beim Laden **einmal auf der CPU fertig gerechnet**.
- Im Spielstand und im Netz stehen **nur Ganzzahl-Parameter**, deterministisch für den Mehrspieler; Zufall nur aus der gemeinsamen `Zufallsquelle`.
- Die Texturschichten werden einmal verrechnet.
- Budget: Kopf Low etwa 5.500 Dreiecke fertig (Menschen und Halblinge 5474, Elben mit Ohren etwa 5.800); davon ist die FaceBuilder-Haut allein 1497 Punkte und 2970 Dreiecke, der Rest sind Augen, Wimpern, Lidteile, Zähne und Zunge. Körper etwa 8.800 (Mann) bzw. 9.150 (Frau) Dreiecke ohne Kopf, Hände original; dazu LOD-Stufen für Weit und Fern.
- Alle Köpfe haben dieselbe Topologie, damit die Regler als Formschlüssel auf jedem Kopf gleich wirken.

## Herkunft der Köpfe

- FaceBuilder Low, vom Nutzer bearbeitet.
- Textur aus Tripo nach dem Ablauf: Artwork, Gemini-Rundumansicht, Tripo, dann unser Rezept v3.
- **Vorhanden sind alle 36 Köpfe** (Fassung v6, Halsrand angeglichen, Elben mit Ohrnaht-Korrektur): je Volk (Mensch, Zwerg, Elb, Halbling) vier Gesichter für Mann und Frau; dazu zwei Ork- und zwei Ogerköpfe für Passanten und spätere Porträts (Orks und Oger sind nicht spielbar und erscheinen im Editor nicht). Die beiden Menschen m_m1 und m_w1 sind vorläufig. Ohne Kopf meldet der Editor „fehlt“ und die Partie lässt sich trotzdem starten.

## Vorschlag, offen

Nicht vom Nutzer bestätigt:

- „Bart wie Haar“ als Schalter.
- Grau legt sich über die gewählte Haarfarbe.
- Die KI würfelt nur natürliche Töne.
- Verschiedenfarbige Augen.

## Offene Punkte

- Dick-Körper (gemeinsam mit dem Nutzer).
- Halblinge: Lippenrot nur +10 % Textur.
- Wimpern-Variante im Blinzeln.
- Hauer-Kollision im Godot-Shader.
- Falten dynamisch: Lizenz von RoboPoets ungeklärt.
- Bart-Budget (Dreiecke).
- Körper: Vergleichsbild MPFB gegen UBC-Quelle steht aus.
- Steam-Angabe zu KI-Inhalten bei Veröffentlichung.
