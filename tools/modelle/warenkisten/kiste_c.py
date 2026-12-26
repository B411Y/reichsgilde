# kiste_c.py - verschnuerte Reisekiste C: py kiste_c.py <vorlagen/kiste_c.png> <zielordner> [b]   (b = zweite Farbfassung, gleiches Netz)
# AUSGABE: kiste_c_fertig.npz, _farbe/_normal 1024, _orm 512, kiste_c_fern1/_fern2_fertig.npz, _blatt.json
import sys, cv2, numpy as np
from kiste_gemein import *
V = cv2.imread(sys.argv[1]).astype(np.float32) / 255; Z = sys.argv[2]; B = len(sys.argv) > 3 and sys.argv[3] == "b"; rb = np.random.default_rng(41); R = 655.
SX = .25                                              # Seile bei x = +-0,25
# ---- Vorderseite: 1369 Punkte je Meter, Holz ohne Dolch und Seil, auf 0,766 m gekuerzt
F = ent(V, [(243, 418), (1488, 322), (1470, 812), (240, 903)], 1250, 490)
F[:, 1238:] = F[:, 1237:1225:-1]
um = np.zeros((490, 1250), np.uint8)                  # Dolch samt Sengrand
cv2.fillPoly(um, [np.int32([(470, 318), (560, 280), (780, 214), (900, 200), (900, 232), (800, 282), (590, 350), (500, 372)])], 1)
cv2.fillPoly(um, [np.int32([(500, 245), (552, 240), (606, 400), (552, 412)])], 1); um |= ellipse(F, (462, 352, 50, 48))
um = np.maximum(um, kasten(F, 1226, 150, 1250, 490))
frei = kasten(F, 292, 160, 978, 486) | kasten(F, 1090, 160, 1226, 290) | kasten(F, 20, 160, 160, 420)
F = fuellen(F, um, frei)
F = fuellen(F, ellipse(F, (846, 92, 26, 22)), kasten(F, 292, 14, 978, 136), 60)      # Loch im oberen Brett
F, neu = schnitt(F, [(188, 284), (985, 1082)], 40)    # Seile samt Knoten und Schatten
F, neu2 = schnitt(F, [(700, 709)], 8)
SOLL = round(.766 * 490 / .358); print("Vorderseite", F.shape[1], "Soll", SOLL)
F = cv2.resize(F, (SOLL, 490), interpolation=cv2.INTER_AREA) if abs(F.shape[1] - SOLL) < 12 else F
W = F.shape[1]; pm = W / .766; assert abs(W - SOLL) < 1
hx = lambda x: neu2(neu(x)) * W / (1250 - 96 - 97 - 9)
# helle Scheuerstreifen neben dem Seil wie im Bild
xx = np.arange(W, dtype=np.float32)
for s in (-1, 1):
    x = (.383 + s * SX) * pm; st = (np.exp(-((np.abs(xx - x) - 32) / 14) ** 2))[None, :, None] * np.clip(.65 + .5 * cv2.GaussianBlur(rb.standard_normal((490, W)).astype(np.float32), (0, 0), 5) * 9, 0, 1)[..., None]
    F = np.clip(F * (1 + .28 * st * np.float32([.75, .95, 1.05])), 0, 1); F *= (1 - .38 * np.exp(-((xx - x) / 13) ** 2))[None, :, None]
hF = -.0024 * kerben(F, 13)
F, hF = ruhig(F, hF, (.383 - .125) * pm, (.383 + .125) * pm, (.168 + .001) * pm, (.168 + .141) * pm)
NAG = [(92, 73), (1205, 82), (82, 445), (1195, 446)]; NAG = [(hx(x), y) for x, y in NAG]
nag_m = [(x / pm - .383, .168 - y / pm) for x, y in NAG]
nb_ = [F[max(int(y) - 15, 0):int(y) + 15, int(x) - 15:int(x) + 15].copy() for x, y in NAG]


def naegel(c, orte, null, p):
    for i, (u, v) in enumerate(orte):
        n = nb_[i % 4]; x, y = round((u - null[0]) * p), round((null[1] - v) * p); h, w = n.shape[:2]; yy, xx = np.mgrid[:h, :w]; m = np.clip((15 - np.hypot(xx - w / 2, yy - h / 2)) / 4, 0, 1)[..., None]
        c[y - 15:y - 15 + h, x - 15:x - 15 + w] = c[y - 15:y - 15 + h, x - 15:x - 15 + w] * (1 - m) + n * m
    return c


