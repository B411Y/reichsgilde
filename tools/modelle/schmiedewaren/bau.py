"""Marktwaren: Farbbild aus dem Vorlagebild, Zuordnung, Verschattung und GLB-Ausgabe (Blender -b).

Aufruf: blender.sh -b --factory-startup --python-exit-code 1 -P bau.py -- [--satz=holz] <formordner> <vorlagenordner> <zielordner> [ware ...]
Vorher: python3 form.py <sculta> <formordner>. Ohne --satz entstehen die Schmiedewaren, mit --satz=holz die Holzwaren (../holzwaren/holzform.py, holzstreifen.py).
"""
import bmesh, bpy, math, os, sys, tempfile
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

ARGE = sys.argv[sys.argv.index('--')+1:]; SATZ = next((q.split('=', 1)[1] for q in ARGE if q.startswith('--satz=')), '')
if SATZ:
    import importlib
    sys.path.insert(0, os.path.join(sys.path[0], '..', SATZ+'waren')); form = importlib.import_module(SATZ+'form'); q = importlib.import_module(SATZ+'streifen'); STREIFEN, VORLAGE = q.STREIFEN, q.VORLAGE
else:
    import form
    from streifen import STREIFEN, VORLAGE

FORM, BILDER, ZIEL, *NUR = [q for q in ARGE if not q.startswith('--')]
FORMEN = form.fertig(FORM, form.szenen())      # vor dem ersten Import alles prüfen
if set(NUR)-set(FORMEN): raise SystemExit('Unbekannte Ware: '+', '.join(sorted(set(NUR)-set(FORMEN))))
os.makedirs(ZIEL, exist_ok=True); AUSGABE, DATEIEN = tempfile.mkdtemp(prefix='ausgabe_', dir=ZIEL), []      # Vorhandenes bleibt unberührt


# ------------------------------------------------ Farbbild
def lade(p):
    b = bpy.data.images.load(p); w, h = b.size
    a = np.empty(w*h*4, np.float32); b.pixels.foreach_get(a); bpy.data.images.remove(b)
    return a.reshape(h, w, 4)[::-1, :, :3].copy()


def linie(p, n):
    p = np.array(p, float); s = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]
    q = np.linspace(0, s[-1], n)
    return np.c_[np.interp(q, s, p[:, 0]), np.interp(q, s, p[:, 1])]


def probe(b, x, y):
    x = np.clip(x, 0, b.shape[1]-1.001); y = np.clip(y, 0, b.shape[0]-1.001)
    i, j = x.astype(int), y.astype(int); fx, fy = (x-i)[..., None], (y-j)[..., None]
    return (b[j, i]*(1-fx)+b[j, i+1]*fx)*(1-fy)+(b[j+1, i]*(1-fx)+b[j+1, i+1]*fx)*fy


