"""G-1 Schritt 3b: Maßsatz der Laufzeitkleidung (game/daten/kleidmass_<id>.json) aus Körper und Menschenvorbild ableiten (nur numpy).

Aufruf:  python g1_kleidmass.py KOERPER_ID ZIEL.json        (ZIEL.json neu, wird nie überschrieben; G1_FIGUREN = anderer Körperordner)
Vorbild ist m_w1 bzw. m_m1 aus game/daten. Weiten kommen aus den Hüllen des Körpers mit Wäsche, Höhen aus den Gelenken. Was sich nicht
messen lässt (Bundhöhe, Saum, Stoffanteile), steht unten in SATZ. Dieses Skript bemisst nur; die Netze baut allein KleiderNetz.cs,
geprüft wird an deren Ausgabe (g1_kontakt_laufzeit.py).
"""
import json
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
from g1_masse import Koerper, X, Y, Z, fusslage  # noqa: E402
from g1_glb import schnitt, huelle, verschweissen, randringe  # noqa: E402

WURZEL = Path(__file__).resolve().parents[2]
RINGE = 18
# Höhen in mm. luft: Kleid über der Hülle unterhalb des Bunds (quer, tief), weitung: Saum breiter als die Hüfte, huefte: Zugabe für das
# Schwenken des Beckens, schaft: Höhe des Schuhs, klein: Maßstab der Nahtbreiten, achsel: Durchgänge und Umkreis der Achselglättung
SATZ = {
    "h_w1": dict(vorbild="m_w1", bund=610., saum=75., luft_bund=6., luft=(7., 18.), weitung=42., arm=13., huefte=0., schaft=56., klein=.65, falten=.6, keil=3.,
                 hemd_kuerzer=35., bund_bis=75., zugabe=7., manschette=27., hals=.85, leinen=.78, bein_bis=17., kopf="h_w1", halstiefe=.8, riemen=.7, achsel=(4, 90.)),
    "e_m1": dict(vorbild="m_m1", bund=1212., saum=505., schritt=1.16, luft_bund=8., luft=(10., 16.), weitung=0., arm=4., huefte=0., schaft=112., klein=1., falten=.8, keil=20.,
                 hemd_kuerzer=70., bund_bis=145., zugabe=9., manschette=44., hals=.96, bein_bis=150., riemen=1., achsel=(6, 150.)),
    "e_w1": dict(vorbild="m_w1", bund=1215., saum=140., luft_bund=8., luft=(5., 16.), weitung=44., arm=12., huefte=0., schaft=115., klein=1., falten=.9, keil=12.,
                 hemd_kuerzer=90., bund_bis=145., zugabe=9., manschette=44., hals=.96, bein_bis=-30., riemen=1., achsel=(4, 140.)),
    "h_m1": dict(vorbild="m_m1", bund=555., saum=232., luft_bund=6., luft=(9., 14.), weitung=22., arm=6., huefte=0., schaft=62., klein=.65, falten=.6, keil=6.,
                 hemd_kuerzer=34., bund_bis=80., zugabe=7., manschette=28., hals=.86, halsform=1.2, bein_bis=75., halstiefe=.8, riemen=.75, achsel=(4, 95.)),
    "z_m1": dict(vorbild="m_m1", bund=672., saum=285., luft_bund=7., luft=(10., 16.), weitung=24., arm=6., huefte=0., schaft=76., klein=.75, falten=.7, keil=8.,
                 hemd_kuerzer=40., bund_bis=95., zugabe=8., manschette=32., hals=1., halsform=1.2, bein_bis=90., halstiefe=.8, riemen=.9, achsel=(4, 115.)),
    "z_w1": dict(vorbild="m_w1", bund=725., saum=88., luft_bund=7., luft=(9., 18.), weitung=50., arm=12., huefte=0., schaft=68., klein=.75, falten=.7, keil=5.,
                 hemd_kuerzer=45., bund_bis=90., zugabe=8., manschette=31., hals=.92, halsform=.9, bein_bis=20., halstiefe=.8, riemen=.8, achsel=(4, 105.)),
}


