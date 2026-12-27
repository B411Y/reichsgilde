"""Bildfelder der sieben Kirchenwaren in den freigegebenen Vorlagebildern (1536 x 1024 Punkte); Aufbau wie ../schmiedewaren/streifen.py.

Q(ecken, u0, v0, u1, v1) schneidet aus einem schräg gemalten Rechteck (links oben, rechts oben, rechts unten, links unten) ein Teilfeld heraus.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'arzneiwaren'))
from arzneistreifen import V  # noqa: E402


def im(q, u, v): return tuple((q[0][i]*(1-u)+q[1][i]*u)*(1-v)+(q[3][i]*(1-u)+q[2][i]*u)*v for i in (0, 1))
def Q(q, u0=0, v0=0, u1=1, v1=1): return V(im(q, u0, v0), im(q, u1, v0), im(q, u1, v1), im(q, u0, v1))


VORLAGE = {n: 'ware_'+n for n in ('papier', 'kerze', 'lehrschrift', 'hetzschrift', 'psalter', 'stundenbuch', 'reliquiar')}
BLATT = ((402, 68), (1298, 46), (1418, 672), (352, 738))                   # oberstes Blatt der Hetzschrift, die Ecke rechts oben ist abgerissen
PDECKEL = ((520, 74), (1336, 350), (984, 690), (150, 372))                # Psalter: oben der Vorderschnitt, unten der Rücken
SDECKEL = ((660, 72), (1175, 175), (890, 730), (343, 600))                # Stundenbuch: links der Rücken
FRONT, DACH, SEITE = ((293, 430), (1036, 434), (1036, 797), (290, 766)), ((440, 182), (1097, 145), (1003, 402), (270, 402)), ((1037, 150), (1220, 150), (1220, 745), (1037, 795))
PAPIER, WACHS, LEDER, HOLZ = dict(rau=.92, metall=0), dict(rau=.45, metall=0, hell=1.12), dict(rau=.6, metall=0), dict(rau=.72, metall=0)
GOLD, MESSING, SAMT, SEIL, EISEN, STEIN = dict(rau=.42, metall=.1, hell=1.2), dict(rau=.4, metall=.5, hell=1.15), dict(rau=.95, metall=0, hell=1.2), dict(rau=.9, metall=0), dict(rau=.5, metall=.6, hell=1.1), dict(rau=.15, metall=0, rund=1)

STREIFEN = {
'papier': {
    'bogen': ('schienen', 504, 376, *V((960, 206), (1308, 246), (1208, 394), (900, 322)), PAPIER),
    'stapel': ('schienen', 504, 248, *V((163, 452), (590, 548), (590, 806), (168, 722)), PAPIER),
    'schnur': ('schienen', 248, 24, *V((800, 340), (1080, 390), (1080, 402), (800, 353)), dict(SEIL, hell=1.2)),
},
'kerze': {
    'wachs': ('schienen', 760, 88, [(424, 122), (419, 330), (418, 574)], [(462, 122), (468, 330), (475, 574)], WACHS),
    'kuppe': ('schienen', 64, 64, [(441, 94), (426, 124)], [(447, 94), (461, 124)], WACHS),
    'docht': ('schienen', 64, 24, *V((440, 62), (440, 90), (449, 90), (449, 62)), dict(SEIL, rau=.95)),
    'brett': ('schienen', 760, 72, *V((342, 712), (1258, 628), (1258, 672), (342, 766)), HOLZ),
    'eisen': ('schienen', 64, 64, *V((436, 600), (461, 600), (455, 652), (438, 652)), EISEN),
    'leinen': ('schienen', 160, 96, *V((845, 745), (880, 880), (945, 868), (905, 733)), dict(rau=.95, metall=0)),
},
'lehrschrift': {
    'pergament': ('schienen', 632, 248, *V((470, 560), (755, 512), (812, 690), (460, 776)), PAPIER),
    'spirale': ('schienen', 184, 184, *V((285, 590), (425, 566), (440, 830), (292, 836)), dict(PAPIER, rund=1)),
    'riemen': ('schienen', 184, 24, [(884, 560), (908, 610), (912, 670), (896, 730)], [(902, 556), (928, 610), (930, 670), (914, 732)], LEDER),
},
'hetzschrift': {
    'schrift': ('schienen', 632, 472, *Q(BLATT), dict(PAPIER, rand=.0)),
    'leer': ('schienen', 184, 184, *V((195, 290), (270, 262), (330, 440), (235, 480)), PAPIER),
},
'psalter': {
    'deckel': ('schienen', 376, 504, *Q(PDECKEL, .012, .015, .5, .985), dict(LEDER, hell=1.08)),
    'ruecken': ('schienen', 248, 248, *V((352, 452), (522, 516), (500, 712), (340, 650)), LEDER),
    'bund': ('schienen', 184, 40, [(322, 425), (290, 500), (292, 645)], [(358, 438), (324, 520), (324, 655)], dict(LEDER, hell=1.35)),
    'blatt': ('schienen', 376, 160, *V((968, 776), (1300, 502), (1303, 546), (972, 872)), PAPIER),
    'messing': ('schienen', 96, 96, *V((1036, 302), (1088, 296), (1092, 332), (1044, 344)), MESSING),
    'nagel': ('schienen', 72, 72, *V((217, 324), (270, 324), (270, 363), (217, 363)), dict(MESSING, rund=1)),
},
'stundenbuch': {
    'deckel': ('schienen', 376, 312, *Q(SDECKEL, .14, .26, .6, .5), SAMT),
    'ecke': ('schienen', 160, 192, *V((896, 726), (724, 672), (776, 526), (948, 580)), GOLD),
    'samt': ('schienen', 184, 120, *V((650, 230), (860, 275), (800, 420), (570, 370)), SAMT),
    'blatt': ('schienen', 376, 160, *V((545, 688), (876, 744), (882, 834), (545, 770)), dict(rau=.5, metall=.35, hell=1.05)),
    'gold': ('schienen', 96, 96, *V((1052, 440), (1086, 452), (1084, 540), (1050, 560)), GOLD),
    'schliesse': ('schienen', 184, 120, *V((872, 372), (1045, 384), (1000, 486), (872, 440)), GOLD),
    'band': ('schienen', 248, 48, [(474, 700), (456, 790), (428, 860), (384, 920)], [(520, 703), (503, 800), (468, 868), (436, 932)], dict(rau=.7, metall=0)),
},
'reliquiar': {
    'front': ('schienen', 760, 376, *Q(FRONT), GOLD), 'dach': ('schienen', 760, 312, *Q(DACH), GOLD), 'seite': ('schienen', 248, 504, *Q(SEITE), GOLD),
    'sockel': ('schienen', 760, 72, *V((290, 772), (1036, 802), (1036, 868), (290, 838)), GOLD),
    'gold': ('schienen', 248, 32, *V((300, 397), (990, 399), (990, 412), (300, 411)), GOLD),
    'laub': ('schienen', 96, 96, *V((628, 500), (690, 500), (680, 556), (640, 556)), GOLD),
    'fuss': ('schienen', 96, 96, *V((975, 885), (1040, 885), (1046, 950), (985, 950)), GOLD),
    'rot': ('schienen', 48, 48, *V((407, 342), (447, 342), (447, 378), (407, 378)), STEIN),
    'blau': ('schienen', 48, 48, *V((650, 326), (693, 326), (693, 363), (650, 363)), STEIN),
},
}
