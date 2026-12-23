"""Augenklappe (Versehrung VS-1) für das Arbeitsmodell passant_probe (Menschenmann in Innenräumen), links und rechts.
python -I klappe_probe.py <figuren-ordner> <ausgabe-ordner> <sculta.exe>
Schale und Riemen wie in klappe_koepfe.py. Unterschied: Diesem Kopf fehlt die Haut unter Haar und Gugel. Auf der Haut liegt der Riemen auf, dahinter
läuft er 3,5 mm unter Haarkappe und Gugel (die engere zählt); so passt ein Riemen zu cotte, rock und gugel. Die Augen haben keine Wimpern: Ihre
Mitte ist die tiefste Stelle der Augenhöhle."""
import sys, subprocess, json
from pathlib import Path
import numpy as np
hier = Path(__file__).parent
_q = open(hier / 'klappe_koepfe.py', encoding='utf8').read(); exec(_q[:_q.index('masse = {}')])


class Probekopf(Kopf):
    def __init__(s, datei):
        g = Glb(FIG / datei); s.netze = {}
        for name, _, p in g.teile():
            if name not in ('Nah_cotte', 'Nah_rock', 'Nah_gugel'): continue
            x = g.arr(p['attributes']['POSITION']).astype(float); f = g.arr(p['indices']).reshape(-1, 3).astype(int)
            z = np.round(g.arr(p['attributes']['TEXCOORD_0'])[:, 0]).astype(int)[f[:, 0]]; oben = x[f][:, :, 1].min(1) > 1.5
            s.netze[name + '_haut'] = x[f[oben & np.isin(z, (3, 6))]]; s.netze[name + '_decke'] = x[f[oben & np.isin(z, (4, 5))]]
        s.haut = np.concatenate([v for k, v in s.netze.items() if k.endswith('_haut')]); s.auge = {}
        s.nimm(s.haut); alle = np.concatenate(list(s.netze.values())).reshape(-1, 3)
        for se, vz in (('l', 1), ('r', -1)):
            xs, ys = np.arange(.018, .054, .001) * vz, np.arange(1.615, 1.655, .001)
            t = np.array([[s.vorn(x, y) for x in xs] for y in ys])
            # Augenhöhle: Stellen, die deutlich hinter ihrer Umgebung (Median im Umkreis von 12 mm) liegen
            tief = np.array([[t[i, k] - np.nanmedian(t[max(0, i - 12):i + 13, max(0, k - 12):k + 13]) for k in range(len(xs))] for i in range(len(ys))])
            i, k = np.nonzero(tief > .010); s.auge[se] = np.array([(xs[k].min() + xs[k].max()) / 2, (ys[i].min() + ys[i].max()) / 2, .35 - np.nanmin(t[i, k])])
        x = s.haut.reshape(-1, 3); y = s.auge['l'][1]; a = alle[(alle[:, 1] > y - .02) & (alle[:, 1] < y + .05)]; v = x[(x[:, 1] > y - .06) & (x[:, 1] < y + .05)]
        s.achse = np.array([0, (v[:, 2].max() + a[:, 2].min()) / 2 - .003]); aus = np.abs(v[:, 0]).max()
        s.ohr = v[np.abs(v[:, 0]) > aus - .010][:, 1].max()

    def nimm(s, T): s.T = T; s.e1 = T[:, 1] - T[:, 0]; s.e2 = T[:, 2] - T[:, 0]
    def vorn(s, x, y): return Kopf.strahl(s, np.array([x, y, .35]), np.array([0, 0, -1.]))

    def strahl(s, o, d):
        if abs(d[2] + 1) < 1e-9 and abs(o[2] - .35) < 1e-9: return Kopf.strahl(s, o, d)      # Schale: von vorn auf die Haut
        t = Kopf.strahl(s, o, d); t = t if t < .25 else np.nan                                # Riemen: ringsum, nur diesseits der Kopfachse
        decken = []
        for n in ('Nah_cotte', 'Nah_rock', 'Nah_gugel'):
            s.nimm(s.netze[n + '_decke']); q = Kopf.strahl(s, o, d)
            while n == 'Nah_gugel' and (w := Kopf.strahl(s, o + d * (q + 1e-4), d) + q + 1e-4) < .25: q = w   # unter den Zipfel: innerste Lage
            if q < .25: decken.append(q)
        s.nimm(s.haut); decke = max(decken) + .0035 + SPALT_RIEMEN + DICKE if decken else np.nan
        return decke if np.isnan(t) else t


