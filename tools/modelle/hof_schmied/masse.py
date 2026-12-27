"""Maße, Farben, Oberflächen und Grenzen des Hofes hinter der Schmiede (PLAN_BAU.md, Abschnitte 1, 5 und 7).

Ohne bpy und ohne numpy, damit alle vier Skripte sie lesen können.
Koordinaten beim Bauen (Sculta und Blender): x quer, y nach hinten, z oben. Im Spiel (glTF): x quer, y oben, z = -y
(zur Straße). Die Lagen stehen in Metern des Hausmodells.
"""

# Farben sRGB 0..255, Schicht = Name in game/daten/materialbibliothek.json (None = keine), Art = game/daten/materialarten.json.
# Das Spiel legt seine Struktur normiert auf die Eckenfarbe: die Farbe hier ist die mittlere Farbe im Spiel.
STOFFE = {
    "holz": ((97, 72, 46), "fachwerkholz", "holz"),
    "holz_alt": ((84, 69, 51), "bretter", "bretter"),
    "bretter": ((117, 105, 87), "bretter", "bretter"),
    "schnittholz": ((142, 110, 73), "fachwerkholz", "holz"),
    "fachwerk": ((77, 58, 43), "fachwerkholz", "holz"),
    "totholz": ((94, 81, 68), "bretter", "bretter"),
    "scheitholz": ((153, 122, 84), None, "holz"),
    "rinde": ((76, 56, 39), "rinde", "holz"),
    "stapel": ((122, 96, 68), None, "holz"),            # Holzstoß aus der Ferne: Schnittflächen und Rinde gemischt
    "zaun_pfosten": ((71, 46, 26), "fachwerkholz", "holz"),   # wie die Zaunpfosten am Haus gemessen
    "zaun_riegel": ((114, 80, 48), "fachwerkholz", "holz"),   # wie die Zaunriegel am Haus gemessen
    "haustein": ((133, 129, 120), "quader", "mauer"),
    "sandstein_alt": ((127, 122, 112), "quader", "mauer"),
    "schleifstein": ((176, 161, 136), "sandstein", "mauer"),
    "schleifstaub": ((128, 118, 101), "sandstein", "mauer"),
    "fels": ((118, 112, 101), "fels", "fels"),                # Plattenweg: warmer Sandstein wie auf der Tafel
    "fels_dunkel": ((100, 95, 86), "fels", "fels"),
    "fels_fern": ((111, 106, 96), "fels", "fels"),
    "ziegel": ((149, 95, 75), "ziegelstein", "mauer"),
    "lehm": ((188, 162, 126), "lehmputz", "keine"),
    "russ": ((29, 25, 24), "kalkputz", "keine"),
    "schiefer": ((74, 90, 120), "schiefer", "schiefer"),      # am Spielbild an den Farbton des Schieferdachs der Stufe 3 angeglichen
    "eisen": ((52, 52, 55), "eisen", "keine"),                # Beschläge
    "alteisen": ((64, 61, 62), "eisen", "keine"),             # dunkel wie auf der Tafel; hell nur die Oberkanten (KANTENLICHT)
    "stange": ((80, 84, 98), "eisen", "keine"),             # blaugrau wie auf der Tafel
    "rost": ((92, 58, 38), "eisen", "keine"),
    "messing": ((203, 162, 89), "eisen", "keine"),
    "kohle_staub": ((36, 34, 34), "fels", "fels"),
    "kohle": ((57, 57, 62), "fels", "fels"),
    "kohle_glanz": ((90, 92, 100), "fels", "fels"),
    "erde": ((69, 51, 34), None, "boden"),
    "salbei": ((108, 119, 101), "laub", "laub"),
    "laub": ((60, 82, 43), "laub", "laub"),
    "kraut": ((87, 112, 51), "laub", "laub"),
    "bluete_fern": ((82, 73, 121), "laub", "laub"),
    "wasser": ((60, 82, 91), None, "keine"),           # wie auf der Tafel; der Pfützenstoff wurde im Spiel fast schwarz
    "wasser_fern": ((60, 82, 91), None, "keine"),
    "wasser_trog": ((36, 50, 72), None, "keine"),            # der offene Trog liegt im Licht, darum dunkler als die Tonne
}

