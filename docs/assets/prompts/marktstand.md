# marktstand

Leichter Schmiedestand unter `game/assets/modelle/requisiten/marktstand/schmied.glb`, gebaut am 27.12.2026 von Claude. Vorlagebild und Farbplan vom Nutzer freigegeben (LS-1, LS-2).

Dazu der Holzwarenstand `holz.glb`, am selben Tag auf demselben Weg und mit demselben Materialblatt gebaut, Vorlagebild vom Nutzer freigegeben (HW-1).

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene graue Maßgerüste, eigene Bilder der Waren und eine eigene frühere Fassung.
2. Materialblatt mit Codex aus dem freigegebenen Vorlagebild: Stange, Brett, Leinen, Seil, Hirnholz.
3. `tools/modelle/marktstand/bauteile.py`: Formen nach Maß aus Sculta 0.4.7.
4. `bau.py` (Blender 5.2): Farbbild aus dem Materialblatt, mittlere Farben aus der Standvorlage (seit 27.12.2026 als eine gemeinsame Datei `game/assets/texturen/marktstand/marktstand_farbe.png`), Streifen und Verschattung als Eckfarbe, Export mit Fernstufe.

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

## Prompts zum Holzwarenstand

### Holzwaren, von vorn, runde 1

```text
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall of a carpenter and wood turner, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen, table and background, but do NOT copy its roof shape, colours or goods. Attachment 3 is a sheet with the seven goods for sale: paint exactly these objects, in true scale as in attachment 1.
CONSTRUCTION: thin round wooden poles, peeled young trunks only 7 cm thick, slightly crooked, with knots, standing directly on the ground: three in front (left corner, one between table and entrance, right corner), two behind. Thin round eaves poles, thin cross poles at both short sides, two slanted thin rafters at each short side and one thin ridge pole along the top, all LASHED with hemp rope, every crossing shows clear rope windings. GABLE roof: one linen cloth laid over the ridge pole, falling to the front eaves pole and to the rear eaves pole, tied with short cords, sagging softly between the poles; the two triangular short sides are open. The cloth has exactly ELEVEN broad stripes running from the front edge up over the ridge and down behind: muted leaf green (dyed with weld and woad, faded) and undyed off-white linen, green at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust; not a bright clean green.
TABLE: three loose rough boards on two simple trestles with splayed round legs. Behind the table on the ground one low plank step bench. The right bay between the inner front pole and the right corner pole is completely open down to the ground: there the seller walks in and out.
GOODS, only these and exactly this many: on the ground at the left, beside the table, ONE painted green and red cupboard, 1.62 m high, standing upright, doors closed. On the ground under the table ONE plain oak chest with iron straps and next to it ONE three-legged stool. On the table from left to right: ONE small dark precious chest with gilded mounts; THREE tied bundles of oak pegs; FOUR walking sticks with short cross grips lying parallel; at the right rear end of the table ONE three-legged stool standing upright. A thin round pole is tied with rope just below the front edge of the roof, and on it hang from loops of cord TWO light wooden crossbows, stirrup up, string not drawn, one left of the seller above the small chest and one at the right end. Nothing hangs in front of the seller's face or chest.
SELLER: one friendly slim man about fifty, grey-blond short beard, 1.80 m tall, standing BEHIND the table exactly where the grey figure stands, his head clearly below the cloth. A different man than in attachment 2. Plain wool tunic in warm ochre brown, sleeves rolled up, simple soft felt cap, undyed linen apron, belt; no weapon, no tool. Relaxed pose: his left hand rests flat on the free boards of the table, the other arm hangs loosely at his side with the hand visible or partly behind the table. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not merging with goods or table. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Holzwaren, von vorn, runde 2

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME stall, same camera, framing, cloth, poles, man, face, clothes, hands, cupboard, chests, stools and background. Change only two small things on the table:
1. The three bundles of oak pegs become three EQUAL bundles, all the same size (about as big as the leftmost one is now, only slightly smaller), each of exactly seven equally thick pegs, tied once in the middle with cord, lying side by side with small gaps between the small chest and the walking sticks.
2. The four walking sticks have the same shape as now, but each stick has ONE even wood colour over its whole length, grip and stem alike, light to middle brown, with a few small knots and slight natural irregularities, no colour change halfway, no lacquer shine.
The man's hand resting on the table keeps four fingers and one thumb. No writing, no dark contour lines, same painterly style.
```

### Holzwaren, von hinten, runde 1

