"""Frau m_w1: Körper und Kleiderdatei aus dem Spiel (Oberteil, Hals), Rock, Strumpf und Schuh aus der Kleiderprobe verformen. Nur lesend, numpy.
Aufruf jedes Skripts mit  --kleiderprobe=PFAD/m_w1_g0  (ohne Endung). Gemeint sind m_w1_g0.json (Verzeichnis) und m_w1_g0.bin (6,4 MB, Zahlen): die Laufzeitnetze der
Stadtkleidung von m_w1 samt Bindung und Gangposen, geschrieben vom Spiel selbst (game/scripts/Kleiderprobe.cs, --kleiderprobe=ORDNER, dort steht der Aufruf). Sie liegen nicht
im Repo, weil sie sich daraus neu erzeugen lassen.
Rechenteile (Zweigelenk, Rahmen, Achselformen) aus tools/modelle/raumbewegungen.py."""
import sys, json, os
from pathlib import Path
import numpy as np
sys.dont_write_bytecode = True
HIER = Path(__file__).resolve().parent; MODELLE = HIER.parent; GAME = MODELLE.parents[1] / 'game'; FIG = GAME / 'assets/modelle/figuren'
sys.path[:0] = [str(HIER), str(MODELLE)]
os.environ['RAUM_KOERPER'] = 'm_w1'
import raumbewegungen as W   # Rechenteile und übertragene Haltung vom Mann als Vergleich, gerechnet mit m_w1
from g1_laufzeit import Probe
unit, um, nach, rahmen, quat, matrix, zweigelenk = W.unit, W.um, W.nach, W.rahmen, W.quat, W.matrix, W.zweigelenk
Z, ZR, ZO, ELTERN, FOLGE = W.Z, W.ZR, W.ZO, W.ELTERN, W.FOLGE
MASS = json.load(open(GAME / 'daten/kleidmass_m_w1.json', encoding='utf8'))
X, Y, V = np.eye(3)
FU = ('index', 'middle', 'ring', 'pinky')
_probe = [a for a in sys.argv if a.startswith('--kleiderprobe=')]
if not _probe: raise SystemExit('--kleiderprobe=PFAD/m_w1_g0 fehlt, siehe Kopf von raumhaltung/basis.py')
sys.argv = [a for a in sys.argv if a not in _probe]
KP = Probe(_probe[0].split('=', 1)[1])          # Ausgabe der Kleiderprobe: Haut, Strumpf, Schuh
G5 = W.Glb(FIG / 'koerper/m_w1.glb')
KL = W.Glb(FIG / 'kleidung/kleid_m_w1.glb')


class Pose:
    def __init__(s): s.G, s.O = {}, {}
    def setze(s, k, G, ort=None):
        e = ELTERN[k]; s.G[k] = G
        s.O[k] = np.array(ort, float) if ort is not None else (s.O[e] + s.G[e] @ Z.T[Z.id[k]] if e in s.O else ZO[k])
    def folge(s, k):
        e = ELTERN[k]; s.setze(k, s.G[e] @ Z.R[Z.id[k]] if e in s.G else ZR[k])
    def D(s, k): return s.G[k] @ ZR[k].T


def netz_glb(g, name):
    """Alle Flächen eines Knotens: Punkte, Knochennamen, Gewichte, Dreiecke (außen = gegen Uhrzeiger), Formen, UV1, Fläche je Dreieck."""
    kn = next(k for k in g.n if 'mesh' in k and k['name'] == name); m = g.j['meshes'][kn['mesh']]
    js = np.array([g.n[i]['name'] for i in g.j['skins'][kn['skin']]['joints']])
    a = dict(v=[], j=[], w=[], f=[], u=[], fl=[]); formen = {n: [] for n in m.get('extras', {}).get('targetNames', [])}; ab = 0
    for i, p in enumerate(m['primitives']):
        t = p['attributes']; v = g.feld(t['POSITION']); f = g.feld(p['indices']).astype(int).reshape(-1, 3)
        a['v'].append(v); a['j'].append(js[g.feld(t['JOINTS_0']).astype(int)]); a['w'].append(g.feld(t['WEIGHTS_0'])); a['f'].append(f + ab)
        a['u'].append(g.feld(t['TEXCOORD_1']) if 'TEXCOORD_1' in t else np.zeros((len(v), 2))); a['fl'].append(np.full(len(f), i)); ab += len(v)
        for n, x in zip(formen, p.get('targets', [])): formen[n].append(g.feld(x['POSITION']))
    r = {k: np.concatenate(x) for k, x in a.items()}; r['formen'] = {n: np.concatenate(x) for n, x in formen.items()}
    return r


def netz_probe(name):
    F, a, ab = KP.feld, dict(v=[], j=[], w=[], f=[], u=[], fl=[]), 0
    namen = np.array(KP.kopf['knochen'])[F[name + '/skinb']]
    for i in KP.flaechen(name):
        p = f'{name}/{i}/'; v = F[p + 'v'].astype(float); k = len(F[p + 'b']) // len(v)
        a['v'].append(v); a['j'].append(namen[F[p + 'b'].reshape(-1, k)]); a['w'].append(F[p + 'w'].reshape(-1, k).astype(float)); a['f'].append(KP.index(name, i) + ab)
        u = F[p + 'uv2']; a['u'].append(u if len(u) else np.zeros((len(v), 2))); a['fl'].append(np.full(len(a['f'][-1]), i)); ab += len(v)
    r = {k: np.concatenate(x) for k, x in a.items()}; r['formen'] = {}
    return r


