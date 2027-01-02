# Fishing boats: two small boats with sails in the realm's colour, and a ring of net floats.
import math
from . import _works as w
def draw(kit):
    w.boat(kit, 'bA', (-0.4, -0.3), math.radians(35)); w.boat(kit, 'bB', (0.45, 0.35), math.radians(-50), 0.85)
    for q in range(5):
        a = 1.2 + q * 0.5
        kit.blob(f'float{q}', kit.mat('#e2533a' if q % 2 == 0 else w.CREAM), (0.035, 0.035, 0.03), at=(math.cos(a) * 0.42 + 0.2, -(math.sin(a) * 0.34 + 0.2), 0.01), jitter=0)
make, far = w.detailed(draw, clutter=None, mark=None)
RACED = True