```text
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND and from the side of the open entrance. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: thin round wooden poles, peeled young trunks only 7 cm thick, slightly crooked, with knots, standing directly on the ground: three in front (left corner, one between table and entrance, right corner), two behind. Thin round eaves poles, thin cross poles at both short sides, two slanted thin rafters at each short side and one thin ridge pole along the top, all LASHED with hemp rope, every crossing shows clear rope windings. GABLE roof: one linen cloth laid over the ridge pole, falling to the front eaves pole and to the rear eaves pole, tied with short cords, sagging softly between the poles; the two triangular short sides are open. The cloth has exactly ELEVEN broad stripes running from the front edge up over the ridge and down behind: muted leaf green (dyed with weld and woad, faded) and undyed off-white linen, green at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust; not a bright clean green.
From here the rear eaves edge of the roof is towards the viewer; the back of the stall is completely open, no wall. The entrance bay is at the left. We look at the seller's back.
GOODS, the same and only these: at the right the plain unpainted oak BACK of the one cupboard (upright boards, 1.62 m high, green painted narrow side); under the table the one oak chest with two iron straps and one three-legged stool; on the table from left (entrance) to right: one three-legged stool standing upright, four parallel walking sticks with cross grips, three bundles of pegs, the small dark chest with gilded bands; two crossbows hang from the thin pole at the far front side. The low plank step bench stands on the ground behind the table at the right of the seller.
SELLER: one man with soft felt cap, warm ochre brown wool tunic with rolled sleeves, tie strings of the undyed linen apron at his back, belt, dark hose, simple brown ankle shoes. He stands on the ground between table and viewer, clearly not on the bench, facing away towards the customers; his left hand rests on the table boards, the right arm hangs relaxed at his side. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Holzwaren, von hinten, runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME stall from behind, same camera, framing, cloth, ropes, man, goods and background. Attachment 2 is the same stall from the front, for the man's cap and the goods. Change only this:
1. The tall cupboard at the right is a CLOSED piece of furniture: its top is one solid flat brick-red painted board, slightly projecting on all sides. It is not an open box, no hollow, no dark opening.
2. Remove the one extra thin vertical pole that rises in the middle of the picture directly to the right of the man's shoulder, between the man and the small dark chest. Behind it one sees only the plain background. No other pole is removed.
3. The trestle at the left end of the table has exactly four round legs, two in front and two behind, each pair splayed like an upside-down V under one short cross beam, exactly like the trestle at the right end; no single vertical leg.
4. The man's cap is the same as in attachment 2: a soft, slouching brown felt cap with a narrow rolled edge, not a stiff bowler hat.
The man's hands: four fingers and one thumb each, natural size, left hand flat on the table, right arm hanging relaxed. No writing, no dark contour lines, same painterly style.
```

### Holzwaren, von hinten, runde 3

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, stall, man, hands, goods and background. Change only the tall cupboard at the right: its narrow left side wall (the side facing the small dark chest) is painted muted dark leaf green, slightly worn, with narrow brick-red corner posts, as in a painted cupboard; the wide back towards the viewer stays plain unpainted oak boards, the flat top board stays brick red. Nothing else changes. No writing, no dark contour lines, same painterly style.
```

### Holzwaren, ausverkauft

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, poles, ropes, green and off-white striped gable cloth with the same patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The man is gone; behind the table one simply sees the background and the rear poles.
2. ALL goods are gone: no cupboard at the left, no chests, no stools, no pegs, no sticks, no crossbows. The ground at the left and under the table is empty. The hanging pole stays, with only a few empty cord loops on it.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole.
No people, no writing, no dark contour lines, same painterly style.
```

## Prompts zum Steinwarenstand

### Von vorn, Runde 1

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall of a stonemason, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings and linen, same background, but do NOT copy its colours, table, goods or man. Attachment 3 is a sheet with the seven goods for sale: paint exactly these objects, in true scale as in attachment 1.
CONSTRUCTION: exactly four thin round wooden corner poles, peeled young trunks only 7 cm thick, slightly crooked, with knots, standing directly on the ground, the front ones higher than the rear ones. Thin round cross poles along front, back and both short sides, all LASHED with hemp rope, clear rope windings at every crossing. SINGLE sloping linen cloth from the higher front down to the lower back, sagging softly, tied with short cords, a short plain straight flap hanging down at the front edge. The cloth has exactly NINE broad stripes running from front to back: muted woad blue (faded plant dye, slightly greyish) and undyed off-white linen, blue at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, no hanging pole, no goods hanging.
There is NO table. Heavy goods stand on low squared oak beams, 10 cm thick, lying on the ground.
GOODS, only these and exactly this many: at the left rear, lengthwise on two beams, ONE tomb chest with blind arches and thin gilded line. In the front row on two long beams from left to right: ONE slender stone column 1.5 m high, standing upright just behind the left front pole; ONE octagonal font, empty; ONE dark grey millstone standing on its rim, leaning back against two short wooden props. Right of it ONE very low small trestle bench, 45 cm high, with FIVE ochre whetstone bricks, three below and two on top. At the right front TWO equal round-topped gravestones with a slender cross, standing one closely behind the other, leaning back against a plank rest. Behind them ONE sitting stone lion on a low sturdy trestle, its head visible above the gravestones.
SELLER: one calm sturdy man about thirty-five, clean-shaven, short dark brown hair, 1.80 m tall, a completely different man than in attachment 2. undyed grey-beige linen shirt with sleeves rolled up under a sleeveless moss-green wool tunic down to the knees, simple flat dark brown wool cap, short plain leather apron tied at the hips, dark hose, simple brown ankle shoes, a little pale stone dust on the clothes; no weapon, no tool. He stands on the ground exactly where the grey figure stands, behind the low bench, between millstone and lion, whole head clearly below the cloth. Relaxed pose, looking kindly at the viewer's left: his right hand rests lightly on the top of the millstone's rim if it is within easy reach, otherwise hangs loosely; his left arm hangs loosely at his side with the hand visible. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not merging with stone. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick roof beams, no squared posts, no foundation stones under the posts, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Von vorn, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, framing, stall, man, face, hands, stones and background. Change only the ochre whetstones on the small low bench: there are FIVE equal slim bars, each 24 cm long, 8 cm wide and 6 cm high (three times as long as wide), lying parallel to each other and pointing from front to back, three side by side on the bench and two on top of them in the gaps. The bench stays as it is. No writing, no dark contour lines, same painterly style.
```

### Von vorn, Runde 3

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, framing, stall, man, hands, stones and background. Change only the five whetstone bars on the small low bench: they must be clearly recognised as rough SANDSTONE and never as gold bars. Dull matt grey-brown sandstone, only a little warmer than the gravestones, grainy surface, one or two darker reddish-brown bedding layers running along the sides, slightly chipped irregular edges, no yellow, no shine, all sides straight and not tapering. Attachment 2 shows the single stone; make it greyer and duller than there. Number, size and place stay. No writing, same painterly style.
```

