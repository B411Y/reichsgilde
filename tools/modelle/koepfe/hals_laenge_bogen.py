# Vergleichsbogen zur Halslänge aus den Bildern von hals_render.py (HALS_GANZ=1).
# Aufruf: python3 hals_laenge_bogen.py <zieldatei.png> "<Titel>" <spalten> <zeile> [<zeile> ...]
#   <spalten>  Komma-Liste aus <pose>_<ansicht>, z. B. ruhe_ganz_vorn,ruhe_seite,dreh60_nah_vorn
#   <zeile>    <Beschriftung>=<ordner>:<kennung>
# BOGEN_KACHEL=<breite>x<hoehe> setzt die Größe eines Bildes im Bogen (Standard 308x396).
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ziel, titel, spalten = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
zeilen = [z.split('=', 1) for z in sys.argv[4:]]
try:
    F = ImageFont.truetype('/home/claude/werkzeuge/blender/blender-5.2.2-linux-x64/5.2/datafiles/fonts/Inter.woff2', 22)
except Exception:
    F = ImageFont.load_default()
b, h = [int(x) for x in os.environ.get('BOGEN_KACHEL', '308x396').split('x')]
im = Image.new('RGB', (b * len(spalten), 70 + len(zeilen) * h), (40, 38, 36))
d = ImageDraw.Draw(im)
d.text((10, 8), titel, fill=(235, 225, 200), font=F)
for x, s in enumerate(spalten):
    d.text((x * b + 10, 40), s.replace('_', ' '), fill=(200, 190, 170), font=F)
for y, (name, quelle) in enumerate(zeilen):
    ordner, kennung = quelle.rsplit(':', 1)
    for x, s in enumerate(spalten):
        pfad = '%s/%s_%s.png' % (ordner, kennung, s)
        if os.path.exists(pfad):
            im.paste(Image.open(pfad).convert('RGB').resize((b, h), Image.LANCZOS), (x * b, 70 + y * h))
    d.text((10, 76 + y * h), name, fill=(255, 255, 255), font=F, stroke_width=2, stroke_fill=(0, 0, 0))
im.save(ziel)
print(ziel, im.size)