WI = np.arange(8) * np.pi / 4
def rockform(O): return W.rock(O)          # KleiderFeder.Form (32 Punkte), Frauenmaße
RUHE = rockform(ZO)


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def saumnetz(falten, keil, hemd=False, UM=48, RI=18, FS=None):
    """KleiderNetz.Saum nachgebaut (ohne Riemeninnenkante): Punkte in Ruhe, Bahngewichte (n x 32)."""
    n = (RI + 1) * (UM + 1); v = np.zeros((n, 3)); w = np.zeros((n, 32)); r = RUHE; f = []; uv = np.zeros((n, 2))
    for j in range(RI + 1):
        for k in range(UM + 1):
            q = j * (UM + 1) + k; t = j / RI; a = 2 * np.pi * k / UM; uv[q] = k / UM, t
            if hemd and FS and j > RI - FS: t = (RI - FS) / RI + (MASS['Hemdsaum'] - (RI - FS) / RI) * (j - RI + FS) / FS
            g = min(2, int(t * 3)); b = k // 6 % 8; h = t * 3 - g; s = k % 6 / 6
            z, x, h2 = (r[c, g] + (r[c, g + 1] - r[c, g]) * h for c in (0, 2, 4))
            fa = falten * (.020 * t * np.sin(a * 12 + .6 * t + .3 * np.cos(3 * a)) + .005 * t * np.sin(7 * a)) + keil * smooth(.25, .48, t) * (1 - smooth(.62, .92, t))
            m = (z + h2) / 2; p = m + [np.sin(a) * (x[0] - m[0] + fa), 0, np.cos(a) * (z[2] - m[2] + fa)]
            if hemd: p = m + (p - m) * (MASS['Hemdweite'] + .025 * smooth(.22, .46, t))
            v[q] = p; c = (b + 1) % 8
            w[q, b * 4 + g] += (1 - s) * (1 - h); w[q, c * 4 + g] += s * (1 - h); w[q, b * 4 + g + 1] += (1 - s) * h; w[q, c * 4 + g + 1] += s * h
            if k < UM and j < RI: e = q + UM + 1; f += [(q, e, q + 1), (q + 1, e, e + 1)]
    return dict(v=v, w=w, f=np.array(f), u=uv)


def saum_stellen(N, ort, D):
    """ort 8x4x3, D 8x4x3x3 (Drehung je Knoten) oder 8x4 (Kippung um x)."""
    D = np.asarray(D); aus = np.zeros_like(N['v'])
    for b in range(8):
        for g in range(4):
            w = N['w'][:, b * 4 + g]
            if w.any(): aus += w[:, None] * ((N['v'] - RUHE[b, g]) @ (D[b, g] if D.ndim == 4 else um(X, D[b, g])).T + ort[b, g])
    return aus


def formwerte(p):
    st = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); aus = {}
    for s, S in (('l', 1), ('r', -1)):
        k = f'upperarm_{s}'; r = ZR[ELTERN[k]] @ p.G[ELTERN[k]].T @ p.G[k][:, 1]; c = np.clip(ZR[k][:, 1] @ r, -1, 1)
        aus |= {f'Achsel_{s}': st(.028, .273, (1 - c) / 2) * st(.72, .85, -r[1] + .68 * max(0, c) ** 2), f'Vorgriff_{s}': st(.925, .996, r @ unit(np.array([0, -1, 1.]))),
                f'Vorhalt_{s}': st(.925, .996, r[2]), f'Kreuzgriff_{s}': st(.925, .996, r @ unit(np.array([-.65 * S, 0, 1])))}
    return aus


def stellen(N, p, stoff0=None):
    """Häutung mit Achselformen. stoff0 = (Drehung, Ort, Ruheort) für den Knochen Stoff_0_0."""
    v = N['v'].copy(); fw = formwerte(p)
    for n, x in N['formen'].items(): v += fw.get(n, 0) * x
    aus = np.zeros_like(v)
    for k in np.unique(N['j']):
        w = (N['w'] * (N['j'] == k)).sum(1); i = w > 0
        if not i.any(): continue
        if k.startswith('Stoff'): M, o, r = stoff0
        else: M, o, r = p.D(k), p.O[k], ZO[k]
        aus[i] += w[i, None] * ((v[i] - r) @ M.T + o)
    return aus


def normalen(v, f, ruhe=None):
    """Flächengewichtet, deckungsgleiche Ruhepunkte gemeinsam."""
    _, ix = np.unique(np.round((v if ruhe is None else ruhe) * 1e5).astype(int), axis=0, return_inverse=True); ix = ix.ravel()
    k = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); n = np.zeros((ix.max() + 1, 3))
    for c in range(3): np.add.at(n, ix[f[:, c]], k)
    n = n[ix]; return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


HAUT = netz_glb(G5, 'Tripo_mensch_w_Koerper')
OBER, HALS = netz_glb(KL, 'Oberteil'), netz_glb(KL, 'Hals')
AUGEN = [netz_glb(G5, 'm_w1_Auge_' + s) for s in 'LR']
STRUMPF, SCHUH = netz_probe('kleid:wollstrumpf'), netz_probe('kleid:riemenschuh')
HK = HAUT['j'][np.arange(len(HAUT['v'])), HAUT['w'].argmax(1)]
