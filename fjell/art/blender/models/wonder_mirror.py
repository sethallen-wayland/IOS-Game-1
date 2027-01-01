# Mirror of the Sands: a great round bronze mirror on a sandstone frame turned to the sun, over an oasis with palms.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.cone('oasis', kit.mat('#4aa8c8', rough=0.1), 0.3, 0.3, 0.015, seg=o.seg(12), at=(0, -0.3, 0))
    for k, (x, y) in enumerate(((-0.5, 0.25), (0.5, 0.25))):
        q.box(kit, f'pyl{k}', kit.mat(o.SAND), (0.14, 0.14, 0.7), at=(x, y, 0))
        q.box(kit, f'pylcap{k}', kit.mat('#c8a868'), (0.17, 0.17, 0.04), at=(x, y, 0.7))
    m = kit.cone('mirror', kit.mat('#f0e0a0', rough=0.05, glow=0.15), 0.34, 0.34, 0.03, seg=o.seg(16), at=(0, 0.25, 0.42)); m.rotation_euler = (math.pi / 2 - 0.3, 0, 0)
    r = kit.cone('mrim', kit.mat('#b08040', rough=0.3), 0.37, 0.37, 0.025, seg=o.seg(16), at=(0, 0.262, 0.42)); r.rotation_euler = (math.pi / 2 - 0.3, 0, 0)
    kit.rod('axle', kit.mat('#8a6a40'), (-0.43, 0.25, 0.42), (0.43, 0.25, 0.42), 0.02, seg=8)
    for k, (x, y) in enumerate(((-0.28, -0.45), (0.3, -0.5))):
        kit.rod(f'palm{k}', kit.mat('#8a6a48'), (x, y, 0), (x + 0.03, y, 0.38), 0.02, seg=6, r1=0.014)
        for j in range(6):
            a = j / 6 * math.tau
            f = kit.cone(f'frond{k}{j}', kit.mat('#4f9443'), 0.03, 0.0, 0.18, seg=3, at=(x + 0.03, y, 0.38)); f.rotation_euler = (math.cos(a) * 1.9, math.sin(a) * 1.9, 0)
    if w.HI:
        kit.cone('mglint', kit.mat('#fff4d0', glow=0.4, rough=0.05), 0.1, 0.1, 0.034, seg=12, at=(0.08, 0.235, 0.5)).rotation_euler = (math.pi / 2 - 0.3, 0, 0)
        for k, x in enumerate((-0.5, 0.5)):
            for j in range(4): kit.box(f'glyph{k}{j}', kit.mat('#b89858'), (0.06, 0.006, 0.04), at=(x, 0.25 - 0.072, 0.15 + j * 0.13))
        for k in range(10):
            a = k / 10 * math.tau
            kit.blob(f'reed{k}', kit.mat('#6a9a40'), (0.015, 0.015, 0.05), at=(math.cos(a) * 0.31, -0.3 + math.sin(a) * 0.31, 0.03))
make, far = w.detailed(draw, clutter=True)
