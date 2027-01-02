# Plaza quarter: a great paved square with a statue on a plinth and a fountain, a theatre with columns, and banners.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    q.hall(kit, 'theatre', (0.0, 0.55), 0.0, 0.6, 0.26, 0.24, wall=q.IVORY, columns=6)
    q.box(kit, 'plinth', kit.mat(q.DSTONE), (0.14, 0.14, 0.12), at=(-0.35, -0.2, 0))
    kit.cone('statue', kit.mat('#b8b4aa'), 0.04, 0.03, 0.2, seg=8, at=(-0.35, -0.2, 0.12))
    kit.blob('shead', kit.mat('#b8b4aa'), (0.025, 0.025, 0.03), at=(-0.35, -0.2, 0.35))
    kit.cone('fountain', kit.mat(q.STONE), 0.16, 0.16, 0.05, seg=12, at=(0.3, -0.25, 0))
    kit.cone('fwater', kit.mat('#5a9ab8', rough=0.15), 0.14, 0.14, 0.052, seg=12, at=(0.3, -0.25, 0))
    kit.cone('fcol', kit.mat(q.STONE), 0.025, 0.02, 0.16, seg=8, at=(0.3, -0.25, 0))
    q.banner(kit, 'fa', (-0.5, 0.3), 0.45); q.banner(kit, 'fb', (0.5, 0.3), 0.45)
    if w.HI:
        kit.rod('sarm', kit.mat('#b8b4aa'), (-0.33, -0.2, 0.3), (-0.28, -0.22, 0.4), 0.01, seg=6)
        kit.rod('sword', kit.mat('#b8b4aa'), (-0.28, -0.22, 0.4), (-0.26, -0.23, 0.5), 0.005, seg=4)
        kit.cone('scape', kit.mat('#a8a49a'), 0.05, 0.03, 0.14, seg=10, at=(-0.35, -0.19, 0.2))
        kit.bbox('plinthtop', kit.mat(q.STONE), (0.16, 0.16, 0.02), at=(-0.35, -0.2, 0.12), width=0.004)
        kit.cone('fbowl', kit.mat(q.STONE), 0.03, 0.07, 0.03, seg=14, at=(0.3, -0.25, 0.16))
        for k in range(8):   # jets falling from the upper bowl
            a = k / 8 * math.tau
            kit.rod(f'jet{k}', kit.mat('#a8d8f0', glow=0.1), (0.3 + math.cos(a) * 0.06, -0.25 + math.sin(a) * 0.06, 0.19), (0.3 + math.cos(a) * 0.11, -0.25 + math.sin(a) * 0.11, 0.055), 0.004, seg=3)
        for k in range(6):   # flower beds and benches round the square
            a = k / 6 * math.tau + 0.5; x, y = math.cos(a) * 0.62, math.sin(a) * 0.5 - 0.1
            if y > 0.25: continue
            kit.bbox(f'bed{k}', kit.mat(q.DSTONE), (0.14, 0.08, 0.03), at=(x, y, 0), width=0.004).rotation_euler = (0, 0, a)
            for j in range(4):
                kit.blob(f'fl{k}{j}', kit.mat(('#e07080', '#f0e060', '#a080e0', '#f4f0f0')[j]), (0.016, 0.016, 0.012), at=(x + (j - 1.5) * 0.028 * math.cos(a), y + (j - 1.5) * 0.028 * math.sin(a), 0.035))
        for k in range(3): kit.bbox(f'step{k}', kit.mat(q.DSTONE), (0.6 - k * 0.04, 0.04, 0.02), at=(0, 0.33 + k * 0.012, k * 0.02), width=0.004)
    q.tree(kit, 'tA', (-0.65, -0.1), 0.9); q.tree(kit, 'tB', (0.66, -0.05), 0.9)
make, far = w.detailed(draw, clutter=True)
RACED = True
