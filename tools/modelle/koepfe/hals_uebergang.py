"""Halsübergang zwischen Kopf und Rumpf in einer Körper-GLB der Stufe 20 glätten (ohne Blender).

Aufruf (Python mit numpy, scipy, Pillow):
    python3 hals_uebergang.py <koerper-quelle> <koerper-ziel> [kennung ...] [--bilder=<ordner>]

In `figuren/koerper/<kennung>.glb` liegen Kopf (`<kennung>_Kopf`, Hautfläche) und Rumpf (`<kennung>_N7D`)
als zwei Netze, deren Ränder am Hals Ecke auf Ecke liegen. Sichtbar war dort ein Ring: ein Knick in der
Form (Halssäule gegen Schulter), zwei verschiedene Normalen je Randecke und ein Farbsprung zwischen
Kopf- und Rumpfbild. Echte Hälse haben dort keinen Absatz: Der Trapezmuskel läuft als hohle Kurve vom
Nacken zur Schulter, vorn führen die beiden Kopfwender in die Drosselgrube zwischen den Schlüsselbeinen.

Das Skript ändert nur Lage, Normalen, Tangenten und die beiden Hautbilder in einem Band um den Rand:
    1. Form: Beide Netze werden am Rand verschweißt gedacht. Im Band wird die Fläche geglättet
       (Minimalkrümmung, doppelter Laplace mit festen Nachbarn außerhalb) und jede Ecke entlang ihrer
       alten Normalen verschoben (die Textur verrutscht nicht); nur dicht am Rand auch seitlich, weil der
       alte Anschluss dort gefaltete Dreiecke hatte. Am Rand voll, zum Bandende auslaufend.
    2. Normalen: aus der gemeinsamen Fläche neu gerechnet; Randecken bekommen auf beiden Netzen dieselbe.
    3. Farbe: Im Farbband ersetzt ein gemeinsames glattes Feld (OKLab, aus den Ecken am Bandende über die
       verschweißte Fläche harmonisch fortgesetzt) den großflächigen Hautton beider Bilder; feine Zeichnung
       bleibt. Damit verschwinden Farbsprung, die Linie der alten Halsrand-Angleichung und dunkle Inselränder.
    6. Glanz: Die Kopfhaut übernimmt Rauheit und Spiegelanteil der Rumpfhaut (vorher 0,58 gegen 0,9: Im
       Licht stand eine Kante genau auf dem Rand).
    7. Gewichte: Der Rumpf behält seine. Im Kopf werden die Gewichte der Ecken bis 0,12 Kopfhöhen über dem
       Rand zwischen Rand und übrigem Kopf harmonisch neu verteilt (vorher sprang das Gewicht des Kopfknochens
       in einer Dreiecksreihe von 0,05 auf 0,48: Die Reihe kippte beim Drehen und Nicken); Randecken des Kopfes
       tragen genau die Gewichte des Rumpfes. (Das frühere Mitteln über beide Netze bleibt abgeschaltet.)
    9. Gekippte Dreiecke: Wo nach dem Glätten eine Fläche gegen die Normalen ihrer Ecken kippt (Haut ab 40°,
       Saum und Wäsche ab 100°), rücken ihre Ecken zur Mitte der Nachbarn, bis nichts mehr kippt.
   10. Lagen: Rumpfhaut, die vorher unter der Kopfhaut lag, und Wäsche über Haut behalten ihre Reihenfolge.
       Die Farbe wird auf allen Hautflächen (Kopf, Grundhaut, Saum) angeglichen, Bildpunkte der Wäsche im
       selben Bild sind ausgenommen (sonst wurden die Trägerenden hautfarben).
    8. Lose Lagen: Hautflächen, die als eigene Lage über der Haut liegen (Säume unter der Wäsche), übernehmen
       Weg und Farbänderung der nächsten Ecke der Halsfläche.
    4. Rand: Der Rumpfrand hat mehr Ecken als der Kopfrand (T-Stöße, im alten Stand feine Risse). Der Kopf
       bekommt an diesen Stellen eigene Ecken mit Lage und Gewichten der Rumpfecke; sein Randdreieck wird
       dafür aufgeteilt. So haben beide Netze am Rand dieselben Ecken, auch beim Kopfdrehen und Nicken.
Der Rumpf behält Zahl und Reihenfolge seiner Ecken und Dreiecke, UVs, Gewichte und Formschlüssel (Kleider
binden an die Ecken des Rumpfes). Der Kopf bekommt je Körper 14 bis 36 Ecken und Dreiecke dazu.
"""
import io
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy import sparse
from scipy.sparse import linalg as spl
from scipy.sparse.csgraph import dijkstra
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb  # noqa: E402
from koepfe_textur_kf1 import srgb_zu_lab, lab_zu_srgb, rastern, auffuellen, stufe  # noqa: E402

BAND_FORM = 0.24    # Breite des Formbandes in Kopfhöhen (Mensch: rund 7 cm)
BAND_FARBE = 0.08   # Breite des Farbbandes in Kopfhöhen (Mensch: rund 2,5 cm); breiter wischt gemalte Schatten weg
LOCH = 0.02         # Rumpf-Randecken bis zu diesem Abstand von einer Kopf-Randkante gehören zum Rand (Kopfhöhen)
VOLL = 0.35         # bis zu diesem Anteil des Bandes wirkt die Glättung voll
QUER_VOLL, QUER_ENDE = 0.06, 0.14   # bis hier voll bzw. gar nicht mehr seitlich rücken (Kopfhöhen)
RAND_FARBE = 0.92  # Anteil, mit dem der Hautton im Farbband durch das gemeinsame Feld ersetzt wird
GEWICHT_GLATT, GEWICHT_RUNDEN = 0.0, 6   # Anteil je Runde und Zahl der Runden beim Mitteln der Gewichte im Band
HUB_GRENZE = 0.16
KIPP_HAUT, KIPP_STOFF, KIPP_RUNDEN = 40.0, 100.0, 60   # Grad, ab denen ein Dreieck als gekippt gilt; Runden
LAGE_MIN = 0.0005      # m: Mindestabstand zwischen Wäsche und der Haut darunter
TIEFE = 0.0015         # m: so tief liegen Rumpfecken unter der Kopfhaut, wo der Rumpf unter dem Kopf weiterläuft
GEWICHT_BAND = 0.12    # Kopfhöhen über dem Rand, in denen die Gewichte des Kopfes neu verteilt werden   # größter Weg einer Ecke in Kopfhöhen (Mensch: rund 5 cm; erreicht wird das nur an tiefen Falten)


