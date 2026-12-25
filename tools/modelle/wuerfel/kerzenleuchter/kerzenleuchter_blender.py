"""Kerzenleuchter: aus der Sculta-Form das fertige Spielmodell bauen.

    sculta eval --unit m --scene kerzenleuchter.sculta --out form.glb
    blender -b --factory-startup -t 4 -P kerzenleuchter_blender.py -- form.glb kerzenleuchter.glb texturen ""

Blender macht nur, was Sculta nicht kann: Ecken verschweissen und Nadeldreiecke der Vereinigungen entfernen (Form
unveraendert), Kanten scharf/weich und flaechengewichtete Normalen, UV, Verschattung backen, Farbe/Rauheit/Normale
aus eigener Rechnung (kein Foto, kein Bildgenerator), ein Werkstoff, Anker_Kerze, Export. Nichts wird ueberschrieben."""
import bpy, bmesh, sys, math, os, time, numpy as np
ein, aus, texdir, suf = sys.argv[sys.argv.index("--")+1:]
assert not os.path.exists(aus)
texdir = os.path.abspath(texdir)    # Blender legt Bilder mit relativem Pfad sonst im Wurzelverzeichnis ab
os.makedirs(texdir, exist_ok=True)
t0 = time.time()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.import_scene.gltf(filepath=ein, merge_vertices=True)
teile = [o for o in bpy.context.scene.objects if o.type == "MESH"]; assert len(teile) == 1
h = teile[0]
mw = h.matrix_world.copy(); h.parent = None; h.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o != h: bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = h; h.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = h.data
REGION = [m.name.split(".")[0] for m in me.materials]
assert set(REGION) == {"messing", "talg", "wachs", "docht"}, REGION
# ------------------------------------------------------------ Netz saeubern
bm = bmesh.new(); bm.from_mesh(me)
bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
# Nadeldreiecke: Kanten unter 0,3 mm aus den Vereinigungen zusammenziehen (unsichtbar, stoeren aber Tangenten)
bmesh.ops.collapse(bm, edges=[e for e in bm.edges if e.calc_length() < 0.0003], uvs=False)
bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges[:])
bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(0.6), verts=bm.verts[:], edges=bm.edges[:], delimit={"MATERIAL"})
bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
# Ecken dicht neben einer langen Kante (T-Stellen): Kante tauschen, sonst flimmern sie als Punktlinie
def hoehe_min(f): return 2*f.calc_area()/max(max(e.calc_length() for e in f.edges), 1e-12)
def tausch_gut(f, e):
    """Nur tauschen, wenn keine Falte entsteht: beide neuen Dreiecke bleiben wie die groessere Nachbarflaeche ausgerichtet
    (hoechstens 30 Grad) und sind hoeher als der Splitter. Sonst klappt das Netz um (helle Streifen, Selbstschnitte)."""
    g = e.link_faces[0] if e.link_faces[1] == f else e.link_faces[1]
    a, b = e.verts
    if not any(l.vert == a and l.link_loop_next.vert == b for l in f.loops): a, b = b, a
    c = next(v for v in f.verts if v not in e.verts); d = next(v for v in g.verts if v not in e.verts)
    if c == d or bm.edges.get((c, d)) is not None: return False
    norm = lambda p, q, r: (q.co-p.co).cross(r.co-p.co)
    ref = max((norm(a, b, c), norm(b, a, d)), key=lambda n: n.length).normalized()
    hoehen = []
    for p, q, r in ((a, d, c), (d, b, c)):                       # neue Dreiecke in gleicher Umlaufrichtung
        n = norm(p, q, r)
        if n.length < 1e-12 or n.normalized().dot(ref) < math.cos(math.radians(30)): return False
        hoehen.append(n.length/max((q.co-p.co).length, (r.co-q.co).length, (p.co-r.co).length))
    return min(hoehen) > hoehe_min(f)
getauscht = 0
for durchgang in range(6):
    n_ = 0
    for f in list(bm.faces):
        if not f.is_valid or hoehe_min(f) >= 0.0004: continue
        e = max(f.edges, key=lambda e_: e_.calc_length())
        if e.calc_length() < 0.02 or len(e.link_faces) != 2 or any(len(g.verts) != 3 for g in e.link_faces): continue
        if not tausch_gut(f, e): continue
        if bmesh.ops.rotate_edges(bm, edges=[e], use_ccw=False)["edges"]: n_ += 1
    getauscht += n_
    if not n_: break
rest = sum(1 for f in bm.faces if hoehe_min(f) < 0.0004 and max(e.calc_length() for e in f.edges) >= 0.02)
print("Splitter getauscht", getauscht, "uebrig", rest)
bm.normal_update()
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
assert sum(1 for e in bm.edges if not e.is_manifold) == 0, "nicht wasserdicht"
assert bm.calc_volume(signed=True) > 0, "Normalen nach innen"
bm.normal_update()
scharf = 0
for f in bm.faces: f.smooth = True
for e in bm.edges:
    f1, f2 = e.link_faces
    weich = {REGION[f1.material_index], REGION[f2.material_index]} <= {'talg', 'wachs'}
    e.smooth = f1.normal.angle(f2.normal, 0) <= math.radians(75 if weich else 46)
    scharf += not e.smooth
