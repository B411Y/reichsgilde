"""Arzneiwaren: welcher Ausschnitt der Vorlagebilder auf welches Teil kommt (Bildpunkte im Bild 1536 x 1024), dazu Rauheit und Metall.

RAND gibt für jedes Gefäß den Umriss im Bild von unten nach oben: (Höhe in cm, y, x links, x rechts). arzneiform.py nimmt davon auch den Halbmesser.
Glas ist deckend gemalt: Durchsichtiges kostet zusätzliche Schichten und ist am Stand nicht zu erkennen.
"""
import math
from math import cos, sin

VORLAGE = {w: 'ware_'+w for w in ('farbe', 'kraeuterschnaps', 'heilsalbe', 'rosenwasser', 'gegengift', 'theriak', 'zinnober')}


def V(a, b, c, d): return ([a, b], [d, c])      # Viereck: links oben, rechts oben, rechts unten, links unten
def umriss(unten, je_cm, Z): return [((unten-y)/je_cm, y, a, b) for y, a, b in Z]


RAND = {
    'farbe': [(z, y, a, b) for z, y, a, b in ((0, 818, 600, 890), (1.2, 785, 565, 925), (2.2, 750, 555, 935), (4.2, 690, 495, 992), (6.2, 610, 453, 1033), (7.6, 540, 442, 1044), (9.4, 480, 446, 1040), (11.4, 436, 470, 1020))],
    'kraeuterschnaps': umriss(970, 38.8, ((955, 602, 893), (928, 604, 890), (902, 607, 886), (850, 555, 940), (800, 525, 966), (750, 512, 980), (700, 508, 985), (650, 516, 980), (600, 530, 967), (550, 549, 945), (500, 575, 922), (450, 606, 890), (400, 636, 860), (350, 661, 842), (300, 674, 830), (255, 684, 820))),
    'rosenwasser': umriss(948, 40.9, ((938, 645, 878), (906, 638, 887), (888, 644, 882), (850, 614, 908), (800, 589, 936), (745, 579, 944), (700, 586, 937), (650, 609, 912), (600, 648, 872), (550, 690, 835), (500, 712, 815), (450, 722, 808), (400, 723, 806), (350, 718, 797), (300, 716, 794), (250, 716, 800), (215, 717, 803))),
    'gegengift': umriss(926, 57, ((922, 700, 834), (900, 640, 890), (850, 572, 958), (800, 530, 1000), (740, 504, 1027), (655, 490, 1040), (580, 503, 1028), (520, 535, 996), (460, 592, 938), (420, 642, 888), (390, 690, 840), (360, 703, 832), (330, 706, 830), (290, 706, 830))),
    'theriak': umriss(972, 39.2, ((955, 632, 892), (930, 628, 897), (900, 634, 890), (850, 606, 924), (800, 593, 934), (760, 590, 935), (700, 598, 926), (650, 606, 918), (560, 612, 912), (500, 609, 912), (450, 604, 917), (400, 598, 925), (350, 586, 939), (300, 578, 944), (260, 590, 934), (225, 612, 918))),
    'dose': [(z, y, a, b) for z, y, a, b in ((0, 815, 520, 740), (.35, 790, 455, 800), (1.6, 700, 352, 900), (3.0, 610, 322, 930), (4.2, 530, 314, 936), (5.4, 470, 326, 930))],
    'schale': [(z, y, a, b) for z, y, a, b in ((0, 772, 595, 905), (.75, 722, 585, 915), (1.5, 700, 520, 985), (3.0, 660, 450, 1050), (4.6, 618, 410, 1095))],
}
HAUBE = {      # Leinen und Pergament über dem Hals, nur die linke Hälfte ist frei von Schnur und Zweig
    'kraeuterschnaps': [(17.7, 262, 655, 835), (19.0, 225, 676, 815), (20.0, 185, 686, 805), (21.5, 135, 670, 822), (22.9, 82, 682, 808)],
    'rosenwasser': [(17.6, 208, 672, 850), (18.8, 170, 690, 836), (19.7, 132, 701, 826), (20.8, 85, 690, 832), (22, 52, 712, 808)],
    'theriak': [(18.6, 212, 574, 946), (19.8, 180, 600, 920), (20.9, 145, 624, 890), (22.3, 95, 600, 918), (23.9, 42, 640, 878)],
    'farbe': [(10.5, 212, 580, 940), (11.5, 180, 598, 922), (12.3, 145, 614, 906), (13.6, 95, 600, 920), (14.7, 42, 640, 880)],      # Form eigens, Farbe vom Theriak
}


def lauf(Z, ein=.035):
    return ([(a+(b-a)*ein, y) for _, y, a, b in Z], [(b-(b-a)*ein, y) for _, y, a, b in Z])
