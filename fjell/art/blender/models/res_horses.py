# Horses: a bay horse by a short fence.
from . import _works as w
import math
from . import _res as r, _works as w
def draw(kit):
    r.beast(kit, 'horse', (-0.02, 0), math.radians(-205), 1.15, '#7a4e2c', '#2a2b33')
    w.fence(kit, 'fence', (-0.24, -0.2), (0.24, -0.24), 3)
make, far = w.detailed(draw, clutter=None)
