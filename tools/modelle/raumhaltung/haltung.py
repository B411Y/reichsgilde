"""Haltungen der Frau als Zahlen. Achsen: x linke Körperseite, y oben, z vorn. Winkel in Grad, Kippung + = nach vorn."""
from basis import *
R_ = np.radians
SITZ, LUFT, KANTE, TISCH = .44, .01, .175, .281
SCHLUESSEL = 27.5, -20.5                          # Schlüsselbein: Gefälle, vor (Grad); Schulterlinie wie im Stadtstand
GELENK = dict(l=np.array([.00292, .14859, -.05517]), r=np.array([-.00351, .15013, -.0549]))      # Ort des Oberarmgelenks im Schlüsselbeinraum wie im abgenommenen Stadtstand (Ruhelage: .00651, .1575, -.05385)
HAUT_HK = HK
FINGERK = {s: np.array([k == f'hand_{s}' or (k.split('_')[0] in (*FU, 'thumb') and k.endswith('_' + s)) for k in HK]) for s in 'lr'}


def bein(p, s, knie, knoechel, gier):
    a = 1 if s == 'l' else -1; n = [f'{x}_{s}' for x in ('thigh', 'calf', 'foot', 'ball')]
    h = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id[n[0]]]
    q = unit(h - knoechel)                                   # Beugeachse: Knie zeigt in Richtung des Fußes
    ach = np.array([np.cos(R_(gier)), 0, -a * np.sin(R_(gier))]); ach = unit(ach - q * (ach @ q))
    for k, von, bis, c in ((n[0], h, knie, n[1]), (n[1], knie, knoechel, n[2])):
        p.setze(k, rahmen(bis - von, ach) @ rahmen(ZO[c] - ZO[k], X).T @ ZR[k], von)
    r = ZO[n[3]] - ZO[n[2]]
    p.setze(n[2], um(Y, a * R_(gier) - np.arctan2(r[0], r[2])) @ ZR[n[2]], knoechel); p.folge(n[3])


def rumpf(p, becken, k, roll=(0, 0, 0, 0)):
    """k = Kippung von Becken, spine_01..03, Hals, Kopf gegen die Ruhe; roll = seitliche Neigung Becken, spine_01..03."""
    p.setze('root', ZR['root'])
    r = [*roll, 0, 0]
    for i, n in enumerate(('pelvis', 'spine_01', 'spine_02', 'spine_03', 'neck_01', 'Head')):
        p.setze(n, um(V, R_(r[i])) @ um(X, R_(k[i])) @ ZR[n], becken if i == 0 else None)
    p.folge('Kiefer')


def schluesselbein(p, s, gefaelle, vor):
    """gefaelle/vor in Grad im Brustraum, gemessen an der Strecke Schlüsselbein bis Schultergelenk."""
    a = 1 if s == 'l' else -1; k = f'clavicle_{s}'; r = ZO[f'upperarm_{s}'] - ZO[k]
    z = np.array([a, -np.tan(R_(gefaelle)), np.tan(R_(vor))])
    p.setze(k, p.D('spine_03') @ nach(r, z) @ ZR[k])


def arm(p, s, hand, pol, d, n, finger, daumen, spreiz=0, unterarmteil=.5, zurueck=15):
    """hand = Ort des Handgelenks, d = Richtung der Finger, n = Richtung der Handfläche, finger = Beugung je Glied, zurueck = Oberarm so viele Grad um die eigene Achse zurückgedreht (schmalere Schulter)."""
    a = 1 if s == 'l' else -1; ko, ku, kh = (f'{x}_{s}' for x in ('upperarm', 'lowerarm', 'hand'))
    h = p.O[f'clavicle_{s}'] + p.G[f'clavicle_{s}'] @ GELENK[s]
    l1, l2 = np.linalg.norm(Z.T[Z.id[ku]]), np.linalg.norm(Z.T[Z.id[kh]])
    ell, ge = zweigelenk(h, np.asarray(hand, float), l1, l2, np.asarray(pol, float) * [a, 1, 1])
    b = np.cross(ell - h, ge - ell); ru = np.array([0, -1., 0]) * a
    ober = rahmen(ell - h, b) @ rahmen(ZO[ku] - ZO[ko], ru).T @ ZR[ko]
    unter = rahmen(ge - ell, b) @ rahmen(ZO[kh] - ZO[ku], ru).T @ ZR[ku]
    r0 = rahmen(ZO[f'middle_01_{s}'] - ZO[kh], np.array([0, -1., 0])); H = rahmen(np.asarray(d, float), np.asarray(n, float)) @ r0.T
    G = H @ ZR[kh]; rest = unter @ Z.R[Z.id[kh]]; ax = unit(ge - ell); q = quat(G @ rest.T)
    w = (2 * np.arctan2(q[:3] @ ax, q[3]) + np.pi) % (2 * np.pi) - np.pi
    p.setze(ko, um(unit(ell - h), -a * R_(zurueck)) @ ober, h); p.setze(ku, um(ax, w * unterarmteil) @ unter, ell); p.setze(kh, G, ge)
    di = rahmen(np.asarray(d, float), np.asarray(n, float)); kr = di[:, 2] * 1.      # d x n: dreht die Finger zur Handfläche
    p.mess = getattr(p, 'mess', {}); knick = np.degrees(np.arccos(np.clip(unit(ge - ell) @ di[:, 0], -1, 1)))
    p.mess[s] = dict(beugung=np.degrees(np.arccos(unit(ell - h) @ unit(ge - ell))), seitlich=np.degrees(np.arctan2((ell - h)[0] * a, -(ell - h)[1])), handknick=knick, drehung=np.degrees(w), reich=np.linalg.norm(ge - hand))
    for i, f in enumerate(FU):
        su = 0; sp = um(di[:, 1], R_(spreiz * (1.5 - i) * -a))
        for g in (1, 2, 3):
            su += (finger[i] if np.ndim(finger[0]) else finger)[g - 1]
            k = f'{f}_0{g}_{s}'; p.setze(k, um(kr, R_(su)) @ sp @ H @ ZR[k])
        p.folge(f'{f}_04_leaf_{s}')                         # Endknochen mitführen, sonst bleiben sie an der Ruhestelle
    # Daumen bleibt in seiner Ruhelage zur Hand (jede Drehung reißt die Haut zum Zeigefinger auf, Gewichte sind fest); nur die Endglieder beugen sich
    dd = unit(H @ ZR[f'thumb_01_{s}'][:, 1]); ac = np.cross(dd, di[:, 0])
    for g, x in ((1, 0), (2, .5), (3, 1.)):
        k = f'thumb_0{g}_{s}'; p.setze(k, um(ac, R_(daumen * x)) @ H @ ZR[k])
    p.folge(f'thumb_04_leaf_{s}')


