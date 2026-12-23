"""Augenklappe (Versehrung VS-1) für den Stadtkopf m_m1: Schale vor dem Auge und Riemen um den Kopf, Modellraum, links und rechts.
python -I klappe_bauen.py <figuren-ordner> <ausgabe-ordner> <sculta.exe>
Maße per Strahl gegen die Kopfhaut (m_m1_Kopf, Augen, Wimpern). Sculta formt die Teile (Z oben: Sculta (x,y,z) = glTF (x,-z,y)).
"""
import sys, subprocess, json
from pathlib import Path
import numpy as np
exec(open(Path(__file__).parent / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
FIG, AUS, SCULTA = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
AUS.mkdir(parents=True, exist_ok=True)

g = Glb(FIG / 'koerper/m_m1.glb')
tris = []
for name, skin, p in g.teile():
    if name.endswith(('_Kopf', '_Auge_L', '_Auge_R', '_Wimpern')):
        x = g.arr(p['attributes']['POSITION']).astype(float)
        tris.append(x[g.arr(p['indices']).reshape(-1, 3).astype(int)])
T = np.concatenate(tris)
augen = {}
for name, skin, p in g.teile():
    if name.endswith(('_Auge_L', '_Auge_R')):
        x = g.arr(p['attributes']['POSITION']).astype(float)
        augen.setdefault(name[-1], []).append(x)
augen = {k: np.concatenate(v) for k, v in augen.items()}


def strahl(o, d):
    """Erste Schnittweite des Strahls o + t d mit der Haut (t > 0), sonst nan."""
    e1 = T[:, 1] - T[:, 0]; e2 = T[:, 2] - T[:, 0]
    h = np.cross(d, e2); a = (e1 * h).sum(1)
    ok = np.abs(a) > 1e-12
    f = np.where(ok, 1 / np.where(ok, a, 1), 0)
    s = o - T[:, 0]; u = f * (s * h).sum(1)
    q = np.cross(s, e1); v = f * (q @ d); t = f * (e2 * q).sum(1)
    m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0)
    return t[m].min() if m.any() else np.nan


SPALT_SCHALE = 0.0025   # Innenseite der Schale vor Lid und Wimpern
SPALT_RIEMEN = 0.0015   # Riemen über der Haut
DICKE_SCHALE = 0.0018
DICKE_RIEMEN = 0.0012
BREITE = 0.0085         # Riemenbreite


def schale(mitte):
    """Ovale Lederschale (46 x 34 mm), Innenfläche folgt dem Höchsten der Haut darunter plus Spalt, leicht gewölbt."""
    reihen = []
    nu, nv = 9, 12
    tiefe = np.full((nu, nv), np.nan); pts = np.zeros((nu, nv, 2))
    for i in range(nu):
        for k in range(nv):
            a = 2 * np.pi * k / nv
            r = max(i / (nu - 1), 0.02)
            x = mitte[0] + np.sign(mitte[0]) * 0.003 + 0.021 * r * np.cos(a); y = mitte[1] + 0.017 * r * np.sin(a)
            pts[i, k] = (x, y)
            # Hautfläche: größtes z in einer kleinen Umgebung (5 mm), von vorn gemessen
            zs = []
            for dx, dy in ((0, 0), (0.004, 0), (-0.004, 0), (0, 0.004), (0, -0.004)):
                t = strahl(np.array([x + dx, y + dy, 0.30]), np.array([0, 0, -1.0]))
                if not np.isnan(t):
                    zs.append(0.30 - t)
            tiefe[i, k] = max(zs) if zs else np.nan
    boden = np.where(np.isnan(tiefe), np.nanmin(tiefe), tiefe) + SPALT_SCHALE + DICKE_SCHALE / 2
    z = boden.copy()
    # Straffes Leder: Glätten (Nachbarn je Ring und zwischen den Ringen), nie unter die Haut plus Spalt
    for _ in range(60):
        n = z.copy()
        n[1:-1] = (z[:-2] + z[2:] + np.roll(z, 1, 1)[1:-1] + np.roll(z, -1, 1)[1:-1]) / 4
        n[0] = z[1].mean()
        z = np.maximum(n, boden)
        z[-1] = boden[-1]
    z_mitte = z[0].mean()
    for i in range(nu):
        reihen.append([(pts[i, k, 0], pts[i, k, 1], z[i, k]) for k in range(nv)])
    return reihen, z_mitte


def riemen(mitte, seite, schale_z):
    """Geschlossener Riemen: vorn auf der Schale, zu beiden Seiten über die Ohren ansteigend, hinten um den Kopf."""
    achse = np.array([0.0, 0.0, -0.005])
    phi_auge = np.arctan2(mitte[0] - achse[0], mitte[2] - achse[2])
    n = 40
    oben, unten = [], []
    for k in range(n):
        phi = phi_auge + 2 * np.pi * k / n
        d = (phi - phi_auge + np.pi) % (2 * np.pi) - np.pi
        hub = 0.050 * min(1.0, abs(d) / (0.35 * np.pi)) ** 1.15  # steil über die Stirn, über beiden Ohren
        y = mitte[1] + hub
        rich = np.array([np.sin(phi), 0, np.cos(phi)])
        rr = []
        for dy in (-BREITE / 2, 0, BREITE / 2):
            o = np.array([achse[0], y + dy, achse[2]]) + rich * 0.25
            t = strahl(o, -rich)
            rr.append(0.25 - t if not np.isnan(t) else 0)
        r = max(rr) + SPALT_RIEMEN + DICKE_RIEMEN / 2
        if abs(d) < 0.30:  # vor dem Auge: über die Schale
            r = max(r, np.hypot(mitte[0] - achse[0], schale_z - achse[2]) + DICKE_SCHALE / 2 + 0.0012)
        p = np.array([achse[0], y, achse[2]]) + rich * r
        oben.append(p + [0, BREITE / 2, 0]); unten.append(p - [0, BREITE / 2, 0])
    return [unten, oben]


def sc(p):
    return (p[0], -p[2], p[1])


def liste(reihen):
    return '[' + ','.join('[' + ','.join('(%.5f,%.5f,%.5f)' % sc(p) for p in r) + ']' for r in reihen) + ']'


zeilen = ['# Augenklappe VS-1, erzeugt von klappe_bauen.py. Meter, Modellraum von m_m1 (Ruhelage), Z oben.']
masse = {}
for s, auge in (('l', 'L'), ('r', 'R')):
    a = augen[auge]
    mitte = (a.min(0) + a.max(0)) / 2
    sch, z = schale(mitte)
    rie = riemen(mitte, s, z)
    zeilen.append(f'schale_{s} = sheet({liste(sch)}, t={DICKE_SCHALE}, closed=true) | mat("leder", color=(0.20,0.13,0.08), roughness=0.85) | smooth(50)')
    zeilen.append(f'riemen_{s} = sheet({liste(rie)}, t={DICKE_RIEMEN}, closed=true) | mat("riemen", color=(0.16,0.10,0.06), roughness=0.85) | smooth(50)')
    masse[s] = {'augenmitte': [round(float(v), 4) for v in mitte], 'schale_vorderkante_z': round(float(z), 4),
                'abstand_lid_mm': round(float((min(p[2] for r_ in sch for p in r_) - DICKE_SCHALE / 2 - a[:, 2].max()) * 1000), 2), 'schale_mitte_z': round(float(z), 4)}
sc_datei = AUS / 'klappe_stadt.sculta'
sc_datei.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
r = subprocess.run([SCULTA, 'eval', '--no-strict', '--scene', '-o', str(AUS / 'klappe_stadt.glb'), str(sc_datei)], capture_output=True, text=True, timeout=120)
print(r.stdout[-1500:], r.stderr[-500:])
(AUS / 'klappe_masse.json').write_text(json.dumps(masse, indent=1), encoding='utf8')
print(json.dumps(masse, indent=1))
