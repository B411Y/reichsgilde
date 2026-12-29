"""Bewegungen der Menschenfrau (m_w1) für Räume (N2-12, Weg 2), gerechnet mit den Teilen in raumhaltung/ (NumPy, ohne Blender).
    python raumhaltung_frau.py AUSGABEORDNER --kleiderprobe=PFAD/m_w1_g0
schreibt m_w1.glb (Clips „Sitzen“ 36 s, „Stehen“ 16 s) und raumsitz_m_w1.json, überschreibt nichts. Die Kleiderprobe liegt nicht im Repo, Herkunft im Kopf von raumhaltung/basis.py.
Im Spiel liegen sie in game/assets/modelle/figuren/bewegungen/ und game/daten/. Danach haende/fingerspuren.py und haende/falten.py (gefaltete Hände): Finger stellt nur Handansatz.cs. Gleiche Prüfsumme nur mit gleichem numpy (2.5.4).

Sitzen, eine Schleife: Hände übereinander (a), ab 16,0 s Wechsel, eine Hand auf jedem Oberschenkel (b), ab 33,2 s zurück. Je Handhaltung verlagert sie den Oberkörper
einmal zur Seite (a nach rechts, b nach links) und schaut einmal lang und einmal kurz zur Seite. Vor jedem Wechsel geht der Blick zu den Händen, der Oberkörper neigt
sich vor, dann lösen sich die Hände nacheinander, dann richtet sie sich auf und schaut wieder hoch.
Stehen: Sie verlagert das Gewicht viermal in 16 s, verschieden weit und mit verschieden langer Ruhe. Das Becken beginnt, Schultern und Kopf folgen; Hände folgen dem Rock, Füße fest.
Beide: ein Atemzug alle 4 s. Bild 0 = freigegebene Haltung. Achsen: Meter, x = linke Körperseite, y oben, z vorn."""
import sys, os, json, struct
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'raumhaltung'))
from figur import *

BILDER = 24                                         # Schlüssel je Sekunde
DAUER = dict(Sitzen=36., Stehen=16.)
ATEMZUG, BRUST, SCHLUESSEL_EIN, SCHLUESSEL_AUS = 4., 1., 1.5, .4       # Sekunden; Grad: Brust auf und ab, Schlüsselbein höher beim Einatmen, tiefer beim Ausatmen (mehr als 0,4 gäbe über 25 Grad Schulterlinie)
ELLBOGEN = .015, .7                                 # Einatmen: Ellbogen weichen etwas nach außen aus (Anteil), der Oberarm dreht gleich viel zurück (Grad)
HUB = dict(l=.025, r=.028)                          # Bogenhöhe der Hände über der geraden Strecke (m)

