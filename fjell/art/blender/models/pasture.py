# A pasture: a fenced paddock with a gap for a gate, four sheep, a water trough and a hay pile.
import math
from . import _works as w
def draw(kit):
    ring = [(math.cos(math.tau * q / 7 + 0.3) * 0.74, math.sin(math.tau * q / 7 + 0.3) * 0.68) for q in range(7)]
    for q in range(7):
        if q != 1: w.fence(kit, f'f{q}', ring[q], ring[(q + 1) % 7], 2)
    w.sheep(kit, 'sA', (-0.48, 0.25), 0.7); w.sheep(kit, 'sB', (0.45, 0.3), -1.2)
    w.sheep(kit, 'sC', (-0.2, -0.5), 2.1, wool='#d8cdb8'); w.sheep(kit, 'sD', (0.5, -0.3), 3.5)
    kit.box('trough', kit.mat(w.DWOOD), (0.3, 0.1, 0.06), at=(0.1, 0.55, 0))
    kit.box('water', kit.mat('#6fb4c4', rough=0.2), (0.26, 0.07, 0.062), at=(0.1, 0.55, 0.002))
    kit.blob('hay', kit.mat('#e3c35c'), (0.11, 0.11, 0.1), at=(-0.5, -0.25, 0.04), jitter=0.12, seed=3)
    if w.HI:
        kit.box('trough2', kit.mat(w.WOOD), (0.32, 0.012, 0.065), at=(0.1, 0.5, 0)); kit.box('trough3', kit.mat(w.WOOD), (0.32, 0.012, 0.065), at=(0.1, 0.6, 0))
        for k in range(3):   # a gate at the gap, a shepherd's hut-post with a lantern, a crook
            kit.rod(f'gate{k}', kit.mat(w.LWOOD), (0.33, 0.62 + k * 0.0, 0.03 + k * 0.04), (0.55, 0.42, 0.03 + k * 0.04), 0.007, seg=4)
        kit.rod('crook', kit.mat(w.DWOOD), (-0.75, 0.0, 0.0), (-0.74, 0.0, 0.28), 0.007, seg=4)
        kit.blob('hay2', kit.mat('#d8b850'), (0.08, 0.08, 0.06), at=(-0.36, -0.3, 0.02), seed=7)
        for k in range(6):
            a = k * 1.1
            kit.rod(f'straw{k}', kit.mat('#e3c35c'), (-0.5 + math.cos(a) * 0.1, -0.25 + math.sin(a) * 0.1, 0.0), (-0.5 + math.cos(a) * 0.16, -0.25 + math.sin(a) * 0.14, 0.01), 0.004, seg=3)
        w.sheep(kit, 'lamb', (-0.1, 0.12), 1.0)
make, far = w.detailed(draw, clutter=True)
RACED = True
