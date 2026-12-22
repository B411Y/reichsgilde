"""Tafel 4: Tuer im Tuerstock der Schmiede (Stufe 1, Zarge 0,30 m tief) und der Tischlerei; Tafel 5: Bogentor des Schmieds.
Aufruf: blender -b -P tafel_b.py -- <eichentuer.glb> <tor_beschlagen.glb> <Bilderordner>"""
import sys, bmesh; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
_a = sys.argv[sys.argv.index('--') + 1:]; glb = Path(_a[0]); torglb = Path(_a[1]); aus = Path(_a[2]); aus.mkdir(exist_ok=True)
S1 = GLB / 'gebaeude' / 'neubau' / 'schmied_s1_flach.glb'; TI = GLB / 'innen' / 'tischler_innen.glb'

def nur_zeigen(objs, zeigen):
    for o in objs:
        if o.type == 'MESH': o.hide_render = o.name.split('.')[0] not in zeigen
def raumlicht(s, mitte, stark=1.0):
    licht(s, (mitte[0] + 1.5, mitte[1] - 2.0, mitte[2] + 4.5), mitte, 2.6 * stark, 0.15, art='SUN')
    licht(s, (mitte[0], mitte[1], mitte[2] + 2.5), (mitte[0], mitte[1], 0), 900 * stark, 3.0, (1, 0.85, 0.65))

modus = sys.argv[sys.argv.index('--') + 1] if False else None
def schmied_innen(variante, name):
    s, cam = anfang(1400, 1000, 36); s.view_settings.exposure = 0.3
    objs = laden(S1)
    nur_zeigen(objs, ['Raum_Werk', 'Ausbau_Raum_Werk', 'Esse', 'Glutbett', 'Holztuer'])
    ht = next(o for o in objs if o.name == 'Holztuer')
    nur_zeigen(objs, ['Raum_Werk', 'Ausbau_Raum_Werk', 'Esse', 'Glutbett'])
    ht.hide_render = True
    if variante == 'alt':
        o = bpy.data.objects.new('Holztuer_alt', ht.data); s.collection.objects.link(o); o.matrix_world = ht.matrix_world
    else:
        n, m = kopie_ohne(ht, ['Schmied_Torholz', 'Eisen'])
        bx0, bx1, by0, by1, bz0, bz1 = m
        t = neue_tuer(glb, 'Gross', (bx0 + bx1) / 2, (by0 + by1) / 2, 0.0, skala=((bx1 - bx0) / 1.10, 1.0, (bz1 - bz0) / 2.30))
        t.location.z = bz0
        print('BLATT', m)
    raumlicht(s, (-5.0, 0.0, 1.5), 1.0)
    bild(s, cam, aus / f'{name}.png', (-5.0, -2.8, 1.55), (-5.06, 2.0, 1.15), 28)
def tischler_innen(variante, name, bildname):
    s, cam = anfang(1400, 1000, 28); s.view_settings.exposure = -0.7
    objs = laden(TI)
    nur_zeigen(objs, ['Raum_Werk', 'Einrichtung_Loeschfass', 'Einrichtung_Leimzwingen', 'Holztuer', 'Einrichtung_Eisentuer', 'Stufe1', 'Bedienung_Personal_Buch'])
    for o in objs:
        if o.name in ('Holztuer', 'Einrichtung_Eisentuer') and variante != 'alt_holz': o.hide_render = True
        if o.name == 'Einrichtung_Eisentuer' and variante == 'alt_holz': o.hide_render = True
    if variante == 'neu':
        neue_tuer(glb, 'Klein', -2.0, -3.56, math.pi)
    raumlicht(s, (0, 0, 1.5), 1.1)
    bild(s, cam, aus / f'{name}.png', (-0.2, 0.2, 1.5), (-2.0, -3.55, 1.05), 28)
def tor(variante, name):
    s, cam = anfang(1400, 1000, 40); s.view_settings.exposure = 0.1
    boden = stoff('Hofboden', (0.28, 0.255, 0.22), 0.95); flaeche(s, 'Strasse', (-4, -12, 0.3), (40, 24), (0, 0, 0), boden)
    objs = laden(S1)
    for o in objs:
        if o.type == 'MESH' and o.name.split('.')[0] in ('Raum_Werk', 'Raum_Lager', 'Esse', 'Rauchfang', 'Schlot', 'Fahne', 'Dach', 'Ausbau_Raum_Werk', 'Ausbau_Raum_Lager', 'Decke_Lager', 'Decke_Werk', 'Glutbett'): pass
    hs = next(o for o in objs if o.name == 'Haustuer')
    if variante == 'neu':
        n, m = kopie_ohne(hs, ['Schmied_Torholz', 'Schmied_Eiche', 'Eisen', 'Messing'])
        hs.hide_render = True
        nd = next(o for o in objs if o.name == 'Nahdetails'); kopie_ohne(nd, ['Messing', 'Eisen'], m); nd.hide_render = True
        cx, cy, z0 = (m[0] + m[1]) / 2, (m[2] + m[3]) / 2, m[4]
        t = laden(torglb); r = next(o for o in t if o.name.startswith('Tor_beschlagen'))
        r.location = (cx, cy, z0); print('TOR_ORT', m)
    licht(s, (-12, -16, 14), (-4, -5, 1.5), 4.2, 0.1, art='SUN')
    licht(s, (4, -9, 3), (-4, -5, 1.5), 400, 4.0, (0.75, 0.84, 1.0))
    bild(s, cam, aus / f'{name}.png', (-2.9, -13.5, 2.0), (-4.1, -5.2, 1.7), 40)
    bild(s, cam, aus / f'{name}_nah.png', (-5.9, -9.5, 1.5), (-4.1, -5.2, 1.5), 40)

if __name__ == '__main__':
    arg = _a[3:]
    if 'sw' in arg:
        schmied_innen('alt', 't4_schmied_alt'); schmied_innen('neu', 't4_schmied_neu')
    if 'torneu' in arg:
        tor('neu', 't5_tor_neu')
    if 'tor' in arg:
        tor('alt', 't5_tor_alt'); tor('neu', 't5_tor_neu')
    if 'ti' in arg:
        tischler_innen('alt_holz', 't4_tischler_alt', ''); tischler_innen('neu', 't4_tischler_neu', '')
