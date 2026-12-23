"""Verstaerkte Eichentuer: Material, UV, Knoten und GLB mit Blender (nur -b).
Aufruf: blender -b --factory-startup -P material_tuer.py -- <Rohordner> <Ausgabeordner>
Eine Textur 512x512: links (u 0..0.5) Eiche mit senkrechter Maserung, rechts Eisen (geschmiedet, matt)."""
import bpy, bmesh, sys, json, random, math
from pathlib import Path
import numpy as np
roh = Path(sys.argv[sys.argv.index('--') + 1]); aus = Path(sys.argv[sys.argv.index('--') + 2]); aus.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
GROESSEN = {'Klein': (0.93, 2.09), 'Gross': (1.13, 2.32), 'Portal': (1.57, 2.69), 'Schmied': (0.973, 2.15)}

# ---------- Textur ----------
def rausch(h, w, gy, gx, rng):
    g = rng.random((gy + 2, gx + 2))
    y = np.linspace(0, gy, h, endpoint=False); x = np.linspace(0, gx, w, endpoint=False)
    y0 = y.astype(int); x0 = x.astype(int); fy = (y - y0)[:, None]; fx = (x - x0)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = g[y0][:, x0]; b = g[y0][:, x0 + 1]; c = g[y0 + 1][:, x0]; d = g[y0 + 1][:, x0 + 1]
    return a * (1 - fx) * (1 - fy) + b * fx * (1 - fy) + c * (1 - fx) * fy + d * fx * fy
DUNKEL = (0.235, 0.160, 0.092); HELL = (0.470, 0.335, 0.195)
def textur():
    rng = np.random.default_rng(2212); N = 512
    img = np.zeros((N, N, 3))
    # Eiche: linke Haelfte 256 x 512 (Zeilen = v, von unten), feine lange Laengsstreifen, kaum Wolken
    h, w = N, 256
    X = (np.arange(w) / w)[None, :] * np.ones((h, 1))
    warp = rausch(h, w, 2, 2, rng)
    ringe = 0.5 + 0.5 * np.sin(2 * np.pi * (X * 9 + 0.35 * warp))        # Jahresringe, schwach gewellt
    fein1 = rausch(h, w, 2, 230, rng)                                    # lange feine Streifen
    fein2 = rausch(h, w, 3, 120, rng)
    fein3 = rausch(h, w, 6, 60, rng)
    breit = rausch(h, w, 2, 6, rng)                                      # nur ganz schwacher Tonwechsel
    poren = (rausch(h, w, 90, 140, rng) > 0.84) * 1.0
    t = 0.22 * ringe + 0.26 * fein1 + 0.20 * fein2 + 0.12 * fein3 + 0.10 * breit + 0.10
    # Astlöcher: nur drei, weit auseinander in u (jede Bohle bekommt hoechstens eines), verschiedene Hoehe
    yy, xx = np.mgrid[0:h, 0:w]
    for cx, cy, rx, ry in [(52, 360, 9, 24), (146, 150, 8, 20), (206, 280, 9, 22)]:
        d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
        t = np.where(d < 1.6, t * 0.75 + 0.25 * (0.5 + 0.5 * np.sin(d * 8)) * 0.5 - 0.14 * np.clip(1.2 - d, 0, 1), t)
    t = np.clip(t - 0.12 * poren, 0, 1)
    dunkel = np.array(DUNKEL); hell = np.array(HELL)
    img[:, :256] = dunkel + (hell - dunkel) * t[..., None]
    img[:, :256] *= (0.97 + 0.06 * rausch(h, w, 2, 6, rng))[..., None]
    img[480:, 0:40] = (0.07, 0.045, 0.026)               # dunkler Fleck: Fugengrund
    # Eisen: rechte Haelfte
    h, w = N, 256
    hammer = rausch(h, w, 22, 22, rng); fein = rng.random((h, w)); mittel = rausch(h, w, 60, 60, rng)
    rost = rausch(h, w, 5, 5, rng)
    basis = np.array([0.125, 0.125, 0.135])
    e = basis + (0.045 * (hammer - 0.5) + 0.025 * (mittel - 0.5) + 0.02 * (fein - 0.5))[..., None]
    rm = np.clip((rost - 0.72) * 4, 0, 1)[..., None] * 0.55
    e = e * (1 - rm) + np.array([0.19, 0.14, 0.10]) * rm
    img[:, 256:] = e
    img[0:12, 256:276] = (0.03, 0.03, 0.03)             # sehr dunkler Fleck: Schluesselloch
    img = np.clip(img, 0, 1)
    return img
