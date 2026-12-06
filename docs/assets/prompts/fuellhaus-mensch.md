# Füllhäuser Mensch (Stufe 1): Prompts und Tripo-Aufrufe

Acht eingeschossene Füllhäuser (ein Vollgeschoss plus Dachgeschoss, Stroh- oder Ziegeldach) für die Häuserzeilen, nur Menschen. Erzeugt im Text-zu-Modell-Verfahren von Tripo (HD, Version v3.1-20260211) über das Nutzerkonto, nachbearbeitet in Blender (Außenstelle Grafik-PC, 05.12.2026): drei Stufen der Detailtiefe (LOD0 bis 12.000, LOD1 bis 10.000 Dreiecke, LOD2 ein Kasten mit Dach), Ankerpunkte (Tür, Fenster, Schornstein, Dach), Fenster und Türen per Bildsicht markiert und auf die Netze zurückprojiziert (Material „Fenster“), Umgebungsverdeckung (AO) in Blender Cycles gebacken (eigene PNG je Stufe). Quelle der Dateien: `fuellhaeuser_0512/` (SHA256 geprüft, 48 von 48). Die Prompts und Parameter stehen unten wörtlich, danach die Aufrufe (Task-IDs).

---

# Prompts final (Text->HD), 8 Fuellhaeuser. Wurf 1 = A/N1, Wurf 2 = B/N2, Wurf 3 = C/N2

Parameter: tripo_text_to_model, hd, v3.1-20260211, texture true, standard (2K), pbr false, delight true, geometry_quality detailed, face_limit 20000; idempotency_key fh2-<haus>-<idee>-<nr>.

## f_g4_stroh  (4 m, Giebel zur Gasse, Stroh, First 6.2 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, very steep thick thatched straw roof with deep layered thatch and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 4 m wide and 8 m deep, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, overall proportions width : depth : height = 4 : 8 : 6.2, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tile roof
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, very steep thick thatched straw roof with deep layered thatch and a small overhang, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 4 m wide and 8 m deep, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, ridge height 6.2 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, eaves height 3.8 m, ridge height 6.2 m, footprint 4 m x 8 m, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, thick thatched straw roof with deep layered thatch and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

## f_g4_ziegel  (4 m, Giebel zur Gasse, Ziegel, First 6.2 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, steep roof of red clay roof tiles with visible tile rows and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 4 m wide and 8 m deep, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, overall proportions width : depth : height = 4 : 8 : 6.2, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, thatched roof, straw
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, steep roof of red clay roof tiles with visible tile rows and a small overhang, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 4 m wide and 8 m deep, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, ridge height 6.2 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, gable end facing the front: the narrow 4 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, eaves height 3.8 m, ridge height 6.2 m, footprint 4 m x 8 m, very narrow long house, the footprint is only half as wide as it is deep, narrow slender rectangular plan, steep roof of red clay roof tiles with visible tile rows and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

## f_g6_stroh  (6 m, Giebel zur Gasse, Stroh, First 7.4 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, very steep thick thatched straw roof with deep layered thatch and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, gable end facing the front: the narrow 6 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 6 m wide and 8 m deep, overall proportions width : depth : height = 6 : 8 : 7.4, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tile roof
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, very steep thick thatched straw roof with deep layered thatch and a small overhang, gable end facing the front: the narrow 6 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 6 m wide and 8 m deep, ridge height 7.4 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, gable end facing the front: the narrow 6 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, eaves height 3.8 m, ridge height 7.4 m, footprint 6 m x 8 m, thick thatched straw roof with deep layered thatch and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

## f_t6_ziegel  (6 m, Traufe zur Gasse, Ziegel, First 7.8 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, steep roof of red clay roof tiles with visible tile rows and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, footprint 6 m wide and 8 m deep, overall proportions width : depth : height = 6 : 8 : 7.8, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, thatched roof, straw
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, steep roof of red clay roof tiles with visible tile rows and a small overhang, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, footprint 6 m wide and 8 m deep, ridge height 7.8 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, eaves height 3.8 m, ridge height 7.8 m, footprint 6 m x 8 m, steep roof of red clay roof tiles with visible tile rows and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