def ellipse(h, luft):
    """Mitte und Halbachsen (quer, tief) der Ellipse um die Hülle h samt Luft."""
    lo, hi = h.min(0), h.max(0)
    m, r = (lo + hi) / 2, (hi - lo) / 2 + luft
    s = np.sqrt((((h - m) / (r - luft * .5)) ** 2).sum(1)).max()
    return m, r * max(1., min(s, 1.12))


def main():
    kid, ziel = sys.argv[1], Path(sys.argv[2])
    s = SATZ[kid]
    k, mensch = Koerper(kid), Koerper(s["vorbild"])
    alt = json.loads((WURZEL / f"game/daten/kleidmass_{s['vorbild']}.json").read_text(encoding="utf8"))
    lang = "_w" in kid
    v, f = k.ohne_arme()
    o = k.ort

    def rumpf(y):
        return huelle(schnitt(v, f, np.array([0, y, 0.]), Y).reshape(-1, 3)[:, [0, 2]])

    # ---- Rock
    becken, bund, saum = o["pelvis"], s["bund"], s["saum"]
    reihen = np.linspace(bund, saum, 4)
    grund = []
    for g, y in enumerate(reihen):          # Grundmitte wie KleiderFeder.Form, damit der Versatz stimmt
        def bein(h, kn, fu):
            a, b = (h, kn) if y >= kn[1] else (kn, fu)
            return a + (b - a) * np.clip((a[1] - y) / max(10., a[1] - b[1]), 0, 1)
        li, re = bein(o["thigh_l"], o["calf_l"], o["foot_l"]), bein(o["thigh_r"], o["calf_r"], o["foot_r"])
        grund.append(((li + re) / 2, abs(li[2] - re[2]) / 2))
    huefte_y = max(np.arange(o["calf_l"][1] + 60, bund - 40, 10), key=lambda y: np.ptp(rumpf(y)[:, 0]))
    # Je Ring eine Ellipse um die Hülle. Bis zur Hüfte wird der Stoff nach unten nirgends enger, darunter fällt er senkrecht.
    ringe = []
    for j in range(RINGE + 1):
        t = j / RINGE
        y = max(bund + (saum - bund) * t, huefte_y)
        glied = np.clip((bund - y) / 40, 0, 1)
        m, r = ellipse(rumpf(y), s["luft_bund"] * (1 - glied) + np.array(s["luft"]) * glied + 12 * s["falten"] * t * (y > huefte_y))
        if not j:                       # unter dem Riemen liegt die Hülle über seine ganze Breite
            for dy in (-12, 12):
                r = np.maximum(r, ellipse(rumpf(y + dy), s["luft_bund"])[1])
        # Im Gang schwenkt das Becken
        r = r + s["huefte"] * np.exp(-((y - huefte_y) / (.2 * (bund - saum))) ** 2) * (j > 0)
        ringe.append([m[0], r[0], m[1] + r[1], m[1] - r[1]])
    ringe = np.array(ringe)
    for a, f_ in ((1, np.maximum), (2, np.maximum), (3, np.minimum)):
        ringe[:, a] = f_.accumulate(ringe[:, a])
        ringe[1:-1, a] = np.convolve(ringe[:, a], [.25, .5, .25], "valid")
    stufe = np.linspace(0, 1, RINGE + 1)
    # Die Weitung beginnt oberhalb der Hüfte, damit die Bahn dort nicht knickt
    ab = .7 * (bund - huefte_y) / (bund - saum)
    unten = np.clip((stufe - ab) / (1 - ab), 0, 1) * s["weitung"]
    ringe[:, 1] += unten
    ringe[:, 2] += unten * .4           # vorn schiebt schon das Knie, dort weniger
    ringe[:, 3] -= unten
    mitte_z, tiefe_z = (ringe[:, 2] + ringe[:, 3]) / 2, (ringe[:, 2] - ringe[:, 3]) / 2
    m0 = np.array([ringe[0, 0], mitte_z[0]])
    quer, vor, tiefe = [m0[0]], [0.], [tiefe_z[0]]
    schritt = s.get("schritt", alt["Schrittweite"])
    for g in (1, 2, 3):
        gm, halb = grund[g]
        quer.append(ringe[6 * g, 0] - (m0[0] + (gm[0] - m0[0]) * g / 3 * .6))
        vor.append(mitte_z[6 * g] - gm[2])
        tiefe.append(tiefe_z[6 * g] - halb * schritt)
    tiefe[1:] = np.maximum.accumulate(tiefe[1:])            # vom Gesäß an gerade oder weiter
    radien = ringe[::6, 1]
    # Rest gegenüber der geraden Verbindung der vier Reihen
    rest = [x - np.interp(stufe, stufe[::6], x[::6]) for x in (ringe[:, 1], tiefe_z, mitte_z)]
    hemdweite = .97

    # ---- Schuh, im flachen Fußraum bemessen
    neig, hub, punkte = [], [], []
    for koerp in (k, mensch):
        fu = {}
        for seite, z in (("l", 1), ("r", -1)):
            fl = koerp.f[(koerp.v[koerp.f][:, :, 0] * z > 0).all(1)]
            lage = fusslage(koerp.v, fl, koerp.ort["foot_" + seite], koerp.ort["ball_" + seite], z)
            fu[seite] = lage["streckung_grad"]
        w = np.radians((fu["l"] + fu["r"]) / 2) if koerp is k else 0.
        p2 = []
        for seite, z in (("l", 1), ("r", -1)):
            fe, ba = koerp.ort["foot_" + seite], koerp.ort["ball_" + seite]
            p = koerp.v[(koerp.v[:, 0] * z > 0) & (koerp.v[:, 1] < fe[1] + 80) & (koerp.anteil(koerp.w, ("foot", "ball", "calf")) > .3)]
            hoch, laengs = p[:, 1] - fe[1], p[:, 2] - fe[2]
            hy, lz = hoch * np.cos(w) + laengs * np.sin(w), laengs * np.cos(w) - hoch * np.sin(w)
            bz = fe[2] + (ba[2] - fe[2]) * np.cos(w) - (ba[1] - fe[1]) * np.sin(w)
            # KleiderZubehoer rechnet die Fußachse mit dem Ballen der Bindepose
            t = np.clip(lz / (ba[2] - fe[2]), 0, 1.35)
            p2.append(np.stack([(p[:, 0] - (fe[0] + (ba[0] - fe[0]) * t)) * z, hy + fe[1], lz + fe[2]], 1))
        p2 = np.vstack(p2)
        hub.append(-p2[:, 1].min() + (3. if koerp is k else 0.))
        p2[:, 1] += hub[-1] if koerp is k else 0.
        neig.append(np.degrees(w))
        punkte.append(p2)
    pk, pm = punkte
    schuh_alt = np.array(alt["Schuh"]) * 1000
    lk, lm = [(q[q[:, 1] < g, 2].min(), q[:, 2].max()) for q, g in ((pk, .75 * s["schaft"]), (pm, 81.))]
    laengs = (lk[1] - lk[0]) / (lm[1] - lm[0])
    breit = np.ptp(pk[pk[:, 1] < .6 * s["schaft"], 0]) / np.ptp(pm[pm[:, 1] < 65, 0])
    sohlenh = s["schaft"] / 108.
    schuh = schuh_alt.copy()
    schuh[:, 0] *= sohlenh
    schuh[:, 1] *= breit
    schuh[:, 2:] = lk[0] + (schuh[:, 2:] - lm[0]) * laengs
    luft = 4.5
    seite = np.zeros(len(schuh))
    lagen = []
    for j in range(len(schuh) - 1):
        oben = schuh[max(0, j - 1), 0]
        unten = schuh[min(j + 1, len(schuh) - 2), 0]
        p = pk[(pk[:, 1] <= oben) & (pk[:, 1] >= unten)] if j else pk[(pk[:, 1] <= oben + 4) & (pk[:, 1] >= unten)]
        lagen.append(p)
        seite[j] = (p[:, 0].min() + p[:, 0].max()) / 2 if len(p) else 0
    seite[-1] = seite[-2]
    seite[1:-1] = np.convolve(seite, [.25, .5, .25], "valid")
    for j, p in enumerate(lagen):
        if not len(p):
            continue
        y, x, h, vo = schuh[j]
        p = p - [seite[j], 0, 0]
        if j < 2:                       # der Schaft liegt am Strumpf an, statt dem Verhältnis des Vorbilds zu folgen
            x, h, vo = np.ptp(p[:, 0]) / 2 + luft, p[:, 2].min() - luft, p[:, 2].max() + luft
        weit = np.ptp(p[:, 0]) / 2 * ((1.4, 1.4, 1.35, 1.2)[j] if j < 4 else 1.13) + 1   # über dem Ballen knapp, am Schaft frei
        x = min(max(x, np.ptp(p[:, 0]) / 2 + luft), weit)
        h, vo = min(h, p[:, 2].min() - luft - 1), max(vo, p[:, 2].max() + luft + 1)
        if j in (1, 2):                 # die Fersenlinie läuft vom Schaft gleichmäßig zum Fersenbein aus
            h = schuh[0, 2] + (lk[0] - 6 - schuh[0, 2]) * (0, .62, .9)[j]
        for _ in range(60):
            c = np.clip(2 * (p[:, 2] - h) / (vo - h) - 1, -1, 1)
            bedarf = (np.abs(p[:, 0]) + luft) / np.maximum(np.sqrt(1 - c * c) * (1 + .12 * c), 1e-3)
            i = bedarf.argmax()
            if bedarf[i] <= x * 1.03:
                break
            # Der Fuß selbst wird nicht gezeichnet: lieber darf eine Ecke anliegen, als dass der Schuh klobig wird (Mensch: 1,12)
            # an Spitze und Ferse verlängern, sonst verbreitern
            if c[i] > .55 and vo < lk[1] + 24 * laengs:
                vo += 1.
            elif c[i] < -.55 and h > lk[0] - 13 * laengs and j not in (1, 2):
                h -= 1.
            elif x < weit:
                x = min(bedarf[i], weit)
            else:
                break
        schuh[j] = y, x, h, vo
    # Schaft und Sohle ohne Sprünge: nach unten nie schmaler bis zur breitesten Stelle
    breiteste = schuh[:-1, 1].argmax()
    for j in range(1, breiteste + 1):
        schuh[j, 1] = max(schuh[j, 1], schuh[j - 1, 1])
        schuh[j, 2] = min(schuh[j, 2], schuh[j - 1, 2])
        schuh[j, 3] = max(schuh[j, 3], schuh[j - 1, 3])
    # Kappe rund: Spitze und Breite wölben sich zur Sohle hin ohne Kerbe (obere Hülle über der Höhe), die Sohle bleibt fast so breit wie der Rand
    schuh[-2, 1] = max(schuh[-2, 1], .97 * schuh[-3, 1])
    for sp, ab in ((1, 1), (3, 3)):
        r = schuh[ab:-1, [0, sp]]
        for i in range(1, len(r) - 1):
            sehne = [r[a, 1] + (r[b, 1] - r[a, 1]) * (r[a, 0] - r[i, 0]) / (r[a, 0] - r[b, 0]) for a in range(i) for b in range(i + 1, len(r))]
            schuh[ab + i, sp] = max(r[i, 1], max(sehne))
    schuh[-1] = schuh[-1, 0], 0, (schuh[-2, 2] + schuh[-2, 3]) / 2, (schuh[-2, 2] + schuh[-2, 3]) / 2
    schuh = np.column_stack([schuh, seite])

    # ---- Oberteil, Ärmel, Beine
    mo = mensch.ort
    anteil = (alt["HalsY"] * 1000 - mo["neck_01"][1]) / (mo["Head"][1] - mo["neck_01"][1])
    hals_y = o["neck_01"][1] + anteil * (o["Head"][1] - o["neck_01"][1])
    # Naht zwischen Rumpf- und Kopfnetz: offene Kanten des Rumpfs am Hals
    vv, ff = verschweissen(k.v, k.f, stufe=.02)
    rand = vv[np.unique(np.concatenate([r for r in randringe(ff)]))]
    rand = rand[rand[:, 1] > hals_y - 60]
    hf = s.get("halsform", .76)
    ht, hz = s.get("halstiefe", 0.), (rand[:, 2].min() + rand[:, 2].max()) / 2
    naht = np.sqrt(rand[:, 0] ** 2 + ((rand[:, 1] - hals_y) * hf) ** 2 + ((rand[:, 2] - hz) * ht) ** 2).max()
    # Über die Naht hinaus setzt KleiderKragen.cs den Kragen auf dem Kopfnetz fort, er darf also schmaler sein als sie
    innen = max(alt["HalsInnen"] * 1000 * s["hals"], .75 * naht)
    leinen = max(alt["KragenLeinen"] * 1000 * s.get("leinen", s["hals"]), innen + 26 * s["klein"])
    buend = o["hand_l"][0] + (alt["Buendchen"] * 1000 - mo["hand_l"][0])
    kn, kl = (o["calf_l"][1] + o["calf_r"][1]) / 2, s["klein"]
    schaft = s["schaft"] - (hub[0] if neig[0] > 0 else 0)
    r4 = lambda x: round(float(x) / 1000, 4)   # noqa: E731
    neu = dict(alt)
    neu.update(
        Koerper=kid, Kopfschnitt=s.get("kopf"), Schrittweite=schritt,
        BundUeber=r4(bund - becken[1]), BundVor=r4(m0[1] - becken[2]), SaumHoehe=r4(saum), SaumBecken=r4(becken[1]),
        RockBreite=[r4(x) for x in radien], RockTiefe=[r4(x) for x in tiefe], RockVor=[r4(x) for x in vor], RockQuer=[r4(x) for x in quer],
        RingBreite=[r4(x) for x in rest[0]], RingTiefe=[r4(x) for x in rest[1]], RingVor=[r4(x) for x in rest[2]], Schwung=kl, Falten=s["falten"], Kniekeil=r4(s["keil"]),
        Hemdsaum=round(1 - s["hemd_kuerzer"] / (bund - saum), 3), Hemdweite=hemdweite, Rocklaenge=r4(bund - saum), Riemen=s["riemen"],
        RumpfAb=r4(bund - 15), RumpfVerdeckt=r4(bund - 15 - 40 * kl), BundAb=r4(18 * kl), Armwinkel=s["arm"], BundBis=r4(s["bund_bis"]), Zugabe=r4(s["zugabe"]),
        AchselGlatt=s["achsel"][0], AchselUmkreis=r4(s["achsel"][1]), HalsY=r4(hals_y), ZugabeAb=r4(naht + 1), HalsWeit=r4(naht + 1 + 42 * kl), KragenAnsatz=.0015, HalsForm=hf, HalsZ=r4(hz), HalsTiefe=ht, HalsInnen=r4(innen), KragenNaht=r4(innen + 5 * kl), KragenLeinen=r4(leinen), KragenBorte=r4(leinen + 4 * kl),
        SchlitzAb=r4(hals_y - 132 * kl), MittelnahtAb=r4(bund + (alt["MittelnahtAb"] - alt["RumpfAb"]) * 1000 * kl),
        AermelAb=r4(buend - s["manschette"] - 1), Buendchen=r4(buend), Manschette=r4(s["manschette"]), AermelBorte=r4(s["manschette"] + 10 * kl),
        BeinNetzAb=r4(schaft - 17 * kl - 9), BeinNetzBis=r4(kn + s["bein_bis"]), BeinAb=r4(schaft - 17 * kl), BeinBis=r4(kn + s["bein_bis"]),
        Knie=r4(kn), Knieweite=r4(40 * kl), BeinNahtUnten=r4(schaft + 7 * kl), BeinNahtOben=r4(schaft + 18 * kl), Strumpfband=r4(min(kn - 24 * kl, kn + s["bein_bis"] - 20 * kl)),
        Schuh=[[r4(x) for x in z] for z in schuh], SchuhBallenAb=r4(-35 * laengs), SchuhBallenBis=r4(61 * laengs),
        SchuhNeigung=round(neig[0], 2), StrumpfTief=.008 if neig[0] > 20 else 0, SchuhHub=r4(hub[0]), SchuhMuster=[round(breit, 3), round(sohlenh, 3), round(laengs, 3)])
    ziel.open("x", encoding="utf8", newline="\n").write(schoen(neu))
    print("Huefte bei", round(huefte_y), "Halbbreiten", np.round(ringe[:, 1]), "vorn", np.round(ringe[:, 2]), "hinten", np.round(ringe[:, 3]), "Schuh Neigung", neig[0], "Hub", hub[0])


def schoen(d):
    """Eine Zeile je Feld, Zahlenreihen bleiben zusammen."""
    return "{\n" + ",\n".join(f"  {json.dumps(k)}: {json.dumps(v, ensure_ascii=False)}" for k, v in d.items()) + "\n}\n"


if __name__ == "__main__":
    main()
