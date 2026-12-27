# holzwaren

Sechs Waren des Tischlers unter `game/assets/modelle/requisiten/holzwaren/`, gebaut am 27.12.2026 von Claude. Vorlagebilder vom Nutzer freigegeben (HW-1 bis HW-5). Die Holzzapfen am Stand sind das vorhandene Modell `innen/props/holzzapfen.glb`.

## Ablauf

1. Vorlagebilder: Codex CLI, Skill imagegen (OpenAI, Modellfassung unbekannt), 1536 × 1024. Anlagen waren eigene Bilder.
2. `tools/modelle/holzwaren/holzform.py`: Formen nach Maß aus Sculta 0.4.7. Wo Bild und Maß abweichen, gilt das Maß.
3. `tools/modelle/holzwaren/holzstreifen.py` und `tools/modelle/schmiedewaren/bau.py --satz=holz` (Blender 5.2): Farbe aus Ausschnitten der Vorlagebilder, Rauheit und Metall, Verschattung gerechnet als Eckfarbe, Export mit Fernstufe.

Keine Modell-KI, keine fremden Netze. Die Vorlagebilder selbst liegen nicht im Repository.

## Prompts

### Schrank, Runde 1

```text
$imagegen A free-standing painted gothic cupboard, closed, standing upright, three-quarter view from front left. Height 162 cm, width 92 cm, depth 48 cm. Oak frame of upright boards, two tall doors, a plain projecting top board with a small carved row of pointed arches below it, a plain base with two low arched cut-outs forming the feet. Painted with matt distemper: doors and sides muted dark green, frame and top rail muted brick red, paint thin and slightly worn so that oak grain shows at the edges; each door has one simple stencilled leaf tendril in off-white. Each door hangs on two long forged iron strap hinges with split leaf ends; one iron lock plate and one iron ring pull. No glass, no drawers, no writing.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Schrank, Runde 2

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, same colours, same plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
Make the cupboard clearly taller and slimmer: the front is 92 cm wide and 162 cm high (width to height 0.57), so a person of 1.80 m could just look over it. Doors tall and narrow, everything else as it is: the same carved arch row, paint, tendrils (three to four leaves each, stretched over the taller door), two long strap hinges per door, lock plate and ring. Whole cupboard with feet and top board fully visible with margin at top and bottom.
```

### Truhe, Runde 1

```text
$imagegen A plain oak travelling and clothes chest, closed, three-quarter view from front left and slightly above. Width 90 cm, depth 48 cm, height 56 cm. Flat lid of two thick boards; front and sides of broad boards joined into four corner posts that run down as short plain feet; joints fixed with visible wooden pegs. Exactly two flat wrought-iron straps run from the back over the lid and down the front; one simple iron lock plate with a keyhole and hasp in the middle of the front; one iron ring handle on the visible side. Hand-forged round nail heads. No carving, no gold, no paint.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Truhe, Runde 2

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, same colours, same plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
The lid must be able to open. The two iron straps on the lid run from the back to the front edge of the lid and END there, bent down only over the thickness of the lid. On the front of the chest below, separated by a clearly visible dark gap along the lid joint, two separate flat vertical iron straps of the same width run in the same line down to the bottom board. The hasp in the middle is the only iron part that crosses the joint. Also make the chest body taller, so that total height to width of the front is 56 to 90.
```

### Prunktruhe

