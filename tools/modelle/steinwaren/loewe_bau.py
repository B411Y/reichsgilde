"""Steinfigur: dünnt die feine Form aus loewe_form.py aus und legt Farbe und feine Linien in zwei Bilder (Farbe, Relief).

blender.sh -b --factory-startup --python-exit-code 1 -P loewe_bau.py -- <formordner> <vorlagenordner> <zielordner>
Die Ausgabe landet in einem neuen Ordner <zielordner>/ausgabe_…; Vorhandenes bleibt unberührt.
"""
import bpy, math, os, sys, tempfile
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER, os.path.join(HIER, '..', 'schmiedewaren')]
import form, loewe_form  # noqa: E402

FORM, BILDER, ZIEL = sys.argv[sys.argv.index('--')+1:][:3]
PFAD = form.fertig(FORM, loewe_form.szenen())['loewe']
os.makedirs(ZIEL, exist_ok=True); AUS = tempfile.mkdtemp(prefix='ausgabe_', dir=ZIEL)
NAH = dict(kopf=2700, ohr_l=170, ohr_r=170, maehne=4700, leib=2900, platte=0)
FERN = dict(kopf=290, ohr_l=22, ohr_r=22, maehne=330, leib=300, platte=26)
BILD = 2048; HOCH = 75.0; PLATTE = 7.0
# helle Stellen der Löwenvorlage (Bildpunkte links, oben, rechts, unten): Schenkel und Vorderbein; 12,5 Bildpunkte = 1 cm
STELLE = (866, 640, 962, 736)

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=PFAD)
S = bpy.context.scene; fein = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}


def waehle(obs, aktiv=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = aktiv or obs[0]
def anwenden(o, art, **w):
    m = o.modifiers.new('m', art)
    for k, v in w.items(): setattr(m, k, v)
    waehle([o]); bpy.ops.object.modifier_apply(modifier='m')
def drei(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)


import bmesh  # noqa: E402
for n, o in fein.items():
    if o.data.users > 1: o.data = o.data.copy()      # gleiche Teile (Ohren) teilen sich in der GLB ein Netz
    m = o.data; m.transform(o.matrix_world); o.matrix_world = Matrix()
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); b.to_mesh(m); b.free()
    for q in ('custom_normal', 'sharp_edge', 'sharp_face'):
        if q in m.attributes: m.attributes.remove(m.attributes[q])
    m.polygons.foreach_set('use_smooth', [True]*len(m.polygons))
anwenden(fein['leib'], 'SMOOTH', factor=.5, iterations=9); anwenden(fein['maehne'], 'SMOOTH', factor=.5, iterations=2); anwenden(fein['kopf'], 'SMOOTH', factor=.5, iterations=2)
top = max(v.co.z for o in fein.values() for v in o.data.vertices)*100


def strecken(o, oben):
    for v in o.data.vertices:
        if v.co.z*100 > PLATTE: v.co.z = (PLATTE+(v.co.z*100-PLATTE)*(HOCH-PLATTE)/(oben-PLATTE))/100
for o in fein.values(): strecken(o, top)

# ------------------------------------------------ verdeckte Flächen im Inneren weglassen
BAUM = {n: BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons]) for n, o in fein.items()}
def innen(p, n, tief):
    c, no, i, d = BAUM[n].find_nearest(p); return c is not None and d > tief and (p-c).dot(no) < 0
def splitter(b, unter=300):
    """Reste ohne Verbindung zum Körper, die beim Weglassen des Inneren stehen bleiben."""
    rest = set(b.verts); weg = []
    while rest:
        s = [rest.pop()]; teil = set(s)
        while s:
            for e in s.pop().link_edges:
                for v in e.verts:
                    if v not in teil: teil.add(v); s.append(v)
        rest -= teil
        if len(teil) < unter: weg += teil
    if len(weg) < len(b.verts): bmesh.ops.delete(b, geom=weg, context='VERTS'); return len(weg)
    return 0
