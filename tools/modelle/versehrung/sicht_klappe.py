"""Sichtprüfung Augenklappe an den Porträtköpfen (CPU, Cycles). blender -b --factory-startup -t 6 -P sicht_klappe.py -- <figuren-ordner> <klappen-ordner> <leder.png> <aus-ordner> <kopf,kopf,…> [l|r]
Je Kopf vier Ansichten: vorn schräg (Klappenseite), vorn, Profil Klappenseite, andere Seite hinten schräg."""
import sys, math
from pathlib import Path
import bpy
from mathutils import Vector
bpy.context.preferences.filepaths.save_version = 0
a = sys.argv[sys.argv.index('--') + 1:]; FIG, KL, LEDER, AUS, NAMEN = Path(a[0]), Path(a[1]), a[2], Path(a[3]), a[4].split(',')
S = a[5] if len(a) > 5 else 'l'; vz = 1 if S == 'l' else -1
for name in NAMEN:
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=str(FIG / f'koepfe/{name}/{name}_kopf_v6.glb')); alt = set(bpy.data.objects)
    for o in alt:
        if o.type == 'ARMATURE': o.data.pose_position = 'REST'
    bpy.ops.import_scene.gltf(filepath=str(KL / 'klappe_mensch.glb'))
    mat = bpy.data.materials.new('leder'); mat.use_nodes = True; b = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .72
    t = mat.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(LEDER); mat.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    for o in bpy.data.objects:
        if o in alt or o.type != 'MESH': continue
        if o.name not in (f'schale_{S}_{name}', f'riemen_{S}_{name}'): o.hide_render = True
        else: o.data.materials.clear(); o.data.materials.append(mat)
    cam = bpy.data.objects.new('K', bpy.data.cameras.new('K')); sc.collection.objects.link(cam); cam.data.lens = 85; sc.camera = cam
    li = bpy.data.objects.new('L', bpy.data.lights.new('L', 'SUN')); sc.collection.objects.link(li); li.data.energy = 3
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.4, .4, .43, 1)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 400
    ziel = Vector((0, -.15, .25))
    for i, r in enumerate([(.75 * vz, -1, .1), (0, -1, .03), (1 * vz, -.12, .1), (-1 * vz, .55, .25)]):
        r = Vector(r).normalized(); cam.location = ziel + r * 8.2; cam.rotation_euler = (ziel - cam.location).to_track_quat('-Z', 'Y').to_euler()
        li.rotation_euler = (r + Vector((.4, 0, .7))).to_track_quat('Z', 'Y').to_euler(); sc.render.filepath = str(AUS / f'{name}_{S}_{i}.png'); bpy.ops.render.render(write_still=True)
    print('gerendert', name)
