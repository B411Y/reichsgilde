"""Gemeinsame Szene fuer die Tafeln: Cycles auf der CPU, gleiche Kamera und gleiches Licht fuer alle Bilder."""
import bpy, math, sys
from mathutils import Vector, Matrix
from pathlib import Path
GLB = Path(r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\game\assets\modelle')
def anfang(breite=900, hoehe=1200, proben=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = proben
    s.cycles.use_denoising = True; s.cycles.denoiser = 'OPENIMAGEDENOISE'; s.cycles.denoising_use_gpu = False
    s.cycles.max_bounces = 4; s.render.threads_mode = 'FIXED'; s.render.threads = 6
    s.render.resolution_x = breite; s.render.resolution_y = hoehe; s.render.resolution_percentage = 100
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'
    s.world = bpy.data.worlds.new('Luft'); s.world.use_nodes = True
    s.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.50, 0.60, 1)
    s.world.node_tree.nodes['Background'].inputs[1].default_value = 0.8
    cam = bpy.data.objects.new('Kamera', bpy.data.cameras.new('K')); s.collection.objects.link(cam); s.camera = cam
    return s, cam
def neu(s, n, d):
    o = bpy.data.objects.new(n, d); s.collection.objects.link(o); return o
def blick(o, p, t):
    o.location = p; o.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
def licht(s, p, t, wert, groesse, farbe=(1, 0.82, 0.62), art='AREA'):
    o = neu(s, 'Licht', bpy.data.lights.new('L', art)); o.data.energy = wert; o.data.color = farbe
    if art == 'AREA': o.data.shape = 'DISK'; o.data.size = groesse
    else: o.data.angle = groesse
    blick(o, p, t); return o
def standardlicht(s, mitte=(0, 0, 1.0), seite=1.0):
    """Sonne schraeg von vorn links oben (Tiefe vor der Tuer ist -y), dazu weiches Fuelllicht."""
    licht(s, (mitte[0] - 5 * seite, mitte[1] - 6, mitte[2] + 5), mitte, 3.4, 0.12, art='SUN')
    licht(s, (mitte[0] + 2.0, mitte[1] - 3.5, mitte[2] + 0.5), mitte, 120, 3.0, (0.75, 0.84, 1.0))
def bild(s, cam, pfad, p, t, linse=60, clip=0.02):
    blick(cam, p, t); cam.data.lens = linse; cam.data.clip_start = clip; cam.data.type = 'PERSP'
    s.render.filepath = str(pfad); bpy.ops.render.render(write_still=True)
def laden(pfad):
    vor = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=str(pfad))
    return [o for o in bpy.data.objects if o not in vor]
def ausblenden_alle_ausser(objs, behalten):
    for o in objs:
        o.hide_render = o.name.split('.')[0] not in behalten and o.type == 'MESH'
def bbox(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(v[i] for v in bb) for i in range(3)], [max(v[i] for v in bb) for i in range(3)]
def alte_tuer(name, ziel_x=0.0, spiegeln=False):
    """Holztuer bzw. Einrichtung_Eisentuer aus schmied_innen.glb: Netz kopieren, Ursprung unten Mitte, duenne Achse = y."""
    objs = laden(GLB / 'innen' / 'schmied_innen.glb')
    src = next(o for o in objs if o.name.split('.')[0] == name and o.type == 'MESH')
    me = src.data.copy(); o = bpy.data.objects.new(name + '_neu', me); bpy.context.scene.collection.objects.link(o)
    o.matrix_world = src.matrix_world.copy()
    for x in objs: x.hide_render = True; x.hide_viewport = True
    lo, hi = bbox(o); dx, dy = hi[0] - lo[0], hi[1] - lo[1]
    mw = o.matrix_world.copy(); me.transform(mw); o.matrix_world = Matrix.Identity(4)
    c = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))
    me.transform(Matrix.Translation(-c))
    if dx < dy: me.transform(Matrix.Rotation(math.radians(90), 4, 'Z'))
    if spiegeln: me.transform(Matrix.Rotation(math.pi, 4, 'Z'))
    o.location = (ziel_x, 0, 0)
    return o

def stoff(name, farbe, rau=0.9):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*farbe, 1); b.inputs['Roughness'].default_value = rau
    return m
def flaeche(s, n, mitte, groesse, drehung, m):
    bpy.ops.mesh.primitive_plane_add(size=1, location=mitte, rotation=drehung)
    o = bpy.context.active_object; o.name = n; o.scale = (groesse[0], groesse[1], 1); o.data.materials.append(m); return o
