# kiste_a.py - helle Nagelkiste A: py kiste_a.py <vorlagen/kiste_a.png> <zielordner> [b]   (b = zweite Farbfassung, gleiches Netz)
# AUSGABE wie kiste_c.py, Name kiste_a. Kasten 74 x 61 cm, dazu 2 cm Seil je Schmalseite und 5 mm Naegel vorn und hinten
import sys, cv2, numpy as np
from kiste_gemein import *
V = cv2.imread(sys.argv[1]).astype(np.float32) / 255; Z = sys.argv[2]; B = len(sys.argv) > 3 and sys.argv[3] == "b"; rb = np.random.default_rng(43); R = 655.
YD = .183                                             # Deckelunterkante
F = ent(V, [(316, 424), (1485, 298), (1474, 806), (314, 960)], 1250, 560)
F[:, 1240:] = F[:, 1239:1229:-1]
n1 = F[25:55, 28:58].copy()                           # Nagelbilder fuer versetzte Naegel
n2, n3, n4 = F[506:536, 679:709].copy(), F[202:232, 16:46].copy(), F[371:401, 1207:1237].copy(); nb_ = [n1, n2, n3, n4]
um = np.zeros((560, 1250), np.uint8)                  # Dolch samt Sengrand
cv2.fillPoly(um, [np.int32([(455, 330), (560, 295), (740, 235), (878, 220), (878, 250), (770, 300), (590, 375), (480, 398)])], 1); cv2.fillPoly(um, [np.int32([(490, 250), (545, 246), (598, 412), (540, 434)])], 1); um |= ellipse(F, (446, 370, 50, 50))
F = fuellen(F, um, kasten(F, 60, 178, 1050, 500) * (1 - kasten(F, 60, 178, 270, 420)))
# mittlere Naegel samt Rostspuren heraus (werden neu gesetzt), auch die halben am Deckelrand
F = fuellen(F, np.maximum.reduce([kasten(F, 250, 0, 298, 135), kasten(F, 588, 0, 632, 60), kasten(F, 998, 0, 1042, 70)]), kasten(F, 80, 0, 1130, 158), 40, (30, 70)); F = fuellen(F, np.maximum(ellipse(F, (340, 530, 18, 17)), kasten(F, 672, 505, 716, 560)), kasten(F, 130, 440, 1180, 560), 40, (28, 60))
F, neu = schnitt(F, [(300, 398), (905, 1003)], 40)
SOLL = round(.74 * 560 / .393); print("Vorderseite", F.shape[1], "Soll", SOLL); F = cv2.resize(F, (SOLL, 560), interpolation=cv2.INTER_AREA); W = SOLL; pm = W / .74; hx = lambda x: neu(x) * W / (1250 - 196)
hF = -.0018 * kerben(F, 11); F, hF = ruhig(F, hF, (.37 - .125) * pm, (.37 + .125) * pm, (YD + .001) * pm, (YD + .141) * pm)
ALT = [(43, 40), (43, 139), (1218, 41), (1222, 137), (31, 217), (33, 411), (31, 522), (1220, 522), (1222, 386), (1224, 204)]
alt = [(hx(x) / pm - .37, YD - y / pm) for x, y in ALT]
neu_n = [(-.205, .1745), (.012, .1755), (.222, .1745), (-.165, -.186), (.055, -.184)]      # Kante unter dem Deckel und unten


def naegel(c, orte, null, p, rost=()):
    for i, (u, v) in enumerate(orte):
        n = nb_[i % 4]; x, y = round((u - null[0]) * p), round((null[1] - v) * p); h, w = c.shape[:2]
        if i in rost:                                 # Rostfahne: malnehmen
            yy, xx = np.mgrid[:h, :w].astype(np.float32); l = 60 + 25 * (i % 3); f = np.exp(-((xx - x - 2 * np.sin(yy / 17)) / (3.2 + (yy - y) * .02).clip(2)) ** 2) * np.clip((yy - y) / 6, 0, 1) * np.clip(1 - (yy - y) / l, 0, 1); c = c * (1 - .75 * f[..., None] * (1 - np.float32([.30, .52, .82])))
        yy, xx = np.mgrid[:30, :30]; m = np.clip((13.5 - np.hypot(xx - 15, yy - 15)) / 4, 0, 1)[..., None]
        y0, x0 = max(y - 15, 0), max(x - 15, 0); y1, x1 = min(y + 15, h), min(x + 15, w); s = (slice(y0 - y + 15, y1 - y + 15), slice(x0 - x + 15, x1 - x + 15)); c[y0:y1, x0:x1] = c[y0:y1, x0:x1] * (1 - m[s]) + n[s] * m[s]
    return c


