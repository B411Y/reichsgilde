"""Beinverband (Versehrung VS-1): Querschnitte des Unterschenkels messen, Sculta-Datei schreiben, Sculta formen lassen, Kontakt messen.
python -I verband_bauen.py <figuren-ordner> <ausgabe-ordner> <sculta.exe>
Alle Maße im Gelenkraum des Unterschenkels (Ruhelage, Meter). Sculta ist Z-oben: glTF (X,Y,Z) = Sculta (x, -y, z) mit x=X, y=-Z, z=Y.
"""
import sys, subprocess, json
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).parent))
exec(open(Path(__file__).parent / 'glbinfo.py', encoding='utf8').read().split('def main')[0])

FIG, AUS, SCULTA = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
AUS.mkdir(parents=True, exist_ok=True)

# Rig, Datei, Gelenk links/rechts, Trägerflächen, Aufschlag des Trägers (Beinling der Stadt: 2 mm über der Haut, KleiderNetz.Beine)
RIGS = [
    ('stadt', 'koerper/m_m1.glb', ('calf_l', 'calf_r'), ['Tripo_mensch_Koerper'], 0.002),
    ('probe', 'probe/passant_probe.glb', ('LeftLowerLeg', 'RightLowerLeg'), ['Nah_cotte', 'Fuss_barfuss', 'Fuss_halb', 'Fuss_holz'], 0.0),
]
WINKEL = 16          # Punkte je Ring
WICKLUNGEN = 4
SPALT = 0.0012        # Innenseite 2 mm über dem Träger (Ziel 1–3 mm)
DICKE = 0.0016       # Leinenlage
LAGE = DICKE + 0.0012  # überlappende Wicklung liegt so weit außen (1,2 mm Luft zur unteren Lage)
VON, BIS = 0.36, 0.68  # Anteil der Segmentlänge (Breite 32 %, je Ende über 15 % frei)
NEIGUNG = 0.010      # Schräge der Wicklung (m, halbe Höhe des Versatzes über den Umfang)


def dreiecke(g, namen, gelenk):
    ib = g.inv_bind()[g.names.index(gelenk)]
    alle, gew = [], []
    j = g.names.index(gelenk)
    for name, skin, p in g.teile():
        if name not in namen:
            continue
        at = p['attributes']
        x = g.arr(at['POSITION']).astype(float)
        f = g.arr(p['indices']).reshape(-1, 3).astype(int)
        lok = (ib @ np.c_[x, np.ones(len(x))].T).T[:, :3]
        jo = g.arr(at['JOINTS_0']); we = g.arr(at['WEIGHTS_0']).astype(float)
        we = we / np.maximum(we.sum(1, keepdims=True), 1e-9)
        alle.append(lok[f]); gew.append(((we * (jo == j)).sum(1))[f])
    return np.concatenate(alle), np.concatenate(gew), np.linalg.inv(ib)


def ring(tri, y):
    """Schnitt der Dreiecke mit der Ebene y=konst., Punkte nahe der Knochenachse."""
    d = tri[:, :, 1] - y
    pts = []
    for a, b in ((0, 1), (1, 2), (2, 0)):
        m = (d[:, a] * d[:, b]) < 0
        t = (d[m, a] / (d[m, a] - d[m, b]))[:, None]
        pts.append(tri[m, a] + (tri[m, b] - tri[m, a]) * t)
    p = np.concatenate(pts)[:, [0, 2]]
    return p[np.hypot(p[:, 0], p[:, 1]) < 0.11]


def kreuz(a, b):
    return a[0] * b[1] - a[1] * b[0]


def huelle(p):
    """Konvexe Hülle (Leinen überspannt Mulden)."""
    p = p[np.lexsort((p[:, 1], p[:, 0]))]
    def halb(q):
        h = []
        for r in q:
            while len(h) >= 2 and kreuz(h[-1] - h[-2], r - h[-2]) <= 0:
                h.pop()
            h.append(r)
        return h
    return np.array(halb(p)[:-1] + halb(p[::-1])[:-1])


def radien(h, mitte):
    """Eckradien eines Vielecks mit WINKEL Ecken, das die Hülle sicher umschließt (Stützfunktion, Ecken außen um 1/cos(pi/N))."""
    q = h - mitte
    def stuetz(a):
        return (q @ np.array([np.cos(a), np.sin(a)])).max()
    halb = np.pi / WINKEL
    return np.array([max(stuetz(a - halb), stuetz(a), stuetz(a + halb)) / np.cos(halb)
                     for a in 2 * np.pi * np.arange(WINKEL) / WINKEL])


def modell(welt, X, Y, Z):
    p = welt @ np.array([X, Y, Z, 1.0])
    return (p[0], -p[2], p[1])  # Sculta Z-oben