## f_t6_stroh  (6 m, Traufe zur Gasse, Stroh, First 7.8 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, very steep thick thatched straw roof with deep layered thatch and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, footprint 6 m wide and 8 m deep, overall proportions width : depth : height = 6 : 8 : 7.8, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tile roof
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, very steep thick thatched straw roof with deep layered thatch and a small overhang, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, footprint 6 m wide and 8 m deep, ridge height 7.8 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, long eaves side facing the front: the 6 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 6 m width, the gable ends are the left and right walls, eaves height 3.8 m, ridge height 7.8 m, footprint 6 m x 8 m, thick thatched straw roof with deep layered thatch and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

## f_g8_ziegel  (8 m, Giebel zur Gasse, Ziegel, First 7.8 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, moderately pitched roof of red clay roof tiles with visible tile rows and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, gable end facing the front: the narrow 8 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 8 m wide and 8 m deep, overall proportions width : depth : height = 8 : 8 : 7.8, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, thatched roof, straw
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, moderately pitched roof of red clay roof tiles with visible tile rows and a small overhang, gable end facing the front: the narrow 8 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, footprint 8 m wide and 8 m deep, ridge height 7.8 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, gable end facing the front: the narrow 8 m wide gable wall is the front, the ridge runs from front to back along the 8 m depth, the long eaves sides are the left and right walls, eaves height 3.8 m, ridge height 7.8 m, footprint 8 m x 8 m, moderately pitched roof of red clay roof tiles with visible tile rows and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

## f_t8_stroh  (8 m, Traufe zur Gasse, Stroh, First 7.8 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, very steep thick thatched straw roof with deep layered thatch and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, footprint 8 m wide and 8 m deep, overall proportions width : depth : height = 8 : 8 : 7.8, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tile roof
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, very steep thick thatched straw roof with deep layered thatch and a small overhang, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, footprint 8 m wide and 8 m deep, ridge height 7.8 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, eaves height 3.8 m, ridge height 7.8 m, footprint 8 m x 8 m, thick thatched straw roof with deep layered thatch and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, tile roof
```

## f_t8_ziegel  (8 m, Traufe zur Gasse, Ziegel, First 7.8 m)

**A**  (Negativ N1 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, single-storey cottage with one ground floor and an attic loft in the roof, no upper wall storey, low eaves only about one head higher than the door, steep roof of red clay roof tiles with visible tile rows and a small overhang rising high above the low walls, roof about as tall as the walls and half the building height, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, footprint 8 m wide and 8 m deep, overall proportions width : depth : height = 8 : 8 : 7.8, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, thatched roof, straw
```

**B**  (Negativ N2 + Dachart)

