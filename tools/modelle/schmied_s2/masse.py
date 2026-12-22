"""Schmiede (Stufe 2): Maßplan. Sculta-Koordinaten wie Stufe 1 (Hallenmitte, Straße bei -y, EG bei z=0).
Spiel = (x-2,55 | z+0,30 | 1,45-y). Aufruf: python -I -B masse.py <neuer Planordner> schreibt masse.json und grundriss.svg."""
from pathlib import Path
import json,sys

def spiel(x,y,z=0.0):
    return (round(x-2.55,3),round(z+.30,3),round(1.45-y,3))

def sculta(X,Z,Y=.30):
    return (round(X+2.55,3),round(1.45-Z,3),round(Y-.30,3))

# Haupthaus wie Stufe 1 (9,60 x 7,10 m Außenmaß im EG).
HAUS=(-4.80,4.80,-3.55,3.55)
# Ostflügel, Spiel X 2,25..7,35 und Z -1,60..4,60.
FX0,FX1=4.813,9.90          # Westseite 13 mm vor der Hallenwand (vorstehende Eckquader der Halle)
FY0,FY1=-3.15,3.05          # Straßengiebel und Rückwand (Außenflucht)
WAND=.30
FH=2.58                     # Traufwand bis Oberkante Mauer
FIRST_X=7.35
DACH_K=.60                  # Neigung 31° (tan), Westanschluss unter den Knaggen der Halle
DACH_BASIS=FH+.15           # Unterkante Schalung über der Mauerflucht
FIRST_Z=DACH_BASIS+(FX1-FIRST_X)*DACH_K   # Unterkante Schalung am First
UEBER_O=.35                 # Traufüberstand Ost
UEBER_G=.25                 # Ortgang vorn und hinten
# Pfetten (x, z-Mitte, Breite, Höhe): Fußpfette auf der Ostmauer, Wandpfette an der Halle über dem Durchgang, Firstpfette.
# Die Sparren (Höhe 0,14 m quer, Oberkante 8 mm unter der Schalung) liegen auf bzw. enden an den Pfetten.
PFETTEN=[(FX1-.14,FH+.075,.28,.15),(FX0+.08,2.585,.16,.15),(FIRST_X,FIRST_Z-.30,.16,.16)]
# Übergang Halle -> Flügel (bisherige Hoftoröffnung)
UEBERGANG=(.14,1.84,2.48)   # y-Mitte, Breite, Höhe
# Nebentor im Straßengiebel. Linke Hälfte geschlossen, rechte offen nach innen auf das Rad.
NEBENTOR=(7.55,2.00,2.20)   # x-Mitte, Breite, Höhe
GIEBELFENSTER=(FIRST_X,.56,.56,3.30)  # x, Breite, Höhe, Mitte z
OSTFENSTER_Y=-1.80           # aus der Hallenostwand versetzt (Licht_4); 12 cm Abstand zu den langen Eckquadern der Südostecke
# Schleifplatz (Platz 3)
RAD=(8.00,-1.20)             # Radmitte, Spiel X 5,45 / Z 2,65; 1,35 m freier Torweg zwischen Nebentor und Tretbrett
RAD_D=.76
ARBEITER3=(RAD[0]-.60,RAD[1])  # Blick +x
ABLAGE3=(RAD[0]-.50,RAD[1]+.50)  # Ablage links vom Arbeiter, 0,51 m Reichweite (S1 ca. 0,5 m)
# Vorhaltung Stufe 3, nur bemaßt, nichts gebaut
S3_FLAECHE=(6.60,9.40,.85,2.70)   # Spiel X 4,05..6,85 / Z -1,25..0,60
S3_BEDIEN_Y=-.35                   # Bedienraum bis Spiel Z 1,80
S3_ABZUG=(8.50,2.05)               # Achse Spiel X 5,95 / Z -0,60
S3_SCHACHT=(1.30,1.20)
# Gaube (Wahl A) auf der vorderen Hauptdachfläche über dem rechten Fassadenfeld
GAUBE=(3.00,1.60)            # x-Mitte, Breite
GAUBE_Y=(-2.55,-1.55)        # Front und Rückkante der Wangen
GAUBE_TRAUFE=8.25
# Halt (unverändert)
ANKER_TUER=(-4.10,.30,5.25)
ANKER_KARREN=(-4.10,0,6.30)

