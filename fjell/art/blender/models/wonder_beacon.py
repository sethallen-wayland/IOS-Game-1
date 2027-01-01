# Sea Beacon: a tall tapering lighthouse of white stone banded in the realm colour, a great fire at its crown.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.box(kit, 'base', kit.mat(o.MARBLED), (0.5, 0.5, 0.16), at=(0, 0.1, 0))
    kit.cone('tower', kit.mat(o.MARBLE), 0.18, 0.11, 0.9, seg=o.seg(8), at=(0, 0.1, 0.16))
    for k in range(3): kit.cone(f'band{k}', kit.team(), 0.175 - k * 0.022, 0.172 - k * 0.022, 0.05, seg=o.seg(8), at=(0, 0.1, 0.3 + k * 0.25))
    kit.cone('gallery', kit.mat(o.MARBLED), 0.16, 0.16, 0.03, seg=o.seg(8), at=(0, 0.1, 1.06))
    for k in range(6):
        a = k / 6 * math.tau
        kit.cone(f'lc{k}', kit.mat(o.MARBLED), 0.012, 0.012, 0.14, seg=6, at=(math.cos(a) * 0.09, 0.1 + math.sin(a) * 0.09, 1.09))
    kit.cone('cap', kit.team(), 0.13, 0.0, 0.12, seg=o.seg(8), at=(0, 0.1, 1.23))
    o.flames(kit, 'fire', (0, 0.1, 1.09), 1.0)
    if w.HI:
        for k in range(12):
            a = k / 12 * math.tau
            kit.rod(f'rail{k}', kit.mat('#4a4e58'), (math.cos(a) * 0.155, 0.1 + math.sin(a) * 0.155, 1.09), (math.cos(a) * 0.155, 0.1 + math.sin(a) * 0.155, 1.13), 0.004, seg=3)
        for k in range(4):
            kit.box(f'win{k}', kit.mat(q.GLASS), (0.03, 0.01, 0.06), at=(0, 0.1 - (0.16 - k * 0.013), 0.25 + k * 0.2))
        kit.box('door', kit.mat('#5e3f2a'), (0.08, 0.01, 0.14), at=(0, -0.152, 0.16))
        for k in range(3): kit.bbox(f'st{k}', kit.mat(o.MARBLED), (0.16, 0.04, 0.02), at=(0, -0.17 - k * 0.03, 0.14 - k * 0.05), width=0.004)
        for k in range(6):
            a = k * 1.1
            kit.blob(f'wood{k}', kit.mat(w.WOOD), (0.04, 0.015, 0.015), at=(0.35 + math.cos(a) * 0.05, -0.3 + math.sin(a) * 0.04, 0.02 + (k % 2) * 0.02))
make, far = w.detailed(draw, clutter=True)
