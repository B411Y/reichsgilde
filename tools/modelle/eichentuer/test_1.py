import sys; sys.path.insert(0, r'D:\00_Projekte\Reichsgilde\rg\tuer_beschlagen\tools\modelle\eichentuer')
from szene import *
aus = Path(sys.argv[-1]); aus.mkdir(exist_ok=True)
s, cam = anfang(900, 1200, 16); standardlicht(s)
neue = laden(aus.parent / 'export_3' / 'eichentuer.glb')
for o in neue:
    if o.type == 'MESH' and not o.name.startswith('Klein_Nah'): o.hide_render = True
alte_tuer('Einrichtung_Eisentuer', -1.2); alte_tuer('Holztuer', -2.4)
bild(s, cam, aus / 'v1.png', (-0.3, -6.5, 1.1), (-0.3, 0, 1.05), 55)
bild(s, cam, aus / 'r1.png', (0.3, 6.5, 1.1), (0.3, 0, 1.05), 55)
