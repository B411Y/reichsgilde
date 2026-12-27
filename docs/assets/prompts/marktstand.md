# marktstand

Leichter Schmiedestand unter `game/assets/modelle/requisiten/marktstand/schmied.glb`, gebaut am 27.12.2026 von Claude. Vorlagebild und Farbplan vom Nutzer freigegeben (LS-1, LS-2).

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene graue Maßgerüste, eigene Bilder der Waren und eine eigene frühere Fassung.
2. Materialblatt mit Codex aus dem freigegebenen Vorlagebild: Stange, Brett, Leinen, Seil, Hirnholz.
3. `tools/modelle/marktstand/bauteile.py`: Formen nach Maß aus Sculta 0.4.7.
4. `bau.py` (Blender 5.2): Farbbild aus dem Materialblatt, mittlere Farben aus der Standvorlage, Streifen und Verschattung als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Bilder selbst liegen nicht im Repository.

## Prompts

### Standvorlage, Runde 1

```text
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall of a blacksmith, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly. Attachment 2 shows the nine goods for sale (dagger with scabbard, ceremonial sword, hammer, tongs, spoon auger with cross handle, small box with silver rings, silver chain, gold chain, flat wrought-iron door fitting): paint these same objects, small and in true scale. Attachment 3 is ONLY the reference for brushwork and softness, do NOT paint its timber stall. Attachment 4 is a miniature of about 1400, only for the feeling of light linen stretched over thin poles.
CONSTRUCTION: five thin round wooden poles, peeled young trunks only 7 cm thick, slightly crooked, with knots, standing directly on the ground: three in front (left corner, one between table and entrance, right corner), two behind. Thin round cross poles are LASHED to them with hemp rope, every crossing shows clear rope windings. A single sloping linen cloth, higher in front, lower behind, tied to the poles with short cords, sagging softly between them; at the front edge the cloth hangs down a hand's width as a plain, slightly uneven strip. The cloth has BROAD stripes running from front to back, muted faded madder red and undyed off-white linen, sun-bleached, a few sewn-on patches, visible hand stitching, some dust; not a bright clean red.
TABLE: three loose rough boards lying on two simple wooden trestles with splayed round legs, open below. Behind the table on the ground one low plank step bench. The right bay between the inner front pole and the right corner pole is completely open down to the ground: there the seller walks in and out.
A thin round pole is tied with rope just below the front edge, above the table. On it hang from simple loops of cord: two tongs, one hammer, one spoon auger on the left side, one silver chain and one gold chain at the right end. Nothing hangs in front of the seller's face.
On the table lie from left to right, with space between them: two flat iron door fittings, one hammer, the ceremonial sword, the straight cross-hilted dagger beside its leather scabbard, the small open box with silver rings, one gold chain on a small piece of dark cloth.
SELLER: one friendly sturdy man about forty, short brown beard, 1.80 m tall, standing BEHIND the table under the cloth, exactly where the grey figure stands, his head clearly below the cloth. Plain wool tunic in faded blue-grey, simple linen coif, leather apron, belt. Relaxed pose: his left forearm and hand rest flat on the table boards, the other hand rests at his belt. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not merging with goods or table. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Standvorlage, Runde 2 (Vorderansicht, freigegeben)

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep the stall, the man, his face and clothes, camera, framing, background, painting style, all poles, ropes, cloth, table and every object not mentioned exactly as they are. No writing, no dark contour lines. Change only:
1. The gilded ceremonial sword on the table is far too small. It is 102 cm long, more than a third of the length of the table: paint it nearly three times as long as the hammer lying beside it, lying LENGTHWISE along the middle of the table, parallel to its long edge, hilt to the left, point to the right, completely on the boards, one-handed grip, slender blade. It looks like the sword in attachment 2 (top row, middle).
2. Move the two door fittings and the hammer to the left end of the table so that nothing overlaps the sword. The dagger and its scabbard lie in front of the sword blade, near the front edge, parallel to it. The scabbard has its small ring and iron band at the wide MOUTH end and a plain small iron cap at the narrow tip, as in attachment 2 (top row, left).
3. The hanging pole is nearer to the viewer than the man: it passes in one unbroken line IN FRONT of the very top of his linen cap; his face stays completely free.
4. His hand resting on the table: a natural relaxed left hand, palm down, back of the hand visible, exactly four clearly separate fingers and one thumb, the thumb on the side towards the box. The other hand at the belt: exactly four fingers visible, thumb hooked behind the belt.
```

### Rückansicht, Runde 1

