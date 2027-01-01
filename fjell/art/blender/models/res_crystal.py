import math, random
# Crystal: a cluster of violet mana crystals.
from . import _works as w
from . import _res as r
def draw(kit):
    r.crystal(kit, 'a', (0, 0, 0), 0.4, 0.06, '#c7a8ff')
    r.crystal(kit, 'b', (0.1, -0.05, 0), 0.24, 0.045, '#e0c8ff', 16)
    r.crystal(kit, 'c', (-0.1, -0.03, 0), 0.28, 0.045, '#b68cf0', -14, 40)
    r.crystal(kit, 'd', (0.02, -0.12, 0), 0.16, 0.04, '#e0c8ff', 20, 90)
    if w.HI:
        kit.blob('bed', kit.mat('#6c6b74'), (0.16, 0.14, 0.05), at=(0, -0.03, 0.0), jitter=0.25, seed=5)
        for k, (x, y, h, lean, turn) in enumerate(((0.12, 0.06, 0.12, 30, 200), (-0.14, 0.05, 0.1, -25, 120), (0.06, 0.1, 0.14, 18, 250), (-0.05, -0.15, 0.09, -30, 300), (0.14, -0.1, 0.08, 35, 10))):
            r.crystal(kit, f'x{k}', (x, y, 0.01), h, 0.025, ['#c7a8ff', '#e0c8ff', '#b68cf0'][k % 3], lean, turn)
make, far = w.detailed(draw, clutter=None)
