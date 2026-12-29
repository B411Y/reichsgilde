# Herkunft: Natur-Kit

`natur_kit_boden.glb`, `natur_kit_steine.glb` und `natur_kit_baeume.glb` sind ausgewählte, bearbeitete Teile des Pakets
**Stylized Nature MegaKit [Standard]** von **Quaternius** (https://quaternius.com, geladen über den Godot Asset Store).

- Lizenz: **CC0 1.0 Universal** (Public Domain Dedication), wörtlich in der `License_Standard.txt` des Pakets: „Models by @Quaternius“.
- Bearbeitung durch `tools/modelle/kit_import.py`: Auswahl, Vereinfachung der Netze, Maßstab, Texturen verkleinert (WebP),
  Blattkarten als graue Masken mit unseren Laubfarben (Jahreszeit), kahle Winterfassung der Laubbäume.
- Die Pakete selbst liegen nicht im Repository.

`natur_felsen.glb` (Felsstücke F1) und `natur_felswand.glb` (Felswand-Satz R4) entstehen aus eigenen Skripten (`tools/modelle/natur_felsen.py`,
`natur_felswand.py`) und stehen unter **„Alle Rechte vorbehalten“** (© B411Y; Entscheidung des Nutzers vom 02.11.2026, siehe `LICENSE-INHALTE.md`);
ihre Strukturkarten unter `game/assets/texturen/felsen/` und `felswand/` ebenso. Die Fassung des Felswand-Satzes mit geschlossenen
Rückseiten (Felsen R7, 09.11.2026) und die in Blender gebackene Körnung `game/assets/texturen/fels/fels_struktur.png`
(`tools/oberflaeche/felstexturen_blender.py`) stehen ebenfalls unter „Alle Rechte vorbehalten“; keine Fremdquelle, keine KI.

Die übrigen Dateien in diesem Ordner entstehen aus eigenen Skripten (CC BY 4.0, siehe `LICENSE-INHALTE.md`).

Herkunft je Datei aller Assets (auch dieser): `docs/assets/protokoll.csv`.

`natur_original_baeume.glb` enthält die **Originalmodelle** desselben Pakets (CommonTree_1–5, Pine_1–5, Bush_Common, Bush_Common_Flowers; Lizenz **CC0 1.0**,
„Models by @Quaternius“) ohne Vereinfachung, Rinde mit Normalenkarte, Blattkarten in Originalfarben (Texturen WebP, Rinde 1024, Blätter 512).
Bearbeitung durch `tools/modelle/baeume_original.py`: Maßstab, Fuß im Nullpunkt, je Baum eine Fernfassung (Rinde vereinfacht, vom Laub ein Teil der
Blattkarten, dafür größer) und eine kahle Winterfassung der Laubbäume (nur die Rinde). Die Jahreszeiten färbt der Shader (`baum_wind.gdshader`).

Die Normalkarten der Rinde beider Baumdateien liegen seit 29.12.2026 als `*_Normal.webp` daneben (byte-gleich ausgelagert, CC0 wie das Paket); Godot kehrt beim Import ihren
Grünkanal um (`tools/modelle/relief/normalkarten_auslagern.py`).
