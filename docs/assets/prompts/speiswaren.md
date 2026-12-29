# speiswaren

Sieben Waren des Wirts unter `game/assets/modelle/requisiten/speiswaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (SP-1 und SP-2). Vorhandenes zuerst geprüft: das große Fass, die Tonschale, der Lederbecher und die Phiole aus den Innenräumen passen in Größe und Form nicht, darum neu.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/speiswaren/speisform.py`: Formen nach Maß aus Sculta 0.4.7, Umrisse am Vorlagebild gemessen. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/speiswaren/speisstreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=speis` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Festbier

```
$imagegen ONE small beer cask lying on its side on a low wooden cradle, front head towards the viewer. Cask 45 cm long and 38 cm thick, oak staves, held by several split willow withy hoops at both ends (wood, no iron); in the lower part of the front head a turned WOODEN tap with a wooden plug, no metal. A thin garland of hop vine with leaves and pale green hop cones lies over the top of the cask. No writing burnt into the wood.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Dünnbier

```
$imagegen ONE small drinking jug coopered from wooden staves, with thin beer. Height 18 cm, slightly wider at the bottom, eleven oak staves held by TWO pairs of split willow withy hoops (wood, no iron, no metal at all); one longer stave forms the simple wooden handle at the right. Filled with pale beer with low white foam, one drop running down.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Starkbier

```
$imagegen ONE medieval stoneware jug with strong dark beer. Height 23 cm, bulbous body, narrower cylindrical neck with fine throwing ridges, pinched wavy foot ring, one strap handle at the right; grey-beige unglazed stoneware with a patchy brown fire flush. Dark brown beer with thick cream-coloured foam at the mouth. No blue paint, no label, no lid.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Weingeist

```
$imagegen ONE small hand-blown forest-glass bottle with spirit of wine, seen slightly from above. Height 17 cm, broad cylindrical body with rounded shoulders, short neck with a thick folded lip. Almost colourless glass with a faint green tint, a few small bubbles, uneven thickness; the liquid inside is clear like water and fills it to the shoulder. Closed with a plug of rolled linen, covered by a small scrap of parchment tied with thin cord and sealed with a little red wax. No label, no cork.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Kräuterlikör

```
$imagegen ONE hand-blown forest-glass bottle with herbal liqueur and next to it ONE tiny green glass cup. Bottle 23 cm high, pear-shaped body, long narrow neck, thick lip, dark green glass with a few bubbles, closed with a plug of rolled linen and green wax; a single small sprig of dried herbs tied to the neck with thin cord. The cup is 5 cm high, straight low beaker of pale green glass with a few drawn glass drops on its wall, no stem, filled with green liqueur. No label, no cork.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Körnermahlzeit

```
$imagegen ONE turned wooden bowl with a simple meal of barley and rye porridge, seen slightly from above. Bowl 18 cm wide and 8 cm high, thick walls with fine turning rings, small foot; thick grain porridge with clearly visible whole grains, golden beige; a short carved wooden spoon stands in it. No fruit, no herbs, no steam.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Schädelbrand

```
$imagegen ONE squat pot-bellied jug of nearly black smoked earthenware with a strong spirit. Height 21 cm, round belly 17 cm wide with shallow vertical flutes and a finely burnished pattern, short narrow neck with a thin iron band, one strap handle at the right. The stopper is a wooden plug with a small carved bone skull, only 4 cm high, simple and a little crooked. No label, no liquid outside.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```
