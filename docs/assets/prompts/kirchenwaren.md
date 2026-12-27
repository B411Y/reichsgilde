# kirchenwaren

Sieben Waren des Kirchenbedarfs unter `game/assets/modelle/requisiten/kirchenwaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (KB-1 und KB-2). Vorhandenes zuerst geprüft: Botenrolle, Schriftrolle und Kerzenleuchter passen in Form, Größe oder Aufbau nicht, darum neu.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/kirchenwaren/kirchenform.py`: Formen nach Maß aus Sculta 0.4.7, Umrisse am Vorlagebild gemessen. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/kirchenwaren/kirchenstreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=kirchen` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Papier

```
$imagegen ONE stack of handmade rag paper, about 100 sheets, 30 by 22 cm and 10 cm high, tied crosswise with one thin hemp string. Sheets warm off-white, slightly uneven deckle edges, one corner a little curled. Completely blank.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Kerze

```
$imagegen SEVEN hand-dipped beeswax candles, each 26 cm long and 2.6 cm thick, honey-yellow, slightly tapered, short flax wicks: four stand upright on the short iron pins of a simple oak board, three lie in front of it tied with a strip of linen. None is lit, no flame, no dripping.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Lehrschrift

```
$imagegen ONE rolled parchment scroll, 23 cm long and 5.5 cm thick, cream-coloured, closed, tied in the middle with a narrow leather lace and a bow. A second scroll of the same size lies behind it. Only blank outer sides are visible.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Hetzschrift

```
$imagegen THREE cheap single paper leaves, 16 by 12 cm, lying loosely fanned on each other, rough, a bit crumpled, a corner torn, each folded once and opened again; the upper one shows many close rows of tiny hasty brown-black quill pen scribbles, fine wavy unreadable lines that are clearly NOT letters, and at the top left one small crude medieval pen sketch of a sly fox walking upright, thin uneven quill lines like a doodle in a manuscript margin around 1400. No comic style, no motion lines, no speech bubble, no human face, no nail, no board.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Psalter

```
$imagegen ONE closed thick book, 20 by 14 cm and 5.5 cm thick, lying flat, slightly turned: reddish-brown leather over wooden boards, three raised bands on the spine, simple blind-tooled lines, small round brass bosses at the corners, two leather straps with brass clasps, cream parchment edges. No symbol on the cover.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Stundenbuch

```
$imagegen ONE small precious closed book, 16 by 10 cm and 5 cm thick, lying flat, slightly turned: deep blue velvet over wooden boards, delicate pierced gilt corner fittings with leaf ornament, one gilt clasp, gilded page edges, a narrow red silk ribbon marker. No symbol on the cover.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Reliquiar

```
$imagegen ONE small precious house-shaped shrine casket, 24 cm long, 13 cm deep and 24 cm high, gilded copper over an oak core: a steep gable roof with a small pierced leaf crest on the ridge, walls with pointed-arch tracery and slender colonnettes, a few smooth round cabochon stones in dark red and blue, four short feet, a small hinged front with a tiny lock. Ornament only of leaves and arches: NO cross, NO figures, NO faces, no bones.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```
