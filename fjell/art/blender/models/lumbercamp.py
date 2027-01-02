# A lumber camp: two stacks of logs, a woodcutter's hut with a green roof, stumps, and an axe left in one of them.
import math
from . import _works as w
def draw(kit):
    for q in range(3):
        z = 0.045 + (0.075 if q == 2 else 0); y = -0.38 - (0.045 if q == 2 else q * 0.09)
        w.log(kit, f'logA{q}', (-0.74, y, z), (-0.3, y + 0.09, z))
        y2 = 0.2 - (0.045 if q == 2 else q * 0.09)
        w.log(kit, f'logB{q}', (0.5, y2 + 0.2, z), (0.58, y2 - 0.2, z), col='#7a4e2c')
    w.hut(kit, 'hut', (-0.2, 0.6), -10, 0.3, 0.22, 0.15, wall=w.WOOD, roof='#4f7a3a', chimney=False)
    for k, (x, y) in enumerate(((0.55, -0.45), (0.25, -0.62), (-0.68, 0.12))):
        kit.cone(f'stump{k}', kit.mat(w.WOOD), 0.06, 0.05, 0.07, seg=7, at=(x, y, 0))
        kit.cone(f'ring{k}', kit.mat(w.LWOOD), 0.05, 0.05, 0.004, seg=7, at=(x, y, 0.07))
    kit.rod('haft', kit.mat(w.DWOOD), (0.5, -0.45, 0.07), (0.6, -0.5, 0.25), 0.012, seg=4)
    kit.box('head', kit.mat('#b4bcc8', rough=0.35), (0.02, 0.09, 0.07), at=(0.52, -0.46, 0.06))
    if w.HI:
        # a sawhorse with a log on it and a saw, wood chips, a cart, and a stack of planks
        for k in (-1, 1):
            for j in (-1, 1):
                kit.rod(f'sh{k}{j}', kit.mat(w.DWOOD), (0.0 + k * 0.1 + j * 0.03, -0.3, 0), (0.0 + k * 0.1, -0.3, 0.12), 0.007, seg=4)
        w.log(kit, 'sawlog', (-0.16, -0.3, 0.14), (0.16, -0.3, 0.14), r=0.035)
        kit.box('saw', kit.mat('#b4bcc8', rough=0.35), (0.004, 0.14, 0.04), at=(0.05, -0.3, 0.16)).rotation_euler = (0.3, 0, 0)
        for k in range(14):
            a = k * 2.3; r = 0.05 + (k % 4) * 0.03
            kit.box(f'chip{k}', kit.mat(w.LWOOD), (0.018, 0.01, 0.003), at=(math.cos(a) * r, -0.3 + math.sin(a) * r, 0)).rotation_euler = (0, 0, a)
        for k in range(5):
            kit.box(f'plank{k}', kit.mat(w.LWOOD if k % 2 else '#b89060'), (0.3, 0.05, 0.015), at=(-0.6, -0.12, k * 0.016)).rotation_euler = (0, 0, 0.2 + (k % 2) * 0.05)
make, far = w.detailed(draw, clutter=True)
RACED = True