def fuelle(a, weg):
    """Ausgesparte Stellen vom nächsten Nachbarn her füllen."""
    a = a.copy(); weg = weg.copy()
    while weg.any():
        s = np.zeros_like(a); n = np.zeros(weg.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            w = np.roll(~weg, (dy, dx), (0, 1)); s += np.roll(a, (dy, dx), (0, 1))*w[..., None]; n += w
        neu = weg & (n > 0)
        if not neu.any(): break
        a[neu] = s[neu]/n[neu][:, None]; weg &= ~neu
    return a


def streifen(b, d):
    art, w, h, *p, z = d
    v = (np.arange(h)+.5)/h
    if art == 'mitte':
        m = linie(p[0], w); t = np.gradient(m, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]
        n = np.c_[-t[:, 1], t[:, 0]]; o, u = m-n*p[1], m+n*p[1]
    else: o, u = linie(p[0], w), linie(p[1], w)
    r = z.get('rand', 0); v = r+(1-2*r)*v
    a = probe(b, o[None, :, 0]*(1-v[:, None])+u[None, :, 0]*v[:, None], o[None, :, 1]*(1-v[:, None])+u[None, :, 1]*v[:, None])
    for u0, u1, v0, v1, weit in z.get('ersatz', ()):      # Gemaltes, das als echte Form darüber liegt, mit dem Holz daneben zudecken
        y0, y1, x0, x1, k = round(v0*h), round(v1*h), round(u0*w), round(u1*w), round(weit*w); f = np.clip(np.minimum(np.arange(x1-x0)+1, x1-x0-np.arange(x1-x0))/8, 0, 1)[None, :, None]
        a[y0:y1, x0:x1] = a[y0:y1, x0:x1]*(1-f)+a[y0:y1, x0+k:x1+k].copy()*f
    if z.get('rund'):      # Ecken außerhalb des Kreises tragen Hintergrund
        y, x = np.mgrid[0:h, 0:w]; a = fuelle(a, np.hypot((x+.5)/w-.5, (y+.5)/h-.5) > .485)
    if z.get('gold'):
        g = (a[..., 1] > .62*a[..., 0]) & (a[..., 0] > .30) & (a[..., 0]-a[..., 2] > .13); g[:, int(w*z['gold']):] = False
        for _ in range(3): g = g | np.roll(g, 1, 0) | np.roll(g, -1, 0) | np.roll(g, 1, 1) | np.roll(g, -1, 1)
        a = fuelle(a, g)
    if z.get('gleich'):
        q = a.mean((1, 2)); k = np.ones(9)/9; q = np.convolve(np.pad(q, 4, 'edge'), k, 'valid')
        a = a*((q.mean()/q)**z['gleich'])[:, None, None]
    if z.get('sym'):       # einseitiges Licht quer zum Draht: Zeilenverlauf spiegelgleich, Fugen am Rand bleiben dunkel
        q = a.mean((1, 2)); a = a*((q+q[::-1])/2/q)[:, None, None]
        q = a.mean((0, 2)); k = max(3, w//12)*2+1; q = np.convolve(np.pad(q, k//2, 'edge'), np.ones(k)/k, 'valid'); a = a*((q.mean()/q)**.8)[None, :, None]
    if z.get('glanz'):     # gemalte Glanzlichter: Helligkeit über dem Mittel stauchen, ausgebleichte Farbe zurückholen
        L = a.mean(2); mi = np.median(L); f = L/mi; neu = np.where(f > 1, 1+(f-1)*(1-z['glanz']), f)
        hl = a[(L > np.quantile(L, .6)) & (L < np.quantile(L, .92))]; ton = hl.mean(0)/hl.mean(); s = (np.clip((f-1)/.4, 0, 1)*z['glanz'])[..., None]
        s = np.maximum(s, z.get('ton', 0)); a = (a/L[..., None]*(1-s)+ton*s)*(neu*mi)[..., None]
    if z.get('maserung'):  # Zeichnung kräftiger: Abstand zur Helligkeit der Umgebung strecken, gemalte Lichtflecke bleiben gleich
        L = q = np.maximum(a.mean(2), 1e-4)
        for o in (0, 1):
            k = max(3, L.shape[o]//10)//2*2+1; q = np.apply_along_axis(lambda r: np.convolve(np.pad(r, k//2, 'reflect' if k//2 < len(r) else 'edge'), np.ones(k)/k, 'valid'), o, q)
        a = a*((L/q)**z['maserung'])[..., None]
    a = a+(a.mean(2, keepdims=True)-a)*z.get('grau', 0)
    if z.get('spiegel'): a = np.vstack([a, a[::-1]])
    a = np.clip(a*z.get('hell', 1), 0, 1); return 1-(1-a)**np.array(z['heben']) if 'heben' in z else a      # heben: Dunkles anheben, ohne dass Helles ausreißt


def farbbild(ware):
    b = lade(os.path.join(BILDER, VORLAGE.get(ware, ware)+'.png'))
    R = 4; W = 1024; teile = {}
    for n, d in sorted(STREIFEN[ware].items(), key=lambda q: -q[1][2]):
        q = d[-1].get('bild'); teile[n] = np.pad(streifen(b if not q else lade(os.path.join(BILDER, VORLAGE.get(q, q)+'.png')), d), ((R, R), (R, R), (0, 0)), 'edge')
    def packen(luecken):      # Reihen von oben nach unten; mit luecken kommt ein Streifen in die erste Reihe, in die er noch passt
        reihen = []; lage = {}
        for n, a in teile.items():
            h, w = a.shape[:2]; r = next((r for r in (reihen if luecken else reihen[-1:]) if r[0]+w <= W and h <= r[2]), None)
            if not r: r = [0, sum(q[2] for q in reihen), h]; reihen.append(r)
            lage[n] = (r[0]+R, r[1]+R, w-2*R, h-2*R); r[0] += w
        return 2**math.ceil(math.log2(sum(r[2] for r in reihen))), lage
    H, lage = min(packen(False), packen(True), key=lambda q: q[0])
    if max(l[0]+l[2]+R for l in lage.values()) <= 512: W = 512
    F = np.full((H, W, 3), .25, np.float32); M = np.zeros((H//8, W//8, 3), np.float32); M[..., 1] = .6
    for n, (px, py, w, h) in lage.items():
        F[py-R:py+h+R, px-R:px+w+R] = teile[n]
        z = STREIFEN[ware][n][-1]; M[(py-R)//8:-(-(py+h+R)//8), (px-R)//8:-(-(px+w+R)//8)] = (0, z['rau'], z['metall'])
    def bild(name, a, farbe):
        i = bpy.data.images.new(name, a.shape[1], a.shape[0]); i.colorspace_settings.name = 'sRGB' if farbe else 'Non-Color'
        i.pixels.foreach_set(np.dstack([a, np.ones(a.shape[:2])])[::-1].astype(np.float32).ravel()); i.pack(); return i
    print('FARBBILD', ware, W, H, 'belegt %.0f %%' % (100*sum(l[2]*l[3] for l in lage.values())/W/H))
    return bild(ware, F, True), bild(ware+'_orm', M, False), {n: (l[0]/W, l[1]/H, l[2]/W, l[3]/H, l[2]/l[3]) for n, l in lage.items()}


# ------------------------------------------------ Zuordnung
def tri(x): x = np.abs(x) % 2; return np.where(x > 1, 2-x, x)


def an_achse(P, pfad):
    pf = np.array(pfad, float); a, b = pf[:-1], pf[1:]; d = b-a; L = np.linalg.norm(d, axis=1); s0 = np.r_[0, np.cumsum(L)]
    t = np.clip(np.einsum('nkj,kj->nk', P[:, None]-a[None], d)/L**2, 0, 1)
    c = a[None]+t[..., None]*d[None]; k = np.linalg.norm(P[:, None]-c, axis=2).argmin(1); i = np.arange(len(P))
    T = d[k]/L[k][:, None]; r = P-c[i, k]; r -= (r*T).sum(1)[:, None]*T
    return s0[k]+t[i, k]*L[k], s0[-1], T, r


def um(T, r, vorn):
    f = np.broadcast_to(np.array(vorn if vorn else (0, 0, 1)), T.shape).astype(float)
    f -= (f*T).sum(1)[:, None]*T; q = np.linalg.norm(f, axis=1); f[q < 1e-3] = (1, 0, 0); f /= np.linalg.norm(f, axis=1)[:, None]
    w = np.arctan2((r*np.cross(T, f)).sum(1), (r*f).sum(1))/math.pi
    return np.where(w > .5, 1.5-w, np.where(w < -.5, -.5-w, w+.5))


def zuordnen(P, N, C, a):
    """P Eckpunkte, N Flächennormale, C Flächenmitte (je Ecke, cm). Liefert (Streifenname, u, v) je Ecke."""
    art = a[0]; n = len(P); name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); x, y, z = P.T
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    alle = np.ones(n, bool)
    def kasten(m, s, l):
        k = np.abs(N).argmax(1); q = np.select([k == 0, k == 1], [y, x], x); w = np.select([k == 0, k == 1], [z, z], y)
        asp = LAGE[s][4]; setze(m, s, tri(q/l+.13), tri(w/l*asp+.21))
    if art == 'kasten': kasten(alle, a[1], a[2])
    elif art == 'stange':
        s = {'parier': 'gold', 'parier|': 'gold_g', 'griff': 'griff', 'griff|': 'griff'}.get(a[1], a[1])
        q, L, T, r = an_achse(P, a[2]); vv = um(T, r, a[3])
        if a[1] == 'griff|': vv = np.where(N[:, 1] > 0, 1-vv, vv)      # Wicklung läuft hinten gegenläufig weiter
        if a[1] == 'parier|': uu = np.abs(q/L*2-1)
        elif a[1] in ('kette_fern',): uu = tri(q/L*(len(a[2])-1))
        elif a[3] is None or L < 7 and a[1] == 'parier': uu = tri(q/3.5)
        else: uu = q/L
        setze(alle, s, uu, vv)
        if len(a) > 4:
            m = np.abs(N[:, 2]) > .9; setze(m, a[4], (x/3.6+.5), (y/3.6+.5))
    elif art == 'leiste':      # Vierkant in X: jede Seite trägt das Bild gerade und im wahren Maßstab
        setze(alle, a[1], x/a[2]+.5, np.where(np.abs(N[:, 1]) > .7, z-a[4], np.where(N[:, 1] > 0, -y, y))/a[3]+.5); m = np.abs(N[:, 0]) > .7; setze(m, a[1], .9+y/a[2], (z-a[4])/a[3]+.5)
    elif art == 'flach':
        s = {'parier': 'gold'}.get(a[1], a[1]); (a0, a1), (b0, b1) = a[3], a[4]
        if a[2] == 'y': setze(alle, s, (z-b0)/(b1-b0), (x-a0)/(a1-a0)); m = np.abs(N[:, 1]) < .3
        else: setze(alle, s, (x-a0)/(a1-a0), 1-(y-b0)/(b1-b0)); m = np.abs(N[:, 2]) < .3
        if a[5]: kasten(m, {'parier': 'gold'}.get(a[5], a[5]), 4)
    elif art == 'klinge' and len(a) > 1:
        f = (z-a[1])/(a[2]-a[1]); setze(alle, 'klinge', f, .5+x/np.interp(f, a[3], a[4])/2)
    elif art == 'klinge':
        w = np.interp((z-8.4)/81, [0, .1, .35, .6, .725, .86, .95, 1], [2.5, 2.4, 2.18, 1.72, 1.4, .98, .52, .04])
        setze(alle, 'klinge', (z-8.4)/81, .5+x/w/2)
    elif art == 'hammerkopf':
        k = np.abs(N).argmax(1); quer = np.where(k == 2, y, z-a[1])/3.4+.5
        li = C[:, 0] < .9
        setze(li, 'oben', (x+5.2)/6.3, quer); setze(~li, 'finne', (x-.9)/5.6, quer)
        setze((N[:, 0] < -.6) & (C[:, 0] < -4.8), 'bahn', y/3+.5, .5-(z-a[1])/3)
    elif art == 'zange':
        q, L, T, r = an_achse(P, a[2]); vv = um(T, r, (0, -1, 0)); h = z-a[3]; hc = C[:, 2]-a[3]
        setze(hc < .3, 'stange', (.3-h)/31.5, vv); setze(hc >= .3, 'bogen', (9-h)/9, vv)
        setze((hc > 5.1) & (N[:, 0]*a[1] < -.8), 'backen', (9-h)/3.8, y/1.44+.5)
    elif art == 'griffholz':
        q, L, T, r = an_achse(P, [(-13.2, 0, 0), (13.2, 0, 0)]); vv = um(T, r, (0, -1, .6)); setze(alle, 'griff', (13-np.abs(x))/11.4, vv); setze(np.abs(C[:, 0]) < 1.7, 'griff', .5+x*.07, vv)
    elif art == 'vierkant':
        k = np.abs(N[:, 1]) > np.abs(N[:, 0]); setze(k, 'vierkant', (.2-z)/11, x/1.24+.5); setze(~k, 'vierkant_s', (.2-z)/11, y/1.24+.5)
    elif art == 'loeffel':
        q, L, T, r = an_achse(P, [(0, 0, -26.9), (0, 0, a[1])]); setze(alle, 'rund', .3+.7*q/L, um(T, r, (0, -1, 0)))
        w = np.interp(z, [a[1], a[1]+.45, a[1]+1.2, a[1]+2.4, -31, -29, -28.3, -27.7, -26.9], [.08, .5, .86, 1.05, 1.1, 1.1, .98, .74, .46])
        setze((N[:, 1] < -.02) & (C[:, 1] < .85) & (N[:, 1]*C[:, 1]+N[:, 0]*C[:, 0] < .12), 'loeffel', (-27.2-z)/8.5, .5+x/w/2)
    elif art == 'ring':
        cx, cy, cz = a[2]; w = np.arctan2(x-cx, z-cz)/math.pi; w = np.where(w > .5, 1-w, np.where(w < -.5, -1-w, w))
        setze(alle, a[1], w+.5, .5-(y-cy)/(2.1*a[3]))
    elif art == 'rolle':
        cx, _, cz = a[1]; w = np.arctan2(x-cx, z-cz)/math.pi
        setze(alle, 'pergament', y/7.4+.5, tri(w*2+.1)); setze((np.abs(N[:, 1]) > .3) | (np.abs(C[:, 1]) > 3.3) & (np.hypot(C[:, 0]-cx, C[:, 2]-cz) < .8), 'spirale', (x-cx)/1.75+.5, .5-(z-cz)/1.75)
    elif art in ('kaestchen', 'kaestchen_deckel'):
        e = .02; deckel = art != 'kaestchen'; zz = -1 if deckel else 1
        k = np.abs(N).argmax(1); lang = np.where(k == 0, y, x); hoch = np.where(k == 2, y, z)
        setze(alle, 'front', lang/12.2+.5, tri((hoch-(1.6 if deckel else 0))/(3.4 if deckel else 3.35)))
        oben = N[:, 2]*zz > .5
        innen = (np.abs(C[:, 0]) < a[1]+e) & (np.abs(C[:, 1]) < a[2]+e)
        seit = np.abs(C[:, 0]) > a[1]+e
        setze(oben & ~innen, 'rahmen', np.where(seit, y, x)/12.2+.5, np.where(seit, (np.abs(x)-a[1]), (np.abs(y)-a[2]))/.56)
        setze(innen & ~(N[:, 2]*zz < -.5), 'filz', lang/11+.5, np.where(k == 2, y/8.1+.5, (z-(1.6 if deckel else .4))/6.4))
    else:
        q = form.zuordnen(P, N, C, a, LAGE, np) if hasattr(form, 'zuordnen') else None
        if q is None: raise ValueError(art)
        name, u, v = q
    assert all(q is not None for q in name), a[0]
    return name, u, v


# ------------------------------------------------ Netze
def netz(o, angabe):
    m = o.data.copy(); m.transform(o.matrix_world); m.transform(Matrix.Scale(100, 4))
    import bmesh
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=1e-5); b.to_mesh(m); b.free()
    for q in list(m.uv_layers): m.uv_layers.remove(q)
    for q in ('custom_normal', 'sharp_edge', 'sharp_face'):
        if q in m.attributes: m.attributes.remove(m.attributes[q])
    nl = len(m.loops); vi = np.empty(nl, int); m.loops.foreach_get('vertex_index', vi)
    co = np.empty(len(m.vertices)*3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    N = np.empty((nl, 3)); C = np.empty((nl, 3))
    for p in m.polygons: N[p.loop_start:p.loop_start+p.loop_total] = p.normal; C[p.loop_start:p.loop_start+p.loop_total] = p.center
    p = co[vi]
    while angabe[0] == 'lage': p, N, C, angabe = form.zurueck(p, N, C, angabe, np)      # Teil wurde als Ganzes verschoben: im ursprünglichen Ort zuordnen
    n, u, v = zuordnen(p, N, C, angabe)
    u = np.clip(u, .004, .996); v = np.clip(v, .01, .99); l = np.array([LAGE[q][:4] for q in n])
    uv = m.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', np.c_[l[:, 0]+u*l[:, 2], 1-(l[:, 1]+v*l[:, 3])].ravel())
    m.polygons.foreach_set('use_smooth', np.ones(len(m.polygons), bool))
    weich = 'ring_seil' in angabe[1:2] or angabe[0] == 'stange' and (angabe[3] is None or angabe[1] == 'kette_fern')
    if not weich: m.set_sharp_from_angle(angle=math.radians(62 if set(angabe[:2]) & set(getattr(form, 'WEICH', ())) else 38))
    return m


def zusammen(name, netze, stoff):
    obs = []
    for m in netze:
        m.materials.clear(); m.materials.append(stoff); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); obs.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = obs[0]; o.name = o.data.name = name
    return o


def verschatten(o, weite, partner=(), stufe=(.38, .70)):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.device = 'CPU'; s.render.threads_mode = 'FIXED'; s.render.threads = 4
    s.world = s.world or bpy.data.worlds.new('w'); s.world.light_settings.distance = weite
    f = o.data.color_attributes.new('Schatten', 'BYTE_COLOR', 'CORNER'); o.data.color_attributes.active_color = f
    versteckt = [q for q in bpy.context.scene.objects if q is not o and q not in partner]
    for q in versteckt: q.hide_render = True
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    for q in versteckt: q.hide_render = False
    a = np.empty(len(f.data)*4, np.float32); f.data.foreach_get('color', a); a = a.reshape(-1, 4)
    a[:, :3] = np.clip(stufe[0]+stufe[1]*a[:, :1], 0, 1)*np.array([[1, .985, .965]]); a[:, 3] = 1      # weich, Schatten leicht warm
    f.data.foreach_set('color', a.ravel())


def innen_weg(o, rand=2e-4):
    """Flächen weglassen, die ganz in einem anderen geschlossenen Teil liegen (rand in m); Außenflächen und Normalen bleiben."""
    m = o.data; V = [v.co.copy() for v in m.vertices]; P = [tuple(p.vertices) for p in m.polygons]; vater = list(range(len(V))); ort = {}
    def wurzel(i):
        while vater[i] != i: vater[i] = vater[vater[i]]; i = vater[i]
        return i
    for i, v in enumerate(V): vater[wurzel(i)] = wurzel(ort.setdefault(tuple(round(c*1e6) for c in v), i))
    for p in P:
        for i in p[1:]: vater[wurzel(i)] = wurzel(p[0])
    teile = {}
    for k, p in enumerate(P): teile.setdefault(wurzel(p[0]), []).append(k)
    baum = {t: BVHTree.FromPolygons(V, [P[k] for k in K]) for t, K in teile.items()}
    def drin(b, p):
        if b.find_nearest(p)[3] < rand: return False
        for r in (Vector((.31, .17, .93)), Vector((-.52, .77, -.36))):
            n, q = 0, p
            while n < 200:
                h = b.ray_cast(q, r.normalized())[0]
                if h is None: break
                n += 1; q = h+r.normalized()*1e-6
            if n % 2 == 0: return False
        return True
    weg = set()
    for t, K in teile.items():
        for k in K:
            E = [V[i] for i in P[k]]; M = sum(E, Vector())/len(E); S = [M]+E+[(a+b)/2 for a, b in zip(E, E[1:]+E[:1])]
            if any(all(drin(b, s) for s in S) for u, b in baum.items() if u != t): weg.add(k)
    if not weg: return
    m.calc_loop_triangles(); alt = [tuple(n.vector) for n in m.corner_normals]; N = [alt[l] for p in m.polygons if p.index not in weg for l in p.loop_indices]
    b = bmesh.new(); b.from_mesh(m); b.faces.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.faces[k] for k in weg], context='FACES'); b.to_mesh(m); b.free()
    m.normals_split_custom_set(N); print('INNEN', o.name, len(weg), 'Flächen weggelassen')


def stoff(name, farbe, orm):
    m = bpy.data.materials.new(name); m.use_nodes = True; k, l = m.node_tree.nodes, m.node_tree.links; b = k['Principled BSDF']
    t = k.new('ShaderNodeTexImage'); t.image = farbe; l.new(t.outputs['Color'], b.inputs['Base Color'])
    q = k.new('ShaderNodeTexImage'); q.image = orm; s = k.new('ShaderNodeSeparateColor'); l.new(q.outputs['Color'], s.inputs['Color'])
    l.new(s.outputs['Green'], b.inputs['Roughness']); l.new(s.outputs['Blue'], b.inputs['Metallic'])
    return m


for ware, knoten in form.alle().items():
    if NUR and ware not in NUR: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    farbe, orm, LAGE = farbbild(ware)
    st = stoff(getattr(form, 'STOFF', 'Schmiedeware_')+ware, farbe, orm)
    bpy.ops.import_scene.gltf(filepath=FORMEN[ware])
    roh = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
    fertig = []
    for ki, (name, teile, dreh) in enumerate(knoten):
        netze = []
        for ti, t in enumerate(teile):
            m = netz(roh[f'k{ki}_t{ti}'], t[1])
            if len(t) > 2:
                for (p, rz, rx) in t[2]:
                    q = m.copy(); q.transform(Matrix.Translation(p) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(rx), 4, 'X')); netze.append(q)
            else: netze.append(m)
        o = zusammen(name, netze, st)
        if 'Haengend' in name:
            oben = max(v.co.y for v in o.data.vertices); mz = .3
            o.data.transform(Matrix.Rotation(math.pi/2, 4, 'X') @ Matrix.Translation((0, -oben, -mz)))
        elif 'Liegend' in name: o.data.transform(Matrix.Translation((0, 0, -min(v.co.z for v in o.data.vertices))))
        if dreh: o.data.transform(Matrix.Translation(-Vector(dreh))); o.location = Vector(dreh)*.01; o.rotation_euler = (math.radians(-96), 0, 0)
        o.data.transform(Matrix.Scale(.01, 4))
        fertig.append(o)
    for o in roh.values(): bpy.data.objects.remove(o)
    bpy.context.view_layer.update()
    for o in fertig:
        if o.name.endswith('_Fern'):
            if ware in getattr(form, 'SCHATTEN_FERN', {}): verschatten(o, form.WEITE[ware], [q for q in fertig if q.name in getattr(form, 'PARTNER', {}).get(o.name, ())], form.SCHATTEN_FERN[ware])
            continue
        partner = [q for q in fertig if ware == 'silberringe' and not q.name.endswith('_Fern') or q.name in getattr(form, 'PARTNER', {}).get(o.name, ())]      # PARTNER: Teile, die am selben Ort stehen und mit verschatten
        verschatten(o, getattr(form, 'WEITE', {}).get(ware, .012 if 'kette' in ware else .03), partner, getattr(form, 'SCHATTEN', {}).get(ware, (.38, .70)))
    for o in fertig:
        if ware in getattr(form, 'VERDECKT', ()): innen_weg(o, getattr(form, 'RAND_INNEN', {}).get(ware, 2e-4))
    bpy.ops.object.select_all(action='DESELECT')
    for o in fertig:
        o.select_set(True); o.data.calc_loop_triangles()
        d = o.dimensions*100; print('NETZ', ware, o.name, len(o.data.loop_triangles), 'Dreiecke, cm %.1f x %.1f x %.1f' % tuple(d))
    ziel = os.path.join(AUSGABE, ware+'.glb')
    e = bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', use_selection=True, export_yup=True, export_apply=True, export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_animations=False, export_image_format='AUTO')
    DATEIEN.append(form.exportiert(e, ziel))

for d in DATEIEN: print('DATEI', d, os.path.getsize(d)//1024, 'KB')
print('AUSGABEORDNER', AUSGABE)
