# steinwaren

Sieben Waren des Steinmetzes unter `game/assets/modelle/requisiten/steinwaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (ST-1 bis ST-6). `innen/props/grabstein` (40 cm) und `innen/props/muehlstein` (31 cm) sind kleiner und anders geformt und werden hier nicht benutzt.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/steinwaren/steinform.py`: Formen nach Maß aus Sculta 0.4.7. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/steinwaren/steinstreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=stein` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.
4. Der Löwe hat eigene Skripte: `loewe_form.py` (feine Form, Sculta) und `loewe_bau.py` (Blender: ausdünnen, Farbe aus einer hellen Stelle seines eigenen Vorlagebilds, Meißelspuren und Locken als Reliefbild).

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Schleifziegel, Runde 1

```
$imagegen A brick-shaped hand whetstone (sharpening stone for blades), new. 24 cm long, 8 cm wide, 6 cm high. Fine-grained ochre-brown sandstone with faint darker bedding layers. The long top face is dressed flat and smooth for grinding, with no hollow; the sides and ends show fine straight chisel lines; edges softly broken. Lying flat, three-quarter view from slightly above. Only this ONE stone, no blade, no water. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Schleifziegel, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME whetstone bar, same shape, size, place, brushwork and background. Change only the colour and surface: dull matt grey-brown fine sandstone with a grainy surface and two thin darker reddish-brown bedding layers along the sides, a few small chips at the edges; no yellow, no orange, no shine. No people, no writing, no modern parts.
```

### Grabstein

```
$imagegen A small plain churchyard gravestone, new, not yet set up. Upright slab of light warm-grey granite, 90 cm high, 52 cm wide, 14 cm thick, straight sides, simple semicircular top across the whole width without shoulders. On the front ONE long slender Latin cross in very shallow relief, its lower arm clearly the longest, the three upper arm ends each shaped as a small three-lobed clover leaf, standing on a small three-step base; the cross is NOT surrounded by a ring or circle. The rest of the front is empty, finely pointed with the chisel, with one narrow chamfer along the edge. The lowest 15 cm is left rough because it will stand in the ground. No inscription. Standing free, three-quarter view from front left. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Mühlstein

```
$imagegen A new millstone for a small water mill, one stone, 90 cm diameter, 20 cm thick, of dark grey porous basalt lava from the Eifel with many tiny pores. In the centre one ROUND eye 18 cm across, and beside the eye two shallow rectangular recesses opposite each other for the iron rynd (the iron is not there). The grinding face towards the viewer has about sixteen straight shallow hand-cut furrows running slightly slanted from near the eye to the rim. The rim is roughly pointed with a chisel. The stone stands upright on its rim, leaning back slightly against two short plain round wooden props, three-quarter view. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Säule

```
$imagegen A complete small Gothic stone column for a cloister or window arcade, all its parts set together, 150 cm high overall, standing upright. Warm pale beige sandstone. From below: a flat square plinth 34 cm wide; a simple round moulded base; a slender smooth ROUND shaft 21 cm thick, very slightly irregular; a narrow ring; a bell-shaped capital with two rows of simple stylised bud and vine leaves; a square top plate 36 cm wide with chamfered edges. Nothing stands on it. Not ancient Greek or Roman: no fluting, no volutes, no acanthus. The whole column is visible from plinth to top plate, seen from front left, slightly above. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Taufbecken, Runde 1

```
$imagegen A Gothic octagonal baptismal font of light warm-grey granite, chalice shaped, 92 cm high, bowl 80 cm across. Eight-sided stepped foot, eight-sided stem, widening to an eight-sided bowl; on each visible side of the bowl one shallow blind pointed arch with a simple three-lobed tip; plain moulded rim. The bowl is carved out round inside and EMPTY and dry, no water. No lid, no figures, no inscription. Three-quarter view from slightly above so that one looks a little into the bowl. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Taufbecken, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, stone colour and plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
The font is a true regular OCTAGON in foot, stem, bowl and rim. Turn it so that one flat side of the bowl faces the viewer: then exactly THREE sides are visible, one broad side in the middle seen straight on and one foreshortened side at the left and one at the right, each with one blind pointed arch. The stem and foot show the same three sides in line below. The rim seen from above is a regular octagon with eight corners around the round empty hollow.
```

### Steinfigur, Runde 1

```
$imagegen A carved stone figure for sale: a guardian lion sitting upright, 75 cm high including its plain low rectangular base slab. Pale warm-grey granite. Medieval Rhenish stonemason's idea of a lion, about 1400, by someone who never saw one: narrow rather human face with large almond eyes, closed calm mouth, small round ears, mane in orderly rows of flat pointed curls, slim body, long tail laid between the hind legs and up over the flank, exactly four legs with big paws of four toes each, both front legs straight. Quiet, dignified, slightly naive. No shield, no crown, no coat of arms, no wings. Not a modern garden lion, not a logo. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```

### Steinfigur, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, stone colour and plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
The animal must be recognised at once as a LION, not a bear. Broad short lion muzzle with a wide nose, calm closed mouth, small round ears low at the sides and half hidden in the mane; a full thick mane framing the whole face like a wreath, also over the forehead and down the chest, made of orderly rows of S-shaped pointed locks; long tail ending in a thick tuft of hair, laid over the flank. Friendly dignified look, simple carved almond eyes. Four legs, paws with four toes. Keep pose, size and base slab. Hand-carved around 1400, still a little naive. No shield, no crown.
```

### Grabmal

```
$imagegen A Gothic stone tomb chest (tumba) for a church, new and empty of any figure, 180 cm long, 72 cm wide, 78 cm high. Warm-grey granite. Moulded base plinth; on the visible long side a row of six blind pointed arches with simple three-lobed tracery between small slim pilasters, on the visible short side two of the same arches, all fields empty; a heavy projecting cover slab with flat top and one broad chamfer; directly below the slab one thin gilded moulding running all around, matt gold leaf. No lying figure, no coat of arms, no inscription, no cross, no skull. It rests on two low squared oak beams. Three-quarter view from front left and slightly above. The stone is freshly cut and clean: no moss, no ivy, no soil, no cracks.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, fine chisel marks, real stonework.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no concrete, no polished machine-cut surfaces).
```