ohne = F.copy()                                       # Rueckseite: dieselben Bretter ohne Naegel, gespiegelt und kopfstehend je Brett
ohne = fuellen(ohne, ellipse(ohne, *[(x, y, 17, 17) for x, y in NAG]), None, 60, (26, 44))
j = 148
BK = ohne[:, ::-1].copy(); BK[4:j - 5] = BK[4:j - 5][::-1]; BK[j + 6:486] = BK[j + 6:486][::-1]
bk_n = [(-.34, .125), (.345, .118), (-.338, -.15), (.342, -.142)]
# ---- Seiten
S = ent(V, [(47, 215), (232, 420), (232, 895), (47, 668)], 900, 520)
S = fuellen(S, ellipse(S, *[(x, y, 46, 30) for x, y in ((122, 128), (810, 108), (120, 458), (778, 452))]), kasten(S, 30, 10, 850, 510), 70)
S = S[:, 30:855]; S = np.clip(S / (cv2.GaussianBlur(S, (0, 0), 90) @ LUM)[..., None] * (S @ LUM).mean(), 0, 1); S = cv2.resize(S, (round(.532 * pm), 490), interpolation=cv2.INTER_AREA)
zh = (F @ LUM).mean(); S = ton(hell(S, zh * .96), 1, .25); js = round(.148 * pm)
S2 = S[:, ::-1].copy(); S2[:js - 6] = S2[:js - 6][::-1]; S2[js + 6:] = S2[js + 6:][::-1]
s_n = [(-.235, .10), (.23, .108), (-.232, -.13), (.236, -.122)]
# ---- Deckel: Leisten und Seile herausnehmen
T = ent(V, [(34, 150), (1160, 66), (1503, 290), (225, 392)], 1250, 990); pt = 1250 / .78
T[:, 1225:] = T[:, 1224:1199:-1]
T = fuellen(T, np.maximum(kasten(T, 98, 0, 296, 990), kasten(T, 972, 0, 1250, 990)), kasten(T, 297, 0, 971, 990) * (1 - kasten(T, 790, 120, 971, 400)), 9, (70, 130), rand=16)
T = cv2.resize(T[:945], (1250, 990), interpolation=cv2.INTER_CUBIC)      # die abgebrochene Unterkante im Bild gehoert zur Fase
T = hell(T, zh * 1.06); jt = 435
hT = -.0024 * kerben(T, 15)
L1 = ent(V, [(166, 118), (232, 113), (414, 334), (337, 345)], 90, 900)[8:868, 14:84]; L2 = ent(V, [(996, 50), (1072, 45), (1376, 276), (1290, 289)], 90, 900)[8:868, 30:86]
L1, L2 = (hell(cv2.resize(x, (96, 917), interpolation=cv2.INTER_CUBIC), zh * 1.1) for x in (L1, L2))
# ---- Kufe (Seil heraus), Deckelkante, Stirnholz, Seil
KU = ent(V, [(238, 908), (1480, 815), (1478, 878), (243, 981)], 1250, 64); KU = np.concatenate([KU[:, 8:172], KU[:, 226:976], KU[:, 1024:1240]], 1); KU[-8:] = KU[-9:-17:-1]
KA = ent(V, [(500, 372), (1225, 316), (1225, 336), (500, 392)], 900, 30)
HI = ent(V, [(341, 349), (413, 338), (413, 362), (343, 369)], 150, 60); HI = np.concatenate([HI, HI[:, ::-1], HI[::-1], HI[::-1, ::-1]], 1)
SE = seilkarte(V, [(455, 895), (455, 555), (478.5, 555), (478.5, 895)], 680); PER = 64 / 2 / 1369.
if B:
    # zweite Kiste: Vorder- und Rueckseite tauschen das Holz, Mitte gespiegelt, grauer und dunkler, eigene Flecken; Naegel, Seil und Netz bleiben
    F, BK = BK.copy(), ohne.copy(); BK[j + 6:486] = BK[j + 6:486][::-1]
    hF = -.0024 * kerben(F, 13); F, hF = ruhig(F, hF, (.383 - .125) * pm, (.383 + .125) * pm, .169 * pm, .309 * pm)
    F, BK = ton(F, .94, .40), ton(BK, .94, .40); F = fleck(F, 940, 60, 110, 60, .5, rb); F = fleck(F, 90, 400, 90, 80, .45, rb)
    S, S2 = ton(S2, .95, .35), ton(S, .95, .35); T = T[:, ::-1].copy(); T[8:jt - 14] = T[8:jt - 14][::-1]; T[jt + 14:960] = T[jt + 14:960][::-1]; hT = -.0024 * kerben(T, 15)
    T = fleck(ton(T, .93, .4), 620, 700, 170, 120, .45, rb); L1, L2 = ton(L2[::-1], .95, .15), ton(L1[::-1], .95, .15); KU = ton(KU[:, ::-1], .92, .25); KA, HI = ton(KA, .9, .3), ton(HI, .9, .2)
