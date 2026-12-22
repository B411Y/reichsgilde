"""Kürzt den Hals einer Stufe-20-Körperdatei: Der Kopf wird als Ganzes abgesenkt, der Hals dazwischen gestaucht.

Aufruf (Python mit numpy; kein Blender, keine KI):
    python3 hals_kuerzen.py <koerper-quelle> <koerper-ziel> <kennung>=<mm>[,g] [<kennung>=<mm>[,g] ...]

Der Kopf wird nicht verformt. Jede Ecke rückt um mm * s nach unten:
  s = 1   für alles ab 2 mm unter der Kinnunterkante (Kopf, Augen, Zähne, Zunge, Wimpern, Ohren),
  s = 0   unterhalb der Drosselgrube (0,15 Halslängen darunter),
  dazwischen ein Übergang nur nach der Höhe (Kopf und Rumpf an der Naht gleich): in der Mitte gerade, an beiden
  Enden über je ein Viertel rund auslaufend, damit die Stauchung ohne Knick einsetzt (größte Stauchung das
  1,33-Fache des Mittels). Am Rumpf läuft s außerdem
  nach außen aus (voll bis zum 1,2-Fachen des Nahtrings um die Halsachse, null ab dem 2,2-Fachen), damit die
  Schultern bleiben. Wäsche und Saum des Rumpfes gehen mit derselben Regel mit, die Lagen bleiben übereinander.
Normalen und Tangenten werden mit der Ableitung der Verschiebung mitgeführt (an der Naht bleiben sie gleich).
Skelett: Head und alle Kinder rücken starr um mm nach unten, neck_01 um mm * s seiner Höhe; neu geschrieben werden
die Ruhelage (translation von neck_01 und Head), die Umkehr-Bindematrizen und die (festen) Lagespuren beider Knochen
in jeder Animation. UVs, Dreiecke, Formschlüssel und Bilder bleiben bitgleich, die Gewichte auch – außer mit „,g“
hinter dem Wert: Dann werden die Gewichte der Kopfhaut zwischen Nahtrand und Kinnhöhe harmonisch neu verteilt (nötig
bei starker Stauchung, sonst klappen beim Nicken vorn am Hals Dreiecke um).
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb                                                     # noqa: E402
import hals_laenge_messen as hm                                                # noqa: E402

UNTER_KINN = 0.002      # der Kopf ist ab so weit unter der Kinnunterkante starr
UNTER_DROSSEL = 0.15    # die Stauchung beginnt so viele Halslängen unter der Drosselgrube
RING_VOLL, RING_NULL = 1.2, 2.2
RUND = 0.25             # Anteil der Stauchzone, über den die Verschiebung an jedem Ende rund ausläuft


def bearbeiten(quelle, ziel, kennung, mm, gewichte=False):
    d = mm / 1000.0
    pfad = '%s/%s.glb' % (quelle, kennung)
    e = hm.messen(pfad)
    g = Glb(pfad)
    j = g.j
    yk, yd = e['punkte']['kinn'][1], e['punkte']['drossel'][1]
    y1 = yk - UNTER_KINN
    y0 = yd - UNTER_DROSSEL * (yk - yd)
    # Nahtring: Ecken des Rumpfes, die auf Ecken der Kopfhaut liegen
    teile = hm.haut(g)
    kp = np.vstack([p for a, p, _ in teile if a == 'kopf'])
    rp = np.vstack([p for a, p, _ in teile if a == 'rumpf'])
    rp = rp[rp[:, 1] > y0 - 0.05]
    nah = np.array([np.min(np.linalg.norm(kp - q, axis=1)) < 1e-5 for q in rp])
    ring_ganz = rp[nah]                                   # alle gemeinsamen Randecken (für die Gewichte)
    ring = ring_ganz[ring_ganz[:, 1] > y0]
    assert len(ring) >= 12, 'Nahtring nicht gefunden'
    achse = ring[:, [0, 2]].mean(0)
    rr = float(np.linalg.norm(ring[:, [0, 2]] - achse, axis=1).max())

    def weich(t):
        # gerade Mitte, an beiden Enden über je ein Viertel rund auslaufend (Steigung dort null): Die Stauchung setzt
        # ohne Knick ein; mit Knick stand an schrägen Flächen (Nacken, Trapez) ein Ring. Größte Stauchung 1,33-fach.
        t = np.clip(t, 0, 1)
        r = RUND
        return np.where(t < r, t * t / (2 * r * (1 - r)),
                        np.where(t > 1 - r, 1 - (1 - t) ** 2 / (2 * r * (1 - r)), (t - r / 2) / (1 - r)))

    def s(p, rumpf):
        w = weich((p[:, 1] - y0) / (y1 - y0))
        if rumpf:
            r = np.linalg.norm(p[:, [0, 2]] - achse, axis=1) / rr
            t = np.clip((RING_NULL - r) / (RING_NULL - RING_VOLL), 0, 1)
            w = w * t * t * (3 - 2 * t)
        return w

    def steigung(p, rumpf):
        h = 0.0005
        gr = np.zeros_like(p)
        for a in range(3):
            v = np.zeros(3)
            v[a] = h
            gr[:, a] = (s(p + v, rumpf) - s(p - v, rumpf)) / (2 * h)
        return -d * gr                                     # Ableitung der Verschiebung in y

    # -- Gewichte der Kopfhaut am Hals (nur mit „,g“ hinter dem Wert): Zwischen Nahtrand und Kinnhöhe werden die
    #    Gewichte harmonisch neu verteilt (Rand und alles ab Kinnhöhe fest, Laplace mit Gewicht 1/Kantenlänge).
    #    Ohne das steht vorn am Hals ein Sprung im Kopf-Gewicht (bei h_w1 0,11 → 0,60 von einer Reihe zur nächsten);
    #    im gestauchten Hals klappen dort beim Nicken Dreiecke um (dunkler Strich unter dem Kiefer).
    neu_verteilt = 0
    if gewichte:
        for n in j['nodes']:
            if 'mesh' not in n or not j['meshes'][n['mesh']]['name'].endswith('_Kopf'):
                continue
            for p in j['meshes'][n['mesh']]['primitives']:
                mat = j['materials'][p['material']]['name']
                if not ('_Haut' in mat and 'Saum' not in mat):
                    continue
                at = p['attributes']
                pos = g.zugriff(at['POSITION']).astype(np.float64)
                gel = g.zugriff(at['JOINTS_0']).astype(np.int64)
                gew = g.zugriff(at['WEIGHTS_0'])
                assert gew.dtype == np.float32, 'Gewichte nicht als float32'
                idx = g.zugriff(p['indices']).reshape(-1, 3).astype(np.int64)
                _, stelle = np.unique(np.round(pos, 5), axis=0, return_inverse=True)   # Ecken an UV-Nähten zusammen
                stelle = stelle.ravel()
                m = stelle.max() + 1
                P = np.zeros((m, 3)); P[stelle] = pos
                D = np.zeros((m, len(j['skins'][0]['joints'])))
                zahl = np.zeros(m)
                for sp in range(4):
                    np.add.at(D, (stelle, gel[:, sp]), gew[:, sp].astype(np.float64))
                np.add.at(zahl, stelle, 1)
                D /= zahl[:, None]
                am_rand = np.array([np.min(np.linalg.norm(ring_ganz - q, axis=1)) < 1e-5 for q in P])
                frei = (P[:, 1] < yk) & ~am_rand
                kanten = np.unique(np.sort(np.concatenate([stelle[idx[:, [0, 1]]], stelle[idx[:, [1, 2]]], stelle[idx[:, [2, 0]]]]), 1), axis=0)
                kanten = kanten[kanten[:, 0] != kanten[:, 1]]
                kg = 1.0 / np.maximum(np.linalg.norm(P[kanten[:, 0]] - P[kanten[:, 1]], axis=1), 1e-5)
                # freie Ecken ohne festen Anschluss (lose Teile) bleiben, wie sie sind
                for _ in range(3000):
                    summe = np.zeros_like(D); nenner = np.zeros(m)
                    np.add.at(summe, kanten[:, 0], D[kanten[:, 1]] * kg[:, None]); np.add.at(nenner, kanten[:, 0], kg)
                    np.add.at(summe, kanten[:, 1], D[kanten[:, 0]] * kg[:, None]); np.add.at(nenner, kanten[:, 1], kg)
                    neu = summe / np.maximum(nenner, 1e-12)[:, None]
                    aend = np.abs(neu[frei] - D[frei]).max() if frei.any() else 0.0
                    D[frei] = neu[frei]
                    if aend < 1e-6:
                        break
                # je Ecke die vier größten Gewichte, auf Summe 1
                wahl = frei[stelle]
                oben = np.argsort(-D[stelle[wahl]], axis=1)[:, :4]
                w4 = np.take_along_axis(D[stelle[wahl]], oben, 1)
                w4 /= w4.sum(1)[:, None]
                oben = np.where(w4 > 0, oben, 0)
                gel2 = g.zugriff(at['JOINTS_0']).copy(); gew2 = gew.copy()
                gel2[wahl] = oben.astype(gel2.dtype); gew2[wahl] = w4.astype(np.float32)
                g.zugriff_schreiben(at['JOINTS_0'], gel2)
                g.zugriff_schreiben(at['WEIGHTS_0'], gew2)
                neu_verteilt += int(wahl.sum())

    bewegt = 0
    groesste = 0.0
    fertig = set()
    for n in j['nodes']:
        if 'mesh' not in n:
            continue
        m = j['meshes'][n['mesh']]
        rumpf = m['name'].endswith('_N7D')
        for p in m['primitives']:
            at = p['attributes']
            if at['POSITION'] in fertig:                   # Zähne oben und unten teilen sich nichts, aber sicher ist sicher
                continue
            fertig.add(at['POSITION'])
            pos = g.zugriff(at['POSITION']).astype(np.float64)
            w = s(pos, rumpf)
            if not w.any():
                continue
            gr = steigung(pos, rumpf)
            groesste = max(groesste, float((-gr[:, 1]).max()))
            neu = pos.copy()
            neu[:, 1] -= d * w
            g.zugriff_schreiben(at['POSITION'], neu)
            bewegt += int((w > 0).sum())
            nor = g.zugriff(at['NORMAL']).astype(np.float64)
            nn = nor - gr * (nor[:, 1] / (1 + gr[:, 1]))[:, None]
            nn /= np.maximum(np.linalg.norm(nn, axis=1), 1e-12)[:, None]
            g.zugriff_schreiben(at['NORMAL'], np.where((w > 0)[:, None] | (np.abs(gr).sum(1) > 0)[:, None], nn, nor))
            if 'TANGENT' in at:
                tan = g.zugriff(at['TANGENT']).astype(np.float64)
                t3 = tan[:, :3].copy()
                t3[:, 1] += (gr * t3).sum(1)
                t3 /= np.maximum(np.linalg.norm(t3, axis=1), 1e-12)[:, None]
                tan2 = tan.copy()
                tan2[:, :3] = t3
                g.zugriff_schreiben(at['TANGENT'], tan2)

    # -- Skelett
    sk = j['skins'][0]
    ibm = g.zugriff(sk['inverseBindMatrices']).reshape(-1, 4, 4).astype(np.float64).copy()   # Spalten zuerst abgelegt
    welt = [np.linalg.inv(m.T) for m in ibm]
    knoten = {j['nodes'][n]['name']: n for n in sk['joints']}
    platz = {n: i for i, n in enumerate(sk['joints'])}
    eltern = {c: i for i, n in enumerate(j['nodes']) for c in n.get('children', [])}
    kopf_i, hals_i = knoten['Head'], knoten['neck_01']
    assert eltern[kopf_i] == hals_i and j['nodes'][hals_i].get('children') == [kopf_i], 'unerwarteter Knochenbaum am Hals'

    def nachfahren(i):
        aus = [i]
        for c in j['nodes'][i].get('children', []):
            aus += nachfahren(c)
        return aus
    starr = [i for i in nachfahren(kopf_i) if i in platz]
    hub = {i: d for i in starr}
    hub[hals_i] = d * float(s(welt[platz[hals_i]][:3, 3][None], False)[0])
    neu_welt = {}
    for i, h in hub.items():
        w = welt[platz[i]].copy()
        w[1, 3] -= h
        neu_welt[i] = w
    for i in (hals_i, kopf_i):
        el = eltern[i]
        we_alt = welt[platz[el]]
        we_neu = neu_welt.get(el, we_alt)
        alt = (np.linalg.inv(we_alt) @ welt[platz[i]])[:3, 3]
        neu = (np.linalg.inv(we_neu) @ neu_welt[i])[:3, 3]
        steht = np.array(j['nodes'][i].get('translation', [0, 0, 0]), float)
        assert np.abs(alt - steht).max() < 2e-4, ('Ruhelage passt nicht zu den Bindematrizen', j['nodes'][i]['name'], alt, steht)
        ziel_t = steht + (neu - alt)
        j['nodes'][i]['translation'] = [float(x) for x in ziel_t]
        for an in j.get('animations', []):
            for c in an['channels']:
                if c['target'].get('node') == i and c['target']['path'] == 'translation':
                    ai = an['samplers'][c['sampler']]['output']
                    nutzer = sum(1 for b in j['animations'] for sm in b['samplers'] if sm['output'] == ai)
                    assert nutzer == 1, 'Lagespur wird mehrfach benutzt'
                    v = g.zugriff(ai).astype(np.float64)
                    assert np.abs(v - steht).max() < 2e-4, ('Lagespur ist nicht fest', an.get('name'), j['nodes'][i]['name'])
                    g.zugriff_schreiben(ai, v + (neu - alt))
    for i, w in neu_welt.items():
        ibm[platz[i]] = np.linalg.inv(w).T
    g.zugriff_schreiben(sk['inverseBindMatrices'], ibm.reshape(-1, 16))
    os.makedirs(ziel, exist_ok=True)
    g.schreiben('%s/%s.glb' % (ziel, kennung), {})
    print('%s: Kopf um %.1f mm gesenkt, Stauchzone %.1f mm (y %.4f bis %.4f), größte Stauchung %.0f %%, %d Ecken bewegt, '
          'neck_01 um %.1f mm, %d Knochen starr mit dem Kopf, Nahtring Radius %.1f mm' % (
              kennung, mm, (y1 - y0) * 1000, y0, y1, groesste * 100, bewegt, hub[hals_i] * 1000, len(starr), rr * 1000))
    if gewichte:
        print('   Gewichte von %d Ecken der Kopfhaut zwischen Nahtrand und Kinnhöhe harmonisch neu verteilt' % neu_verteilt)


def main():
    a = sys.argv[1:]
    for x in a[2:]:
        k, mm = x.split('=')
        bearbeiten(a[0], a[1], k, float(mm.split(',')[0]), mm.endswith(',g'))


if __name__ == '__main__':
    main()