def kulisse(s, y_wand=0.25, breite=24):
    w = stoff('Putz', (0.42, 0.395, 0.35)); b = stoff('Boden', (0.30, 0.275, 0.24))
    flaeche(s, 'Wand', (0, y_wand, 2.5), (breite, 5), (math.pi / 2, 0, 0), w)
    flaeche(s, 'Boden', (0, -5, 0), (breite, 14), (0, 0, 0), b)
def neue_tuer(glb, gr, x, y=0.0, rot=0.0, fern=False, skala=(1, 1, 1)):
    """Eine Groesse aus eichentuer.glb als frische Kopie an Ort und Stelle."""
    objs = laden(glb)
    art = 'Fern' if fern else 'Nah'
    behalte = []
    root = next(o for o in objs if o.name.split('.')[0] == 'Eichentuer')
    for o in objs:
        b = o.name.split('.')[0]
        if o.type == 'MESH' and b != f'{gr}_{art}': bpy.data.objects.remove(o)
        elif o.type != 'MESH' and b not in ('Eichentuer', gr, gr + '_Drehpunkt'): bpy.data.objects.remove(o)
    root.rotation_mode = 'XYZ'; root.location = (x, y, 0); root.rotation_euler = (0, 0, rot); root.scale = skala
    return root
def figur(s, x, y, hoehe=1.75, farbe=(0.55, 0.57, 0.52)):
    m = stoff('Figur', farbe, 0.8); k = hoehe / 1.75
    def zyl(r, h, p):
        bpy.ops.mesh.primitive_cylinder_add(radius=r * k, depth=h * k, location=(x + p[0], y + p[1], p[2] * k)); o = bpy.context.active_object; o.data.materials.append(m); return o
    zyl(0.075, 0.82, (-0.09, 0, 0.41)); zyl(0.075, 0.82, (0.09, 0, 0.41))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, 1.14 * k)); o = bpy.context.active_object; o.scale = (0.40 * k, 0.22 * k, 0.62 * k); o.data.materials.append(m)
    zyl(0.05, 0.62, (-0.25, 0, 1.12)); zyl(0.05, 0.62, (0.25, 0, 1.12))
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.115 * k, location=(x, y, 1.64 * k)); o = bpy.context.active_object; o.data.materials.append(m)

import bmesh
def kopie_ohne(o, namen, box=None):
    """Netzkopie in Weltlage ohne die Flaechen der genannten Materialien; gibt (Objekt, (x0,x1,y0,y1,z0,z1) der entfernten Flaechen)."""
    me = o.data.copy(); me.transform(o.matrix_world)
    n = bpy.data.objects.new(o.name + '_ohne', me); bpy.context.scene.collection.objects.link(n)
    bm = bmesh.new(); bm.from_mesh(me)
    def drin(f):
        if box is None: return True
        c = f.calc_center_median(); return box[0] - .05 <= c.x <= box[1] + .05 and box[2] - .2 <= c.y <= box[3] + .2 and box[4] - .05 <= c.z <= box[5] + .1
    weg = [f for f in bm.faces if me.materials[f.material_index].name.split('.')[0] in namen and drin(f)]
    xs = [v.co.x for f in weg for v in f.verts]; ys = [v.co.y for f in weg for v in f.verts]; zs = [v.co.z for f in weg for v in f.verts]
    bmesh.ops.delete(bm, geom=weg, context='FACES'); bm.to_mesh(me); bm.free()
    return n, ((min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)) if xs else None)
def nur_zeigen(objs, zeigen):
    for o in objs:
        if o.type == 'MESH': o.hide_render = o.name.split('.')[0] not in zeigen
def spiel_kamera(s, cam, ziel, zoom, yaw_grad=0.0, neigung=40.0, breite=1920, hoehe=1080):
    """Wie die Spielkamera: senkrechte Projektion, Zoom = sichtbare Hoehe in m, 40 Grad schraeg von oben."""
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = zoom * breite / hoehe; cam.data.clip_start = 0.1; cam.data.clip_end = 400
    y, n = math.radians(yaw_grad), math.radians(neigung)
    d = Vector((math.sin(y) * math.cos(n), math.cos(y) * math.cos(n), -math.sin(n)))
    cam.location = Vector(ziel) - d * 120
    cam.rotation_euler = (-d).to_track_quat('Z', 'Y').to_euler() if False else d.to_track_quat('-Z', 'Y').to_euler()
def pixelbild(s, cam, pfad_ohne_endung, faktoren=((1, 'aus'), (2, 'p2'), (3, 'p3')), breite=1920, hoehe=1080):
    s.render.filter_size = 0.5
    for f, nm in faktoren:
        s.render.resolution_x, s.render.resolution_y = breite // f, hoehe // f
        s.render.filepath = f'{pfad_ohne_endung}_{nm}.png'; bpy.ops.render.render(write_still=True)
