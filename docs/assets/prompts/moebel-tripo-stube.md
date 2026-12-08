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
