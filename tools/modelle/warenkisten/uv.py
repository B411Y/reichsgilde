# uv.py - WAS: UV-Streckung messen (streckung) und Dreiecke ohne UV-Flaeche oder mit starker Streckung laengentreu neu auflegen (richten)
# AUFRUF: nur einlesen: from uv import streckung, richten
# EINGABE: Ecken (n,3,3), UV in Punkten (n,3,2)
# AUSGABE: Flaeche und Streckfaktor je Dreieck bzw. neue UV
# HERKUNFT: Kopie von schmied_s1_splat_2/skripte/uv_3.py
import numpy as np
def streckung(P, U):
    """je Dreieck: Flaeche in m2, Verhaeltnis der Streckungen (999 = keine UV-Flaeche); U in Punkten"""
    e1, e2 = P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]; n = np.cross(e1, e2); a = np.linalg.norm(n, axis=1) / 2; v = np.full(len(P), 999.0)
    for i in range(len(P)):
        M = np.array([U[i, 1] - U[i, 0], U[i, 2] - U[i, 0]]).T
        if a[i] < 1e-10 or abs(np.linalg.det(M)) < .01: continue
        x = e1[i] / np.linalg.norm(e1[i]); y = np.cross(n[i] / (2 * a[i]), x); s = np.linalg.svd(np.array([[e1[i] @ x, e2[i] @ x], [e1[i] @ y, e2[i] @ y]]) @ np.linalg.inv(M), compute_uv=False); v[i] = s[0] / max(s[1], 1e-12)
    return a, v
def richten(P, U, u_achse, v_achse, dichte, kasten, grenze):
    """u_achse/v_achse je Dreieck, dichte Punkte je Meter, kasten (x0, y0, x1, y1) der Karte. Liefert neue U und Anzahl"""
    a, v = streckung(P, U); U = U.copy(); m = np.nonzero((v > grenze) & (a > 1e-10))[0]
    for i in m:
        n = np.cross(P[i, 1] - P[i, 0], P[i, 2] - P[i, 0]); n /= np.linalg.norm(n); e = np.array(u_achse[i], float); e -= n * (e @ n)
        if np.linalg.norm(e) < .25 * np.linalg.norm(u_achse[i]):         # u steht senkrecht auf der Flaeche: aus v ableiten (v = u x n, also u = n x v)
            w = np.array(v_achse[i], float); w -= n * (w @ n); e = np.cross(n, w)
        e /= np.linalg.norm(e); f = np.cross(e, n); c = P[i] - P[i].mean(0); q = np.stack([c @ e, c @ f], 1) * dichte[i] + U[i].mean(0)
        x0, y0, x1, y1 = kasten[i]; lo, hi = q.min(0), q.max(0)
        q += np.maximum([x0 + .5, y0 + .5] - lo, 0); q -= np.maximum(q.max(0) - [x1 - .5, y1 - .5], 0); U[i] = q
    return U, len(m)
