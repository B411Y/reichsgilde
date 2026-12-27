# schmiedewaren

Acht Waren des Schmieds unter `game/assets/modelle/requisiten/schmiedewaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (MS-5 bis MS-8).

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Erste Anlage war jeweils unser eigenes Bild eines Marktstands, nur für Pinselstrich und Farbe.
2. `tools/modelle/schmiedewaren/form.py`: Formen nach Maß aus Sculta 0.4.7. Wo Bild und Maß abweichen, gilt das Maß.
3. `streifen.py` und `bau.py` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, gemalte Glanzlichter abgeschwächt, dazu Rauheit und Metall; Verschattung gerechnet als Eckfarbe; Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Prunkschwert (`prunkschwert.glb`)

```text
$imagegen A knightly ceremonial arming sword lying horizontally across the whole image, point to the right, seen from above at a slight angle, exact straight blade. Total length 102 cm: blade 81 cm long, 5 cm wide at the guard, tapering evenly to an acute point, with a narrow fuller over the first two thirds; one-handed grip 11 cm long and 3 cm thick, wrapped in dark red-brown leather with thin gilt wire wound over it; cross guard 19 cm wide, gilded, arms bending slightly toward the blade with small leaf-shaped ends; disc pommel 5.2 cm wide, gilded, with an engraved oak leaf wreath and a small dull red garnet in the centre, small riveted tang button on top. Blade steel satin grey with a small inlaid brass-coloured cross pattern near the guard. Correct proportions: the hilt is about one fifth of the total length. Attachment 2 is a museum sword of about 1400 for type and proportion, do not copy it exactly.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

Anlage: zweite Anlage: Schwert um 1400, Metropolitan Museum 32.75.225, CC0, nur für Typ und Proportion.

### Hammer (`schmiedehammer.glb`), Runde 1

```text
$imagegen A smith and carpenter hammer standing out diagonally, lying, head at upper left, seen three-quarter so that striking face, top and side of the head are visible. Total length 34 cm. Hand-forged iron head 11.5 cm long and 3 cm thick: one square slightly domed striking face, the other end a blunt cross peen (wedge at right angles to the handle); round eye bulge in the middle; hammer marks and bright worn edges. Handle of pale ash wood, 32 cm, gently curved oval, 3.2 by 2.6 cm at the grip, a little thinner behind the head, with drawknife facets; the handle passes all the way through the eye and is fixed on top by a visible small iron wedge.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Hammer (`schmiedehammer.glb`), Runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep painting style, camera, framing, plain background and everything not mentioned. No writing, no people, no dark contour lines. Change only: 1. The wooden handle is about one fifth slimmer over its whole length, a comfortable hand grip. 2. Its end face shows straight parallel grain of riven ash, no concentric rings. 3. On top of the head the handle end fills the eye completely and is flush; ONE thin iron wedge is driven in flush across the middle of it, visible only as a narrow straight iron strip, nothing lies on top or sticks out.
```

Anlage: zweite Runde bearbeitet das Bild der ersten.

### Schmiedezange (`schmiedezange.glb`)

```text
$imagegen A pair of blacksmith tongs lying flat, slightly open, jaws to the upper left, seen from above at a slight angle. Total length 42 cm. Exactly TWO forged iron halves that cross at ONE single round rivet, 9 cm behind the jaw tips; short flat jaws that meet parallel; two long slender reins (handles) round in section, 1.2 cm thick, 31 cm long, tapering slightly, ends finished one with a small ball and the other with a small curl. At the grip the two reins are about 5 cm apart. The left jaw continues as the right rein and the right jaw as the left rein, mechanically correct like scissors. Dark blue-grey forge skin, hammer facets, brighter metal at jaws and rivet.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Löffelbohrer (`loeffelbohrer.glb`)

```text
$imagegen A hand auger with spoon bit lying diagonally, seen from above at a slight angle, T-shaped. Total length 38 cm. Forged iron shank, square in section in the upper part and round further down, 1.2 cm thick, ending in a long hollow spoon-shaped bit 8 cm long and 2.2 cm wide with a sharpened rounded nose (half-pipe gouge shape, NOT a spiral twist drill). At the top the flat tapered tang passes through the middle of a turned pear-wood cross handle at right angles to the shank, 26 cm wide and 3.2 cm thick in the two grip zones, thicker in the middle, the tang end clenched over on top of the wood. The shank sits exactly in the middle of the handle.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Silberringe im Kästchen (`silberringe.glb`)

