import math, random
# Gems: a dark rock with red, green and blue crystals growing from it.
from . import _works as w
from . import _res as r
def draw(kit):
    kit.blob('rock', kit.mat('#6c6b74'), (0.16, 0.13, 0.07), at=(0, 0, 0.02), jitter=0.25, seed=3)
    r.crystal(kit, 'ruby', (-0.06, 0, 0.04), 0.2, 0.04, '#ff5a7a', -12)
    r.crystal(kit, 'emerald', (0.06, -0.03, 0.04), 0.16, 0.035, '#4ade80', 14, 30)
    r.crystal(kit, 'sapphire', (0, 0.05, 0.05), 0.24, 0.04, '#5ab4ff', 3, 60)
    if w.HI:
        for k, (x, y, h, col, lean, turn) in enumerate(((-0.11, 0.05, 0.1, '#ff5a7a', -25, 10), (0.11, 0.04, 0.09, '#4ade80', 25, 80), (0.03, -0.09, 0.08, '#5ab4ff', 15, 150), (-0.03, 0.1, 0.07, '#f0d060', -10, 200))):
            r.crystal(kit, f'x{k}', (x, y, 0.04), h, 0.022, col, lean, turn)
        for k, (x, y, col) in enumerate(((0.16, -0.12, '#ff5a7a'), (0.2, -0.06, '#5ab4ff'), (-0.18, -0.1, '#4ade80'))):   # loose cut stones
            kit.cone(f'cut{k}', kit.mat(col, rough=0.15, glow=0.1), 0.02, 0.0, 0.02, seg=8, at=(x, y, 0.0))
            kit.cone(f'cuttop{k}', kit.mat(col, rough=0.15, glow=0.1), 0.02, 0.012, 0.008, seg=8, at=(x, y, 0.0)).rotation_euler = (math.pi, 0, 0)
make, far = w.detailed(draw, clutter=None)