def bild():
    a = textur(); N = 512
    im = bpy.data.images.new('eichentuer_textur', N, N, alpha=False)
    rgba = np.ones((N, N, 4)); rgba[..., :3] = a
    im.pixels = rgba.ravel().tolist(); im.filepath_raw = str(aus / 'eichentuer_textur.png'); im.file_format = 'PNG'; im.save()
    im.pack()
    return im
IM = bild()
def material(name, rau, metall):
    m = bpy.data.materials.new(name); m.use_nodes = True
    n = m.node_tree.nodes; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED')
    t = n.new('ShaderNodeTexImage'); t.image = IM; t.interpolation = 'Linear'
    m.node_tree.links.new(t.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rau; b.inputs['Metallic'].default_value = metall
    return m
MAT = {'Eiche': material('Eiche', 0.88, 0.0), 'Eisen': material('Eisen', 0.62, 0.22)}

# ---------- UV je Teil ----------
R = random.Random(77)
def uv_setzen(ob):
    me = ob.data; n = ob.name; eis = n.startswith(('s_', 'sd_', 'nf_', 'nb_'))
    bm = bmesh.new(); bm.from_mesh(me)
    uvl = bm.loops.layers.uv.verify()
    xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]; zs = [v.co.z for v in bm.verts]
    ext = max(max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), 1e-3)
    if n.startswith('sd_') or n == 'e_kern':
        pt = (0.51, 0.01) if n.startswith('sd_') else (0.02, 0.98)
        for f in bm.faces:
            for l in f.loops: l[uvl].uv = pt
    else:
        quer = n.startswith('e_latt')
        if eis:
            sk = min(0.5, 0.40 / ext); uo = R.uniform(0.53, max(0.531, 0.97 - sk * ext)); vo = R.uniform(0.03, max(0.031, 0.97 - sk * ext))
        elif quer:
            sk = 0.30 if (max(xs) - min(xs)) > 0.3 else 0.5; uo = R.uniform(0.02, 0.5 - 0.04 - 0.1); vo = R.uniform(0.02, max(0.021, 0.95 - sk * (max(xs) - min(xs))))
        elif n == 'e_platte':
            sk = min(0.30, 0.46 / (max(xs) - min(xs))); uo = 0.02; vo = 0.0  # U bleibt unter 0,5: rechts davon liegt das Eisen (breites Bogentor)
        elif n.startswith('e_pl') and n[4:].isdigit():
            i = int(n[4:]); sk = min(0.5, 0.050 / max(0.05, max(xs) - min(xs))); uo = 0.004 + (i % 8) * 0.0605; vo = R.uniform(0.0, 0.04)
        else:
            sk = 0.5; uo = R.uniform(0.02, max(0.021, 0.48 - sk * (max(xs) - min(xs)) - 0.01)); vo = 0.0
        x0, y0, z0 = min(xs), min(ys), min(zs)
        for f in bm.faces:
            nx, ny, nz = abs(f.normal.x), abs(f.normal.y), abs(f.normal.z)
            for l in f.loops:
                p = l.vert.co
                if ny >= nx and ny >= nz: a, b = p.x - x0, p.z - z0
                elif nx >= nz:            a, b = p.y - y0, p.z - z0
                else:                     a, b = p.x - x0, p.y - y0
                if eis: u, v = uo + sk * a, vo + sk * b
                elif quer: u, v = uo + sk * b, vo + 0.35 * a
                elif n == 'e_platte': u, v = uo + sk * a, 0.9 * p.z / 2.75
                else: u, v = uo + sk * a, vo + 0.9 * p.z / 2.75
                l[uvl].uv = (u, v)
    bm.to_mesh(me); bm.free()