def gefaess(n, w, h, ein=.035, **z): return ('schienen', w, h, *lauf(RAND[n], ein), z)      # ein = Anteil, der links und rechts wegbleibt
def ellipse(k, x=1097, y=482, a=281, b=107.5, w=math.radians(68)):      # Zierring des Deckels mal k, halb: die Seite ohne Knaufschatten
    return [(x+k*(a*cos(t)*cos(w)-b*sin(t)*sin(w)), y+k*(a*cos(t)*sin(w)+b*sin(t)*cos(w))) for t in [math.pi*i/24 for i in range(25)]]
def haube(n, w=248, h=248, **z): return ('schienen', w, h, *lauf(HAUBE[n], .05), z)
TON, HOLZ, GLAS, TUCH, SEIL = dict(rau=.82, metall=0), dict(rau=.68, metall=0), dict(rau=.16, metall=0), dict(rau=.92, metall=0), dict(rau=.9, metall=0)

STREIFEN = {
'farbe': {
    'topf': gefaess('farbe', 504, 376, **TON),
    'blau': ('schienen', 120, 120, *V((600, 240), (900, 240), (900, 380), (600, 380)), dict(rau=.45, metall=0, rund=1)),
    'haube': haube('theriak', 248, 312, **dict(TUCH, bild='theriak', hell=1.12)),
    'leinen': ('schienen', 248, 248, *V((1120, 400), (1215, 385), (1255, 680), (1075, 725)), dict(TUCH, bild='ware_politur', hell=1.15)),
    'schnur': ('schienen', 128, 24, *V((692, 168), (798, 172), (798, 187), (692, 183)), dict(SEIL, rand=.05, bild='kraeuterschnaps')),
},
'kraeuterschnaps': {
    'krug': gefaess('kraeuterschnaps', 632, 376, **dict(TON, rau=.6)),
    'haube': haube('kraeuterschnaps', **TUCH),
    'schnur': ('schienen', 128, 24, *V((692, 168), (798, 172), (798, 187), (692, 183)), dict(SEIL, rand=.05)),
    'pflock': ('schienen', 64, 64, *V((733, 48), (786, 48), (786, 80), (733, 80)), HOLZ),
    'kraut': ('schienen', 248, 344, *V((750, 60), (930, 60), (930, 500), (750, 500)), dict(rau=.85, metall=0, hell=1.05)),
},
'heilsalbe': {
    'dose': gefaess('dose', 376, 376, .2, **HOLZ),
    'deckel': ('schienen', 376, 248, ellipse(.3), ellipse(1.1), HOLZ),
    'holz': ('schienen', 248, 64, *V((480, 475), (760, 470), (760, 540), (480, 545)), HOLZ),
},
'rosenwasser': {
    'glas': gefaess('rosenwasser', 632, 312, **GLAS, hell=(.965, 1.0, .94)),
    'haube': haube('rosenwasser', **TUCH),
    'schnur': ('schienen', 128, 24, *V((706, 119), (800, 123), (800, 138), (706, 134)), dict(SEIL, rand=.05)),
    'rose': ('schienen', 64, 64, [(848, 357), (836, 330), (838, 302), (856, 284)], [(878, 357), (886, 330), (886, 302), (868, 284)], dict(rau=.8, metall=0)),
},
'gegengift': {
    'glas': gefaess('gegengift', 504, 376, **GLAS),
    'wachs': ('schienen', 128, 184, [(655, 238), (664, 195), (670, 160), (705, 136)], [(870, 238), (868, 195), (866, 160), (830, 136)], dict(rau=.3, metall=0)),
    'leinen': ('schienen', 128, 64, *V((706, 236), (806, 236), (806, 272), (706, 272)), TUCH),
    'schnur': ('schienen', 64, 16, *V((703, 367), (752, 414), (743, 426), (694, 379)), SEIL),
    'silber': ('schienen', 248, 248, *V((690, 474), (840, 474), (840, 629), (690, 629)), dict(rau=.42, metall=.55, rund=1, hell=1.1)),
},
'theriak': {
    'fayence': gefaess('theriak', 760, 440, rau=.24, metall=0),
    'haube': haube('theriak', 248, 312, **dict(TUCH, rau=.75)),
    'schnur': ('schienen', 128, 24, *V((636, 131), (808, 139), (808, 156), (636, 148)), dict(SEIL, rand=.05)),
},
'zinnober': {
    'band': ('schienen', 248, 24, [(690, 480), (755, 486), (830, 480)], [(690, 520), (755, 526), (830, 520)], dict(rau=.8, metall=0)),      # rotes Band in der Farbe des Pulvers
},
}
STREIFEN['zinnober'].update({k: (*STREIFEN['heilsalbe'][k][:-1], dict(STREIFEN['heilsalbe'][k][-1], bild='heilsalbe')) for k in ('dose', 'deckel', 'holz')})
