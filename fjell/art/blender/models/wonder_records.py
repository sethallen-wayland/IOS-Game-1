# Hall of Records: a long colonnaded hall under a roof in the realm colour, a dome at its heart, towers at its corners.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.hall(kit, 'hall', (0, 0.2), 0.0, 0.9, 0.44, 0.32, wall=o.MARBLE, columns=8)
    kit.cone('drum', kit.mat(o.MARBLE), 0.16, 0.16, 0.12, seg=o.seg(12), at=(0, 0.2, 0.46))
    kit.blob('dome', kit.team(), (0.16, 0.16, 0.14), at=(0, 0.2, 0.58), jitter=0)
    for k, x in enumerate((-0.52, 0.52)):
        kit.cone(f'tw{k}', kit.mat(o.MARBLED), 0.08, 0.075, 0.62, seg=o.seg(8), at=(x, 0.44, 0))
        kit.cone(f'twr{k}', kit.team(), 0.1, 0.0, 0.16, seg=o.seg(8), at=(x, 0.44, 0.62))
    if w.HI:
        for k in range(8):
            a = k / 8 * math.tau
            kit.box(f'dw{k}', kit.mat(q.GLASS), (0.03, 0.01, 0.06), at=(math.cos(a) * 0.161, 0.2 + math.sin(a) * 0.161, 0.49)).rotation_euler = (0, 0, a + math.pi / 2)
        kit.cone('lantern', kit.mat(o.GOLD, rough=0.3), 0.03, 0.02, 0.06, seg=10, at=(0, 0.2, 0.71))
        for k in range(6):
            kit.rod(f'scr{k}', kit.mat('#f0e6c8'), (-0.3 + k * 0.12, -0.42, 0.07), (-0.24 + k * 0.12, -0.42, 0.07), 0.01, seg=8)
        kit.bbox('table', kit.mat(w.WOOD), (0.72, 0.08, 0.02), at=(0, -0.42, 0.045), width=0.004)
        for x in (-0.33, 0.33):
            kit.bbox(f'sp{x}', kit.mat(o.MARBLED), (0.08, 0.08, 0.08), at=(x, -0.2, 0), width=0.006)
            kit.cone(f'sb{x}', kit.mat(o.MARBLE), 0.025, 0.018, 0.14, seg=8, at=(x, -0.2, 0.08))
            kit.blob(f'sh{x}', kit.mat(o.MARBLE), (0.018, 0.018, 0.02), at=(x, -0.2, 0.24))
make, far = w.detailed(draw, clutter=True)
