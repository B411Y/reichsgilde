# kiste_brand.py - Brandzeichen als durchscheinende Bilder: py kiste_brand.py <holzkisten/zeichen> <zielordner> ware ...
# AUSGABE je Ware: brand_<ware>.png 512x256 RGBA (Farbe zum Malnehmen, Deckung) und brand_<ware>_normal.png 256x128 (vertieft). Feld 24 x 13 cm, Rand ganz durchsichtig
import cv2, numpy as np, sys
q, z = sys.argv[1:3]; W, H = 1024, 512
for i, w in enumerate(sys.argv[3:]):
    r = np.random.default_rng(100 + i); m = 1 - cv2.resize(cv2.imread("%s/%s.png" % (q, w), 0), (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    rau = lambda a, b: (lambda n: (n - n.mean()) / n.std())(cv2.GaussianBlur(r.standard_normal((H, W)).astype(np.float32), (0, 0), sigmaX=a, sigmaY=b))
    weich = lambda s: cv2.GaussianBlur(m, (0, 0), s)
    grob, fein, faser = rau(26, 14), rau(1.6, 1.6), rau(22, 1.3)
    kern = np.clip((weich(3) - .5 + .035 * fein + .045 * grob) * 7 + .5, 0, 1)
    # Sengrand aussen breit (rund 1 cm wie im Vorlagebild); in umschlossenen hellen Stellen (Sichel, Loecher, Ring) schmal, damit sie hell bleiben
    _, nr = cv2.connectedComponents((m < .5).astype(np.uint8)); innen = ((nr > 0) & (nr != nr[2, 2])).astype(np.uint8); innen = cv2.dilate(innen, np.ones((9, 9), np.uint8)) > 0
    stoer = 1 + .20 * grob + .10 * fein; aussen = np.clip(weich(27) * 2.3 * stoer, 0, 1) ** 1.25 * .95; schmal = np.clip(weich(9) * 1.3 * stoer, 0, 1) ** 1.6 * .8; seng = np.where(innen, schmal, aussen)
    abrieb = np.clip((faser * .8 + fein * .5 + grob * .35 - 1.75) * .8, 0, .65)                 # helle Fasern, abgerieben
    ak = kern * (.97 - abrieb); dunkel = np.clip(.5 + .5 * grob, 0, 1)[..., None]
    fk = np.float32([.27, .235, .225]) * dunkel + np.float32([.37, .36, .37]) * (1 - dunkel); fk = np.clip(fk * (1 + .10 * fein[..., None]), 0, 1); fs = np.float32([.33, .56, .83])      # BGR
    a = 1 - (1 - ak) * (1 - seng); f = (fk * ak[..., None] + fs * (seng * (1 - ak))[..., None]) / np.maximum(a, 1e-3)[..., None]
    yy, xx = np.mgrid[:H, :W]; rand = np.clip((np.minimum(np.minimum(xx, W - 1 - xx), np.minimum(yy, H - 1 - yy)) - 10) / 10, 0, 1); a = a * rand; f = np.where(a[..., None] > .004, f, fs)
    aus = cv2.resize(np.dstack([f, a]), (512, 256), interpolation=cv2.INTER_AREA); aus[:4] *= [1, 1, 1, 0]; aus[-4:] *= [1, 1, 1, 0]; aus[:, :4] *= [1, 1, 1, 0]; aus[:, -4:] *= [1, 1, 1, 0]
    cv2.imwrite("%s/brand_%s.png" % (z, w), (np.clip(aus, 0, 1) * 255 + .5).astype(np.uint8))
    h = -.0016 * cv2.GaussianBlur(kern, (0, 0), 4) + .0002 * faser * kern; n = np.dstack([-np.gradient(h, axis=1) * W / .24, np.gradient(h, axis=0) * H / .13, np.ones_like(h)])
    n = cv2.resize(n, (256, 128), interpolation=cv2.INTER_AREA); n /= np.linalg.norm(n, axis=-1, keepdims=True); cv2.imwrite("%s/brand_%s_normal.png" % (z, w), ((n[..., ::-1] * .5 + .5) * 255 + .5).astype(np.uint8))
