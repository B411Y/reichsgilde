"""Tafeln 1 bis 3: Tueren allein (gleiche Kamera, gleiches Licht). Aufruf: blender -b -P tafel_a.py -- <eichentuer.glb> <Bilderordner>"""
import sys; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
glb = Path(sys.argv[-2]); aus = Path(sys.argv[-1]); aus.mkdir(exist_ok=True)
s, cam = anfang(1400, 1000, 28); standardlicht(s, (0, 0, 1.2)); kulisse(s)
# Tafel 1: heutige Holztuer, heutige Eisentuer, neue Eichentuer (Klein), nah und von vorn
alte_tuer('Holztuer', -1.3).location.y = 0.0
alte_tuer('Einrichtung_Eisentuer', 0.0)
neue_tuer(glb, 'Klein', 1.3)
bild(s, cam, aus / 't1_vorn.png', (0, -6.0, 1.25), (0, 0, 1.08), 50)
# Tafel 2: nur die neue Tuer, schraeg, Rueckseite und Details
for o in list(bpy.data.objects):
    if o.name.startswith(('Holztuer_neu', 'Einrichtung_Eisentuer_neu')): bpy.data.objects.remove(o)
for o in list(bpy.data.objects):
    if o.name.split('.')[0] in ('Eichentuer', 'Klein', 'Klein_Nah', 'Klein_Drehpunkt'): o.hide_render = True
t = neue_tuer(glb, 'Klein', 0.0, rot=0.0)
t.rotation_euler = (0, 0, math.radians(-32))
bild(s, cam, aus / 't2_schraeg.png', (0.4, -5.2, 1.5), (0, 0, 1.05), 55)
t.rotation_euler = (0, 0, math.radians(180 + 28))
bild(s, cam, aus / 't2_rueck.png', (0.4, -5.2, 1.5), (0, 0, 1.05), 55)
t.rotation_euler = (0, 0, 0)
s.render.resolution_x, s.render.resolution_y = 1000, 1000
B, H = 0.90, 2.07; lx = B / 2 - 0.049 - 0.075 - 0.012
bild(s, cam, aus / 't2_schloss.png', (lx + 0.55, -1.15, 1.35), (lx, -0.05, 0.98), 70)
bild(s, cam, aus / 't2_band.png', (-0.75, -1.1, 0.85), (-0.12, -0.04, 0.34), 70)
t.rotation_euler = (0, 0, math.radians(180))
bild(s, cam, aus / 't2_rueck_detail.png', (0.55, -1.2, 1.2), (0.05, 0.03, 0.95), 70)
# Tafel 3: drei Groessen und eine Figur von 1,75 m
for o in list(bpy.data.objects):
    if o.name.split('.')[0] in ('Eichentuer', 'Klein', 'Klein_Nah', 'Klein_Drehpunkt') : o.hide_render = True
s.render.resolution_x, s.render.resolution_y = 1500, 900
neue_tuer(glb, 'Klein', -1.35); neue_tuer(glb, 'Gross', 0.25); neue_tuer(glb, 'Portal', 2.15)
figur(s, -2.65, -0.15)
bild(s, cam, aus / 't3_groessen.png', (-0.1, -8.8, 1.45), (-0.1, 0, 1.25), 45)