# ── Zeitplan ── jede Zeile: Beginn, hin, halten, zurück (s), Winkel (Grad); seitlich immer + = zu ihrer Linken
WECHSEL_HIN, WECHSEL_HER, HANDZEIT, VERSATZ = 16., 33.2, 1.5, .5       # Beginn der beiden Wechsel, Dauer je Hand, so viel später folgt die andere Hand
SEITE = [(6.1, 2.8, 2.3, 2.9, -2.4), (19.9, 2.7, 4.2, 2.9, 2.4)]         # Oberkörper zur Seite: a nach rechts, b nach links
VOR = [(15.3, 1.4, .65, 1.55, 2.8), (32.35, 1.4, .55, 1.3, 2.5)]       # Oberkörper vor, vor und während der Handwechsel
BLICK = dict(Sitzen=[(.8, 1.2, .6, 1.5, -8.), (4.9, 1.6, 3.7, 1.9, 12.), (22.2, 1.6, 2.3, 1.9, -12.), (28.8, 1.3, .7, 1.7, 9.)], Stehen=[(2.9, 1.3, 2.3, 1.7, 24.), (9.3, 1.2, 1.6, 1.6, -20.)])      # Kopf zur Seite
NEIGUNG = dict(Sitzen=[(1.0, 1.3, .5, 1.6, -1.5), (5.2, 1.8, 3.4, 2.1, 4.5), (22.5, 1.8, 2.1, 2.1, -4.5), (29.0, 1.4, .6, 1.8, 2.)], Stehen=[(3.15, 1.4, 2.1, 1.9, 5.), (9.5, 1.3, 1.4, 1.8, -4.)])       # Kopf neigt sich zur Schulter, folgt dem Blick etwas später
NICK = [(14.9, 1.25, 1.5, 1.65, 12.), (31.95, 1.25, 1.3, 1.45, 11.5)]       # Blick hinunter zu den Händen
MIT, SPAETER = .15, .25                             # Die Brust geht beim Blick zur Seite mit: Anteil, so viel später (s)
NACHGEBEN = .15                                     # Im Halten geht jede Regung langsam um diesen Anteil zurück, damit nichts einfriert
AUSWEICHEN, HEBEN = .03, 1.3                         # Beim Verlagern und Mitdrehen: Ellbogen nach außen (Anteil), sonst schneidet der Oberarm ein; Schultern höher (Grad), sonst wird die Schulterlinie zu steil
# Stehen: Weg des Beckens quer, + = nach rechts, zusammen 0. Bild 0 liegt in einer Ruhe und ist die freigegebene Haltung.
VERLAGERN = [(.9, 1.4, .034), (3.6, 2.1, -.060), (8.3, 2.2, .055), (13.7, 1.6, -.029)]      # Beginn, Dauer (s), Weg (m)
FOLGT = .2                                         # Stehen: Schultern und Kopf folgen dem Becken so viel später (s)
SCHULTERWEG = .6                                    # Stehen: So viel vom Weg des Beckens gehen die Schultern mit, den Rest gleicht die Taille aus
VOLL = .030                                         # Stehen: Bei diesem Weg des Beckens (m) gelten die folgenden Winkel ganz
BECKENKIPP, GEGEN = 5., 2.8                         # Stehen: Becken sinkt über dem Spielbein, Schultern neigen gegenläufig (Grad)
KNIE_FREI, SANFT = 3., .0025                        # Stehen: Das Standbein bleibt bei 3 Grad Kniebeugung; Übergang von einem Bein zum anderen weich (m)
HEBEN_ST = 1.9                                      # Stehen: Schultern höher beim Verlagern (Grad), sonst wird die Schulterlinie zu steil
BRUST_ST, SCHLUESSEL_ST = 3.5, (4.5, .1)             # Stehen: Atem, Brust auf und ab; Schlüsselbein höher beim Einatmen, tiefer beim Ausatmen (Grad; mehr als 0,1 gäbe in der Ruhe über 25 Grad Schulterlinie)
NACHGREIFEN = 10.9, .85, .2, 1., .030              # Stehen: Beginn, hin, halten, zurück (s), so weit hebt sich die obere (rechte) Hand (m)
GLATT = .2                                          # Stehen: Das Ausweichen der Ellbogen ist über so viele Sekunden davor und danach gemittelt, sonst rucken sie, wenn die Neigung die Seite wechselt
NACHLAUF_AUS = dict(l=.465, r=.43)                   # Stehen: Ellbogen nach außen, wenn das Becken zur anderen Seite geht und die Hand mitnimmt (Anteil bei vollem Weg), sonst schneidet der Oberarm ein
ELLBOGEN_ST, HAND_SPAET = .13, 0.                    # Stehen: Ellbogen nach außen beim Einatmen (Anteil); so viel später als das Becken folgen die Hände (s)
HANDLUFT = .0008                                    # Stehen: Über dem rechten Bein liegen die Hände so viel weiter vorn (m), sonst bleiben nur 0,4 mm zum Rock
HANDGLATT = [(h, g / 16) for h, g in ((-.16, 1), (-.08, 4), (0., 6), (.08, 4), (.16, 1))]      # Stehen: Die Hände folgen dem Rock leicht gemittelt (s, Anteil), denn seine Form knickt, wenn ein Knie an einer Rockreihe vorbeigeht
ANTEIL = dict(Sitzen=(1 / 3, 2 / 3, 1, .5), Stehen=(1, 1, 0, 0))      # So viel der Neigung tragen Lende, Mitte, Brust und Hals. Im Stehen knickt nur die Taille, die Brust bleibt aufrecht
WIEGEN = dict(blick=((.7, 5, .4), (.4, 8, 2.1)), nick=((.5, 4, 1.3), (.35, 7, .2)), neigen=((.5, 3, 2.6), (.3, 7, 1.)), quer=((.2, 4, .9),), vor=((.3, 3, .3), (.15, 7, 1.7)))      # Ruhiges Wiegen im Sitzen: Winkel (Grad), Schwingungen je Schleife, Beginn


