import math, random
# Starmetal: a fallen star in a scorched hollow, glinting cold blue.
from . import _works as w
from . import _res as r
def draw(kit):
    kit.cone('scorch', kit.mat('#3a3340'), 0.24, 0.24, 0.006, seg=7)
    kit.blob('star', kit.mat('#2b3350', rough=0.4), (0.13, 0.12, 0.11), at=(0, 0, 0.07), jitter=0.3, seed=12)
    kit.blob('glintA', kit.mat('#7fe8ff', glow=0.6), (0.035, 0.035, 0.03), at=(0.04, -0.04, 0.15), jitter=0.3, seed=13)
    kit.blob('glintB', kit.mat('#7fe8ff', glow=0.6), (0.03, 0.03, 0.025), at=(-0.07, -0.07, 0.1), jitter=0.3, seed=14)
    r.crystal(kit, 'spark', (0.02, 0, 0.18), 0.14, 0.012, '#bff6ff', glow=0.6)
    if w.HI:
        for k in range(8):   # a crater rim thrown up round the fallen star, and bright flecks in the scorch
            a = k / 8 * math.tau
            kit.blob(f'rim{k}', kit.mat('#4a4250'), (0.05, 0.035, 0.025), at=(math.cos(a) * 0.22, math.sin(a) * 0.22, 0.005), jitter=0.3, seed=k).rotation_euler = (0, 0, a)
        for k in range(6):
            a = k * 2.2; rr = 0.12 + (k % 3) * 0.03
            kit.blob(f'fleck{k}', kit.mat('#7fe8ff', glow=0.4), (0.008, 0.008, 0.006), at=(math.cos(a) * rr, math.sin(a) * rr, 0.008))
        r.crystal(kit, 'spark2', (-0.06, 0.04, 0.12), 0.09, 0.01, '#bff6ff', -30, 0, glow=0.5)
make, far = w.detailed(draw, clutter=None)
