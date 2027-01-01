# Iron Bastion: a squat fortress of iron-clad stone with four heavy towers, a portcullis and banners in the realm colour.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.box(kit, 'keep', kit.mat('#6a6e78'), (0.62, 0.52, 0.42), at=(0, 0.15, 0))
    for k, (x, y) in enumerate(((-0.34, -0.12), (0.34, -0.12), (-0.34, 0.42), (0.34, 0.42))):
        kit.cone(f'tw{k}', kit.mat('#5a5e68'), 0.12, 0.11, 0.58, seg=o.seg(8), at=(x, y, 0))
        kit.cone(f'twc{k}', kit.mat('#4a4e58'), 0.135, 0.135, 0.05, seg=o.seg(8), at=(x, y, 0.58))
        kit.banner(f'fl{k}', (x, y, 0.63), pole_h=0.2, size=0.08)
    q.box(kit, 'gate', kit.mat('#2a2628'), (0.18, 0.02, 0.22), at=(0, -0.11, 0))
    if w.HI:
        for k in range(7): kit.rod(f'port{k}', kit.mat('#8a8e98', rough=0.3), (-0.075 + k * 0.025, -0.125, 0.0), (-0.075 + k * 0.025, -0.125, 0.22), 0.005, seg=4)
        for k in range(4): kit.rod(f'porth{k}', kit.mat('#8a8e98', rough=0.3), (-0.08, -0.126, 0.03 + k * 0.055), (0.08, -0.126, 0.03 + k * 0.055), 0.004, seg=4)
        for k in range(8):
            for j in range(3):
                if abs(-0.27 + k * 0.078) > 0.1: kit.box(f'plate{k}{j}', kit.mat('#7a7e88', rough=0.35), (0.07, 0.006, 0.1), at=(-0.27 + k * 0.078, -0.112, 0.05 + j * 0.12))
        for k in range(6):
            for s in (-1, 1): kit.box(f'cren{k}{s}', kit.mat('#5a5e68'), (0.06, 0.06, 0.05), at=(-0.25 + k * 0.1, 0.15 + s * 0.24, 0.42))
        for k, (x, y) in enumerate(((-0.34, -0.12), (0.34, -0.12), (-0.34, 0.42), (0.34, 0.42))):
            for j in range(8):
                a = j / 8 * math.tau
                kit.box(f'tc{k}{j}', kit.mat('#4a4e58'), (0.035, 0.035, 0.04), at=(x + math.cos(a) * 0.12, y + math.sin(a) * 0.12, 0.63))
            kit.box(f'slit{k}', kit.mat('#1a1a1e'), (0.015, 0.01, 0.07), at=(x, y - 0.115, 0.3))
        for k in range(4): kit.rod(f'spike{k}', kit.mat('#4a4e58'), (-0.5 + k * 0.33, -0.55, 0), (-0.5 + k * 0.33, -0.65, 0.12), 0.012, seg=4)
make, far = w.detailed(draw, clutter=True)
