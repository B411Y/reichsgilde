# Runde 3: macht aus roh/ die Bauteile in img/. Aufruf: <python mit PIL und numpy> -I bildbau.py [stein] [pergament] [stahl] [holz] [schatten]
import os, sys, json
import numpy as np
from PIL import Image, ImageFilter
HIER = os.path.dirname(os.path.abspath(__file__))
ROH, IMG = HIER + '/../roh/', HIER + '/../img/'
L = Image.LANCZOS
WAS = sys.argv[1:] or ['stein', 'pergament', 'stahl', 'holz']
def lade(n): return np.asarray(Image.open(ROH + n + '.png').convert('RGB')).astype(np.float32) / 255
def bild(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA' if a.shape[2] == 4 else 'RGB')
def sichere(a, n, q=90, groesse=None):
    b = bild(a) if isinstance(a, np.ndarray) else a
    if groesse: b = b.resize(groesse, L)
    b.save(IMG + n + '.webp', quality=q, method=6); print(n, b.size, b.mode)
def rampe(n): return np.linspace(0, 1, n, dtype=np.float32)

# ---------------- Steinrand aus Beispiel 5: vier Ecken, vier kachelbare Kanten ----------------
if 'stein' in WAS:
    a = lade('beispiel_5'); H, W, _ = a.shape; D = 56            # D = Dicke des Steinbands samt gemaltem Schatten
    # Fugenmitten (gemessen): Kanten werden von Fuge zu Fuge geschnitten, damit sie nahtlos kacheln
    oben, unten, links, rechts = (90, 1433), (133, 1396), (147, 907), (121, 882)
    sichere(a[0:D, oben[0]:oben[1]], 'stein_kante_o', 88)
    sichere(a[H - D:H, unten[0]:unten[1]], 'stein_kante_u', 88)
    sichere(a[links[0]:links[1], 0:D], 'stein_kante_l', 88)
    sichere(a[rechts[0]:rechts[1], W - D:W], 'stein_kante_r', 88)
    # Ecken Runde 4: je ein eigener, plastischer Eckstein (gemalt, vier verschiedene), bis zur Fugenmitte ausgeschnitten,
    # in Farbe und Kontrast an den Bruchstein der Kanten angeglichen. Der Eckstein fuellt die ganze Ecke (56 x 56).
    e4 = lade('ecksteine'); n4 = e4.shape[0]; fx, fy_l, fy_r = 626, 625, 618
    ziel = a[4:40, 300:1200].reshape(-1, 3); zm, zs = ziel.mean(axis=0), ziel.std(axis=0)
    def eckstein(x0, y0, x1, y1, name):
        t = e4[y0:y1, x0:x1]; q = t.reshape(-1, 3)
        t = np.clip((t - q.mean(axis=0)) / q.std(axis=0) * zs * 1.15 + zm, 0, 1)
        sichere(t, name, 92, (D, D))
    eckstein(0, 0, fx, fy_l, 'stein_ecke_ol'); eckstein(fx, 0, n4, fy_r, 'stein_ecke_or')
    eckstein(0, fy_l, fx, n4, 'stein_ecke_ul'); eckstein(fx, fy_r, n4, n4, 'stein_ecke_ur')

# ---------------- Pergament aus Beispiel 4: Neun-Felder-Bild, Ecken fest, Kanten und Mitte nahtlos kachelbar ----------------
if 'pergament' in WAS:
    a = lade('beispiel_4'); H, W, _ = a.shape
    lum = a.mean(axis=2)
    al = np.clip((lum - 0.45) / 0.11, 0, 1)                      # Pergament hell, Eichenholz dunkel
    al[:70] = 0; al[H - 70:] = 0; al[:, :70] = 0; al[:, W - 70:] = 0   # der helle Steinrand gehoert nicht dazu
    # dunkle Knickfalten der eingerollten Ecken gehoeren zum Blatt: schmale Luecken schliessen (erst weiten, dann schrumpfen)
    al = np.asarray(Image.fromarray((al * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.MinFilter(11)).filter(ImageFilter.GaussianBlur(0.6))).astype(np.float32) / 255
    ys = np.where((al > .5).any(axis=1))[0]; xs = np.where((al > .5).any(axis=0))[0]
    R = 6; X0, X1, Y0, Y1 = xs[0] - R, xs[-1] + 1 + R, ys[0] - R, ys[-1] + 1 + R
    print('Pergament im Beispiel:', X0, X1, Y0, Y1)
    p = np.dstack([a, al])[Y0:Y1, X0:X1]; h, w, _ = p.shape
    C, T, U = 104, 512, 40                                       # Ecke, Kachellaenge, Ueberblendung
    # Mitte: grossflaechige Helligkeitsunterschiede herausnehmen, dann periodisch machen
    def flach(t):
        g = np.asarray(Image.fromarray((np.clip(t, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(48))).astype(np.float32) / 255
        return t - g + t.reshape(-1, 3).mean(axis=0)
    def periodisch(t, n, achse):
        # t ist n + U lang; die letzten U Spalten/Zeilen werden in den Anfang geblendet
        t = np.moveaxis(t, achse, 1); r = rampe(U)[None, :, None]
        kopf = t[:, :U] * r + t[:, n:n + U] * (1 - r)
        aus = np.concatenate([kopf, t[:, U:n]], axis=1)
        return np.moveaxis(aus, 1, achse)
    my, mx = (h - T - U) // 2, (w - T - U) // 2
    mitte = flach(p[my:my + T + U, mx:mx + T + U, :3])
    mitte = periodisch(periodisch(mitte, T, 1), T, 0)
    sichere(mitte, 'pergament_mitte', 88)                         # glattes Blatt ohne Rand, nahtlos kachelbar
    def kante(streifen, achse_laenge):
        # streifen: quer C, laengs T + U; laengs periodisch, laengs geglaettete Helligkeit, innen in die Mitte ueberblendet
        s = np.moveaxis(streifen, achse_laenge, 1)               # jetzt (C, T+U, 4), Zeile 0 = aussen
        s = periodisch(s, T, 1)
        zeile = s[C - 30:, :, :3].mean(axis=(0, 2)); glatt = np.convolve(np.tile(zeile, 3), np.ones(65) / 65, 'same')[T:2 * T]
        s[:, :, :3] *= (glatt.mean() / glatt)[None, :, None]
        return s
    def einblenden(s, mit):
        # innere U Zeilen in die periodische Mitte ueberblenden (mit: Zeilen der Mitte, die innen anschliessen)
        r = rampe(U)[:, None, None]
        s[C - U:, :, :3] = s[C - U:, :, :3] * (1 - r) + mit * r
        s[C - U:, :, 3] = np.maximum(s[C - U:, :, 3], r[:, :, 0])
        return s
    ax = (w - T - U) // 2; ay = (h - T - U) // 2
    ko = einblenden(kante(p[0:C, ax:ax + T + U].copy(), 1), mitte[T - U:T])                         # oben: aussen = Zeile 0
    ku = einblenden(kante(p[h - C:h, ax:ax + T + U][::-1].copy(), 1), mitte[0:U][::-1])[::-1]       # unten gespiegelt bearbeitet
    kl = einblenden(kante(np.transpose(p[ay:ay + T + U, 0:C], (1, 0, 2)).copy(), 1), np.transpose(mitte[:, T - U:T], (1, 0, 2)))
    kl = np.transpose(kl, (1, 0, 2))
    kr = einblenden(kante(np.transpose(p[ay:ay + T + U, w - C:w][:, ::-1], (1, 0, 2)).copy(), 1), np.transpose(mitte[:, 0:U][:, ::-1], (1, 0, 2)))
    kr = np.transpose(kr, (1, 0, 2))[:, ::-1]
    # Ecken: innere Enden in die periodische Fortsetzung der anschliessenden Kanten ueberblenden
    def ecke(e, waag, senk, links_, oben_):
        e = e.copy(); r = rampe(U)
        if links_: e[:, C - U:] = e[:, C - U:] * (1 - r[None, :, None]) + waag[:, T - U:T] * r[None, :, None]
        else:      e[:, :U] = e[:, :U] * r[None, :, None] + waag[:, 0:U] * (1 - r[None, :, None])
        if oben_:  e[C - U:, :] = e[C - U:, :] * (1 - r[:, None, None]) + senk[T - U:T, :] * r[:, None, None]
        else:      e[:U, :] = e[:U, :] * r[:, None, None] + senk[0:U, :] * (1 - r[:, None, None])
        return e
    neun = np.zeros((C + T + C, C + T + C, 4), np.float32)
    neun[C:C + T, C:C + T, :3] = mitte; neun[C:C + T, C:C + T, 3] = 1
    neun[0:C, C:C + T] = ko; neun[C + T:, C:C + T] = ku; neun[C:C + T, 0:C] = kl; neun[C:C + T, C + T:] = kr
    neun[0:C, 0:C] = ecke(p[0:C, 0:C], ko, kl, True, True)
    neun[0:C, C + T:] = ecke(p[0:C, w - C:w], ko, kr, False, True)
    neun[C + T:, 0:C] = ecke(p[h - C:h, 0:C], ku, kl, True, False)
    neun[C + T:, C + T:] = ecke(p[h - C:h, w - C:w], ku, kr, False, False)
    sichere(neun, 'pergament_neun', 90)
    json.dump(dict(groesse=C + T + C, kante=C, kachel=T), open(HIER + '/pergament.json', 'w'))

# ---------------- Stahlrahmen Runde 4: duenner, ohne Nieten, Kanten leicht unregelmaessig (wie von der Seite gehaemmert) ----------------
if 'stahl' in WAS:
    TON = dict(schlicht=(0xB9, 0xB4, 0xA8), gut=(0x7D, 0xB3, 0x5A), edel=(0x6B, 0x9F, 0xE6), kostbar=(0xF0, 0xC0, 0x48))
    q = lade('stahlrahmen_duenn_glatt'); n = q.shape[0]
    z = (q.max(axis=2) < 0.06)[n // 2]; b0 = int(np.argmax(z))                     # Band im gemalten Bild
    # Gehrung: die feine schwarze Linie in den Ecken weicher machen (mit der weichgezeichneten Umgebung mischen)
    weich = np.asarray(bild(q).filter(ImageFilter.GaussianBlur(5))).astype(np.float32) / 255
    yy0, xx0 = np.mgrid[0:n, 0:n].astype(np.float32)
    ecke = ((np.minimum(xx0, n - 1 - xx0) < b0 * 1.25) & (np.minimum(yy0, n - 1 - yy0) < b0 * 1.25)).astype(np.float32)
    diag = np.minimum(np.abs(xx0 - yy0), np.abs(xx0 - (n - 1 - yy0)))
    g_ = (np.clip(1 - diag / 7, 0, 1) * ecke * 0.8)[..., None]
    q = q * (1 - g_) + weich * g_
    def dellen(rng, anzahl, hoch, lang, beide):
        # flache, ungleich lange Dellen; an den Ecken (je 9 %) bleibt die Kante gerade, damit die Form viereckig bleibt
        d = np.zeros(n, np.float32); rand = 0.09 * n; t = np.arange(n, dtype=np.float32)
        for _ in range(anzahl):
            l = rng.uniform(*lang) * n; m = rng.uniform(rand + l / 2, n - rand - l / 2); a = rng.uniform(0.35, 1.0) * hoch
            if beide and rng.random() < 0.5: a = -a
            x = np.clip((l / 2 - np.abs(t - m)) / (0.3 * l), 0, 1); f = x * x * (3 - 2 * x) * a      # weiche Flanken, flacher Boden
            d = d + f                                              # ueberlagern statt umschalten: die Kantenlinie bleibt stetig
        return hoch * np.tanh(d / hoch)                            # weich auf die Hoechsttiefe begrenzen
    def forme(B, aussen, innen, anzahl, lang, saat):
        # B = neue Banddicke; das gemalte Band wird je Spalte/Zeile zwischen Aussen- und Innenkante eingepasst
        rng = np.random.default_rng(saat)
        A = [dellen(rng, anzahl, aussen * n, lang, False) for _ in range(4)]         # oben, unten, links, rechts: Aussenkante springt ein
        I = [dellen(rng, anzahl, innen * n, lang, True) for _ in range(4)]           # Innenkante wandert etwas hin und her
        yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
        def achse(pos, quer, ia, ii):
            # pos: Koordinate quer zum Band (y fuer oben/unten), quer: Koordinate laengs; liefert Quellkoordinate und Deckung
            vorn_a, vorn_i = A[ia][quer.astype(int)], I[ia][quer.astype(int)]
            hint_a, hint_i = A[ii][quer.astype(int)], I[ii][quer.astype(int)]
            rueck = (n - 1) - pos
            mitte = b0 + (pos - B) * (n - 2 * b0) / (n - 2 * B)
            v = np.where(pos < B + vorn_i, (pos - vorn_a) * b0 / (B + vorn_i - vorn_a),
                np.where(rueck < B + hint_i, (n - 1) - (rueck - hint_a) * b0 / (B + hint_i - hint_a), mitte))
            aussen_d = np.clip(np.minimum(pos - vorn_a, rueck - hint_a) + 0.5, 0, 1)          # 0 = ausserhalb der Aussenkante
            innen_d = np.clip(np.minimum(pos - (B + vorn_i), rueck - (B + hint_i)) + 0.5, 0, 1)  # 1 = innerhalb der Oeffnung
            return v, aussen_d, innen_d
        v, ay, iy = achse(yy, xx, 0, 1); u, ax, ix = achse(xx, yy, 2, 3)
        alpha = np.minimum(ax, ay) * (1 - np.minimum(ix, iy)); voll = np.minimum(ax, ay)
        u = np.clip(u, 0, n - 1.001); v = np.clip(v, 0, n - 1.001); u0 = u.astype(int); v0 = v.astype(int); fu = (u - u0)[..., None]; fv = (v - v0)[..., None]
        rgb = (q[v0, u0] * (1 - fu) + q[v0, u0 + 1] * fu) * (1 - fv) + (q[v0 + 1, u0] * (1 - fu) + q[v0 + 1, u0 + 1] * fu) * fv
        return rgb, alpha, voll
    def toene(a, alpha, farbe, staerke, hell, kontrast):
        grau = (a * [0.2126, 0.7152, 0.0722]).sum(axis=2, keepdims=True)
        mittel = grau[alpha > 0.5].mean()
        grau = np.clip(mittel + (grau - mittel) * kontrast, 0, 1)
        f = np.array(farbe, np.float32) / 255; f = f / (f * [0.2126, 0.7152, 0.0722]).sum()
        basis = np.clip(mittel + (a - mittel) * kontrast, 0, 1)
        rgb = basis * (1 - staerke) + np.clip(grau * f * hell, 0, 1) * staerke
        return np.dstack([np.clip(rgb, 0, 1), alpha])
    GROSS = dict(B=0.0400, aussen=0.0105, innen=0.0065)      # Anteile der Bildbreite: 20,5 / 5,4 / 3,3 von 512
    KLEIN = dict(B=0.0508, aussen=0.0165, innen=0.0090)      # 6,5 / 2,1 / 1,15 von 128
    rg, alg, vollg = forme(GROSS['B'] * n, GROSS['aussen'], GROSS['innen'], 7, (0.07, 0.22), 14)
    rk, alk, vollk = forme(KLEIN['B'] * n, KLEIN['aussen'], KLEIN['innen'], 4, (0.14, 0.30), 23)
    for name, farbe in TON.items():
        gold = 1.3 if name == 'kostbar' else 1.0
        sichere(toene(rg, alg, farbe, 0.6, 1.3 * gold, 1.25), 'stahl_' + name, 90, (512, 512))
        sichere(toene(rk, alk, farbe, 0.85 if name != 'schlicht' else 0.7, 1.5 * gold, 1.2), 'stahl_' + name + '_klein', 92, (128, 128))
    json.dump(dict(gross=GROSS, klein=KLEIN), open(HIER + '/stahl.json', 'w'))
    # Schatten folgt der neuen Aussenform (fest ins Bild gerechnet, nicht per CSS)
    g, rand = 192, 24
    form = Image.fromarray((vollg * 255).astype(np.uint8)).resize((g - 2 * rand, g - 2 * rand), L)
    m = Image.new('L', (g, g), 0); m.paste(form, (rand + 2, rand + 4))
    m = np.asarray(m.filter(ImageFilter.GaussianBlur(8))).astype(np.float32) / 255
    sch = np.zeros((g, g, 4), np.float32); sch[:, :, :3] = np.array([46, 24, 10], np.float32) / 255; sch[:, :, 3] = m * 0.62
    bild(sch).save(IMG + 'rahmenschatten.png'); print('rahmenschatten', g)

# ---------------- Eichenbretter: kachelbar ----------------
if 'holz' in WAS:
    a = lade('eichenbretter'); H, W, _ = a.shape
    # die drei feinen schraegen Kratzer entfernen (wiederholen sich sonst mit der Kachel): Holz derselben Zeilen von daneben darueberlegen
    for (x0, y0, x1, y1, dx) in ((1000, 280, 1090, 365, -190), (195, 675, 315, 790, 190), (945, 900, 1030, 975, -190)):
        m = Image.new('L', (W, H), 0); m.paste(255, (x0, y0, x1, y1))
        m = (np.asarray(m.filter(ImageFilter.GaussianBlur(7))).astype(np.float32) / 255)[..., None]
        a = a * (1 - m) + np.roll(a, -dx, axis=1) * m
    zeilen = a.mean(axis=(1, 2)); glatt = np.convolve(zeilen, np.ones(5) / 5, 'same')
    # Brettfugen: dunkle Zeilen
    fugen = [y for y in range(8, H - 8) if glatt[y] == glatt[y - 8:y + 9].min() and glatt[y] < np.median(glatt) * 0.72]
    print('Brettfugen', fugen)
    y0, y1 = fugen[0], fugen[-1]
    t = a[y0:y1, 16:W - 16]; W = t.shape[1]
    spalte = t.mean(axis=(0, 2)); glatt = np.convolve(np.pad(spalte, 60, mode='edge'), np.ones(121) / 121, 'valid')
    t = t * (glatt.mean() / glatt)[None, :, None]              # Helligkeit quer ausgleichen, sonst zeigt sich die Kachel als Streifen
    U = 120; n = W - U; r = rampe(U)[None, :, None]
    t = np.concatenate([t[:, :U] * r + t[:, n:] * (1 - r), t[:, U:n]], axis=1)
    sichere(t, 'eiche', 86)
    json.dump(dict(breite=t.shape[1], hoehe=t.shape[0], bretter=len(fugen) - 1), open(HIER + '/eiche.json', 'w'))