def sparren_fluegel():
    """Sparrenlagen des Flügeldachs (y), Feld der S3-Schachtachse bleibt frei."""
    # Hinter y=1,35 trägt die Rückwand; das Feld der S3-Schachtachse (y 1,45..2,65) bleibt ohne Sparren.
    ys=[FY0-UEBER_G+.08,-2.30,-1.35,-.40,.55,1.35,FY1+UEBER_G-.08]
    return ys

def daten():
    d={k:v for k,v in globals().items() if k.isupper()}
    d['FIRST_Z']=round(FIRST_Z,4)
    d['spiel']={
        'Fluegel':[spiel(FX0,FY1),spiel(FX1,FY0)],
        'First_Fluegel_oben':spiel(FIRST_X,0,FIRST_Z+.30),
        'Rad':spiel(*RAD,.72),'Arbeiter_3':spiel(*ARBEITER3),'Ablage_3':spiel(*ABLAGE3,.44),
        'S3_Flaeche':[spiel(S3_FLAECHE[0],S3_FLAECHE[3]),spiel(S3_FLAECHE[1],S3_FLAECHE[2])],
        'S3_Abzug':spiel(*S3_ABZUG),
        'Uebergang':spiel(4.65,UEBERGANG[0]),'Nebentor':spiel(NEBENTOR[0],FY0)}
    sy=[y for y in sparren_fluegel()]
    ax,ay=S3_ABZUG;bx,by=S3_SCHACHT
    d['pruef_s3_sparren_frei']=all(abs(y-ay)>by/2+.07 for y in sy)
    d['pruef_s3_first_frei']=abs(ax-FIRST_X)>bx/2
    d['pruef_rad_ausserhalb_s3']=RAD[1]+.5<S3_FLAECHE[2]
    return d