### Von hinten, Runde 1

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly four thin round wooden corner poles, peeled young trunks only 7 cm thick, slightly crooked, with knots, standing directly on the ground, the front ones higher than the rear ones. Thin round cross poles along front, back and both short sides, all LASHED with hemp rope, clear rope windings at every crossing. SINGLE sloping linen cloth from the higher front down to the lower back, sagging softly, tied with short cords, a short plain straight flap hanging down at the front edge. The cloth has exactly NINE broad stripes running from front to back: muted woad blue (faded plant dye, slightly greyish) and undyed off-white linen, blue at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, no hanging pole, no goods hanging.
From here the LOWER rear edge of the roof is towards the viewer, so no front flap is visible except a little at the far left end; the back of the stall is completely open. Exactly four poles are visible. We look at the seller's back.
GOODS, the same and only these, from left to right: the plain rough backs of TWO round-topped gravestones leaning against a plank rest; ONE stone lion on a low trestle, seen from behind, facing away; behind it the low bench with the ochre whetstones; ONE dark grey millstone on its rim with two short props, its rough back towards us; ONE octagonal font; ONE slender column with leaf capital; in front of these at the right, nearest to us, ONE long tomb chest on two low oak beams, its long side with the same blind arches and thin gilded line.
SELLER: one calm sturdy man about thirty-five, clean-shaven, short dark brown hair, 1.80 m tall, seen from behind: undyed grey-beige linen shirt with sleeves rolled up under a sleeveless moss-green wool tunic down to the knees, simple flat dark brown wool cap, short plain leather apron tied at the hips, dark hose, simple brown ankle shoes, a little pale stone dust on the clothes; no weapon, no tool. He stands on the ground where the grey figure stands, between lion and millstone, facing away towards the customers, both arms hanging relaxed at his sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick roof beams, no squared posts, no foundation stones under the posts, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten, Runde 2

```
$imagegen Edit the attached painting  and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, framing, stall, man, hands, stones and background. Change only the whetstone bars on the low bench at the left between the lion and the man: they must be clearly recognised as rough SANDSTONE and never as gold bars. Dull matt grey-brown sandstone, only a little warmer than the gravestones, grainy surface, one or two darker reddish-brown bedding layers running along the sides, slightly chipped irregular edges, no yellow, no shine, all sides straight and not tapering. Attachment 2 shows the single stone; make it greyer and duller than there. Number, size and place stay. No writing, same painterly style.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, four poles, ropes, blue and off-white striped sloping cloth with the same patches, and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing what remains. Change only:
1. The man is gone.
2. ALL stone goods are gone: no tomb, no column, no font, no millstone, no props, no whetstones, no gravestones, no plank rest, no lion.
3. On the ground remain only the four low oak beams, two at the left rear and two at the front left, in the same places, and the two small low trestles at the right.
4. Each of the two small trestles is covered by its own plain old undyed grey-beige linen cloth, lying flat on top with a few soft folds, one patch, hanging down about 25 cm on all sides, tied round with one thin hemp rope; nothing under it; the feet of the trestles are visible below.
No people, no writing, no dark contour lines, same painterly style.
```

## Stand Arzneien (`arznei.glb`)

Vorlagebilder vom Nutzer freigegeben (AZ-1 bis AZ-6).

### Von vorn, Runde 1

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall of an apothecary and herb woman, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen and table, same background, but do NOT copy its roof shape, colours, goods, hanging pole or man. Attachment 3 is a close view of the grey-box table showing how many vessels stand where. Attachment 4 is a sheet with the seven goods for sale: paint exactly these vessels, SMALL and in true scale as in attachments 1 and 3 (the tallest is only 24 cm high, about as long as a forearm).
CONSTRUCTION: exactly four thin round wooden corner poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground. On top of them thin round eaves poles, and four thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a low BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly SEVEN broad stripes running from the front edge up over the arch and down behind: muted warm yellow (weld plant dye, faded, slightly greenish-ochre, never bright) and undyed off-white linen, yellow at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, no hanging pole, nothing hangs from the roof.
TABLE: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 1.70 m long, standing at the left; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table at the left one low plank step bench on the ground.
GOODS, only these seven kinds and exactly this many, all standing on the table in neat groups: at the left end FOUR open red clay pots with muted blue paint; next to them at the back SIX grey-beige stoneware bottles; in front of these at the front edge SIX small turned wooden ointment boxes, five closed and one open; in the middle at the back FOUR pale green long-necked bottles; in front of them FIVE small dark green round bottles with red wax; at the right at the back THREE white jars with blue tendrils and parchment covers; at the right in front TWO small wooden bowls with dark red powder. Free table boards remain visible between the groups. Nothing else on the table, nothing on the ground.
SELLER: one kindly but shrewd woman about fifty-five, slim, 1.68 m tall, weathered face with fine wrinkles, clean plain white linen veil and wimple covering all her hair, a completely different person than in attachment 2. long plain wool gown in muted dark plum, sleeves pushed up to just below the elbow, undyed linen apron, narrow leather belt with one small plain cloth pouch, simple brown ankle shoes; no jewellery, no book, no tool. She stands on the ground exactly where the grey figure stands, behind the table right of the step bench, whole head clearly below the cloth. Relaxed pose, looking at the customers with a small smile: her left hand rests flat on the free boards at the rear right part of the table, her right hand is laid loosely on her belt. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not touching or merging with vessels. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing or signs on any vessel, no cork, no paper labels.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Von vorn, Runde 2

