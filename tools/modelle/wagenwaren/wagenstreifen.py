"""Verkaufswagen: welches Stück der Vorlagebilder (Bildpunkte in Bild 1536 x 1024) auf welches Teil kommt.

`bild` nennt das Vorlagebild: wagen_arznei und wagen_duft (28.12.2026), dazu karren und sack der Lagerwaren. Aufbau wie ../lagerwaren/lagerstreifen.py.
Nur die Schindeln sind farbig, alles übrige Holz ist unbemalt. Je Farbe zwei Felder, sie wechseln von Reihe zu Reihe.
"""
import os, sys
sys.path[:0] = [os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', w) for w in ('lagerwaren', 'arzneiwaren', 'speiswaren')]
from lagerstreifen import EISEN, HOLZ, STREIFEN as LAGER, TUCH, V, m  # noqa: E402

VORLAGE = dict(wagen='wagen_arznei')
A, D = 'wagen_arznei', 'wagen_duft'
FARBE = m(.86)
def lager(teil, **z): q = LAGER['lager'][teil]; return (*q[:-1], dict(q[-1], **z))
def feld(bild, *P, **z): return ('schienen', 248, 120, *V(*P), FARBE(bild, **z))

STREIFEN = {'wagen': {
    'b1': ('schienen', 504, 88, *V((714, 664), (912, 662), (912, 690), (714, 693)), HOLZ(A, grau=.2)),
    'b2': ('schienen', 504, 56, *V((660, 702), (900, 699), (900, 727), (660, 731)), HOLZ(A, grau=.2)),
    'b3': ('schienen', 504, 88, *V((670, 742), (880, 738), (880, 800), (670, 806)), HOLZ(A, grau=.2)),
    'b5': ('schienen', 376, 56, [(317, 354), (317, 482)], [(341, 356), (341, 484)], HOLZ(A, grau=.2)),
    'pf': ('schienen', 504, 40, [(389, 446), (389, 690)], [(400, 446), (400, 690)], HOLZ(A, grau=.2)),
    'band': ('schienen', 248, 40, *V((266, 327), (352, 334), (352, 345), (266, 349)), EISEN(A, hell=1.05)),
    'gelb1': feld(A, (303, 41), (428, 40), (455, 85), (332, 86), grau=.27, hell=.94), 'gelb2': feld(A, (337, 94), (457, 94), (481, 137), (359, 139), grau=.27, hell=.94),
    'weiss1': feld(A, (428, 41), (546, 42), (579, 86), (458, 85), grau=.4, hell=.92), 'weiss2': feld(A, (459, 94), (580, 95), (611, 138), (482, 138), grau=.4, hell=.92),
    'violett1': feld(D, (303, 41), (428, 40), (455, 85), (332, 86), grau=.15, hell=.88), 'violett2': feld(D, (337, 94), (457, 94), (481, 137), (359, 139), grau=.15, hell=.88),
    'rosa1': feld(D, (428, 41), (546, 42), (579, 86), (458, 85), grau=.42, hell=.9), 'rosa2': feld(D, (459, 94), (580, 95), (611, 138), (482, 138), grau=.42, hell=.9),
    'kraut': ('schienen', 120, 120, *V((836, 288), (866, 288), (872, 322), (830, 322)), m(.9)(A)),
    'lavendel': ('schienen', 120, 120, *V((836, 288), (866, 288), (872, 322), (830, 322)), m(.9)(D)),
    'stiel': ('schienen', 56, 24, *V((842, 270), (860, 270), (860, 286), (842, 286)), m(.9)(A)),
    **{k: lager(k, **({} if k in ('eisen', 'seil') else dict(grau=.2))) for k in ('holm', 'felge', 'speiche', 'nabe', 'eisen', 'seil')},
}}
