"""Steinwaren: welche Stücke der Vorlagebilder in das Farbbild jeder Ware kommen. Aufbau wie ../schmiedewaren/streifen.py und ../holzwaren/holzstreifen.py."""
S = dict(metall=0, rau=.9)
H = dict(metall=0, rau=.8)
G = dict(metall=.35, rau=.5)
VORLAGE = {w: 'ware_'+w for w in ('schleifziegel', 'grabstein', 'muehlstein', 'saeule', 'taufbecken', 'steinfigur', 'grabmal')}


def V(a, b, c, d): return ([a, b], [d, c])      # Viereck: links oben, rechts oben, rechts unten, links unten
def steig(l0, l1, r0, r1): return ([l1, l0], [r1, r0])      # Streifen läuft von unten nach oben; linke Kante oben und unten, rechte Kante oben und unten


STREIFEN = {
'schleifziegel': {
    'vorn': ('schienen', 496, 128, *V((324, 594), (1410, 326), (1400, 520), (322, 804)), dict(S, rand=.01)),
    'oben': ('schienen', 496, 168, *V((140, 442), (1222, 182), (1408, 306), (326, 578)), dict(S, rand=.01)),
    'stirn': ('schienen', 168, 128, *V((138, 450), (318, 594), (316, 800), (138, 672)), dict(S, rand=.02)),
},
'grabstein': {
    'vorn': ('schienen', 560, 968, *V((566, 24), (988, 24), (987, 934), (564, 966)), dict(S, rand=.005)),
    'seite': ('schienen', 760, 152, [(500, 926), (498, 640), (499, 216)], [(556, 962), (556, 640), (558, 250)], dict(S, rand=.05)),
    'rueck': ('schienen', 264, 240, *V((572, 320), (750, 320), (750, 650), (572, 650)), dict(S)),
},
'muehlstein': {
    'bild': ('schienen', 400, 400, *V((390, 45), (1110, 45), (1050, 940), (330, 940)), dict(S)),
    'feld': ('schienen', 400, 168, *V((800, 340), (1040, 262), (1056, 362), (812, 364)), dict(S, rand=.06)),
    'furche': ('schienen', 400, 72, *V((800, 340), (1040, 262), (1056, 362), (812, 364)), dict(S, rand=.2, hell=.95)),
    'rand': ('schienen', 504, 224, [(1068, 232), (1094, 320), (1108, 420), (1106, 520)], [(1112, 226), (1150, 308), (1174, 400), (1178, 500)], dict(S, rand=.03, hell=1.12)),
    'flaeche': ('schienen', 400, 400, *V((800, 345), (1020, 275), (1056, 362), (812, 364)), dict(S, rand=.08)),
    'holz': ('schienen', 240, 88, [(332, 858), (404, 748)], [(368, 888), (428, 782)], dict(H, rand=.05)),
    'hirn': ('schienen', 72, 72, *V((1146, 852), (1206, 852), (1206, 914), (1146, 914)), dict(H, rund=True)),
},
'saeule': {
    'kapitell': ('schienen', 440, 640, [(702, 241), (690, 210), (676, 180), (664, 140), (646, 96), (628, 82)], [(804, 241), (816, 210), (828, 180), (842, 140), (866, 100), (896, 70)], dict(S)),
    'kelch': ('schienen', 200, 200, *steig((716, 300), (716, 420), (792, 300), (796, 420)), dict(S, hell=.9)),
    'blatt': ('schienen', 200, 200, *steig((716, 300), (716, 420), (792, 300), (796, 420)), dict(S, hell=1.04)),
    'oben': ('schienen', 240, 240, *V((640, 44), (740, 30), (880, 40), (800, 56)), dict(S, rand=.03)),
    'schaft': ('schienen', 760, 200, *steig((706, 262), (704, 800), (800, 262), (806, 800)), dict(S, rand=.03)),
    'ring': ('schienen', 64, 200, *steig((698, 236), (698, 252), (806, 236), (806, 252)), dict(S, rand=.04)),
    'fuss': ('schienen', 160, 240, [(668, 892), (664, 872), (676, 856), (690, 836), (686, 824), (694, 806)], [(842, 892), (842, 872), (830, 856), (816, 836), (820, 824), (810, 806)], dict(S, rand=.03)),
    'sockel': ('schienen', 280, 112, *V((628, 916), (824, 930), (824, 980), (628, 966)), dict(S, rand=.03)),
    'platte': ('schienen', 296, 48, *V((610, 48), (820, 62), (820, 82), (610, 70)), dict(S, rand=.05)),
},
'taufbecken': {
    'wand': ('schienen', 504, 520, *V((590, 230), (934, 230), (934, 505), (590, 505)), dict(S, rand=.0)),
    'glatt': ('schienen', 504, 240, *V((640, 636), (892, 636), (892, 756), (640, 756)), dict(S, rand=.02)),
},
'steinfigur': {
    'stein': ('schienen', 504, 240, *V((640, 636), (892, 636), (892, 756), (640, 756)), dict(S, rand=.02, hell=1.16, bild='taufbecken')),
    'dunkel': ('schienen', 64, 64, *V((640, 636), (740, 636), (740, 736), (640, 736)), dict(S, rand=.02, hell=.55, bild='taufbecken')),
    'platte': ('schienen', 640, 104, *V((662, 918), (1040, 842), (1040, 888), (662, 976)), dict(S, rand=.03)),
},
'grabmal': {
    'deckel': ('schienen', 760, 264, *V((196, 192), (1180, 110), (1384, 152), (366, 284)), dict(S, rand=.02)),
    'deckelkante': ('schienen', 1008, 88, [(366, 288), (1392, 158)], [(352, 336), (1444, 212)], dict(S, rand=.02)),
    'sockel': ('schienen', 1008, 112, [(362, 748), (1424, 614)], [(362, 862), (1424, 690)], dict(S, rand=.02)),
    'gold': ('schienen', 1008, 32, [(360, 333), (1420, 226)], [(360, 344), (1420, 236)], dict(G, rand=.05, hell=1.25)),
    'bogen': ('schienen', 264, 560, *V((745, 292), (916, 274), (916, 684), (745, 706)), dict(S)),
    'saeulchen': ('schienen', 72, 400, *V((908, 420), (940, 416), (940, 668), (908, 674)), dict(S)),
    'glatt': ('schienen', 264, 264, *V((780, 470), (900, 456), (900, 640), (780, 660)), dict(S)),
    'reihe': ('schienen', 1008, 336, [(384, 340), (1414, 226)], [(384, 748), (1414, 606)], dict(S)),
},
}