PROMPT:
```
Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, low rustic farmhouse seen as one floor under an enormous gable roof, walls are short, the roof is the dominant shape and starts just above the window heads, steep roof of red clay roof tiles with visible tile rows and a small overhang, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, footprint 8 m wide and 8 m deep, ridge height 7.8 m, eaves height 3.8 m, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

**C**  (Negativ N2 + Dachart)

PROMPT:
```
ONE FLOOR WITH ATTIC ONLY. Medieval German half-timbered village house, Holy Roman Empire, late 15th century, single building, simple plain game asset with strong surface texture and sculpted thatch or tile detail, cream lime plaster walls with dark oak timber frame, stone plinth of fieldstones, wooden door, shuttered windows, small stone chimney on the ridge, standing on flat ground, long eaves side facing the front: the 8 m wide eaves wall is the front, the ridge runs parallel to the front wall along the 8 m width, the gable ends are the left and right walls, eaves height 3.8 m, ridge height 7.8 m, footprint 8 m x 8 m, steep roof of red clay roof tiles with visible tile rows and a small overhang, attic windows only in the gable or roof, no garden, no fence, no extra buildings, no neighbours, no people
```
NEGATIV:
```
second floor, two storeys, upper floor with windows, three storeys, tall walls, balcony, overhanging upper floor, tower, dormer in the roof, porch, lean-to, extension, barn, garden, fence, trees, ground plate with grass, stairs, neighbours, people, animals, modern, cartoon, blurry, tall narrow house, townhouse, wall taller than the door by more than one metre, flat roof, hip roof, thatched roof, straw
```

Laengste Zeichenzahl: 1130 (Limit 2000).
---

# CREDITS v2 final - Tripo-Aufrufe fuer die 8 Fuellhaeuser (CREDITS_v2.md = Pilot, bleibt unveraendert). Credits: unbekannt (Antworten nennen keine Zahl).

Alle: tripo_text_to_model, HD v3.1-20260211, Dreiecke, face_limit 20000, geometry_quality detailed, Textur standard (2K), pbr aus, delight an. Prompts/Negativ: prompts_final.md (Wurf 1 = Idee A / N1, Wurf 2 = Idee B / N2, Wurf 3 = Idee C / N2, plus Dachart-Zusatz im Negativ). Nur Modelle, kein Rig, keine Animation.
Hinweis: Der erste Aufruf mit Key `fh2-f_g4_stroh-A-1` lieferte wegen Schluessel-Kollision den schon vorhandenen Pilot-Wurf A (Task 01a24581-..., kein neuer Task); der schmale Wurf lief danach mit Key `fh2-f_g4_stroh-Anarrow-1`.

| Haus | Wurf | Task-ID | Idee/Negativ | Credits |
|---|---|---|---|---|
| f_g4_stroh | A-schmal (1) | 01a245a7-be5a-781e-b2d0-68b421ee63d8 | A (mit "very narrow") / N1 | unbekannt |
| f_g4_ziegel | A (1) | 01a245a7-8ca1-79a0-9bf7-b37df15c5b6f | A (schmal) / N1 | unbekannt |
| f_g6_stroh | A (1) | 01a245a7-920b-7860-a0be-0e858b9ad244 | A / N1 | unbekannt |
| f_t6_ziegel | A (1) | 01a245a7-9529-7a57-ada2-cf72e0d38ad4 | A / N1 | unbekannt |
| f_t6_stroh | A (1) | 01a245a7-97fc-7bd2-abdd-857e6a71c31d | A / N1 | unbekannt |
| f_g8_ziegel | A (1) | 01a245a7-9b1a-78d7-aa00-33f1a3e00191 | A (First 7,8, flacher) / N1 | unbekannt |
| f_t8_stroh | A (1) | 01a245a7-9f1f-7eb4-b2d0-0fe2ee5b2593 | A / N1 | unbekannt |
| f_t8_ziegel | A (1) | 01a245a7-a22c-7484-a504-947549d1dec7 | A / N1 | unbekannt |

Wurf 2 (Idee B / N2 + Dachart):

| Haus | Wurf | Task-ID | Credits |
|---|---|---|---|
| f_g4_stroh | B-schmal (2), Key Bnarrow | 01a245a8-5f50-7dc5-9106-fe0b8306d9b0 | unbekannt |
| f_g4_ziegel | B (2) | 01a245a8-622b-7784-934b-c4eb77bd089b | unbekannt |
| f_g6_stroh | B (2) | 01a245a8-652b-7af3-82c3-b5470f9daf21 | unbekannt |
| f_t6_ziegel | B (2) | 01a245a8-6839-7e17-9783-ca55481afaaa | unbekannt |
| f_t6_stroh | B (2) | 01a245a8-6bc3-7cc1-9c63-ac782e19623b | unbekannt |
| f_g8_ziegel | B (2) | 01a245a8-6e9a-7bda-94e7-31c5367057dd | unbekannt |
| f_t8_stroh | B (2) | 01a245a8-71b6-7ca0-8354-770e10e4a55d | unbekannt |
| f_t8_ziegel | B (2) | 01a245a8-74cd-7230-a6a2-bfed4c44e607 | unbekannt |

Wurf 3 (Idee C bzw. E fuer T6 / N2 + Dachart; E = "Haus tiefer als breit, kurzer First" fuer die T6-Haeuser, weil Wurf A und B zu breit kamen):

| Haus | Wurf | Task-ID | Credits |
|---|---|---|---|
| f_g4_stroh | C-schmal (3), Key Cnarrow | 01a245ae-fdec-76e7-b74b-45fb1210fa8c | unbekannt |
| f_g4_ziegel | C (3) | 01a245af-00b7-7ecb-a668-c88558844ddc | unbekannt |
| f_t6_ziegel | E (3) | 01a245af-0384-73f4-979e-3ad47ae01872 | unbekannt |
| f_t6_stroh | E (3) | 01a245af-064a-7d34-89a6-ada1e1061752 | unbekannt |
| f_t8_ziegel | C (3) | 01a245af-0943-7031-acae-06afc0ed88cc | unbekannt |

Wuerfe f_g6_stroh, f_g8_ziegel, f_t8_stroh: kein dritter Wurf noetig (g8 B und g6 A bzw. t8 A passen).