def aufraeumen(ob, fern=False):
    """Unsichtbare Flaechen entfernen (Nagelbasis, Anlageflaechen)."""
    n = ob.name; bm = bmesh.new(); bm.from_mesh(ob.data)
    def weg(bed): bmesh.ops.delete(bm, geom=[f for f in bm.faces if bed(f.normal)], context='FACES')
    if n.startswith('nf_'): weg(lambda v: v.y > 0.9)
    elif n.startswith('nb_'): weg(lambda v: v.y < -0.9)
    elif fern and n.startswith('s_'): weg(lambda v: v.y > 0.9 or v.z < -0.9)
    elif n.startswith('s_band') or n in ('s_schloss', 's_blech', 's_buegel') : weg(lambda v: v.y > 0.9)
    elif n.startswith(('s_riegel', 's_fuehr', 's_knauf', 'e_latt')): weg(lambda v: v.y < -0.9)
    elif n == 'e_kern': weg(lambda v: abs(v.y) < 0.5)
    elif n.startswith('e_pl') or n == 'e_platte': weg(lambda v: v.z < -0.9)
    bm.to_mesh(ob.data); bm.free()

def einlesen(pfad, fern=False):
    """GLB laden, Teile aufraeumen, UV setzen, Material zuweisen, zu einem Netz vereinigen. Gibt (Netz, Dreiecke je Material)."""
    vor = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(pfad))
    neu = [o for o in bpy.data.objects if o not in vor and o.type == 'MESH']
    for o in neu:
        o.name = o.name.split('.')[0]
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        o.data = o.data.copy()
    for o in bpy.data.objects:
        if o not in vor and o.type != 'MESH': bpy.data.objects.remove(o)
    for o in neu:
        o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in neu:
        if o.name.startswith('Sketchfab'): continue
        aufraeumen(o, fern); uv_setzen(o)
        o.data.materials.clear(); o.data.materials.append(MAT['Eisen' if o.name.startswith(('s_', 'sd_', 'nf_', 'nb_')) else 'Eiche'])
    bpy.ops.object.select_all(action='DESELECT')
    for o in neu: o.select_set(True)
    bpy.context.view_layer.objects.active = neu[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in bpy.data.objects:
        if o not in vor and o is not ob and o.type == 'MESH': pass
    return ob

def dreiecke(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

info = {}
root = bpy.data.objects.new('Eichentuer', None); bpy.context.scene.collection.objects.link(root)
for nm, (B, H) in GROESSEN.items():
    emp = bpy.data.objects.new(nm, None); bpy.context.scene.collection.objects.link(emp); emp.parent = root
    for art, datei in (('Nah', nm.lower()), ('Fern', nm.lower() + '_fern')):
        ob = einlesen(roh / (datei + '.glb'), art == 'Fern'); ob.name = f'{nm}_{art}'; ob.data.name = f'{nm}_{art}'; ob.parent = emp
        ob.data.polygons.foreach_set('use_smooth', [False] * len(ob.data.polygons))
        bb = [ob.matrix_world @ __import__('mathutils').Vector(c) for c in ob.bound_box]
        info[ob.name] = dict(tris=dreiecke(ob), groesse=[round(max(v[i] for v in bb) - min(v[i] for v in bb), 3) for i in range(3)],
                             min=[round(min(v[i] for v in bb), 3) for i in range(3)])
    dp = bpy.data.objects.new(f'{nm}_Drehpunkt', None); dp.empty_display_type = 'ARROWS'; dp.location = (-B / 2, 0, 0)
    bpy.context.scene.collection.objects.link(dp); dp.parent = emp
bpy.ops.export_scene.gltf(filepath=str(aus / 'eichentuer.glb'), export_format='GLB', export_apply=False, export_cameras=False, export_lights=False)
(aus / 'info.json').write_text(json.dumps(info, indent=1), encoding='utf8')
print('INFO', json.dumps(info))

# ---------- Bogentor des Schmieds (nur zum Ansehen, eigene GLB) ----------
if (roh / 'tor.glb').exists():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    tor = einlesen(roh / 'tor.glb'); tor.name = 'Tor_beschlagen'; tor.data.name = 'Tor_beschlagen'
    tor.data.polygons.foreach_set('use_smooth', [False] * len(tor.data.polygons))
    bpy.ops.object.select_all(action='DESELECT'); tor.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(aus / 'tor_beschlagen.glb'), export_format='GLB', use_selection=True, export_apply=False)
    print('TOR', dreiecke(tor))