j = 167
ohne = fuellen(F, ellipse(F, *[((u + .37) * pm, (YD - v) * pm, 17, 17) for u, v in alt]), None, 70, (26, 44))
BK = ohne[:, ::-1].copy(); BK[4:j - 5] = BK[4:j - 5][::-1]; BK[j + 6:554] = BK[j + 6:554][::-1]
bk_n = [(-.345, .15), (-.342, .09), (.344, .152), (.342, .085), (-.345, .02), (-.343, -.18), (.345, .025), (.343, -.178), (-.12, .1745), (.15, .1745)]
# ---- Seite: Griffseil und Loecher aus dem Bild nehmen, Loecher neu
S = ent(V, [(66, 220), (302, 412), (300, 943), (68, 708)], 950, 560); S[:, 930:] = S[:, 929:909:-1]
um = ellipse(S, (240, 165, 70, 55), (705, 140, 70, 55)); cv2.polylines(um, [np.int32([(200, 185), (150, 240), (165, 285), (240, 325), (370, 345), (480, 325), (600, 265), (700, 175)])], False, 1, 105); um[:90] = 0
S = fuellen(S, um, kasten(S, 10, 10, 928, 552) * (1 - ellipse(S, (298, 480, 130, 100))), 260, (46, 120), rand=12)
S = np.clip(S / (cv2.GaussianBlur(S, (0, 0), 110) @ LUM)[..., None] * (S @ LUM).mean(), 0, 1); S = cv2.resize(S, (round(.56 * pm), 560), interpolation=cv2.INTER_AREA)
zh = (F @ LUM).mean(); S = hell(S, zh * .97)
S2 = S[:, ::-1].copy(); S2 = S2[::-1].copy()
GR, GH, LO = .136, .078, .0165                        # Griff: halber Lochabstand, Hoehe, Lochhalbmesser
T = ent(V, [(62, 182), (1082, 78), (1484, 268), (316, 392)], 1250, 1000)
TN_ = [(48, 192), (48, 342), (46, 554), (45, 690), (43, 832), (49, 953), (337, 962), (617, 945), (820, 966), (1066, 965), (1225, 928), (1238, 784), (1237, 672), (1239, 572), (1230, 333), (1232, 227)]
hin = np.maximum.reduce([kasten(T, 0, 0, 1250, 24)] + [ellipse(T, (x, y, 24, 36)) for x, y in TN_])
T = fuellen(T, hin, kasten(T, 70, 26, 1205, 990), 60, (44, 60)); T = hell(T, zh * 1.05); jt = (290, 640)
# Naegel im Deckel: buendig, nur Bild und Vertiefung, damit die Oberseite eben traegt
pt = 1250 / .744; DN = [(48, 60), (300, 45), (620, 47), (915, 44), (1205, 58), (46, 225), (1206, 232), (50, 340), (47, 560), (1204, 335), (1206, 575), (48, 700), (45, 835), (1207, 690), (1204, 850), (50, 950), (338, 955), (617, 948), (822, 958), (1066, 955), (1206, 944)]
def deckelnaegel(c):
    h = -.0018 * kerben(c, 13)
    for i, (x, y) in enumerate(DN):
        n = cv2.resize(nb_[i % 4], (36, 36), interpolation=cv2.INTER_CUBIC); yy, xx = np.mgrid[:36, :36]; r = np.hypot(xx - 18, yy - 18); m = np.clip((15.5 - r) / 4, 0, 1)[..., None]
        s = (slice(y - 18, y + 18), slice(x - 18, x + 18)); c[s] = c[s] * (1 - .35 * np.clip((19 - r) / 5, 0, 1)[..., None]); c[s] = c[s] * (1 - m) + n * m; h[s] = h[s] * (1 - m[..., 0]) + .0022 * np.clip(1 - r / 15, 0, 1)
    return c, h
