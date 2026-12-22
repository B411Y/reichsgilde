"""Python -B bau_n5.py <neuer Rohordner> flach|gerade"""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'einbau'))
import bau_8
from halle_n5 import halle

if __name__=='__main__':
    if len(sys.argv)!=3 or sys.argv[2] not in ('flach','gerade'):
        raise SystemExit('Rohordner und flach oder gerade angeben')
    # Ausleger A, Angel und alle übrigen Baugruppen bleiben am bisherigen Ort.
    bau_8.halle=lambda: halle(sys.argv[2])
    bau_8.bauen()
