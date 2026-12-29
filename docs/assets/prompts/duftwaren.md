# duftwaren

Sieben Waren des Duftstands unter `game/assets/modelle/requisiten/duftwaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (DW-1). Vorhandenes zuerst geprüft: Flaschen, Phiolen und Tiegel der Innenräume und der Dolch der Schmiedewaren passen in Form und Aussehen nicht, darum neu.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/duftwaren/duftform.py`: Formen nach Maß aus Sculta 0.4.7, Umrisse am Vorlagebild gemessen. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/duftwaren/duftstreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=duft` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Politur

```
$imagegen ONE low round turned wooden tub, 15 cm wide and 7 cm high, filled with soft honey-coloured beeswax polish with a few finger strokes in the surface, and a folded undyed linen rag hanging over the rim.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Fechterduft

```
$imagegen ONE tiny perfume flask, 13 cm high and 6 cm wide: ruby red mould-blown glass with soft vertical ribs, slender shape, short neck closed with a wooden plug, soft brown leather and a tight waxed thread, a small loop of leather thong round the neck for hanging on a belt. Beside it nothing.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Blume der Zwietracht

```
$imagegen ONE strange noble cut flower in a small grey-beige stoneware vase 12 cm high, together 37 cm high: one single blossom 9 cm wide with five broad curled deep crimson petals, dark veins, green-gold centre, on a slender slightly twisted stem with a few small thorns and two narrow leaves. A little sinister, but natural.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Moschusduft

```
$imagegen ONE tiny perfume flask, 11 cm high and 7 cm wide: pear-shaped blown amber-brown glass, slightly uneven, held by four slender chased silver straps on a small silver foot ring, closed by a silver-mounted stopper with a simple round knob on a fine short chain. Beside it nothing.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Heiligenduft

```
$imagegen ONE tiny precious perfume flask, 15 cm high and 9 cm wide: round milky white glass with soft raised pointed leaf shapes, gilded silver neck ring and a small gilded stopper shaped like a closed lily bud. NO cross, no figure, no saint. Beside it nothing.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Giftdolch

```
$imagegen ONE ornamental collector's dagger as merchandise, 36 cm long, lying horizontally, completely sheathed: scabbard of reddish-brown leather with a small blackened iron chape and a narrow moss-green silk ribbon wound below the mouth, grip wrapped in moss-green leather cord, small S-shaped guard and a small round pommel of dark iron with an engraved leaf. The blade is not visible.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Schattendolch

```
$imagegen ONE ornamental collector's dagger as merchandise, 36 cm long, lying horizontally, completely sheathed: slim scabbard of black leather with fine blind-tooled lines and a dull blued-steel chape, grip of dark bog oak with fine twisted wire, short straight guard and a faceted pommel of dark blued steel. The blade is not visible. No smoke, no glow, no magic.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```