K = Probekopf('probe/passant_probe.glb'); print('Augen', {k: v.round(4).tolist() for k, v in K.auge.items()}, 'Achse', K.achse.round(4), 'Ohr', round(K.ohr, 4))
zeilen = ['# Augenklappe VS-1 für passant_probe, erzeugt von klappe_probe.py. Meter, Modellraum, Z oben.']; form = {}; masse = {}
for se, vz in (('l', 1), ('r', -1)):
    S, frei = schale(K, K.auge[se], vz); Rm = riemen(K, K.auge[se], vz, S); form[se] = (S, Rm); masse[se] = dict(schale_frei_mm=round(frei, 2))
    zeilen += [f'schale_{se} = sheet({liste(S)}, t={DICKE}, closed=true)', f'riemen_{se} = sheet({liste(Rm)}, t={DICKE}, closed=true)']
sc = AUS / 'klappe_probe.sculta'; roh = AUS / 'klappe_probe_roh.glb'; sc.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
q = subprocess.run([SCULTA, 'eval', '--no-strict', '--scene', '-o', str(roh), str(sc)], capture_output=True, text=True, timeout=120)
if q.returncode: sys.exit(q.stdout[-400:] + q.stderr[-400:])
H = Glb(roh); teile = []; RI = (.02, .3, .58, .82, 1.0)
for se in 'lr':
    S, Rm = form[se]; c = S[0].mean(0)
    uvs = lambda i, k, inn, It, Kt: ((.5 + .485 * RI[i] * (.97 if inn else 1) * np.cos(2 * np.pi * k / 16)) / 2, .5 - .485 * RI[i] * np.sin(2 * np.pi * k / 16))
    x, f = netz(H, f'schale_{se}'); A = fertig(f'schale_{se}', x, f, S, uvs, True, lambda p: np.array([c[0], c[1], c[2] - .05]), lambda I, K_, inn: not inn.all() and not (inn.any() and (I < 4).any()))
    def uvr(i, k, inn, It, Kt):
        kk = NR if Kt.max() == NR - 1 and Kt.min() == 0 and k == 0 else k
        return .5 + .5 * (.03 + .94 * abs((kk / 10) % 2 - 1)), .04 + .92 * i if not inn else .01 + .98 * i
    x, f = netz(H, f'riemen_{se}'); B = fertig(f'riemen_{se}', x, f, Rm, uvr, True, lambda p: np.array([0, p[1], K.achse[1]]), lambda I, K_, inn: not inn.all())
    teile += [A, B]; masse[se]['dreiecke'] = len(A[4]) + len(B[4])
    # Kontrolle an den fertigen Riemenpunkten: Lage gegen Haut und gegen Haar bzw. Gugel (positiv = frei)
    haut, decke = [], {n: [] for n in ('cotte', 'rock', 'gugel')}
    for p in B[1]:
        ri = np.array([p[0], 0, p[2] - K.achse[1]]); r = np.linalg.norm(ri); ri /= r; o = np.array([0, p[1], K.achse[1]]) + ri * .3
        K.nimm(K.haut); t = Kopf.strahl(K, o, -ri); h = .3 - t if t < .25 else np.nan; haut.append(r - h)
        for n in decke:
            K.nimm(K.netze[f'Nah_{n}_decke']); t = Kopf.strahl(K, o, -ri)
            while n == 'gugel' and (w := Kopf.strahl(K, o - ri * (t + 1e-4), -ri) + t + 1e-4) < .25: t = w
            decke[n].append((.3 - t if t < .25 else np.nan) - r)
    K.nimm(K.haut); masse[se]['riemen_ueber_haut_mm'] = [round(float(v) * 1000, 2) for v in (np.nanmin(haut), np.nanmedian(haut), np.nanmax(haut))]
    ohne = np.isnan(haut)
    for n, v in decke.items(): v = np.array(v); masse[se][f'unter_{n}_mm_min'] = round(float(np.nanmin(v[ohne])) * 1000, 2); masse[se][f'nichts_darunter_und_darueber_{n}'] = int((ohne & np.isnan(v)).sum())
schreibe(AUS / 'klappe_probe.glb', teile); (AUS / 'klappe_probe_masse.json').write_text(json.dumps(masse, indent=1), encoding='utf8'); print(json.dumps(masse, indent=1))
