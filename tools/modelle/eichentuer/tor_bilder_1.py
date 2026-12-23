"""ET-5: Bogentor des Schmieds in der Fassade, vor und nach dem Kauf der Verstaerkten Eichentuer (nur Blender mit -b, Cycles auf der CPU).
Aufruf: blender -b -P tor_bilder_1.py -- <bogentor.glb> <Bilderordner> <s1|s2> <vor|nach>
Je Aufruf drei Bilder: aussen (Fassade), aussen_nah (Tor), innen (Blick von hinten auf das Tor). 'nach' entfernt das alte Blatt aus Haustuer und die Naegel aus Nahdetails
(wie BogentorEinsetzen im Spiel) und setzt Tor_Nah auf die Huelle des alten Blatts."""
import sys; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
_a = sys.argv[sys.argv.index('--') + 1:]; torglb = Path(_a[0]); aus = Path(_a[1]); aus.mkdir(exist_ok=True); stufe, zustand = _a[2], _a[3]
DATEI = GLB / 'gebaeude' / 'neubau' / {'s1': 'schmied_s1_flach.glb', 's2': 'schmied_s2.glb'}[stufe]
s, cam = anfang(1400, 1000, 32); s.view_settings.exposure = 0.1
boden = stoff('Hofboden', (0.28, 0.255, 0.22), 0.95); flaeche(s, 'Strasse', (-4, -12, 0.3), (40, 24), (0, 0, 0), boden)
objs = laden(DATEI)
for o in objs:
    b = o.name.split('.')[0]
    if o.type == 'MESH' and (b in ('Leerstand', 'Geruest', 'FernDach', 'Grundausstattung') or b.startswith(('Bedienung_', 'Einrichtung_'))): o.hide_render = True
hs = next(o for o in objs if o.name == 'Haustuer')
if zustand == 'nach':
    n, m = kopie_ohne(hs, ['Schmied_Torholz', 'Schmied_Eiche', 'Eisen', 'Messing']); hs.hide_render = True
    nd = next(o for o in objs if o.name == 'Nahdetails'); kopie_ohne(nd, ['Messing'], m); nd.hide_render = True
    cx, cy, z0, hoehe = (m[0] + m[1]) / 2, (m[2] + m[3]) / 2, m[4], m[5] - m[4]
    t = laden(torglb); root = next(o for o in t if o.name.split('.')[0] == 'Bogentor')
    for o in t:
        if o.name.split('.')[0] == 'Tor_Fern': bpy.data.objects.remove(o)
    root.location = (cx, cy, z0); root.scale = ((m[1] - m[0]) / 2.22, 1.0, hoehe / 2.71)
    print('TOR_ORT', m)
licht(s, (-12, -16, 14), (-4, -5, 1.5), 4.2, 0.1, art='SUN')
licht(s, (4, -9, 3), (-4, -5, 1.5), 400, 4.0, (0.75, 0.84, 1.0))
bild(s, cam, aus / f'{stufe}_{zustand}_aussen.png', (-2.9, -13.5, 2.0), (-4.1, -5.2, 1.7), 40)
bild(s, cam, aus / f'{stufe}_{zustand}_aussen_nah.png', (-5.9, -9.5, 1.5), (-4.1, -5.2, 1.5), 40)
# innen: Sonne und Strassenlicht aus, Lampenlicht im Raum
for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
s.world.node_tree.nodes['Background'].inputs[1].default_value = 0.15
licht(s, (-3.2, -2.4, 3.3), (-4.1, -4.85, 1.2), 260, 3.0, (1, 0.85, 0.65))
licht(s, (-5.4, -2.6, 3.2), (-4.1, -4.85, 1.2), 140, 3.0, (1, 0.85, 0.65))
bild(s, cam, aus / f'{stufe}_{zustand}_innen.png', (-4.1, -1.2, 1.55), (-4.1, -4.85, 1.35), 24)