class Teil:
    """Ein Primitiv mit seinen Zugriffen."""

    def __init__(self, g, prim):
        self.g, self.prim = g, prim
        at = prim['attributes']
        self.pos = g.zugriff(at['POSITION']).astype(np.float64)
        self.nor = g.zugriff(at['NORMAL']).astype(np.float64)
        self.tan = g.zugriff(at['TANGENT']).astype(np.float64) if 'TANGENT' in at else None
        self.uv = g.zugriff(at['TEXCOORD_0']).astype(np.float64)
        self.idx = g.zugriff(prim['indices']).reshape(-1, 3).astype(np.int64)
        self.sonst = {n: g.zugriff(at[n]).copy() for n in at if n not in ('POSITION', 'NORMAL', 'TANGENT', 'TEXCOORD_0')}
        self.neu_ecken = 0
        self.gewichte_neu = False
        mat = g.j['materials'][prim['material']]
        self.material = mat['name']
        tex = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture')
        self.bild_i = g.j['textures'][tex['index']]['source'] if tex else None

    def zurueck(self):
        at = self.prim['attributes']
        if self.neu_ecken:   # Ecken sind dazugekommen: alle Zugriffe dieser Fläche neu ablegen
            self.g.zugriff_neu(at['POSITION'], self.pos)
            self.g.zugriff_neu(at['NORMAL'], self.nor)
            if self.tan is not None:
                self.g.zugriff_neu(at['TANGENT'], self.tan)
            self.g.zugriff_neu(at['TEXCOORD_0'], self.uv)
            for name, werte in self.sonst.items():
                self.g.zugriff_neu(at[name], werte)
            self.g.zugriff_neu(self.prim['indices'], self.idx.reshape(-1, 1))
            return
        self.g.zugriff_schreiben(at['POSITION'], self.pos)
        self.g.zugriff_schreiben(at['NORMAL'], self.nor)
        if self.tan is not None:
            self.g.zugriff_schreiben(at['TANGENT'], self.tan)
        if self.gewichte_neu:
            self.g.zugriff_schreiben(at['JOINTS_0'], self.sonst['JOINTS_0'])
            self.g.zugriff_schreiben(at['WEIGHTS_0'], self.sonst['WEIGHTS_0'])

    def ecke_dazu(self, lage, a, b, t, gelenke, gewichte):
        """Neue Ecke auf der Kante a-b: UV, Farbe und Tangente gemischt, Lage und Gewichte vorgegeben."""
        self.pos = np.vstack([self.pos, lage])
        n = self.nor[a] * (1 - t) + self.nor[b] * t
        self.nor = np.vstack([self.nor, n / max(np.linalg.norm(n), 1e-12)])
        if self.tan is not None:
            self.tan = np.vstack([self.tan, self.tan[a] if t < 0.5 else self.tan[b]])
        self.uv = np.vstack([self.uv, self.uv[a] * (1 - t) + self.uv[b] * t])
        for name, werte in self.sonst.items():
            if name == 'JOINTS_0':
                neu = gelenke
            elif name == 'WEIGHTS_0':
                neu = gewichte
            else:
                neu = (werte[a].astype(np.float64) * (1 - t) + werte[b].astype(np.float64) * t).astype(werte.dtype)
            self.sonst[name] = np.vstack([werte, np.asarray(neu).reshape(1, -1).astype(werte.dtype)])
        self.neu_ecken += 1
        return len(self.pos) - 1


def naechster_punkt(p, dreiecke):
    """Je Punkt der nächste Punkt auf einer Dreiecksfläche (dreiecke: n x 3 x 3). Gibt die Normale des getroffenen
    Dreiecks, die Höhe des Punkts über ihm (negativ: darunter) und den Abstand zurück (nach Ericson)."""
    a, b, c = dreiecke[None, :, 0], dreiecke[None, :, 1], dreiecke[None, :, 2]
    q = p[:, None, :]
    ab, ac, ap = b - a, c - a, q - a
    d1, d2 = (ab * ap).sum(-1), (ac * ap).sum(-1)
    bp = q - b
    d3, d4 = (ab * bp).sum(-1), (ac * bp).sum(-1)
    cp = q - c
    d5, d6 = (ab * cp).sum(-1), (ac * cp).sum(-1)
    va, vb, vc = d3 * d6 - d5 * d4, d5 * d2 - d1 * d6, d1 * d4 - d3 * d2
    nenner = np.where(np.abs(va + vb + vc) < 1e-30, 1e-30, va + vb + vc)
    v, w = vb / nenner, vc / nenner
    punkt = a + ab * v[..., None] + ac * w[..., None]                       # innen
    def setze(maske, wert):
        nonlocal punkt
        punkt = np.where(maske[..., None], wert, punkt)
    t_ab = d1 / np.where(np.abs(d1 - d3) < 1e-30, 1e-30, d1 - d3)
    t_ac = d2 / np.where(np.abs(d2 - d6) < 1e-30, 1e-30, d2 - d6)
    t_bc = (d4 - d3) / np.where(np.abs((d4 - d3) + (d5 - d6)) < 1e-30, 1e-30, (d4 - d3) + (d5 - d6))
    setze((va <= 0) & (d4 - d3 >= 0) & (d5 - d6 >= 0), b + (c - b) * t_bc[..., None])
    setze((vb <= 0) & (d2 >= 0) & (d6 <= 0), a + ac * t_ac[..., None])
    setze((vc <= 0) & (d1 >= 0) & (d3 <= 0), a + ab * t_ab[..., None])
    setze((d6 >= 0) & (d5 <= d6), np.broadcast_to(c, punkt.shape))
    setze((d3 >= 0) & (d4 <= d3), np.broadcast_to(b, punkt.shape))
    setze((d1 <= 0) & (d2 <= 0), np.broadcast_to(a, punkt.shape))
    ab2 = np.linalg.norm(q - punkt, axis=-1)
    k = ab2.argmin(1)
    zeile = np.arange(len(p))
    n = np.cross(dreiecke[k, 1] - dreiecke[k, 0], dreiecke[k, 2] - dreiecke[k, 0])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-15)
    return n, np.einsum('ij,ij->i', p - punkt[zeile, k], n), ab2[zeile, k]


