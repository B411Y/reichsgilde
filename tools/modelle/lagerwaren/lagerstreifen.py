"""Lager der Marktstände: welches Stück der Nahaufnahmen (Bildpunkte in Bild 1536 x 1024) auf welches Teil kommt.

Alle Behälter, der kleine Karren und die Feuerstelle teilen sich ein Farbbild. Aufbau wie ../speiswaren/speisstreifen.py.
`bild` nennt das Vorlagebild: karren, kiste, sack, kessel (28.12.2026), dazu ware_festbier und ware_koernermahlzeit vom Stand Speis und Trank.
"""
import math, os, sys
sys.path[:0] = [os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', w) for w in ('arzneiwaren', 'speiswaren')]
from arzneistreifen import V, lauf  # noqa: E402
from speisstreifen import STREIFEN as SPEIS  # noqa: E402

VORLAGE = dict(lager='kiste')
def zeilen(Z): return [(0, *z) for z in Z]
def oval(cx, cy, rx, ry, n=48): return [(cx+rx*math.sin(2*math.pi*i/n), cy-ry*math.cos(2*math.pi*i/n)) for i in range(n+1)]
def speis(ware, teil, **z): q = SPEIS[ware][teil]; return (*q[:-1], dict(q[-1], bild='ware_'+ware, **z))
def m(rau, metall=0): return lambda bild, **z: dict(rau=rau, metall=metall, bild=bild, **z)


HOLZ, EISEN, TUCH, WEIDE, STROH, STEIN = m(.74), m(.55, .55), m(.94), m(.72), m(.9), m(.85)
SACK = zeilen(((738, 34, 366), (700, 38, 360), (600, 47, 353), (500, 51, 353), (440, 54, 349), (400, 64, 338), (365, 86, 318), (338, 118, 290), (320, 146, 262)))
KORB = zeilen(((742, 1196, 1428), (700, 1174, 1446), (600, 1158, 1464), (520, 1142, 1480)))
TOPF = zeilen(((712, 345, 465), (700, 312, 498), (660, 282, 528), (610, 269, 541), (575, 274, 536), (552, 290, 520)))

STREIFEN = {'lager': {
    'kb1': ('schienen', 504, 88, *V((328, 630), (732, 628), (732, 716), (328, 718)), HOLZ('kiste', grau=.2)),
    'kb2': ('schienen', 504, 56, *V((328, 736), (732, 733), (732, 782), (328, 786)), HOLZ('kiste', grau=.2)),
    'kb3': ('schienen', 504, 88, *V((997, 372), (1405, 372), (1405, 450), (997, 450)), HOLZ('kiste', grau=.2)),
    'leiste': ('schienen', 376, 56, [(168, 437), (168, 795)], [(214, 437), (214, 795)], HOLZ('kiste', grau=.2)),
    'band': ('schienen', 376, 56, [(281, 425), (281, 797)], [(325, 425), (325, 797)], EISEN('kiste')),
    'schloss': ('schienen', 120, 152, *V((482, 450), (590, 450), (590, 588), (482, 588)), EISEN('kiste')),
    'leinen': ('schienen', 248, 120, *V((1000, 574), (1184, 574), (1180, 648), (986, 648)), TUCH('kiste')),
    'karre': ('schienen', 504, 56, *V((330, 736), (732, 733), (732, 782), (330, 786)), HOLZ('kiste', grau=.2, hell=1.28)),
    'karre2': ('schienen', 248, 88, *V((786, 374), (904, 368), (904, 428), (786, 434)), HOLZ('karren')),
    'holm': ('schienen', 504, 40, [(985, 374), (1378, 359)], [(985, 404), (1378, 384)], HOLZ('karren')),
    'felge': ('schienen', 1000, 40, oval(552, 571, 201, 226), oval(550, 571, 175, 199), HOLZ('karren')),
    'speiche': ('mitte', 120, 24, [(567, 640), (581, 766)], 10, HOLZ('karren')),
    'nabe': ('schienen', 88, 88, *V((548, 537), (632, 537), (632, 621), (548, 621)), dict(HOLZ('karren'), rund=1)),
    'daube': ('schienen', 376, 88, [(1072, 446), (1067, 650), (1073, 848)], [(1167, 446), (1172, 650), (1165, 848)], HOLZ('kessel')),
    'daube2': ('schienen', 376, 88, [(988, 440), (980, 650), (992, 842)], [(1062, 446), (1060, 650), (1067, 848)], HOLZ('kessel')),
    'daube3': ('schienen', 376, 88, [(1180, 440), (1182, 650), (1172, 846)], [(1266, 425), (1274, 650), (1260, 838)], HOLZ('kessel')),
    'weide': ('schienen', 376, 32, [(887, 792), (960, 837), (1060, 860), (1165, 866)], [(891, 811), (960, 860), (1060, 886), (1165, 890)], WEIDE('kessel')),
    'wickel': ('schienen', 56, 56, *V((1237, 838), (1277, 832), (1279, 879), (1239, 885)), WEIDE('kessel')),
    'stroh': ('schienen', 376, 120, *V((985, 264), (1262, 264), (1262, 338), (985, 338)), STROH('kessel')),
    'deckel': ('schienen', 376, 312, *V((362, 262), (690, 262), (690, 548), (362, 548)), dict(SPEIS['festbier']['boden'][-1], bild='ware_festbier')), 'hahn': speis('festbier', 'hahn'), 'bock': speis('festbier', 'bock'),
    'sack': ('schienen', 504, 376, *lauf(SACK, .02), TUCH('sack')),
    'krause': ('schienen', 120, 248, *lauf(zeilen(((286, 154, 256), (250, 138, 272), (218, 114, 288))), .04), TUCH('sack')),
    'rolle': ('schienen', 504, 56, [(404, 446), (450, 492), (560, 515), (675, 492), (720, 446)], [(405, 486), (450, 523), (560, 545), (675, 525), (719, 486)], TUCH('sack')),
    # Schatullen: Nussholz, Wollstoff rot und blau, Beschläge aus Messing (m_) und Eisen (e_)
    'nuss1': ('schienen', 376, 56, *V((312, 851), (543, 816), (543, 908), (312, 943)), dict(rau=.55, metall=0, bild='schatullen', hell=1.1)),
    'nuss2': ('schienen', 376, 56, *V((628, 804), (856, 770), (856, 858), (628, 893)), dict(rau=.55, metall=0, bild='schatullen', hell=1.1)),
    'rot': ('schienen', 248, 184, *V((220, 222), (640, 178), (630, 385), (222, 440)), dict(rau=.95, metall=0, bild='schatullen', hell=1.3, grau=-.1)),
    'blau': ('schienen', 248, 184, *V((985, 185), (1270, 158), (1262, 288), (985, 318)), dict(rau=.95, metall=0, bild='schatullen', hell=1.75, grau=-.7)),
    'm_band': ('schienen', 88, 40, *V((163, 284), (163, 332), (150, 332), (152, 284)), dict(rau=.42, metall=.55, bild='schatullen', hell=1.15, heben=(1.15, 1.32, 1.25))),
    'e_band': ('schienen', 88, 40, *V((968, 216), (965, 252), (951, 252), (954, 216)), dict(rau=.5, metall=.55, bild='schatullen', hell=1.75, grau=.8)),
    'm_schloss': ('schienen', 88, 88, *V((553, 840), (618, 831), (620, 896), (556, 905)), dict(rau=.42, metall=.55, bild='schatullen', hell=1.1, heben=(1.15, 1.32, 1.25))),
    'e_schloss': ('schienen', 88, 64, *V((1208, 580), (1270, 573), (1271, 616), (1212, 622)), dict(rau=.5, metall=.55, bild='schatullen', hell=1.75, grau=.8)),
    'm_zunge': ('schienen', 88, 32, *V((473, 100), (472, 180), (444, 182), (443, 104)), dict(rau=.42, metall=.55, bild='schatullen', hell=1.1, heben=(1.15, 1.32, 1.25))),
    'e_zunge': ('schienen', 88, 32, *V((1176, 82), (1175, 154), (1151, 156), (1150, 84)), dict(rau=.5, metall=.55, bild='schatullen', hell=1.75, grau=.8)),
    'seil': ('schienen', 120, 24, [(152, 292), (205, 304), (257, 293)], [(152, 309), (205, 321), (257, 310)], TUCH('sack')),
    'gerste': ('schienen', 376, 184, *V((470, 384), (658, 384), (688, 464), (442, 464)), dict(STROH('sack'), rau=.7)),
    'roggen': ('schienen', 376, 184, *V((834, 384), (1020, 384), (1048, 464), (808, 464)), dict(STROH('sack'), rau=.7)),
    'korb': ('schienen', 248, 504, *lauf(KORB, .02), WEIDE('sack')),
    'zopf': ('mitte', 376, 40, [(1150, 471), (1200, 488), (1300, 503), (1400, 492), (1450, 468)], 9.5, WEIDE('sack')),
    'korbinnen': ('schienen', 248, 56, *V((1200, 418), (1415, 410), (1415, 452), (1200, 462)), WEIDE('sack')),
    'topf': ('schienen', 248, 376, *lauf(TOPF, .02), dict(EISEN('kessel'), rau=.6)),
    'eisen': ('mitte', 376, 24, [(341, 200), (243, 500), (192, 700), (150, 885)], 6.5, EISEN('kessel')),
    'feld1': ('schienen', 120, 88, *V((388, 903), (476, 903), (476, 956), (388, 956)), STEIN('kessel')),
    'feld2': ('schienen', 120, 88, *V((546, 832), (602, 832), (602, 884), (546, 884)), STEIN('kessel')),
    'scheit': ('mitte', 120, 40, [(411, 792), (372, 868)], 16, HOLZ('kessel')),
    'glut': ('schienen', 248, 248, *V((288, 800), (522, 800), (522, 902), (288, 902)), dict(STEIN('kessel'), rund=1)),
    'asche': ('schienen', 120, 56, *V((300, 846), (348, 846), (348, 880), (300, 880)), dict(STEIN('kessel'), grau=.8)),
    'loeffel': ('mitte', 248, 24, [(474, 526), (582, 368)], 8, HOLZ('kessel')),
    'brei': ('schienen', 248, 248, *V((455, 340), (795, 300), (795, 548), (500, 522)), dict(rau=.5, metall=0, bild='ware_koernermahlzeit')),
}}