F = naegel(F, nag_m, (-.383, .168), pm); BK = naegel(BK, bk_n, (-.383, .168), pm); S = naegel(S, s_n, (-.266, .168), pm); S2 = naegel(S2, s_n, (-.266, .168), pm)
dk = lambda n, w=34, st=.45: (1 - st * np.clip(1 - np.arange(n) / w, 0, 1)[:, None, None] ** 1.5).astype(np.float32)      # Schattenfuge unter dem Deckel
for c in (F, BK, S, S2): c *= dk(c.shape[0])
N = Netz(R); k = N.karte
k("F", F, .766, .358, hF); k("B", BK, .766, .358, -.0022 * kerben(BK, 13), .82); k("L", S, .532, .358, -.0016 * kerben(S, 11)); k("R", S2, .532, .358, -.0016 * kerben(S2, 11), .9)
k("T", T, .78, .618, hT); k("L1", L1.transpose(1, 0, 2)[::-1], .573, .06, -.0015 * kerben(L1, 9).T[::-1]); k("L2", L2.transpose(1, 0, 2)[::-1], .573, .06, -.0015 * kerben(L2, 9).T[::-1])
k("KU", KU, .78, .038, -.002 * kerben(KU, 9)); k("K", np.concatenate([KA, KA[::-1]]), .78, .058, None); k("H", HI, .62, .026, None); k("S", SE, 680 / 2 / 1369., .0265, .0022 * (cv2.GaussianBlur(SE @ LUM, (0, 0), 3) - (SE @ LUM).mean()) / .12, 2.); k("U", BK[180:470, 100:900] * .35, .78, .62, None, .15)
# ---- Netz
UB = -.175                                             # Unterkante der Bretter: Kufen 3,5 cm hoch, naeher am Bild als die 2 cm der Bauliste
js_ = .168 - 148 / pm                                 # Fuge vorn
us = [-.383, -.29, -.12, .12, .27, .383]; jj = .0022
w1, w2, w3, w4 = welle(3, .005), welle(4, .005), welle(5, .005), welle(6, .005)
fuge = lambda w: (lambda i, q: w(i, q) if q == 0 else 0.)
N.platte(VORN(.291), us, [js_ + jj, .168], .025, .003, "F", (-.383, .168), "ulr", ju=lambda j_, q: .0035 if q else w3(j_, 0), jv=lambda i, q: w1(i, 0) * .7 if q == 0 else 0.)
N.platte(VORN(.291), us, [UB, -.136, -.006, js_ - jj], .025, .003, "F", (-.383, .168), "olr", ju=lambda j_, q: w4(j_, q), jv=lambda i, q: w2(i, 1) * .7 if q else 0., feld=True)
N.platte(HINT(-.291), [-.383, -.1, .15, .383], [js_ + jj, .168], .025, .003, "B", (-.383, .168), "ulr", ju=lambda j_, q: w4(j_ + 4, q)); N.platte(HINT(-.291), [-.383, -.15, .1, .383], [UB, js_ - jj], .025, .003, "B", (-.383, .168), "olr", ju=lambda j_, q: w3(j_ + 4, q))
jS = .168 - js / pm
for s in (-1, 1):                                     # Innenseite der ueberstehenden Brettenden
    for z, q in ((-.266, 1), (.266, -1)): a, b = sorted((s * .365, s * .378)); p = [(a, UB, z), (b, UB, z), (b, .168, z), (a, .168, z)]; N.viereck(p if q > 0 else [p[1], p[0], p[3], p[2]], [(.343, .002), (.343, .015), (0, .015), (0, .002)], "H")