```text
$imagegen A small open merchant box with silver finger rings, seen from the front slightly above. Small dark oak box 12 by 9 cm and 5 cm high with a hinged lid standing open behind it, small iron hinges, lined with dull red wool cloth. Inside lie exactly three tight rolls of pale parchment side by side, each about 1.7 cm thick, and on each roll sit exactly four silver finger rings one behind the other, twelve rings in all, each clearly encircling its roll. Rings of the time around 1400, outer width 2.2 cm: plain narrow bands, twisted wire bands, some with a small raised bezel, two rings with clasped hands, two with a tiny dull red garnet. Warm greyish silver with dark in the engraving. Attachment 2 is a detail of a painting of 1449, reference only for how rings sit on rolls.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

Anlage: zweite Anlage: Ausschnitt aus Petrus Christus, A Goldsmith in his Shop, 1449, CC0, nur für die Lage der Ringe.

### Silberkette (`silberkette.glb`), Runde 1

```text
$imagegen A silver neck chain lying flat in one single loose open loop, closed, no knots, seen from above at a slight angle. Length 50 cm when opened. Fine chain of small round to oval links, each link 0.9 cm long made of round silver wire 0.16 cm thick, every link really passes through its two neighbours, alternating flat and on edge; clasp of a small S-shaped hook in a ring; at the lowest point hangs one small plain silver disc 1.6 cm wide with an engraved six-petal rosette. Warm slightly greyish silver, darker between the links.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Silberkette (`silberkette.glb`), Runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep painting style, camera, framing, plain background and everything not mentioned. No writing, no people, no dark contour lines. Change only: 1. Colour: the chain must clearly read as SILVER: cooler light grey metal with bluish-grey to dark charcoal shadows inside and between the links and soft pale edges, clearly different from the background; make the background a darker warm grey-brown. 2. Finer chain: smaller, slightly rounder links, about sixty in all, every link passing through its two neighbours. 3. Clasp: one simple S-shaped wire hook, its left curve closed around the last link, its right curve hooked into one plain round ring; no loose third end. The disc pendant stays, slightly smaller.
```

Anlage: zweite Runde bearbeitet das Bild der ersten.

### Goldkette (`goldkette.glb`), Runde 1

```text
$imagegen A heavy gold collar chain lying flat in one single open loop, closed, no knots, seen from above at a slight angle. Length 60 cm when opened. Clearly different from a simple link chain: broad overlapping twisted oval links 2.2 cm wide, each made of two thick twisted gold wires, lying diagonally over one another like a rope, about forty links; both ends join at the front in a small ring from which hangs a short piece of fine chain and one round openwork gold pendant 3 cm wide with a trefoil and small leaves. Clasp at the back a plain gold hook. Deep warm muted gold with brown shadows between the links, not yellow plastic. Attachment 2 is a detail of a painting of 1449, reference for the type only.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Goldkette (`goldkette.glb`), Runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep painting style, camera, framing, plain background and everything not mentioned. No writing, no people, no dark contour lines. Change only: the big chain. Attachment 2 is a detail of a painting of 1449 showing the type wanted. Replace the modern looking curb links by about forty equal, narrow, crescent-like links, each made of two thin gold wires twisted together, standing closely side by side and overlapping regularly like scales or a loose rope, all leaning in the same direction on the left half and mirrored on the right half, every link regular, no tangled or doubled link anywhere. Band width constant, slightly narrower than now. Clasp at the back: one simple hook in one ring. The pendant with its short fine chain stays exactly as it is, hanging from one small ring that joins both halves in front.
```

Anlage: zweite Runde bearbeitet das Bild der ersten; zweite Anlage dort: Ausschnitt aus Petrus Christus, 1449, CC0.

### Dolch mit Scheide (`dolch.glb`), Runde 1

```text
$imagegen A plain, sober late medieval dagger around 1400 for a blacksmith's stall, shown together with its scabbard, both seen exactly from the side, lying horizontally, one above the other: on top the drawn dagger (point to the right), below it its empty scabbard (tip to the right), parallel, clearly separated.
DAGGER, total length 36 cm: straight slender double-edged blade 24.5 cm long and only 2.6 cm wide at the guard, tapering evenly to a sharp point, flat diamond section with a crisp mid ridge, dull forged grey steel.
GUARD: a straight, narrow, FLAT iron cross guard, a simple small bar with square section, 7.5 cm wide across and only 0.8 cm thick, standing at a right angle to the blade like the crossbar of a small sword, both ends cut off square with a tiny chamfer. 
GRIP: a straight, plain, slightly flat grip, the same width from end to end (2.4 cm), 8.5 cm long, tightly wrapped with a narrow dark brown leather strip in clearly visible diagonal windings, with flat straight ends; no swelling, no waist, no rings.
POMMEL: a flat round iron wheel pommel like a thick coin, 3.4 cm in diameter seen as a full circle from this side, with a plain slightly raised flat centre and a chamfered rim, with a tiny square rivet of the tang on its outer edge.
SCABBARD: plain slender dark brown leather scabbard 27 cm long, only 3.2 cm wide at the mouth, tapering to the tip in the same shape as the blade, sewn seam barely visible, a simple narrow iron band at the mouth with one small flat ring for the belt, a small plain iron tip cap. No ornament.
STRICTLY FORBIDDEN: ballock dagger or kidney dagger, any lobes, balls, bulges, knobs or rounded swellings at the guard or at the base of the grip, any bulbous or mushroom-shaped end, any smooth skin-like or flesh-coloured or pinkish wooden grip. The silhouette must read immediately as a small cross-hilted sword.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale, not rusty scrap. Rich believable detail.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no maker's text, no modern parts (no screws, no machine threads, no rubber, no stainless polish).
```

### Dolch mit Scheide (`dolch.glb`), Runde 2

```text
$imagegen Edit the attached painting (attachment 1) and return exactly one image, landscape 1536x1024. Keep painting style, camera, framing, plain background, colours and everything not mentioned. No writing, no people, no dark contour lines. Change only these three things:
1. POMMEL: remove the small square stub that sticks out at the far left; the outer edge of the flat iron disc is smooth and round. On the flat face of the disc engrave a plain thin equal-armed cross reaching from rim to rim (simple chiselled lines), so it reads as a forged wheel pommel.
2. SCABBARD: make it longer toward the right, so that its total length is a little longer than the blade above (blade starts at x=545 and ends at x=1460, the scabbard now runs from x=335 to x=1300), with the same width at the mouth and an even straight taper to the small iron tip.
3. The iron tip cap of the scabbard ends in a plain angular point, short and flat, not rounded.
```

Anlage: zweite Runde bearbeitet das Bild der ersten.
