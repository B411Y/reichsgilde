"""Haltung -> Netze (npz) für die Bilder und Prüfungen. python figur.py sitz_a sitz_b stand_a stand_b --kleiderprobe=PFAD/m_w1_g0
Schreibt <NETZ><Name><FASSUNG>.npz und überschreibt nichts (Umgebungsvariablen NETZ = Ordner mit / am Ende, FASSUNG = Endung)."""
import os, json
from rock import *
NZ, FASSUNG = os.environ.get('NETZ', './'), os.environ.get('FASSUNG', '_3')
NS, NSH = saumnetz(SITZFALTEN, 0), saumnetz(SITZFALTEN, 0, True, FS=3)
NG, NGH = saumnetz(1, .018), saumnetz(1, .018, True, FS=3)
KW = np.concatenate([KL.feld(q['attributes']['TEXCOORD_2'])[:, 0] for q in KL.j['meshes'][next(k for k in KL.n if k['name'] == 'Oberteil')['mesh']]['primitives']])


def netze(p, ort, neig, sitz):
    st0 = (neig[0, 0] if np.ndim(neig) == 4 else um(X, neig[0, 0]), ort[0, 0], RUHE[0, 0]); T = {}
    o = stellen(OBER, p, st0); T['oberteil'] = (o, OBER['f'], normalen(o, OBER['f'], OBER['v']), np.stack([OBER['u'][:, 0], OBER['u'][:, 1], KW], 1))
    for n, N in (('hals', HALS), ('strumpf', STRUMPF), ('schuh', SCHUH), ('haut', HAUT), ('augeL', AUGEN[0]), ('augeR', AUGEN[1])):
        f = N['f'] if not n.startswith('auge') else N['f'][N['fl'] == 0]
        v = stellen(N, p, st0); T[n] = (v, f, normalen(v, f, N['v']), np.zeros((len(v), 3)))
    for n, N in (('rock', NS if sitz else NG), ('hemdrock', NSH if sitz else NGH)): v = saum_stellen(N, ort, neig); T[n] = (v, N['f'], normalen(v, N['f'], N['v']), np.c_[N['u'], np.zeros(len(v))])
    return T


def speichern(name, T, p, **mehr):
    """Netz samt Orten der Knochen ablegen; vorhandene Dateien bleiben."""
    if os.path.exists(NZ + name + '.npz'): raise SystemExit('gibt es schon: ' + NZ + name + '.npz')
    np.savez_compressed(NZ + name + '.npz', namen=list(T), knochen=FOLGE, knochen_ort=np.array([p.O[k] for k in FOLGE]), **{f'{n}_{k}': x.astype('f4' if k != 'f' else 'i4') for n, t in T.items() for k, x in zip('vfnu', t)}, **mehr)


def dreiecke(T, *namen): return np.concatenate([T[n][0][T[n][1]] for n in namen])
OF = {s: np.array([k == f'hand_{s}' or (k.split('_')[0] in (*FU, 'thumb') and k.endswith('_' + s)) for k in OBER['j'][np.arange(len(OBER['v'])), OBER['w'].argmax(1)]]) for s in 'lr'}
OBF = {s: OBER['f'][OF[s][OBER['f']].all(1)] for s in 'lr'}


