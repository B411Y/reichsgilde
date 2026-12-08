# Prompts: Tripo-Möbel der Stube Mensch S1 (08.12.2026)

Aufrufe von `tripo_text_to_model` im Abo des Nutzers (Tripo-AGB, Prüfung 26.11.2026; Pre-Generated AI), Modell HD v3.1-20260211, Dreiecke, `face_limit` 20000,
`geometry_quality` standard, Textur standard (2K), `pbr` aus, `delight` an. In den Modellen steht der Text unverändert wie gesendet; verwendet wurden:

| Teil im Spiel | Datei (tools/modelle/moebel/quellen/) | Wurf | Task-ID |
|---|---|---|---|
| Truhe (Gegenstand_Truhe) | truhe_v2.glb | 2 | 01a253e5-c2f3-7bcd-b840-51b9155eaa58 |
| Tisch (Tisch_Tripo) | tisch_v1.glb | 1 | 01a253e2-1e9f-7b4e-8f9e-2d98f15a26ef |
| Bank (Bank_Tripo) | bank_v1.glb | 1 | 01a253e2-21a1-7eec-a07d-2217796f7900 |
| Kessel mit Lagerfeuer (Lagerfeuer_Tripo) | kessel_v1.glb | 1 | 01a253e2-24ad-7737-ab04-3b762c9fc2e1 |

Die übrigen Aufrufe (Truhe Wurf 1, Tisch und Bank Wurf 2) sind verworfen und nicht im Spiel. Nachbearbeitung der Rohmodelle (Blender, auf 5.000 bzw. 6.000
Dreiecke verkleinert, Maße gesetzt) steht in tools/modelle/moebel/ nicht, sie geschah im Arbeitsordner der Möbel-Probe; die vier GLB sind die fertigen Quelldateien
(SHA256 in docs/assets/protokoll.csv, Bemerkung). Die Eichentextur macht tools/modelle/moebel/moebel_texturen.py.

# Prompts Möbel K1 – Wurf 1 (wörtlich gesendet)

## Truhe w1
Prompt: A medieval oak chest (Stollentruhe) from around 1400 for a simple burgher's room. Box of straight, clean, planed oak boards, four tall square corner stiles that continue down as short legs and lift the chest off the floor, flat hinged lid, wrought iron bands across the lid and down the front, simple iron lock plate. Well-made straight carpentry, even surfaces, painterly realism, single object.
Negativ: warped wood, crooked boards, uneven planks, rough logs, curved lid, domed lid, pirate treasure chest, gold, gems, ornate carvings, fantasy, cartoon, modern furniture

## Tisch w1
Prompt: A medieval plank table (Bohlentisch) from around 1400 for a simple burgher's room. Long rectangular top made of thick, straight, clean planed oak planks, about twice as long as wide, standing on two sturdy board trestle legs joined by one straight stretcher beam. Well-made straight carpentry, even surfaces, painterly realism, single object.
Negativ: warped wood, crooked planks, uneven top, rough logs, round table, carved ornaments, metal legs, modern furniture, fantasy, cartoon, chairs, tablecloth, objects on table

## Bank w1
Prompt: A simple medieval wooden bench from around 1400 for a burgher's room. One long, narrow, straight oak plank as seat, standing on two flat board legs at the ends joined by a straight stretcher beam, no backrest. Clean planed straight wood, well-made carpentry, painterly realism, single object.
Negativ: warped wood, crooked plank, rough log bench, backrest, armrest, cushion, carved ornaments, metal, modern furniture, park bench, fantasy, cartoon

## Kessel w1
Prompt: A medieval open cooking fire from around 1400: a black iron cauldron hanging on an iron chain from a tripod of three straight wooden poles tied at the top, above a small fire of split logs inside a round ring of grey fieldstones. Everything on one small round base, painterly realism, single object.
Negativ: stove, oven, brick oven, hearth with chimney, fireplace wall, modern grill, barbecue, gas burner, witch, fantasy, cartoon, people

# Wurf 2 (Truhe, Tisch, Bank; Grund: w1 Holz krumm/wellige Kanten)

## Truhe w2
Prompt: A late medieval German stile chest (Stollentruhe), around 1400, low and wide: about twice as wide as deep, a bit taller than deep. Dark brown aged oak, perfectly straight sawn and planed boards with crisp straight edges, flat lid made of one smooth board with straight edges, four square corner posts reaching to the floor as short feet. Three flat wrought iron straps over the lid running down the front, iron hasp and lock plate in the middle. Clean precise joinery, painterly realism, single object.
Negativ: warped wood, crooked boards, wavy edges, live edge, uneven lid, cracked planks, rough rustic logs, curved or domed lid, pirate treasure chest, gold, gems, carvings, cartoon, toy, fantasy, modern