```text
$imagegen A small precious display chest, closed, three-quarter view from front left and slightly above. Width 62 cm, depth 38 cm, height 42 cm. Dark reddish-brown polished walnut with a soft satin wax sheen, gently domed lid, short plain feet. On the front a shallow carved row of narrow gothic pointed arches with simple tracery. Two broad bands and the corner mounts of wrought iron, GILDED, with chased leaf tendrils, warm muted gold with worn dark edges; a gilded lock plate in the shape of a simple quatrefoil with keyhole and hasp; one gilded drop handle on the visible side. Clearly richer than an ordinary chest but sober, not baroque, no jewels, no figures.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Schemel, Runde 1

```text
$imagegen A small three-legged workshop stool standing upright, three-quarter view from slightly above. Total height 45 cm. Round seat of one solid plank, 34 cm across and 4.5 cm thick, edge slightly rounded and a little uneven. Three octagonal tapered legs, shaved with a drawknife, splayed outwards, set into bored holes through the seat; on the seat surface the three round leg ends are visible, each spread by a small wooden wedge. No stretchers, no nails, no iron, no metal at all. Plain light oak and ash wood, matt.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Schemel, Runde 2

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, same colours, same plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
The three round leg ends in the seat must not look like slotted screw heads. Each leg end is an octagonal piece of the SAME pale wood as the legs, showing end-grain rings, flush with the seat; each is split by one slim pale oak wedge that runs across its FULL width from edge to edge, slightly irregular, hand cut, only a little darker than the leg, no reddish colour, no groove. Each wedge stands across the grain of the seat, at slightly different angles.
```

### Gehstock, Runde 1

```text
$imagegen A sturdy walking stick lying diagonally, handle at upper left, seen from slightly above. Total length 92 cm. One straight peeled hazel or ash stem, 2.6 cm thick, slightly irregular with a few small knots, tapering a little towards the plain blunt lower end. At the top a short cross grip like a small crutch: a gently curved horizontal wooden bar 13 cm long and 3 cm thick, smoothly rounded for the palm, sitting at a right angle on the stem, joined by a mortise with a small visible wooden wedge on top. All wood, oiled warm brown, no iron, no knob, no ball, no carving.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```

### Gehstock, Runde 2

```text
$imagegen Edit the attached painting and return exactly one image, landscape 1536x1024: the SAME object, same painterly brushwork, same colours, same plain background, complete with margin all around, no people, no writing, no modern parts. Change only this:
The small wooden wedge must not stick out of the top of the cross grip. Instead the stem end passes through the grip and is cut off FLUSH with its rounded upper side: one sees only a small oval of end grain with a thin flush wedge line. The grip is smooth and comfortable for the palm, 13 cm long, gently curved.
```

### Armbrust

```text
$imagegen A light hunting crossbow lying flat, seen from above at three-quarter view, stirrup at upper left, whole weapon visible. Total length 78 cm including stirrup, bow span 66 cm. Straight slim tiller of pale fruitwood 72 cm long and about 4.5 cm deep, simply rounded, without shoulder stock. The BOW is a strong wooden bow of yew, reddish heart and pale sapwood visible, NOT steel, D-shaped section, tapering to the nocks, bound to the front of the tiller by a thick criss-cross lashing of hemp cord. Small forged iron stirrup at the front, bound with the same cord. Thick twisted hemp string, strung but not drawn, resting straight between the two bow tips, passing over the top of the tiller. Round nut of pale antler set in the tiller; below the tiller one long simple curved iron release lever running back parallel to the tiller. No bolt, no sight, no pistol grip, no trigger guard, no decoration.
Fine craftsmanship of the Rhineland around 1400: every part is hand-made, with small irregularities and light signs of use, but it is new merchandise for sale. Rich believable detail, tool marks, real joinery.
Style: painterly realism, hand-painted concept art for a 3D game (mood of Arcane and Dishonored), same brushwork as the attached market stall painting (attachment 1 is ONLY the reference for brushwork, softness and muted warm colour, do NOT paint the stall): visible soft opaque brush planes, realistic, very slightly exaggerated shapes, soft painted light, crevices and joints darker, edges a little lighter, no hard mirror highlights, no dark contour lines, no photo, no woodcut, no pixel art.
Exactly one image, landscape 1536x1024. Only the described object, complete and fully visible with margin all around, on a plain light warm-grey painted background with a soft contact shadow. No people, no hands, no table, no writing, no letters, no numbers, no coat of arms, no modern parts (no screws, no machine threads, no plywood, no varnish shine).
```