# ── Arme und Hände ──
# Je Hand: hand = Ort des Handgelenks (Meter), pol = Richtung, in die der Ellbogen ausweicht (x nach außen), d = Richtung der Finger,
# n = Richtung der Handfläche, finger = Beugung je Glied (Grad). zurueck = Oberarm um die eigene Achse zurück (Grad): so wählen, dass die
# Drehung gegen den Stadtstand unter 12 Grad bleibt; darüber entstehen breite Schultern und eine dunkle Achselgrube. Werte aus such_2.py.
HAENDE = dict(
    sitz_a=dict(l=dict(hand=(.1318, .7356, .1531), pol=(.4271, -.5495, -.718), d=(-.6794, -.0393, .7327), n=(-.2394, -.9321, -.2719), finger=(14, 18, 12), zurueck=22.3),
                r=dict(hand=(-.1146, .7579, .1905), pol=(.4255, -.6579, -.6214), d=(.7751, -.2343, .5868), n=(.2751, -.7109, -.6473), finger=(1.4726, 5.4726, 2.6308), zurueck=19.5)),
    stand_a=dict(l=dict(hand=(.0942, .9752, .1644), pol=(.5645, -.4971, -.6589), d=(-.6349, -.6859, .3555), n=(-.037, -.4327, -.9008), finger=(18.6, 22.6, 16.6), zurueck=25.1),
                 r=dict(hand=(-.1232, .9791, .1769), pol=(.5673, -.522, -.6369), d=(.7023, -.5856, .4048), n=(.3327, -.2327, -.9139), finger=(4.0902, 8.0902, 3.8632), zurueck=24.6)),
    sitz_b=dict(l=dict(hand=(.1662, .7159, .1235), pol=(.279, -.4556, -.8453), d=(-.3674, .1014, .9245), n=(-.3834, -.9222, -.0512), finger=(10.2103, 14.2103, 8.1471), zurueck=15.5),
                r=dict(hand=(-.1664, .7115, .1244), pol=(.3071, -.4489, -.8391), d=(.3615, .124, .9241), n=(.4712, -.8795, -.0664), finger=(10.1349, 14.1349, 8.0945), zurueck=14.9)),
    stand_b=dict(l=dict(hand=(.1774, .9039, .0613), pol=(.2019, -.2178, -.9549), d=(-.2052, -.7759, .5965), n=(-.6786, -.3264, -.658), finger=(3.2101, 7.2101, 3.247), zurueck=6.9),
                 r=dict(hand=(-.2176, .8837, .0393), pol=(.2404, -.1498, -.959), d=(.0805, -.7652, .6387), n=(.7711, -.3582, -.5264), finger=(3.8799, 7.8799, 3.716), zurueck=9.1)))


def arme(p, h):
    """Setzt beide Arme nach einem Eintrag von HAENDE."""
    for s in 'lr': k = h[s]; arm(p, s, k['hand'], k['pol'], k['d'], k['n'], k['finger'], 8, -2, zurueck=k['zurueck'])


def bau_sitz(var, linien=LINIEN):
    p = sitz_koerper(); ort, neig, info = sitzrock(p, linien); arme(p, HAENDE['sitz_' + var]); fertig(p); return p, ort, neig, info


# ── Stehen ──
def stand_koerper(breite=.150, versatz=.045, last=.10, gier=7, knie=3):
    """Gewicht 60:40 rechts, linkes Knie weicher, Becken 1,5 Grad gekippt, Schultern gegen gekippt."""
    y, zb = ZO['pelvis'][1], -.03
    fl, fr = np.array([breite / 2, KNH, zb - .012 + versatz / 2]), np.array([-breite / 2, KNH, zb - .012 - versatz / 2])
    for _ in range(15):
        p = Pose(); rumpf(p, [-last * breite, y, zb], (0, -.7, -.7, 0, 1, 0), (-.6, -.2, .4, .3))
        hr = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id['thigh_r']]
        soll = np.sqrt(L1 ** 2 + L2 ** 2 + 2 * L1 * L2 * np.cos(R_(knie))); y += soll - np.linalg.norm(hr - fr)
    for s, f in (('l', fl), ('r', fr)):
        h = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id['thigh_' + s]]; a = 1 if s == 'l' else -1
        kn, ko = zweigelenk(h, f, L1, L2, [a * np.sin(R_(gier)), 0, np.cos(R_(gier))]); bein(p, s, kn, ko, gier)
        p.mess = getattr(p, 'mess', {}); print('  Knie', s, 'Beugung %.1f' % np.degrees(np.arccos(unit(kn - h) @ unit(ko - kn))))
        schluesselbein(p, s, *SCHLUESSEL)
    return fertig(p)


