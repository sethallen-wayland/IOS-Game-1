# Wine: two short rows of vines on trellises, heavy with purple grapes.
from . import _works as w
def make(kit):
    for r in range(2):
        y = 0.08 - r * 0.17
        kit.rod(f'a{r}', kit.mat(w.DWOOD), (-0.17, y, 0), (-0.17, y, 0.17), 0.01, seg=3)
        kit.rod(f'b{r}', kit.mat(w.DWOOD), (0.17, y, 0), (0.17, y, 0.17), 0.01, seg=3)
        kit.rod(f'w{r}', kit.mat(w.WOOD), (-0.17, y, 0.16), (0.17, y, 0.16), 0.007, seg=3)
        for q in range(3):
            x = -0.11 + q * 0.11
            kit.blob(f'l{r}{q}', kit.mat('#4f9443'), (0.05, 0.035, 0.04), at=(x, y, 0.13), jitter=0.2, seed=q)
            kit.blob(f'g{r}{q}', kit.mat('#7b3fa0', rough=0.4), (0.025, 0.025, 0.035), at=(x, y - 0.02, 0.08), jitter=0)
