# Sun Pyramid: a stepped sandstone pyramid with a stair up one face and a shrine on top holding a shining sun disc.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    n = 6
    for k in range(n):
        r = 0.62 - k * 0.09
        (kit.bbox if w.HI else kit.box)(f'tier{k}', kit.mat(o.SAND if k % 2 == 0 else '#d4b878'), (r * 2 * 0.72, r * 2 * 0.72, 0.13), at=(0, 0.05, k * 0.13))
    q.box(kit, 'stair', kit.mat('#c8a868'), (0.18, 0.5, 0.05), at=(0, -0.38, 0)).rotation_euler = (-0.75, 0, 0)
    q.box(kit, 'shrine', kit.mat(o.SAND), (0.18, 0.18, 0.14), at=(0, 0.05, n * 0.13))
    kit.cone('sunpost', kit.mat(o.GOLD, rough=0.3), 0.012, 0.012, 0.12, seg=6, at=(0, 0.05, n * 0.13 + 0.14))
    s = kit.cone('sun', kit.mat('#ffd45a', glow=0.5, rough=0.2), 0.1, 0.1, 0.02, seg=o.seg(12), at=(0, 0.06, n * 0.13 + 0.3)); s.rotation_euler = (math.pi / 2, 0, 0)
    if w.HI:
        for k in range(12):
            a = k / 12 * math.tau
            r = kit.cone(f'ray{k}', kit.mat(o.GOLD, glow=0.3, rough=0.3), 0.018, 0.0, 0.06, seg=4, at=(math.cos(a) * 0.1, 0.05, n * 0.13 + 0.3 + math.sin(a) * 0.1))
            r.rotation_euler = (0, -a + math.pi / 2, 0)
        for k in range(10): kit.box(f'step{k}', kit.mat('#b89858'), (0.2, 0.012, 0.01), at=(0, -0.6 + k * 0.045, 0.03 + k * 0.066))
        kit.box('doorway', kit.mat('#3a3020'), (0.06, 0.01, 0.09), at=(0, -0.042, n * 0.13))
        for k in range(n):
            r = 0.62 - k * 0.09
            for j in range(3):
                kit.box(f'carv{k}{j}', kit.mat('#b89858'), (0.03, 0.006, 0.05), at=((j - 1) * r * 0.45, 0.05 - r * 0.72 - 0.002, k * 0.13 + 0.04))
        o.flames(kit, 'fa', (-0.45, -0.55, 0.08), 0.7); o.flames(kit, 'fb', (0.45, -0.55, 0.08), 0.7)
        for x in (-0.45, 0.45): kit.cone(f'bowl{x}', kit.mat('#8a6a40'), 0.03, 0.05, 0.08, seg=10, at=(x, -0.55, 0))
make, far = w.detailed(draw, clutter=True)
