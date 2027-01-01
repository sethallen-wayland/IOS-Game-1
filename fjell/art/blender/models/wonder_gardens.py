# Terraced Gardens: stepped terraces spilling with greenery and flowers, a waterfall and a pavilion on top.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    for k in range(4):
        r = 0.58 - k * 0.12
        q.box(kit, f'ter{k}', kit.mat('#c9b48a'), (r * 1.6, r * 1.4, 0.14), at=(0, 0.1, k * 0.14))
        kit.box(f'green{k}', kit.mat('#5aa843' if k % 2 else '#4d9a3b'), (r * 1.6 + 0.02, r * 1.4 + 0.02, 0.03), at=(0, 0.1, k * 0.14 + 0.11))
        for j in range(5 + k):
            a = j / (5 + k) * math.tau
            kit.blob(f'bush{k}{j}', kit.mat('#3f8a35' if j % 2 else '#5aa843'), (0.05, 0.05, 0.05), at=(math.cos(a) * r * 0.78, 0.1 + math.sin(a) * r * 0.68, k * 0.14 + 0.15), subdiv=1, jitter=0.2, seed=j + k * 9)
    o.columns(kit, 'pc', 0.1, 4, 0.56, 0.16)
    kit.cone('pavroof', kit.team(), 0.16, 0.0, 0.12, seg=o.seg(8), at=(0, 0.1, 0.72))
    kit.box('fall', kit.mat('#8ac8e8', glow=0.1, rough=0.1), (0.1, 0.01, 0.5), at=(0, 0.1 - 0.58 * 0.7 - 0.01, 0.0))
    kit.cone('pool', kit.mat('#5a9ab8', rough=0.15), 0.14, 0.14, 0.02, seg=o.seg(10), at=(0, -0.42, 0))
    if w.HI:
        for k in range(4):
            r = 0.58 - k * 0.12
            for j in range(8 + k * 2):
                a = j / (8 + k * 2) * math.tau + 0.2
                kit.blob(f'fl{k}{j}', kit.mat(('#e07080', '#f0e060', '#a080e0', '#f4f0f0')[j % 4]), (0.014, 0.014, 0.012), at=(math.cos(a) * r * 0.8, 0.1 + math.sin(a) * r * 0.7, k * 0.14 + 0.15))
            for j in range(4):
                kit.box(f'vine{k}{j}', kit.mat('#3f7a35'), (0.02, 0.006, 0.08), at=((j - 1.5) * r * 0.35, 0.1 - r * 0.7 - 0.006, k * 0.14 + 0.05))
        for k in range(3):
            kit.rod(f'fallj{k}', kit.mat('#b8e0f4', glow=0.1), ((k - 1) * 0.03, -0.31, 0.5), ((k - 1) * 0.04, -0.4, 0.02), 0.006, seg=3)
        kit.cone('pavfinial', kit.mat(o.GOLD, rough=0.3), 0.012, 0.0, 0.05, seg=6, at=(0, 0.1, 0.84))
        o.trees(kit, [(-0.62, -0.3, 1.0), (0.62, -0.3, 1.0), (-0.58, 0.45, 0.9), (0.6, 0.45, 0.9)])
make, far = w.detailed(draw, clutter=True)
