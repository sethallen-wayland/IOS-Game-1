# Horses: a bay horse by a short fence.
from . import _works as w
import math
from . import _res as r, _works as w
def draw(kit):
    r.beast(kit, 'horse', (-0.02, 0), math.radians(-205), 1.15, '#7a4e2c', '#2a2b33')
    w.fence(kit, 'fence', (-0.24, -0.2), (0.24, -0.24), 3)
    if w.HI:   # close up: a dark mane and tail, a blaze, hooves, a foal, a water trough and a hay heap
        import math as M
        yaw = M.radians(-205); c, sn = M.cos(yaw), M.sin(yaw); S = 1.15
        def P(dx, dy, z): return (-0.02 + c * dx * S - sn * dy * S, sn * dx * S + c * dy * S, z * S)
        for k in range(4): kit.blob(f'mane{k}', kit.mat('#2a2b33'), (0.022, 0.012, 0.03), at=P(0.16 + k * 0.025, 0, 0.27 + k * 0.02), subdiv=1, jitter=0.2, seed=k)
        kit.rod('tail', kit.mat('#2a2b33'), P(-0.21, 0, 0.22), P(-0.25, 0, 0.12), 0.011, seg=5, r1=0.005)
        kit.blob('blaze', kit.mat('#f1ead8'), (0.02, 0.012, 0.01), at=P(0.3, 0, 0.32), subdiv=1, jitter=0)
        r.beast(kit, 'foal', (0.22, -0.1), M.radians(-200), 0.6, '#9a6a40', '#2a2b33')
        kit.box('trough', kit.mat(w.DWOOD), (0.14, 0.05, 0.04), at=(-0.18, 0.15, 0))
        kit.box('water', kit.mat('#5aa0d8', rough=0.1), (0.13, 0.04, 0.004), at=(-0.18, 0.15, 0.038))
        kit.blob('hay', kit.mat('#d8c070'), (0.07, 0.06, 0.05), at=(0.22, 0.12, 0.02), jitter=0.25, seed=4)
make, far = w.detailed(draw, clutter=None)
