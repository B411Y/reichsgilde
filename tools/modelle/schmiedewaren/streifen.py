"""Schmiedewaren: welche Stücke der Vorlagebilder in das Farbbild jeder Ware kommen.

Ein Streifen: name: (Art, Breite, Höhe im Farbbild, Punkte ..., Zusätze)
  'schienen'  obere Kante, untere Kante (je eine Punktliste im Vorlagebild), wird gerade gezogen
  'mitte'     Mittellinie und halbe Breite
Zusätze: rand = Einzug von den Kanten, gleich = wie stark der gemalte Licht-Schatten-Verlauf quer ausgeglichen wird,
         gold = gemaltes Gold bis zu diesem Anteil der Breite entfernen (Draht und Kreuz sind echte Formen), glanz = wie stark gemalte Glanzlichter gestaucht werden, ton = Goldton auch in die Schatten ziehen, sym = einseitiges Licht quer zum Draht ausgleichen, hell = Aufhellung, grau = Entfärbung (Silber), spiegel = nach unten gespiegelt verdoppelt, metall/rau = Stoffwerte.
"""
E = dict(metall=.35, rau=.55)
G = dict(metall=.45, rau=.42, glanz=.65)
S = dict(metall=.25, rau=.42, grau=.6, hell=1.4, glanz=.7)
H = dict(metall=0, rau=.75)


def V(a, b, c, d): return ([a, b], [d, c])      # Viereck: links oben, rechts oben, rechts unten, links unten


