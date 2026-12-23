"""G-1: Elbenohren für Gugel und Haube vermessen, nur lesend.

Aufruf: python tools/modelle/g1_ohren.py <lauf-ordner von e_m1 oder e_w1> [bild.png]
Schreibt ohr_l.json und ohr_r.json mit den vier Köpfen der Gruppe. „l“ ist die linke Körperseite (x > 0); die Netze
heißen dort *_Elbenohr_R, weil sie aus Sicht des Betrachters benannt sind.
Tiefe = Abstand zur Kopfhaut, die Ohröffnung im Netz des Körpers ist dafür mit einem Fächer geschlossen.
Ebene Werte (u nach hinten oben entlang des Ohrs, w quer dazu) liegen in der Ausgleichsebene des Ohransatzes.
"""
import json
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from g1_glb import Glb, FIGUREN, verschweissen, ringe, huelle, umfang, abstand, randringe  # noqa: E402
from g1_masse import Koerper, kopfdatei, rund, schreiben  # noqa: E402

TIEFEN = [2, 4, 6, 8, 10, 12, 16, 20]
STOFF = (4., 8.)     # Innen- und Außenseite des Wollstoffs über der Haut (4 mm Luft, 4 mm Wolle)
SAUM = (4., 12.)     # Bereich des nach außen umgelegten Saums
START = 4.           # freie Weite ringsum laut Plan


def hoehenlinie(v, f, d, wert):
    """Linie gleicher Tiefe auf dem Ohrnetz."""
    d = np.where(np.abs(d - wert) < 1e-7, wert + 1e-7, d)
    s = d[f] > wert
    aus = []
    for t, z in zip(f, s):
        if z.all() or not z.any():
            continue
        p = []
        for a, b in ((0, 1), (1, 2), (2, 0)):
            if z[a] != z[b]:
                k = (wert - d[t[a]]) / (d[t[b]] - d[t[a]])
                p.append(v[t[a]] + k * (v[t[b]] - v[t[a]]))
        aus.append(p)
    return np.array(aus)


def versetzen(h, weite, anzahl=48):
    """Konvexe Hülle um weite nach außen, als gleichmäßig verteilter Ring."""
    a = np.arange(16) * np.pi / 8
    kreis = np.stack([np.cos(a), np.sin(a)], 1) * weite / np.cos(np.pi / 16)
    g = huelle((h[:, None] + kreis[None]).reshape(-1, 2))
    l = np.concatenate([[0], np.linalg.norm(np.roll(g, -1, 0) - g, axis=1).cumsum()])
    g = np.vstack([g, g[:1]])
    s = np.arange(anzahl) * l[-1] / anzahl
    return np.stack([np.interp(s, l, g[:, i]) for i in range(2)], 1)


def maesse(h):
    """Länge und Breite der Hülle: kleinste Breite über alle Kantenrichtungen."""
    k = np.roll(h, -1, 0) - h
    k /= np.maximum(np.linalg.norm(k, axis=1, keepdims=True), 1e-9)
    n = np.stack([-k[:, 1], k[:, 0]], 1)
    b = np.ptp(h @ n.T, axis=0)
    i = b.argmin()
    r = k[i] * (1 if k[i, 0] > 0 else -1)
    return float(np.ptp(h @ k[i])), float(b[i]), float(np.degrees(np.arctan2(r[1], r[0])))


