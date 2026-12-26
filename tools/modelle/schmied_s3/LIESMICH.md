# Goldschmiede, Spielmodell der Stufe 3

Stand 22.12.2026: Baufolge 01 bis 05 aus `Austausch/n4/schmied_s3/PLAN.md` (Maße, Dach, zweiter Zug, Esse 2, Feinbank, drei Kaufgruppen, Export), dazu Spieleinbau und Protokoll (06, 07). Die Prüfung im laufenden Spiel (08 ff.) fehlt noch. Spieldatei: `game/assets/modelle/gebaeude/neubau/schmied_s3.glb`.

Die Skripte benutzen `../schmied_s2/` und `../schmied_s1/` unverändert mit.

| Datei | Inhalt |
|---|---|
| `masse_s3.py` | Maße von Gaube und Zug, geplante Belegung mit Wegen, Torflügeln und acht Stapeln. Schreibt `masse_s3.json`, zwei Grundrisse und einen Schnitt. |
| `dach_s3.py` | Öffnungen in Haupt- und Flügeldach, zweite Gaube, `Schlot2` mit Steinkragen, Wechsel. Neue Teile kommen zuletzt, damit Teilenummern und Holzmaserung der übrigen Teile gleich bleiben. |
| `innen_s3.py` | Esse 2 mit Rauchfang, Feinbank mit Hocker, Tretrad, Ladentheke, Lehrlingsstube. |
| `zier_s3.py` | Geschnitztes Holz (Entwurf B): Gauben mit Stirnbrettern und Raute, Schwelle unter der Ladeluke, flache Fernfassungen (Sculta); legt die geschnitzten Nahflächen nur als „formen“ ab und schreibt die Farbregeln (`zier.json`). |
| `zier_netz.py` | Die Nahflächen (Band unter den Fenstern, Kerben in Streben, Ortgang und Eckständern) und das flache Fernband, reines numpy. Nicht in Sculta: dort 106 bis 165 Dreiecke je Motiv, nah 34.279 statt höchstens 30.000. |
| `zier_farbe.py` | Blender-Schritt zur Zier: hängt die Netze an, schreibt `COLOR_0` nur an `Schmied_Honig` (bisheriges Holz = 1/Faktor, Schnitzwerk bis 1,0) und entfernt sie anderswo. Faktor `ZIER_F` (Vorgabe 3,5) muss zu `Schmiedmodell.HolzFaktor` passen. |
| `bau_s3.py` | Rohbau über `bau_s2.py:bauen`, tauscht nur die Dachaufrufe; ruft danach `zier_s3.zier()` und schreibt `zier.json`. |
| `material_s3.py` | Schreibt `schmied_s3.glb`. Liest `material_s2.py` und ersetzt geprüfte Textstellen (Name `Stufe3`, `Schlot2`, `Anker_Schornstein2`, UV der linken Gaube, Platz 4, `Licht_2`, `Blick_Werk_L3`, `Blick_Lager_L2`, Eckenfarbe über `zier_farbe.py`). |
| `pruefen_s3.py` | Strahlen, offene Kanten, Doppelflächen, Durchdringungen, Dreiecke, Freiflächen, Arbeitsplätze, Blickpunkte, Zier und Eckenfarbe. |
| `sicht_s3.py` | CPU-Sichten S2 und S3 mit gleicher Kamera (`zoom50`, `zoom25`, `seiten`, `schraege`, `detail`, `innen`), dazu Räume (`platz4`, `rad`, `theke`, `stube`, `grundriss`). |

## Nachbau

Idle, ohne Fenster, je Lauf neue Zielordner auf D:

1. `python -I -B masse_s3.py <Planordner>`
2. `python -I -B bau_s3.py <Rohordner>`
3. `blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P <abs>/material_s3.py -- <Rohordner> <Exportordner>`
4. `python -I -B pruefen_s3.py <Rohordner> <s3.glb> <s2.glb> <neue Datei.json>`
5. `blender.exe -b ... -P <abs>/sicht_s3.py -- <s2.glb> <s3.glb> <boden.glb> <schild.png> <Bildordner> <Teil>`

## Großes Tor

`Haustuer` ist unverändert aus Stufe 1 und 2: Blatt aus `Schmied_Torholz` 2,22 × 2,725 m, Mauer aus `Schmied_Sand` und `Moertel`, 1.120 Nageldreiecke im Sammelteil `Nahdetails`. Damit passt das beschlagene Bogentor mit Streckung 1,000 × 1,006 (`Eichentuer.TorSkala`, erlaubt 0,94 bis 1,08).

## Schieferdach

`moselschiefer.py` liefert Kachel, Stoff `Schiefer`, UV je Dachreihe und das Weglassen verdeckter Flächen; `dach_s3.py` ersetzt die Tonteile der Stufe 2 (Teilenummern bleiben, Gruppe `_weg` wird am Ende gestrichen). Grundton der Platten #4B5E76, ein mattes Blau (Nutzer SM-4).