## Tisch w2
Prompt: A late medieval plank table (Bohlentisch), around 1400, for a simple burgher's room: rectangular top 1.6 m long and 0.8 m wide made of three thick, perfectly straight, planed oak planks with crisp straight edges and square corners, resting on two straight, flat, rectangular board legs at the ends, joined low by one straight square stretcher beam with wedged tenons. Dark brown aged oak, clean precise carpentry, painterly realism, single object.
Negativ: warped wood, crooked legs, curved legs, wavy edges, live edge, uneven top, rough branches, X-legs, rustic logs, carvings, round table, tablecloth, objects on table, chairs, cartoon, fantasy, modern

## Bank w2
Prompt: A late medieval plank bench, around 1400, for a simple burgher's room: seat of one long, narrow, perfectly straight planed oak board, 1.6 m long and 0.3 m deep, with crisp straight edges and square ends, standing on two straight flat rectangular board legs with a small notch at the bottom, joined by one straight square stretcher. No backrest. Dark brown aged oak, clean precise carpentry, painterly realism, single object.
Negativ: warped wood, crooked legs, curved legs, wavy edges, live edge, rough log, backrest, armrest, cushion, carvings, metal, park bench, cartoon, fantasy, modern


# Weitere Möbel (M10, 08.12.2026)

Gleiche Einstellungen wie oben. Verwendet: Wandbrett (wandbrett_v1, Wurf 1, 01a25716-07f1-7955-947f-758ad10d0e95), Fass (fass_v1, Wurf 1, 01a25716-0ac7-7b1c-ae82-32fac5f0cc72),
Eimer (eimer_v2, Wurf 1, 01a25716-0d94-7552-9e3f-f87c839cd639), Wiege (wiege_v1, Wurf 2, 01a2571b-5cbd-796b-9567-53d28b72fbc2), Mehlkiste (mehlkiste_v1, Wurf 1,
01a25716-5104-7bc0-8032-710e9ffde3a0), Kienspanhalter (kienspanhalter_v1, Wurf 1, 01a25716-53e1-7cd3-803a-5aefb17f1371), Holzkorb (holzkorb_v7, Wurf 3,
01a2574b-83f4-7eb4-b17e-84654c05646c), Butterfass (butterfass_v1, Wurf 1, 01a2574b-870a-74f5-9fb8-85b538fb068a).

## Prompts Wurf 1 und 2 (P5)

# Prompts Möbel P5 – Wurf 1 (wörtlich gesendet)

Freigabe Nutzer (über TL, wörtlich): „Mach P1, P2 und P5“. Rahmen P5 höchstens 800 Credits (8 Teile × 2 Würfe × 50).
Alle: tripo_text_to_model, HD v3.1-20260211, Dreiecke, face_limit 20000, geometry_quality standard, Textur standard (2K), pbr aus, delight an.

## Wandbrett w1
Prompt: A late medieval wall shelf, around 1400, for a simple burgher's room: one straight planed oak board about 1.2 m long and 0.25 m deep resting on two straight wooden brackets, with a flat back board for hanging on a wall. On the shelf: a few turned wooden bowls, two simple brown glazed clay jugs, a stack of wooden plates and two pewter plates leaning against the back. Medium dark brown aged oak, crisp straight edges, clean precise carpentry, painterly realism, single object.
Negativ: warped wood, crooked boards, wavy edges, live edge, rough logs, carvings, glass, porcelain, modern dishes, metal brackets, cartoon, toy, fantasy, modern

## Fass w1
Prompt: A late medieval oak barrel, around 1400, standing upright: about 0.9 m tall and 0.6 m in diameter, made of straight, evenly fitted oak staves with a gentle belly, held by four bands of split willow hoops and two flat wrought iron hoops, flat round lid of oak boards with a small bung hole. Medium dark brown aged oak, clean precise cooperage, painterly realism, single object.
Negativ: warped staves, broken barrel, gaps, rough logs, wine rack, tap, modern steel barrel, plastic, painted, carvings, cartoon, toy, fantasy, modern

## Eimer w1
Prompt: A late medieval wooden water bucket, around 1400: about 0.35 m tall and 0.3 m in diameter, slightly tapered, made of straight, evenly fitted oak staves held by two wrought iron hoops, two taller staves with holes carrying a straight wooden carrying bar, filled with water to two thirds. Medium dark brown aged oak, clean precise cooperage, painterly realism, single object.
Negativ: warped staves, broken bucket, gaps, metal bucket, plastic, rope handle, modern, carvings, cartoon, toy, fantasy

## Wiege w1
Prompt: A late medieval wooden baby cradle, around 1400, for a simple burgher's room: a low open box about 0.9 m long, 0.45 m wide and 0.45 m high, made of straight planed oak boards with crisp straight edges, standing on two curved rockers at the ends, square corner posts with small round knobs, a folded linen blanket and a small straw pillow inside. Medium dark brown aged oak, clean precise carpentry, painterly realism, single object.
Negativ: warped wood, crooked boards, wavy edges, rough logs, canopy, hanging cradle, baby, modern crib, bars, painted, carvings, cartoon, toy, fantasy