bm.to_mesh(me); bm.free()
if "custom_normal" in me.attributes: me.attributes.remove(me.attributes["custom_normal"])
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
wn = h.modifiers.new("wn", "WEIGHTED_NORMAL"); wn.mode = "FACE_AREA"; wn.weight = 50; wn.keep_sharp = True
bpy.ops.object.modifier_apply(modifier="wn")
assert "custom_normal" in me.attributes
h.name = "kerzenleuchter"; me.name = "kerzenleuchter"
print("Netz:", len(me.vertices), "Ecken,", len(me.polygons), "Dreiecke, scharfe Kanten", scharf)
# Region je Flaeche merken, dann ein einziges Material
reg = np.array([REGION[p.material_index] for p in me.polygons])
me.materials.clear()
for p in me.polygons: p.material_index = 0
# ------------------------------------------------------------ UV
# je Werkstoff getrennt abwickeln: sonst liegen Wachsnase und Tuelle dahinter uebereinander in der Textur
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_mode(type="FACE")
for nam in ("messing", "talg", "wachs", "docht"):
    bm = bmesh.from_edit_mesh(me); bm.faces.ensure_lookup_table()
    for f in bm.faces: f.select_set(False)
    for f in bm.faces:
        if reg[f.index] == nam: f.select_set(True)
    bmesh.update_edit_mesh(me)
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.006)
bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
bpy.ops.uv.average_islands_scale()
bpy.ops.uv.pack_islands(rotate=True, margin_method="FRACTION", margin=0.006)
bpy.ops.object.mode_set(mode="OBJECT")
S = 1024
# ------------------------------------------------------------ AO backen (kurz: Schmutz in Kehlen, weit: weiche Verschattung)
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.render.threads_mode = "FIXED"; sc.render.threads = 4
sc.cycles.use_denoising = False
welt = bpy.data.worlds.new("welt"); sc.world = welt
mt_ao = bpy.data.materials.new("ao"); mt_ao.use_nodes = True
knoten = mt_ao.node_tree.nodes.new("ShaderNodeTexImage"); mt_ao.node_tree.nodes.active = knoten
me.materials.append(mt_ao)
def backen(weite, proben, groesse):
    img = bpy.data.images.new("ao%d" % int(weite*1000), groesse, groesse, alpha=False, float_buffer=True)
    knoten.image = img; welt.light_settings.distance = weite; sc.cycles.samples = proben
    bpy.ops.object.bake(type="AO", margin=6, margin_type="EXTEND", use_clear=True)
    a = np.array(img.pixels[:], np.float32).reshape(groesse, groesse, 4)[..., 0]
    bpy.data.images.remove(img)
    return np.repeat(np.repeat(a, S//groesse, 0), S//groesse, 1)
ao_k = backen(0.010, 48, 512)
ao_w = backen(0.075, 48, 512)
me.materials.clear()
print("AO gebacken", round(time.time()-t0, 1), "s")
# ------------------------------------------------------------ Position/Normale je Texel
me.calc_loop_triangles()
uvl = me.uv_layers.active.data
pos = np.zeros((S, S, 3)); nor = np.zeros((S, S, 3)); fn = np.zeros((S, S, 3)); voll = np.zeros((S, S), bool); mpp = np.ones((S, S))
rid = np.full((S, S), -1, np.int8)
NAMEN = ["messing", "talg", "wachs", "docht"]
ecken_n = np.array([v.vector for v in me.corner_normals])
me.calc_tangents()
ecken_t = np.array([l.tangent[:] for l in me.loops]); ecken_s = np.array([l.bitangent_sign for l in me.loops]); tan = np.zeros((S, S, 3)); sig = np.ones((S, S))
for t in me.loop_triangles:
    uv = np.array([uvl[l].uv[:] for l in t.loops])*S
    P = np.array([me.vertices[v].co[:] for v in t.vertices]); N = ecken_n[list(t.loops)]
    q1, q2 = uv[1]-uv[0], uv[2]-uv[0]; den = q1[0]*q2[1]-q1[1]*q2[0]
    if abs(den) < 1e-9: continue
    m = math.sqrt(max(2*t.area, 1e-16)/abs(den))
    lo = np.clip(np.floor(uv.min(0)).astype(int)-3, 0, S-1); hi = np.clip(np.ceil(uv.max(0)).astype(int)+3, 0, S-1)
    X, Y = np.meshgrid(np.arange(lo[0], hi[0]+1)+0.5, np.arange(lo[1], hi[1]+1)+0.5)
    w1 = ((X-uv[0, 0])*q2[1]-(Y-uv[0, 1])*q2[0])/den; w2 = (q1[0]*(Y-uv[0, 1])-q1[1]*(X-uv[0, 0]))/den
    W = np.stack([1-w1-w2, w1, w2], -1); drin = W.min(-1) >= -1e-4
    dist = np.full(X.shape, 0.0)
    for e in range(3):
        p0, p1 = uv[e], uv[(e+1) % 3]; d = p1-p0
        u = np.clip(((X-p0[0])*d[0]+(Y-p0[1])*d[1])/max(d @ d, 1e-12), 0, 1)
        de = np.hypot(X-p0[0]-u*d[0], Y-p0[1]-u*d[1]); dist = de if e == 0 else np.minimum(dist, de)
    ix = X.astype(int); iy = Y.astype(int)
    wahl = drin | ((dist < 2.5) & ~voll[iy, ix])
    Wc = np.clip(W[wahl], -0.05, 1.05); Wc /= Wc.sum(-1, keepdims=True)
    ys, xs = iy[wahl], ix[wahl]
    tan[ys, xs] = Wc @ ecken_t[list(t.loops)]; sig[ys, xs] = ecken_s[t.loops[0]]
    pos[ys, xs] = Wc @ P; nv = Wc @ N; nor[ys, xs] = nv/np.linalg.norm(nv, axis=1, keepdims=True)
    fn[ys, xs] = np.array(t.normal[:]); mpp[ys, xs] = m; voll[ys, xs] = True; rid[ys, xs] = NAMEN.index(reg[t.polygon_index])
# Rand um Kerze und Wachs: jeder Randtexel nimmt den naechsten Punkt des naechsten Dreiecks. Oben werden die Gewichte ueber
# den Rand hinaus fortgesetzt und gekappt; bei langen Splittern rutscht der Ort dabei zentimeterweit weg (falsche Farbe und
# flache Normale dicht an der Naht: gestrichelte Linie neben Lauf 1). Messing und Docht bleiben, wie sie sind.
drinnen = np.zeros((S, S), bool); nah = np.full((S, S), np.inf); vor_ort = np.zeros((S, S), bool)
ers = {k_: a_.copy() for k_, a_ in (("tan", tan), ("sig", sig), ("pos", pos), ("nor", nor), ("fn", fn), ("mpp", mpp), ("rid", rid))}
for t in me.loop_triangles:
    uv = np.array([uvl[l].uv[:] for l in t.loops])*S
    P = np.array([me.vertices[v].co[:] for v in t.vertices]); N = ecken_n[list(t.loops)]
    q1, q2 = uv[1]-uv[0], uv[2]-uv[0]; den = q1[0]*q2[1]-q1[1]*q2[0]
    if abs(den) < 1e-9: continue
    m = math.sqrt(max(2*t.area, 1e-16)/abs(den))
    lo = np.clip(np.floor(uv.min(0)).astype(int)-3, 0, S-1); hi = np.clip(np.ceil(uv.max(0)).astype(int)+3, 0, S-1)
    X, Y = np.meshgrid(np.arange(lo[0], hi[0]+1)+0.5, np.arange(lo[1], hi[1]+1)+0.5)
    w1 = ((X-uv[0, 0])*q2[1]-(Y-uv[0, 1])*q2[0])/den; w2 = (q1[0]*(Y-uv[0, 1])-q1[1]*(X-uv[0, 0]))/den
    ix = X.astype(int); iy = Y.astype(int)
    drin = np.minimum(np.minimum(1-w1-w2, w1), w2) >= -1e-4; drinnen[iy[drin], ix[drin]] = True
    dist = np.full(X.shape, np.inf); Wn = np.zeros(X.shape+(3,))
    for e in range(3):
        p0, p1 = uv[e], uv[(e+1) % 3]; d = p1-p0
        u = np.clip(((X-p0[0])*d[0]+(Y-p0[1])*d[1])/max(d @ d, 1e-12), 0, 1)
        de = np.hypot(X-p0[0]-u*d[0], Y-p0[1]-u*d[1]); k = de < dist; dist = np.where(k, de, dist)
        We = np.zeros(X.shape+(3,)); We[..., e] = 1-u; We[..., (e+1) % 3] = u; Wn = np.where(k[..., None], We, Wn)
    wahl = (dist < 2.5) & (dist < nah[iy, ix])
    ys, xs = iy[wahl], ix[wahl]; nah[ys, xs] = dist[wahl]
    ist_kerze = reg[t.polygon_index] in ("talg", "wachs"); vor_ort[ys, xs] = ist_kerze
    if not ist_kerze: continue
    Wc = Wn[wahl]
    ers["tan"][ys, xs] = Wc @ ecken_t[list(t.loops)]; ers["sig"][ys, xs] = ecken_s[t.loops[0]]
    ers["pos"][ys, xs] = Wc @ P; nv = Wc @ N; ers["nor"][ys, xs] = nv/np.linalg.norm(nv, axis=1, keepdims=True)
    ers["fn"][ys, xs] = np.array(t.normal[:]); ers["mpp"][ys, xs] = m; ers["rid"][ys, xs] = NAMEN.index(reg[t.polygon_index])
rand = vor_ort & ~drinnen
print("Randtexel Kerze/Wachs vom naechsten Dreieck", int(rand.sum()))
for k_, a_ in (("tan", tan), ("sig", sig), ("pos", pos), ("nor", nor), ("fn", fn), ("mpp", mpp), ("rid", rid)): a_[rand] = ers[k_][rand]
voll |= rand
M = voll; P = pos[M]; N = nor[M]; n = len(P)
x, y, z = P[:, 0], P[:, 1], P[:, 2]
AOk = ao_k[M].astype(float); AOw = ao_w[M].astype(float)
RID = rid[M]
r = np.hypot(x, y); th = np.arctan2(y, x)
print("Texel", n, round(time.time()-t0, 1), "s")
# ------------------------------------------------------------ Werkzeuge
rng = np.random.default_rng(1400)
gitter = rng.random((64, 64, 64))
def rauschen(p):
    i = np.floor(p).astype(np.int64); f = p-i; f = f*f*(3-2*f); s = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                g = gitter[(i[:, 0]+dx) % 64, (i[:, 1]+dy) % 64, (i[:, 2]+dz) % 64]
                s = s + g*(f[:, 0] if dx else 1-f[:, 0])*(f[:, 1] if dy else 1-f[:, 1])*(f[:, 2] if dz else 1-f[:, 2])
    return s
def fbm(p, okt=4):
    s = 0; w = 0.5
    for k in range(okt): s = s+w*rauschen(p*2**k+k*17.3); w *= 0.5
    return s/(1-0.5**okt)
def V(a_, b_, c_): return np.stack([a_, b_, c_], 1)
def mix(c, farbe, t): t = np.clip(t, 0, 1)[:, None]; return c*(1-t)+np.array(farbe, float)*t
def sm(a_, b_, q): t = np.clip((q-a_)/(b_-a_), 0, 1); return t*t*(3-2*t)
def stufen(w, k):
    s = w*k; i = np.floor(s); return (i+sm(0.3, 0.7, s-i))/k
def pinsel(Q, fxy, fz, saat, k=6):
    """Gemalte Zuege: verzerrtes, gestuftes Rauschen; fxy klein und fz gross = waagrechte Zuege, umgekehrt senkrechte."""
    a = (fbm(Q*42+saat, 3)-0.5); b = (fbm(Q*37+saat+3.1, 3)-0.5); c_ = (fbm(Q*31+saat+7.7, 3)-0.5)
    R = V(Q[:, 0]*fxy+a*1.1+saat, Q[:, 1]*fxy+b*1.1, Q[:, 2]*fz+c_*1.4)
    return stufen(np.clip((fbm(R, 3)-0.5)*1.6+0.5, 0, 0.999), k)
def strecke(u, v, a_, b_):
    d = b_-a_; t = np.clip(((u-a_[0])*d[0]+(v-a_[1])*d[1])/(d @ d), 0, 1)
    return np.hypot(u-a_[0]-t*d[0], v-a_[1]-t*d[1]), t
def kratzer(u, v, anzahl, box, lang, saat, breite=(0.00016, 0.0004)):
    q = np.random.default_rng(saat); m = np.zeros(len(u))
    for k in range(anzahl):
        p = np.array((q.uniform(-box, box), q.uniform(-box, box))); w = q.uniform(0, math.pi); l = q.uniform(*lang)
        e = p+l*np.array((math.cos(w), math.sin(w))); br = q.uniform(*breite)
        idx = np.where((u > min(p[0], e[0])-0.001) & (u < max(p[0], e[0])+0.001) & (v > min(p[1], e[1])-0.001) & (v < max(p[1], e[1])+0.001))[0]
        if not len(idx): continue
        d, t = strecke(u[idx], v[idx], p, e)
        m[idx] = np.maximum(m[idx], (1-sm(br*0.4, br, d))*np.sin(np.pi*(0.08+0.84*t))*q.uniform(0.35, 1.0))
    return m
def winkelab(a, a0): return np.abs(np.arctan2(np.sin(a-a0), np.cos(a-a0)))

LAEUFE = ([(0.2300,-0.905,0.0100),(0.2358,-0.915,0.0108),(0.2520,-0.945,0.0064),(0.3450,-0.872,0.0058),(0.4180,-0.940,0.0084),(0.4950,-0.894,0.0054),(0.5420,-0.918,0.0082),(0.5505,-0.912,0.0084)],
 [(0.4020,-2.205,0.0036),(0.4036,-2.208,0.0075),(0.4072,-2.212,0.0094),(0.4190,-2.232,0.0068),(0.4450,-2.248,0.0046),(0.4980,-2.185,0.0064),(0.5420,-2.232,0.0056),(0.5630,-2.213,0.0084)],
 [(0.4895,-0.180,0.0034),(0.4910,-0.181,0.0069),(0.4944,-0.183,0.0086),(0.5070,-0.204,0.0058),(0.5220,-0.214,0.0046),(0.5400,-0.180,0.0062),(0.5592,-0.188,0.0076)],
 [(0.3380,2.180,0.0036),(0.3396,2.178,0.0072),(0.3432,2.176,0.0090),(0.3580,2.160,0.0066),(0.3950,2.205,0.0046),(0.4700,2.145,0.0066),(0.5480,2.188,0.0058),(0.5690,2.178,0.0082)])
def zum_lauf(rq, tq, zq):
    """seitlicher Abstand vom Rand des naechsten Laufs (Meter, innen negativ) und Lage quer im Lauf (-1..1)"""
    ab = np.full(len(zq), 1.0); quer = np.zeros(len(zq))
    for l in LAEUFE:
        zz, tt, ww = np.array(l).T
        a = np.arctan2(np.sin(tq-np.interp(zq, zz, tt)), np.cos(tq-np.interp(zq, zz, tt)))*rq; w = np.interp(zq, zz, ww)
        unten = np.maximum(zz[0]-zq, 0); d = np.hypot(np.maximum(np.abs(a)-w, 0), unten); d = np.where((unten == 0) & (np.abs(a) < w), np.abs(a)-w, d)
        k = d < ab; ab = np.where(k, d, ab); quer = np.where(k, a/w, quer)
    return ab, quer
farbe = np.zeros((n, 3)); hoehe = np.zeros(n); rauh = np.full(n, 0.6)
# ------------------------------------------------------------ Gelbguss: dunkel, abgegriffen, Braun-Gold
TROPFEN = ((0.0418, -0.0786, 0.0126), (-0.0334, -0.0716, 0.0090), (0.0800, 0.0170, 0.0102))   # wie _t1.._t3 in der Sculta-Datei
q = RID == 0
if q.any():
    Q = P[q]; xq, yq, zq, rq, tq = x[q], y[q], z[q], r[q], th[q]; Nq = N[q]
    ak, aw = AOk[q], AOw[q]
    c = np.tile(np.array((98, 69, 34), float), (len(Q), 1))
    c = mix(c, (62, 44, 24), sm(0.46, 0.70, fbm(Q*24+1))*0.75)                      # dunkle Patina
    c = mix(c, (118, 82, 40), sm(0.48, 0.70, fbm(Q*33+5))*0.65)                    # warmes Braungold
    c = mix(c, (84, 68, 40), sm(0.55, 0.75, fbm(Q*19+9))*0.45)                     # gruenlicher Messington
    zug = pinsel(Q, 46, 300, 11)                                                     # Zuege um den Koerper
    c *= (0.80+0.40*zug)[:, None]
    zug2 = pinsel(Q, 80, 520, 23, 5)
    c = mix(c, (140, 101, 50), sm(0.62, 0.86, zug2)*0.40)
    c = mix(c, (48, 33, 18), sm(0.66, 0.88, 1-zug2)*0.35)
    pore = sm(0.73, 0.86, rauschen(Q*950))*sm(0.42, 0.62, fbm(Q*80+2))              # Gussporen
    c = mix(c, (52, 36, 20), pore*0.6); hz = -pore*0.00014
    delle_buckel = (fbm(Q*130+4, 3)-0.5)*0.00022; hz = hz+delle_buckel               # leicht unebene Gusshaut
    ro = 0.55+0.07*(fbm(Q*55+13)-0.5)*2
    # feine Drehriefen und Kratzer auf dem Teller (von Hand nachgearbeitet)
    teller_oben = (zq < 0.05) & (Nq[:, 2] > 0.5) & (rq > 0.05) & (rq < 0.114)
    riefe = sm(0.60, 0.80, fbm(V(rq*1400, np.cos(tq)*4, np.sin(tq)*4), 3))
    c = mix(c, (136, 99, 50), np.where(teller_oben, riefe*0.22, 0)); hz += np.where(teller_oben, -riefe*0.00004, 0)
    kr = np.where(teller_oben, kratzer(xq, yq, 260, 0.115, (0.004, 0.022), 5), 0)
    c = mix(c, (164, 128, 74), kr*0.50); hz -= kr*0.00006; ro -= kr*0.06
    # abgerieben und heller an Kanten und Wulst
    kante = np.zeros(len(Q))
    kante += sm(0.0420, 0.0465, zq)*sm(0.117, 0.121, rq)*1.0                          # Tellerrand
    kante += np.exp(-((zq-0.1005)/0.0048)**2)*sm(0.040, 0.0455, rq)*1.0              # Ringwulst
    kante += sm(0.059, 0.065, rq)*sm(0.217, 0.224, zq)*0.95                           # Tuellenrand
    kante += np.exp(-((zq-0.171)/0.007)**2)*sm(0.052, 0.057, rq)*0.6                 # Bauch der Tuelle
    kante += sm(0.091, 0.096, rq)*(1-sm(0.004, 0.012, zq))*0.6                       # Standring
    kante += np.exp(-((zq-0.029)/0.0028)**2)*sm(0.048, 0.052, rq)*0.6                # Sockelring am Schaft
    fleck = sm(0.30, 0.68, fbm(Q*58+9))
    kante = np.clip(kante*(0.35+0.85*fleck), 0, 1)
    c = mix(c, (180, 136, 72), kante*0.70); ro -= kante*0.10
    c = mix(c, (212, 170, 100), kante*sm(0.62, 0.80, fbm(Q*240+3))*0.55)
    # speckig vom Anfassen am Schaft und am Wulst
    griff = np.exp(-((zq-0.098)/0.030)**2)*(rq < 0.050)*sm(0.45, 0.68, fbm(Q*48+19))
    c = mix(c, (76, 52, 26), griff*0.45); ro -= griff*0.09
    # Delle vorn links: blanke Stauchkante, dunklere Patina darin
    dw = winkelab(tq, -2.36); delle = np.exp(-(dw/0.13)**2)*sm(0.112, 0.118, rq)*(zq > 0.030)
    c = mix(c, (52, 36, 20), delle*0.35)
    c = mix(c, (190, 150, 86), np.exp(-((dw-0.14)/0.045)**2)*sm(0.040, 0.046, zq)*sm(0.117, 0.121, rq)*0.55)
    fleckig = sm(0.54, 0.70, fbm(Q*16+27))*teller_oben                              # grosse dunkle Anlaufflecken auf dem Teller
    c = mix(c, (50, 36, 22), fleckig*0.50); ro += fleckig*0.04
    ecke = sm(0.086, 0.100, rq)*(1-sm(0.108, 0.117, rq))*(zq < 0.040)*(Nq[:, 2] > 0.3)   # Schmutz innen am Rand
    ring = sm(0.052, 0.055, rq)*(1-sm(0.058, 0.072, rq))*(zq < 0.030)*(Nq[:, 2] > 0.6)   # und rund um den Schaftfuss
    dreck = np.clip(ecke+ring, 0, 1)*(0.45+0.75*fbm(Q*90+51))
    c = mix(c, (46, 33, 19), dreck*0.62); ro += dreck*0.08
    # Schmutz in den Kehlen (kurze AO) und weiche Verschattung (weite AO)
    schmutz = np.clip((0.97-ak)*2.1, 0, 1)*(0.75+0.5*fbm(Q*170+21))
    c = mix(c, (38, 27, 15), schmutz*0.85); ro += schmutz*0.12
    c = c*(0.70+0.30*np.clip(aw*1.15, 0, 1))[:, None]
    # Wachsreste, matt: Saum um die Tropfen, Schmiere unter der Nase, ein paar Spritzer
    film = np.zeros(len(Q))
    for tx, ty, rd in TROPFEN:
        d = np.hypot(xq-tx, yq-ty)+(fbm(Q*260+31)-0.5)*0.008
        film = np.maximum(film, (1-sm(rd*1.05, rd*1.60, d))*(zq < 0.034))
    d = np.hypot(np.where(winkelab(tq, -0.89) < 0.6, winkelab(tq, -0.89)*rq, 1.0), (zq-0.197)*0.6)+(fbm(Q*230+5)-0.5)*0.009
    film = np.maximum(film, (1-sm(0.006, 0.014, d))*(rq > 0.05))
    spritz = sm(0.80, 0.86, fbm(Q*120+44, 3))*teller_oben
    film = np.maximum(film, spritz*0.6)
    c = mix(c, (152, 126, 88), film*0.50*(0.6+0.6*fbm(Q*300+2))); ro = ro*(1-film)+0.74*film; hz += film*0.00012
    # Unterseite dunkel
    c *= np.where(Nq[:, 2] < -0.6, 0.62, 1.0)[:, None]
    farbe[q] = c; hoehe[q] = hz; rauh[q] = np.clip(ro, 0.43, 0.75)
# ------------------------------------------------------------ Talg: warmes Elfenbein, oben heller und waermer, unten matter
q = RID == 1
if q.any():
    Q = P[q]; zq, rq, tq = z[q], r[q], th[q]; Nq = N[q]; ak, aw = AOk[q], AOw[q]
    wand = sm(0.228, 0.246, zq)*(1-sm(0.545, 0.550, zq))
    ak = np.maximum(ak, 0.90*wand); aw = np.maximum(aw, 0.85*wand)
    zn = np.clip((zq-0.230)/0.336, 0, 1)
    c = np.array((238, 204, 148), float)[None]*(1-sm(0.0, 0.55, zn))[:, None]+np.array((246, 218, 166), float)[None]*sm(0.0, 0.55, zn)[:, None]
    c = mix(c, (252, 228, 174), sm(0.55, 0.95, zn))
    zug = pinsel(Q, 55, 14, 31, 4)
    c *= (0.965+0.07*zug)[:, None]
    c = mix(c, (230, 194, 132), sm(0.52, 0.80, fbm(Q*30+8))*0.20)                    # gelbliche Wolken
    speck = sm(0.80, 0.90, rauschen(Q*700))*sm(0.42, 0.62, fbm(Q*55+4))             # Unreinheiten im Talg
    c = mix(c, (140, 104, 62), speck*0.12); hz = -speck*0.000015+(zug-0.5)*0.000045
    ro = 0.70-0.06*sm(0.5, 0.9, zn)+0.05*(fbm(Q*90+6)-0.5)*2
    warm = sm(0.400, 0.566, zq)                                                       # Licht scheint oben durch (nur gemalt)
    c = mix(c, (255, 214, 132), warm*0.45)
    c = mix(c, (255, 230, 150), sm(0.500, 0.566, zq)**1.6*0.60)                        # oberste Fingerbreit durchschienen
    grau = (1-sm(0.232, 0.330, zq))*sm(0.35, 0.70, fbm(Q*48+12))                     # unten matter und angeschmutzt
    c = mix(c, (198, 164, 110), grau*0.30); ro += grau*0.05
    mulde = (zq > 0.545) & (rq < 0.0455) & (Nq[:, 2] > 0.35)
    c = mix(c, (196, 148, 86), np.where(mulde, 0.40*sm(0.3, 0.7, fbm(Q*140+2))+0.45, 0)); ro = np.where(mulde, 0.62, ro)
    d = rq+(fbm(Q*190+17)-0.5)*0.014
    russ = (1-sm(0.005, 0.019, d))*(zq > 0.545)                                       # Russ um den Docht
    c = mix(c, (32, 24, 18), russ*0.90)
    russ2 = sm(0.55, 0.72, fbm(Q*85+40))*sm(0.548, 0.556, zq)*sm(0.028, 0.036, rq)*(1-sm(0.6, 1.9, winkelab(tq, 2.2)))
    c = mix(c, (128, 98, 70), russ2*0.30)                                             # Russfahne am hohen Rand
    lippe = sm(0.550, 0.558, zq)*sm(0.036, 0.040, rq)*(Nq[:, 2] > 0.55)
    c = mix(c, (252, 228, 178), lippe*(0.25+0.45*sm(0.3, 0.7, fbm(Q*170+9))))
    schmutz = np.clip((0.97-ak)*1.7, 0, 1)
    c = mix(c, (166, 120, 74), schmutz*0.52)
    c = c*(0.80+0.20*np.clip(aw*1.12, 0, 1))[:, None]
    ab, _q = zum_lauf(rq, tq, zq); kont = np.exp(-(np.maximum(ab, 0)/0.0035)**2)*(zq < 0.552)*sm(0.042, 0.047, rq)
    c = c*(1-np.array((0.20, 0.27, 0.36))[None]*kont[:, None])
    farbe[q] = c; hoehe[q] = hz; rauh[q] = np.clip(ro, 0.60, 0.75)
# ------------------------------------------------------------ erstarrtes Wachs: Laeufe und Tropfen, etwas heller und satter
q = RID == 2
if q.any():
    Q = P[q]; zq, rq, tq = z[q], r[q], th[q]; Nq = N[q]; ak, aw = AOk[q], AOw[q]
    wand = (zq > 0.25) & (zq < 0.545)
    ak = np.where(wand, np.maximum(ak, 0.86), ak); aw = np.where(wand, np.maximum(aw, 0.80), aw)
    c = np.tile(np.array((250, 219, 160), float), (len(Q), 1))
    zn = np.clip((zq-0.230)/0.336, 0, 1)
    c = mix(c, (252, 220, 156), sm(0.60, 1.0, zn)*0.8)
    c = mix(c, (212, 170, 110), (1-sm(0.0, 0.5, zn))*0.55)
    zug = pinsel(Q, 230, 40, 61)
    c *= (0.90+0.20*zug)[:, None]
    c = mix(c, (244, 228, 188), sm(0.55, 0.80, fbm(Q*160+7))*0.40)
    c = mix(c, (200, 164, 108), sm(0.56, 0.78, fbm(Q*110+15))*0.35)
    teller = zq < 0.05
    if teller.any():                                                                  # duenne Raender auf dem Teller scheinen aufs Messing durch
        rand = np.zeros(len(Q))
        for tx, ty, rd in TROPFEN:
            d = np.hypot(Q[:, 0]-tx, Q[:, 1]-ty)
            rand = np.maximum(rand, sm(rd*0.55, rd*1.02, d)*(d < rd*1.6))
        c *= np.where(teller, 0.72, 1.0)[:, None]
        c = mix(c, (122, 90, 52), np.where(teller, rand*0.70, 0))
        c = mix(c, (170, 142, 98), np.where(teller, sm(0.5, 0.8, fbm(Q*220+3))*0.40, 0))
    c *= (1-0.30*sm(0.214, 0.224, zq)*(1-sm(0.238, 0.246, zq))*sm(0.053, 0.058, rq))[:, None]
    hz = (fbm(Q*190+23, 3)-0.5)*0.00018
    ro = 0.64+0.06*(fbm(Q*100+4)-0.5)*2
    schmutz = np.clip((0.97-ak)*1.4, 0, 1)
    c = mix(c, (160, 122, 78), schmutz*0.50)
    c = c*(0.84+0.16*np.clip(aw*1.12, 0, 1))[:, None]
    ab, quer = zum_lauf(rq, tq, zq); grat = np.clip(1-quer**2, 0, 1)*(zq > 0.236)
    c = np.where((zq > 0.236)[:, None], c*(0.86+0.24*grat)[:, None], c)
    # Lache auf dem Tuellenrand vorn: ihre Oberseite faengt das Flammenlicht voll und las als heller Klecks. Eine Spur
    # dunkler und zum Rand hin duenner (das Messing scheint durch), damit sie wie weiches Wachs aussieht.
    lx, ly = math.cos(-0.90), math.sin(-0.90)
    rho = np.hypot((Q[:, 0]*lx+Q[:, 1]*ly-0.0583)/0.0114, (-Q[:, 0]*ly+Q[:, 1]*lx)/0.0136)   # wie lache() in der Sculta-Datei
    la = (1-sm(1.05, 1.35, rho))*sm(0.219, 0.225, zq)*(1-sm(0.235, 0.246, zq))
    c = c*(1-la*0.18)[:, None]
    c = mix(c, (118, 86, 50), la*sm(0.40, 1.0, rho)*0.50)
    farbe[q] = c; hoehe[q] = hz; rauh[q] = np.clip(ro, 0.60, 0.75)
# ------------------------------------------------------------ Docht: schwarz verkohlt
q = RID == 3
if q.any():
    Q = P[q]; zq = z[q]
    c = np.tile(np.array((24, 18, 14), float), (len(Q), 1))
    c = mix(c, (46, 36, 28), sm(0.45, 0.75, fbm(Q*700+1))*0.8)
    c = mix(c, (118, 106, 96), sm(0.70, 0.84, rauschen(Q*1500+5))*sm(0.572, 0.582, zq)*0.7)    # Ascheflocken an der Spitze
    c = mix(c, (86, 56, 30), (1-sm(0.553, 0.562, zq))*0.75)                                     # mit Talg getraenkter Fuss
    tq = th[q]
    dreh = np.sin(3*np.arctan2(Q[:, 1]-(-0.0008), Q[:, 0]-0.0014)+zq*950)
    c *= (0.85+0.25*sm(-0.6, 0.8, dreh))[:, None]
    farbe[q] = c; hoehe[q] = dreh*0.00028; rauh[q] = 0.95
# Helle Grate der Kerze liefen ueber 255: nur Rot wurde gekappt, der Ton kippte ins Gruenliche (Gruen = Rot). Statt je Kanal
# zu kappen, die ganze Farbe gleich verkleinern, dann bleibt sie so warm wie der Talg daneben.
kerze_t = np.isin(RID, (1, 2))
farbe[kerze_t] *= np.minimum(1.0, 255.0/np.maximum(farbe[kerze_t].max(1), 1.0))[:, None]
# ------------------------------------------------------------ Bilder schreiben
def feld(werte, kan):
    f = np.zeros((S, S, kan)); f[M] = werte.reshape(n, kan); return f
def rand_fuellen(f, voll_, schritte=10):
    f = f.copy(); v = voll_.copy()
    for k in range(schritte):
        neu = np.zeros(v.shape, bool)
        for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
            qq = ~v & ~neu & np.roll(v, d, ax); f[qq] = np.roll(f, d, ax)[qq]; neu |= qq
        v |= neu
    return f, v
F, _ = rand_fuellen(feld(np.clip(farbe, 0, 255)/255, 3), M)
Hf, _ = rand_fuellen(feld(hoehe, 1), M); Hf = Hf[..., 0]
Rf, _ = rand_fuellen(feld(np.clip(rauh, 0.3, 1.0), 1), M); Rf = Rf[..., 0]
def grad(ax):
    d = (np.roll(Hf, -1, ax)-np.roll(Hf, 1, ax))/2
    return d/np.maximum(mpp, 1e-6)
innen_m = M & np.roll(M, 1, 0) & np.roll(M, -1, 0) & np.roll(M, 1, 1) & np.roll(M, -1, 1)
gu = rand_fuellen(np.where(innen_m, grad(1), 0)[..., None], innen_m, 12)[0][..., 0]; gv = rand_fuellen(np.where(innen_m, grad(0), 0)[..., None], innen_m, 12)[0][..., 0]
gu = np.clip(gu, -0.9, 0.9); gv = np.clip(gv, -0.9, 0.9)
# Kerze oben: die Wand faengt das Flammenlicht (Normale nach oben geneigt, kein eigenes Leuchten). Je Texel im Raum gerechnet
# und ueber die Tangentenbasis umgerechnet, darum keine Spruenge an Inselraendern und Seiten.
al = np.tan(np.radians(np.interp(z, (0.420, 0.460, 0.480, 0.500, 0.520, 0.540, 0.555), (0, 11, 14, 18, 23, 29, 35))))*np.isin(RID, (1, 2))
al = al*np.sqrt(np.clip(1-N[:, 2]**2, 0, 1))*sm(-0.35, 0.05, N[:, 2])
N2 = N+al[:, None]*np.array((0.0, 0.0, 1.0)); N2 /= np.linalg.norm(N2, axis=1, keepdims=True)
TT = tan[M]; TT = TT-N*(TT*N).sum(1, keepdims=True); TT /= np.maximum(np.linalg.norm(TT, axis=1, keepdims=True), 1e-9); BB = np.cross(N, TT)*sig[M][:, None]
kipp, _ = rand_fuellen(feld(np.stack([(N2*TT).sum(1), (N2*BB).sum(1), (N2*N).sum(1)], 1), 3), M)
nm = np.stack([-gu, -gv, np.zeros_like(gu)], -1)+np.where(np.linalg.norm(kipp, axis=-1, keepdims=True) > 0.5, kipp, (0.0, 0.0, 1.0)); nm /= np.linalg.norm(nm, axis=-1, keepdims=True)
def bild(nam, rgb, daten):
    img = bpy.data.images.new(nam, S, S, alpha=False)
    if daten: img.colorspace_settings.name = "Non-Color"
    rgba = np.ones((S, S, 4), np.float32); rgba[..., :3] = rgb
    img.pixels.foreach_set(rgba.ravel()); pf = os.path.join(texdir, nam+suf+".png"); assert not os.path.exists(pf)
    img.filepath_raw = pf; img.file_format = "PNG"; img.save(); img.pack(); return img
ib = bild("kerzenleuchter_farbe", F, False)
ir = bild("kerzenleuchter_rauheit", np.stack([np.ones((S, S)), Rf, np.zeros((S, S))], -1), True)
inn = bild("kerzenleuchter_normale", nm*0.5+0.5, True)
mt = bpy.data.materials.new("kerzenleuchter"); mt.use_nodes = True; mt.use_backface_culling = True
nt = mt.node_tree; bsdf = nt.nodes["Principled BSDF"]; bsdf.inputs["Metallic"].default_value = 0.0
def tex(img):
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = img; return t
nt.links.new(tex(ib).outputs["Color"], bsdf.inputs["Base Color"])
sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(tex(ir).outputs["Color"], sep.inputs["Color"])
nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
nk = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tex(inn).outputs["Color"], nk.inputs["Color"]); nt.links.new(nk.outputs["Normal"], bsdf.inputs["Normal"])
me.materials.append(mt)
for p in me.polygons: p.material_index = 0
anker = bpy.data.objects.new("Anker_Kerze", None)
sc.collection.objects.link(anker)
anker.parent = h; anker.location = (0.0, 0.0, 0.584)
bpy.ops.export_scene.gltf(filepath=aus, export_format="GLB", export_yup=True, export_image_format="AUTO", export_animations=False,
                          export_tangents=True, export_materials="EXPORT", export_extras=False)
print("FERTIG", "Dreiecke", len(me.loop_triangles), "Texel", int(M.sum()), round(time.time()-t0, 1), "s")