```
$imagegen Edit the painting attachment 1 and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, framing, stall, cloth, table, step bench, woman, face, both hands and background, and the same number, size and place of all vessels on the table. Change only how the vessels look; attachment 2 shows each of them in detail, paint them like that in small:
- the five small dark green bottles: ball-shaped free-blown glass, not cylindrical, neck covered with a scrap of linen and dripping dark red sealing wax, no screw cap, tiny round silver disc on a thread; still only 14 cm high, no wider than now;
- the four pale green long-necked bottles: clear thin glass with round belly and faint rosy water, mouth covered with a scrap of linen tied with thread;
- the six stoneware bottles: beige-grey with fine throwing rings, mouth covered with waxed linen tied with hemp thread and a tiny green sprig;
- the six ointment boxes: light brown turned maple wood, the open one with grey-green ointment and its lid leaning against it;
- the two bowls: light turned wood, a low heap of dull dark brownish-red powder with a small lump.
The four paint pots and three blue and white jars stay as they are. No writing, no cork, no dark contour lines, same painterly style.
```

### Von hinten, Runde 1

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly four thin round wooden corner poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground. On top of them thin round eaves poles, and four thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a low BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly SEVEN broad stripes running from the front edge up over the arch and down behind: muted warm yellow (weld plant dye, faded, slightly greenish-ochre, never bright) and undyed off-white linen, yellow at both ends; sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, no hanging pole, nothing hangs from the roof.
Exactly four poles are visible; the back of the stall is completely open.
From here the table stands at the right on the far side: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 1.70 m long, ; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table one low plank step bench on the ground. The open entrance is at the left. The low step bench stands on the ground on our side of the table, right of the seller, nobody on it.
GOODS on the table, the same and only these, small and in true scale, from left to right: TWO small bowls with dark red powder (far side) and THREE white and blue jars (near side); then, partly hidden by the seller, small dark green bottles and pale green long-necked bottles; SIX grey-beige stoneware bottles; at the right end FOUR red clay pots with blue paint, with small wooden boxes behind them.
SELLER: one kindly but shrewd woman about fifty-five, slim, 1.68 m tall, weathered face with fine wrinkles, clean plain white linen veil and wimple covering all her hair, seen from behind: the veil falls over neck and shoulders; long plain wool gown in muted dark plum, sleeves pushed up to just below the elbow, undyed linen apron, narrow leather belt with one small plain cloth pouch, simple brown ankle shoes; no jewellery, no book, no tool; the apron strings are tied at her back. She stands on the ground where the grey figure stands, between table and viewer, facing away towards the customers, both arms hanging relaxed at her sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no iron bands, no hook boards, no board walls, no anvil, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten, Runde 2

```
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: exactly the SAME picture, same camera, framing, stall, table, step bench, woman, hands and background. Change only:
1. The two wooden ointment boxes behind the red paint pots are much too big: make them small, only half as high as the paint pots, so that just their light lids are seen between and behind the pots.
2. The two wooden bowls with red powder behind the white and blue jars are too big and too high: make them flat and low, standing further back on the table at the far edge, only a narrow strip of bowl and dull red powder visible between the jars, each bowl only slightly wider than a jar.
3. The small cloth pouch hangs from the belt at the woman's LEFT hip, which is on the LEFT side of the picture since we see her from behind; nothing hangs at the right hip.
4. The first stripe of the cloth at the left end has the same muted warm ochre yellow as the other yellow stripes, no green.
No writing, no dark contour lines, same painterly style.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, four poles, ropes, bent rods, yellow and off-white striped arched cloth with the same patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The woman is gone; behind the table one simply sees the background, the step bench and the rear poles.
2. ALL goods are gone from the table: no pots, bottles, boxes, jars, bowls.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole.
No people, no writing, no dark contour lines, same painterly style.
```

## Stand Speis und Trank (`speis.glb`)

Vorlagebilder vom Nutzer freigegeben (SP-1 und SP-2).