KA = ent(V, [(330, 395), (1470, 274), (1470, 288), (330, 409)], 1250, 32)
HI = ent(V, [(303, 565), (303, 440), (316, 440), (316, 565)], 260, 30); HI = np.concatenate([HI, HI[:, ::-1]], 1); HI = hell(HI, zh * .85)
C_ = cv2.imread(sys.argv[1].replace("kiste_a", "kiste_c")).astype(np.float32) / 255      # gerades Seil gibt es nur im Bild C (Griffseil im Bild A ist gekruemmt)
SE = hell(seilkarte(C_, [(455, 895), (455, 555), (478.5, 555), (478.5, 895)], 680), .40); PER = 64 / 2 / 1369.
if B:
    # zweite Kiste: andere Bretter vorn (Rueckseite), Seiten und Deckel gewendet, etwas grauer und dunkler, eigene Flecken; Naegel und Netz bleiben
    F, BK = BK.copy(), ohne.copy(); BK[j + 6:554] = BK[j + 6:554][::-1]; hF = -.0018 * kerben(F, 11); F, hF = ruhig(F, hF, (.37 - .125) * pm, (.37 + .125) * pm, (YD + .001) * pm, (YD + .141) * pm)
    g = (.90, .97, 1.02); F, BK = ton(F, .90, .22, g), ton(BK, .90, .22, g); F = fleck(F, 930, 90, 130, 60, .5, rb); F = fleck(F, 110, 470, 120, 80, .45, rb); S, S2 = ton(S2, .9, .2, g), ton(S, .9, .2, g)
    T = T[:, ::-1].copy()
    for a, b in ((8, jt[0] - 12), (jt[0] + 12, jt[1] - 12), (jt[1] + 12, 985)): T[a:b] = T[a:b][::-1]
    T = fleck(ton(T, .90, .22, g), 700, 480, 190, 110, .45, rb); KA, HI = ton(KA, .92, .15, g), ton(HI, .92, .15, g)
else: F = ohne.copy()
T, hT = deckelnaegel(T); fn = alt + neu_n; F = naegel(F, fn, (-.37, YD), pm, (0, 5, 10, 11, 12, 14)); BK = naegel(BK, bk_n, (-.37, YD), pm, (0, 3, 8))
yy, xx = np.mgrid[:560, :S.shape[1]].astype(np.float32); hS = {}
def loecher(c):
    h = -.0016 * kerben(c, 11)
    for q in (-1, 1):
        d = np.hypot(xx / pm - .28 - q * GR, YD - yy / pm - GH); m = np.clip((LO - d) / .0012, 0, 1); c = c * (1 - .35 * np.exp(-((d - LO).clip(0) / .006) ** 2))[..., None]; c = c * (1 - m[..., None]) + np.float32([.03, .05, .075]) * m[..., None]; h = h * (1 - m)
    # weicher Anliegeschatten unter der Schlaufe
    p = np.int32([[(q + .28) * pm, (YD - GH + .125 * np.sqrt(max(1 - (q / GR) ** 2, 0))) * pm + 7] for q in np.linspace(-GR, GR, 60)]); s = np.zeros(c.shape[:2], np.float32); cv2.polylines(s, [p], False, 1., 20); return c * (1 - .32 * cv2.GaussianBlur(s, (0, 0), 6))[..., None], h
S, hS1 = loecher(S); S2, hS2 = loecher(S2)
dk = lambda n, w=20, st=.35: (1 - st * np.clip(1 - np.arange(n) / w, 0, 1)[:, None, None] ** 1.5).astype(np.float32)
for c in (F, BK, S, S2): c *= dk(560)
N = Netz(R); k = N.karte
k("F", F, .74, .393, hF); k("B", BK, .74, .393, -.0018 * kerben(BK, 11), .74); k("L", S, .56, .393, hS1, .86); k("R", S2, .56, .393, hS2, .80); k("T", T, .744, .614, hT)
k("K", KA, .744, .028, -.001 * kerben(KA, 7)); k("H", HI, .62, .028, None); k("S", SE, 680 / 2 / 1369., .0472, .0022 * (cv2.GaussianBlur(SE @ LUM, (0, 0), 3) - (SE @ LUM).mean()) / .12, 1.6); k("U", BK[200:540, 100:900] * .35, .78, .62, None, .15)
# ---- Netz
js_ = YD - j / pm; g = .0016
w1, w2, w3, w4 = (welle(q, .0035) for q in (13, 14, 15, 16)); NF = (-.37, YD)
us = [-.37, -.25, -.12, .12, .25, .37]; mitte = lambda w, q0: (lambda i, q: w(i, 0) * .7 if q == q0 and 0 < i < 5 else 0.)
N.platte(VORN(.305), us, [js_ + g, .13, YD], .025, .003, "F", NF, "ulr", ju=lambda j_, q: w3(j_, q), jv=mitte(w1, 0)); N.platte(VORN(.305), us, [-.21, -.136, -.006, js_ - g], .025, .003, "F", NF, "ulor", ju=lambda j_, q: w4(j_, q), jv=mitte(w2, 1), feld=True)
N.platte(HINT(-.305), [-.37, -.1, .15, .37], [js_ + g, YD], .025, .003, "B", NF, "ulr", ju=lambda j_, q: w4(j_ + 5, q)); N.platte(HINT(-.305), [-.37, -.15, .1, .37], [-.21, js_ - g], .025, .003, "B", NF, "ulor", ju=lambda j_, q: w3(j_ + 5, q))
for ort, kk in ((LINK(-.366), "L"), (RECH(.366), "R")): N.platte(ort, [-.28, -.1, .1, .28], [-.21, YD], .012, .0045, kk, (-.28, YD), "u")
def dunkel(p):
    a, b = np.linalg.norm(np.subtract(p[1], p[0])), np.linalg.norm(np.subtract(p[2], p[1])); N.viereck(p, [(0, b), (a, b), (a, 0), (0, 0)], "U")
