# A quarry: stepped cuts of pale stone, cut blocks ready to haul, and a wooden crane lifting one.
import math, random, random
from . import _works as w
def draw(kit):
    kit.box('cut1', kit.mat(w.STONE), (0.95, 0.4, 0.14), at=(-0.1, 0.56, 0))
    kit.box('cut2', kit.mat(w.DSTONE), (0.5, 0.26, 0.13), at=(-0.3, 0.64, 0.14))
    kit.box('cut3', kit.mat(w.DSTONE), (0.3, 0.4, 0.1), at=(-0.62, 0.12, 0))
    for k, (x, y, z, s) in enumerate(((0.5, -0.42, 0, 0.16), (0.66, -0.3, 0, 0.13), (0.52, -0.4, 0.13, 0.12), (-0.4, -0.52, 0, 0.14))):
        kit.box(f'block{k}', kit.mat('#dedbd2'), (s * 1.3, s, s * 0.8), at=(x, y, z))
    b = (0.48, 0.42)
    for k, (dx, dy) in enumerate(((-0.1, -0.08), (0.1, -0.08), (0, 0.12))):
        kit.rod(f'leg{k}', kit.mat(w.WOOD), (b[0] + dx, b[1] + dy, 0), (b[0], b[1], 0.5), 0.018, seg=4)
    kit.rod('rope', kit.mat(w.CREAM), (b[0], b[1], 0.5), (b[0], b[1] - 0.02, 0.19), 0.005, seg=3)
    kit.box('load', kit.mat('#dedbd2'), (0.1, 0.1, 0.09), at=(b[0], b[1] - 0.02, 0.1))
    if w.HI:
        rnd = random.Random(8)
        for k in range(12):   # rubble and chips round the cuts, chisel lines on the faces, a cart and tools
            a = rnd.uniform(0, math.tau); r = rnd.uniform(0.0, 0.5)
            s = rnd.uniform(0.02, 0.045)
            kit.blob(f'rub{k}', kit.mat(rnd.choice((w.STONE, w.DSTONE, '#dedbd2'))), (s, s * 0.9, s * 0.7), at=(-0.1 + math.cos(a) * r, 0.28 + math.sin(a) * r * 0.3, s * 0.2), jitter=0.25, seed=k)
        for k in range(6):
            kit.box(f'line{k}', kit.mat(w.DSTONE), (0.004, 0.006, 0.12), at=(-0.5 + k * 0.16, 0.358, 0.01))
        kit.box('step1', kit.mat('#cfcbc0'), (0.95, 0.08, 0.07), at=(-0.1, 0.33, 0))
        kit.bbox('cart', kit.mat(w.WOOD), (0.2, 0.12, 0.07), at=(0.1, -0.5, 0.05))
        for k, (dx, dy) in enumerate(((-0.07, -0.07), (0.07, -0.07), (-0.07, 0.07), (0.07, 0.07))):
            kit.cone(f'wh{k}', kit.mat(w.DWOOD), 0.045, 0.045, 0.014, seg=12, at=(0.1 + dx, -0.5 + dy * 1.0 + (0.007 if dy < 0 else -0.007), 0.045)).rotation_euler = (math.pi / 2, 0, 0)
        kit.bbox('cblock', kit.mat('#dedbd2'), (0.12, 0.09, 0.07), at=(0.1, -0.5, 0.12))
        kit.rod('pick', kit.mat(w.WOOD), (-0.2, -0.3, 0.0), (-0.1, -0.25, 0.02), 0.008, seg=4)
        kit.box('pickhead', kit.mat('#737b88'), (0.012, 0.09, 0.012), at=(-0.1, -0.25, 0.015))
        kit.rod('crank', kit.mat(w.DWOOD), (0.4, 0.42, 0.3), (0.56, 0.42, 0.3), 0.01, seg=6)
        kit.cone('drum', kit.mat(w.WOOD), 0.03, 0.03, 0.08, seg=10, at=(0.44, 0.42, 0.3)).rotation_euler = (0, math.pi / 2, 0)
        kit.rod('ropecoil', kit.mat(w.CREAM), (0.48, 0.4, 0.5), (0.46, 0.42, 0.3), 0.004, seg=3)
def _draw_race(kit):
    _draw0(kit); w.race_gate(kit, (-0.1, 0.36), wd=0.3, h=0.22)
_draw0 = draw; draw = _draw_race
make, far = w.detailed(draw, clutter=True)
RACED = True
