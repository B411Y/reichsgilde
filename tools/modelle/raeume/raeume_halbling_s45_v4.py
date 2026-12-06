"""Fassung v4: Hinterzimmer und Bibliothek der Wohnhaeuser Halbling, Stufe 4 und 5, mit eigenen Raeumen in Halblingshoehe (1,95 m licht).

    blender -b --factory-startup --python tools/modelle/raeume/raeume_halbling_s45_v4.py -- --haus=wohnhaus_halbling_s4_g1 --raum=hinterzimmer|bibliothek
            [--ziel=<ordner>] [--ao=<ordner>] [--ohne-ao] [--bilder=<ordner>] [--proben=<n>]

Grundlage ist raeume_halbling_s23.py (Halblingsregel: Tisch 0,56, Sitz 0,30, Pult 0,85, Blick 1,02, Blatt raeume_innen_trim_halbling); dieses Skript setzt
danach die Masse auf Halblingshoehe (PLAN_H1_NIEDRIGER.md): Decke 1,95 m ueber dem Fussboden (Menschen 2,40), Zimmertuer 0,90 x 1,70, Fenster
Bruestung 0,70 / Sturz 1,55, oberstes Regalbrett 1,55 (Regal 1,68), Waffenstaender, Wandborde, Garderobe und Stuhllehnen niedriger. Das Modul ist in s4 und s5
gleich (Versatz aus wohnhaus_halbling_s45_masse.modul_versatz); es wird einmal je Raum gebaut und gebacken, das Haus der Stufe 5 entsteht aus der GLB der
Stufe 4 durch reine Verschiebung (raum_verschieben.py, UV2 und AO bleiben).

AO: zwei NEUE Zellen im Atlas wohnhaus_halbling_raeume_innen_ao_atlas.png (Plaetze hinterzimmer_s45h = 0, bibliothek_s45h = 1; frei waren sie im
Repo-Stand, die Zellen 2 und 3 der s2/s3-Raeume bleiben bitgleich). Grund: Blender 5.2 legt die Smart-UV-Inseln anders an als 4.5, ein neu gebautes Modul
passt nicht zu den im Repo gebackenen Zellen hinterzimmer_s23 / bibliothek_s23.
"""
import os
import sys

sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "neubau"))
import raeume_halbling_s23 as RH                                           # noqa: E402
import raeume_masse as M                                                   # noqa: E402
import wohnhaus_halbling_s45_masse as MASSE                                # noqa: E402

LICHT = MASSE.MODUL_LICHT          # 1,95
ZIMMERTUER_H = 1.70                # Halblingstuer (Stube und Raeume gleich)

if __name__ == "__main__":
    RH.schicht_anlegen()
    R = RH.R
    opt = R.optionen()
    if "_s4_" not in opt.get("haus", "") and "_s5_" not in opt.get("haus", ""):
        raise SystemExit("Halblinge: Raeume der Stufen 4 und 5 (--haus=wohnhaus_halbling_s4_g1 oder _s5_g1)")
    import raeume_s23
    raeume_s23.DACH_BIBLIOTHEK = False
    HM = raeume_s23.HM

    # -- Masse auf Halblingshoehe (nach dem Import von raeume_s23, das die Masse der Menschen setzt) --------------------------------------------
    M.DECKE = M.Z_BODEN + LICHT                                            # 2,10 (Unterseite der Deckenbretter)
    M.DECKENBALKEN = 0.14
    M.TUER_H = ZIMMERTUER_H
    zf = (M.Z_BODEN + MASSE.FENSTER_Z_REL[0], M.Z_BODEN + MASSE.FENSTER_Z_REL[1])   # 0,85 / 1,70 im Modul
    M.FENSTER_EG = [("vorn_eg", a, zf) for a, _ in HM.MODUL_FENSTER_VORN] + [("rechts_eg", HM.MODUL_FENSTER_RECHTS[0], zf)]
    M.BI_BRETTER = (0.10, 0.40, 0.68, 0.96, 1.26, 1.55)                    # oberstes Brett 1,55 m ueber dem Fussboden
    M.BI_REGAL_H = 1.68
    M.BI_LEITER = (M.BI_LEITER[0], M.Z_BODEN + 1.50, M.BI_LEITER[2])
    M.BI_BEISTELL = (M.BI_BEISTELL[0], M.BI_BEISTELL[1], 0.45)
    M.HZ_BORDE = (M.HZ_BORDE[0], M.HZ_BORDE[1], (1.15, 1.45))
    import raum_hinterzimmer as QH
    QH.HZ_LEHNE = 0.80
    QH.WAFFEN_HOCH = (1.20, 0.98, 1.08, 1.55, 1.40)
    QH.GARDEROBE_HOCH = 1.35
    import raum_bibliothek as QB
    QB.STUHL = (0.30, 0.40, 0.38, 0.80)
    raeume_s23.FIG_H, raeume_s23.FIG_H2, raeume_s23.FIG_B = 1.045, 1.045, 0.32                         # Massfigur Halbling in den Kontrollbildern

    alt_raum = QB.baue_raum

    def raum():
        """Wie in Stufe 3: die Brueststange der Taefelung an der linken Wand endet an den Pfosten der dorthin verlegten Tuer."""
        r = alt_raum()
        _w, (t0, t1) = M.RAUM_TUER["Bibliothek"]
        a, b = t0 - 0.07, t1 + 0.07
        neu, geteilt = [], 0
        for pts, uv, st, fa, gl in r.flaechen:
            ys = [p.y for p in pts]
            if (len(pts) == 4 and all(-M.IX - 0.01 <= p.x <= -M.IX + 0.05 for p in pts) and all(M.Z_BODEN + 0.6 <= p.z <= M.Z_BODEN + 1.2 for p in pts)
                    and min(ys) < a and max(ys) > b):
                stuecke = RH.teile_y(pts, uv, (a, b))
                if stuecke:
                    neu += [(q, u, st, fa, gl) for q, u in stuecke if not a < sum(p.y for p in q) / 4 < b]
                    geteilt += 1
                    continue
            neu.append((pts, uv, st, fa, gl))
        r.flaechen = neu
        print(f"RAUM Brueststange an der Tuer geteilt: {geteilt} Flaechen")
        return r
    QB.baue_raum = raum

    # -- eigene Zellen im Atlas der Raeume (hinterzimmer_s45h = 0, bibliothek_s45h = 1); Atlas in --ao=<ordner> -------------------------------------
    import wohnhaus_mensch_s1_g1 as W
    if "ao" in opt: W.ZIEL_TEXTUR = opt["ao"]
    alt_uv = R.uv2_und_ao
    R.uv2_und_ao = lambda gruppen, raum_, **kw: alt_uv(gruppen, raum_.replace("_s23", "_s45h"), **kw)
    HM.stufe_setzen = lambda stufe: None
    HM.raum_versatz = lambda form, stufe, raum_: MASSE.modul_versatz(stufe, 1 if raum_ == "hinterzimmer" else 2)
    if "ziel" in opt: raeume_s23.ZIEL = opt["ziel"]
    raeume_s23.main()
