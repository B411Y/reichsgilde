# Vorher/Nachher-Kontaktbögen: je Kopf eine Zeile, links vorher, rechts nachher,
# je vier Ansichten (vorn, nah, zweimal schräg von hinten ohne Lampen).
# Aufruf: python3 koepfe_kontakt_bogen.py <render-vorher> <render-nachher> <ziel.png> <titel> <kopf> [<kopf> ...]
import sys
from PIL import Image, ImageDraw, ImageFont
vor, nach, ziel, titel = sys.argv[1:5]
ids = sys.argv[5:]
A = ['vorn', 'nah', 'hintenflach', 'hintenflach2']
try:
    F = ImageFont.truetype('/home/claude/werkzeuge/blender/blender-5.2.2-linux-x64/5.2/datafiles/fonts/Inter.woff2', 24)
except Exception:
    F = ImageFont.load_default()
b, h, luecke = 280, 360, 24
im = Image.new('RGB', (b * 8 + luecke, 40 + len(ids) * h), (40, 38, 36))
d = ImageDraw.Draw(im)
d.text((10, 6), titel + '  –  links vorher, rechts nachher (vorn | nah | schräg hinten, ohne Lampen)', fill=(235, 225, 200), font=F)
for y, i in enumerate(ids):
    for s, ordner in enumerate((vor, nach)):
        for x, a in enumerate(A):
            bild = Image.open(f'{ordner}/{i}_{a}.png').convert('RGB').resize((b, h), Image.LANCZOS)
            im.paste(bild, (s * (4 * b + luecke) + x * b, 40 + y * h))
    d.text((10, 46 + y * h), i, fill=(255, 255, 255), font=F, stroke_width=2, stroke_fill=(0, 0, 0))
im.save(ziel)
print(ziel, im.size)
