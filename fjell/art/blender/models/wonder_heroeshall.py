# Hall of Heroes: a long mead-hall with carved gables and shields in the realm colour, statues of heroes before it.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.hall(kit, 'hall', (0, 0.3), 0.0, 0.9, 0.36, 0.26, wall='#8a6a48', roof='team')
    for k, x in enumerate((-0.45, 0.45)):
        kit.rod(f'drag{k}', kit.mat('#6e4a31'), (x, 0.12, 0.4), (x, 0.0, 0.52), 0.02, seg=6)
        kit.rod(f'drag2{k}', kit.mat('#6e4a31'), (x, 0.48, 0.4), (x, 0.6, 0.52), 0.02, seg=6)
    for k, x in enumerate((-0.35, 0.0, 0.35)):
        q.box(kit, f'plinth{k}', kit.mat(o.MARBLED), (0.1, 0.1, 0.08), at=(x, -0.3, 0))
        kit.cone(f'hero{k}', kit.mat('#a8a49a'), 0.035, 0.03, 0.2, seg=8, at=(x, -0.3, 0.08))
        kit.blob(f'hhd{k}', kit.mat('#a8a49a'), (0.024, 0.024, 0.026), at=(x, -0.3, 0.3))
        kit.rod(f'wpn{k}', kit.mat('#a8a49a'), (x + 0.04, -0.3, 0.12), (x + 0.05, -0.3, 0.36), 0.006, seg=4)
    if w.HI:
        for k in range(8):
            s = kit.cone(f'sh{k}', kit.team(), 0.035, 0.035, 0.008, seg=14, at=(-0.38 + k * 0.108, 0.114, 0.14)); s.rotation_euler = (math.pi / 2, 0, 0)
            kit.blob(f'boss{k}', kit.mat('#b4bcc8', rough=0.3), (0.01, 0.006, 0.01), at=(-0.38 + k * 0.108, 0.108, 0.14))
        kit.box('door', kit.mat('#4a3020'), (0.14, 0.01, 0.18), at=(0, 0.114, 0))
        for k in range(3): kit.box(f'band{k}', kit.mat('#4a4e58'), (0.15, 0.012, 0.01), at=(0, 0.11, 0.03 + k * 0.06))
        for x in (-0.6, 0.6):
            kit.cone(f'brz{x}', kit.mat('#4a4e58'), 0.03, 0.05, 0.18, seg=10, at=(x, -0.1, 0)); o.flames(kit, f'bf{x}', (x, -0.1, 0.18), 0.8)
        for k in range(3):
            kit.cone(f'helm{k}', kit.mat('#a8a49a'), 0.026, 0.015, 0.03, seg=8, at=((k - 1) * 0.35, -0.3, 0.31))
make, far = w.detailed(draw, clutter=True)
