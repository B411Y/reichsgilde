# arzneiwaren

Sieben Waren des Alchimisten unter `game/assets/modelle/requisiten/arzneiwaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (AZ-1 bis AZ-6). Vorhandenes zuerst geprüft: keine der vorhandenen Flaschen, Phiolen, Tiegel und Näpfe aus den Innenräumen passt in Form und Größe, darum neu.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/arzneiwaren/arzneiform.py`: Formen nach Maß aus Sculta 0.4.7, Umrisse am Vorlagebild gemessen. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/arzneiwaren/arzneistreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=arznei` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Farbe

```
$imagegen A small pot of paint for sale: a round-bellied hand-thrown earthenware pot, 14 cm high, 15 cm wide, dull red-brown unglazed clay with fine throwing rings, short everted rim. It is OPEN and filled almost to the rim with thick smooth paint paste of a muted, slightly greyish plant blue (woad), a little of it dried on the rim. No brush, no spoon. Three-quarter view from above so that the blue paste is clearly seen.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Kräuterschnaps

```
$imagegen A bottle of herb spirit: a hand-thrown grey-beige stoneware bottle from the Rhineland, 24 cm high, pear-shaped belly 13 cm wide with fine throwing rings, slender short neck, small wavy pinched foot ring, dull surface with a faint reddish-brown bloom. Closed with a small wooden peg covered by a piece of waxed linen tied round the neck with hemp thread; one small dried green sprig of wormwood is tucked under the thread. No handle.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Heilsalbe

```
$imagegen A small round turned wooden box of healing ointment, 9 cm wide, 7 cm high with lid, light brown maple with two fine turned grooves. The box is OPEN, filled with pale grey-green smooth ointment with a gentle finger-made swirl; its flat turned lid with a tiny button knob leans against the box. Exactly one box and its one lid, no spatula, no bandage.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Rosenwasser

```
$imagegen A small bottle of rose water: thin free-blown medieval forest glass, pale greenish, clear with a few tiny bubbles, 22 cm high; low round belly 10 cm wide with pushed-in base, long slender slightly crooked neck with a small thickened lip. Two thirds full of clear water with a very faint rosy tint. Closed with a plug of beeswax covered by a scrap of linen tied with thread; one single small dried pink rosebud hangs from the thread. No cork.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Gegengift, Runde 1

```
$imagegen A small squat bottle of antidote: thick free-blown dark green forest glass, 14 cm high, 8 cm wide, round shoulder, short neck. The neck is sealed with dark red wax over a linen scrap. From a thread round the neck hangs one small round flat silver disc, 2.5 cm, engraved with one simple coiled snake; no letters, no cross, no crossed-out sign. Dark liquid inside. No paper label, no skull.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Gegengift, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME antidote bottle with the same red wax seal over linen, same thread, same silver disc with the coiled snake, same dark green forest glass, same brushwork and plain background. Change only the bottle's shape: free-blown without any mould, low ROUND squashed bulb like an onion, clearly wider than high in the belly, slightly lopsided, no straight vertical walls, no shoulder edge, short tapering neck, base pushed in; a few bubbles and streaks in the thick glass. It must not look like a modern liquor bottle. Complete with margin all around. No cork, no writing, no paper label.
```

### Gegengift, Runde 3

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME antidote bottle with the same red wax seal over linen, same thread, same silver disc with the coiled snake, same dark green forest glass, same brushwork and plain background. Change only the shape and size: the body is a simple nearly perfect ROUND BALL of glass, as wide as it is high, slightly flattened where it stands, slightly irregular, passing in one soft curve into a short narrow neck. Overall height to width about 14 to 9. The silver disc is small, about a quarter of the body width. The whole bottle is upright in the middle with a wide margin all around. No straight walls, no cork, no writing.
```

### Theriak

```
$imagegen A precious apothecary jar of theriac: imported tin-glazed earthenware, cylindrical with a gently drawn-in waist, 24 cm high, 11 cm wide, short neck and narrow foot; off-white glaze, hand-painted in cobalt blue with a few plain horizontal bands and one broad zone of simple leaf tendrils, painted freely and a little unevenly, a few glaze pinholes. The mouth is covered with a piece of parchment tied down with a red twisted cord. No writing, no lid, no gold.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```

### Zinnober

```
$imagegen A small shallow turned wooden bowl, 14 cm wide, 5 cm high, holding cinnabar: a low heap of fine deep warm red powder (vermilion, matt, slightly brownish red, not neon) with one rough dark red mineral lump the size of a walnut lying on top. A little red dust on the inner rim of the bowl, nothing spilled around it. No spoon, no hand.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, traces of the hand and the wheel.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no cork, no paper label, no metal cap, no printed pattern).
```