SCHIEFE = .2                                        # Bewegungen laufen länger aus als an: Die Hälfte des Wegs ist nach 45 statt 50 % der Zeit geschafft
def weich(x): x = np.clip(x, 0, 1); x = x * (1 + SCHIEFE * (1 - x)); return x ** 3 * (10 - 15 * x + 6 * x * x)      # Weg mit kleinem Ruck: Anfang und Ende ohne Geschwindigkeit und Beschleunigung


def zug(plan, t, nach=NACHGEBEN):
    """Summe der Regungen einer Tabelle zur Zeit t."""
    return sum(w * (weich((t - t0) / hin) - nach * weich((t - t0 - hin) / halten) - (1 - nach) * weich((t - t0 - hin - halten) / her)) for t0, hin, halten, her, w in plan)


def atem(t):
    """+1 = eingeatmet, -1 = ausgeatmet, 0 = freigegebene Haltung. Einatmen rund 1,7 s, Ausatmen rund 2,3 s."""
    w = 2 * np.pi * t / ATEMZUG; return np.sin(w + .25 * np.sin(w))


def wechsel(t):
    """Anteil von Haltung b je Hand. Hin löst sich zuerst die obere (rechte) Hand, zurück legt sich zuerst die untere (linke)."""
    f = lambda t0: weich((t - t0) / HANDZEIT)
    return dict(r=f(WECHSEL_HIN) - f(WECHSEL_HER + VERSATZ), l=f(WECHSEL_HIN + VERSATZ) - f(WECHSEL_HER))


def last(t):
    """Stehen: Weg des Beckens gegen die freigegebene Haltung als Anteil von VOLL, + = rechts."""
    return gewicht(t) / VOLL


def regung(clip, t):
    """Winkel zur Zeit t (Grad): quer, vor und mit = Oberkörper zur Seite, nach vorn, gedreht; blick, nick, neigen = Kopf gedreht, gesenkt, zur Schulter geneigt."""
    r = dict(quer=0., vor=0., mit=0., blick=zug(BLICK[clip], t), nick=0., neigen=zug(NEIGUNG[clip], t))
    if clip == 'Sitzen':
        r |= dict(quer=zug(SEITE, t), vor=zug(VOR, t), nick=zug(NICK, t), mit=MIT * zug(BLICK[clip], t - SPAETER))
        for k, x in WIEGEN.items(): r[k] += sum(w * (np.sin(2 * np.pi * n * t / DAUER[clip] + c) - np.sin(c)) for w, n, c in x)      # bei Bild 0 null
    return r


def zwischen(A, B, u):
    """Drehung zwischen A (u = 0) und B (u = 1) auf kürzestem Weg."""
    q = quat(B @ A.T); q = q * np.sign(q[3] or 1); w = 2 * np.arctan2(np.linalg.norm(q[:3]), q[3]); return A if w < 1e-9 else um(q[:3], w * u) @ A


def hand_sitz(s, u):
    """Eine Hand zwischen Haltung a (u = 0) und b (u = 1): flacher Bogen, alle Werte gehen gemeinsam über."""
    a, b = HAENDE['sitz_a'][s], HAENDE['sitz_b'][s]; m = lambda k: np.asarray(a[k], float) * (1 - u) + np.asarray(b[k], float) * u
    H = zwischen(*(rahmen(np.array(x['d'], float), np.array(x['n'], float)) for x in (a, b)), u)
    return dict(hand=m('hand') + [0, 4 * u * (1 - u) * HUB[s], 0], pol=m('pol'), d=H[:, 0], n=H[:, 1], finger=m('finger'), zurueck=float(m('zurueck')))