def bearbeiten(quelle, ziel, kennung, bilder=None):
    g = Glb(os.path.join(quelle, kennung + '.glb'))
    j = g.j
    kopf_netz = [m for m in j['meshes'] if m['name'].endswith('_Kopf')][0]
    rumpf_netz = [m for m in j['meshes'] if m['name'].endswith('_N7D')][0]
    kopf = Teil(g, [p for p in kopf_netz['primitives'] if '_Haut' in j['materials'][p['material']]['name']][0])
    # Der Rumpf besteht aus mehreren Flächen (Haut, Säume, Wäsche), die zusammen eine Oberfläche bilden.
    rumpfteile = [Teil(g, p) for p in rumpf_netz['primitives']]
    teile = [kopf] + rumpfteile
    hoehe = kopf.pos[:, 1].max() - kopf.pos[:, 1].min()

    # -- gemeinsame Fläche: Ecken beider Netze nach Lage verschweißen (auch UV-Nahtdoppel)
    # Bei den Frauenkörpern liegen einige Randecken des Kopfes bis knapp 1 mm neben ihrer Rumpfecke:
    # auf die Rumpfecke setzen, dann gelten sie als gemeinsame Ecke.
    rumpf_alle = np.concatenate([t.pos for t in rumpfteile])
    unten = np.where(kopf.pos[:, 1] < kopf.pos[:, 1].min() + 0.25 * hoehe)[0]
    abstand, treffer = cKDTree(rumpf_alle).query(kopf.pos[unten])
    nah = (abstand > 0) & (abstand < 0.005 * hoehe)
    kopf.pos[unten[nah]] = rumpf_alle[treffer[nah]]
    angesetzt = int(nah.sum())
    # Der Rumpfrand hat mehr Ecken als der Kopfrand: Sie liegen als T-Stöße auf den Randkanten des Kopfes.
    # Der Kopf bekommt dort eigene Ecken (Lage und Gewichte wie die Rumpfecke, das Randdreieck wird
    # aufgeteilt). Danach haben beide Netze am Rand dieselben Ecken, auch wenn der Kopf sich dreht.
    def randkanten(ecken):
        k = np.sort(np.concatenate([ecken[:, [0, 1]], ecken[:, [1, 2]], ecken[:, [2, 0]]]), axis=1)
        k, zahl = np.unique(k, axis=0, return_counts=True)
        return k[zahl == 1]

    def schweissen(lagen, tol=3e-4):
        """Ecken am selben Ort zusammenfassen (bis 0,3 mm Abstand: die Flächen des Rumpfes sind nicht überall
        genau aneinandergesetzt). Gibt je Ort die erste Ecke und je Ecke ihren Ort zurück."""
        eltern = np.arange(len(lagen))

        def wurzel(i):
            while eltern[i] != i:
                eltern[i] = eltern[eltern[i]]
                i = eltern[i]
            return i
        for a_, b_ in cKDTree(lagen).query_pairs(tol):
            ra, rb = wurzel(a_), wurzel(b_)
            if ra != rb:
                eltern[max(ra, rb)] = min(ra, rb)
        w_ = np.array([wurzel(i) for i in range(len(lagen))])
        erst_, rueck_ = np.unique(w_, return_inverse=True)
        return erst_, rueck_.reshape(-1)

    eingesetzt = 0
    gesetzt = 0
    kr_erst, kr = schweissen(kopf.pos)
    kkanten = randkanten(kr[kopf.idx])
    kP = kopf.pos[kr_erst]
    tief_genug = (kP[kkanten[:, 0], 1] < kopf.pos[:, 1].min() + 0.25 * hoehe) & (kP[kkanten[:, 1], 1] < kopf.pos[:, 1].min() + 0.25 * hoehe)
    kkanten = kkanten[tief_genug]
    rr_erst, rr = schweissen(rumpf_alle)
    rP = rumpf_alle[rr_erst]
    grenz_r = np.cumsum([0] + [len(t.pos) for t in rumpfteile])
    rkanten = randkanten(np.concatenate([rr[a0:a0 + len(t.pos)][t.idx] for t, a0 in zip(rumpfteile, grenz_r)]))
    kopf_baum = cKDTree(kP[np.unique(kkanten)])
    kand = np.unique(rkanten)
    kand = kand[kopf_baum.query(rP[kand])[0] > 1e-4]          # Rumpf-Randecken ohne Kopfecke am selben Ort
    A0, B0 = kP[kkanten[:, 0]], kP[kkanten[:, 1]]
    je_kante = {}
    grenz_alle = np.cumsum([0] + [len(t.pos) for t in rumpfteile])

    def rumpf_setzen(v, lage, wie=None):
        """Alle Rumpfecken des Ortes v an eine neue Lage setzen; mit wie auch Gelenke und Gewichte der Ecke wie."""
        for t, a0 in zip(rumpfteile, grenz_alle):
            lokal = np.where(rr[a0:a0 + len(t.pos)] == v)[0]
            t.pos[lokal] = lage
            if wie is not None:
                t.sonst['JOINTS_0'][lokal] = wie[0]
                t.sonst['WEIGHTS_0'][lokal] = wie[1]
                t.gewichte_neu = True
        rP[v] = lage

    rj = np.concatenate([t.sonst['JOINTS_0'] for t in rumpfteile])
    rw = np.concatenate([t.sonst['WEIGHTS_0'] for t in rumpfteile])
    rumpf_baum = cKDTree(rP)
    for v in kand:
        ab = B0 - A0
        tt_ = np.clip(np.einsum('ij,ij->i', rP[v] - A0, ab) / np.maximum(np.einsum('ij,ij->i', ab, ab), 1e-12), 0, 1)
        d = np.linalg.norm(A0 + ab * tt_[:, None] - rP[v], axis=1)
        q = int(d.argmin())
        if d[q] >= LOCH * hoehe:
            continue
        if 0.06 < tt_[q] < 0.94:
            # auf die Kante setzen (schließt kleine Löcher des alten Anschlusses, ohne dass sich Flächen überlappen)
            rumpf_setzen(v, A0[q] + ab[q] * tt_[q])
            je_kante.setdefault(q, []).append((float(tt_[q]), int(v)))
        else:
            # dicht an einer Randecke des Kopfes: dorthin setzen, mit den Gewichten der Rumpfecke, die dort schon liegt
            ecke = A0[q] if tt_[q] <= 0.06 else B0[q]
            ab_, partner = rumpf_baum.query(ecke)
            if ab_ < 3e-4 and partner != v:
                i0 = rr_erst[partner]
                rumpf_setzen(v, ecke, (rj[i0].copy(), rw[i0].copy()))
                gesetzt += 1
    for q, liste in je_kante.items():
        va, vb = kkanten[q]
        dreieck = [n for n, f in enumerate(kr[kopf.idx]) if va in f and vb in f]
        assert len(dreieck) == 1
        f = kopf.idx[dreieck[0]].copy()
        stelle = [n for n in range(3) if kr[f[n]] == va and kr[f[(n + 1) % 3]] == vb]
        vorwaerts = bool(stelle)
        if not vorwaerts:
            stelle = [n for n in range(3) if kr[f[n]] == vb and kr[f[(n + 1) % 3]] == va]
        n0 = stelle[0]
        ia, ib, ic = (f[n0], f[(n0 + 1) % 3], f[(n0 + 2) % 3])   # Kante ia-ib im Umlaufsinn, ic gegenüber
        if not vorwaerts:
            liste = [(1 - t_, v_) for t_, v_ in liste]         # Parameter läuft dann von ia (= vb) nach ib (= va)
        kette = [ia]
        for t_, v_ in sorted(liste):
            kette.append(kopf.ecke_dazu(rP[v_], ia, ib, t_, rj[rr_erst[v_]], rw[rr_erst[v_]]))
            kr = np.append(kr, kr.max() + 1)                   # neue Ecke: eigener Ort
            eingesetzt += 1
        kette.append(ib)
        neue = [[kette[n], kette[n + 1], ic] for n in range(len(kette) - 1)]
        kopf.idx[dreieck[0]] = neue[0]
        kopf.idx = np.vstack([kopf.idx, np.array(neue[1:], dtype=np.int64)])

    alle = np.concatenate([t.pos for t in teile])
    nk = len(kopf.pos)
    grenzen = np.cumsum([0] + [len(t.pos) for t in teile])
    erst, rueck = schweissen(alle)
    m = len(erst)
    P = alle[erst]
    for t, a0 in zip(teile, grenzen):
        t.r = rueck[a0:a0 + len(t.pos)]                  # verschweißte Ecke je eigener Ecke
    FR = np.concatenate([t.r[t.idx] for t in rumpfteile])
    F = np.concatenate([kopf.r[kopf.idx], FR])
    # Hautflächen (Kopfhaut und Grundhaut des Rumpfes) getrennt von Saum und Wäsche merken
    f_haut = np.concatenate([np.ones(len(kopf.idx), bool)] + [np.full(len(t.idx), 'tripo' in t.material) for t in rumpfteile])
    f_stoff = np.concatenate([np.zeros(len(kopf.idx), bool)] + [np.full(len(t.idx), 'tripo' not in t.material and '_Haut' not in t.material) for t in rumpfteile])
    gut = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])
    F, f_haut, f_stoff = F[gut], f_haut[gut], f_stoff[gut]
    von_kopf = np.zeros(m, bool)
    von_kopf[rueck[:nk]] = True
    von_rumpf = np.zeros(m, bool)
    von_rumpf[rueck[nk:]] = True
    rand = von_kopf & von_rumpf
    assert rand.sum() >= 12, f'{kennung}: Rand nicht gefunden ({rand.sum()} gemeinsame Ecken)'

    # -- Abstand zum Rand über die Kanten, dazu die nächste Randecke
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]])
    e = np.unique(np.sort(e, axis=1), axis=0)
    laenge = np.linalg.norm(P[e[:, 0]] - P[e[:, 1]], axis=1)
    G = sparse.coo_matrix((laenge, (e[:, 0], e[:, 1])), shape=(m, m))
    G = (G + G.T).tocsr()
    ri = np.where(rand)[0]
    dist, _, quelle_ecke = dijkstra(G, indices=ri, min_only=True, return_predecessors=True)
    dist = np.where(np.isfinite(dist), dist, 1e9)
    # Lose Lagen: Manche Hautflächen des Rumpfes liegen als eigene Lage über der Haut (Säume unter der Wäsche) und
    # hängen nicht an der Fläche des Halses. Sie übernehmen Abstand, Weg und Farbänderung der nächsten Ecke der
    # Halsfläche, sonst klaffen sie nach dem Glätten auf oder behalten eine Farbkante.
    lose = dist > 1e8
    spender = np.arange(m)
    fest_i = np.where(~lose & (dist < 2.0 * BAND_FORM * hoehe))[0]
    if lose.any() and len(fest_i):
        ab_l, naechster = cKDTree(P[fest_i]).query(P[lose])
        li = np.where(lose)[0]
        nah_l = ab_l < 0.06 * hoehe
        spender[li[nah_l]] = fest_i[naechster[nah_l]]
        dist[li[nah_l]] = dist[fest_i[naechster[nah_l]]]
    lose_im_band = lose & (spender != np.arange(m))

    # -- Form: doppelter Laplace im Band, Ecken außerhalb fest
    R = BAND_FORM * hoehe
    frei = (dist < R) & ~lose
    A = sparse.coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(m, m)).tocsr()
    grad = np.asarray(A.sum(1)).ravel()
    # Für die Form zählen nahe Nachbarn mehr (Gewicht 1/Kantenlänge): Die Ecken rutschen beim Glätten dann
    # kaum seitlich, auch wo das Netz ungleichmäßig ist.
    gew = 1.0 / np.maximum(laenge, 1e-5)
    AG = sparse.coo_matrix((np.r_[gew, gew], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(m, m)).tocsr()
    L = sparse.diags(1.0 / np.maximum(np.asarray(AG.sum(1)).ravel(), 1e-12)) @ AG - sparse.identity(m)
    L2 = (L @ L).tocsr()
    fi, xi = np.where(frei)[0], np.where(~frei)[0]
    glatt = P.copy()
    loeser = spl.splu(L2[fi][:, fi].tocsc())
    for a in range(3):
        glatt[fi, a] = loeser.solve(-(L2[fi][:, xi] @ P[xi, a]))
    glatt[lose_im_band] = P[lose_im_band] + (glatt - P)[spender[lose_im_band]]
    # alte Normalen der gemeinsamen Fläche (Fläche als Gewicht)
    def normalen(Q):
        fn = np.cross(Q[F[:, 1]] - Q[F[:, 0]], Q[F[:, 2]] - Q[F[:, 0]])
        n = np.zeros((m, 3))
        for a in range(3):
            np.add.at(n, F[:, a], fn)
        return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    N0 = normalen(P)
    w = 1 - stufe(VOLL * R, R, dist)
    # Außen im Band rückt jede Ecke nur entlang ihrer alten Normalen (die Textur verrutscht nicht).
    # Dicht am Rand sitzt der alte Anschluss als Falte: Der Halsrand des Kopfes steht wie ein Kragen über
    # dem Rumpf. Dort rücken die Ecken ganz in die geglättete Lage, auch seitlich, damit die Falte aufgeht.
    weg = glatt - P
    laengs = N0 * np.einsum('ij,ij->i', weg, N0)[:, None]
    ganz = 1 - stufe(QUER_VOLL * hoehe, QUER_ENDE * hoehe, dist)
    weg = (laengs + (weg - laengs) * ganz[:, None]) * w[:, None]
    weg[lose_im_band] = weg[spender[lose_im_band]]            # lose Lagen gehen genau mit
    grenze = HUB_GRENZE * hoehe
    betrag = np.linalg.norm(weg, axis=1)
    weg *= (grenze * np.tanh(betrag / grenze) / np.maximum(betrag, 1e-12))[:, None]   # weich begrenzen
    Pn = P + weg

    # -- Gekippte Dreiecke aufrichten: Wo eine Fläche gegen die (geglätteten) Normalen ihrer Ecken kippt, liegt die
    #    Haut als kleine Falte übereinander (dünner dunkler Strich, bei Kopfdrehung ein Spalt). Die Ecken solcher
    #    Dreiecke rücken schrittweise zur Mitte ihrer Nachbarn, bis nichts mehr kippt. Haut ab 40°, Saum und Wäsche
    #    erst ab 100° (dort sind steile Flächen die gewollte Stufe des Saums).
    Ad = sparse.diags(1.0 / np.maximum(grad, 1)) @ A
    beweglich = (dist < R) & ~lose
    im_band = (dist[F] < 1.2 * R).all(1)
    grenz_cos = np.where(f_haut, np.cos(np.radians(KIPP_HAUT)), np.cos(np.radians(KIPP_STOFF)))

    def gekippt(Q):
        fn = np.cross(Q[F[:, 1]] - Q[F[:, 0]], Q[F[:, 2]] - Q[F[:, 0]])
        fl = np.linalg.norm(fn, axis=1)
        vn = normalen(Q)
        for _ in range(2):
            vn = vn + Ad @ vn
            vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)
        fnn = fn / np.maximum(fl[:, None], 1e-15)
        kleinst = np.min(np.stack([np.einsum('ij,ij->i', fnn, vn[F[:, a]]) for a in range(3)], 1), 1)
        return im_band & (fl > 1e-12) & (kleinst < grenz_cos)

    gekippt_vorher = int(gekippt(Pn).sum())
    for _ in range(KIPP_RUNDEN):
        schlecht = gekippt(Pn)
        if not schlecht.any():
            break
        ecken = np.unique(F[schlecht])
        ecken = ecken[beweglich[ecken]]
        if not len(ecken):
            break
        Pn[ecken] += 0.5 * ((Ad @ Pn)[ecken] - Pn[ecken])
    gekippt_nachher = int(gekippt(Pn).sum())

    # -- Rumpf unter dem Kopf: Bei den Frauenkörpern laufen die Träger der Wäsche (und Haut des Rumpfes) über den
    #    Halsrand hinaus unter dem Kragen des Kopfes weiter. Ist der Kragen geglättet, liegt die Kopfhaut flach
    #    über den Trägern und schneidet sie in einer gezackten Linie ab (Hautflächen mit harter Kante am Träger).
    #    Darum: Wäsche liegt auf der Haut. Ecken der Wäsche, die unter oder knapp über der neuen Kopffläche
    #    liegen, kommen TIEFE darüber (der Träger läuft sichtbar über die Schulter). Hautecken des Rumpfes, die
    #    vorher unter der Kopfhaut lagen, kommen wieder mindestens TIEFE darunter.
    FK = kopf.r[kopf.idx]
    FK = FK[(FK[:, 0] != FK[:, 1]) & (FK[:, 1] != FK[:, 2]) & (FK[:, 0] != FK[:, 2])]
    FK = FK[(P[FK][:, :, 1] < kopf.pos[:, 1].min() + 0.4 * hoehe).any(1)]
    kopf_ecken = np.unique(FK)
    stoff = np.zeros(m, bool)
    for t in rumpfteile:
        if 'tripo' not in t.material and '_Haut' not in t.material:
            stoff[t.r] = True
    kand = np.where(von_rumpf & ~von_kopf)[0]
    kand = kand[cKDTree(P[kopf_ecken]).query(P[kand])[0] < 0.025]
    unter_kopf = ueber_kopf = 0
    if len(kand):
        _, h0, d0 = naechster_punkt(P[kand], P[FK])
        drunter = ~stoff[kand] & (h0 < -2e-4) & (d0 < 0.012) & (np.abs(h0) > 0.7 * d0)
        for _ in range(4):
            n1, h1, d1 = naechster_punkt(Pn[kand], Pn[FK])
            ueber_flaeche = (d1 < 0.02) & (np.abs(h1) > 0.5 * d1)        # über oder unter der Fläche, nicht neben dem Rand
            heben = stoff[kand] & ueber_flaeche & (h1 < TIEFE)
            senken = drunter & (h1 > -TIEFE) & (d1 < 0.02)
            Pn[kand[heben]] += n1[heben] * (TIEFE - h1[heben])[:, None]
            Pn[kand[senken]] += n1[senken] * (-TIEFE - h1[senken])[:, None]
            unter_kopf = max(unter_kopf, int(senken.sum())); ueber_kopf = max(ueber_kopf, int(heben.sum()))
            if not heben.any() and not senken.any():
                break

    # -- Wäsche und Haut darunter: Unter dem Rand der Wäsche läuft die Haut (Saum) als eigene Lage weiter. Das
    #    Glätten verschiebt beide Lagen verschieden, danach stößt die Haut stellenweise durch die Wäsche (die
    #    Trägerenden verschwinden unter Hautflächen mit harter Kante). Die Reihenfolge von vorher wird wieder
    #    hergestellt: Ecken der Wäsche, die über der Haut lagen, liegen wieder darüber; Hautecken, die unter der
    #    Wäsche lagen, wieder darunter (Abstand wie vorher, mindestens LAGE_MIN, höchstens TIEFE).
    nah_band = dist < 1.6 * R
    stoff_innen = stoff & nah_band & von_rumpf & ~von_kopf
    f_unter = ~f_stoff & ~stoff[F].any(1) & nah_band[F].any(1)          # Hautflächen ohne Ecke der Wäsche
    f_ueber = f_stoff & nah_band[F].any(1)
    lagen_gehoben = lagen_gesenkt = 0
    if stoff_innen.any() and f_unter.any() and f_ueber.any():
        se = np.where(stoff_innen)[0]
        _, a0, b0 = naechster_punkt(P[se], P[F[f_unter]])
        war_drueber = (a0 > 1e-4) & (b0 < 0.012) & (a0 > 0.5 * b0)
        soll_s = np.clip(a0, LAGE_MIN, TIEFE)
        he = np.where(~stoff & nah_band & von_rumpf & ~rand)[0]
        _, c0, e0 = naechster_punkt(P[he], P[F[f_ueber]])
        war_drunter = (c0 < -1e-4) & (e0 < 0.012) & (-c0 > 0.5 * e0)
        soll_h = -np.clip(-c0, LAGE_MIN, TIEFE)
        for _ in range(4):
            n1, a1, b1 = naechster_punkt(Pn[se], Pn[F[f_unter]])
            heben = war_drueber & (a1 < soll_s) & (b1 < 0.02)
            Pn[se[heben]] += n1[heben] * (soll_s - a1)[heben][:, None]
            n2, c1, e1 = naechster_punkt(Pn[he], Pn[F[f_ueber]])
            senken = war_drunter & (c1 > soll_h) & (e1 < 0.02)
            Pn[he[senken]] += n2[senken] * (soll_h - c1)[senken][:, None]
            lagen_gehoben = max(lagen_gehoben, int(heben.sum())); lagen_gesenkt = max(lagen_gesenkt, int(senken.sum()))
            if not heben.any() and not senken.any():
                break
    hub = np.linalg.norm(Pn - P, axis=1)
    N1 = normalen(Pn)
    naht = rand

    # -- Gewichte im Band weich machen: Vorn am Halsansatz hingen Nachbarecken fast ganz am linken bzw. rechten
    #    Schlüsselbein oder am Kopf. Beim Kopfdrehen knickte die Haut dort scharf ein (dunkler Strich). Im Band
    #    werden die Gewichte über die Nachbarn gemittelt, außerhalb bleiben sie.
    zahl_gel = len(j['skins'][0]['joints'])
    D = np.zeros((m, zahl_gel)); zaehler = np.zeros(m)
    for t in teile:
        Jt, Wt = t.sonst['JOINTS_0'].astype(np.int64), t.sonst['WEIGHTS_0'].astype(np.float64)
        for q in range(4):
            np.add.at(D, (t.r, Jt[:, q]), Wt[:, q])
        np.add.at(zaehler, t.r, 1)
    D /= np.maximum(zaehler, 1)[:, None]
    D0 = D.copy()
    wg = (1 - stufe(0.45 * R, 1.2 * R, dist)) * GEWICHT_GLATT
    Ad = sparse.diags(1.0 / np.maximum(grad, 1)) @ A
    for _ in range(GEWICHT_RUNDEN):
        D = D * (1 - wg)[:, None] + (Ad @ D) * wg[:, None]
    D[lose_im_band] = D0[lose_im_band] + (D - D0)[spender[lose_im_band]]
    # Gewichtssprung der untersten Kopfreihen: Die Randecken tragen die Gewichte des Rumpfes (Kopfknochen um 0,05),
    # die Reihe darüber hing schon zur Hälfte am Kopfknochen. Beim Drehen und Nicken kippte diese eine Reihe.
    # Nur im Kopf, Rand und Rumpf bleiben: Die Gewichte der Kopfecken bis GEWICHT_BAND über dem Rand werden
    # zwischen Rand und dem Rest des Kopfes harmonisch (Mittel der Nachbarn) neu verteilt.
    # Randecken des Kopfes bekommen genau die Gewichte des Rumpfes (sonst öffnet sich die Naht beim Drehen).
    Dr = np.zeros((m, zahl_gel)); zr = np.zeros(m)
    for t in rumpfteile:
        Jt, Wt = t.sonst['JOINTS_0'].astype(np.int64), t.sonst['WEIGHTS_0'].astype(np.float64)
        for q in range(4):
            np.add.at(Dr, (t.r, Jt[:, q]), Wt[:, q])
        np.add.at(zr, t.r, 1)
    Dr /= np.maximum(zr, 1)[:, None]
    D[rand] = Dr[rand]
    fw = von_kopf & ~von_rumpf & (dist < GEWICHT_BAND * hoehe)
    gewicht_ecken = int(fw.sum())
    if gewicht_ecken:
        wi, xi2 = np.where(fw)[0], np.where(~fw)[0]
        Lw = (sparse.identity(m) - Ad).tocsr()
        D[wi] = spl.splu(Lw[wi][:, wi].tocsc()).solve(-(Lw[wi][:, xi2] @ D[xi2]))
    nur_kopf = fw | rand
    D = np.clip(D, 0, None)
    geaendert_g = np.abs(D - D0).max(1) > 1e-4
    for t in teile:
        lokal = np.where(geaendert_g[t.r] & ((t is kopf) & nur_kopf[t.r] | (GEWICHT_GLATT > 0)))[0]
        if not len(lokal):
            continue
        Jn, Wn = t.sonst['JOINTS_0'], t.sonst['WEIGHTS_0']
        assert Wn.dtype == np.float32, 'Gewichte nicht als Kommazahl'
        for i in lokal:
            zeile = D[t.r[i]]
            beste = np.argsort(-zeile)[:4]
            werte = zeile[beste] / max(zeile[beste].sum(), 1e-12)
            Jn[i] = np.where(werte > 0, beste, 0)
            Wn[i] = werte
        t.gewichte_neu = True

    # -- zurück in beide Netze
    wn = np.clip(1 - stufe(R, 1.5 * R, dist), 0, 1)  # Normalen etwas weiter als die Form
    # Neue Normalen nur dort, wo sich die Form wirklich geändert hat (über etwa 1 mm) oder ein Nachbar sich
    # bewegt hat. Sonst bleiben die alten Normalen: Sie stammen aus dem feineren Ausgangsnetz, neu gerechnete
    # aus den groben Dreiecken sähen als hellere oder dunklere Vieleckfläche anders aus.
    bewegt = stufe(0.0003, 0.0015, hub)
    bewegt = np.maximum(bewegt, np.asarray(A.multiply(bewegt[None, :]).max(1).todense()).ravel() * 0.6)
    wn = wn * bewegt
    for t in teile:
        r = t.r
        t.pos = t.pos + (Pn - P)[r]
        neu = t.nor * (1 - wn[r])[:, None] + N1[r] * wn[r][:, None]
        streng = naht[r]
        neu[streng] = N1[r][streng]
        t.nor = neu / np.maximum(np.linalg.norm(neu, axis=1, keepdims=True), 1e-12)
        if t.tan is not None:
            tt = t.tan[:, :3] - t.nor * np.einsum('ij,ij->i', t.tan[:, :3], t.nor)[:, None]
            tt /= np.maximum(np.linalg.norm(tt, axis=1, keepdims=True), 1e-12)
            beruehrt = wn[r] > 0
            t.tan[beruehrt, :3] = tt[beruehrt]
        t.zurueck()

    # -- Farbe: Im Farbband wird der großflächige Hautton beider Bilder durch ein gemeinsames, glattes Feld
    #    ersetzt. Das Feld kommt aus den Ecken am Bandende (dort bleibt jedes Bild, wie es ist) und läuft
    #    über die verschweißte Fläche harmonisch durch (Laplace). So verschwinden Farbsprung, die Linie der
    #    alten Halsrand-Angleichung und dunkle Inselränder; die feine Zeichnung der Haut bleibt.
    ersatz = {}
    rumpf = max((t for t in rumpfteile if t.bild_i is not None), key=lambda t: int(rand[t.r].sum()))
    RF = BAND_FARBE * hoehe
    # Kopfhaut und alle Hautflächen des Rumpfes (Grundhaut und Saum). Bei den Frauenkörpern liegt der Saum am
    # Rand und teilt sein Bild mit der Wäsche: Bildpunkte der Wäsche werden darum ausgenommen (sonst wurden die
    # Trägerenden hautfarben), und die Grundhaut gehört dazu (sonst steht an der Grenze von Saum und Grundhaut
    # mitten im Band eine harte Farbkante).
    hautteile = [kopf] + [t for t in rumpfteile if t.bild_i is not None and ('tripo' in t.material or '_Haut' in t.material)]
    keine_haut = [t for t in rumpfteile if t not in hautteile and t.bild_i is not None]
    ecke_farbe = np.zeros((m, 3)); ecke_zahl = np.zeros(m)
    daten = []
    for t in hautteile:
        bild = Image.open(io.BytesIO(g.bild_bytes(t.bild_i)))
        lab = srgb_zu_lab(np.asarray(bild.convert('RGB')))
        n = lab.shape[0]
        uv = t.uv % 1.0 if t.uv.max() > 1.001 or t.uv.min() < -0.001 else t.uv
        _, deck = rastern(uv, t.idx, np.zeros((len(uv), 1), np.float32), n // 2)
        deck = nd.zoom(deck.astype(np.float32), 2, order=1) > 0.5
        d = deck.astype(np.float32)

        def tief(sig, lab=lab, d=d):
            nenner = np.maximum(nd.gaussian_filter(d, sig), 1e-4)
            return np.stack([nd.gaussian_filter(lab[..., a] * d, sig) / nenner for a in range(3)], -1)
        grob = tief(n / 2048 * 12)
        q = uv * n - 0.5
        c = np.stack([nd.map_coordinates(grob[..., a], [q[:, 1], q[:, 0]], order=1, mode='nearest') for a in range(3)], -1)
        np.add.at(ecke_farbe, t.r, c); np.add.at(ecke_zahl, t.r, 1)
        fremd = np.zeros((n, n), bool)                         # Bildpunkte anderer Flächen im selben Bild (Wäsche)
        for o in keine_haut:
            if o.bild_i == t.bild_i:
                ouv = o.uv % 1.0 if o.uv.max() > 1.001 or o.uv.min() < -0.001 else o.uv
                _, od = rastern(ouv, o.idx, np.zeros((len(ouv), 1), np.float32), n)
                fremd |= od
        fremd &= ~nd.binary_erosion(deck, iterations=1)
        daten.append((t, bild.format, lab, uv, deck, tief(n / 2048 * 5), fremd))
    hat = ecke_zahl > 0
    ecke_farbe /= np.maximum(ecke_zahl, 1)[:, None]
    innen = hat & (dist < RF) & ~lose
    fest = hat & ~innen & ~lose
    AH = A.multiply(hat[None, :]).tocsr()
    LH = (sparse.diags(1.0 / np.maximum(np.asarray(AH.sum(1)).ravel(), 1)) @ AH - sparse.identity(m)).tocsr()
    ii, ff = np.where(innen)[0], np.where(fest)[0]
    feld = ecke_farbe.copy()
    # ganz leicht an der eigenen Farbe festhalten: Flächenstücke ohne Verbindung zum Bandende bleiben, wie sie sind
    halt = 1e-3
    loeser_f = spl.splu((LH[ii][:, ii] - halt * sparse.identity(len(ii))).tocsc())
    for a in range(3):
        feld[ii, a] = loeser_f.solve(-(LH[ii][:, ff] @ ecke_farbe[ff, a]) - halt * ecke_farbe[ii, a])
    feld[lose_im_band] = ecke_farbe[lose_im_band] + (feld - ecke_farbe)[spender[lose_im_band]]
    wf = (1 - stufe(0.35 * RF, RF, dist)) * hat * ~lose
    groesste = float(np.abs(feld[ri] - ecke_farbe[ri]).max())
    fertig = {}                                              # je Bild: Format und neues Bild (zwei Flächen können ein Bild teilen)
    for t, fmt, lab, uv, deck, fein, fremd in daten:
        if t.bild_i in fertig:
            lab = fertig[t.bild_i][1]
        n = lab.shape[0]
        werte = np.concatenate([feld[t.r], wf[t.r][:, None]], 1).astype(np.float32)
        klein, dk = rastern(uv, t.idx, werte, n // 2)
        klein = auffuellen(klein, dk) if dk.any() else klein
        gross = nd.zoom(klein, (2, 2, 1), order=1)
        nah = nd.gaussian_filter(nd.binary_dilation(deck, iterations=10).astype(np.float32), 2)[..., None]
        gw = np.clip(gross[..., 3:4], 0, 1) * nah * RAND_FARBE
        gw = gw * (~nd.binary_dilation(fremd, iterations=1))[..., None]
        fertig[t.bild_i] = (fmt, lab + gw * (gross[..., :3] - fein), t)
    for bild_i, (fmt, lab, t) in fertig.items():
        rgb = lab_zu_srgb(lab)
        puffer = io.BytesIO()
        if fmt == 'JPEG':
            Image.fromarray(rgb, 'RGB').save(puffer, 'JPEG', quality=95, subsampling=0)
            ersatz[bild_i] = (puffer.getvalue(), 'image/jpeg')
        else:
            Image.fromarray(rgb, 'RGB').save(puffer, 'PNG', optimize=True)
            ersatz[bild_i] = (puffer.getvalue(), 'image/png')
        if bilder:
            os.makedirs(bilder, exist_ok=True)
            Image.fromarray(rgb).resize((1024, 1024), Image.LANCZOS).save(os.path.join(bilder, f'{kennung}_bild{bild_i}_nachher.jpg'), quality=88)

    # -- Glanz: Kopfhaut (Rauheit 0,58, Spiegelanteil 0,56) und Rumpfhaut (Rauheit 0,9, ohne Angabe zum
    #    Spiegelanteil) glänzten verschieden; im Licht stand darum eine Kante genau auf dem Rand. Die Kopfhaut
    #    übernimmt die Werte der Rumpfhaut. (Umgekehrt träten die Säume des Rumpfes mit eigenem Normalenbild
    #    glänzend hervor; das zeigte die Prüfung.)
    kopf_mat = j['materials'][kopf.prim['material']]
    rumpf_mat = j['materials'][rumpf.prim['material']]
    kopf_mat['pbrMetallicRoughness']['roughnessFactor'] = rumpf_mat['pbrMetallicRoughness']['roughnessFactor']
    if 'KHR_materials_specular' not in rumpf_mat.get('extensions', {}):
        kopf_mat.get('extensions', {}).pop('KHR_materials_specular', None)
        if not kopf_mat.get('extensions', True):
            kopf_mat.pop('extensions')
    aus = np.einsum('ij,ij->i', Pn - P, N1)
    os.makedirs(ziel, exist_ok=True)
    g.schreiben(os.path.join(ziel, kennung + '.glb'), ersatz)
    print(f'{kennung}: Randecken {rand.sum()} ({angesetzt} angesetzt) und {eingesetzt} im Kopf eingesetzte Ecken, {gesetzt} Rumpfecken auf Randecken gesetzt, Band {R * 100:.1f} cm mit {frei.sum()} Ecken, '
          f'größter Hub {np.abs(hub).max() * 1000:.1f} mm (Kopf {np.abs(hub[von_kopf & ~von_rumpf]).max() * 1000:.1f}, '
          f'Rumpf {np.abs(hub[von_rumpf & ~von_kopf]).max() * 1000:.1f}), nach außen höchstens {aus.max() * 1000:.1f} mm, nach innen {-aus.min() * 1000:.1f} mm, '
          f'Farbe am Rand um bis zu {groesste:.3f} verschoben (OKLab)', flush=True)
    print(f'   gekippte Dreiecke im Band {gekippt_vorher} -> {gekippt_nachher}, Rumpfecken am Kopf {len(kand)} (Haut tiefer gesetzt {unter_kopf}, Wäsche über die Kopfhaut gehoben {ueber_kopf}), '
          f'Lagen: Wäsche gehoben {lagen_gehoben}, Haut gesenkt {lagen_gesenkt}; Gewichte von {gewicht_ecken} Kopfecken neu verteilt', flush=True)


def main():
    arg = [a for a in sys.argv[1:] if not a.startswith('--')]
    bilder = next((a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--bilder=')), None)
    for kennung in (arg[2:] or ['m_m1', 'm_w1', 'z_m1', 'z_w1', 'e_m1', 'e_w1', 'h_m1', 'h_w1']):
        bearbeiten(arg[0], arg[1], kennung, bilder)


if __name__ == '__main__':
    main()
