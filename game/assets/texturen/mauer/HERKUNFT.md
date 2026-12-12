# Herkunft der Texturen der Kölner Stadtmauer

`mauer_koeln_ebenen_{albedo,normal,orm}.png` (je 2048 × 2048; Albedo sRGB, Normale OpenGL, ORM = R Verdeckung, G Rauheit, B Metall) rechnet `tools/modelle/mauer_koeln_trim.py` ganz selbst aus festen Startwerten: Quaderverband, Fugen, Kanten, Licht und Verwitterung mit numpy, danach der anisotrope Kuwahara des Blender-Compositors (malerischer Realismus wie die Häuser, `tools/modelle/malerisch/`). **Keine Fremdtextur, keine Bild-KI.** Die Bänder stehen im Skript (`MAUER_BAENDER`).

`mauer_koeln_ao_atlas.png` (2048 × 2048) ist die gebackene Verdeckung der acht Teile des Kölner Mauerbaukastens auf UV2 (Cycles) aus `tools/modelle/mauer_koeln_uv.py`.

Lizenz: Alle Rechte vorbehalten (siehe `LICENSE-INHALTE.md`).
