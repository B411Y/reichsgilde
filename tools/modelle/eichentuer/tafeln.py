"""Tafeln aus den Einzelbildern zusammensetzen (Pillow, nur Dateien lesen und neue schreiben).
Aufruf: python -I tafeln.py <Entwurfsordner> <Bilderordner...>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps
ent = Path(sys.argv[1]); quellen = [Path(p) for p in sys.argv[2:]]
aus = ent / 'tafeln'; aus.mkdir(exist_ok=True)
def find(n):
    for q in quellen:
        if (q / n).exists(): return Image.open(q / n).convert('RGB')
    raise FileNotFoundError(n)
SCHRIFT = ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf', 26); KLEIN = ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf', 20)
def kachel(img, text, breite):
    h = int(img.height * breite / img.width); img = img.resize((breite, h), Image.LANCZOS)
    k = Image.new('RGB', (breite, h + 38), (24, 22, 20)); k.paste(img, (0, 0)); ImageDraw.Draw(k).text((10, h + 6), text, font=KLEIN, fill=(235, 228, 215)); return k
def blatt(kacheln, spalten, name, titel, rand=12):
    zeilen = [kacheln[i:i + spalten] for i in range(0, len(kacheln), spalten)]
    bw = max(sum(k.width for k in z) + rand * (len(z) + 1) for z in zeilen); 
    hoehe = 56 + sum(max(k.height for k in z) + rand for z in zeilen)
    b = Image.new('RGB', (bw, hoehe), (24, 22, 20)); ImageDraw.Draw(b).text((rand, 12), titel, font=SCHRIFT, fill=(255, 240, 210))
    y = 56
    for z in zeilen:
        x = rand
        for k in z: b.paste(k, (x, y)); x += k.width + rand
        y += max(k.height for k in z) + rand
    b.save(aus / name); print('Tafel', name, b.size)
def hoch(img, f): return img.resize((img.width * f, img.height * f), Image.NEAREST)
def stufen_kacheln(pfad, ausschnitt, breite=640, text=''):
    """aus, Pixel 2, Pixel 3 desselben Ausschnitts (Koordinaten im 1920x1080-Bild); harte Pixel beim Vergroessern."""
    out = []
    for f, n, bez in ((1, 'aus', 'Pixel-Look aus'), (2, 'p2', 'Pixel 2'), (3, 'p3', 'Pixel 3')):
        im = Image.open(f'{pfad}_{n}.png').convert('RGB')
        c = im.crop(tuple(v // f for v in ausschnitt))
        c = c.resize((breite, int(c.height * breite / c.width)), Image.NEAREST)
        k = Image.new('RGB', (breite, c.height + 36), (24, 22, 20)); k.paste(c, (0, 0))
        ImageDraw.Draw(k).text((8, c.height + 5), (text + ' ' if text else '') + bez, font=KLEIN, fill=(235, 228, 215)); out.append(k)
    return out
if __name__ == '__main__':
    t = []
    t.append(kachel(find('t1_vorn.png'), 'heutige Holztuer | heutige Eisentuer | neue Eichentuer (Klein)', 1400))
    blatt(t, 1, 'tafel_1_vorn.png', 'Tafel 1: Vergleich nah, von vorn')
    k = [kachel(find(n), txt, 700) for n, txt in (('t2_schraeg.png', 'schraeg, 32 Grad'), ('t2_rueck.png', 'Rueckseite'), ('t2_schloss.png', 'Schloss und Klopfring'), ('t2_band.png', 'Band, Naegel, Schuh'), ('t2_rueck_detail.png', 'Rueckseite: Leisten, Riegel'))]
    blatt(k, 3, 'tafel_2_neue_tuer.png', 'Tafel 2: Verstaerkte Eichentuer, Ansichten und Einzelheiten')
    blatt([kachel(find('t3_groessen.png'), 'Figur 1,75 m | Klein 0,90 x 2,07 | Gross 1,10 x 2,30 | Portal 1,54 x 2,67', 1500)], 1, 'tafel_3_groessen.png', 'Tafel 3: drei Groessen')

    ti = [kachel(find(n), txt, 700) for n, txt in (('t4_schmied_alt.png', 'Schmied (Stufe 1), heutige Holztuer'), ('t4_schmied_neu.png', 'Schmied, Eichentuer Gross im Tuerstock'), ('t4_tischler_alt.png', 'Tischlerei, heutige Tuer'), ('t4_tischler_neu.png', 'Tischlerei, Eichentuer Klein'))]
    blatt(ti, 2, 'tafel_4_eingesetzt.png', 'Tafel 4: eingesetzt (nur Render, Innenansicht)')
    blatt([kachel(find(n), txt, 700) for n, txt in (('t5_tor_alt.png', 'Bogentor heute'), ('t5_tor_neu.png', 'Bogentor beschlagen'), ('t5_tor_alt_nah.png', 'heute, nah'), ('t5_tor_neu_nah.png', 'beschlagen, nah'))], 2, 'tafel_5_bogentor.png', 'Tafel 5: Bogentor des Schmieds')
    if (quellen[0] / 't6_tor_neu_aus.png').exists():
        k = stufen_kacheln(str(quellen[0] / 't6_tor_alt'), (700, 380, 1220, 672), 640, 'Tor heute,') + stufen_kacheln(str(quellen[0] / 't6_tor_neu'), (700, 380, 1220, 672), 640, 'Tor beschlagen,')
        blatt(k, 3, 'tafel_6a_zoom25_tor.png', 'Tafel 6a: Bogentor bei Zoom 25 (Ausschnitt vergroessert), Pixel-Look aus / Pixel 2 / Pixel 3')
    if (quellen[0] / 't6_linie_neu_aus.png').exists():
        k = stufen_kacheln(str(quellen[0] / 't6_linie_neu'), (500, 400, 1420, 680), 640, 'Tueren Zoom 25,') + stufen_kacheln(str(quellen[0] / 't6_linie_nah_neu'), (260, 100, 1660, 980), 640, 'Tueren nah,')
        blatt(k, 3, 'tafel_6b_tueren.png', 'Tafel 6b: Tueren (Holz, Eisen heute | Klein, Gross, Portal neu) in Spielentfernung')
    if (quellen[0] / 't6_innen_neu_aus.png').exists():
        k = stufen_kacheln(str(quellen[0] / 't6_innen_alt'), (460, 150, 1460, 912), 640, 'Schmied innen heute,') + stufen_kacheln(str(quellen[0] / 't6_innen_neu'), (460, 150, 1460, 912), 640, 'Schmied innen neu,')
        blatt(k, 3, 'tafel_6c_innen.png', 'Tafel 6c: Innenraum des Schmieds (Zoom 15) mit Eichentuer')