### Von vorn

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall for food and drink, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen and table, same background, but do NOT copy its roof shape, colours, goods, hanging pole or man. Attachment 3 is a close view of the grey-box table showing how many goods stand where. Attachment 4 is a sheet with the seven goods for sale: paint exactly these, in true scale as in attachments 1 and 3 (jugs and bottles are only 17 to 25 cm high; the cask is 45 cm long and 38 cm thick).
CONSTRUCTION: exactly SIX thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: four at the corners and one in the middle of the front side and one in the middle of the rear side. On top of them thin round eaves poles, and thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly ELEVEN broad stripes running from the front edge up over the arch and down behind: muted warm ochre yellow (weld plant dye, faded, never bright) and muted madder red, YELLOW at both ends (six yellow, five red); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
TABLE: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 3.45 m long, from the left front pole to beyond the middle front pole; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table at the left one low plank step bench on the ground.
GOODS, only these seven kinds and exactly this many: THREE beer casks with hop garland and wooden tap: one lying on its cradle at the left end of the table, two on their cradles on the ground under the table at the left. On the table right of the cask at the back FIVE small wooden stave jugs with foam; next to them FIVE grey-beige stoneware jugs with a handle; then at the back FOUR clear glass bottles with parchment and red wax and in front of them FOUR dark green long-necked bottles; along the front edge FIVE small wooden bowls with porridge, each with a wooden spoon. At the right end of the table THREE black pot-bellied jugs with a tiny bone skull stopper. Free table boards remain visible between middle pole and the black jugs. Nothing else.
SELLER: one plump, jolly inn-keeper's wife about forty, 1.72 m tall, round rosy face, a few freckles, reddish-brown hair in two thick braids pinned round her head under a small off-white linen cap that leaves the front hair visible; wool gown in muted olive green with sleeves rolled up above the elbow, a wide undyed linen apron with a few faded beer stains, simple brown belt, brown ankle shoes; no jewellery, no tool; a completely different person than in attachment 2. She stands on the ground exactly where the grey figure stands, behind the table just right of the middle front pole, her whole face clearly free, not covered by any pole, whole head clearly below the cloth. She looks at the customers and laughs warmly: her left hand rests flat on the free table boards in front of her, her right fist is propped on her hip. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not touching or merging with goods. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No labels, no cork, no metal tap.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly SIX thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: four at the corners and one in the middle of the front side and one in the middle of the rear side. On top of them thin round eaves poles, and thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly ELEVEN broad stripes running from the front edge up over the arch and down behind: muted warm ochre yellow (weld plant dye, faded, never bright) and muted madder red, YELLOW at both ends (six yellow, five red); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
Exactly six poles are visible; the back of the stall is completely open.
From here the table stands on the far side; the open entrance is at the left. The low plank step bench stands on the ground on our side of the table, right of the middle rear pole, nobody on it.
GOODS, the same and only these, true scale, from left to right on the table: at the left end THREE black pot-bellied jugs with a tiny bone skull stopper; then free boards and the seller; right of her FOUR clear bottles with parchment and red wax (near side) and FOUR dark green bottles behind them; FIVE grey-beige stoneware jugs; FIVE small wooden stave jugs with foam; at the right end one beer cask on its cradle with hop garland, its closed REAR head towards us, no tap visible on this side. Small porridge bowls are almost hidden behind the jugs. On the ground under the table at the right TWO casks on cradles, rear heads towards us, no tap.
SELLER: one plump, jolly inn-keeper's wife about forty, 1.72 m tall, round rosy face, a few freckles, reddish-brown hair in two thick braids pinned round her head under a small off-white linen cap that leaves the front hair visible; wool gown in muted olive green with sleeves rolled up above the elbow, a wide undyed linen apron with a few faded beer stains, simple brown belt, brown ankle shoes; no jewellery, no tool; a completely different person than in attachment 2; seen from behind: her two braids are pinned round her head under the cap, the apron strings are tied in a bow at her back. She stands on the ground where the grey figure stands, between table and viewer, facing away towards the customers, both arms hanging relaxed at her sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, six poles, ropes, bent rods, yellow and red striped arched cloth with the same patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The woman is gone; behind the table one simply sees the background, the step bench and the rear poles.
2. ALL goods are gone from the table and from the ground under it: no casks, jugs, bottles, bowls.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole; the front middle pole and the left front pole stand in front of it.
No people, no writing, no dark contour lines, same painterly style.
```

## Stand Kirchenbedarf (`kirche.glb`)

Vorlagebilder vom Nutzer freigegeben (KB-1 und KB-2).

### Von vorn

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall for church and writing supplies, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen and table, same background, but do NOT copy its roof shape, colours, goods, hanging pole or man. Attachment 3 is a close view of the grey-box table showing how many goods stand where. Attachment 4 is a sheet with the goods for sale: paint exactly these, in true scale as in attachments 1 and 3 (the books are only 16 to 20 cm long, the casket is 24 cm high, the paper stacks 30 by 22 cm).
CONSTRUCTION: exactly FOUR thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: one at each corner. On top of them thin round eaves poles front and rear and one thin ridge pole lengthwise in the middle, carried at both open gable ends by two slanting thin round rafters; one thin cross pole at each gable end; all LASHED with hemp rope, clear rope windings at every crossing. Over them lies ONE linen cloth forming a simple GABLED roof, tied with short cords to the ridge and the eaves poles, sagging very slightly; both gable ends are open. The cloth has exactly SEVEN equally broad stripes running from the front edge up over the roof and down behind: muted dark woad blue and muted warm ochre yellow (weld dye, faded, never bright), DARK BLUE at both ends (four blue, three yellow); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
TABLE: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 1.85 m long, starting close to the left front pole; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table at the left one low plank step bench on the ground.
GOODS, only these and exactly this many: TWO stacks of blank paper tied with string at the back left; in front of them THREE small bundles of six lying beeswax candles each; right of the paper FOUR upright unlit candles on an oak board; in front of that a small pile of FIVE closed parchment scrolls; at the back centre-right ONE small gilded house-shaped casket with gable roof, arches and leaf ornament, without cross or figures; in front of it reddish-brown leather books: THREE stacked and ONE lying beside; at the right front TWO small dark blue velvet books with gilt corners; at the back right THREE loose thin paper leaves with smudged unreadable strokes. No candle burns. Free table boards remain visible. Nothing else.
SELLER: one lean, friendly scribe about sixty, 1.72 m tall, a layman and not a priest, narrow wrinkled face, long nose, short trimmed grey beard, grey hair under a flat black felt cap; long wool gown in muted dark grey-brown, sleeves narrow, a plain leather belt with a small closed leather pouch, a few old ink stains on his right cuff; no jewellery, no cross, no religious symbol, no glasses; a completely different person than in attachment 2. He stands on the ground exactly where the grey figure stands, behind the table, the whole face clearly free, not covered by any pole or goods, whole head clearly below the cloth. He looks at the customers and smiles calmly: his left hand rests flat on the free board at the right front edge, his right arm hangs relaxed at his side. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not touching or merging with goods. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No labels, no cork, no metal tap.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly FOUR thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: one at each corner. On top of them thin round eaves poles front and rear and one thin ridge pole lengthwise in the middle, carried at both open gable ends by two slanting thin round rafters; one thin cross pole at each gable end; all LASHED with hemp rope, clear rope windings at every crossing. Over them lies ONE linen cloth forming a simple GABLED roof, tied with short cords to the ridge and the eaves poles, sagging very slightly; both gable ends are open. The cloth has exactly SEVEN equally broad stripes running from the front edge up over the roof and down behind: muted dark woad blue and muted warm ochre yellow (weld dye, faded, never bright), DARK BLUE at both ends (four blue, three yellow); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
Exactly four poles are visible; the back of the stall is completely open.
From here the table stands on the far side; the open entrance is at the left. The low plank step bench stands on the ground on our side of the table, nobody on it.
GOODS, the same and only these, true scale. From left to right on the table: at the left end TWO small dark blue books (far side) and THREE loose leaves (near side); the reddish-brown books and the gilded casket near the seller, partly hidden behind him; right of him the pile of scrolls and FOUR upright unlit candles; at the right end TWO stacks of paper (near side), candle bundles behind them almost hidden.
SELLER: one lean, friendly scribe about sixty, 1.72 m tall, a layman and not a priest, narrow wrinkled face, long nose, short trimmed grey beard, grey hair under a flat black felt cap; long wool gown in muted dark grey-brown, sleeves narrow, a plain leather belt with a small closed leather pouch, a few old ink stains on his right cuff; no jewellery, no cross, no religious symbol, no glasses; a completely different person than in attachment 2. Seen from behind: short grey hair under the cap, the belt visible at the back. He stands on the ground where the grey figure stands, between table and viewer, facing away towards the customers, both arms hanging relaxed at the sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, four poles, ropes, striped cloth with the same stripes and patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The seller is gone; behind the table one simply sees the background, the step bench and the rear poles.
2. ALL goods are gone: no paper, candles, scrolls, books, casket.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole; the left front pole stands in front of it.
No people, no writing, no dark contour lines, same painterly style.
```

