# A plantation: rows of fruiting bushes around a path, a planter's house with a roof in the realm's colour, and crates.
from . import _works as w
def make(kit):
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
