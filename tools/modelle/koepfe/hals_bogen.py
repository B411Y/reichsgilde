# Kontaktbögen zum Halsübergang aus den Bildern von hals_render.py.
# Aufruf: python3 hals_bogen.py <vorher-ordner> <nachher-ordner> <zielordner> <kennung> [<kennung> ...]
# Schreibt hals_ruhe_<n>.png (links vorher, rechts nachher) und hals_bewegung_<n>.png (Kopf gedreht und geneigt).
import sys, os
from PIL import Image, ImageDraw, ImageFont
vor, nach, ziel = sys.argv[1:4]
ids = sys.argv[4:]
try:
    F = ImageFont.truetype('/home/claude/werkzeuge/blender/blender-5.2.2-linux-x64/5.2/datafiles/fonts/Inter.woff2', 22)
except Exception:
    F = ImageFont.load_default()
b, h, luecke = 252, 324, 20


def bogen(name, titel, spalten, je=4):
    for teil in range(0, len(ids), je):
        gruppe = ids[teil:teil + je]
        breite = sum(b if s else luecke for s in spalten)
        im = Image.new('RGB', (breite, 40 + len(gruppe) * h), (40, 38, 36)); d = ImageDraw.Draw(im)
        d.text((10, 8), titel, fill=(235, 225, 200), font=F)
        for y, i in enumerate(gruppe):
            x = 0
            for s in spalten:
                if not s:
                    x += luecke; continue
                ordner, pose, ansicht = s
                pfad = f'{ordner}/{i}_{pose}_{ansicht}.png'
                if os.path.exists(pfad):
                    im.paste(Image.open(pfad).convert('RGB').resize((b, h), Image.LANCZOS), (x, 40 + y * h))
                x += b
            d.text((10, 46 + y * h), i, fill=(255, 255, 255), font=F, stroke_width=2, stroke_fill=(0, 0, 0))
        im.save(f'{ziel}/{name}_{teil // je + 1}.png'); print(name, teil // je + 1, im.size)


A = ['vorn', 'drei', 'seite', 'hinten', 'nah_vorn', 'nah_seite', 'nah_hinten']
bogen('hals_ruhe_vorher', 'Hals in Ruhe, VORHER: vorn | 3/4 | Seite | hinten | nah vorn | nah Seite | nah hinten', [(vor, 'ruhe', a) for a in A])
bogen('hals_ruhe_nachher', 'Hals in Ruhe, NACHHER: vorn | 3/4 | Seite | hinten | nah vorn | nah Seite | nah hinten', [(nach, 'ruhe', a) for a in A])
bogen('hals_bewegung_nachher', 'NACHHER bewegt: Drehung +60 (vorn, nah vorn, nah hinten) | Drehung -60 (nah vorn, nah hinten) | Nicken 25 (Seite, nah) | Kopf zurück 20 (nah)',
      [(nach, 'dreh60', 'vorn'), (nach, 'dreh60', 'nah_vorn'), (nach, 'dreh60', 'nah_hinten'), None, (nach, 'dreh-60', 'nah_vorn'), (nach, 'dreh-60', 'nah_hinten2'), None,
       (nach, 'nick25', 'seite'), (nach, 'nick25', 'nah_seite'), None, (nach, 'nick-20', 'nah_seite')])
bogen('hals_bewegung_vorher', 'VORHER bewegt: Drehung +60 (vorn, nah vorn, nah hinten) | Nicken 25 (Seite, nah)',
      [(vor, 'dreh60', 'vorn'), (vor, 'dreh60', 'nah_vorn'), (vor, 'dreh60', 'nah_hinten'), None, (vor, 'nick25', 'seite'), (vor, 'nick25', 'nah_seite')])
