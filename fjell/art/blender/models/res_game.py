# Game: a stag with antlers and a doe.
import math
from . import _res as r
def make(kit):
    r.beast(kit, 'stag', (0, 0), math.radians(-215), 0.9, '#a8744a', '#f1e7cd', horns=True)
    r.beast(kit, 'doe', (0.16, 0.14), math.radians(-250), 0.7, '#b98a55', '#f1e7cd')