def fertig(p):
    for k in FOLGE:
        if k not in p.G: p.folge(k)
    return p


# ── Sitzen ──
L1, L2 = (np.linalg.norm(Z.T[Z.id[k]]) for k in ('calf_l', 'foot_l'))
KNH = ZO['foot_l'][1]


def sitz_koerper(gelenkx=.085, knoex=.07, vor=5, tiefer=0.):
    """Beine und Rumpf ohne Arme. Beckenhöhe so, dass das Gesäß 1 cm über der Bank liegt."""
    y = .53
    for _ in range(12):
        p = Pose(); rumpf(p, [0, y, -.0], (-7, -5, -2.5, 0, 1, 0))
        for s, a in (('l', 1), ('r', -1)):
            h = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id[f'thigh_{s}']]
            dx = (gelenkx - knoex); ky = KNH + np.sqrt(L2 ** 2 - dx ** 2) * np.cos(R_(vor))
            kz = h[2] + np.sqrt(L1 ** 2 - (ky - h[1]) ** 2 - (gelenkx - abs(h[0])) ** 2)
            fz = kz + np.sqrt(L2 ** 2 - dx ** 2) * np.sin(R_(vor)) + (.012 if s == 'l' else 0)
            kn = np.array([a * gelenkx, ky, kz]); kno = np.array([a * knoex, KNH, fz])
            kn, kno = zweigelenk(h, kno, L1, L2, kn - (h + kno) / 2)
            bein(p, s, kn, kno, 5)
            schluesselbein(p, s, *SCHLUESSEL)
        fertig(p); v = stellen(HAUT, p)
        i = np.isin(HK, ['pelvis', 'thigh_l', 'thigh_r']) & (v[:, 2] < KANTE) & (v[:, 2] > -.2)
        ge = np.median(np.sort(v[i, 1])[:20]); y += SITZ + LUFT - ge
    return p


if __name__ == '__main__':
    np.set_printoptions(precision=0, suppress=True, linewidth=200)
    p = sitz_koerper()
    for k in ('pelvis', 'spine_01', 'spine_03', 'neck_01', 'Head', 'thigh_l', 'calf_l', 'calf_r', 'foot_l', 'foot_r', 'upperarm_l'): print(k, p.O[k] * 1000)
    v = stellen(HAUT, p) * 1000; hz = p.O['thigh_l'][2] * 1000
    B = np.isin(HK, ['thigh_l', 'thigh_r', 'calf_l', 'calf_r', 'pelvis', 'spine_01'])
    print('Schnitt quer z ab Huefte: aussen x, oben y, unten y')
    for z in range(-140, 470, 40):
        i = B & (abs(v[:, 2] - hz - z) < 12) & (v[:, 1] > 400)
        if i.any(): print(z, v[i][:, 0].max(), v[i][:, 1].max(), v[i][:, 1].min(), 'Mitte oben', max([0, *v[i & (abs(v[:, 0]) < 25)][:, 1]]))
    print('Schnitt y: Wade hinten, Schienbein vorn, x innen/aussen')
    for y in range(60, 560, 40):
        i = B & (abs(v[:, 1] - y) < 12) & (v[:, 2] > hz + 250) & (v[:, 0] > 0)
        if i.any(): print(y, v[i][:, 2].min() - hz, v[i][:, 2].max() - hz, v[i][:, 0].min(), v[i][:, 0].max())
    vs = stellen(SCHUH, p) * 1000; print('Schuh', vs.min(0), vs.max(0)); print('huefte z', hz)
    vo = stellen(OBER, p, (np.eye(3), ZO['pelvis'], ZO['pelvis'])) * 1000
    i = abs(OBER['u'][:, 1] - 1.03) < .012; i &= abs(OBER['u'][:, 0]) < .3; print('Bundkante Oberteil', vo[i].min(0), vo[i].max(0))
    print('Stoff_0_0 an Oberteil', np.unique(OBER['j']).tolist()[-8:], (OBER['w'] * (OBER['j'] == 'Stoff_0_0')).sum(1).max())