def baue(rig, datei, gelenk, traeger, aufschlag, seite):
    g = Glb(FIG / datei)
    tri, gew, welt = dreiecke(g, traeger, gelenk)
    # Segmentlänge: Abstand zum Kindgelenk (Fuß) im Gelenkraum
    kind = {'calf_l': 'foot_l', 'calf_r': 'foot_r', 'LeftLowerLeg': 'LeftFoot', 'RightLowerLeg': 'RightFoot'}[gelenk]
    fuss = (g.inv_bind()[g.names.index(gelenk)] @ np.linalg.inv(g.inv_bind()[g.names.index(kind)]))[:3, 3]
    laenge = fuss[1]
    y0, y1 = VON * laenge, BIS * laenge
    zeilen = 14
    ys = np.linspace(y0 - 0.02 * laenge, y1 + 0.02 * laenge, zeilen + 4)
    mitte_ringe, rad = [], []
    for y in ys:
        p = ring(tri, y)
        h = huelle(p)
        m = h.mean(0)
        mitte_ringe.append(m); rad.append(radien(h, m))
    mitte_ringe, rad = np.array(mitte_ringe), np.array(rad)
    # Bindungsanteil des Unterschenkels in der Zone (1 = starr folgt genau der Haut)
    zone = (tri[:, :, 1] > y0 - 0.25 * laenge) & (tri[:, :, 1] < y1 + 0.25 * laenge) & (np.hypot(tri[:, :, 0], tri[:, :, 2]) < 0.11)
    anteil = gew[zone]
    def traeger_r(y, k):
        return np.interp(y, ys, rad[:, k]) + aufschlag
    def mitte(y):
        return np.array([np.interp(y, ys, mitte_ringe[:, 0]), np.interp(y, ys, mitte_ringe[:, 1])])
    hoehe = (y1 - y0) / (WICKLUNGEN - 0.3 * (WICKLUNGEN - 1))
    teile = []
    spiegel = -1 if seite == 'r' else 1   # Wickelrichtung seitenrichtig
    for w in range(WICKLUNGEN):
        a = y0 + w * 0.7 * hoehe
        reihen_y = np.linspace(0, 1, 5)
        reihen, saum = [], []
        for u in reihen_y:
            reihe = []
            for k in range(WINKEL):
                wi = 2 * np.pi * k / WINKEL
                y = a + u * hoehe + NEIGUNG * np.cos(wi * spiegel + 0.6 * w)
                # untere 30 % liegen auf der vorigen Wicklung (außer der ersten)
                ueber = w > 0 and u < 0.3
                rampe = 0 if w == 0 else float(np.clip((0.42 - u) / 0.12, 0, 1))
                r = traeger_r(y, k) + SPALT + DICKE / 2 + LAGE * rampe
                if u == 0:
                    r -= 0.0005  # Kante leicht eingeschlagen
                c = mitte(y)
                X, Z = c[0] + r * np.cos(wi), c[1] + r * np.sin(wi)
                reihe.append(modell(welt, X, y, Z))
            reihen.append(reihe)
        # Umschlagkante: schmaler Streifen außen an der Unterkante
        for u in (0.0, 0.09):
            reihe = []
            for k in range(WINKEL):
                wi = 2 * np.pi * k / WINKEL
                y = a + u * hoehe + NEIGUNG * np.cos(wi * spiegel + 0.6 * w)
                rampe = 0 if w == 0 else 1
                r = traeger_r(y, k) + SPALT + DICKE + 0.0011 + LAGE * rampe
                c = mitte(y)
                reihe.append(modell(welt, c[0] + r * np.cos(wi), y + 0.0004, c[1] + r * np.sin(wi)))
            saum.append(reihe)
        teile.append((reihen, saum))
    return teile, welt, laenge, anteil, (tri, gew), (ys, rad, mitte_ringe)


def liste(reihen):
    return '[' + ','.join('[' + ','.join('(%.5f,%.5f,%.5f)' % p for p in r) + ']' for r in reihen) + ']'


ergebnis = {}
for rig, datei, gelenke, traeger, aufschlag in RIGS:
    zeilen = ['# Beinverband VS-1, erzeugt von verband_bauen_modellraum.py. Meter, Modellraum des Körpers (Ruhelage), Z oben.']
    for gelenk, seite in zip(gelenke, 'lr'):
        teile, welt, laenge, anteil, _, _ = baue(rig, datei, gelenk, traeger, aufschlag, seite)
        namen_l, namen_k = [], []
        for i, (reihen, saum) in enumerate(teile):
            zeilen.append(f'_w{seite}{i} = sheet({liste(reihen)}, t={DICKE}, closed=true)')
            zeilen.append(f'_k{seite}{i} = sheet({liste(saum)}, t=0.0012, closed=true)')
            namen_l.append(f'_w{seite}{i}'); namen_k.append(f'_k{seite}{i}')
        zeilen.append(f'leinen_{seite} = [' + ','.join(namen_l) + '] | mat("leinen", color=(0.66,0.61,0.52), roughness=0.95) | smooth(60)')
        zeilen.append(f'kante_{seite} = [' + ','.join(namen_k) + '] | mat("kante", color=(0.47,0.42,0.35), roughness=0.95) | smooth(60)')
        ergebnis[f'{rig}_{seite}'] = {'gelenk': gelenk, 'laenge': round(float(laenge), 4),
                                     'unterschenkelanteil_min': round(float(anteil.min()), 4),
                                     'unterschenkelanteil_mittel': round(float(anteil.mean()), 4)}
    sc = AUS / f'verband_{rig}.sculta'
    sc.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
    glb = AUS / f'verband_{rig}.glb'
    r = subprocess.run([SCULTA, 'eval', '--no-strict', '--scene', '-o', str(glb), str(sc)], capture_output=True, text=True, timeout=120)
    print(r.stdout[-1500:], r.stderr[-800:])
(AUS / 'verband_masse.json').write_text(json.dumps(ergebnis, indent=1), encoding='utf8')
print(json.dumps(ergebnis, indent=1))
