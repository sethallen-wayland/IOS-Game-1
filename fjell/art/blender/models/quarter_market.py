# Market quarter: stalls under awnings in the realm's colour round a square, a counting house, and goods everywhere.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    q.hall(kit, 'house', (0.0, 0.55), 0.0, 0.5, 0.24, 0.22, wall='#e8d8b4', columns=4)
    rnd = random.Random(2)
    spots = [(-0.55, 0.15, -1.2), (0.55, 0.15, 1.2), (-0.5, -0.4, -0.6), (0.5, -0.4, 0.6), (0.0, -0.62, 0.0)]
    for k, (x, y, r) in enumerate(spots):
        if w.HI: _city.stall(kit, f'st{k}', (x, y, 0), r, rnd)
        else:
            q.box(kit, f'st{k}', kit.mat(w.WOOD), (0.16, 0.08, 0.06), at=(x, y, 0))
            kit.gable(f'aw{k}', kit.team(), 0.18, 0.1, 0.03, at=(x, y, 0.12)).rotation_euler = (0, 0, r)
    w.crate(kit, 'c1', (0.28, 0.3)); w.crate(kit, 'c2', (0.36, 0.34), 0.08, '#e0683c'); w.crate(kit, 'c3', (-0.3, 0.32), 0.09, '#d0a040')
    for k, (x, y) in enumerate(((-0.2, 0.3), (-0.15, 0.36))): _city.barrel(kit, f'b{k}', (x, y, 0)) if w.HI else kit.cone(f'b{k}', kit.mat('#8a5a36'), 0.03, 0.03, 0.06, seg=8, at=(x, y, 0))
    if w.HI:
        for k in range(6):   # sacks of grain and a laden cart
            a = k * 1.1
            kit.blob(f'sack{k}', kit.mat('#d9c89a'), (0.035, 0.03, 0.045), at=(0.62 + math.cos(a) * 0.05, -0.1 + math.sin(a) * 0.05, 0.03), subdiv=2, jitter=0.06, seed=k)
        kit.bbox('cart', kit.mat(w.WOOD), (0.2, 0.12, 0.06), at=(-0.62, -0.12, 0.06))
        for j in (-1, 1): kit.cone(f'cw{j}', kit.mat(w.DWOOD), 0.055, 0.055, 0.014, seg=14, at=(-0.62, -0.12 + j * 0.067, 0.055)).rotation_euler = (math.pi / 2, 0, 0)
        kit.blob('cload', kit.mat('#e0683c'), (0.08, 0.05, 0.04), at=(-0.62, -0.12, 0.13), subdiv=2, jitter=0.2)
        kit.cone('well', kit.mat(q.DSTONE), 0.06, 0.06, 0.05, seg=16, at=(0, -0.2, 0))
        kit.cone('welltop', kit.mat('#3a6a8a', rough=0.2), 0.05, 0.05, 0.002, seg=16, at=(0, -0.2, 0.05))
        kit.rod('scalepost', kit.mat(w.DWOOD), (0.2, 0.34, 0), (0.2, 0.34, 0.2), 0.006, seg=4)
        kit.rod('scalebeam', kit.mat('#b08040'), (0.14, 0.34, 0.2), (0.26, 0.34, 0.2), 0.004, seg=4)
        for j in (-1, 1): kit.cone(f'pan{j}', kit.mat('#b08040', rough=0.35), 0.02, 0.025, 0.006, seg=10, at=(0.2 + j * 0.06, 0.34, 0.13))
    q.banner(kit, 'fl', (-0.35, 0.6), 0.45)
make, far = w.detailed(draw, clutter=True)
RACED = True