def netze(kid, koerper):
    """Haut und Ohren eines Kopfs im Binderaum des Körpers. Kopf 1 kommt aus der Körperdatei, 2 bis 4 mit dessen Maß und Ort."""
    if kid == koerper.id:
        return koerper.kv, koerper.kf, {s: (x, f, n) for s, (x, f, n) in koerper.ohr.items()}
    g = Glb(kopfdatei(kid))
    n = g.netze()

    def teil(name):
        netz, knoten = n[name]
        p = netz["primitives"][0]
        if knoten.get("translation"):
            raise ValueError(name)
        return verschweissen(g.feld(p["attributes"]["POSITION"]).astype(float) * koerper.km + koerper.kt, g.feld(p["indices"]).reshape(-1, 3).astype(int))
    ohr = {}
    for name in (kid + "_Elbenohr_L", kid + "_Elbenohr_R"):
        x, f = teil(name)
        ohr["l" if x[:, 0].mean() > 0 else "r"] = (x, f, name)
    return (*teil(kid + "_Kopf"), ohr)


def vermessen(kid, seite, koerper, kopfinv):
    v, f, ohr = netze(kid, koerper)
    x, fo, name = ohr[seite]
    z = 1 if seite == "l" else -1
    rand = x[max(randringe(fo), key=len)]
    # Die Körperdateien haben am Ohr eine offene Stelle, die Kopfdateien v6o dort einen Deckel. Offene Stelle schließen.
    loch = [r for r in randringe(f) if len(r) > 30 and np.linalg.norm(v[r].mean(0) - rand.mean(0)) < 20]
    naht = float(abstand(rand, v, f)[0].max())
    vz, fz = v, f
    if loch:
        vz, fz = np.vstack([v, v[loch[0]].mean(0)]), np.vstack([f, [[a, b, len(v)] for a, b in zip(loch[0], np.roll(loch[0], -1))]])
    p = np.unique(fo)
    d = np.zeros(len(x))
    d[p], _, _, _ = abstand(x[p], vz, fz)
    # Ebene des Ansatzes: n nach außen, u entlang der Längsachse nach hinten oben
    m = rand.mean(0)
    _, _, e = np.linalg.svd(rand - m)
    n = e[2] * np.sign(e[2][0] * z)
    u = e[0] * np.sign(e[0][1])
    w = np.cross(n, u)
    ebene = np.stack([u, w, n], 1)
    q = (x - m) @ ebene
    lokal = lambda a: (np.asarray(a) / 1000) @ kopfinv[:3, :3].T * 1000 + kopfinv[:3, 3] * 1000  # noqa: E731
    ecken = x[p]
    ansatz = (rand.min(0) + rand.max(0)) / 2
    spitze = ecken[np.linalg.norm(ecken - ansatz, axis=1).argmax()]
    punkte = {"ansatz_mitte": ansatz, "ansatz_oben": rand[rand[:, 1].argmax()], "ansatz_unten": rand[rand[:, 1].argmin()], "ansatz_vorn": rand[rand[:, 2].argmax()],
              "ansatz_hinten": rand[rand[:, 2].argmin()], "oben": ecken[ecken[:, 1].argmax()], "unten": ecken[ecken[:, 1].argmin()],
              "hinten": ecken[ecken[:, 2].argmin()], "aussen": ecken[(ecken[:, 0] * z).argmax()], "spitze": spitze}

    schnitte, huellen = [], {}
    for t in TIEFEN:
        s = hoehenlinie(x, fo, d, float(t))
        if not len(s):
            continue
        g = [r for r in ringe(s) if len(r) > 3]
        eben = (np.vstack(g) - m) @ ebene
        h = huelle(eben[:, :2])
        huellen[t] = h
        a, b, wi = maesse(h)
        schnitte.append({"tiefe": t, "laenge": a, "breite": b, "winkel_in_ansatzebene_grad": wi, "umfang": umfang(h), "mitte_uw": (h.min(0) + h.max(0)) / 2,
                         "umriss_uw": h, "umriss_kopf": lokal(m + h @ ebene[:, :2].T + np.outer(np.full(len(h), eben[:, 2].mean()), n))})
    # Ohr von der Wurzel zur Spitze: Breite und Dicke quer zur Achse
    achse = spitze - ansatz
    lang = np.linalg.norm(achse)
    achse /= lang
    quer = []
    for t in np.arange(.2, .96, .1):
        g = hoehenlinie(x, fo, (x - ansatz) @ achse, t * lang)
        if len(g):
            r = g.reshape(-1, 3)
            b1 = np.cross(achse, n)
            b1 /= np.linalg.norm(b1)
            h = huelle(np.stack([r @ b1, r @ np.cross(achse, b1)], 1))
            a, b, _ = maesse(h)
            quer.append({"anteil": t, "breite": a, "dicke": b, "mitte_kopf": lokal((r.min(0) + r.max(0)) / 2)})

    # Durchlass: Hülle über die ganze Stoffdicke, dann Zugabe. Kopfhaut in der Ansatzebene als Höhenfeld
    alles = huelle(np.vstack([huellen[t] for t in (4, 6, 8)]))
    vq = (vz - m) @ ebene

    def haut(uw):
        a, b, c = (vq[fz[:, i]] for i in range(3))
        aus = []
        for p2 in uw:
            nen = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
            nen = np.where(np.abs(nen) < 1e-9, 1e-9, nen)
            s = ((p2[0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (p2[1] - a[:, 1]) * (c[:, 0] - a[:, 0])) / nen
            t = ((b[:, 0] - a[:, 0]) * (p2[1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (p2[0] - a[:, 0])) / nen
            ok = (s >= -1e-6) & (t >= -1e-6) & (s + t <= 1 + 1e-6)
            h = (a[:, 2] + s * (b[:, 2] - a[:, 2]) + t * (c[:, 2] - a[:, 2]))[ok]
            h = h[h > -40]
            aus.append(h.max() if len(h) else 0.)
        return np.array(aus)

    def saumluft(zugabe, tiefen, huelle_=None):
        ring = versetzen(alles if huelle_ is None else huelle_, zugabe)
        unten = haut(ring)
        orte = np.vstack([m + np.column_stack([ring, unten + t]) @ ebene.T for t in tiefen])
        a, nah, _, _ = abstand(orte, x, fo)
        i = a.argmin()
        return float(a[i]), orte[i], nah[i], tiefen[i // len(ring)], a.reshape(len(tiefen), -1)

    stoff, saum = list(np.arange(STOFF[0], STOFF[1] + .1, 1.)), list(np.arange(SAUM[0], SAUM[1] + .1, 1.))
    probe = []
    for zugabe in np.arange(2., 14.1, 1.):
        probe.append({"zugabe": float(zugabe), "luft_stoff": saumluft(zugabe, stoff)[0], "luft_mit_umschlag": saumluft(zugabe, saum)[0]})
    a, ort, nah, tiefe, _ = saumluft(START, stoff)
    b = saumluft(START, saum)
    ring = versetzen(alles, START)
    gross = maesse(huelle(ring))
    # Hinten oben liegt die Muschel flach über der Haut. Das Loch dort um den Überhang weiten statt ringsum gleich:
    # Hülle über Stoff, Umschlag und 4 mm darüber, dann dieselbe Zugabe.
    weit = huelle(np.vstack([huellen[t] for t in (4, 6, 8, 10, 12, 16)]))
    c = {float(z): saumluft(z, saum, weit) for z in (2., 3., 4., 5., 6.)}
    ring2 = versetzen(weit, START)
    gross2 = maesse(huelle(ring2))
    kante = np.roll(alles, -1, 0) - alles
    aussen = np.stack([kante[:, 1], -kante[:, 0]], 1) / np.maximum(np.linalg.norm(kante, axis=1, keepdims=True), 1e-9)
    weg = ((weit[:, None] - alles[None]) * aussen[None]).sum(2).max(1)
    # Nachbarhaut darf sich nicht gegen das Ohr bewegen
    kopfgewicht = None
    if kid == koerper.id:
        nahe = np.linalg.norm(koerper.kv - ansatz, axis=1) < 70
        kopfgewicht = float(koerper.kw[nahe, koerper.namen.index("Head")].min())
    return {
        "netz": name, "ansatz_ecken": len(rand), "ansatz_zur_kopfoeffnung_max": naht,
        "punkte_koerper": punkte, "punkte_kopf": {k: lokal(o) for k, o in punkte.items()},
        "ansatz_ebene_kopf": {"mitte": lokal(m), "u": kopfinv[:3, :3] @ u, "w": kopfinv[:3, :3] @ w, "normale": kopfinv[:3, :3] @ n},
        "ueberstand_ueber_haut_max": float(d.max()), "laenge_ansatz_spitze": lang,
        "austritt_nach_hinten_grad": float(np.degrees(np.arctan2(-achse[2], np.hypot(achse[0], achse[1])))),
        "austritt_nach_aussen_grad": float(np.degrees(np.arctan2(achse[0] * z, achse[1]))),
        "schnitte_nach_tiefe": schnitte, "schnitte_zur_spitze": quer, "engster_querschnitt": min(quer, key=lambda c: c["breite"] * c["dicke"]) if quer else None,
        "durchlass_start": {"zugabe": START, "laenge": gross[0], "breite": gross[1], "winkel_in_ansatzebene_grad": gross[2],
                            "umriss_uw": ring, "umriss_kopf": lokal(m + np.column_stack([ring, haut(ring) + STOFF[1]]) @ ebene.T)},
        "engste_stelle": {"luft_stoffkante": a, "ort_stoff_kopf": lokal(ort), "ort_ohr_kopf": lokal(nah), "ort_stoff_koerper": ort, "ort_ohr_koerper": nah, "tiefe": tiefe,
                          "luft_mit_umschlag_bis_12mm": b[0], "tiefe_umschlag": b[3], "ort_umschlag_koerper": b[1]},
        "durchlass_mit_ueberhang": {"zugabe": START, "laenge": gross2[0], "breite": gross2[1], "winkel_in_ansatzebene_grad": gross2[2], "umriss_uw": ring2,
                                    "umriss_kopf": lokal(m + np.column_stack([ring2, haut(ring2) + STOFF[1]]) @ ebene.T),
                                    "ueberhang_max": float(weg.max()), "ueberhang_ort_uw": weit[weg.argmax()],
                                    "luft_mit_umschlag": {f"{z:.0f} mm Zugabe": x[0] for z, x in c.items()}, "engster_ort_koerper": c[START][1]},
        "zugabe_probe": probe,
        "zugabe_fuer_2mm_mit_umschlag": next((e["zugabe"] for e in probe if e["luft_mit_umschlag"] >= 2), None),
        "zugabe_fuer_4mm_mit_umschlag": next((e["zugabe"] for e in probe if e["luft_mit_umschlag"] >= 4), None),
        "kleinstes_kopfgewicht_im_umkreis_70mm": kopfgewicht,
    }, ebene, m, (vz, fz, x, fo, ring, ring2, haut)


def main():
    ordner = Path(sys.argv[1])
    kid = ordner.parent.name
    k = Koerper(kid)
    kopfinv = k.g.inverse()[k.namen.index("Head")]
    bilder = []
    for seite in "lr":
        koepfe, huellen = {}, []
        bezug = None
        for i in "1234":
            e, ebene, m, netz = vermessen(kid[:-1] + i, seite, k, kopfinv)
            bilder.append((seite, kid[:-1] + i, e, ebene, m, netz))
            koepfe[kid[:-1] + i] = e
            bezug = bezug or (ebene, m)
            # alle vier Durchlässe in die Ebene von Kopf 1 legen
            o = np.array(e["durchlass_mit_ueberhang"]["umriss_kopf"])
            o = (np.linalg.inv(kopfinv[:3, :3]) @ (o / 1000 - kopfinv[:3, 3]).T).T * 1000
            huellen.append(huelle((o - bezug[1]) @ bezug[0][:, :2]))
        g = huelle(np.vstack(huellen))
        a, b, w = maesse(g)
        x = [np.array(e["punkte_koerper"]["ansatz_mitte"]) for e in koepfe.values()]
        aus = {"gruppe": kid[:-1], "seite": seite, "einheit": "mm", "raum": "punkte_kopf und umriss_kopf im lokalen Raum des Gelenks Head, punkte_koerper im Binderaum des Körpers",
               "annahmen": ["Köpfe 2 bis 4 haben keine eigene Körperdatei. Maß und Ort sind von Kopf 1 übernommen.",
                            "Stoff 4 bis 8 mm über der Haut, Saum bis 12 mm. Zugabe 4 mm laut Plan.",
                            "Ohr und umliegende Haut hängen allein an Head. Gegenüber einem ebenfalls allein an Head gebundenen Lochrand ändert sich in keiner Pose etwas."],
               "koepfe": koepfe,
               "gemeinsamer_durchlass_in_ebene_von_kopf_1": {"laenge": a, "breite": b, "winkel_grad": w, "umriss_uw": g,
                                                               "streuung_ansatz_mitte": np.ptp(np.array(x), axis=0)}}
        schreiben(ordner / f"ohr_{seite}.json", rund(aus, 2))
        for n, e in koepfe.items():
            t = {c["tiefe"]: c for c in e["schnitte_nach_tiefe"]}
            print(n, seite, "naht", round(e["ansatz_zur_kopfoeffnung_max"], 2), "schnitt6 %.1fx%.1f" % (t[6]["laenge"], t[6]["breite"]), "loch %.1fx%.1f" % (e["durchlass_start"]["laenge"], e["durchlass_start"]["breite"]),
                  "eng %.2f/%.2f" % (e["engste_stelle"]["luft_stoffkante"], e["engste_stelle"]["luft_mit_umschlag_bis_12mm"]), "bei", np.round(e["engste_stelle"]["ort_umschlag_koerper"]),
                  "MIT", {a: (round(b, 1) if isinstance(b, float) else {k: round(q, 1) for k, q in b.items()}) for a, b in e["durchlass_mit_ueberhang"].items() if a in ("laenge", "breite", "ueberhang_max", "luft_mit_umschlag")}, "zug", e["zugabe_fuer_2mm_mit_umschlag"], e["zugabe_fuer_4mm_mit_umschlag"],
                  "ueber", round(e["ueberstand_ueber_haut_max"], 1), "gew", e["kleinstes_kopfgewicht_im_umkreis_70mm"], flush=True)
        print("gemeinsam", seite, round(a, 1), round(b, 1), np.ptp(np.array(x), axis=0).round(1))
    if len(sys.argv) > 2:
        tafel(bilder, Path(sys.argv[2]))


def tafel(bilder, ziel):
    """Oben je Ohr der Blick senkrecht auf den Ansatz, unten der Schnitt durch die engste Stelle."""
    from PIL import Image, ImageDraw
    from g1_tafel import malen, schrift
    from g1_glb import schnitt
    if ziel.exists():
        raise FileExistsError(ziel)
    b, h, s = 470, 520, 4.1
    aus = Image.new("RGB", (4 * b, 4 * h + 70), (246, 246, 246))
    for nr, (seite, name, e, ebene, m, (v, f, x, fo, ring, ring2, haut)) in enumerate(bilder):
        spalte, zeile = nr % 4, nr // 4 * 2
        u, w, n = ebene.T
        nah = f[(np.linalg.norm(v[f].mean(1) - m, axis=1) < 130)]
        ve, fe = np.vstack([v, x]), np.vstack([nah, fo + len(v)])
        farbe = np.vstack([np.tile([222., 200, 184], (len(nah), 1)), np.tile([232., 160, 140], (len(fo), 1))])
        im, p = malen(ve, fe, farbe, np.cross([0, 1, 0], n) / np.linalg.norm(np.cross([0, 1, 0], n)), np.cross(n, np.cross([0, 1, 0], n)) / np.linalg.norm(np.cross([0, 1, 0], n)), n, m, s, b, h)
        z = ImageDraw.Draw(im)
        for r, c in ((ring, (30, 90, 200)), (ring2, (190, 20, 20))):
            o = m + np.column_stack([r, haut(r) + 8]) @ ebene.T
            z.line([p(q) for q in np.vstack([o, o[:1]])], fill=c, width=2)
        q = np.array(e["engste_stelle"]["ort_umschlag_koerper"])
        c = p(q)
        z.ellipse([c[0] - 6, c[1] - 6, c[0] + 6, c[1] + 6], outline=(0, 120, 40), width=3)
        d, g = e["durchlass_start"], e["durchlass_mit_ueberhang"]
        z.text((6, 6), f"{name}, {'linke' if seite == 'l' else 'rechte'} Körperseite\nblau 4 mm ringsum {d['laenge']:.0f} × {d['breite']:.0f}\nrot mit Überhang {g['laenge']:.0f} × {g['breite']:.0f}", fill=(20, 20, 20), font=schrift(18))
        aus.paste(im, (spalte * b, 70 + zeile * h))
        # Schnitt: Ebene durch die engste Stelle, quer zum Lochrand
        c2 = np.array([(q - m) @ u, (q - m) @ w])
        r = c2 / np.linalg.norm(c2)
        quer3 = r[0] * u + r[1] * w
        nn = np.cross(quer3, n)
        im = Image.new("RGB", (b, h), (255, 255, 255))
        z = ImageDraw.Draw(im)
        ms = 5.
        pt = lambda o: (b * .5 + ((o - m) @ quer3) * ms, h * .72 - ((o - m) @ n) * ms)  # noqa: E731
        for vv, ff, farb in ((v, f, (150, 110, 80)), (x, fo, (220, 60, 40))):
            for a in schnitt(vv, ff, m, nn):
                z.line([pt(a[0]), pt(a[1])], fill=farb, width=3)
        for rg, farb in ((ring, (30, 90, 200)), (ring2, (190, 20, 20))):
            for vz in (1, -1):
                k = rg @ r * vz
                neben = np.abs(rg @ np.array([-r[1], r[0]]))
                wahl = np.where(k > 0, neben, 1e9).argmin()
                start = np.abs(rg[wahl] @ r)
                for tt, breite in ((4., 40), (8., 40), (12., 5)):
                    uw = np.array([(start + i) * r * vz for i in np.arange(0, breite, 2.)])
                    o = m + np.column_stack([uw, haut(uw) + tt]) @ ebene.T
                    if farb[0] > 100 or tt == 12:
                        z.line([pt(a) for a in o], fill=farb, width=2)
                    if tt == 12:
                        o0 = m + np.concatenate([uw[0], [haut(uw[:1])[0] + 4]]) @ ebene.T
                        z.line([pt(o0), pt(o[0])], fill=farb, width=2)
        z.text((6, 6), f"Schnitt durch die engste Stelle\nLuft zum Umschlag: blau {e['engste_stelle']['luft_mit_umschlag_bis_12mm']:.1f} mm,\nrot {g['luft_mit_umschlag']['4 mm Zugabe']:.1f} mm", fill=(20, 20, 20), font=schrift(18))
        aus.paste(im, (spalte * b, 70 + (zeile + 1) * h))
    ImageDraw.Draw(aus).text((12, 14), "Elbenohren: Lochrand auf der Stoffaußenseite. Rot = um den Überhang geweitet, blau = 4 mm ringsum laut Plan, grün = engste Stelle. Braun Kopfhaut, rot im Schnitt Ohr.", fill=(20, 20, 20), font=schrift(20))
    aus.save(ziel)


if __name__ == "__main__":
    main()
