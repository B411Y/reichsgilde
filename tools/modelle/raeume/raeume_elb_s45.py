"""Hinterzimmer und Bibliothek fuer die Wohnhaeuser Elb, Stufe 4 (Stadtpalais) und 5 (Stadthof).

    blender -b --factory-startup --python tools/modelle/raeume/raeume_elb_s45.py -- --haus=wohnhaus_elb_s<4|5>_g1 --raum=hinterzimmer|bibliothek
            [--ziel=<ordner>] [--ohne-ao]

Eigener Einstieg, weil raeume_s45.py (volksneutral, nur fuer Mensch erprobt) die Schicht der Elben nicht kennt: `raeume_elb_s23.py` legt seine Schicht (Zimmertuer
2,10 m, Blick 1,72 m, Blatt raeume_innen_trim_elb, Gruppe wohnhaus_elb_raeume_innen, Balkenkranz, Bibliothek rechteckig mit Bruestungsstange an den Pfosten der Tuer)
nur in seinem `__main__`-Zweig an; dieser Einstieg wiederholt ihn und setzt wie raeume_s45.py den Versatz der Module aus wohnhaus_elb_s45_masse.py.
Die Module sind dieselben wie in Stufe 3 (Platz „hinterzimmer_s23“ und „bibliothek_s23“ im Atlas der Raeume der Elben): nichts wird neu gebacken (--ohne-ao), der Raeume-Atlas bleibt unveraendert.
"""
import os
import sys

sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "neubau"))
import raeume_elb_s23 as E                                                # noqa: E402
import wohnhaus_elb_s45_masse as masse                                    # noqa: E402

if __name__ == "__main__":
    M, R = E.M, E.R
    E.schicht_anlegen()
    opt = R.optionen()
    import raeume_s23
    raeume_s23.DACH_BIBLIOTHEK = False
    import raum_bibliothek
    alt_raum = raum_bibliothek.baue_raum

    def raum():
        """Wie raeume_elb_s23 (Brueststange der Taefelung endet an den Pfosten der verlegten Tuer)."""
        r = alt_raum()
        _w, (t0, t1) = M.RAUM_TUER["Bibliothek"]
        a, b = t0 - 0.07, t1 + 0.07
        neu, geteilt = [], 0
        for pts, uv, st, fa, gl in r.flaechen:
            ys = [p.y for p in pts]
            if (len(pts) == 4 and all(-M.IX - 0.01 <= p.x <= -M.IX + 0.05 for p in pts) and all(M.Z_BODEN + 0.6 <= p.z <= M.Z_BODEN + 1.2 for p in pts)
                    and min(ys) < a and max(ys) > b):
                stuecke = E.teile_y(pts, uv, (a, b))
                if stuecke:
                    neu += [(q, u, st, fa, gl) for q, u in stuecke if not a < sum(p.y for p in q) / 4 < b]
                    geteilt += 1
                    continue
            neu.append((pts, uv, st, fa, gl))
        r.flaechen = neu
        print(f"RAUM Brueststange an der Tuer geteilt: {geteilt} Flaechen")
        return r
    raum_bibliothek.baue_raum = raum
    HM = raeume_s23.HM
    HM.stufe_setzen = lambda stufe: None
    HM.raum_versatz = lambda form, stufe, raum_: masse.modul_versatz(stufe, 1 if raum_ == "hinterzimmer" else 2)
    if "ziel" in opt: raeume_s23.ZIEL = opt["ziel"]
    raeume_s23.main()
