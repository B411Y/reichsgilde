"""Schmiede (Stufe 2): Hofzaun nach Stufe 1 (einbau/bau_8.py:hof). Die Remise entfällt; der Ostzaun endet am
Flügel, die Zufahrt vor dem Haupttor und der Vorplatz vor dem Nebentor bleiben frei. Gruppe Stufe2."""
from bauteile import *
import bauteile as b

def hof():
 b.st='Stufe2'
 zuege=[((-5.1,8.17),(10.23,8.17),9),((10.23,8.17),(10.23,3.25),3),((10.23,3.25),(9.97,3.25),1),((-5.1,8.17),(-5.1,3.76),3)]
 for p,r,n in zuege:
  for i in range(n+1):
   # Eckpfosten nur einmal setzen.
   if i==0 and (p!=(-5.1,8.17) or n==3):continue
   x,y=[u+(v-u)*i/n for u,v in zip(p,r)]
   q('Zaun','Eiche',x,y,.33,.138,.138,1.26)
  for z in [.023,.49,.79]:stab('Zaun','Honig',(*p,z),(*r,z),.079,.145)
