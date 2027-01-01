import random
import math, random
# Stone: a small stack of cut blocks.
from . import _works as w
def draw(kit):
    (kit.bbox if w.HI else kit.box)('a', kit.mat('#dedbd2'), (0.2, 0.14, 0.11), at=(-0.08, 0, 0))
    (kit.bbox if w.HI else kit.box)('b', kit.mat('#c9c6bd'), (0.15, 0.13, 0.1), at=(0.12, -0.03, 0))
    (kit.bbox if w.HI else kit.box)('c', kit.mat('#e8e5dc'), (0.17, 0.12, 0.1), at=(0, -0.01, 0.11))
    if w.HI:
        for n, (x, y, z, sz) in (('a', (-0.08, 0, 0, (0.2, 0.14, 0.11))), ('b', (0.12, -0.03, 0, (0.15, 0.13, 0.1))), ('c', (0, -0.01, 0.11, (0.17, 0.12, 0.1)))):
            pass
        rnd = random.Random(4)
        for k in range(8):
            a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.15, 0.24); s = rnd.uniform(0.012, 0.03)
            kit.blob(f'chip{k}', kit.mat(rnd.choice(('#dedbd2', '#c9c6bd'))), (s, s, s * 0.7), at=(math.cos(a) * rr, math.sin(a) * rr, s * 0.2), jitter=0.3, seed=k)
        for k in range(3): kit.box(f'mark{k}', kit.mat('#b0ada4'), (0.004, 0.142, 0.08), at=(-0.15 + k * 0.05, 0, 0.015))
        kit.rod('chisel', kit.mat('#737b88'), (0.1, -0.15, 0.005), (0.18, -0.12, 0.005), 0.005, seg=4)
        kit.rod('mallet', kit.mat(w.WOOD), (0.05, -0.2, 0.01), (0.14, -0.22, 0.01), 0.006, seg=4)
        kit.bbox('malhead', kit.mat(w.DWOOD), (0.03, 0.05, 0.03), at=(0.15, -0.22, 0.0))
make, far = w.detailed(draw, clutter=None)