# Eigene Stoffe (nicht in „Farben“): Name im Modell, sRGB-Farbe, Rauheit. Glut wie im Haus (eigene Werte in bau.py).
EIGENE = {
    "pflaster": ("Pflaster", (98, 84, 68), 0.95),          # Farbe am Haus gemessen (123/105/85) × 0,8
    "bluete": ("Laub hell", (82, 73, 121), 0.9),           # Ysopblüten; verdorren im Winter von selbst
    "glut": ("Glut", (206, 86, 22), 0.35),
}
ERLAUBTE_STOFFE = ("Farben", "Pflaster", "Glut", "Laub hell")
# Eisen: Flaechen, die nach oben zeigen (Normale z > 0,7), so viel heller als die Grundfarbe (helle Kanten, dunkle Seiten)
KANTENLICHT = {"alteisen": 1.6, "stange": 1.35}

# Stufe, Dreiecke nah / fern (höchstens), Maß B x T x H (m, vor dem Drehen). Stufe 0 = Tor (Stufe 2 und 3).
STUECKE = {
    "Kohlehaufen": (1, 1500, 60, (3.0, 2.1, 1.2)),
    "Scheitwand": (1, 1379, 60, (2.5, 0.6, 1.6)),
    "Hackklotz": (1, 176, 24, (1.6, 1.3, 1.4)),
    "Scheite": (1, 336, 0, (1.2, 1.1, 0.4)),
    "Regentonne": (1, 600, 30, (0.8, 0.8, 1.1)),
    "Alteisen": (1, 830, 60, (2.5, 1.6, 1.5)),
    "Kohleschuppen": (2, 1936, 130, (3.5, 3.0, 2.8)),
    "Schleifstein": (2, 592, 60, (2.0, 1.2, 1.5)),
    "Stangengestell": (2, 504, 60, (3.2, 0.8, 1.6)),
    "Loeschtrog": (2, 126, 30, (1.9, 0.9, 0.6)),
    "Plattenweg": (2, 484, 68, (10.7, 2.7, 0.08)),
    "Pflasterhof": (3, 20, 20, (15.0, 4.9, 0.05)),
    "Schmelzofen": (3, 1800, 180, (2.9, 2.4, 3.9)),
    "Truhe": (3, 544, 48, (1.3, 0.8, 0.8)),
    "Bank": (3, 60, 36, (1.9, 0.4, 0.5)),
    "Kraeuterbeet": (3, 1300, 60, (3.4, 0.7, 0.7)),
    "Zauntor": (0, 300, 36, (1.5, 0.2, 1.65)),
    "Torstufe": (0, 12, 12, (1.3, 0.3, 1.3)),
}
# Fern fehlen Kanten und Kleinteile, die großen Flächen wirken im Spiel heller als nah (gemessen bei Zoom 46: Bank 1,56-fach, Ofen 1,26,
# Ofendach 1,33). Diese Faktoren auf die Eckenfarbe gleichen das aus, damit der Wechsel nah und fern nicht springt.
FERN_HELL = {"Bank_Fern": 0.88, "Schmelzofen_Fern": 0.84, "Scheitwand_Fern": 0.62, "Kohlehaufen_Fern": 0.70, "Stangengestell_Fern": 0.75,
             "Kohleschuppen_Fern": 0.92, "Regentonne_Fern": 0.76, "Kraeuterbeet_Fern": 0.90, "Alteisen_Fern": 0.66, "Schleifstein_Fern": 0.86,
             "Truhe_Fern": 0.88, "Hackklotz_Fern": 0.73, "Plattenweg_Fern": 0.86}

# Aus vorhandenen Modellen übernommen (nur Stoffe zusammengelegt); ihre Unterseiten fehlen in der Vorlage.
UEBERNOMMEN = {
    "Scheitwand": ("props/fuellung_holzplatz", "Scheitwand", ()),
    "Hackklotz": ("props/fuellung_holzplatz", "Hackklotz", ()),
    "Loeschtrog": ("props/fuellung_wasserstelle", "WassertrogStein", ("Holz alt",)),   # ohne Pfosten und Auslauf
}

