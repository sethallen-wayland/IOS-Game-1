import math, random
# Grain: three sheaves of wheat, bound at the waist.
from . import _works as w
from . import _res as r
def draw(kit):
    for k, (x, y) in enumerate(((-0.12, -0.04), (0.1, 0.06), (0.02, -0.16))):
        kit.cone(f'st{k}', kit.mat('#e3c35c'), 0.075, 0.04, 0.17, seg=6, at=(x, y, 0))
        kit.cone(f'ear{k}', kit.mat('#f0d878'), 0.04, 0.085, 0.09, seg=6, at=(x, y, 0.17))
        kit.cone(f'band{k}', kit.mat('#a8744a'), 0.048, 0.048, 0.03, seg=6, at=(x, y, 0.15))
    if w.HI:
        for k, (x, y) in enumerate(((-0.12, -0.04), (0.1, 0.06), (0.02, -0.16))):
            for j in range(9):   # ears of grain standing up out of each sheaf
                a = j / 9 * math.tau + k
                tx, ty = x + math.cos(a) * 0.065, y + math.sin(a) * 0.065
                kit.rod(f'stk{k}{j}', kit.mat('#e3c35c'), (x + math.cos(a) * 0.03, y + math.sin(a) * 0.03, 0.2), (tx, ty, 0.29), 0.004, seg=3)
                kit.blob(f'ear{k}{j}', kit.mat('#f0d878'), (0.009, 0.009, 0.02), at=(tx, ty, 0.3), subdiv=1, jitter=0.1)
        for k in range(10):
            a = k * 2.4; rr = 0.18 + (k % 3) * 0.03
            kit.rod(f'loose{k}', kit.mat('#e3c35c'), (math.cos(a) * rr, math.sin(a) * rr, 0.003), (math.cos(a) * rr + 0.04, math.sin(a) * rr + 0.01, 0.003), 0.003, seg=3)
make, far = w.detailed(draw, clutter=None)
