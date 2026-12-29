"""Rohstoffe: welcher Ausschnitt der Vorlagebilder auf welches Teil kommt (Bildpunkte im Bild 1536 x 1024), dazu Rauheit und Metall.

Mehrere kleine Waren teilen sich ein Farbbild: `bild` in den Angaben nennt das Vorlagebild, wenn es nicht das der Datei ist (VORLAGE).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'arzneiwaren'))
from arzneistreifen import V, umriss  # noqa: E402

VORLAGE = dict(holz='ware_holz', gestein='ware_bruchstein', garbe='ware_gerste', eisen='ware_eisen', stoff='ware_stoff', wachs='ware_wachs', kraut='ware_kraeuter', edelmetall='ware_silber')
RAND = {'krug': umriss(980, 24.2, ((976, 640, 834), (965, 633, 841), (945, 633, 841), (935, 637, 838), (900, 612, 866), (850, 595, 881), (810, 592, 883), (760, 600, 875), (720, 622, 853), (690, 645, 830), (660, 657, 818), (640, 662, 813), (616, 662, 813), (606, 652, 823), (598, 646, 829), (586, 646, 829)))}
KRAUT, LAVENDEL, JASMIN = (1160, 140, 1510, 800), (92, 345, 318, 605), (425, 110, 1095, 565)       # Bildfelder der flachen Blätter
BLUETE = (498, 176, 594, 270)
def feld(r): x0, y0, x1, y1 = r; return V((x0, y0), (x1, y0), (x1, y1), (x0, y1))


STEIN, HOLZ, TUCH, HALM, SEIL, GRUEN = dict(rau=.9, metall=0), dict(rau=.8, metall=0), dict(rau=.95, metall=0), dict(rau=.8, metall=0), dict(rau=.9, metall=0), dict(rau=.8, metall=0)
def granit(**z): return dict(STEIN, rau=.75, bild='ware_granit', **z)
def gerste(**z): return dict(HALM, heben=(1.75, 1.6, 1.4), **z)      # heller als im Einzelbild: am Stand stehen die Garben im Schatten des Dachs
def roggen(**z): return dict(HALM, bild='ware_roggen', heben=(2.35, 2.15, 1.9), **z)
def lavendel(**z): return dict(GRUEN, bild='ware_lavendel', **z)
def jasmin(**z): return dict(GRUEN, bild='ware_jasmin', **z)


STREIFEN = {
'holz': {
    'stirn': ('schienen', 248, 248, *V((156, 624), (318, 624), (318, 786), (156, 786)), dict(HOLZ, rund=1)),
    'rinde': ('schienen', 504, 248, [(1185, 612), (1235, 572), (1290, 530)], [(1210, 712), (1290, 655), (1352, 608)], dict(HOLZ, rau=.95)),
},
'gestein': {
    'kalk1': ('schienen', 312, 248, *V((1090, 712), (1285, 706), (1283, 795), (1098, 812)), dict(STEIN, hell=(1.34, 1.37, 1.42))),
    'kalk2': ('schienen', 312, 184, *V((1180, 520), (1280, 505), (1308, 640), (1205, 650)), dict(STEIN, hell=(1.34, 1.37, 1.42))),
    'kalk3': ('schienen', 312, 184, *V((625, 425), (780, 405), (738, 482), (560, 525)), dict(STEIN, hell=.95)),
    'granit1': ('schienen', 312, 248, *V((1010, 600), (1190, 612), (1178, 740), (1060, 742)), granit()),
    'granit2': ('schienen', 312, 184, *V((490, 680), (640, 722), (638, 850), (480, 852)), granit()),
    'granit3': ('schienen', 312, 184, *V((562, 470), (700, 420), (690, 540), (592, 562)), granit()),
},
'garbe': {
    'g_unten': ('schienen', 376, 184, [(686, 590), (655, 760), (612, 925)], [(806, 590), (840, 760), (878, 925)], gerste()),
    'g_oben': ('schienen', 248, 184, [(694, 520), (694, 420), (690, 330)], [(796, 520), (804, 420), (808, 330)], gerste()),
    'g_halm': ('mitte', 248, 16, [(742, 610), (735, 760), (727, 930)], 6, gerste()),
    'g_aehre': ('mitte', 184, 48, [(905, 205), (938, 232), (962, 262), (978, 296)], 15, gerste()),
    'g_seil': ('schienen', 128, 32, *V((680, 536), (745, 540), (745, 556), (680, 552)), gerste()),
    'r_unten': ('schienen', 376, 184, [(686, 590), (640, 760), (590, 915)], [(806, 590), (850, 760), (892, 915)], roggen()),
    'r_oben': ('schienen', 248, 184, [(712, 510), (700, 420), (690, 340)], [(796, 510), (808, 420), (815, 340)], roggen()),
    'r_halm': ('mitte', 248, 16, [(748, 620), (733, 760), (716, 915)], 7, roggen()),
    'r_aehre': ('mitte', 184, 48, [(753, 282), (753, 230), (752, 170)], 15, roggen()),
    'r_seil': ('schienen', 128, 32, *V((668, 552), (780, 562), (780, 576), (668, 568)), roggen()),
},
'eisen': {
    'oben': ('schienen', 760, 120, [(660, 592), (960, 385), (1246, 216)], [(868, 592), (1140, 398), (1388, 226)], dict(rau=.55, metall=.55, hell=1.25)),
    'seite': ('schienen', 504, 56, [(992, 716), (1220, 502), (1444, 292)], [(996, 818), (1222, 582), (1444, 366)], dict(rau=.6, metall=.5, hell=1.25)),
    'stirn': ('schienen', 128, 64, *V((664, 604), (866, 604), (862, 682), (666, 676)), dict(rau=.6, metall=.45, hell=1.25)),
},
'stoff': {
    'leinen': ('schienen', 376, 312, *V((560, 165), (1090, 190), (900, 290), (390, 235)), TUCH),
    'leinen2': ('schienen', 376, 64, *V((250, 268), (800, 368), (800, 420), (250, 325)), TUCH),
    'blau': ('schienen', 376, 96, *V((245, 360), (820, 462), (830, 590), (245, 465)), TUCH),
    'rot': ('schienen', 376, 96, *V((235, 520), (810, 640), (815, 765), (235, 630)), TUCH),
},
'wachs': {
    'seite': ('schienen', 312, 248, [(1080, 220), (1040, 300), (985, 418)], [(1240, 226), (1280, 305), (1330, 438)], dict(rau=.42, metall=0)),
    'oben': ('schienen', 248, 248, *V((950, 62), (1318, 62), (1318, 208), (950, 208)), dict(rau=.45, metall=0, rund=1)),
},
'kraut': {
    'kraut': ('schienen', 376, 696, *feld(KRAUT), GRUEN),
    'k_stiel': ('mitte', 128, 24, [(1327, 690), (1323, 730), (1318, 764)], 6, GRUEN),
    'schnur': ('schienen', 128, 24, *V((1304, 638), (1354, 636), (1354, 645), (1304, 648)), SEIL),
    'laub': ('schienen', 248, 312, *feld(LAVENDEL), lavendel()),
    'dolde': ('schienen', 248, 96, [(178, 242), (172, 205), (181, 150), (180, 100)], [(212, 238), (214, 200), (204, 150), (191, 100)], lavendel()),
    'l_stiel': ('mitte', 248, 16, [(214, 640), (213, 740), (214, 835)], 6, lavendel()),
    'krug': ('schienen', 376, 312, *[[(q[2+s]+(1-2*s)*.05*(q[3]-q[2]), q[1]) for q in RAND['krug']] for s in (0, 1)], dict(rau=.7, metall=0, bild='ware_jasmin')),
    'henkel': ('schienen', 248, 48, [(824, 616), (858, 598), (898, 608), (925, 660), (913, 710), (890, 762)], [(832, 648), (856, 630), (884, 641), (899, 672), (884, 718), (868, 750)], dict(rau=.7, metall=0, bild='ware_jasmin')),
    'j_laub': ('schienen', 504, 344, *feld(JASMIN), jasmin()),
    'bluete': ('schienen', 128, 128, *feld(BLUETE), jasmin()),
    'knospe': ('schienen', 64, 48, [(717, 92), (703, 74), (703, 56)], [(726, 90), (724, 74), (707, 56)], jasmin()),
    'j_stiel': ('mitte', 128, 16, [(694, 530), (691.5, 480), (695, 405), (702, 325)], 2.4, jasmin()),
},
'edelmetall': {
    'silber': ('schienen', 248, 248, *V((398, 468), (740, 468), (740, 630), (398, 630)), dict(rau=.42, metall=.6, hell=1.1, rund=1)),
    'silberrand': ('schienen', 128, 48, *V((498, 660), (658, 660), (658, 708), (498, 708)), dict(rau=.5, metall=.55, hell=1.1)),
    'gold': ('schienen', 248, 248, *V((588, 468), (908, 468), (908, 650), (588, 650)), dict(rau=.42, metall=.6, hell=1.1, rund=1, bild='ware_gold')),
    'goldrand': ('schienen', 128, 48, *V((690, 664), (815, 664), (815, 704), (690, 704)), dict(rau=.5, metall=.55, hell=1.6, bild='ware_gold')),
    'brett': ('schienen', 504, 64, [(372, 768), (870, 700), (1366, 632)], [(356, 858), (862, 792), (1354, 728)], HOLZ),
    'tuch': ('schienen', 184, 184, *V((950, 490), (1120, 490), (1190, 590), (945, 625)), dict(TUCH, bild='ware_gold')),
},
}
