import math, random
# Spice: three baskets heaped with red, saffron and brown spice.
from . import _works as w
def draw(kit):
    for k, (x, y, col) in enumerate(((-0.11, -0.02, '#d9482b'), (0.09, 0.05, '#e8a020'), (0.02, -0.14, '#8a5a2a'))):
        kit.cone(f'bk{k}', kit.mat('#c9b48a'), 0.06, 0.075, 0.09, seg=6, at=(x, y, 0))
        kit.blob(f'sp{k}', kit.mat(col), (0.065, 0.065, 0.04), at=(x, y, 0.09), jitter=0.1, seed=k)
    if w.HI:
        for k, (x, y) in enumerate(((-0.11, -0.02), (0.09, 0.05), (0.02, -0.14))):
            for j in range(3): kit.cone(f'weave{k}{j}', kit.mat('#a8946a'), 0.062 + j * 0.004, 0.064 + j * 0.004, 0.006, seg=14, at=(x, y, 0.015 + j * 0.03))
        kit.rod('scoop', kit.mat(w.WOOD), (0.09, 0.05, 0.12), (0.18, 0.12, 0.18), 0.005, seg=4)
        kit.cone('scoophead', kit.mat(w.WOOD), 0.015, 0.02, 0.012, seg=10, at=(0.085, 0.045, 0.115))
        for k in range(4): kit.rod(f'cinn{k}', kit.mat('#8a4a2a'), (-0.2, 0.1 + k * 0.012, 0.006), (-0.08, 0.13 + k * 0.012, 0.006), 0.006, seg=6)
        for k in range(5): kit.blob(f'pod{k}', kit.mat('#5a3a20'), (0.012, 0.007, 0.006), at=(0.16 + (k % 3) * 0.02, -0.12 + (k // 3) * 0.02, 0.005), subdiv=1)
make, far = w.detailed(draw, clutter=None)