def seitlich(clip, t):
    """0 = aufrecht, rund 1 = Oberkörper ganz zur Seite verlagert oder mitgedreht (ohne Knick beim Durchgang durch die Mitte)."""
    r = regung(clip, t); return float(np.sqrt((r['quer'] / 2.4) ** 2 + (r['mit'] / 3) ** 2 + .01) - .1)


def beleben(p, clip, t):
    """Oberkörper (Becken fest: Lende 1/3, Mitte 2/3, Brust ganz), Atem in Brust und Schlüsselbein, Kopf. Der Kopf bleibt aufrecht, wenn sich der Oberkörper neigt; der Hals trägt 40 % jeder Kopfbewegung."""
    b, r, an = atem(t), {k: R_(x) for k, x in regung(clip, t).items()}, ANTEIL[clip]; q = Pose(); q.G, q.O = dict(p.G), dict(p.O)
    rumpf_ = lambda a: um(Y, r['mit'] * a) @ um(V, -r['quer'] * a) @ um(X, r['vor'] * a); kopf = lambda a: um(Y, r['blick'] * a) @ um(X, r['nick'] * a) @ um(V, -r['neigen'] * a)
    q.setze('spine_01', rumpf_(an[0]) @ p.G['spine_01']); q.setze('spine_02', rumpf_(an[1]) @ p.G['spine_02']); q.setze('spine_03', rumpf_(an[2]) @ um(X, R_(-BRUST * b)) @ p.G['spine_03'])
    q.setze('neck_01', kopf(.4) @ rumpf_(an[3]) @ um(X, R_(-BRUST * b / 2)) @ p.G['neck_01']); q.setze('Head', kopf(1) @ p.G['Head']); q.folge('Kiefer')
    k = (SCHLUESSEL_AUS - SCHLUESSEL_EIN) / 2 * b * b - (SCHLUESSEL_AUS + SCHLUESSEL_EIN) / 2 * b                                                                            # tiefer beim Ausatmen, höher beim Einatmen
    for s in 'lr': schluesselbein(q, s, SCHLUESSEL[0] + k - HEBEN * seitlich(clip, t), SCHLUESSEL[1])
    return q


# ── Stehen: wie stand_koerper in figur.py, aber mit wanderndem Gewicht ──
def gewicht(t):
    """Weg des Beckens nach rechts (m) gegen die freigegebene Haltung."""
    return sum(w * weich((t % DAUER['Stehen'] - t0) / d) for t0, d, w in VERLAGERN)


def stand(weg):
    """weg = Becken quer (m, + = rechts) gegen die freigegebene Haltung. Das Becken sinkt über dem Spielbein, das Standbein bleibt bei 3 Grad Kniebeugung, die Füße stehen fest."""
    breite, versatz, gier, y, zb = .150, .045, 7, ZO['pelvis'][1], -.03; n = weg / VOLL
    fuss = dict(l=np.array([breite / 2, KNH, zb - .012 + versatz / 2]), r=np.array([-breite / 2, KNH, zb - .012 - versatz / 2])); lang = np.sqrt(L1 ** 2 + L2 ** 2 + 2 * L1 * L2 * np.cos(R_(KNIE_FREI)))
    for _ in range(15):
        p = Pose(); rumpf(p, [-.015 - weg, y, zb], (0, -.7, -.7, 0, 1, 0), (-.6 - BECKENKIPP * n, -.2, .4, .3)); hoch = {}
        for s, f in fuss.items(): h = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id['thigh_' + s]]; d = h - f; hoch[s] = np.sqrt(lang ** 2 - d[0] ** 2 - d[2] ** 2) - d[1]      # so weit darf das Becken steigen, bis dieses Bein gestreckt ist
        y += hoch['r'] - SANFT * np.log(1 + np.exp((hoch['r'] - hoch['l']) / SANFT))      # das kürzere von beiden, weicher Übergang
    for s, f in fuss.items():
        h = p.O['pelvis'] + p.G['pelvis'] @ Z.T[Z.id['thigh_' + s]]; a = 1 if s == 'l' else -1
        bein(p, s, *zweigelenk(h, f, L1, L2, [a * np.sin(R_(gier)), 0, np.cos(R_(gier))]), gier); schluesselbein(p, s, *SCHLUESSEL)
    return fertig(p)