for ort, kk in ((LINK(-.374), "L"), (RECH(.374), "R")):
    N.platte(ort, [-.266, -.09, .08, .266], [jS + .002, .168], .012, .002, kk, (-.266, .168), "u", jv=lambda i, q: w1(i + 8, 0) * .6 if q == 0 else 0.); N.platte(ort, [-.266, .05, .266], [UB, jS - .002], .012, .002, kk, (-.266, .168), "o")
def dunkel(p):
    a, b = np.linalg.norm(np.subtract(p[1], p[0])), np.linalg.norm(np.subtract(p[2], p[1])); N.viereck(p, [(0, b), (a, b), (a, 0), (0, 0)], "U")
dunkel([(-.38, js_ - .015, .272), (.38, js_ - .015, .272), (.38, js_ + .015, .272), (-.38, js_ + .015, .272)]); dunkel([(.38, js_ - .015, -.272), (-.38, js_ - .015, -.272), (-.38, js_ + .015, -.272), (.38, js_ + .015, -.272)])
for s in (-1, 1): p = [(s * .363, jS - .015, -s * -.27), (s * .363, jS - .015, -s * .27), (s * .363, jS + .015, -s * .27), (s * .363, jS + .015, -s * -.27)]; dunkel(p)
zt = -.309 + jt / 990 * .618; TN = (-.39, .309)       # Deckel: v = -z
nut = {x: .0195 for x in (-.264, -.236, .236, .264)}; ut = [-.39, -.266, -.264, -.236, -.234, -.06, .1, .234, .236, .264, .266, .39]
N.platte(OBEN(.190), ut, [-.309, -.14, -zt - .003], .022, .004, "T", TN, "ulor", ju=lambda j_, q: w1(j_ + 12, q), jv=lambda i, q: nut.get(ut[i], w2(i + 12, 0) * .8 if 0 < i < 11 else 0.) if q == 0 else w3(i + 12, 1))
N.platte(OBEN(.190), [-.39, -.2, 0, .17, .39], [-zt + .003, .16, .291], .022, .004, "T", TN, "ulor", ju=lambda j_, q: w2(j_ + 20, q), jv=lambda i, q: w4(i + 12, q))
dunkel([(-.385, .172, zt + .02), (.385, .172, zt + .02), (.385, .172, zt - .02), (-.385, .172, zt - .02)])
dunkel([(-.39, .168, -.291), (.39, .168, -.291), (.39, .168, .309), (-.39, .168, .309)])
for x, kk in ((-.305, "L1"), (.305, "L2")):           # Leisten: laengs = z
    N.platte(lambda u, v, t, x=x: (x + v, .21 + t, u), [-.283, -.08, .1, .29], [-.03, .03], .02, .003, kk, (-.283, .03), "ulor", jv=lambda i, q, x=x: welle(9 + (x > 0), .0025)(i, q) if 0 < i < 3 else 0.)
kerb = [(-.39, -.265), (-.235, .235), (.265, .39)]    # Kufen mit Kerben fuer das Seil
for i, (a, b) in enumerate(kerb):
    N.platte(VORN(.309), [a, b] if i != 1 else [a, -.05, .11, b], [-.21, UB], .06, .003, "KU", (-.39, UB + .001), "ulor", kante="U", oben="K")
    N.kiste(a, b, -.21, UB, -.31, -.25, dict(F="KU", B="KU", L="H", R="H", O="K", U="U"), dict(F=(-.39, UB + .001), B=(-.39, UB + .001), L=(-.31, UB), R=(.25, UB), O=(-.39, .31), U=(-.39, .31)), seiten="FBLROU")