def grob(satz, name, tief):
    obs = []
    for n, z in satz.items():
        o = fein[n].copy(); o.data = o.data.copy(); S.collection.objects.link(o)
        b = bmesh.new(); b.from_mesh(o.data); andere = [k for k in fein if k != n]
        weg = [] if 'ohr' in n else [v for v in b.verts if any(innen(v.co, k, tief) for k in andere)]; bmesh.ops.delete(b, geom=weg, context='VERTS'); n_weg = splitter(b); b.to_mesh(o.data); b.free()
        print('GROB', name, n, 'verdeckt', len(weg), 'Splitter', n_weg, 'Mitte', [round(sum(v.co[i] for v in o.data.vertices)/len(o.data.vertices)*100, 1) for i in range(3)])
        if z: anwenden(o, 'DECIMATE', ratio=min(1, z/drei(o)))
        obs.append(o)
    if name == 'Steinfigur_Fern': print('FERN Teile', [(o.name, drei(o)) for o in obs])
    for o in obs:      # Kopf bekommt mehr Bildfläche
        waehle([o]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
        o.data.uv_layers.new(name='UVMap'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.002, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
        # auf gleiche Bildpunkte je Zentimeter bringen
        m = o.data; m.calc_loop_triangles(); uv = np.empty(len(m.loops)*2); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
        T = np.array([t.loops[:] for t in m.loop_triangles]); A = sum(t.area for t in m.loop_triangles); d1 = uv[T[:, 1]]-uv[T[:, 0]]; d2 = uv[T[:, 2]]-uv[T[:, 0]]; U = np.abs(d1[:, 0]*d2[:, 1]-d1[:, 1]*d2[:, 0]).sum()/2
        k = math.sqrt(A/U)*(1.75 if n0(o) in ('kopf',) else 1.0); m.uv_layers[0].data.foreach_set('uv', (uv*k).ravel())
    waehle(obs); bpy.ops.object.join(); o = obs[0]; o.name = o.data.name = name
    waehle([o]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=.0025 if name == 'Steinfigur' else .012, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
    o.data.set_sharp_from_angle(angle=math.radians(70))
    return o
def n0(o): return o.name.split('.')[0]


nah = grob(NAH, 'Steinfigur', .006); fern = grob(FERN, 'Steinfigur_Fern', .010)
def rahmen(o, x0, y0, b, h):
    u = o.data.uv_layers[0].data; a = np.empty(len(u)*2); u.foreach_get('uv', a); a = a.reshape(-1, 2); a -= a.min(0); k = min(b/a[:, 0].max(), h/a[:, 1].max()); a = a*k+(x0, y0); u.foreach_set('uv', a.ravel()); return a.max(0)
rahmen(nah, .003, .003, .994, .994)
strecken(fern, max(v.co.z for v in fern.data.vertices)*100)

# ------------------------------------------------ Stein: Farbe aus der Vorlage, Licht herausgerechnet, ungestreckt von drei Seiten
q = bpy.data.images.load(os.path.join(BILDER, 'ware_steinfigur.png')); w, h = q.size; a = np.empty(w*h*4, np.float32); q.pixels.foreach_get(a); a = a.reshape(h, w, 4)[::-1, :, :3]
a = a[STELLE[1]:STELLE[3], STELLE[0]:STELLE[2]].copy(); y, x = np.mgrid[-1:1:a.shape[0]*1j, -1:1:a.shape[1]*1j]; M = np.stack([np.ones_like(x), x, y, x*y, x*x, y*y], -1).reshape(-1, 6)
for c in range(3): f = (M@np.linalg.lstsq(M, a[..., c].ravel(), rcond=None)[0]).reshape(x.shape); a[..., c] *= a[..., c].mean()/f
print('STEIN Mittel', a.mean((0, 1)))
a = np.concatenate([a, a[:, ::-1]], 1); a = np.concatenate([a, a[::-1]], 0); kachel = bpy.data.images.new('kachel', a.shape[1], a.shape[0]); kachel.pixels.foreach_set(np.dstack([a, np.ones(a.shape[:2])])[::-1].astype(np.float32).ravel())
KACHEL = a.shape[1]/12.5/100      # Meter je Kachel

g = bpy.data.materials.new('stein_fein'); g.use_nodes = True; k, l = g.node_tree.nodes, g.node_tree.links; k.clear()
def knoten(art, **w):
    n = k.new(art)
    for s, v in w.items(): setattr(n, s, v)
    return n
def rechne(op, x, y):
    n = knoten('ShaderNodeMath', operation=op)
    for i, v in enumerate((x, y)):
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: l.new(v, n.inputs[i])
    return n.outputs[0]
ko = knoten('ShaderNodeTexCoord'); mp = knoten('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1/KACHEL,)*3; l.new(ko.outputs['Object'], mp.inputs['Vector'])
vo = knoten('ShaderNodeTexVoronoi', feature='F1'); vo.inputs['Scale'].default_value = 88; l.new(ko.outputs['Object'], vo.inputs['Vector'])      # Meißelspuren, etwa 1 cm
vs = knoten('ShaderNodeVectorMath', operation='ADD'); l.new(mp.outputs[0], vs.inputs[0]); lo = rechne('SUBTRACT', 1, knoten('ShaderNodeAttribute', attribute_name='locke').outputs['Fac']); vm = knoten('ShaderNodeVectorMath', operation='SCALE'); l.new(vo.outputs['Color'], vm.inputs[0]); l.new(lo, vm.inputs['Scale']); l.new(vm.outputs[0], vs.inputs[1])      # Locken bleiben ruhig; sonst: jede Meißelstelle nimmt eine andere Stelle des Ausschnitts, so entsteht kein Muster
bi = knoten('ShaderNodeTexImage', image=kachel, projection='BOX', projection_blend=.25); l.new(vs.outputs[0], bi.inputs['Vector'])
zf = knoten('ShaderNodeSeparateColor'); l.new(vo.outputs['Color'], zf.inputs['Color'])
ao = knoten('ShaderNodeAmbientOcclusion', samples=10, only_local=True); ao.inputs['Distance'].default_value = .022
ge = knoten('ShaderNodeNewGeometry'); kante = rechne('MULTIPLY', rechne('SUBTRACT', ge.outputs['Pointiness'], .5), 1.6)
hell = rechne('ADD', rechne('ADD', rechne('MULTIPLY', ao.outputs['AO'], .50), rechne('ADD', rechne('MULTIPLY', rechne('MULTIPLY', zf.outputs['Red'], lo), .08), .54)), kante)
mi = knoten('ShaderNodeVectorMath', operation='SCALE'); l.new(bi.outputs['Color'], mi.inputs[0]); l.new(hell, mi.inputs['Scale'])
em = knoten('ShaderNodeEmission'); l.new(mi.outputs[0], em.inputs['Color']); aus = knoten('ShaderNodeOutputMaterial')
bu = knoten('ShaderNodeBump'); bu.inputs['Strength'].default_value = .45; bu.inputs['Distance'].default_value = .0016; l.new(vo.outputs['Distance'], bu.inputs['Height'])
bs = knoten('ShaderNodeBsdfDiffuse'); l.new(bu.outputs[0], bs.inputs['Normal'])
for n, o in fein.items(): o.data.attributes.new('locke', 'FLOAT', 'POINT').data.foreach_set('value', [float(n == 'maehne')]*len(o.data.vertices))
L = list(fein.values()); waehle(L); bpy.ops.object.join(); ganz = L[0]; ganz.data.materials.clear(); ganz.data.materials.append(g)      # ein Stück, damit die Verschattung alle Teile kennt, aber nicht das grobe Netz

# ------------------------------------------------ Bilder backen
S.render.engine = 'CYCLES'; S.cycles.samples = 4; S.render.threads_mode = 'FIXED'; S.render.threads = 4
S.cycles.device = 'CPU'      # die Grafikkarte ist oft belegt, dann blieben die Bilder schwarz
bk = S.render.bake; bk.use_selected_to_active = True; bk.margin = 6
def stoff(name, bilder):
    m = bpy.data.materials.new(name); m.use_nodes = True; kn, li = m.node_tree.nodes, m.node_tree.links; b = kn['Principled BSDF']; b.inputs['Roughness'].default_value = .86
    t = kn.new('ShaderNodeTexImage'); t.image = bilder[0]; li.new(t.outputs['Color'], b.inputs['Base Color'])
    r = kn.new('ShaderNodeTexImage'); r.image = bilder[1]; nm = kn.new('ShaderNodeNormalMap'); li.new(r.outputs['Color'], nm.inputs['Color']); li.new(nm.outputs[0], b.inputs['Normal'])
    return m, t, r
def schliessen(a, relief):
    """Verdeckte Stellen ohne Treffer (etwa unter den Pfoten) vom Rand her füllen."""
    leer = a[..., 2] < .58 if relief else a.sum(2) < .5      # Relief: Rückseite getroffen; Farbe: am Inselrand nur halb getroffen
    for _ in range(80):
        if not leer.any(): break
        w = (~leer).astype(np.float32); s = np.zeros_like(a); n = np.zeros_like(w)
        for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)): s += np.roll(a*w[..., None], d, ax); n += np.roll(w, d, ax)
        f = leer & (n > 0); a[f] = s[f]/n[f][:, None]; leer = leer & ~f
    a[leer] = (.5, .5, 1) if relief else (.45, .36, .27); return a
def backen(o, groesse, luft):
    B = [bpy.data.images.new(o.name+e, groesse, groesse) for e in ('', '_relief')]; B[1].colorspace_settings.name = 'Non-Color'
    m, t, r = stoff('b_'+o.name, B); o.data.materials.clear(); o.data.materials.append(m)
    for q in m.node_tree.links[:]:
        if q.to_node.type == 'NORMAL_MAP' or q.from_node.type == 'NORMAL_MAP': m.node_tree.links.remove(q)
    bk.cage_extrusion = luft; bk.max_ray_distance = luft*3
    nah.hide_render = o is not nah; fern.hide_render = o is not fern
    waehle([ganz, o], o); m.node_tree.nodes.active = t; l.new(em.outputs[0], aus.inputs[0]); bpy.ops.object.bake(type='EMIT')
    m.node_tree.nodes.active = r; l.new(bs.outputs[0], aus.inputs[0]); bpy.ops.object.bake(type='NORMAL')
    out = []
    for i in B:
        z = np.empty(groesse*groesse*4, np.float32); i.pixels.foreach_get(z); z = z.reshape(groesse, groesse, 4)[..., :3]; print('BILD', i.name, 'Mittel', z.mean((0, 1)).round(3))
        if z.max() < .1: raise SystemExit('Bild ist leer: '+i.name)
        out.append(schliessen(z.copy(), i.name.endswith('_relief')))
    return out
A = backen(nah, BILD, .008); F = backen(fern, 512, .016); print('GEBACKEN', S.cycles.device)

# ------------------------------------------------ nah und fern teilen sich einen Stoff: Fernbild als Streifen über dem Nahbild
def zusammen(a, f, name, farbe):
    z = np.concatenate([a, np.zeros((512, BILD, 3), np.float32)+((.45, .36, .27) if farbe else (.5, .5, 1))], 0); z[BILD:, :512] = f
    i = bpy.data.images.new(name, BILD, BILD+512); i.colorspace_settings.name = 'sRGB' if farbe else 'Non-Color'; i.pixels.foreach_set(np.dstack([z, np.ones(z.shape[:2])]).astype(np.float32).ravel()); i.pack(); return i
H = BILD+512
for o, (sx, sy, dy) in ((nah, (1, BILD/H, 0)), (fern, (512/BILD, 512/H, BILD/H))):
    u = o.data.uv_layers[0].data; c = np.empty(len(u)*2); u.foreach_get('uv', c); c = c.reshape(-1, 2)*(sx, sy)+(0, dy); u.foreach_set('uv', c.ravel())
m, t, r = stoff('Steinware_steinfigur', [zusammen(A[0], F[0], 'steinfigur', True), zusammen(A[1], F[1], 'steinfigur_relief', False)])
for o in (nah, fern): o.data.materials.clear(); o.data.materials.append(m)

# weiche Verschattung der großen Formen als Eckfarbe wie bei den übrigen Waren, nur leichter
ganz.hide_render = fern.hide_render = True; nah.hide_render = False
S.world = bpy.data.worlds.new('w'); S.world.light_settings.distance = .07; bk.use_selected_to_active = False; S.cycles.samples = 48
f = nah.data.color_attributes.new('Schatten', 'BYTE_COLOR', 'CORNER'); nah.data.color_attributes.active_color = f; waehle([nah]); bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
c = np.empty(len(f.data)*4, np.float32); f.data.foreach_get('color', c); c = c.reshape(-1, 4); c[:, :3] = np.clip(.62+.44*c[:, :1], 0, 1)*np.array([[1, .985, .965]]); c[:, 3] = 1; f.data.foreach_set('color', c.ravel())

fern.hide_render = False; waehle([nah, fern])
for o in (nah, fern): print('NETZ steinfigur', o.name, drei(o), 'Dreiecke, cm %.1f x %.1f x %.1f' % tuple(o.dimensions*100), 'unten %.2f' % (min(v.co.z for v in o.data.vertices)*100))
ziel = os.path.join(AUS, 'steinfigur.glb')
e = bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', use_selection=True, export_yup=True, export_apply=True, export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_animations=False, export_image_format='JPEG', export_image_quality=90, export_tangents=False)
print('DATEI', form.exportiert(e, ziel), os.path.getsize(ziel)//1024, 'KB'); print('AUSGABEORDNER', AUS)