def oberkoerper(p, t):
    """Stehen: Schultern später, weniger weit und gegen das Becken geneigt (in der Taille geknickt), dazu Atem und Kopf. Der Kopf bleibt aufrecht."""
    b, spaet, r = atem(t), t - FOLGT, regung('Stehen', t); ziel = -.015 - SCHULTERWEG * gewicht(spaet); g = GEGEN * last(spaet); blick, neigen = R_(r['blick']), R_(r['neigen'])
    if 'Nacken' not in _ruhe: _ruhe['Nacken'] = stand(0.).O['neck_01'][0] + .015
    kopf = lambda a: um(Y, blick * a) @ um(V, -neigen * a); quer = 0.
    for _ in range(4):                               # Neigung der Lende so, dass der Nacken quer am Ziel liegt
        q = Pose(); q.G, q.O = dict(p.G), dict(p.O)
        q.setze('spine_01', um(V, R_(-quer + g / 3)) @ p.G['spine_01']); q.setze('spine_02', um(V, R_(-quer + g * 2 / 3)) @ um(X, R_(-BRUST_ST * b / 3)) @ p.G['spine_02']); q.setze('spine_03', um(V, R_(g)) @ um(X, R_(-BRUST_ST * b)) @ p.G['spine_03'])
        q.setze('neck_01', kopf(.4) @ um(V, R_(g / 2)) @ um(X, R_(-BRUST_ST * b / 2)) @ p.G['neck_01']); f = q.O['neck_01'][0] - _ruhe['Nacken'] - ziel
        quer += np.degrees(-f / (q.O['spine_03'][1] - q.O['spine_01'][1]))
    q.setze('Head', kopf(1) @ p.G['Head']); q.folge('Kiefer'); ein, aus = SCHLUESSEL_ST; k = (aus - ein) / 2 * b * b - (aus + ein) / 2 * b
    for s in 'lr': schluesselbein(q, s, SCHLUESSEL[0] + k - HEBEN_ST * (np.sqrt(last(spaet) ** 2 + .01) - .1), SCHLUESSEL[1])
    return q


_ruhe = {}
def rockstelle(p):
    """Mittlerer Ort des Rocks unter der linken (unteren) Hand im Stehen."""
    S = saum_stellen(NG, rockform(p.O), np.zeros((8, 4)))
    if 'Gewicht' not in _ruhe:                       # Rockpunkte nahe der Hand, je näher, desto stärker
        q = Pose(); q.G, q.O = dict(p.G), dict(p.O); arme(q, HAENDE['stand_a']); O = stellen(OBER, q, (np.eye(3), rockform(q.O)[0, 0], RUHE[0, 0])); H = O[OF['l']]
        w = np.exp(-(np.array([np.linalg.norm(H - x, axis=1).min() for x in S]) / .02) ** 2); _ruhe['Gewicht'] = w / w.sum()
    return _ruhe['Gewicht'] @ S


