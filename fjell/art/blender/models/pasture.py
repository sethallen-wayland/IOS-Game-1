# A pasture: a fenced paddock with a gap for a gate, four sheep, a water trough and a hay pile.
import math
from . import _works as w
def make(kit):
    ring = [(math.cos(math.tau * q / 7 + 0.3) * 0.74, math.sin(math.tau * q / 7 + 0.3) * 0.68) for q in range(7)]
    for q in range(7):
        if q != 1: w.fence(kit, f'f{q}', ring[q], ring[(q + 1) % 7], 2)
    w.sheep(kit, 'sA', (-0.48, 0.25), 0.7); w.sheep(kit, 'sB', (0.45, 0.3), -1.2)
    w.sheep(kit, 'sC', (-0.2, -0.5), 2.1, wool='#d8cdb8'); w.sheep(kit, 'sD', (0.5, -0.3), 3.5)
    kit.box('trough', kit.mat(w.DWOOD), (0.3, 0.1, 0.06), at=(0.1, 0.55, 0))
    kit.box('water', kit.mat('#6fb4c4', rough=0.2), (0.26, 0.07, 0.062), at=(0.1, 0.55, 0.002))
    kit.blob('hay', kit.mat('#e3c35c'), (0.11, 0.11, 0.1), at=(-0.5, -0.25, 0.04), jitter=0.12, seed=3)
