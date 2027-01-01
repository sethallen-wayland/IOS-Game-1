# Eternal Forum: a colonnaded marble forum with a temple front, a triumphal arch and a golden statue at its centre.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    z = o.steps(kit, 'podium', 0.5, 3, 0.05)
    for p in q.hall(kit, 'temple', (0, 0.3), 0.0, 0.6, 0.34, 0.34, wall=o.MARBLE, columns=8): p.location.z += z
    q.box(kit, 'archL', kit.mat(o.MARBLE), (0.08, 0.1, 0.36), at=(-0.18, -0.55, 0))
    q.box(kit, 'archR', kit.mat(o.MARBLE), (0.08, 0.1, 0.36), at=(0.18, -0.55, 0))
    q.box(kit, 'archT', kit.mat(o.MARBLE), (0.46, 0.1, 0.1), at=(0, -0.55, 0.36))
    q.box(kit, 'plinth', kit.mat(o.MARBLED), (0.1, 0.1, 0.1), at=(0, -0.2, z))
    kit.cone('statue', kit.mat(o.GOLD, rough=0.3), 0.03, 0.025, 0.2, seg=8, at=(0, -0.2, z + 0.1))
    kit.blob('shd', kit.mat(o.GOLD, rough=0.3), (0.022, 0.022, 0.025), at=(0, -0.2, z + 0.32))
    if w.HI:
        for k in range(12):
            for s in (-1, 1):
                y = -0.45 + k * 0.08
                if y <= 0.35: kit.cone(f'col{k}{s}', kit.mat(o.MARBLE), 0.018, 0.015, 0.28, seg=10, at=(s * 0.55, y, 0))
        for s in (-1, 1): kit.box(f'ent{s}', kit.mat(o.MARBLED), (0.05, 0.86, 0.03), at=(s * 0.55, -0.05, 0.28))
        kit.box('quad', kit.mat(o.GOLD, rough=0.3), (0.16, 0.06, 0.05), at=(0, -0.55, 0.46))
        for k in range(4): kit.rod(f'horse{k}', kit.mat(o.GOLD, rough=0.3), (-0.06 + k * 0.04, -0.58, 0.51), (-0.06 + k * 0.04, -0.6, 0.56), 0.012, seg=6)
        for k in range(2): kit.box(f'relief{k}', kit.mat(o.MARBLED), (0.06, 0.004, 0.14), at=((k * 2 - 1) * 0.18, -0.602, 0.12))
        kit.rod('sarm', kit.mat(o.GOLD, rough=0.3), (0.02, -0.2, z + 0.27), (0.06, -0.22, z + 0.37), 0.007, seg=6)
make, far = w.detailed(draw, clutter=True)