def pose(clip, t):
    """Weltdrehung und Ort aller Gelenke zur Zeit t."""
    t = t % DAUER[clip]
    if clip == 'Sitzen':
        if clip not in _ruhe: _ruhe[clip] = sitz_koerper()
        p = beleben(_ruhe[clip], clip, t); u = wechsel(t); haende = {s: hand_sitz(s, u[s]) for s in 'lr'}; aus = dict.fromkeys('lr', AUSWEICHEN * seitlich(clip, t))
    else:
        if clip not in _ruhe: _ruhe[clip] = rockstelle(stand(0.))
        p = oberkoerper(stand(gewicht(t)), t); weg = sum(g * rockstelle(stand(gewicht(t - HAND_SPAET + h))) for h, g in HANDGLATT) - _ruhe[clip] + np.mean([max(0., last(t + h)) for h in np.linspace(-GLATT, GLATT, 17)]) * np.array([0, 0, HANDLUFT])      # die Hände folgen dem Rock
        haende = {s: HAENDE['stand_a'][s] | dict(hand=np.array(HAENDE['stand_a'][s]['hand']) + weg) for s in 'lr'}; um_t = [last(t - HAND_SPAET + h) for h in np.linspace(-GLATT, GLATT, 17)]
        aus = {s: NACHLAUF_AUS[s] * np.mean([max(0., a * x) for x in um_t]) for s, a in (('l', 1), ('r', -1))}      # Ellbogen weichen nach außen aus
        hoch = zug([NACHGREIFEN[:4] + (1.,)], t, 0.) * NACHGREIFEN[4]; haende['r']['hand'] = haende['r']['hand'] - hoch * unit(np.array(HAENDE['stand_a']['r']['n']))      # von der unteren Hand weg
    e = max(0., atem(t)) ** 2; arme(p, {s: h | dict(pol=np.asarray(h['pol']) + [(ELLBOGEN[0] if clip == 'Sitzen' else ELLBOGEN_ST) * e + aus[s], 0, 0], zurueck=h['zurueck'] + ELLBOGEN[1] * e) for s, h in haende.items()}); return fertig(p)


# ── Datei schreiben ──
ORTSSPUREN = 'pelvis', 'upperarm_l', 'upperarm_r', 'foot_r'      # Diese Gelenke liegen nicht an ihrer Ruhestelle im Elternknochen.


def spuren(clip):
    n = round(DAUER[clip] * BILDER); posen = [pose(clip, i / BILDER) for i in range(n)]; dreh, ort = {}, {k: [] for k in ORTSSPUREN}
    for k in W.GELENKE:
        e = ELTERN[k]; q = [quat((p.G[e] if e in p.G else np.eye(3)).T @ p.G[k]) for p in posen]; q[0] = q[0] * (np.sign(q[0][3]) or 1)
        for i in range(1, n): q[i] = q[i] * (1 if q[i] @ q[i - 1] >= 0 else -1)
        dreh[k] = np.array(q + q[:1])                # letztes Bild = erstes Bild
    for p in posen:                                  # Orte der Kette nachrechnen, damit die Spuren genau am Ziel enden
        O = {}
        for k in FOLGE:
            e = ELTERN[k]
            if k in ort: ort[k].append(p.G[e].T @ (p.O[k] - O[e])); O[k] = p.O[k]
            else: O[k] = O[e] + p.G[e] @ Z.T[Z.id[k]] if e in O else ZO[k]
        p.fehler = max(np.linalg.norm(O[k] - p.O[k]) for k in FOLGE)
    print(f'{clip}: {DAUER[clip]:.0f} s, {n + 1} Bilder, Ortsfehler der Gelenke höchstens {max(p.fehler for p in posen) * 1e3:.2f} mm')
    return np.arange(n + 1) / BILDER, dreh, {k: np.array(x + x[:1]) for k, x in ort.items()}