def bau_stand(var):
    p = stand_koerper(); arme(p, HAENDE['stand_' + var]); fertig(p); return p, rockform(p.O), np.zeros((8, 4))


def mann_stand():
    q = W.gestellt('Stehen', 0, W.stehen_becken(W.zeiten('Stehen')), {}); p = Pose(); p.G, p.O = q.G, q.O; return p, rockform(q.O), np.zeros((8, 4))


def mann_sitz():
    q = W.gestellt('Sitzen', 0, W.sitzen_becken(0), {s: np.array(W.HANDVERSATZ[s]) for s in 'lr'}); p = Pose(); p.G, p.O = q.G, q.O
    return p, *W.rock_sitz(q)[:1], np.tile(W.rock_sitz(q)[1], (8, 1))


def stadtstand():
    j = json.load(open(HIER / 'stadtstand.json', encoding='utf8')); j.pop('_'); j.pop('Herkunft')
    return {k: np.array(x['Drehung'], 'f4').reshape(3, 3) for k, x in j.items()}, {k: np.array(x['Ort']) for k, x in j.items()}


STADT = stadtstand()


def eigendrehung(p, s):
    """Oberarm um die eigene Achse gegen den Stadtstand (Grad, + = nach innen), dazu Neigung nach vorn und außen gegen den Rumpf."""
    SG, SO = STADT; a = 1 if s == 'l' else -1; C, C0 = p.G[f'clavicle_{s}'], SG[f'clavicle_{s}']; k, u = f'upperarm_{s}', f'lowerarm_{s}'; w = unit(p.O[u] - p.O[k]); q, q0 = C.T @ w, C0.T @ unit(SO[u] - SO[k]); R, R0 = C.T @ p.G[k], C0.T @ SG[k]
    x = quat(R @ (nach(q0, q) @ R0).T); t = np.degrees((2 * np.arctan2(x[:3] @ q, x[3]) + np.pi) % (2 * np.pi) - np.pi) * a; b = p.D('spine_03').T @ w; return t, np.degrees(np.arctan2(b[2], -b[1])), np.degrees(np.arctan2(b[0] * a, -b[1]))


def bericht(p, T):
    hz = p.O['thigh_l'][2]; m = 1000
    for s, a in (('l', 1), ('r', -1)):
        x = getattr(p, 'mess', {}).get(s, {}); h = p.O['hand_' + s]; v = T['oberteil'][0][OF[s]]
        print(' ', s, {k: round(float(q), 1) for k, q in x.items()}, 'Hand x %.0f y %.0f z %.0f' % (h[0] * m, h[1] * m, (h[2] - hz) * m), 'Finger bis %.0f' % ((v[:, 2].max() - hz) * m), 'Ellbogen aussen %.0f' % (T['oberteil'][0][:, 0] * a).max().__mul__(m), 'Oberarm gegen Stadtstand gedreht %.1f' % eigendrehung(p, s)[0])
    print('  Formen', {k: round(float(x), 2) for k, x in formwerte(p).items() if x > .01})


if __name__ == '__main__':
    for n in sys.argv[1:]:
        if n.startswith('sitz_mann'): p, ort, neig = mann_sitz()
        elif n.startswith('sitz'): p, ort, neig, info = bau_sitz(n.split('_')[1]); print(*info, sep=chr(10))
        elif n == 'stand_stadt':
            p = Pose(); p.G, p.O = stadtstand(); ort, neig = rockform(p.O), np.zeros((8, 4))
        elif n == 'stand_mann': p, ort, neig = mann_stand()
        elif n.startswith('stand'): p, ort, neig = bau_stand(n.split('_')[1])
        T = netze(p, ort, neig, n.startswith('sitz')); print(n); bericht(p, T); speichern(n + FASSUNG, T, p, huefte=p.O['thigh_l'][2])
