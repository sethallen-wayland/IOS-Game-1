# A lumber camp: two stacks of logs, a woodcutter's hut with a green roof, stumps, and an axe left in one of them.
import math
from . import _works as w
def make(kit):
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
