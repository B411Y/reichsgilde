"""v3i, Poly Haven Thatch Roof Angled (CC0), Slot 8 der Reliefbibliothek.
Mit NumPy und Pillow aus dem Projektstamm in einen neuen Zielordner schreiben.
"""
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw


def lage(quelle, typ):
    with Image.open(quelle / ('relief_' + typ + '.webp')) as bild:
        assert bild.size == (1024, 13 * 1024)
        return np.asarray(bild.crop((0, 8192, 1024, 9216)), dtype=float)


def nahtlos(bild):
    # Die Bibliothek hat kleine Abweichungen zwischen den Randpixeln.
    for achse in (0, 1):
        a = bild.swapaxes(0, achse)
        delta = (a[-1] - a[0]) * .5
        for i in range(10):
            korrektur = delta * (1 - i / 10) ** 2
            a[i] += korrektur
            a[-1-i] -= korrektur
    return bild


def halme(rng):
    # Die letzten 256 Nutzzeilen von A bilden die Maske. RGB bleibt auch
    # unter den Lücken vollständig nutzbar für die durchgehende Dachfläche.
    maske = Image.new('L', (2048, 512))
    stift = ImageDraw.Draw(maske)
    stift.rectangle((0, 0, 2047, 126), fill=255)
    for x in range(0, 1024, 15):
        laenge = rng.uniform(138, 202)
        drift = rng.uniform(-17, 17)
        for i in range(12):
            wurzel = x + rng.uniform(-11, 11)
            spitze = wurzel + drift + rng.uniform(-8, 8)
            h = np.clip(laenge + rng.normal(0, 29), 91, 250)
            b = rng.uniform(1.15, 3.75)
            mitte = .5 * (wurzel + spitze) + rng.uniform(-2, 2)
            for u in (-1024, 0, 1024):
                punkte = [(wurzel-b, 36), (mitte-b*.7, h*.70), (spitze-.4, h),
                          (spitze+.4, h), (mitte+b*.7, h*.70), (wurzel+b, 36)]
                stift.polygon([(round((p+u)*2), round(t*2)) for p, t in punkte], fill=255)
    a = np.full((1024, 1024), 255., dtype=float)
    a[736:992] = np.asarray(maske.resize((1024, 256), Image.Resampling.BOX))
    a[992:1016] = 0
    return a


def stroh(quelle, ziel):
    farbe = lage(quelle, 'farbe_hoehe')
    normal = lage(quelle, 'normal_rauheit_ao')
    rng = np.random.default_rng(719)
    ton = farbe @ [.25, .6, .15, .12]
    f = np.fft.fftfreq(1024)
    kern = np.exp(-2 * np.pi**2 * 36**2 * (f[:, None]**2 + f**2))
    ton -= .56 * np.fft.ifft2(np.fft.fft2(ton) * kern).real
    ton = (ton - ton.mean()) / ton.std()
    # Feine Fasern bündeln. Das Höhenbild liefert die Richtung, die
    # weichere Schicht lässt größere Strähnen auch aus Spielhöhe lesen.
    tiefpass = np.exp(-2 * np.pi**2 * ((15 * f[:, None])**2 + (3 * f)**2))
    straehnen = np.fft.ifft2(np.fft.fft2(ton) * tiefpass).real
    ton = .33 * ton + .34 * straehnen / straehnen.std()
    y, x = np.indices(ton.shape)
    x = x + 2.4 * np.sin(y * np.pi / 128 + x * np.pi / 256)
    def profil(n):
        return np.interp(x, np.arange(n) * 1024 / n, rng.normal(size=n), period=1024)
    faser = profil(310)
    ton += .13 * faser
    # Zwei weiche Hauptschatten und zwei versetzte, kürzere Nebenlagen.
    # Gleiche Anzahl Zufallswerte wie bisher für unveränderte Halmspitzen.
    for i, lage_y in enumerate((0, 256, 512, 768)):
        linie = lage_y + profil(8)*23 + profil(40)*13 + profil(145)*6 + faser*3
        abstand = (y - linie + 512) % 1024 - 512
        gewicht = np.clip(.81 + .72 * profil(17), .035, 1.20)
        if i % 2 == 0:
            gewicht *= .48
        schatten = np.exp(-.5 * (abstand / 24)**2)
        ende = np.exp(-.5 * ((abs(abstand)-83) / 46)**2)
        ton += gewicht * (.36 * ende - 2.05 * schatten)
    ton = nahtlos(3.0 * np.tanh(ton / 3.0))
    ton = (ton - ton.mean()) / ton.std()
    # Warmer Grundton, dunklere Vertiefungen zwischen hellen Bündeln.
    rgb = [148., 125., 65.] + ton[..., None] * [28, 25, 16]
    rgba = np.dstack((rgb, nahtlos(halme(rng))))
    xy = nahtlos(normal[:, :, :2] / 127.5 - 1)
    z = np.sqrt(np.maximum(0., 1 - (xy**2).sum(axis=2)))
    xyz = np.dstack((xy, z))
    xyz /= np.linalg.norm(xyz, axis=2, keepdims=True)
    for name, bild in [('albedo', rgba), ('normal', (xyz + 1) * 127.5)]:
        daten = bild.round().clip(0, 255).astype('uint8')
        assert np.array_equal(daten[0], daten[-1]) and np.array_equal(daten[:, 0], daten[:, -1])
        print(name, daten.mean((0, 1)), daten.std((0, 1)))
        with (ziel / ('strohdach_cc0_' + name + '.png')).open('xb') as datei:
            Image.fromarray(daten).save(datei, 'PNG')


if __name__ == '__main__':
    stroh(Path('game/assets/texturen/modelle'), Path(sys.argv[-1]))
