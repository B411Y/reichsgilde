# Schmiede, Spielmodell der Stufe 2

Stand 22.12.2026, Pakete 01–08 nach `Austausch/n4/schmied_s2/PLAN_2.md` (Wahl A: Quergiebel des Ostflügels und Gaube), dazu die Korrekturen aus der Prüfung (Bericht 2). Noch nicht ins Spiel eingebaut (Paket 09 folgt nach Sichtung).

Die Skripte bauen auf Stufe 1 auf (`../schmied_s1/einbau/` und `../schmied_s1/nachtrag5_1/`): `bauteile.py` (Sculta-Zeilen), `bau_8.py:esse`, `portal.py` (Straßentor, flacher Segmentbogen) und `netz_5.py` (GLB-Leser, UVs) werden unverändert mitbenutzt.

| Datei | Inhalt |
|---|---|
| `masse.py` | Maßplan in Sculta-Koordinaten (Spiel = x−2,55 / z+0,30 / 1,45−y), Ostflügel, Übergang, Nebentor, Schleifplatz, Vorhaltung der Stufe-3-Esse, Halt. Schreibt `masse.json` und `grundriss.svg`. |
| `halle.py` | Halle wie Stufe 1, Ostwand im EG nur mit offenem Durchgang; Ostflügel aus Bruchstein mit Eckquadern, Nebentor (rechter Flügel offen), Ostfenster, Giebeldreiecken und Pfetten. |
| `dach.py` | Hauptdach wie Stufe 1 mit Gaube über dem rechten Fassadenfeld; Satteldach des Flügels (31°), First entlang der Tiefe. Nah Pfannen und Firstziegel, fern `FernDach`. |
| `feuer.py` | Hauptesse aus Stufe 1, genau eine Esse und ein Schlot. |
| `hof.py`, `fassade.py` | Hofzaun ohne Remise; Nasenschild, Aufzug und Fahne aus Stufe 1. |
| `innen.py` | Schleifbock (Platz 3), Amboss, Werkbank mit Gussformen, Werkzeugwand, Lesepult, Regal und Kisten im Lager, Grundausstattung, sieben `Einrichtung_*`, Gerüst und Leerstand. |
| `bau_s2.py` | Bündelt alles, ruft Sculta 0.4.7 je 100 Körper auf. |
| `material_s2.py` | Blender: Materialien, UVs, Knoten, Anker, Export `schmied_s2.glb`. |
| `pruefen_s2.py` | Dreiecke, Zeichenaufrufe, Materialien nah/fern/innen, Grenzen, Halt. |
| `sicht_s2.py` | CPU-Sichten (Cycles) für Vergleich S1/S2, Zoom 50, Nahbilder, Innenräume, Grundriss, Schnitte, Details, Gerüst und Leerstand (`zustaende`), Kaufzustände einzeln vorher/nachher (`kauf`). |

## Nachbau

Aus dem Worktree, Idle und ohne Fenster, je Lauf neue Zielordner auf D:

1. `python -I -B tools/modelle/schmied_s2/masse.py <Planordner>`
2. `python -I -B tools/modelle/schmied_s2/bau_s2.py <Rohordner>`
3. `blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P <abs>/material_s2.py -- <Rohordner> <Exportordner>`
4. `python -I -B tools/modelle/schmied_s2/pruefen_s2.py <Exportordner>/schmied_s2.glb [<schmied_s1_flach.glb>]`
5. `blender.exe -b ... -P <abs>/sicht_s2.py -- <s1.glb> <s2.glb> <boden.glb> <schild.png> <Bildordner> vergleich|fern|nah|innen|grundriss|schnitt|detail|zustaende|kauf`

## Knoten

Wie Stufe 1, dazu: `Stufe2` (Flügel und Hof, `zustand`), `Schleifbock`, `Grundausstattung`, `Bedienung_Produktion_Amboss`, `Bedienung_Produktion_Werkbank` (mit Gussformen), `Bedienung_Einrichten_Werkzeugwand`, `Bedienung_Personal_Buch`, `Bedienung_Lager_Regal`, `Bedienung_Lager_Kisten`, `Einrichtung_Werkzeug1/Werkzeug2/Blasebalg/Regale/Loeschfass/Eisentuer/Schuerzen` (Extra `einrichtung`), `Geruest` und `Leerstand` als Netze (`zustand`, `sichtbar=false`). `Bedienung_Karren_Hoftor` ist jetzt das Nebentor im Straßengiebel. Anker zusätzlich `Arbeit_3_Schleifen` und `Werkstueck_3` (`stufe=2`), `Licht_4` am Flügelostfenster, `Blick_Werk_L2` blickt durch den Durchgang auf den Schleifbock. Die Fläche der späteren zweiten Esse bleibt leer (kein Platzhalter, kein Anker, keine Dachöffnung).

Die Dachflächen des Flügels und der Gaube bekommen ihre Ton-UVs so, dass jede Pfannenreihe dieselbe Lage der Textur trifft wie eine Reihe des Hauptdachs (`material_s2.py:wie_hauptdach`). Die Pfannenreihen der Gaube (`dach.py:gaube_pfannen`, nur nah) werden zuletzt gebaut, damit die Teilenummern und damit die Holzmaserung der übrigen Teile gleich bleiben.

## Ausblendregel für den Einbau (Paket 09)

In der Stadt (nah und fern) aus: `Bedienung_Produktion_Amboss`, `Bedienung_Produktion_Werkbank`, `Bedienung_Einrichten_Werkzeugwand`, `Bedienung_Personal_Buch`, `Bedienung_Lager_Regal`, `Bedienung_Lager_Kisten`, `Grundausstattung` und alle sieben `Einrichtung_*`. `Schleifbock` nur nah, fern aus. `Geruest` und `Leerstand` nur nach Zustand (`sichtbar=false`). `Bedienung_Karren_Hoftor` ist der Nebentorflügel (Außengeometrie) und bleibt immer sichtbar. `FernDach` nur fern, die Nahteile wie Stufe 1 nur nah.
