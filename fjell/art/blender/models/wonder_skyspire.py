# Sky Spire: a slender tower rising through floating rings, crowned with a shining crystal.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    o.steps(kit, 'base', 0.34, 2, 0.06, sides=8, rot=0)
    kit.cone('spire', kit.mat(o.MARBLE), 0.13, 0.03, 1.35, seg=o.seg(8), at=(0, 0, 0.12))
    for k in range(3):
        kit.cone(f'ring{k}', kit.team() if k % 2 == 0 else kit.mat(o.GOLD, rough=0.3), 0.24 - k * 0.05, 0.24 - k * 0.05, 0.03, seg=o.seg(14), at=(0, 0, 0.45 + k * 0.3))
    kit.cone('crystal', kit.mat('#9ed4f5', glow=0.5, rough=0.1), 0.06, 0.0, 0.2, seg=5, at=(0, 0, 1.47))
    kit.cone('crystalb', kit.mat('#9ed4f5', glow=0.5, rough=0.1), 0.06, 0.0, 0.1, seg=5, at=(0, 0, 1.47)).rotation_euler = (math.pi, 0, 0)
    if w.HI:
        for k in range(24):
            a = k / 24 * math.tau * 2.5; z = 0.15 + k * 0.045; r = 0.13 - k * 0.0035
            kit.box(f'wst{k}', kit.mat(o.MARBLED), (0.06, 0.03, 0.01), at=(math.cos(a) * (r + 0.02), math.sin(a) * (r + 0.02), z)).rotation_euler = (0, 0, a + math.pi / 2)
        for k in range(6):
            a = k / 6 * math.tau
            kit.blob(f'float{k}', kit.mat('#a8a49a'), (0.04, 0.035, 0.03), at=(math.cos(a) * 0.36, math.sin(a) * 0.36, 0.5 + (k % 3) * 0.2), jitter=0.3, seed=k)
        for k in range(6):
            a = k * 1.1
            kit.blob(f'sp{k}', kit.mat('#e0f4ff', glow=0.6), (0.008, 0.008, 0.008), at=(math.cos(a) * 0.1, math.sin(a) * 0.1, 1.5 + (k % 3) * 0.05))
make, far = w.detailed(draw, clutter=True)