def glb_schreiben(datei, clips):
    """Zielskelett ohne Netze mit den Clips, Aufbau wie glb_schreiben in raumbewegungen.py, dazu mehrere Ortsspuren."""
    puffer, sichten, zugriffe = bytearray(), [], []

    def ab(w, typ, grenzen=False):
        w = np.asarray(w, '<f4'); sichten.append(dict(buffer=0, byteOffset=len(puffer), byteLength=w.nbytes)); puffer.extend(w.tobytes())
        z = dict(bufferView=len(sichten) - 1, componentType=5126, count=len(w), type=typ)
        if grenzen: z |= dict(min=[float(w.min())], max=[float(w.max())])
        zugriffe.append(z); return len(zugriffe) - 1
    namen = [Z.n[Z.eltern[Z.id['root']]]['name'], *FOLGE]; nr = {k: i for i, k in enumerate(namen)}; knoten = []; haut = Z.j['skins'][0]; animationen = []
    for k in namen:
        alt = Z.n[Z.id[k]]; n = dict(name=k) | {f: alt[f] for f in ('translation', 'rotation', 'scale') if f in alt}; kinder = [nr[c] for c in FOLGE if ELTERN[c] == k]; knoten.append(n | (dict(children=kinder) if kinder else {}))
    bind = Z.feld(haut['inverseBindMatrices'])
    for clip, (ts, dreh, ort) in clips.items():
        zeit = ab(ts, 'SCALAR', True); s, c = [], []
        for x, art, typ in ((dreh, 'rotation', 'VEC4'), (ort, 'translation', 'VEC3')):
            for k, w in x.items(): s.append(dict(input=zeit, output=ab(w, typ), interpolation='LINEAR')); c.append(dict(sampler=len(s) - 1, target=dict(node=nr[k], path=art)))
        animationen.append(dict(name=clip, samplers=s, channels=c))
    j = dict(asset=dict(version='2.0', generator='Reichsgilde tools/modelle/raumhaltung_frau.py'), scene=0, scenes=[dict(name=W.ID, nodes=[0])], nodes=knoten,
             skins=[dict(name=haut.get('name', 'Skelett'), joints=[nr[k] for k in W.GELENKE], inverseBindMatrices=ab(bind, 'MAT4'))], animations=animationen, bufferViews=sichten, accessors=zugriffe, buffers=[dict(byteLength=len(puffer))])
    text = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode(); text += b' ' * (-len(text) % 4); puffer.extend(b'\0' * (-len(puffer) % 4))
    with open(datei, 'xb') as f: f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(puffer)) + struct.pack('<I4s', len(text), b'JSON') + text + struct.pack('<I4s', len(puffer), b'BIN\0') + puffer)


VORN = .235                                         # „Schienbein“ nach dem Rock: Er hängt vor der Bankkante 0,225 m, tiefere Sitze rücken sie um den Rest vor


def saumdatei(datei):
    """Wie raumsitz_m_m1.json, dazu „Drehung“: je Saumpunkt eine Drehung (x, y, z, w). „Neigung“ ist nur das Mittel je Reihe und reicht für den langen Rock nicht."""
    p = pose('Sitzen', 0); ort, dr, _ = sitzrock(_ruhe['Sitzen'], LINIEN); h = (p.O['thigh_l'] + p.O['thigh_r']) / 2; v = stellen(HAUT, p)
    i = np.isin(HK, ['pelvis', 'thigh_l', 'thigh_r']) & (v[:, 2] < KANTE) & (v[:, 2] > -.2); q = [quat(d) for d in dr.reshape(-1, 3, 3)]; f = lambda x, n: [round(float(y) + 0., n) for y in x]
    d = dict(Koerper=W.ID, Gesaess=round(float(np.median(np.sort(v[i, 1])[:20])), 4), Huefte=f((h[0], h[2]), 4), Schienbein=VORN, Neigung=f(np.arctan2(dr[:, :, 2, 1], dr[:, :, 1, 1]).mean(0), 4),
             Saum=[f(x, 4) for x in ort.reshape(-1, 3)], Drehung=[f(x * (np.sign(x[3]) or 1), 5) for x in q])
    with open(datei, 'x', encoding='utf8', newline='\n') as g: g.write('{\n' + ',\n'.join(f'  {json.dumps(k)}: {json.dumps(w)}' for k, w in d.items()) + '\n}\n')


if __name__ == '__main__':
    ziel = sys.argv[1].rstrip('/') + '/'; os.makedirs(ziel, exist_ok=True)
    for n in (f'{W.ID}.glb', f'raumsitz_{W.ID}.json'):
        if os.path.exists(ziel + n): raise SystemExit('gibt es schon: ' + ziel + n)
    glb_schreiben(ziel + f'{W.ID}.glb', {c: spuren(c) for c in DAUER}); saumdatei(ziel + f'raumsitz_{W.ID}.json')
