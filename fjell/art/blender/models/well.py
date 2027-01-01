# A crystal well: a round stone well whose water glows, a ring of standing crystals that shine with mana, and a little shrine.
import math
from . import _works as w
def make(kit):
    kit.cone('well', kit.mat(w.STONE), 0.26, 0.24, 0.12, seg=10, at=(0, 0.5, 0))
    kit.cone('water', kit.mat('#5fd0f0', glow=0.15), 0.2, 0.2, 0.125, seg=10, at=(0, 0.5, 0))
    for k in (-1, 1): kit.rod(f'post{k}', kit.mat(w.WOOD), (k * 0.2, 0.5, 0.1), (k * 0.2, 0.5, 0.38), 0.018, seg=4)
    kit.gable('roof', kit.mat('#5f6fa8'), 0.5, 0.26, 0.12, at=(0, 0.5, 0.38))
    for q in range(5):
        a = q / 5 * math.tau + 0.4; r = 0.62 + (q % 2) * 0.08
        c = kit.cone(f'crystal{q}', kit.mat('#5fb8f0', rough=0.2, glow=0.12), 0.06, 0.0, 0.22 + (q % 3) * 0.06, seg=5, at=(math.cos(a) * r, math.sin(a) * r - 0.1, 0))
        c.rotation_euler = (0.2 * math.cos(a), -0.2 * math.sin(a), a)
    kit.cone('plinth', kit.mat(w.DSTONE), 0.1, 0.09, 0.06, seg=6, at=(-0.55, -0.45, 0))
    kit.blob('orb', kit.mat('#a67cf0', glow=0.3), (0.05, 0.05, 0.05), at=(-0.55, -0.45, 0.12), jitter=0)
