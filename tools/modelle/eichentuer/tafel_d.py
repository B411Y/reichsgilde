"""Vorderansicht der Klein-Tuer mit durchsichtigem Hintergrund (Grundlage fuer die Symbol-Skizze). Aufruf: blender -b -P tafel_d.py -- <eichentuer.glb> <Ausgabe.png>"""
import sys; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
_a = sys.argv[sys.argv.index('--') + 1:]
s, cam = anfang(520, 1100, 32); s.render.film_transparent = True; s.render.filter_size = 1.0
neue_tuer(Path(_a[0]), 'Klein', 0.0)
licht(s, (-3, -6, 5), (0, 0, 1), 3.4, 0.2, art='SUN'); licht(s, (2, -4, 1), (0, 0, 1), 140, 3.0, (0.8, 0.86, 1.0))
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.2; blick(cam, (0, -6, 1.04), (0, 0, 1.04)); s.render.filepath = _a[1]
bpy.ops.render.render(write_still=True)