```text
$imagegen Create exactly one image, landscape 1536x1024: the SAME light medieval market stall of a blacksmith with the same seller as in the painting (attachment 1), now seen obliquely from BEHIND and from its open entrance side. Attachment 2 is a measured grey-box render from exactly this camera: keep its construction, proportions, camera angle and framing exactly. Take cloth, colours, patches, wood, rope, clothes and painting style from attachment 1, so both pictures clearly show one and the same stall.
What is to be seen: the single sloping cloth with broad faded madder-red and off-white stripes running from front to back, LOW edge towards the viewer, high edge at the front; it sags softly and is tied with cords to thin crooked round poles 7 cm thick with rope lashings; two poles at the low rear side, three at the high front side; the back of the stall is open, no wall. Under the cloth the table of three loose boards on two trestles, seen from behind; behind it on the ground the low plank step bench; the thin pole with the hanging goods along the front, beyond the table: two tongs, a hammer, a spoon auger, a silver chain and a gold chain, small.
On the table, seen from behind and in the same order mirrored by the viewpoint: at the end near the entrance the gold chain on its dark cloth and the small open box with rings, then the long ceremonial sword lying lengthwise with the dagger and its scabbard, at the far end a hammer and two flat iron door fittings.
SELLER: the same man, seen from behind and slightly from the side, standing between table and viewer exactly where the grey figure stands, on the ground, not on the bench; linen coif, faded blue-grey tunic, crossed leather apron straps on his back, belt, brown ankle boots; his head stays under the cloth and is partly hidden by its low edge. Both arms hang relaxed, one hand rests on the table edge. Hands exactly right: four fingers and one thumb, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Rückansicht, Runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep the stall, all poles, ropes, table, bench, the man, his clothes and pose, camera, framing, background and painting style exactly as they are. No writing, no dark contour lines. Change only:
1. The cloth has exactly ELEVEN stripes of equal width, running from the high front edge to the low rear edge, beginning AND ending with red: red, white, red, white, red, white, red, white, red, white, red. Same faded madder red and off-white linen, same softly sagging cloth and patches. Attachment 2 shows the correct stripe count and position.
2. At the far right end of the table lie exactly TWO flat wrought-iron door fittings, each one long narrow strap about 32 cm long with small leaf-shaped ends, like in attachment 3 (bottom right), next to the hammer. No clover-shaped pieces.
3. Dagger and scabbard are two separate objects lying side by side with a gap between them, in front of the sword: the bare dagger with round iron pommel, leather grip, straight iron cross guard and bare steel blade, and next to it the closed brown leather scabbard with iron mouth band and small ring, no blade sticking out of it. See attachment 3 (top left).
4. The hand hanging at his right side: relaxed, exactly four fingers and one thumb, natural size.
```

### Ausverkauft

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, poles, ropes, striped cloth with the same patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The man is gone; behind the table one simply sees the background and the rear poles.
2. ALL goods are gone, from the table and from the hanging pole; the hanging pole stays, with only a few empty cord loops on it.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope so that the wind cannot lift it. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth hangs behind the front corner pole correctly and does not pass through it.
No people, no writing, no dark contour lines, same painterly style.
```

### Materialblatt

```text
$imagegen Create exactly one image, landscape 1536x1024: a flat MATERIAL SHEET for texturing a 3D model of the market stall in attachment 1. Same materials, same colours, same painterly brushwork as in that painting, but seen from very close and exactly straight on, flat, without perspective.
The sheet consists of exactly FIVE horizontal bands, each running over the FULL width from the left image edge to the right image edge, stacked without gaps, with perfectly straight horizontal borders:
Band 1 (y 0 to 190): surface of a peeled thin round spruce pole, light honey-brown wood, unrolled flat: long fine grain running strictly horizontally, a few small dark knots, small adze marks, slight cracks. 
Band 2 (y 190 to 470): surface of one wide old oak table plank, grey-brown, grain strictly horizontal, light wear, a few scratches and two small knots. One single plank, no joints.
Band 3 (y 470 to 850): coarse undyed off-white linen canvas, slightly yellowed, lying flat: visible coarse weave, soft painted mottling, a few faint wrinkles and slightly faded areas; no stripes, no seams, no patches, no holes.
Band 4 (y 850 to 930): hemp rope surface: twisted strands seen very close, straight rope running horizontally and filling the whole band height, diagonal strands regular and equally spaced.
Band 5 (y 930 to 1024): the sawn end grain of wooden poles: a plain row of light brown wood end grain with fine curved growth rings filling the whole band.
Every band evenly lit, no light from one side, no cast shadows, no dark vignettes, no highlights, no border lines, no gaps, no background, no objects, no writing, no people.
Style: painterly realism, hand-painted game texture (mood of Arcane and Dishonored), visible soft opaque brush planes, warm muted colours, crevices a little darker, edges a little lighter; no photo, no woodcut, no pixel art.
```