## Spinnrocken w1
Prompt: A late medieval standing distaff for spinning wool, around 1400: a straight upright wooden pole about 1.3 m tall set into a small flat wooden foot board, a loose bundle of raw sheep's wool tied to the top with a ribbon, a hand spindle with a round stone whorl and some spun yarn hanging from the wool. Medium dark brown aged oak, clean straight turned wood, painterly realism, single object.
Negativ: spinning wheel, chair, person, hands, crooked stick, rough branch, modern, metal, carvings, cartoon, toy, fantasy

## Holzkorb w1
Prompt: A late medieval firewood basket, around 1400: a sturdy oval basket woven from brown willow rods, about 0.6 m long, 0.4 m wide and 0.35 m high, with two woven handles, filled with neatly stacked split oak and beech logs about 0.4 m long, some bark visible. Painterly realism, single object.
Negativ: fire, flames, smoke, metal basket, plastic, modern log holder, loose logs on the ground, cartoon, toy, fantasy

## Mehlkiste w1
Prompt: A late medieval flour bin (Mehlkiste), around 1400, for a simple burgher's room: a sturdy closed box about 0.9 m wide, 0.5 m deep and 0.7 m high, made of straight planed oak boards with crisp straight edges, four square corner stiles as short feet, a flat hinged lid of one board with two wrought iron hinges, a little white flour dust on the lid edge. Medium dark brown aged oak, clean precise carpentry, painterly realism, single object.
Negativ: warped wood, crooked boards, wavy edges, rough logs, domed lid, treasure chest, gold, lock, carvings, cartoon, toy, fantasy, modern

## Kienspanhalter w1
Prompt: A late medieval pine splint holder (Kienspanhalter), around 1400: a straight wooden pole about 1.2 m tall standing on a sturdy wooden tripod foot, at the top a small wrought iron clamp with a forked jaw holding one thin unlit resinous pine splint at a slant, a small flat iron dish below to catch embers. Medium dark brown aged oak and black wrought iron, clean straight work, painterly realism, single object.
Negativ: fire, flame, smoke, candle, oil lamp, lantern, torch, modern lamp, crooked stick, rough branch, carvings, cartoon, toy, fantasy

# Wurf 2

## Wiege w2
Prompt: A late medieval rocking cradle for a baby, around 1400: an open wooden box about 0.9 m long, 0.45 m wide and 0.45 m high with slightly flared sides, made of straight planed oak boards with crisp straight edges, the two short end boards extend down into two clearly visible half-moon shaped rocking runners curved underneath, so the cradle can rock from side to side. Inside: a folded cream linen blanket and a small straw-filled pillow. Medium dark brown aged oak, clean precise carpentry, painterly realism, single object.
Negativ: flat feet, sled runners, legs, wheels, warped wood, crooked boards, rough logs, canopy, hanging cradle, baby, modern crib, bars, empty box, painted, carvings, cartoon, toy, fantasy

## Spinnrocken w2
Prompt: A late medieval floor distaff (Spinnrocken), around 1400: one straight round wooden staff about 1.3 m tall standing upright in a low, heavy, square wooden foot block. The upper third of the staff is wrapped with a large, fluffy, cone-shaped bundle of raw cream sheep's wool, bound with a red ribbon spiralling around it. A thin wooden hand spindle with a round grey stone whorl hangs on a fine woollen thread from the wool. No crossbar. Medium dark brown aged oak, clean straight turned wood, painterly realism, single object.
Negativ: crossbar, cross, coat rack, spinning wheel, chair, person, hands, crooked stick, rough branch, modern, metal, carvings, cartoon, toy, fantasy


## Prompts Nachtrag (Holzkorb Wurf 3, Butterfass)

# Prompts Nachtrag P5b (wörtlich gesendet)

## Holzkorb w3
Prompt: A simple late medieval firewood basket, around 1400: a sturdy, low oval basket about 0.6 m long, 0.4 m wide and 0.35 m high, tightly and densely woven from brown willow rods into a smooth, closed basket wall without gaps or holes, a thick rolled rim and two short solid wrapped handles. Filled with a few neatly stacked large split oak logs, about 0.4 m long, with smooth simple shapes. Compact, solid, simple form, painterly realism, single object.
Negativ: open weave, holes, gaps, loose rods, sticking out twigs, frayed, broken, thin spiky wood, splinters, many small sticks, tall handles, fire, flames, metal basket, plastic, cartoon, toy, fantasy

## Butterfass w1
Prompt: A late medieval upright plunger butter churn (Stoßbutterfass), around 1400, for a simple burgher's room: a tall, slightly tapered wooden churn about 0.8 m high and 0.35 m in diameter at the bottom, made of straight, evenly fitted oak staves held by three flat wrought iron hoops, a round wooden lid with a hole in the middle, and a straight wooden dasher handle standing up through the lid about 0.5 m above it. Medium dark brown aged oak, clean precise cooperage, painterly realism, single object.
Negativ: barrel lying down, crank, wheel, modern churn, metal churn, glass, plastic, warped staves, broken, gaps, rough logs, carvings, painted, person, cartoon, toy, fantasy
