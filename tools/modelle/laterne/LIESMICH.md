# Raumlaterne

Baut `game/assets/modelle/innen/props/laterne.glb`. Im Spiel: `Raumlaternen.cs` (Maße, Stellungen, alte Rahmen finden), `Stadtansicht.Raumlaternen.cs` (Einbau in die Räume).

## Aufruf

Das Vorlagebild `vorlage_stehend.png` liegt nicht im Repository (siehe `docs/assets/prompts/laterne.md`), `<arbeit>` ist ein Arbeitsordner außerhalb des Repositorys. Python braucht NumPy und OpenCV; die gemeinsamen Teile stammen aus `../warenkisten/kiste_gemein.py`.

```bash
python laterne.py <vorlagen>/vorlage_stehend.png <arbeit>
blender -b --factory-startup -P laterne_glb.py -- <arbeit> <arbeit>/laterne.glb
```

## Maße (Meter, Ursprung in der Mitte der Standfläche, Tür nach +Z)

Korpus 14 × 14 cm, Fuß 15,8 cm, Dach 17,6 cm, Dachspitze 23 cm, Bügel 31 cm, Ring 34,8 cm. Zwischen Dachspitze und Bügel sind 7,5 cm: Nach Abzug der Finger bleiben bei Mensch, Elb, Zwerg und Halbling mindestens 3,1 cm Luft (gemessen an den Handmaßen der Körpermodelle).

## Knoten

| Knoten | Bedeutung |
|---|---|
| `Koerper`, `Horn` | Gestell mit Dach, Schale und Kerze; vier gleiche Scheiben, Innen- und Außenseite als eigene Flächen |
| `Buegel` → `Ring`, `Griff` | Bügel dreht um die Zapfen, der Ring um seine Schelle; `Griff` ist die Mitte der Faust |
| `Haken` | nur hängend sichtbar, `Haengepunkt` ist sein oberes Ende |
| `Standflaeche`, `Flamme`, `Licht` | Boden, Fuß der Flamme am Docht, Platz für ein Licht |

Stellungen (Drehung um X, `Raumlaternen.Winkel`): hängt 0°/0° mit Haken, steht −84°/−96°, getragen 0°/−160°.
