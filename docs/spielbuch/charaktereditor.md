# Charaktereditor

Plan (Stand 28.11.2026, noch nichts gebaut): Beim Start einer neuen Partie baut der Spieler seinen Charakter. Festgehalten ist nur, was der Nutzer entschieden hat; Offenes steht gekennzeichnet am Ende.

## Wer wird gebaut

- Der Editor gilt **nur für den Spielercharakter**.
- Familie und Kinder entstehen über **Vererbung**: Mischung der Regler der Eltern plus Zufall (siehe [Erbgut](erbgut.md)).
- KI-Häuser würfeln ihre Charaktere aus **demselben System**.

## Gesicht

- **4 Gesichter je Volk und Geschlecht**.
- Frisuren zur Wahl, Augenbrauen, Augenfarbe, Bart (optional).
- **Schichten** für Dreck, Tätowierung, Schminke und Narben.
- **Formregler** für Nase, Augen, Ohren, Kinn und Wangen. Es sind eigene Formschlüssel, nicht die Mimik.
- Die Grenzen sind **weit**: Hässliche Figuren sind ausdrücklich erlaubt. Verhindert werden nur kaputte Netze und Durchstöße.
- **Alter** als Regler, gekoppelt an Form und Textur. Halblinge 20 bis 90 Jahre, Menschen 18 bis 75. Haare werden vorerst nur grau; der zurückweichende Haaransatz kommt später.
- **Bartwuchs** 0 bis 100 %.
- **Zahnpflege** in gleichmäßigen Stufen 0 / 0,25 / 0,5 / 0,75 / 1.

## Farben

- Haar, Bart, Augen und Haut werden über einen **Farbkreis** gewählt, dazu ein Regler für die Helligkeit und Schnellwahl-Felder mit natürlichen Tönen.
- Die **Hautfarbe ist je Volk eingegrenzt**. Der Schalter „Alle Farben erlauben“ gibt das volle Spektrum frei.

## Körper

- Männlich oder weiblich, auf Basis des UBC-Körpers (gekauft, bearbeitet).
- Ein **Dreieck** mit dünn, dick und muskulös sowie ein Regler für die **Körpergröße**.
- Muskulös und dünn gibt es schon als Regler (v5). „Dick“ ist offen und wird gemeinsam mit dem Nutzer gemacht.

## Technik

- Der Kopf wird beim Laden **einmal auf der CPU fertig gerechnet**.
- Im Spielstand und im Netz stehen **nur Ganzzahl-Parameter**, deterministisch für den Mehrspieler; Zufall nur aus der gemeinsamen `Zufallsquelle`.
- Die Texturschichten werden einmal verrechnet.
- Budget: Kopf Low laut Stand vom 28.11. FaceBuilder Low mit 1497 Punkten und 2970 Dreiecken (Auftrag nannte etwa 5.500, siehe Offen); Körper etwa 8.800 (Mann) bzw. 9.150 (Frau) Dreiecke ohne Kopf, Hände original; dazu LOD-Stufen für Weit und Fern.
- Alle Köpfe haben dieselbe Topologie, damit die Regler als Formschlüssel auf jedem Kopf gleich wirken.

## Herkunft der Köpfe

- FaceBuilder Low, vom Nutzer bearbeitet.
- Textur aus Tripo nach dem Ablauf: Artwork, Gemini-Rundumansicht, Tripo, dann unser Rezept v3.

## Vorschlag, offen

Nicht vom Nutzer bestätigt:

- „Bart wie Haar“ als Schalter.
- Grau legt sich über die gewählte Haarfarbe.
- Die KI würfelt nur natürliche Töne.
- Verschiedenfarbige Augen.

## Offene Punkte

- Dick-Körper (gemeinsam mit dem Nutzer).
- Kopf-Dreiecke: 2970 (Stand 28.11.) gegen etwa 5.500 im Auftrag; klären.
- Zahnpflege: Mittelstufe 0,5 gegen „neu etwa 0,45“ in den Notizen; klären.
- Halblinge: Lippenrot nur +10 % Textur.
- Wimpern-Variante im Blinzeln.
- Hauer-Kollision im Godot-Shader.
- Falten dynamisch: Lizenz von RoboPoets ungeklärt.
- Bart-Budget (Dreiecke).
- Körper: Vergleichsbild MPFB gegen UBC-Quelle steht aus.
- Steam-Angabe zu KI-Inhalten bei Veröffentlichung.
