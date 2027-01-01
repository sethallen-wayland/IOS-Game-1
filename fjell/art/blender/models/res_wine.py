import math, random
# Wine: two short rows of vines on trellises, heavy with purple grapes.
from . import _works as w
def draw(kit):
    for r in range(2):
        y = 0.08 - r * 0.17
        kit.rod(f'a{r}', kit.mat(w.DWOOD), (-0.17, y, 0), (-0.17, y, 0.17), 0.01, seg=3)
        kit.rod(f'b{r}', kit.mat(w.DWOOD), (0.17, y, 0), (0.17, y, 0.17), 0.01, seg=3)
        kit.rod(f'w{r}', kit.mat(w.WOOD), (-0.17, y, 0.16), (0.17, y, 0.16), 0.007, seg=3)
        for q in range(3):
            x = -0.11 + q * 0.11
            kit.blob(f'l{r}{q}', kit.mat('#4f9443'), (0.05, 0.035, 0.04), at=(x, y, 0.13), jitter=0.2, seed=q)
            kit.blob(f'g{r}{q}', kit.mat('#7b3fa0', rough=0.4), (0.025, 0.025, 0.035), at=(x, y - 0.02, 0.08), jitter=0)
    if w.HI:
        for rr in range(2):
            y = 0.08 - rr * 0.17
            for q in range(3):
                x = -0.11 + q * 0.11
                for j in range(6):   # each bunch as separate grapes
                    gx = x + ((j % 2) - 0.5) * 0.018; gz = 0.1 - (j // 2) * 0.016
                    kit.blob(f'gr{rr}{q}{j}', kit.mat('#6b2f90' if j % 2 else '#7b3fa0', rough=0.35), (0.01, 0.01, 0.01), at=(gx, y - 0.025, gz), subdiv=1, jitter=0)
        kit.cone('barrel', kit.mat('#8a5a36'), 0.045, 0.05, 0.1, seg=12, at=(0.24, -0.16, 0)).rotation_euler = (0, 0, 0)
        for k, zz in enumerate((0.015, 0.08)): kit.cone(f'hoop{k}', kit.mat('#4a4a4e'), 0.051, 0.051, 0.007, seg=12, at=(0.24, -0.16, zz))
        kit.cone('jug', kit.mat('#b0603a'), 0.025, 0.012, 0.06, seg=10, at=(0.24, -0.02, 0))
make, far = w.detailed(draw, clutter=None)
