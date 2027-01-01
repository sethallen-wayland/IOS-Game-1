# A plantation: rows of fruiting bushes around a path, a planter's house with a roof in the realm's colour, and crates.
import math, random
from . import _works as w
def draw(kit):
    rnd = __import__('random').Random(5)
    for r in range(4):
        y = 0.3 - r * 0.28; half = 0.5 if r in (0, 3) else 0.72
        kit.box(f'row{r}', kit.mat('#7a5a3c'), (half * 2, 0.14, 0.02), at=(0, y, 0))
        x = -half + 0.1
        while x < half:
            if not (abs(x) < 0.28 and 0 < r < 3):
                kit.blob(f'b{r}{x:.2f}', kit.mat('#4f9443'), (0.085, 0.075, 0.075), at=(x, y, 0.08), jitter=0.15, seed=rnd.randint(0, 99))
                kit.blob(f'f{r}{x:.2f}', kit.mat('#e0683c'), (0.028, 0.028, 0.028), at=(x + 0.03, y - 0.03, 0.13), jitter=0.0)
            x += 0.2
    kit.house('house', (-0.1, 0.66, 0), 0.09, 1.0, wall=w.WALL, roof='#ffffff', w=0.26, d=0.18, h=0.14, chimney=False)
    w.crate(kit, 'crateA', (0.3, 0.62)); w.crate(kit, 'crateB', (0.44, 0.58), 0.08, '#e0683c')
    if w.HI:
        for r in range(4):   # stakes tying each bush, and baskets of picked fruit along the rows
            y = 0.3 - r * 0.28
            kit.box(f'path{r}', kit.mat('#9a7a52', rough=0.95), (1.2, 0.06, 0.004), at=(0, y - 0.14, 0))
        for k, (x, y) in enumerate(((0.62, 0.02), (-0.62, -0.26), (0.55, -0.56))):
            kit.cone(f'bk{k}', kit.mat('#b08a50'), 0.04, 0.05, 0.05, seg=12, at=(x, y, 0))
            for j in range(3): kit.blob(f'bf{k}{j}', kit.mat('#e0683c'), (0.016, 0.016, 0.016), at=(x + (j - 1) * 0.018, y, 0.055))
        kit.rod('ladderL', kit.mat(w.WOOD), (0.3, -0.05, 0), (0.33, 0.0, 0.2), 0.005, seg=3)
        kit.rod('ladderR', kit.mat(w.WOOD), (0.36, -0.05, 0), (0.39, 0.0, 0.2), 0.005, seg=3)
make, far = w.detailed(draw, clutter=True)