## Stand Duftwaren (`duft.glb`)

Vorlagebilder vom Nutzer freigegeben (DW-1).

### Von vorn

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall for perfumes and fine curiosities, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen and table, same background, but do NOT copy its roof shape, colours, goods, hanging pole or man. Attachment 3 is a close view of the grey-box table showing how many goods stand where. Attachment 4 is a sheet with the goods for sale: paint exactly these, in true scale as in attachments 1 and 3 (the flasks are tiny, only 11 to 15 cm high, the wooden tubs 15 cm wide).
CONSTRUCTION: exactly FOUR thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: one at each corner. On top of them thin round eaves poles, and thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly SEVEN equally broad stripes running from the front edge up over the roof and down behind: muted greyish violet (orchil dye) and muted dusty old rose (weak madder), VIOLET at both ends (four violet, three rose); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
TABLE: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 1.57 m long, starting close to the left front pole; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table at the left one low plank step bench on the ground.
GOODS, only these and exactly this many: THREE low round wooden tubs with honey-coloured polish at the back left; in front of them FOUR slender ruby red ribbed glass flasks with leather-covered plug; at the back centre-left THREE small stoneware vases, each with one single crimson flower; in front of them FIVE pear-shaped amber glass flasks in silver straps; at the back centre-right THREE round milky white glass flasks with gilded lily-bud stopper; at the right front THREE closed sheathed ornamental daggers lying side by side: two with reddish-brown scabbard and green grip, one with black scabbard. Free table boards remain visible. Nothing else.
SELLER: one elegant slender woman about thirty, 1.65 m tall, olive complexion, dark brown eyes, black hair in one long braid laid over her shoulder, a small folded cream linen veil pinned on the back of her head leaving the front hair visible; well-cut long wool gown in muted blue-green with narrow long sleeves and small cloth buttons, narrow woven belt with a tiny linen pouch; no jewellery, no tool; a completely different person than in attachment 2. She stands on the ground exactly where the grey figure stands, behind the table, the whole face clearly free, not covered by any pole or goods, whole head clearly below the cloth. She looks at the customers with a clever, slight smile: her left hand rests lightly on the free table board at the right, her right arm hangs relaxed at her side. She holds nothing. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not touching or merging with goods. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No labels, no cork, no metal tap.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly FOUR thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: one at each corner. On top of them thin round eaves poles, and thin bent hazel rods that arch from the front eaves pole over to the rear one, joined by a few thin lengthwise rods, all LASHED with hemp rope, clear rope windings at every crossing. Over the rods lies ONE linen cloth forming a BARREL-shaped ARCHED roof, tied with short cords to the front and rear eaves poles, sagging very slightly between the rods; the two short arched ends are open. The cloth has exactly SEVEN equally broad stripes running from the front edge up over the roof and down behind: muted greyish violet (orchil dye) and muted dusty old rose (weak madder), VIOLET at both ends (four violet, three rose); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
Exactly four poles are visible; the back of the stall is completely open.
From here the table stands on the far side; the open entrance is at the left. The low plank step bench stands on the ground on our side of the table, nobody on it.
GOODS, the same and only these, true scale. From left to right on the table: at the left end the sheathed daggers, partly hidden by the seller; right of her THREE white flasks; then THREE vases with crimson flowers (near side) and amber flasks behind them; at the right end THREE wooden tubs (near side) and red flasks behind them.
SELLER: one elegant slender woman about thirty, 1.65 m tall, olive complexion, dark brown eyes, black hair in one long braid laid over her shoulder, a small folded cream linen veil pinned on the back of her head leaving the front hair visible; well-cut long wool gown in muted blue-green with narrow long sleeves and small cloth buttons, narrow woven belt with a tiny linen pouch; no jewellery, no tool; a completely different person than in attachment 2. Seen from behind: her long black braid hangs down her back below the small veil. She stands on the ground where the grey figure stands, between table and viewer, facing away towards the customers, both arms hanging relaxed at the sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, four poles, ropes, striped cloth with the same stripes and patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The seller is gone; behind the table one simply sees the background, the step bench and the rear poles.
2. ALL goods are gone: no tubs, flasks, vases, flowers, daggers.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole; the left front pole stands in front of it.
No people, no writing, no dark contour lines, same painterly style.
```

## Stand Rohstoffe (`rohstoff.glb`)

Vorlagebilder vom Nutzer freigegeben (RS-1).

### Von vorn

```
$imagegen Create exactly one image, landscape 1536x1024: a LIGHT, quickly put up medieval market stall for raw materials, with the seller. Attachment 1 is a measured grey-box render: keep its construction, proportions, camera angle and framing exactly, and the place and size of every object. Attachment 2 is the already approved sister stall of the blacksmith: same world, same brushwork, same kind of poles, rope lashings, linen and table, same background, but do NOT copy its roof shape, colours, goods, hanging pole or man. Attachment 3 is a close view of the grey-box table showing how many goods stand where. Attachment 4 is a sheet with the goods for sale: paint exactly these, in true scale as in attachments 1 and 3 (the sheaves are 1 to 1.1 m high, the logs 60 cm long, the metal cakes only 7 to 10 cm wide).
CONSTRUCTION: exactly SIX thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: four at the corners, one in the front side and one in the rear side, both left of the middle. On top of them thin round eaves poles front and rear and one thin ridge pole lengthwise in the middle, carried at both open gable ends by two slanting thin round rafters; one thin cross pole at each gable end; all LASHED with hemp rope, clear rope windings at every crossing. Over them lies ONE linen cloth forming a simple GABLED roof, tied with short cords to the ridge and the eaves poles, sagging very slightly; both gable ends are open. The cloth has exactly ELEVEN equally broad stripes running from the front edge up over the roof and down behind: muted warm walnut brown and undyed natural linen, BROWN at both ends (six brown, five natural); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
TABLE: only in the right half: table 85 cm high: three loose rough boards on two simple trestles with splayed round legs, 1.87 m long, starting right behind the front inner pole; the space between its right end and the right front pole is completely open to the ground, there the seller walks in and out; behind the table at the left one low plank step bench on the ground. The left half of the stall has no table, heavy goods stand on the ground.
GOODS, only these and exactly this many: ON THE GROUND at the left: ONE stack of about eighteen round oak logs on two bearers in front; right of it ONE low heap of pale grey limestone rubble and ONE low heap of grey-pink granite; behind the logs THREE upright golden barley sheaves with long awns, and right of them THREE upright cooler grey-brown rye sheaves; under the table SEVEN flat iron bars in a stack. ON THE TABLE: at the back left ONE stack of four folded cloths (linen, red, blue, linen); then TWO dark honey-brown dome-shaped cakes of beeswax (no broken lumps); along the front edge FIVE bunches of green herbs and FIVE bunches of lavender; at the back centre-right ONE small clay jug with white jasmine twigs; at the right front ONE shallow wooden tray with FOUR raw silver cakes and ONE with THREE small raw gold cakes. No animals. Free table boards remain visible. Nothing else.
SELLER: one strong, good-natured young trader about twenty-five, 1.80 m tall, broad shoulders, sunburnt face, short blond hair, light stubble, small scar in the left eyebrow; knee-length wool tunic in muted rust brown with rolled-up sleeves, a short grey-green hood lying back on his shoulders, undyed linen hose, sturdy leather shoes, simple belt with a closed pouch; no jewellery, no tool, bareheaded; a completely different person than in attachment 2. He stands on the ground exactly where the grey figure stands, behind the table, the whole face clearly free, not covered by any pole or goods, whole head clearly below the cloth. He looks at the customers with an open, friendly grin: his left hand rests flat on the free rear table board beside the trays, his right arm hangs relaxed at his side. HANDS exactly right: each hand has four fingers and one thumb, natural size, natural joints, correct left and right hand, not touching or merging with goods. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No labels, no cork, no metal tap.
Style: painterly realism like hand-painted concept art for a 3D game (mood of Arcane and Dishonored): visible soft broad opaque brush planes, realistic but slightly exaggerated shapes, warm muted earthy colours, softly painted light: folds, crevices and undersides a little darker, edges a little lighter, no hard specular highlights, no dramatic light. No dark contour lines, no woodcut, no pixel art, no photo, no flat vector look. Plain warm-grey neutral background with only a soft contact shadow on the ground.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Von hinten