# Grenzen je Hof (Abschnitt 7): Dreiecke mit Tor und Stoffe, nah und fern
HOF_DREIECKE = (5500, 1200)
HOF_STOFFE = (4, 3)
STUFE_NAH_HOECHSTENS = 4900    # je Stufe ohne Tor (Schritt 1)

# Aufstellung wie auf der Tafel (x, z im Hausmodell, Drehung in Grad): nur für Ansichten und Prüfung.
AUFSTELLUNG = {
    1: [("Scheitwand", -7.1, -4.6, 90), ("Hackklotz", -5.45, -5.25, 20), ("Regentonne", -3.45, -2.64, 0),
        ("Scheite", -3.95, -5.55, 0), ("Alteisen", 0.95, -2.68, 0), ("Kohlehaufen", 5.35, -5.0, 0)],
    2: [("Plattenweg", 0.0, 0.0, 0), ("Kohleschuppen", 4.85, -2.97, 0), ("Schleifstein", 0.95, -5.25, -12),
        ("Stangengestell", -2.35, -2.56, 0), ("Loeschtrog", -6.72, -4.75, -90)],
    3: [("Pflasterhof", 0.0, 0.0, 0), ("Schmelzofen", 4.9, -3.18, 0), ("Bank", -0.05, -2.46, 0),
        ("Truhe", -2.65, -2.52, 0), ("Kraeuterbeet", -6.82, -4.72, 90)],
}
HAEUSER = {1: "gebaeude/neubau/schmied_s1_flach", 2: "gebaeude/neubau/schmied_s2", 3: "gebaeude/neubau/schmied_s3"}

# Tor (Abschnitt 5): Nullpunkt im Haus, Sockelkante, Pfostenmitte links und rechts
TOR_X, TOR_Z, TOR_KANTE, TOR_PFOSTEN = -5.095, -6.72, -6.92, 0.66
# Riegel im Torfeld, am Haus gemessen (plan_mess/torfeld.py): y quer zum Zaun (Bau-Koordinaten, Zaunachse = 0), Höhen
RIEGEL_Y = (-0.039, 0.040)
RIEGEL_Z = ((0.250, 0.396), (0.718, 0.863), (1.018, 1.163))
STUFE_AUFTRITT = 0.28

# Schmiedewand hinten (gemessen): y in Bau-Koordinaten relativ zum Alteisen (z = -2,10 im Haus)
ALTEISEN_WAND_Y = -0.58

# Ofen: Rauchpunkt aus PLAN_BAU.md (Hausmaße) und Lage der Feuerstelle im Stück
OFEN_Y = 0.36

# Pflaster der Stufe 3 (Bau-Koordinaten x, y) und Plattenweg der Stufe 2
PFLASTER_ECKEN = [(-7.52, 2.16), (2.32, 2.16), (2.32, 1.72), (7.50, 1.72), (7.50, 6.58), (-7.52, 6.58)]
WEG_LINIE = [(-5.05, 2.98), (-4.80, 3.50), (-3.9, 3.78), (-1.6, 3.80), (1.6, 3.86), (3.4, 4.15), (5.0, 4.55)]
WEG_HALB = 0.66

# Bodenbild (Abschnitt 2): Fläche im Haus, Bildgröße, Deckkraft der zwei Lagen
BODEN_BREITE, BODEN_TIEFE, BODEN_BILD = 19.2, 17.0, 1024
BODEN_MIX = 0.95                    # AlbedoMix des Hofbildes im Spiel (Schritt 2)
ALTFLECK = "texturen/bodenflecke/bodenfleck_schmiede_gross.png"
ALTFLECK_MIX = 0.9                  # wie heute auf dem Sockel (Stadtansicht.Bodenfleck.cs)
SOCKEL_WELT = (16.0, 14.0)          # Sockelplatte der Schmiede (Welt, m)
FLECK_RAND = 0.09                   # weicher Rand des großen Flecks (BodenfleckRandGross)
HAUS_SKALA = (0.99875, 0.928571)    # so ist das Haus im Spiel gestreckt (x, z)