def svg(d):
    s=40  # px je m
    def P(x,y):return (x+6.2)*s,(y+6.0)*s
    def rect(x0,x1,y0,y1,f,st='#222',w=1,dash=''):
        a=P(x0,y0);b=P(x1,y1)
        return f'<rect x="{a[0]:.1f}" y="{a[1]:.1f}" width="{b[0]-a[0]:.1f}" height="{b[1]-a[1]:.1f}" fill="{f}" stroke="{st}" stroke-width="{w}" {dash}/>'
    def text(x,y,t,g=11):
        a=P(x,y);return f'<text x="{a[0]:.1f}" y="{a[1]:.1f}" font-size="{g}" font-family="sans-serif">{t}</text>'
    def kreis(x,y,r,f):
        a=P(x,y);return f'<circle cx="{a[0]:.1f}" cy="{a[1]:.1f}" r="{r*s:.1f}" fill="{f}" stroke="#222"/>'
    e=[rect(-5.45,10.55,-5.55,8.45,'#eee8d8','#888',1,'stroke-dasharray="6 4"'),
       rect(*HAUS,'#c9c2b4'),rect(HAUS[0]+.3,HAUS[1]-.3,HAUS[2]+.3,HAUS[3]-.3,'#f4f0e6'),
       rect(FX0,FX1,FY0,FY1,'#c9c2b4'),rect(FX0,FX1-WAND,FY0+WAND,FY1-WAND,'#f4f0e6'),
       rect(*S3_FLAECHE,'#f3c9a0','#b05a10',1.5,'stroke-dasharray="5 3"'),
       rect(S3_FLAECHE[0],S3_FLAECHE[1],S3_BEDIEN_Y,S3_FLAECHE[2],'none','#b05a10',1,'stroke-dasharray="2 3"'),
       rect(S3_ABZUG[0]-S3_SCHACHT[0]/2,S3_ABZUG[0]+S3_SCHACHT[0]/2,S3_ABZUG[1]-S3_SCHACHT[1]/2,S3_ABZUG[1]+S3_SCHACHT[1]/2,'none','#7a2a00',1.5),
       rect(4.45,4.85,UEBERGANG[0]-UEBERGANG[1]/2,UEBERGANG[0]+UEBERGANG[1]/2,'#fff','#222'),
       rect(NEBENTOR[0]-NEBENTOR[1]/2,NEBENTOR[0]+NEBENTOR[1]/2,FY0-.02,FY0+WAND+.02,'#fff','#222'),
       rect(NEBENTOR[0]-NEBENTOR[1]/2+.09,NEBENTOR[0]-.01,FY0+.10,FY0+.20,'#8a5a30','#222'),
       rect(NEBENTOR[0]+NEBENTOR[1]/2-.19,NEBENTOR[0]+NEBENTOR[1]/2-.09,FY0+.20,FY0+.20+NEBENTOR[1]/2-.1,'#8a5a30','#222'),
       kreis(*RAD,RAD_D/2*.5,'#ddd'),kreis(*ARBEITER3,.2,'#5a8'),
       kreis(ANKER_TUER[0]+2.55,1.45-ANKER_TUER[2],.12,'#c33'),kreis(ANKER_KARREN[0]+2.55,1.45-ANKER_KARREN[2],.18,'#33c'),
       rect(-1.55-1.0,-1.55+1.0,-5.55,-3.55,'none','#33c',1,'stroke-dasharray="4 4"')]
    a=P(NEBENTOR[0]+NEBENTOR[1]/2-.09,FY0+.15);r=(NEBENTOR[1]/2-.1)*s
    e.append(f'<path d="M{a[0]-r:.1f},{a[1]:.1f} A{r:.1f},{r:.1f} 0 0,0 {a[0]:.1f},{a[1]+r:.1f}" fill="none" stroke="#8a5a30" stroke-dasharray="3 3"/>')
    for t in [(-4.6,-5.9,'Strasse (+Z Spiel)'),(-3.9,-4.55,'Halt: Anker_Tuer (rot), Anker_Karren (blau), Fahrspur'),(-1.0,0,'Haupthaus 9,60 x 7,10'),
              (5.0,-2.6,'Ostfluegel 5,10 x 6,20'),(6.65,1.25,'S3 Esse 2,80 x 1,85'),(6.65,1.6,'nur Vorhaltung'),(7.6,2.5,'Abzug S3'),
              (6.4,-.2,'Bedienraum S3 bis Z 1,80'),(8.25,-1.45,'Rad Platz 3'),(4.9,.15,'Uebergang'),(6.6,-3.4,'Nebentor, rechts offen'),
              (-5.3,8.2,f'Planquadrat 16 x 14 m. First Fluegel UK Schalung z {d["FIRST_Z"]:.2f} (Spiel Y {d["FIRST_Z"]+.3:.2f})')]:
        e.append(text(*t))
    for x in range(-5,11):
        a=P(x,-5.55);e.append(f'<line x1="{a[0]:.1f}" y1="{a[1]-4:.1f}" x2="{a[0]:.1f}" y2="{a[1]:.1f}" stroke="#888"/>')
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{17*s}" height="{15*s}"><rect width="100%" height="100%" fill="#fff"/>'+''.join(e)+'</svg>'

if __name__=='__main__':
    aus=Path(sys.argv[1]);aus.mkdir()
    d=daten()
    (aus/'masse.json').write_text(json.dumps(d,indent=1,ensure_ascii=False),encoding='utf8')
    (aus/'grundriss.svg').write_text(svg(d),encoding='utf8')
    print(json.dumps({k:v for k,v in d.items() if k.startswith('pruef') or k=='FIRST_Z' or k=='spiel'},ensure_ascii=False))