STREIFEN = {
'prunkschwert': {
    'klinge': ('schienen', 1016, 96, [(382, 450), (760, 458), (1190, 472), (1400, 485), (1490, 492)], [(382, 534), (760, 526), (1190, 514), (1400, 501), (1490, 494)], dict(E, rand=.02, gold=.085)),
    'klinge_gold': ('schienen', 216, 168, *V((380, 450), (489, 451), (489, 534), (380, 534)), dict(G)),
    'griff': ('schienen', 352, 96, [(171, 473), (343, 465)], [(171, 511), (343, 519)], dict(H, rand=.04, gleich=.5, gold=1)),
    'gold_g': ('schienen', 336, 72, [(388, 494), (383, 474), (377, 455), (376, 430), (380, 408), (387, 386), (400, 372), (404, 356), (412, 336)], [(358, 494), (357, 470), (358, 440), (362, 418), (369, 400), (377, 386), (379, 366), (386, 354), (408, 333)], dict(G, sym=1, rand=.05, gleich=.3)),
    'gold': ('schienen', 160, 72, [(375, 440), (381, 402)], [(359, 436), (369, 402)], dict(G, rand=.03, gleich=.4)),
    'knauf': ('schienen', 224, 224, *V((60, 438), (161, 438), (161, 547), (60, 547)), dict(G, rund=1)),
},
'dolch': {
    'klinge': ('schienen', 1016, 96, [(548, 297), (1300, 324), (1455, 338)], [(548, 379), (1300, 351), (1455, 339)], dict(E, rand=.04, sym=1, glanz=.5, grau=.75, hell=1.08)),
    'griff': ('schienen', 480, 120, [(230, 297), (518, 296)], [(230, 382), (518, 382)], dict(H, rand=.03, gleich=.4, sym=1)),
    'quer': ('schienen', 480, 48, [(522, 182), (522, 486)], [(543, 182), (543, 486)], dict(E, rand=.05, glanz=.2, grau=.8, hell=1.14)),
    'knauf': ('schienen', 224, 224, *V((105, 270), (229, 270), (229, 410), (105, 410)), dict(E, rund=1, glanz=.2, grau=.8, hell=1.14)),
    'leder': ('schienen', 1016, 112, [(376, 632), (600, 636), (1288, 667)], [(376, 738), (600, 733), (1288, 704)], dict(H, rand=.05, gleich=.4)),
    'mund': ('schienen', 96, 120, *V((335, 626), (371, 626), (371, 743), (335, 743)), dict(E, rand=.06, glanz=.2, grau=.8, hell=1.14)),
    'spitze': ('schienen', 160, 80, [(1294, 668), (1333, 674), (1361, 686)], [(1294, 705), (1333, 701), (1361, 687)], dict(E, rand=.06, glanz=.2, grau=.8, hell=1.14)),
},
'schmiedehammer': {
    'oben': ('schienen', 320, 200, [(70, 371), (125, 319), (158, 285), (172, 250)], [(178, 412), (222, 350), (262, 290), (272, 264)], dict(E, rand=.05, gleich=.4)),
    'finne': ('schienen', 320, 160, [(345, 112), (380, 92), (450, 66), (520, 44)], [(402, 150), (428, 125), (490, 82), (531, 47)], dict(E, rand=.05, gleich=.3)),
    'bahn': ('schienen', 160, 160, *V((66, 394), (166, 434), (170, 528), (66, 484)), dict(E, hell=1.12)),
    'eisen': ('schienen', 200, 140, [(75, 370), (125, 321)], [(176, 408), (220, 350)], dict(E, rand=.05, gleich=.4)),
    'stiel': ('schienen', 1016, 176, [(392, 280), (530, 353), (640, 408), (780, 490), (900, 568), (1040, 642), (1160, 692), (1300, 750), (1440, 818)], [(328, 368), (430, 422), (560, 487), (690, 582), (800, 647), (960, 737), (1100, 817), (1240, 892), (1380, 958)], dict(H, rand=.10, gleich=.5)),
    'stirn': ('schienen', 120, 120, *V((1405, 865), (1450, 842), (1450, 912), (1400, 945)), dict(H)),
},
'schmiedezange': {
    'stange': ('schienen', 1016, 112, [(478, 345), (520, 398), (600, 455), (700, 519), (830, 592), (1000, 690), (1180, 789), (1318, 880)], [(385, 355), (440, 425), (520, 480), (640, 562), (780, 648), (940, 742), (1130, 852), (1300, 928)], dict(E, rand=.08, gleich=.55)),
    'bogen': ('schienen', 480, 120, [(180, 215), (205, 246), (245, 264), (300, 264), (345, 254)], [(110, 222), (165, 290), (230, 328), (300, 324), (345, 320)], dict(E, rand=.08, gleich=.5)),
    'backen': ('schienen', 200, 64, *V((74, 137), (176, 190), (160, 213), (64, 153)), dict(S)),
    'niet': ('schienen', 96, 96, *V((362, 246), (424, 246), (424, 307), (362, 307)), dict(E, rund=1)),
    'kugel': ('schienen', 112, 112, *V((1310, 886), (1386, 886), (1386, 961), (1310, 961)), dict(E, rund=1)),
},
'loeffelbohrer': {
    'griff': ('schienen', 640, 176, [(512, 80), (520, 60), (545, 36), (572, 32), (600, 40), (612, 50), (655, 71), (725, 84), (780, 109), (850, 135), (870, 134), (905, 131)], [(514, 112), (522, 130), (532, 144), (552, 150), (575, 150), (600, 152), (690, 198), (740, 212), (800, 219), (835, 240), (855, 255), (880, 272)], dict(H, rand=.03, gleich=.45)),
    'vierkant': ('schienen', 320, 64, *V((915, 224), (780, 398), (814, 410), (944, 230)), dict(E, rand=.08)),
    'vierkant_s': ('schienen', 320, 64, *V((950, 236), (822, 412), (822, 440), (945, 268)), dict(E, rand=.12, hell=1.15)),
    'rund': ('schienen', 480, 80, [(764, 412), (757, 440), (690, 527), (612, 640), (588, 668)], [(812, 420), (800, 452), (730, 543), (650, 657), (622, 696)], dict(E, rand=.08, gleich=.4)),
    'loeffel': ('schienen', 400, 160, [(560, 708), (508, 722), (440, 806), (385, 875), (366, 925), (370, 962)], [(568, 708), (582, 745), (530, 832), (470, 915), (425, 952), (376, 966)], dict(E, rand=.02)),
    'platte': ('schienen', 112, 64, *V((934, 126), (1002, 126), (1012, 146), (936, 138)), dict(E, rand=.05)),
    'eisen': ('schienen', 112, 64, *V((900, 250), (820, 352), (846, 364), (926, 262)), dict(E, rand=.05)),
},
'silberringe': {
    'front': ('schienen', 760, 104, *V((350, 848), (1180, 848), (1172, 960), (356, 960)), dict(H, hell=1.25)),
    'rahmen': ('schienen', 760, 40, *V((352, 806), (1178, 806), (1190, 830), (344, 830)), dict(H)),
    'filz': ('schienen', 480, 200, *V((436, 92), (1064, 92), (1062, 238), (440, 238)), dict(H, rau=.95, hell=1.45, spiegel=1)),
    'pergament': ('schienen', 184, 72, *V((503, 692), (600, 692), (600, 736), (503, 736)), dict(H)),
    'spirale': ('schienen', 160, 96, *V((478, 738), (622, 738), (622, 800), (478, 800)), dict(H, rund=1)),
    'rolle_fern': ('schienen', 64, 184, *V((500, 372), (628, 372), (622, 735), (478, 735)), dict(H)),
    'ring_glatt': ('schienen', 256, 40, [(916, 700), (937, 673), (965, 657), (990, 651), (1020, 656), (1048, 674), (1064, 700)], [(920, 722), (937, 695), (965, 676), (990, 670), (1020, 675), (1046, 696), (1064, 720)], dict(S, sym=1, rand=.05, hell=1.7)),
    'ring_seil': ('schienen', 256, 48, [(696, 455), (706, 428), (724, 410), (745, 399), (768, 396), (792, 400), (815, 415), (832, 438), (840, 460)], [(699, 472), (712, 444), (730, 426), (748, 416), (768, 412), (790, 416), (810, 429), (827, 450), (838, 474)], dict(S, sym=1, hell=1.7)),
    'ring_lilie': ('schienen', 320, 96, [(696, 500), (712, 480), (740, 466), (768, 462), (800, 467), (828, 481), (844, 505)], [(699, 565), (715, 534), (742, 516), (768, 511), (798, 516), (826, 534), (844, 562)], dict(S, sym=1, rand=.02, hell=1.7)),
    'haende': ('schienen', 200, 96, *V((503, 634), (603, 634), (603, 679), (503, 679)), dict(S, hell=1.7)),
    'stein': ('schienen', 80, 80, *V((754, 635), (794, 635), (794, 675), (754, 675)), dict(S, rund=1, rau=.3, grau=0, glanz=0, hell=1.05)),
    'band': ('schienen', 96, 96, *V((519, 288), (563, 288), (563, 340), (519, 340)), dict(E)),
},
'silberkette': {
    'silber': ('mitte', 480, 48, [(676, 84), (682, 77), (695, 74), (715, 81), (740, 98), (765, 107), (790, 104), (815, 95)], 4.6, dict(S, sym=1, hell=1.25)),
    'scheibe': ('schienen', 224, 224, *V((701, 805), (831, 805), (831, 936), (701, 936)), dict(S, rund=1, hell=1.12)),
    'kette_fern': ('mitte', 480, 40, [(390, 676), (465, 699), (545, 720), (625, 737), (700, 749)], 11, dict(S, sym=1, hell=1.75)),
},
'goldkette': {
    'gold': ('mitte', 400, 56, [(738, 51), (760, 53), (795, 43), (820, 46), (832, 60)], 5.5, dict(G, sym=1, ton=.6, hell=1.3)),
    'strang': ('mitte', 256, 64, [(700, 567), (680, 566), (660, 574), (645, 588), (634, 603), (620, 618), (600, 631), (580, 639)], 11.5, dict(G, sym=1, glanz=.5, ton=.6, hell=1.5)),
    'anhaenger': ('schienen', 320, 320, *V((663, 779), (862, 779), (862, 966), (663, 966)), dict(G, rund=1, ton=.5, hell=1.3)),
    'huelse': ('schienen', 64, 96, *V((675, 50), (701, 50), (701, 98), (675, 98)), dict(G)),
    'kette_fern': ('schienen', 480, 96, [(425, 505), (505, 520), (590, 540), (690, 562)], [(425, 598), (505, 630), (590, 650), (690, 652)], dict(G, sym=1, ton=.5, hell=1.35)),
},
}
VORLAGE = {'dolch': 'dolch_2', 'schmiedehammer': 'hammer', 'schmiedezange': 'zange'}