dunkel([(-.368, js_ - .012, .288), (.368, js_ - .012, .288), (.368, js_ + .012, .288), (-.368, js_ + .012, .288)]); dunkel([(.368, js_ - .012, -.288), (-.368, js_ - .012, -.288), (-.368, js_ + .012, -.288), (.368, js_ + .012, -.288)])
dunkel([(-.354, -.21, -.28), (.354, -.21, -.28), (.354, -.21, .28), (-.354, -.21, .28)])      # buendig, stoesst an die Brettunterseiten
zj = [-.307 + q / 1000 * .614 for q in jt]; TN = (-.372, .307); w5, w6 = welle(17, .004), welle(18, .004)
for nr, (a, b) in enumerate(((-.307, zj[0]), (zj[0], zj[1]), (zj[1], .307))):      # drei Deckelbretter, v = -z, Oberseite eben auf 0,21
    ua = [-.372, -.2, -.03, .16, .372]; va = [-b + (g if nr < 2 else 0), -(a + b) / 2, -a - (g if nr else 0)]
    N.platte(OBEN(.21), ua, va, .027, .004, "T", TN, "ulor", ju=lambda j_, q, nr=nr: w5(j_ + 4 * nr, q) if j_ != 1 or nr == 1 else 0., jv=lambda i, q, nr=nr: w6(i + 6 * nr, q) if 0 < i < 4 else 0.)
for z in zj: dunkel([(-.37, .186, z + .015), (.37, .186, z + .015), (.37, .186, z - .015), (-.37, .186, z - .015)])
for s in (-1, 1):                                     # Griffseil: 2 cm dick, liegt fast am Holz
    w = np.radians(np.linspace(0, 180, 11)); pf = [(s * .361, GH + .004, -GR * 1.0)] + [(s * (.380 if 0 < i < 10 else .3745), GH - .125 * np.sin(q) ** .9, -GR * np.cos(q)) for i, q in enumerate(w)] + [(s * .361, GH + .004, GR * 1.0)]
    N.strang(pf, [(s, .9, 0)] + [(s, 0, 0)] * 11 + [(s, .9, 0)], .010, .010, "S", PER, winkel=(-135, 135), teile=6)
for (u, v) in fn: N.nagel(VORN(.305), u, v, .0082, .005, "F", NF)
for (u, v) in bk_n: N.nagel(HINT(-.305), u, v, .0082, .005, "B", NF)
met = {"F": [(u + .37, YD - v, .0072) for u, v in fn], "B": [(u + .37, YD - v, .0072) for u, v in bk_n], "T": [(x / pt, y / pt, .0085) for x, y in DN]}
N.fertig(Z, "kiste_a", metall=met)
ne = dict(F=NF, B=NF, L=(-.2925, YD), R=(-.2925, YD)); ka = dict(F="F", B="B", L="L", R="R")
for st in (1, 2):
    M = N.leer(); M.kiste(-.37, .37, -.21, YD, -.305, .305, ka, ne, feld=True, seiten="FBLR"); M.viereck([(-.37, -.21, -.305), (.37, -.21, -.305), (.37, -.21, .305), (-.37, -.21, .305)], [(0, 0), (.74, 0), (.74, .61), (0, .61)], "U")
    M.kiste(-.372, .372, YD, .21, -.307, .307, dict(F="K", B="K", L="H", R="H", O="T"), dict(F=(-.372, .21), B=(-.372, .21), L=(-.307, .21), R=(-.307, .21), O=TN), seiten="FBLRO")
    for s in (-1, 1):
        w = np.radians(np.linspace(0, 180, 7 if st == 1 else 4)); pf = [(s * .380, GH - .125 * np.sin(q) ** .9, -GR * np.cos(q)) for q in w]
        M.strang(pf, [(s, 0, 0)] * len(pf), .010, .010, "S", PER, teile=2)
    M.speichern(Z, "kiste_a_fern%d" % st)
for n, c in (("vorn", F), ("deckel", T), ("seite", S), ("rueck", BK)): cv2.imwrite(Z + "/%s.png" % n, (np.clip(c, 0, 1) * 255).astype(np.uint8))
