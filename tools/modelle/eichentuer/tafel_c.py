"""Tafel 6: Spielentfernung (Zoom 25 aussen, Zoom 15 innen) ohne Pixel-Look und mit Pixel 2 und 3 (Aufloesung 1/2 bzw. 1/3, harte Pixel).
Aufruf: blender -b -P tafel_c.py -- <eichentuer.glb> <tor_beschlagen.glb> <Bilderordner> <tor|linie|innen> ..."""
import sys; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
_a = sys.argv[sys.argv.index('--') + 1:]; glb = Path(_a[0]); torglb = Path(_a[1]); aus = Path(_a[2]); aus.mkdir(exist_ok=True); modi = _a[3:]
S1 = GLB / 'gebaeude' / 'neubau' / 'schmied_s1_flach.glb'
def sonne(s, ziel):
    licht(s, (ziel[0] - 14, ziel[1] - 18, 20), ziel, 4.2, 0.1, art='SUN')
    licht(s, (ziel[0] + 6, ziel[1] - 12, 5), ziel, 600, 5.0, (0.75, 0.84, 1.0))
def tor(var):
    s, cam = anfang(1920, 1080, 24); s.view_settings.exposure = 0.1
    boden = stoff('Hofboden', (0.28, 0.255, 0.22), 0.95); flaeche(s, 'Strasse', (-4, -12, 0.3), (60, 40), (0, 0, 0), boden)
    objs = laden(S1)
    hs = next(o for o in objs if o.name == 'Haustuer'); ht = next(o for o in objs if o.name == 'Holztuer')
    if var == 'neu':
        n, m = kopie_ohne(hs, ['Schmied_Torholz', 'Schmied_Eiche', 'Eisen', 'Messing']); hs.hide_render = True
        nd = next(o for o in objs if o.name == 'Nahdetails'); kopie_ohne(nd, ['Messing', 'Eisen'], m); nd.hide_render = True
        r = next(o for o in laden(torglb) if o.name.startswith('Tor_beschlagen')); r.location = ((m[0] + m[1]) / 2, (m[2] + m[3]) / 2, m[4])
    sonne(s, (-4.1, -5.2, 1.5))
    spiel_kamera(s, cam, (-4.1, -5.2, 1.5), 25, 0)
    pixelbild(s, cam, str(aus / f't6_tor_{var}'))
def linie(var):
    """Fuenf Tueren nebeneinander (heute Holz, heute Eisen, neu Klein, Gross, Portal) wie von der Spielkamera gesehen; vor einer Wand."""
    s, cam = anfang(1920, 1080, 24); kulisse(s); sonne(s, (0, 0, 1))
    if var == 'neu':
        alte_tuer('Holztuer', -4.2); alte_tuer('Einrichtung_Eisentuer', -2.6)
        neue_tuer(glb, 'Klein', -0.9); neue_tuer(glb, 'Gross', 0.8); neue_tuer(glb, 'Portal', 2.8)
    spiel_kamera(s, cam, (-0.5, 0, 1.2), 7.0, 0)      # naeher als Zoom 25, nur zur Kontrolle der Lesbarkeit (Ausschnitt)
    pixelbild(s, cam, str(aus / f't6_linie_nah_{var}'))
    spiel_kamera(s, cam, (-0.5, 0, 1.2), 25, 0)
    pixelbild(s, cam, str(aus / f't6_linie_{var}'))
def innen(var):
    s, cam = anfang(1920, 1080, 30); s.view_settings.exposure = 0.3
    objs = laden(S1)
    nur_zeigen(objs, ['Raum_Werk', 'Ausbau_Raum_Werk', 'Esse', 'Glutbett'])
    ht = next(o for o in objs if o.name == 'Holztuer'); ht.hide_render = True
    if var == 'alt':
        o = bpy.data.objects.new('Holztuer_alt', ht.data); s.collection.objects.link(o); o.matrix_world = ht.matrix_world
    else:
        n, m = kopie_ohne(ht, ['Schmied_Torholz', 'Eisen'])
        t = neue_tuer(glb, 'Gross', (m[0] + m[1]) / 2, (m[2] + m[3]) / 2, 0.0, skala=((m[1] - m[0]) / 1.10, 1.0, (m[5] - m[4]) / 2.30)); t.location.z = m[4]
    licht(s, (-3.5, -2.0, 6), (-5.0, 0.0, 1.0), 3.0, 0.15, art='SUN'); licht(s, (-5.0, -1.0, 3.2), (-5.0, 1.0, 0.0), 700, 3.0, (1, 0.85, 0.65))
    spiel_kamera(s, cam, (-5.06, 1.2, 1.2), 15, 0)
    pixelbild(s, cam, str(aus / f't6_innen_{var}'))
for m in modi:
    if m == 'tor': tor('alt'); tor('neu')
    if m == 'linie': linie('neu')
    if m == 'innen': innen('alt'); innen('neu')