dunkel([(-.374, UB, -.25), (.374, UB, -.25), (.374, UB, .249), (-.374, UB, .249)])      # Boden nur zwischen den Kufen, keine doppelte Flaeche
N.viereck([(.387, -.21, .249), (-.387, -.21, .249), (-.387, UB, .249), (.387, UB, .249)], [(0, .036), (.774, .036), (.774, .001), (0, .001)], "KU")      # Rueckseite der vorderen Kufe
KT = .275                                             # Kerben hinter dem Seil mit Holz geschlossen: Wand, Unterseite, Decke
for a, b in ((-.265, -.235), (.235, .265)):
    N.viereck([(a, -.21, KT), (b, -.21, KT), (b, UB, KT), (a, UB, KT)], [(a + .39, .036), (b + .39, .036), (b + .39, .001), (a + .39, .001)], "KU"); N.viereck([(b, -.21, -KT), (a, -.21, -KT), (a, UB, -KT), (b, UB, -KT)], [(a + .39, .036), (b + .39, .036), (b + .39, .001), (a + .39, .001)], "KU")
    dunkel([(a, -.21, .249), (b, -.21, .249), (b, -.21, KT), (a, -.21, KT)]); dunkel([(a, -.21, -KT), (b, -.21, -KT), (b, -.21, -.25), (a, -.21, -.25)])
    dunkel([(a, UB, KT), (b, UB, KT), (b, UB, .291), (a, UB, .291)]); dunkel([(a, UB, -.291), (b, UB, -.291), (b, UB, -KT), (a, UB, -KT)])
# Seile
qv = 1 / np.sqrt(2)
for s in (-1, 1):
    x = s * SX; d = .0022 * s
    pf = [(x, -.207, .2985), (x + d, -.07, .2985), (x, .06, .2985), (x, .180, .2985), (x, .1945, .2925), (x, .1975, .280), (x - d, .1975, .09), (x + d, .1975, -.11), (x, .1975, -.283), (x, .1945, -.2965), (x, .178, -.3025), (x, .0, -.3025), (x, -.19, -.3025), (x, -.207, -.299)]
    au = [(0, 0, 1), (0, 0, 1), (0, 0, 1), (0, .3, 1), (0, 1, 1), (0, 1, .3), (0, 1, 0), (0, 1, 0), (0, 1, -.3), (0, 1, -1), (0, .2, -1), (0, 0, -1), (0, 0, -1), (0, -.3, -1)]
    N.strang(pf, au, .0075, .009, "S", PER)
    y = .078; z = .3025                               # Kreuzknoten wie im Bild: ein Strang von links oben nach rechts unten, der andere darueber
    N.strang([(x - .031, y + .006, .2965), (x - .013, y + .003, .3015), (x + .012, y - .008, .3015), (x + .033, y - .021, .2965)], [(-.25, 0, 1), (0, 0, 1), (0, 0, 1), (.25, 0, 1)], .0065, .0092, "S", PER, deckel=True, anfang=.01)
    N.strang([(x - .025, y - .021, .2965), (x - .010, y - .009, .3027), (x + .008, y + .004, .3027), (x + .023, y + .014, .2965)], [(-.25, 0, 1), (0, 0, 1), (0, 0, 1), (.25, 0, 1)], .0073, .0095, "S", PER, deckel=True, anfang=.02)
