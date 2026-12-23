"""Sichtprüfung Beinverband (CPU, Cycles), ohne Godot. Der Verband trägt wie im Spiel die Gewichte des nächsten Trägerdreiecks.
blender -b --factory-startup -t 6 -P sicht_wickel.py -- <figuren-ordner> <verband-ordner> <bahn.png> <aus-präfix> <stadt|probe> <l|r> <clip|-> <zeit 0..1> <blick: vorn|aussen|hinten|weit> [stoff]
stoff: Träger als Beinling (graublaues Tuch) statt Haut zeigen.
"""
import sys, math
from pathlib import Path
import bpy, numpy as np
from mathutils import Vector, geometry
from mathutils.bvhtree import BVHTree
bpy.context.preferences.filepaths.save_version = 0
a = sys.argv[sys.argv.index('--') + 1:]
FIG, VB, BAHN, AUS, RIG, S, CLIP, ZEIT, BLICK = Path(a[0]), Path(a[1]), a[2], a[3], a[4], a[5], a[6], float(a[7]), a[8]
STOFF = len(a) > 9
probe = RIG == 'probe'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(FIG / ('probe/passant_probe.glb' if probe else 'koerper/m_m1.glb')))
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); sc = bpy.context.scene
traeger = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith('Nah_cotte' if probe else 'Tripo_mensch_Koerper'))
for o in bpy.data.objects:
    if o.type == 'MESH' and o != traeger and not (probe and o.name.startswith('Fuss_halb')): o.hide_render = True
if not probe:                                   # Beinling der Stadt: Haut + 2 mm
    n = np.array([v.normal[:] for v in traeger.data.vertices]); x = np.array([v.co[:] for v in traeger.data.vertices])
    traeger.data.vertices.foreach_set('co', (x + n * .002).ravel()); traeger.data.update()
alt = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=str(VB / f'verband_{RIG}.glb'))
teil = [o for o in bpy.data.objects if o not in alt and o.type == 'MESH' and o.name.startswith('leinen_' + S)][0]
for o in bpy.data.objects:
    if o not in alt and o != teil: o.hide_render = True
unter = {('stadt', 'l'): 'calf_l', ('stadt', 'r'): 'calf_r', ('probe', 'l'): 'LeftLowerLeg', ('probe', 'r'): 'RightLowerLeg'}[RIG, S]
if probe:   # wie im Spiel (Stadtansicht.Versehrung.cs, WadeTeilen): lange Wadendreiecke quer teilen, Zwischenringe fest an den Unterschenkel
    import bmesh
    bm = bmesh.new(); bm.from_mesh(traeger.data); dl = bm.verts.layers.deform.active; gi = traeger.vertex_groups[unter].index
    kn = arm.data.bones[unter]; zu = traeger.matrix_world.inverted() @ arm.matrix_world; kopf = zu @ kn.head_local
    fussk = zu @ arm.data.bones[{'l': 'LeftFoot', 'r': 'RightFoot'}[S]].head_local; ax = fussk - kopf; L = ax.length; ax.normalize()
    alt_v = set(bm.verts); wade = [f for f in bm.faces if min(v[dl].get(gi, 0) for v in f.verts) > .2 and max((v.co - kopf).dot(ax) for v in f.verts) > .5 * L]
    print('Wadendreiecke', len(wade))
    for t in (.12, .22, .34, .46, .58, .70, .82):
        geo = set(wade)
        for f in wade: geo |= set(f.edges) | set(f.verts)
        r = bmesh.ops.bisect_plane(bm, geom=list(geo), plane_co=kopf + ax * L * t, plane_no=ax, dist=1e-6); wade = [g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)]
    for v in bm.verts:
        if v in alt_v: continue
        t = min(max(((v.co - kopf).dot(ax) / L - .05) / .22, 0), 1); w = max(v[dl].get(gi, 0), t * t * (3 - 2 * t)); r = 1 - v[dl].get(gi, 0)
        for k in list(v[dl].keys()):
            if k != gi: v[dl][k] *= (1 - w) / max(r, 1e-6)
        v[dl][gi] = w
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(traeger.data); bm.free(); traeger.data.update()
me = traeger.data; me.calc_loop_triangles(); gi = traeger.vertex_groups[unter].index
gew = [{g.group: g.weight for g in v.groups} for v in me.vertices]
tris = [t.vertices[:] for t in me.loop_triangles if max(gew[i].get(gi, 0) for i in t.vertices) > .2]
baum = BVHTree.FromPolygons([v.co for v in me.vertices], tris)
hin = traeger.matrix_world.inverted() @ teil.matrix_world
gruppen = {}
for v in teil.data.vertices:
    p, _, t, _ = baum.find_nearest(hin @ v.co); ecken = [me.vertices[i].co for i in tris[t]]
    w = geometry.barycentric_transform(p, *ecken, Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
    for i, b in zip(tris[t], w):
        for g, h in gew[i].items():
            nm = traeger.vertex_groups[g].name
            gr = gruppen.get(nm) or gruppen.setdefault(nm, teil.vertex_groups.new(name=nm)); gr.add([v.index], max(b, 0) * h, 'ADD')
m = teil.modifiers.new('S', 'ARMATURE'); m.object = arm


def stoff(name, bild=None, farbe=None):
    mat = bpy.data.materials.new(name); mat.use_nodes = True
    b = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .95
    if bild:
        t = mat.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(bild); mat.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    else: b.inputs['Base Color'].default_value = farbe
    return mat


teil.data.materials.clear(); teil.data.materials.append(stoff('bahn', BAHN))
if STOFF:
    traeger.data.materials.clear(); traeger.data.materials.append(stoff('hose', farbe=(.10, .12, .15, 1)))
    for p in traeger.data.polygons: p.material_index = 0
if CLIP != '-':
    akt = bpy.data.actions.get(CLIP) or next(x for x in bpy.data.actions if x.name.startswith(CLIP))
    arm.animation_data_create(); arm.animation_data.action = akt
    if hasattr(arm.animation_data, 'action_slot') and akt.slots: arm.animation_data.action_slot = akt.slots[0]
    f = akt.frame_range[0] + ZEIT * (akt.frame_range[1] - akt.frame_range[0]); sc.frame_set(int(f), subframe=f - int(f))
else: arm.data.pose_position = 'REST'
bpy.context.view_layer.update()
ev = teil.evaluated_get(bpy.context.evaluated_depsgraph_get()); em = ev.to_mesh()
P = np.array([(ev.matrix_world @ v.co)[:] for v in em.vertices]); ziel = Vector((P.min(0) + P.max(0)) / 2)
vz = 1 if S == 'l' else -1
rich, ab = {'vorn': (Vector((.45 * vz, -1, .1)), .62), 'aussen': (Vector((1 * vz, -.35, .1)), .62), 'hinten': (Vector((.4 * vz, 1, .12)), .62), 'weit': (Vector((.75 * vz, -1, .2)), 2.4)}[BLICK]
cam = bpy.data.objects.new('K', bpy.data.cameras.new('K')); sc.collection.objects.link(cam); cam.data.lens = 85
cam.location = ziel + rich.normalized() * ab; cam.rotation_euler = (ziel - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.camera = cam
li = bpy.data.objects.new('L', bpy.data.lights.new('L', 'SUN')); sc.collection.objects.link(li); li.rotation_euler = (math.radians(50), 0, math.radians(35)); li.data.energy = 3.2
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.35, .35, .38, 1)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 32; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = sc.render.resolution_y = 640; sc.render.filepath = AUS; bpy.ops.render.render(write_still=True); print('gerendert', AUS)