```
$imagegen Create exactly one image, landscape 1536x1024: the SAME market stall and the SAME seller as in the painting attachment 1, now seen from BEHIND. Attachment 2 is a measured grey-box render from this camera: keep its camera, framing, construction, proportions and the place of every object exactly. Attachment 3 is the sheet with the goods.
CONSTRUCTION: exactly SIX thin round wooden poles, peeled young trunks only 6 to 7 cm thick, slightly crooked, with knots, standing directly on the ground: four at the corners, one in the front side and one in the rear side, both left of the middle. On top of them thin round eaves poles front and rear and one thin ridge pole lengthwise in the middle, carried at both open gable ends by two slanting thin round rafters; one thin cross pole at each gable end; all LASHED with hemp rope, clear rope windings at every crossing. Over them lies ONE linen cloth forming a simple GABLED roof, tied with short cords to the ridge and the eaves poles, sagging very slightly; both gable ends are open. The cloth has exactly ELEVEN equally broad stripes running from the front edge up over the roof and down behind: muted warm walnut brown and undyed natural linen, BROWN at both ends (six brown, five natural); sun-bleached, a few sewn-on patches with visible hand stitches, a little dust. No wall, nothing hangs from the roof.
Exactly six poles are visible; the back of the stall is completely open.
From here the table stands on the far side; the open entrance is at the left. The low plank step bench stands on the ground on our side of the table, nobody on it.
GOODS, the same and only these, true scale. From left to right: at the left end of the table the two trays with silver and gold cakes; the jug with jasmine partly hidden by the seller; right of him beeswax cakes, herb and lavender bunches on the far edge, at the right end of the table the stack of four cloths; seven iron bars on the ground under the table; then on the ground the granite heap and the limestone heap; at the right THREE rye sheaves and THREE barley sheaves stand nearest to us, the log stack behind them.
SELLER: one strong, good-natured young trader about twenty-five, 1.80 m tall, broad shoulders, sunburnt face, short blond hair, light stubble, small scar in the left eyebrow; knee-length wool tunic in muted rust brown with rolled-up sleeves, a short grey-green hood lying back on his shoulders, undyed linen hose, sturdy leather shoes, simple belt with a closed pouch; no jewellery, no tool, bareheaded; a completely different person than in attachment 2. Seen from behind: short blond hair, the hood lying on his upper back. He stands on the ground where the grey figure stands, between table and viewer, facing away towards the customers, both arms hanging relaxed at the sides. HANDS exactly right: four fingers and one thumb each, natural size. Exactly one person.
Everything must really carry load, nothing floats, nothing passes through anything else. No writing.
Period: Rhineland, Holy Roman Empire, around 1400. Not a fairground tent, not a modern market stall, no metal frame, no sewn scalloped edge, no fringe, no printed fabric.
STRICTLY no thick beams, no squared posts, no foundation stones, no shingles, no hook boards, no board walls, no lantern, no writing, no letters, no numbers, no logos.
```

### Ausverkauft

```
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024: the SAME light market stall, same camera, framing, six poles, ropes, striped cloth with the same stripes and patches, trestles, step bench and background, but SOLD OUT and left alone. Attachment 2 is a grey-box render showing where the cover lies. Change only:
1. The seller is gone; behind the table one simply sees the background, the step bench and the rear poles.
2. ALL goods are gone: no cloth, wax, herbs, jug, trays on the table; no iron, logs, stones, sheaves on the ground; only the two empty squared bearers of the log stack remain lying at the left.
3. The whole table is covered by one plain old undyed grey-beige linen tarpaulin, lying flat on the boards with a few soft folds and one sewn-on patch, hanging down about 35 cm at the front, the back and both ends, and tied round with one thin hemp rope. Nothing lies under it, no bumps of goods. The trestle legs are visible below. The cloth does not pass through any pole; the inner front pole stands in front of it.
No people, no writing, no dark contour lines, same painterly style.
```