for (u, v) in nag_m: N.nagel(VORN(.291), u, v, .0085, .005, "F", (-.383, .168))
for (u, v) in bk_n: N.nagel(HINT(-.291), u, v, .0085, .005, "B", (-.383, .168))
for (u, v) in s_n: N.nagel(LINK(-.374), u, v, .0085, .005, "L", (-.266, .168)); N.nagel(RECH(.374), u, v, .0085, .005, "R", (-.266, .168))
met = {q: [(u - n0, .168 - v, .0075) for u, v in o] for q, o, n0 in (("F", nag_m, -.383), ("B", bk_n, -.383), ("L", s_n, -.266), ("R", s_n, -.266))}
N.fertig(Z, "kiste_c", metall=met)
# ---- Fernstufen: geschlossene Quader mit denselben Karten
ne = dict(F=(-.383, .168), B=(-.383, .168), L=(-.279, .168), R=(-.279, .168), O=TN); ka = dict(F="F", B="B", L="L", R="R", O="T", U="U")
for st in (1, 2):
    M = N.leer(); M.kiste(-.383, .383, UB, .168, -.291, .291, ka, ne, feld=True, seiten="FBLR"); kq = dict(F="K", B="K", L="H", R="H", O="T", U="U"); kn = dict(F=(-.39, .19), B=(-.39, .19), L=(-.31, .19), R=(-.31, .19), O=TN, U=(-.39, .31))
    M.kiste(-.39, .39, .168, .19, -.291, .309, kq, kn, seiten="FBLROU")
    for x, kk in ((-.305, "L1"), (.305, "L2")):
        f = lambda a, b, c: (x + b, c, a)
        M.viereck([f(-.283, -.03, .21), f(.29, -.03, .21), f(.29, .03, .21), f(-.283, .03, .21)], [(0, .06), (.573, .06), (.573, 0), (0, 0)], kk)
        M.viereck([(x - .03, .19, .29), (x + .03, .19, .29), (x + .03, .21, .29), (x - .03, .21, .29)], [(0, .02), (.06, .02), (.06, 0), (0, 0)], "H")
        for q in (-1, 1): p = [f(-q * -.283, q * .03, .19), f(-q * .29, q * .03, .19), f(-q * .29, q * .03, .21), f(-q * -.283, q * .03, .21)] if q < 0 else [f(.29, .03, .19), f(-.283, .03, .19), f(-.283, .03, .21), f(.29, .03, .21)]; M.viereck(p, [(0, .02), (.573, .02), (.573, 0), (0, 0)], kk)
    for a, b in (kerb if st == 1 else [(-.39, .39)]):
        for z0, z1 in ((.249, .309), (-.31, -.25)): M.kiste(a, b, -.21, UB, z0, z1, dict(F="KU", B="KU", L="H", R="H", O="K", U="U"), dict(F=(-.39, UB + .001), B=(-.39, UB + .001), L=(z0, UB), R=(-z1, UB), O=(-.39, -z0), U=(-.39, .31)), seiten="FBLROU")
    M.viereck([(-.383, UB, -.25), (.383, UB, -.25), (.383, UB, .249), (-.383, UB, .249)], [(0, 0), (.766, 0), (.766, .499), (0, .499)], "U")
    if st == 1:                                       # Kerben: Wand hinter dem Seil und Decke
        for a, b in ((-.265, -.235), (.235, .265)):
            uv = [(a + .39, .036), (b + .39, .036), (b + .39, .001), (a + .39, .001)]; M.viereck([(a, -.21, .249), (b, -.21, .249), (b, UB, .249), (a, UB, .249)], uv, "KU"); M.viereck([(b, -.21, -.25), (a, -.21, -.25), (a, UB, -.25), (b, UB, -.25)], uv, "KU")
            for z0, z1 in ((.249, .291), (-.291, -.25)): M.viereck([(a, UB, z0), (b, UB, z0), (b, UB, z1), (a, UB, z1)], [(0, 0), (.03, 0), (.03, z1 - z0), (0, z1 - z0)], "U")
    for s in (-1, 1):                                 # Seil als Winkel (Dach), in der letzten Stufe als flacher Streifen
        x = s * SX; pf = [(x, -.2, .2985), (x, -.01, .2985), (x, .185, .2985), (x, .1975, .285), (x, .1975, .095), (x, .1975, -.1), (x, .1975, -.29), (x, .18, -.3025), (x, -.01, -.3025), (x, -.2, -.3025)]; au = [(0, 0, 1)] * 2 + [(0, .5, 1), (0, 1, .5), (0, 1, 0), (0, 1, 0), (0, 1, -.5), (0, .5, -1), (0, 0, -1), (0, 0, -1)]
        if st == 1:
            M.strang(pf, au, .0075, .009, "S", PER, teile=2)
            for (a, b), (c, d) in (((-.031, .084), (.033, .057)), ((-.025, .057), (.023, .092))): M.strang([(x + a, b, .3015), (x + c, d, .3015)], [(0, 0, 1)] * 2, .0075, .0092, "S", PER, teile=2)
        else:
            for a, b in ((0, 1), (1, 2), (3, 4), (4, 5), (5, 6)):
                q, w = np.array(pf[a]), np.array(pf[b]); o = np.array([0, 0, .0075]) if b < 3 else np.array([0, .0075, 0]); e = np.array([.009, 0, 0]); M.viereck([q - e + o, q + e + o, w + e + o, w - e + o], [(0, 0), (0, .026), (.195, .026), (.195, 0)], "S")
    M.speichern(Z, "kiste_c_fern%d" % st)
cv2.imwrite(Z + "/vorn.png", F * 255); cv2.imwrite(Z + "/deckel.png", T * 255); cv2.imwrite(Z + "/seite.png", S * 255); cv2.imwrite(Z + "/rueck.png", BK * 255)
