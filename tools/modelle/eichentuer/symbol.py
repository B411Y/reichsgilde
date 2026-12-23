"""Skizze fuer ein spaeteres Symbol der Verstaerkten Eichentuer (kein Ersatz der Datei). Aufruf: python -I symbol.py <Vorderansicht.png> <altes Symbol.png> <Ausgabeordner>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageOps
tuer = Image.open(sys.argv[1]).convert('RGBA'); alt = Image.open(sys.argv[2]).convert('RGB'); aus = Path(sys.argv[3]); aus.mkdir(exist_ok=True)
N = 512
bg = Image.new('RGB', (N, N), (62, 80, 98)); d = ImageDraw.Draw(bg)
for i in range(18): d.rectangle([i, i, N - 1 - i, N - 1 - i], outline=(38 + i * 2, 52 + i * 2, 66 + i * 2))
nische = Image.new('L', (N, N), 0); dn = ImageDraw.Draw(nische)
dn.rectangle([116, 150, 396, 470], fill=255); dn.pieslice([116, 40, 396, 260], 180, 360, fill=255); dn.rectangle([116, 150, 396, 260], fill=255)
bg.paste(Image.new('RGB', (N, N), (104, 92, 80)), mask=nische)
box = tuer.getbbox(); t = tuer.crop(box); h = 400; t = t.resize((int(t.width * h / t.height), h), Image.LANCZOS)
from PIL import ImageEnhance
r, g, b, a = t.split(); hell = ImageEnhance.Brightness(Image.merge('RGB', (r, g, b))).enhance(1.6); t = Image.merge('RGBA', (*hell.split(), a))
bg.paste(t, ((N - t.width) // 2, 460 - h + 8), t)
# Holzschnitt-Anmutung: Umriss schwarz, Farben in wenigen Stufen
kante = bg.convert('L').filter(ImageFilter.FIND_EDGES).point(lambda v: 255 if v > 42 else 0).filter(ImageFilter.MaxFilter(3))
post = ImageOps.posterize(bg, 4); post.paste(Image.new('RGB', (N, N), (12, 10, 8)), mask=kante)
post.save(aus / 'symbol_skizze_512.png')
klein = post.resize((128, 128), Image.LANCZOS); klein.save(aus / 'symbol_skizze_128.png')
v = Image.new('RGB', (128 * 4 * 2 + 30, 128 * 4 + 20), (24, 22, 20)); v.paste(alt.resize((512, 512), Image.NEAREST), (10, 10)); v.paste(post, (542, 10)); v.save(aus / 'symbol_vergleich.png')
