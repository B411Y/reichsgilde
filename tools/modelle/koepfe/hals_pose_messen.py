# Misst den Halsübergang einer Körper-GLB unter Kopfbewegung (nur Messung, ändert nichts).
# Aufruf: blender -b -P hals_pose_messen.py -- <koerper.glb> [<pose> ...]     Posen wie hals_render.py
# Je Pose: Dreiecke von Kopf und Rumpf im Band um den Halsrand, deren Flächennormale gegenüber der Ruhelage
# (mit dem Kopf mitgedreht gerechnet) um mehr als 60° kippt oder deren Fläche auf unter 20 % fällt; dazu der
# größte Abstand gemeinsamer Randecken. Zu jedem Fund: Lage, Material, Gewichte der drei Ecken.
import bpy, sys, math, mathutils
a = sys.argv[sys.argv.index('--') + 1:]
datei, posen = a[0], (a[1:] or ['dreh60', 'dreh-60', 'nick25', 'nick-20'])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=datei)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
arm.animation_data_clear()
for pb in arm.pose.bones:
    pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
namen = {b.name.lower(): b for b in arm.pose.bones}
hals = [b for n, b in namen.items() if n.startswith('neck')]
kopfk = [b for n, b in namen.items() if n == 'head']


def pose_setzen(dreh, nick):
    for b in hals + kopfk:
        b.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    for b, anteil in [(b, 0.4 / max(len(hals), 1)) for b in hals] + [(b, 0.6) for b in kopfk[:1]]:
        welt = mathutils.Euler((math.radians(nick * anteil), 0, math.radians(dreh * anteil)), 'XYZ').to_matrix()
        m = (arm.matrix_world @ b.matrix).to_3x3()
        b.rotation_quaternion = (m.inverted() @ welt @ m).to_quaternion() @ b.rotation_quaternion
        bpy.context.view_layer.update()


kopf = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('_Kopf')][0]
rumpf = [o for o in bpy.data.objects if o.type == 'MESH' and (o.name.endswith('_N7D') or o.data.name.endswith('_N7D') or 'N7D' in o.name)][0]
for o in (kopf, rumpf):
    if o.data.shape_keys:
        for k in o.data.shape_keys.key_blocks: k.value = 0.0


def lage(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    return [o.matrix_world @ v.co for v in me.vertices]


pose_setzen(0, 0)
ruhe = {o.name: lage(o) for o in (kopf, rumpf)}
zmin = min(v.z for v in ruhe[kopf.name]); kh = max(v.z for v in ruhe[kopf.name]) - zmin
# gemeinsame Randecken (Ruhe)
kd = mathutils.kdtree.KDTree(len(ruhe[rumpf.name]))
for i, v in enumerate(ruhe[rumpf.name]): kd.insert(v, i)
kd.balance()
paare = []
for i, v in enumerate(ruhe[kopf.name]):
    co, j, d = kd.find(v)
    if d < 1e-5: paare.append((i, j))
randz = [ruhe[kopf.name][i].z for i, _ in paare]
print(f'RAND {len(paare)} gemeinsame Ecken, z {min(randz):.3f}..{max(randz):.3f}, Kopfhöhe {kh:.3f}', flush=True)


def gewichte(o, vi):
    return ', '.join(f'{o.vertex_groups[g.group].name} {g.weight:.2f}' for g in sorted(o.data.vertices[vi].groups, key=lambda g: -g.weight) if g.weight > 0.01)


def fn(p, t):
    return (p[t[1]] - p[t[0]]).cross(p[t[2]] - p[t[0]])


for pose in posen:
    dreh = float(pose[4:]) if pose.startswith('dreh') else 0.0
    nick = float(pose[4:]) if pose.startswith('nick') else 0.0
    pose_setzen(dreh, nick)
    jetzt = {o.name: lage(o) for o in (kopf, rumpf)}
    spalt = max((jetzt[kopf.name][i] - jetzt[rumpf.name][j]).length for i, j in paare)
    print(f'POSE {pose}: größter Abstand gemeinsamer Randecken {spalt * 1000:.3f} mm', flush=True)
    for o in (kopf, rumpf):
        p0, p1 = ruhe[o.name], jetzt[o.name]
        o.data.calc_loop_triangles()
        funde = 0
        for lt in o.data.loop_triangles:
            t = lt.vertices
            if not all(min(randz) - 0.25 * kh < p0[i].z < max(randz) + 0.25 * kh for i in t): continue
            n0, n1 = fn(p0, t), fn(p1, t)
            if n0.length < 1e-12: continue
            # Vergleich mit der mittleren Drehung der drei Ecken: grob über die Gesamtdrehung des Halses
            best = -1.0
            for anteil in (0.0, 0.2, 0.4, 0.7, 1.0):
                r = mathutils.Euler((math.radians(nick * anteil), 0, math.radians(dreh * anteil)), 'XYZ').to_matrix()
                best = max(best, (r @ n0).normalized().dot(n1.normalized()) if n1.length > 1e-12 else -1)
            verh = n1.length / n0.length
            if best < 0.5 or verh < 0.2:
                funde += 1
                m = (p0[t[0]] + p0[t[1]] + p0[t[2]]) / 3
                mat = o.data.materials[lt.material_index].name
                print(f'  {o.name} [{mat}] Dreieck {tuple(t)} bei ({m.x:.3f}, {m.y:.3f}, {m.z:.3f}) Fläche {n0.length * 5e5:.2f} mm², Winkel {math.degrees(math.acos(max(-1, min(1, best)))):.0f}°, Flächenverhältnis {verh:.2f}')
                for i in t: print(f'      Ecke {i}: {gewichte(o, i)}')
        print(f'  {o.name}: {funde} auffällige Dreiecke', flush=True)
print('FERTIG', flush=True)
